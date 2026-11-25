// JOT.NET VoxelEditor: a Minecraft-style block construction demo.
//
// The world is a sparse integer grid. Blocks are placed and removed
// with the mouse while a flying first-person camera moves with the
// keyboard; the wheel (or 1-6) selects the material. The demo writes
// text glTF 2.0 (`.gltf` JSON plus a sidecar `.bin`), and the exact
// grid is stored in the standard glTF `extras` object so saving and
// loading is lossless. The same written file is imported through the
// existing Assimp glue to prove it is real glTF, not only editor data.
//
// `--self-test` runs the export/load/Assimp round trip headlessly and
// exits, so CI can validate the format without a window or mouse.
//
// No engine layer is added for the editor: the grid, meshes, exporter
// and reader are demo-local, and the only shared additions are the
// mouse input contract and the ray/AABB pick test in JOT.Core.Math.

using JOT.Core.Math.Geometry;
using JOT.Core.Math.Geometry.Intersections;
using JOT.Core.Rendering.Cameras;
using JOT.Core.Rendering.Hud;
using JOT.Core.Rendering.Meshes;
using JOT.Core.Rendering.Renderers;
using JOT.Demos.VoxelEditor;
using JOT.Infrastructure.Silk.Graphics;
using JOT.Infrastructure.Silk.Input;
using JOT.Infrastructure.Silk.Windowing;
using System.Numerics;

// The lit voxel program uses the engine's fixed interleaved layout:
// position (3), color (3), normal (3), uv (2). The uv values are unused
// because blocks are flat-colored.

const string VoxelVertexShaderSource = """
    #version 330 core

    layout (location = 0) in vec3 position;
    layout (location = 1) in vec3 color;
    layout (location = 2) in vec3 normal;
    layout (location = 3) in vec2 uv;

    uniform mat4 uViewProjection;
    uniform mat4 uModel;

    out vec3 vertexColor;
    out vec3 vertexNormal;

    void main()
    {
        vertexColor = color;
        vertexNormal = normal;

        gl_Position = uViewProjection * (uModel * vec4(position, 1.0));
    }
    """;

const string VoxelFragmentShaderSource = """
    #version 330 core

    in vec3 vertexColor;
    in vec3 vertexNormal;

    out vec4 fragmentColor;

    uniform vec3 uLightDirection;
    uniform float uAmbient;

    void main()
    {
        float diffuse = max(dot(normalize(vertexNormal), normalize(uLightDirection)), 0.0);

        vec3 lit = vertexColor * (uAmbient + (1.0 - uAmbient) * diffuse);

        fragmentColor = vec4(lit, 1.0);
    }
    """;

// Grid, target outline and crosshair share one flat-colored line
// program. Line vertices still span the fixed layout.

const string LineVertexShaderSource = """
    #version 330 core

    layout (location = 0) in vec3 position;
    layout (location = 1) in vec3 color;

    uniform mat4 uViewProjection;
    uniform mat4 uModel;

    out vec3 vertexColor;

    void main()
    {
        vertexColor = color;

        gl_Position = uViewProjection * (uModel * vec4(position, 1.0));
    }
    """;

const string LineFragmentShaderSource = """
    #version 330 core

    in vec3 vertexColor;

    out vec4 fragmentColor;

    void main()
    {
        fragmentColor = vec4(vertexColor, 1.0);
    }
    """;

const float MouseSensitivity = 0.0025f;

// HUD program: the shared BitmapHud font bakes 1280x720 design-space
// quads that arrive pre-projected in clip space; the atlas texel's
// alpha blends over the scene.

const string HudVertexShaderSource = """
    #version 330 core

    layout (location = 0) in vec3 position;
    layout (location = 1) in vec3 color;
    layout (location = 2) in vec3 normal;
    layout (location = 3) in vec2 uv;

    uniform mat4 uViewProjection;

    out vec2 vertexUv;

    void main()
    {
        vertexUv = uv;

        gl_Position = uViewProjection * vec4(position, 1.0);
    }
    """;

