// JOT.NET VoxelEditor: a Minecraft-style block construction demo.
//
// The world is a sparse integer grid. Blocks are placed and removed
// with the mouse while a flying first-person camera moves with the
// keyboard. Blocks sample real textures from assets/textures/materials
// through one shared atlas, and the on-screen palette (T) chooses which
// texture the next block uses; the default is "None" (plain shading).
// The demo writes a single text glTF 2.0 `.gltf` document with its
// buffer embedded as a data URI to assets/models/voxel, and the exact
// grid is stored in the standard glTF `extras` object so saving and
// loading is lossless. The save folder therefore holds only `.gltf`
// models, never sidecar `.bin` files. F5 saves the next increment of the
// current model name (demo-check -> demo-check1 -> demo-check2) and F9
// lists the models in that folder. The same written file is imported
// through the existing Assimp glue to prove it is real glTF, not only
// editor data.
//
// `--self-test` runs the texture atlas plus the export/load/Assimp round
// trip headlessly and exits, so CI can validate the format without a
// window or mouse. `--save <name>` and `--load <name>` exercise the
// folder and naming rules headlessly.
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
// position (3), color (3), normal (3), uv (2). Each block's uv values
// address its palette tile in the shared material atlas, and the
// fragment shader multiplies the texel by the block's vertex color;
// T switches the texel off so the plain material color shows.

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
    out vec2 vertexUv;

    void main()
    {
        vertexColor = color;
        vertexNormal = normal;
        vertexUv = uv;

        gl_Position = uViewProjection * (uModel * vec4(position, 1.0));
    }
    """;

const string VoxelFragmentShaderSource = """
    #version 330 core

    in vec3 vertexColor;
    in vec3 vertexNormal;
    in vec2 vertexUv;

    out vec4 fragmentColor;

    uniform sampler2D uTexture;
    uniform vec3 uLightDirection;
    uniform float uAmbient;
    uniform float uUseTexture;

    void main()
    {
        float diffuse = max(dot(normalize(vertexNormal), normalize(uLightDirection)), 0.0);

        vec4 texel = texture(uTexture, vertexUv);

        vec3 albedo = vertexColor * mix(vec3(1.0), texel.rgb, uUseTexture);

        vec3 lit = albedo * (uAmbient + (1.0 - uAmbient) * diffuse);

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

// The first line shows the texture the next block will use; the rest is
// the fixed control list. The palette opens on screen with P.

const string HudHelpBody =
    "H - SHOW/HIDE HELP\n"
    + "TAB - CAPTURE MOUSE\n"
    + "WASD - MOVE\n"
    + "Q/E - UP/DOWN\n"
    + "P - TEXTURE PALETTE\n"
    + "T - TEXTURES/COLORS\n"
    + "LEFT CLICK - PLACE\n"
    + "RIGHT CLICK - REMOVE\n"
    + "F5 - SAVE NEXT\n"
    + "F7 - DELETE MODEL\n"
    + "F9 - LOAD MODEL\n"
    + "ESC - CLOSE MENU/EDITOR";

// The one-line reminder stays on screen while the full help is hidden.

const string HudHiddenText = "H HELP";

// The palette, load list and delete list share one modal overlay.

const string PickerTitle = "SELECT TEXTURE";

const string PickerFooter =
    "UP/DOWN CHOOSE - ENTER APPLY - ESC CLOSE";

const string LoadTitle = "LOAD MODEL";

const string LoadEmptyText = "NO MODELS IN FOLDER";

const string LoadFooter = "UP/DOWN CHOOSE - ENTER LOAD - ESC CLOSE";

const string DeleteTitle = "DELETE MODEL";

const string DeleteEmptyText = "NO MODELS TO DELETE";

const string DeleteFooter =
    "UP/DOWN CHOOSE - ENTER DELETE - ESC CANCEL";

const int MaxVisibleLoadEntries = 14;

const int MaxModelNameLength = 32;

const string DefaultModelName = "model";

// Layout constants of the shared BitmapHud design grid: glyph advance,
// glyph height, and line advance, all in 1280x720 design pixels.

const float HudGlyphAdvance =
    BitmapHud.CellWidth * BitmapHud.BaseGlyphPixelScale;

const float HudGlyphHeight =
    BitmapHud.CellHeight * BitmapHud.BaseGlyphPixelScale;

const float HudLineAdvance =
    (BitmapHud.CellHeight + BitmapHud.LineGapPixels)
    * BitmapHud.BaseGlyphPixelScale;

const float MaxPitch = MathF.PI / 2.0f - 0.01f;

const float MoveSpeed = 8.0f;

const int GridHalfSize = 16;

string? folderOverride = null;

string? explicitPath = null;

var modelName = DefaultModelName;

var loadOnStart = false;

var saveOnStart = false;

var selfTest = false;

int? frameLimit = null;

double? secondsLimit = null;

for (var i = 0; i < args.Length; ++i)
{
    switch (args[i])
    {
        case "--folder":
            if (i + 1 >= args.Length)
            {
                throw new ArgumentException("--folder requires a path.");
            }

            folderOverride = args[++i];
            break;

        case "--name":
            if (i + 1 >= args.Length)
            {
                throw new ArgumentException("--name requires a model name.");
            }

            modelName = NormalizeModelName(args[++i]);
            break;

        case "--file":
            if (i + 1 >= args.Length)
            {
                throw new ArgumentException("--file requires a path.");
            }

            explicitPath = args[++i];
            break;

        case "--load":
            loadOnStart = true;

            if (i + 1 < args.Length
                && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                modelName = NormalizeModelName(args[++i]);
            }

            break;

        case "--save":
            if (i + 1 >= args.Length)
            {
                throw new ArgumentException("--save requires a model name.");
            }

            saveOnStart = true;
            modelName = NormalizeModelName(args[++i]);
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

var modelFolder = ResolveModelFolder(folderOverride);

var savePath = explicitPath
    ?? Path.Combine(modelFolder, modelName + ".gltf");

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

        try
        {
            var atlas = VoxelTextures.BuildAtlasPixels(
                VoxelTextures.FindMaterialsFolder());

            Check(
                "VoxelEditor builds the material atlas from the shared textures",
                atlas.Length
                    == VoxelTextures.AtlasWidth * VoxelTextures.AtlasHeight * 4);

            var texturedTexels = 0;

            for (var offset = 0; offset < atlas.Length; offset += 4)
            {
                if (atlas[offset] != byte.MaxValue
                    || atlas[offset + 1] != byte.MaxValue
                    || atlas[offset + 2] != byte.MaxValue)
                {
                    ++texturedTexels;
                }
            }

            Check(
                "VoxelEditor atlas holds the decoded texture pixels",
                texturedTexels > 0);

            Check(
                "VoxelEditor palette fits its atlas tiles",
                VoxelMaterials.Count <= VoxelTextures.Columns * VoxelTextures.Rows);

            // Every face UV must land inside its own material tile, not
            // in tile 0. This catches an atlas-origin omission that
            // silently paints non-first tiles white.

            var faceUvMismatch = false;

            foreach (var material in VoxelMaterials.All)
            {
                var (left, top, right, bottom) =
                    VoxelTextures.GetTileRect(material.Id);

                ReadOnlySpan<Vector2> corners =
                [
                    new(0.0f, 0.0f),
                    new(1.0f, 0.0f),
                    new(0.0f, 1.0f),
                    new(1.0f, 1.0f),
                    new(0.5f, 0.5f),
                ];

                foreach (var corner in corners)
                {
                    var uv = VoxelTextures.MapTileUv(
                        material.Id,
                        corner.X,
                        corner.Y);

                    if (uv.X < left
                        || uv.X > right
                        || uv.Y < top
                        || uv.Y > bottom)
                    {
                        faceUvMismatch = true;
                    }
                }
            }

            Check(
                "VoxelEditor maps every face UV inside its material tile",
                !faceUvMismatch);

            var namingFolder = Path.Combine(
                Path.GetTempPath(),
                $"jot-voxel-names-{Guid.NewGuid():N}");

            Directory.CreateDirectory(namingFolder);

            try
            {
                Check(
                    "F5 saves demo-check as demo-check1",
                    NextModelName("demo-check", namingFolder) == "demo-check1");

                File.WriteAllText(
                    Path.Combine(namingFolder, "demo-check1.gltf"),
                    "{}");

                Check(
                    "F5 skips an existing demo-check1 and saves demo-check2",
                    NextModelName("demo-check", namingFolder) == "demo-check2");

                Check(
                    "F5 advances an already numbered name",
                    NextModelName("demo-check2", namingFolder) == "demo-check3");

                File.WriteAllText(
                    Path.Combine(namingFolder, "keep-me.gltf"),
                    "{}");

                File.WriteAllText(
                    Path.Combine(namingFolder, "delete-me.gltf"),
                    "{}");

                DeleteModelFile(namingFolder, "delete-me");

                Check(
                    "F7 deletes only the selected model",
                    !File.Exists(Path.Combine(namingFolder, "delete-me.gltf"))
                        && File.Exists(
                            Path.Combine(namingFolder, "keep-me.gltf")));
            }
            finally
            {
                Directory.Delete(namingFolder, true);
            }

            VoxelGltfExporter.Export(path, world);

            var text = File.ReadAllText(path);

            Check(
                "VoxelEditor writes a text glTF JSON document",
                text.TrimStart().StartsWith('{')
                    && text.Contains("\"asset\"", StringComparison.Ordinal)
                    && text.Contains("\"extras\"", StringComparison.Ordinal));

            Check(
                "VoxelEditor embeds the buffer in the .gltf (no sidecar .bin)",
                text.Contains(
                    "data:application/octet-stream;base64,",
                    StringComparison.Ordinal)
                    && !File.Exists(Path.ChangeExtension(path, ".bin")));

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

Console.WriteLine($"Model folder: '{Path.GetFullPath(modelFolder)}'.");

if (saveOnStart)
{
    VoxelGltfExporter.Export(savePath, world);

    Console.WriteLine(
        $"Saved {world.Count} blocks to '{Path.GetFullPath(savePath)}'.");

    return;
}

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

var currentModelName = modelName;

var modelNames = new List<string>();

var modelIndex = 0;

var modelWindowStart = 0;

var mode = EditorMode.Edit;

var overlayFirstLineTop = 0.0f;

var overlayPanelRight = 0.0f;

SimpleRenderer? renderer = null;

IShaderProgram? voxelShader = null;

IShaderProgram? lineShader = null;

IVertexBuffer? voxelBuffer = null;

IVertexBuffer? gridBuffer = null;

IVertexBuffer? highlightBuffer = null;

IVertexBuffer? crosshairBuffer = null;

IShaderProgram? hudShader = null;

ITexture2D? hudAtlasTexture = null;

ITexture2D? materialAtlasTexture = null;

IReadOnlyDictionary<char, int>? hudCells = null;

IVertexBuffer? hudBarBuffer = null;

IVertexBuffer? hudTextBuffer = null;

IVertexBuffer? hudHintBarBuffer = null;

IVertexBuffer? hudHintTextBuffer = null;

IVertexBuffer? overlayBackdropBuffer = null;

IVertexBuffer? overlayTextBuffer = null;

IVertexBuffer? swatchBuffer = null;

var showHud = false;

var useBlockTextures = true;

var window = new SilkWindow(
    "JOT.NET Voxel Editor - TAB look, P palette, T texture toggle, F5 save, F7 delete, F9 load",
    1280,
    720);

// Controls are drawn on screen by the shared HUD; H shows the full
// help and leaves a one-line reminder visible while it is hidden.

Console.WriteLine(
    "Controls are hidden by default; press H to show the on-screen help.");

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

        hudCells = BitmapHud.CreateCells();

        var hudAtlasPixels = BitmapHud.BuildAtlasPixels(
            hudCells,
            out var hudAtlasWidth,
            out var hudAtlasHeight);

        hudAtlasTexture = renderer.CreateTexture(
            hudAtlasWidth,
            hudAtlasHeight,
            hudAtlasPixels);

        // One atlas holds every material texture, so the whole voxel mesh
        // draws in a single call with one bind.

        materialAtlasTexture = renderer.CreateTexture(
            VoxelTextures.AtlasWidth,
            VoxelTextures.AtlasHeight,
            VoxelTextures.BuildAtlasPixels(
                VoxelTextures.FindMaterialsFolder()));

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

        RefreshHelp();

        BuildSwatchBuffer();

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

    var hudScale = BitmapHud.Scale(
        currentWindow.Width,
        currentWindow.Height);

    totalSeconds += deltaTime;

    (Int3 Cell, Int3 Normal)? target = null;

    var closeRequested = false;

    if (mode == EditorMode.Edit)
    {
        // Capture toggle: Tab always works; a click on an uncaptured
        // window also captures so mouse look does not require finding
        // the key first. Captured motion is a relative look delta.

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

        // The palette is a modal screen opened with P. T toggles between
        // textured and flat-colored blocks, F5 saves the next increment
        // of the current model name, and F9 lists the models in the save
        // folder.

        if (keyboard.WasKeyPressed(KeyCode.P))
        {
            ReleaseMouse(mouse);

            OpenTexturePicker();
        }
        else if (keyboard.WasKeyPressed(KeyCode.T))
        {
            useBlockTextures = !useBlockTextures;

            RefreshHelp();

            Console.WriteLine(
                useBlockTextures
                    ? "Block display: textures."
                    : "Block display: colors.");
        }
        else if (keyboard.WasKeyPressed(KeyCode.F5))
        {
            SaveNextModel();
        }
        else if (keyboard.WasKeyPressed(KeyCode.F7))
        {
            ReleaseMouse(mouse);

            OpenDeletePrompt();
        }
        else if (keyboard.WasKeyPressed(KeyCode.F9))
        {
            ReleaseMouse(mouse);

            OpenLoadPrompt();
        }

        if (mode == EditorMode.Edit)
        {
            camera.Transform.Rotation = Quaternion.CreateFromYawPitchRoll(
                yaw,
                pitch,
                0.0f);

            // Flying movement: horizontal WASD relative to the view
            // direction, vertical SPACE/SHIFT.

            var forward = camera.Transform.Forward;

            forward.Y = 0.0f;

            if (forward.LengthSquared() > 0.000001f)
            {
                forward = Vector3.Normalize(forward);
            }

            var right = Vector3.Normalize(
                Vector3.Cross(forward, Vector3.UnitY));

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

            if (keyboard.IsKeyPressed(KeyCode.Q))
            {
                movement += Vector3.UnitY;
            }

            if (keyboard.IsKeyPressed(KeyCode.E))
            {
                movement -= Vector3.UnitY;
            }

            if (movement.LengthSquared() > 0.000001f)
            {
                camera.Transform.Position += Vector3.Normalize(movement)
                    * MoveSpeed
                    * (float)deltaTime;
            }

            // Center-screen pick against the sparse grid. The hit cell
            // and the entered face normal decide which cell is placed or
            // removed.

            var ray = new Ray(
                camera.Transform.Position,
                camera.Transform.Forward);

            target = PickBlock(world, ray);

            if (mouse.WasButtonPressed(MouseButton.Left))
            {
                if (!mouse.IsCursorCaptured)
                {
                    mouse.IsCursorCaptured = true;

                    lastMousePosition = mouse.Position;

                    Console.WriteLine(
                        "Mouse captured; press TAB to release.");
                }
                else if (target is { } hit)
                {
                    var placement = hit.Cell + hit.Normal;

                    var material = VoxelMaterials.All[
                        selectedMaterialIndex];

                    if (world.Set(placement, material.Id))
                    {
                        worldDirty = true;

                        Console.WriteLine(
                            $"Placed {material.Name} at {placement}.");
                    }
                    else
                    {
                        Console.WriteLine(
                            $"Cell {placement} is already occupied.");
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

            if (keyboard.WasKeyPressed(KeyCode.Escape))
            {
                // No submenu is open, so Escape closes the editor. While
                // the palette or load picker is open, its own branch
                // handles Escape and only dismisses that panel.

                closeRequested = true;
            }
        }
    }
    else if (mode == EditorMode.TexturePicker)
    {
        // The palette moves with the wheel or the arrow keys, and a
        // click on a swatch row applies that texture immediately.

        if (mouse.WheelDelta.Y != 0.0f)
        {
            SetSelectedMaterial(
                selectedMaterialIndex
                + (mouse.WheelDelta.Y > 0.0f ? 1 : -1));
        }

        if (keyboard.WasKeyPressed(KeyCode.Up))
        {
            SetSelectedMaterial(selectedMaterialIndex - 1);
        }

        if (keyboard.WasKeyPressed(KeyCode.Down))
        {
            SetSelectedMaterial(selectedMaterialIndex + 1);
        }

        if (mouse.WasButtonPressed(MouseButton.Left))
        {
            var row = PickOverlayRow(
                mouse,
                hudScale,
                VoxelMaterials.Count);

            if (row >= 0)
            {
                SetSelectedMaterial(row);

                mode = EditorMode.Edit;
            }
        }

        if (mode == EditorMode.TexturePicker
            && (keyboard.WasKeyPressed(KeyCode.Enter)
                || keyboard.WasKeyPressed(KeyCode.P)
                || keyboard.WasKeyPressed(KeyCode.Escape)))
        {
            mode = EditorMode.Edit;
        }
    }
    else if (mode is EditorMode.LoadPicker or EditorMode.DeletePicker)
    {
        var pickerMode = mode;

        var deleting = pickerMode == EditorMode.DeletePicker;

        var visible = Math.Min(modelNames.Count, MaxVisibleLoadEntries);

        var changed = false;

        if (modelNames.Count == 0)
        {
            if (keyboard.WasKeyPressed(KeyCode.Escape))
            {
                mode = EditorMode.Edit;
            }
        }
        else
        {
            if (keyboard.WasKeyPressed(KeyCode.Up))
            {
                modelIndex = (modelIndex - 1 + modelNames.Count)
                    % modelNames.Count;

                changed = true;
            }

            if (keyboard.WasKeyPressed(KeyCode.Down))
            {
                modelIndex = (modelIndex + 1) % modelNames.Count;

                changed = true;
            }

            if (mouse.WheelDelta.Y != 0.0f)
            {
                modelIndex = (modelIndex
                    + (mouse.WheelDelta.Y > 0.0f ? -1 : 1)
                    + modelNames.Count)
                    % modelNames.Count;

                changed = true;
            }

            if (changed)
            {
                ShowOverlay(
                    BuildModelPromptText(pickerMode),
                    ModelHighlightLine());
            }

            if (mouse.WasButtonPressed(MouseButton.Left))
            {
                var row = PickOverlayRow(mouse, hudScale, visible);

                if (row >= 0)
                {
                    modelIndex = modelWindowStart + row;

                    if (deleting)
                    {
                        CommitDelete();
                    }
                    else
                    {
                        CommitLoad();
                    }
                }
            }

            if (mode == pickerMode
                && keyboard.WasKeyPressed(KeyCode.Enter))
            {
                if (deleting)
                {
                    CommitDelete();
                }
                else
                {
                    CommitLoad();
                }
            }
            else if (mode == pickerMode
                && keyboard.WasKeyPressed(KeyCode.Escape))
            {
                mode = EditorMode.Edit;
            }
        }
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

        voxelShader.SetUniform(
            "uUseTexture",
            useBlockTextures ? 1.0f : 0.0f);

        renderer.DrawTriangles(
            voxelBuffer,
            voxelShader,
            "uViewProjection",
            viewProjection,
            materialAtlasTexture!,
            "uTexture");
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
    // and depth testing suspended. While a palette or prompt is open it
    // replaces the help screen.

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

    if (mode == EditorMode.Edit)
    {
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
    }
    else
    {
        // Dim the scene, then the panel and row highlight, then the
        // texture swatches, then the text.

        renderer.DrawTriangles(
            overlayBackdropBuffer!,
            hudShader!,
            "uViewProjection",
            hudTransform,
            hudAtlasTexture!,
            "uTexture");

        if (mode == EditorMode.TexturePicker)
        {
            renderer.DrawTriangles(
                swatchBuffer!,
                hudShader!,
                "uViewProjection",
                hudTransform,
                materialAtlasTexture!,
                "uTexture");
        }

        renderer.DrawTriangles(
            overlayTextBuffer!,
            hudShader!,
            "uViewProjection",
            hudTransform,
            hudAtlasTexture!,
            "uTexture");
    }

    renderer.SetBlending(false);

    renderer.SetDepthTest(true);

    ++frameCount;

    if (closeRequested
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

// The help screen starts with the texture the next block will use, so
// the current palette choice is always visible.

void RefreshHelp()
{
    var text =
        "TEXTURE: "
        + ToHudText(VoxelMaterials.All[selectedMaterialIndex].Name)
        + "\n"
        + HudHelpBody;

    hudBarBuffer?.Dispose();

    hudTextBuffer?.Dispose();

    hudBarBuffer = renderer!.CreateVertexBuffer(
        new Mesh(
            "hud bar",
            BitmapHud.BuildBarVertices(
                text,
                BitmapHud.DesignWidth,
                BitmapHud.DesignHeight)));

    hudTextBuffer = renderer.CreateVertexBuffer(
        new Mesh(
            "hud text",
            BitmapHud.BuildTextVertices(
                text,
                hudCells!,
                BitmapHud.DesignWidth,
                BitmapHud.DesignHeight)));
}

// Palette selection lives on screen instead of on the number keys.

void SetSelectedMaterial(int index)
{
    var count = VoxelMaterials.Count;

    selectedMaterialIndex = ((index % count) + count) % count;

    Console.WriteLine(
        $"Texture: {VoxelMaterials.All[selectedMaterialIndex].Name}.");

    RefreshHelp();

    if (mode == EditorMode.TexturePicker)
    {
        OpenTexturePicker();
    }
}

void OpenTexturePicker()
{
    mode = EditorMode.TexturePicker;

    var lines = new List<string> { PickerTitle };

    for (var index = 0; index < VoxelMaterials.Count; ++index)
    {
        var material = VoxelMaterials.All[index];

        var number = index < 10 ? "0" + index : index.ToString();

        lines.Add(
            (index == selectedMaterialIndex ? "| " : "  ")
            + number
            + " "
            + ToHudText(material.Name));
    }

    lines.Add(PickerFooter);

    ShowOverlay(
        string.Join('\n', lines),
        1 + selectedMaterialIndex);
}

void RefreshModelNames()
{
    modelNames = Directory.Exists(modelFolder)
        ? Directory.EnumerateFiles(modelFolder, "*.gltf")
            .Select(Path.GetFileNameWithoutExtension)
            .Where(name => !string.IsNullOrEmpty(name))
            .Select(name => name!)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToList()
        : [];
}

void OpenLoadPrompt()
{
    mode = EditorMode.LoadPicker;

    RefreshModelNames();

    modelIndex = 0;

    ShowOverlay(
        BuildModelPromptText(mode),
        modelNames.Count == 0 ? -1 : ModelHighlightLine());
}

void OpenDeletePrompt()
{
    mode = EditorMode.DeletePicker;

    RefreshModelNames();

    modelIndex = 0;

    ShowOverlay(
        BuildModelPromptText(mode),
        modelNames.Count == 0 ? -1 : ModelHighlightLine());
}

// Bakes the dim backdrop, the panel bar, an optional row highlight and
// the text into HUD clip-space quads. Every panel shares this layout,
// which is why the swatch column and the click test agree.

void ShowOverlay(string text, int highlightLine)
{
    var lines = text.Split('\n');

    var longestLine = 0;

    foreach (var line in lines)
    {
        longestLine = Math.Max(longestLine, line.Length);
    }

    var firstLineTop = BitmapHud.DesignHeight
        - 36.0f
        - (lines.Length - 1) * HudLineAdvance;

    var panelLeft = 6.0f;

    var panelRight = 12.0f + longestLine * HudGlyphAdvance + 12.0f;

    var panelTop = firstLineTop - 4.0f;

    var panelBottom = firstLineTop
        + (lines.Length - 1) * HudLineAdvance
        + HudGlyphHeight
        + 4.0f;

    overlayFirstLineTop = firstLineTop;

    overlayPanelRight = panelRight;

    var vertices = new List<float>();

    AppendHudQuad(
        vertices,
        0,
        0,
        BitmapHud.DesignWidth,
        BitmapHud.DesignHeight,
        BitmapHud.BarU,
        BitmapHud.BarV,
        BitmapHud.BarU,
        BitmapHud.BarV);

    AppendHudQuad(
        vertices,
        panelLeft,
        panelTop,
        panelRight,
        panelBottom,
        BitmapHud.BarU,
        BitmapHud.BarV,
        BitmapHud.BarU,
        BitmapHud.BarV);

    if (highlightLine >= 0 && highlightLine < lines.Length)
    {
        var top = firstLineTop + highlightLine * HudLineAdvance - 3.0f;

        AppendHudQuad(
            vertices,
            panelLeft,
            top,
            panelRight,
            top + HudGlyphHeight + 6.0f,
            BitmapHud.BarU,
            BitmapHud.BarV,
            BitmapHud.BarU,
            BitmapHud.BarV);
    }

    overlayBackdropBuffer?.Dispose();

    overlayTextBuffer?.Dispose();

    overlayBackdropBuffer = renderer!.CreateVertexBuffer(
        new Mesh("overlay backdrop", vertices.ToArray()));

    overlayTextBuffer = renderer.CreateVertexBuffer(
        new Mesh(
            "overlay text",
            BitmapHud.BuildTextVertices(
                text,
                hudCells!,
                BitmapHud.DesignWidth,
                BitmapHud.DesignHeight)));
}

// One swatch per palette row, aligned with the material list lines.

void BuildSwatchBuffer()
{
    var longestItem = 0;

    foreach (var material in VoxelMaterials.All)
    {
        longestItem = Math.Max(longestItem, 4 + material.Name.Length);
    }

    var swatchLeft = 12.0f
        + longestItem * HudGlyphAdvance
        + 12.0f;

    var lineCount = 2 + VoxelMaterials.Count;

    var firstLineTop = BitmapHud.DesignHeight
        - 36.0f
        - (lineCount - 1) * HudLineAdvance;

    var vertices = new List<float>();

    for (var index = 0; index < VoxelMaterials.Count; ++index)
    {
        var material = VoxelMaterials.All[index];

        var top = firstLineTop
            + (1 + index) * HudLineAdvance
            + 0.5f;

        var tile = VoxelTextures.GetTileRect(material.Id);

        AppendHudQuad(
            vertices,
            swatchLeft,
            top,
            swatchLeft + 26.0f,
            top + 26.0f,
            tile.U0,
            tile.V0,
            tile.U1,
            tile.V1);
    }

    swatchBuffer?.Dispose();

    swatchBuffer = renderer!.CreateVertexBuffer(
        new Mesh("texture swatches", vertices.ToArray()));
}

string BuildModelPromptText(EditorMode pickerMode)
{
    var deleting = pickerMode == EditorMode.DeletePicker;

    var title = deleting ? DeleteTitle : LoadTitle;

    var emptyText = deleting ? DeleteEmptyText : LoadEmptyText;

    var footer = deleting ? DeleteFooter : LoadFooter;

    var lines = new List<string> { title };

    if (modelNames.Count == 0)
    {
        lines.Add(emptyText);
        lines.Add("ESC - CLOSE");

        return string.Join('\n', lines);
    }

    var visible = Math.Min(modelNames.Count, MaxVisibleLoadEntries);

    modelWindowStart = Math.Clamp(
        modelIndex - visible / 2,
        0,
        modelNames.Count - visible);

    for (var offset = 0; offset < visible; ++offset)
    {
        var index = modelWindowStart + offset;

        lines.Add(
            (index == modelIndex ? "| " : "  ")
            + ToHudText(modelNames[index]));
    }

    lines.Add(footer);

    return string.Join('\n', lines);
}

int ModelHighlightLine()
{
    var visible = Math.Min(modelNames.Count, MaxVisibleLoadEntries);

    return 1 + (modelIndex - modelWindowStart);
}

void SaveNextModel()
{
    var name = NextModelName(currentModelName, modelFolder);

    var path = Path.Combine(modelFolder, name + ".gltf");

    VoxelGltfExporter.Export(path, world);

    currentModelName = name;

    Console.WriteLine(
        $"Saved {world.Count} blocks to '{Path.GetFullPath(path)}'.");
}

void CommitLoad()
{
    if (modelNames.Count == 0)
    {
        return;
    }

    modelIndex = Math.Clamp(modelIndex, 0, modelNames.Count - 1);

    var name = modelNames[modelIndex];

    var path = Path.Combine(modelFolder, name + ".gltf");

    world = VoxelGltfImporter.Load(path);

    worldDirty = true;

    currentModelName = name;

    mode = EditorMode.Edit;

    Console.WriteLine(
        $"Loaded {world.Count} blocks from '{Path.GetFullPath(path)}'.");
}

void CommitDelete()
{
    if (modelNames.Count == 0)
    {
        return;
    }

    modelIndex = Math.Clamp(modelIndex, 0, modelNames.Count - 1);

    var name = modelNames[modelIndex];

    var path = Path.Combine(modelFolder, name + ".gltf");

    DeleteModelFile(modelFolder, name);

    mode = EditorMode.Edit;

    Console.WriteLine(
        $"Deleted model '{Path.GetFullPath(path)}'.");
}

// Modal screens use the visible cursor, so opening one releases the
// captured mouse first.

void ReleaseMouse(IMouse input)
{
    if (!input.IsCursorCaptured)
    {
        return;
    }

    input.IsCursorCaptured = false;

    Console.WriteLine("Mouse released.");
}

// Maps a click in design space onto one overlay row (0 is the first
// item line, below the title).

int PickOverlayRow(IMouse input, float hudScale, int rowCount)
{
    if (hudScale <= 0.0f)
    {
        return -1;
    }

    var designX = input.Position.X / hudScale;

    var designY = input.Position.Y / hudScale;

    if (designX < 0.0f || designX > overlayPanelRight)
    {
        return -1;
    }

    for (var row = 0; row < rowCount; ++row)
    {
        var top = overlayFirstLineTop
            + (row + 1) * HudLineAdvance
            - 4.0f;

        if (designY >= top && designY < top + HudLineAdvance)
        {
            return row;
        }
    }

    return -1;
}

// The starter layout gives the editor a ground plane and a few textures
// to look at; every block is ordinary grid data and can be removed
// again.

static VoxelWorld CreateStarterWorld()
{
    var world = new VoxelWorld();

    for (var x = -5; x <= 5; ++x)
    {
        for (var z = -5; z <= 5; ++z)
        {
            world.Set(new Int3(x, 0, z), 3);
        }
    }

    for (var y = 1; y <= 3; ++y)
    {
        world.Set(new Int3(-4, y, -4), 13);
    }

    for (var x = 3; x <= 4; ++x)
    {
        for (var y = 1; y <= 2; ++y)
        {
            for (var z = 3; z <= 4; ++z)
            {
                world.Set(new Int3(x, y, z), 5);
            }
        }
    }

    world.Set(new Int3(0, 1, 0), 14);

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

// One solid or textured HUD quad in 1280x720 design space, top-left
// origin. Corner order matches the shared HUD builder.

static void AppendHudQuad(
    List<float> vertices,
    float left,
    float top,
    float right,
    float bottom,
    float u0,
    float v0,
    float u1,
    float v1)
{
    var x0 = left / (BitmapHud.DesignWidth * 0.5f) - 1.0f;

    var x1 = right / (BitmapHud.DesignWidth * 0.5f) - 1.0f;

    var y0 = 1.0f - top / (BitmapHud.DesignHeight * 0.5f);

    var y1 = 1.0f - bottom / (BitmapHud.DesignHeight * 0.5f);

    (float X, float Y, float U, float V)[] corners =
    [
        (x0, y0, u0, v0),
        (x1, y0, u1, v0),
        (x1, y1, u1, v1),
        (x0, y1, u0, v1),
    ];

    int[] order = [0, 1, 2, 0, 2, 3];

    foreach (var index in order)
    {
        vertices.Add(corners[index].X);
        vertices.Add(corners[index].Y);
        vertices.Add(0.0f);

        vertices.Add(1.0f);
        vertices.Add(1.0f);
        vertices.Add(1.0f);

        vertices.Add(0.0f);
        vertices.Add(0.0f);
        vertices.Add(1.0f);

        vertices.Add(corners[index].U);
        vertices.Add(corners[index].V);
    }
}

// Model names are lowercase letters, digits and minus, so they are
// always safe to use as file names under the save folder.

static string NormalizeModelName(string? value)
{
    var builder = new System.Text.StringBuilder();

    foreach (var character in value ?? string.Empty)
    {
        if (builder.Length >= MaxModelNameLength)
        {
            break;
        }

        if (character is >= 'a' and <= 'z'
            or >= 'A' and <= 'Z'
            or >= '0' and <= '9')
        {
            builder.Append(char.ToLowerInvariant(character));
        }
        else if (character is '-' or '_' or ' ')
        {
            builder.Append('-');
        }
    }

    var name = builder.ToString().Trim('-');

    return name.Length == 0 ? DefaultModelName : name;
}

// F5 saves the next increment of the current model name: a name that
// already ends in digits advances that number (demo-check1 ->
// demo-check2), and any other name gains a 1 (demo-check ->
// demo-check1). Existing files are skipped so a save never overwrites a
// model that is already in the folder.

// Deletes exactly the named model; every other file in the folder is
// left untouched.

static void DeleteModelFile(string folder, string name)
{
    File.Delete(Path.Combine(folder, name + ".gltf"));
}

static string NextModelName(string? current, string folder)
{
    var normalized = NormalizeModelName(current);

    var digitStart = normalized.Length;

    while (digitStart > 0 && char.IsAsciiDigit(normalized[digitStart - 1]))
    {
        --digitStart;
    }

    var baseName = normalized[..digitStart];

    var number = 1;

    if (digitStart < normalized.Length
        && int.TryParse(normalized[digitStart..], out var parsed)
        && parsed < int.MaxValue)
    {
        number = parsed + 1;
    }

    if (baseName.Length == 0)
    {
        baseName = DefaultModelName;

        number = 1;
    }

    while (File.Exists(
        Path.Combine(
            folder,
            baseName + number.ToString() + ".gltf")))
    {
        ++number;
    }

    return baseName + number.ToString();
}

// Uppercases and maps characters the bitmap font cannot draw (names in
// the folder can come from anywhere) onto a dash.

static string ToHudText(string? value)
{
    var text = (value ?? string.Empty).ToUpperInvariant();

    var characters = new char[text.Length];

    for (var index = 0; index < text.Length; ++index)
    {
        var character = text[index];

        characters[index] = character == ' '
            || BitmapHud.Charset.Contains(character)
            ? character
            : '-';
    }

    return new string(characters);
}

// The editor saves into one folder beside the other model assets, so
// written files are easy to find and can be loaded again later.

static string ResolveModelFolder(string? overrideFolder)
{
    if (!string.IsNullOrWhiteSpace(overrideFolder))
    {
        return Path.GetFullPath(overrideFolder);
    }

    var assetsFolder = Path.GetFullPath(
        Path.Combine(
            VoxelTextures.FindMaterialsFolder(),
            "..",
            ".."));

    return Path.Combine(assetsFolder, "models", "voxel");
}

// The editor is always in exactly one of these modes; each mode owns
// its input and its on-screen panel.

internal enum EditorMode
{
    Edit,
    TexturePicker,
    LoadPicker,
    DeletePicker,
}