const string HudFragmentShaderSource = """
    #version 330 core

    in vec2 vertexUv;

    out vec4 fragmentColor;

    uniform sampler2D uTexture;

    void main()
    {
        vec4 texel = texture(uTexture, vertexUv);

        fragmentColor = vec4(texel.rgb, texel.a);
    }
    """;

const string HudHelpText =
    "CONTROLS\n"
    + "H - HIDES THIS HELP\n"
    + "TAB - CAPTURE MOUSE\n"
    + "WASD - MOVE\n"
    + "SPACE/SHIFT - UP/DOWN\n"
    + "WHEEL OR 1-6 - MATERIAL\n"
    + "LEFT CLICK - PLACE\n"
    + "RIGHT CLICK - REMOVE\n"
    + "F5 - SAVE\n"
    + "F9 - LOAD\n"
    + "ESC - CLOSES";

const string HudHiddenText = "H HELP";

const float MaxPitch = MathF.PI / 2.0f - 0.01f;

const float MoveSpeed = 8.0f;

const int GridHalfSize = 16;

var savePath = "voxel-world.gltf";

var loadOnStart = false;

var selfTest = false;

int? frameLimit = null;

double? secondsLimit = null;

for (var i = 0; i < args.Length; ++i)
{
    switch (args[i])
    {
        case "--file":
            if (i + 1 >= args.Length)
            {
                throw new ArgumentException("--file requires a path.");
            }

            savePath = args[++i];
            break;

        case "--load":
            loadOnStart = true;
            break;

        case "--self-test":
            selfTest = true;
            break;

        case "--frames":
            if (i + 1 >= args.Length)
            {
                throw new ArgumentException("--frames requires a count.");
            }

            frameLimit = int.Parse(args[++i]);
            break;

        case "--seconds":
            if (i + 1 >= args.Length)
            {
                throw new ArgumentException("--seconds requires a count.");
            }

            secondsLimit = double.Parse(args[++i]);
            break;

        default:
            throw new ArgumentException(
                $"Unknown argument '{args[i]}'.",
                nameof(args));
    }
}

if (selfTest)
{
    Environment.ExitCode = RunSelfTest();

    return;

    static int RunSelfTest()
    {
        var failures = 0;

        void Check(string name, bool condition)
        {
            if (condition)
            {
                Console.WriteLine($"PASS {name}.");
                return;
            }

            Console.WriteLine($"FAIL {name}.");

            ++failures;
        }

        var world = CreateSelfTestWorld();

        var path = Path.Combine(
            Path.GetTempPath(),
            $"jot-voxel-selftest-{Guid.NewGuid():N}.gltf");

        var binaryPath = Path.ChangeExtension(path, ".bin");

        try
        {
            VoxelGltfExporter.Export(path, world);

            var text = File.ReadAllText(path);

            Check(
                "VoxelEditor writes a text glTF JSON document",
                text.TrimStart().StartsWith('{')
                    && text.Contains("\"asset\"", StringComparison.Ordinal)
                    && text.Contains("\"extras\"", StringComparison.Ordinal));

            Check(
                "VoxelEditor writes the sidecar .bin buffer",
                File.Exists(binaryPath)
                    && new FileInfo(binaryPath).Length > 0);

            var reloaded = VoxelGltfImporter.Load(path);

            Check(
                "VoxelEditor reload restores the exact block grid",
                reloaded.HasSameBlocks(world));

            var expectedTriangles = CountVisibleTriangles(world);

            var importedTriangles = VoxelGltfImporter.ValidateWithAssimp(path);

            Check(
                "Assimp imports the written glTF with every visible face",
                importedTriangles == expectedTriangles
                    && expectedTriangles > 0);

            Console.WriteLine(
                $"  {world.Count} blocks, {expectedTriangles} triangles; "
                + $"Assimp imported {importedTriangles}.");
        }
        catch (Exception exception)
        {
            Console.WriteLine($"FAIL VoxelEditor self-test threw: {exception}");

            ++failures;
        }
        finally
        {
            File.Delete(path);
            File.Delete(binaryPath);
        }

        if (failures == 0)
        {
            Console.WriteLine("VoxelEditor: all checks passed.");

            return 0;
        }

        Console.WriteLine($"VoxelEditor: {failures} check(s) failed.");

        return 1;
    }
}

var world = loadOnStart
    ? VoxelGltfImporter.Load(savePath)
    : CreateStarterWorld();

var camera = new PerspectiveCamera
{
    AspectRatio = 16.0f / 9.0f,
};

camera.Transform.Position = new Vector3(10.0f, 8.0f, 14.0f);

var yaw = 0.62f;

var pitch = -0.38f;

camera.Transform.Rotation = Quaternion.CreateFromYawPitchRoll(yaw, pitch, 0.0f);

var selectedMaterialIndex = 0;

var lastMousePosition = Vector2.Zero;

var worldDirty = true;

var frameCount = 0;

var totalSeconds = 0.0;

SimpleRenderer? renderer = null;

IShaderProgram? voxelShader = null;

IShaderProgram? lineShader = null;

IVertexBuffer? voxelBuffer = null;

IVertexBuffer? gridBuffer = null;

IVertexBuffer? highlightBuffer = null;

IVertexBuffer? crosshairBuffer = null;

IShaderProgram? hudShader = null;

ITexture2D? hudAtlasTexture = null;

IVertexBuffer? hudBarBuffer = null;

IVertexBuffer? hudTextBuffer = null;

IVertexBuffer? hudHintBarBuffer = null;

IVertexBuffer? hudHintTextBuffer = null;

var showHud = true;

var window = new SilkWindow(
    "JOT.NET Voxel Editor — TAB mouse look, F5 save, F9 load",
    1280,
    720);

// Controls are drawn on screen by the shared HUD; H toggles the full
// help and leaves a one-line reminder visible.

Console.WriteLine("Controls are on screen; press H to hide or show the help.");

window.Run((currentWindow, deltaTime) =>
{
    if (renderer is null)
    {
        renderer = new SimpleRenderer(currentWindow.Graphics);

        voxelShader = renderer.CreateShaderProgram(
            VoxelVertexShaderSource,
            VoxelFragmentShaderSource);

        lineShader = renderer.CreateShaderProgram(
            LineVertexShaderSource,
            LineFragmentShaderSource);

        hudShader = renderer.CreateShaderProgram(
            HudVertexShaderSource,
            HudFragmentShaderSource);

        var hudCells = BitmapHud.CreateCells();

        var hudAtlasPixels = BitmapHud.BuildAtlasPixels(
            hudCells,
            out var hudAtlasWidth,
            out var hudAtlasHeight);

        hudAtlasTexture = renderer.CreateTexture(
            hudAtlasWidth,
            hudAtlasHeight,
            hudAtlasPixels);

        hudBarBuffer = renderer.CreateVertexBuffer(
            new Mesh(
                "hud bar",
                BitmapHud.BuildBarVertices(
                    HudHelpText,
                    BitmapHud.DesignWidth,
                    BitmapHud.DesignHeight)));

        hudTextBuffer = renderer.CreateVertexBuffer(
            new Mesh(
                "hud text",
                BitmapHud.BuildTextVertices(
                    HudHelpText,
                    hudCells,
                    BitmapHud.DesignWidth,
                    BitmapHud.DesignHeight)));

        hudHintBarBuffer = renderer.CreateVertexBuffer(
            new Mesh(
                "hud hint bar",
                BitmapHud.BuildBarVertices(
                    HudHiddenText,
                    BitmapHud.DesignWidth,
                    BitmapHud.DesignHeight)));

        hudHintTextBuffer = renderer.CreateVertexBuffer(
            new Mesh(
                "hud hint text",
                BitmapHud.BuildTextVertices(
                    HudHiddenText,
                    hudCells,
                    BitmapHud.DesignWidth,
                    BitmapHud.DesignHeight)));

        gridBuffer = renderer.CreateVertexBuffer(
            new Mesh("Grid", CreateGridVertices(GridHalfSize)));

        highlightBuffer = renderer.CreateVertexBuffer(
            new Mesh("Target outline", CreateUnitCubeEdgeVertices()));

        crosshairBuffer = renderer.CreateVertexBuffer(
            new Mesh("Crosshair", CreateCrosshairVertices()));

        renderer.SetViewport(
            currentWindow.Width,
            currentWindow.Height);

        lastMousePosition = currentWindow.Input.Mouse.Position;
    }

    var keyboard = currentWindow.Input.Keyboard;

    if (keyboard.WasKeyPressed(KeyCode.H))
    {
        showHud = !showHud;

        Console.WriteLine($"Help visible: {showHud}.");
    }

    var mouse = currentWindow.Input.Mouse;

    totalSeconds += deltaTime;

    // Capture toggle: Tab always works; a click on an uncaptured window
    // also captures so mouse look does not require finding the key
    // first. Captured motion is applied as a relative look delta.

    if (keyboard.WasKeyPressed(KeyCode.Tab))
    {
        mouse.IsCursorCaptured = !mouse.IsCursorCaptured;

        lastMousePosition = mouse.Position;

        Console.WriteLine(
            mouse.IsCursorCaptured
                ? "Mouse captured; press TAB to release."
                : "Mouse released.");
    }

    if (mouse.IsCursorCaptured)
    {
        var mouseDelta = mouse.Position - lastMousePosition;

        yaw -= mouseDelta.X * MouseSensitivity;

        pitch = Math.Clamp(
            pitch - mouseDelta.Y * MouseSensitivity,
            -MaxPitch,
            MaxPitch);
    }

    lastMousePosition = mouse.Position;

    // Material selection: one wheel notch or one number key per change.
    // WheelDelta is accumulated and cleared by the input context.

    if (mouse.WheelDelta.Y != 0.0f)
    {
        SelectMaterial(
            selectedMaterialIndex + (mouse.WheelDelta.Y > 0.0f ? 1 : -1));
    }

    for (var number = 0; number < VoxelMaterials.Count; ++number)
    {
        if (keyboard.WasKeyPressed(
                (KeyCode)((int)KeyCode.Number1 + number)))
        {
            SelectMaterial(number);
        }
    }

    camera.Transform.Rotation = Quaternion.CreateFromYawPitchRoll(
        yaw,
        pitch,
        0.0f);

    // Flying movement: horizontal WASD relative to the view direction,
    // vertical SPACE/SHIFT.

    var forward = camera.Transform.Forward;

    forward.Y = 0.0f;

    if (forward.LengthSquared() > 0.000001f)
    {
        forward = Vector3.Normalize(forward);
    }

    var right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitY));

    var movement = Vector3.Zero;

    if (keyboard.IsKeyPressed(KeyCode.W))
    {
        movement += forward;
    }

    if (keyboard.IsKeyPressed(KeyCode.S))
    {
        movement -= forward;
    }

    if (keyboard.IsKeyPressed(KeyCode.D))
    {
        movement += right;
    }

    if (keyboard.IsKeyPressed(KeyCode.A))
    {
        movement -= right;
    }

    if (keyboard.IsKeyPressed(KeyCode.Space))
    {
        movement += Vector3.UnitY;
    }

    if (keyboard.IsKeyPressed(KeyCode.ShiftLeft))
    {
        movement -= Vector3.UnitY;
    }

    if (movement.LengthSquared() > 0.000001f)
    {
        camera.Transform.Position += Vector3.Normalize(movement)
            * MoveSpeed
            * (float)deltaTime;
    }

    // Center-screen pick against the sparse grid. The hit cell and the
    // entered face normal decide which cell is placed or removed.

    var ray = new Ray(
        camera.Transform.Position,
        camera.Transform.Forward);

    var target = PickBlock(world, ray);

    if (mouse.WasButtonPressed(MouseButton.Left))
    {
        if (!mouse.IsCursorCaptured)
        {
            mouse.IsCursorCaptured = true;

            lastMousePosition = mouse.Position;

            Console.WriteLine("Mouse captured; press TAB to release.");
        }
        else if (target is { } hit)
        {
            var placement = hit.Cell + hit.Normal;

            var material = VoxelMaterials.Get(
                (byte)(selectedMaterialIndex + 1));

            if (world.Set(placement, material.Id))
            {
                worldDirty = true;

                Console.WriteLine(
                    $"Placed {material.Name} at {placement}.");
            }
            else
            {
                Console.WriteLine($"Cell {placement} is already occupied.");
            }
        }
    }

    if (mouse.IsCursorCaptured
        && mouse.WasButtonPressed(MouseButton.Right)
        && target is { } removal)
    {
        if (world.Remove(removal.Cell))
        {
            worldDirty = true;

            Console.WriteLine($"Removed {removal.Cell}.");
        }
    }

    // Save and load use the same text glTF path. F5 writes the grid
    // plus geometry; F9 replaces the world from `extras.jotVoxels`.

    if (keyboard.WasKeyPressed(KeyCode.F5))
    {
        VoxelGltfExporter.Export(savePath, world);

        Console.WriteLine(
            $"Saved {world.Count} blocks to '{Path.GetFullPath(savePath)}'.");
    }

    if (keyboard.WasKeyPressed(KeyCode.F9))
    {
        var loaded = VoxelGltfImporter.Load(savePath);

        world = loaded;

        worldDirty = true;

        Console.WriteLine(
            $"Loaded {world.Count} blocks from "
            + $"'{Path.GetFullPath(savePath)}'.");
    }

    // Rebuild the visible-face mesh only when the grid changed.

    if (worldDirty)
    {
        var nextBuffer = renderer.CreateVertexBuffer(
            VoxelMeshBuilder.Build(world));

        voxelBuffer?.Dispose();

        voxelBuffer = nextBuffer;

        worldDirty = false;
    }

    camera.AspectRatio =
        (float)currentWindow.Width / Math.Max(1, currentWindow.Height);

    renderer.SetViewport(
        currentWindow.Width,
        currentWindow.Height);

    renderer.SetDepthTest(true);

    renderer.SetWireframe(false);

    renderer.SetBlending(false);

    renderer.Clear(0.49f, 0.68f, 0.91f, 1.0f);

    var viewProjection =
        camera.ViewMatrix * camera.ProjectionMatrix;

    renderer.DrawLines(
        gridBuffer!,
        lineShader!,
        "uViewProjection",
        viewProjection,
        "uModel",
        Matrix4x4.Identity);

    if (voxelBuffer!.VertexCount > 0)
    {
        voxelShader!.Use();

        voxelShader.SetUniform(
            "uModel",
            Matrix4x4.Identity);

        voxelShader.SetUniform(
            "uLightDirection",
            Vector3.Normalize(new Vector3(0.45f, 0.85f, 0.25f)));

        voxelShader.SetUniform(
            "uAmbient",
            0.42f);

        renderer.DrawTriangles(
            voxelBuffer,
            voxelShader,
            "uViewProjection",
            viewProjection);
    }

    // Target outline: the unit-cube edges translated to the hit cell
    // and drawn over the blocks, so the face to be edited is obvious.

    if (target is { } outline)
    {
        renderer.DrawLines(
            highlightBuffer!,
            lineShader!,
            "uViewProjection",
            viewProjection,
            "uModel",
            Matrix4x4.CreateTranslation(
                outline.Cell.X,
                outline.Cell.Y,
                outline.Cell.Z));
    }

    // Crosshair: two-dimensional clip-space lines drawn last, with
    // depth testing suspended so they remain visible.

    renderer.SetDepthTest(false);

    renderer.DrawLines(
        crosshairBuffer!,
        lineShader!,
        "uViewProjection",
        Matrix4x4.Identity,
        "uModel",
        Matrix4x4.Identity);

    // HUD: on-screen controls, drawn last in clip space with blending
    // and depth testing suspended. H toggles the full help; while
    // hidden the "H HELP" reminder stays visible.

    var hudScale = BitmapHud.Scale(
        currentWindow.Width,
        currentWindow.Height);

    var hudScaleX = BitmapHud.DesignWidth * hudScale / currentWindow.Width;

    var hudScaleY = BitmapHud.DesignHeight * hudScale / currentWindow.Height;

    var hudTransform =
        Matrix4x4.CreateScale(hudScaleX, hudScaleY, 1.0f)
        * Matrix4x4.CreateTranslation(
            hudScaleX - 1.0f,
            hudScaleY - 1.0f,
            0.0f);

    renderer.SetDepthTest(false);

    renderer.SetBlending(true);

    renderer.DrawTriangles(
        showHud ? hudBarBuffer! : hudHintBarBuffer!,
        hudShader!,
        "uViewProjection",
        hudTransform,
        hudAtlasTexture!,
        "uTexture");

    renderer.DrawTriangles(
        showHud ? hudTextBuffer! : hudHintTextBuffer!,
        hudShader!,
        "uViewProjection",
        hudTransform,
        hudAtlasTexture!,
        "uTexture");

    renderer.SetBlending(false);

    renderer.SetDepthTest(true);

    ++frameCount;

    if (keyboard.WasKeyPressed(KeyCode.Escape)
        || (frameLimit is int limit && frameCount >= limit)
        || (secondsLimit is double seconds && totalSeconds >= seconds))
    {
        if (mouse.IsCursorCaptured)
        {
            mouse.IsCursorCaptured = false;
        }

        currentWindow.Close();

        Console.WriteLine(
            $"VoxelEditor closed after {frameCount} frames "
            + $"with {world.Count} blocks.");
    }
});

// Default palette index selected by the wheel or number keys.

void SelectMaterial(int index)
{
    var count = VoxelMaterials.Count;

    selectedMaterialIndex = ((index % count) + count) % count;

    var material = VoxelMaterials.All[selectedMaterialIndex];

    Console.WriteLine($"Material: {material.Name}.");
}

// The starter layout gives the editor a ground plane and a few
// materials to look at; every block is ordinary grid data and can be
// removed again.

static VoxelWorld CreateStarterWorld()
{
    var world = new VoxelWorld();

    for (var x = -5; x <= 5; ++x)
    {
        for (var z = -5; z <= 5; ++z)
        {
            world.Set(new Int3(x, 0, z), 1);
        }
    }

    for (var y = 1; y <= 3; ++y)
    {
        world.Set(new Int3(-4, y, -4), 5);
    }

    for (var x = 3; x <= 4; ++x)
    {
        for (var y = 1; y <= 2; ++y)
        {
            for (var z = 3; z <= 4; ++z)
            {
                world.Set(new Int3(x, y, z), 3);
            }
        }
    }

    world.Set(new Int3(0, 1, 0), 4);

    return world;
}

// The self-test world deliberately contains a fully enclosed block:
// its faces contribute no geometry, so reloading the `extras` grid is
// the only way to recover it. That makes the round trip meaningful.

static VoxelWorld CreateSelfTestWorld()
{
    var world = CreateStarterWorld();

    for (var x = 20; x <= 22; ++x)
    {
        for (var y = 0; y <= 2; ++y)
        {
            for (var z = -1; z <= 1; ++z)
            {
                world.Set(new Int3(x, y, z), 3);
            }
        }
    }

    return world;
}

static int CountVisibleTriangles(VoxelWorld world)
{
    var faces = 0;

    foreach (var pair in world.Blocks)
    {
        foreach (var direction in VoxelGeometry.Directions)
        {
            if (!world.Contains(pair.Key + direction))
            {
                ++faces;
            }
        }
    }

    return faces * 2;
}

// Returns the nearest block under the ray plus the face normal the ray
// entered through. A linear scan is intentional: the editor's grids are
// small, and a spatial index would be untested machinery.

static (Int3 Cell, Int3 Normal)? PickBlock(
    VoxelWorld world,
    Ray ray)
{
    var nearest = float.MaxValue;

    (Int3 Cell, Int3 Normal)? result = null;

    foreach (var pair in world.Blocks)
    {
        var cell = pair.Key;

        var minimum = new Vector3(cell.X, cell.Y, cell.Z);

        var maximum = minimum + Vector3.One;

        if (!RayIntersections.Intersects(
                ray,
                new AxisAlignedBoundingBox(minimum, maximum),
                out var distance)
            || distance >= nearest)
        {
            continue;
        }

        nearest = distance;

        var point = ray.GetPoint(distance);

        var offset = point - ((minimum + maximum) * 0.5f);

        var x = MathF.Abs(offset.X);

        var y = MathF.Abs(offset.Y);

        var z = MathF.Abs(offset.Z);

        var normal = x >= y && x >= z
            ? new Int3(offset.X >= 0.0f ? 1 : -1, 0, 0)
            : y >= z
                ? new Int3(0, offset.Y >= 0.0f ? 1 : -1, 0)
                : new Int3(0, 0, offset.Z >= 0.0f ? 1 : -1);

        result = (cell, normal);
    }

    return result;
}

// One line-grid on the ground plane, with the two center axes darker
// so the origin stays readable.

static float[] CreateGridVertices(int halfSize)
{
    var vertices = new List<float>();

    for (var i = -halfSize; i <= halfSize; ++i)
    {
        var color = i == 0
            ? new Vector3(0.16f, 0.20f, 0.26f)
            : new Vector3(0.31f, 0.36f, 0.41f);

        AddLine(
            vertices,
            new Vector3(i, 0.002f, -halfSize),
            new Vector3(i, 0.002f, halfSize),
            color);

        AddLine(
            vertices,
            new Vector3(-halfSize, 0.002f, i),
            new Vector3(halfSize, 0.002f, i),
            color);
    }

    return vertices.ToArray();
}

// The target outline is a unit cube grown by a hair so its edges do not
// z-fight with the block faces; the draw call translates it onto the
// picked cell.

static float[] CreateUnitCubeEdgeVertices()
{
    const float minimum = -0.002f;

    const float maximum = 1.002f;

    Vector3[] corners =
    [
        new(minimum, minimum, minimum),
        new(maximum, minimum, minimum),
        new(minimum, maximum, minimum),
        new(maximum, maximum, minimum),
        new(minimum, minimum, maximum),
        new(maximum, minimum, maximum),
        new(minimum, maximum, maximum),
        new(maximum, maximum, maximum),
    ];

    int[] edges =
    [
        0, 1, 1, 3, 3, 2, 2, 0,
        4, 5, 5, 7, 7, 6, 6, 4,
        0, 4, 1, 5, 2, 6, 3, 7,
    ];

    var vertices = new List<float>(edges.Length * Mesh.ComponentsPerVertex);

    var color = new Vector3(1.0f, 0.92f, 0.35f);

    for (var i = 0; i < edges.Length; i += 2)
    {
        AddLine(
            vertices,
            corners[edges[i]],
            corners[edges[i + 1]],
            color);
    }

    return vertices.ToArray();
}

// A small plus in clip space, centered on the framebuffer.

static float[] CreateCrosshairVertices()
{
    const float gap = 0.006f;

    const float length = 0.025f;

    var vertices = new List<float>();

    var color = new Vector3(1.0f, 1.0f, 1.0f);

    AddLine(
        vertices,
        new Vector3(-length, 0.0f, 0.0f),
        new Vector3(-gap, 0.0f, 0.0f),
        color);

    AddLine(
        vertices,
        new Vector3(gap, 0.0f, 0.0f),
        new Vector3(length, 0.0f, 0.0f),
        color);

    AddLine(
        vertices,
        new Vector3(0.0f, -length, 0.0f),
        new Vector3(0.0f, -gap, 0.0f),
        color);

    AddLine(
        vertices,
        new Vector3(0.0f, gap, 0.0f),
        new Vector3(0.0f, length, 0.0f),
        color);

    return vertices.ToArray();
}

static void AddLine(
    List<float> vertices,
    Vector3 start,
    Vector3 end,
    Vector3 color)
{
    AddLineVertex(vertices, start, color);

    AddLineVertex(vertices, end, color);
}

static void AddLineVertex(
    List<float> vertices,
    Vector3 position,
    Vector3 color)
{
    vertices.Add(position.X);
    vertices.Add(position.Y);
    vertices.Add(position.Z);

    vertices.Add(color.X);
    vertices.Add(color.Y);
    vertices.Add(color.Z);

    vertices.Add(0.0f);
    vertices.Add(1.0f);
    vertices.Add(0.0f);

    vertices.Add(0.0f);
    vertices.Add(0.0f);
}
