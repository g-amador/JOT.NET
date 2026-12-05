// The JOT.NET Core Template validation program (AI.md success criteria);
// currently at Step 8 (Core Template closure). The C key cycles the
// orbit view, a grass-level cow-side view, a near-top-down view, two
// Duke-following views and a Duke-following top-down view; the
// view-projection, sky containers and audio listener all follow the
// active camera.

using JOT.Core.Audio;
using JOT.Core.Math.Geometry;
using JOT.Core.Math.Geometry.Intersections;
using JOT.Core.Math.Transformations;
using JOT.Core.Rendering.Cameras;
using JOT.Core.Rendering.Hud;
using JOT.Core.Rendering.Lights;
using JOT.Core.Rendering.Meshes;
using JOT.Core.Rendering.Renderers;
using JOT.Core.Rendering.Sky;
using JOT.Infrastructure.Assimp.Importing;
using JOT.Infrastructure.Silk.Audio;
using JOT.Infrastructure.Silk.Graphics;
using JOT.Infrastructure.Silk.Input;
using JOT.Infrastructure.Silk.Windowing;
using System.Collections.Concurrent;
using System.Numerics;

// The textured scene uses the fixed interleaved vertex layout from
// Mesh: position (3), color (3), normal (3), uv (2).

const string VertexShaderSource = """
    #version 330 core

    layout (location = 0) in vec3 position;
    layout (location = 1) in vec3 color;
    layout (location = 2) in vec3 normal;
    layout (location = 3) in vec2 uv;

    uniform mat4 uViewProjection;
    uniform mat4 uModel;
    uniform mat4 uLightViewProj;

    out vec3 vertexColor;
    out vec2 vertexUv;
    out vec3 vertexNormal;
    out vec4 vertexShadowPosition;

    void main()
    {
        vertexColor = color;
        vertexUv = uv;
        vertexNormal = normal;

        vec4 worldPosition = uModel * vec4(position, 1.0);

        vertexShadowPosition = uLightViewProj * worldPosition;

        gl_Position = uViewProjection * worldPosition;
    }
    """;

const string FragmentShaderSource = """
    #version 330 core

    in vec3 vertexColor;
    in vec2 vertexUv;
    in vec3 vertexNormal;
    in vec4 vertexShadowPosition;

    out vec4 fragmentColor;

    uniform sampler2D uTexture;
    uniform sampler2D uShadowMap;
    uniform vec3 uLightDirection;
    uniform vec3 uLightColor;
    uniform float uAmbient;

    void main()
    {
        float diffuse = max(dot(normalize(vertexNormal), uLightDirection), 0.0);

        vec3 shadowCoords = vertexShadowPosition.xyz / vertexShadowPosition.w;

        shadowCoords = shadowCoords * 0.5 + 0.5;

        float shadowFactor = 1.0;

        if (shadowCoords.x > 0.0 && shadowCoords.x < 1.0 &&
            shadowCoords.y > 0.0 && shadowCoords.y < 1.0)
        {
            float occluderDepth = texture(uShadowMap, shadowCoords.xy).r;

            if (occluderDepth < shadowCoords.z - 0.003)
            {
                shadowFactor = 0.0;
            }
        }

        vec3 light = uLightColor * (uAmbient + diffuse * shadowFactor);

        fragmentColor = texture(uTexture, vertexUv) * vec4(vertexColor, 1.0) * vec4(light, 1.0);
    }
    """;

// The sky dome program is unlit and shadow-free: the panorama is the
// background, so lighting or a stale shadow lookup must never darken or
// hide it.

const string SkyDomeVertexShaderSource = """
    #version 330 core

    layout (location = 0) in vec3 position;
    layout (location = 1) in vec3 color;
    layout (location = 2) in vec3 normal;
    layout (location = 3) in vec2 uv;

    uniform mat4 uViewProjection;
    uniform mat4 uModel;

    out vec2 vertexUv;

    void main()
    {
        vertexUv = uv;

        gl_Position = uViewProjection * (uModel * vec4(position, 1.0));
    }
    """;

const string SkyDomeFragmentShaderSource = """
    #version 330 core

    in vec2 vertexUv;

    out vec4 fragmentColor;

    uniform sampler2D uTexture;

    void main()
    {
        fragmentColor = texture(uTexture, vertexUv);
    }
    """;

const string ShadowVertexShaderSource = """
    #version 330 core

    layout (location = 0) in vec3 position;

    uniform mat4 transform;

    void main()
    {
        gl_Position = transform * vec4(position, 1.0);
    }
    """;

const string ShadowFragmentShaderSource = """
    #version 330 core

    out vec4 fragmentColor;

    void main()
    {
        fragmentColor = vec4(1.0);
    }
    """;

// The container program draws white wireframe containers: position and
// color only, spanning the fixed vertex layout.

const string ContainerVertexShaderSource = """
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

const string ContainerFragmentShaderSource = """
    #version 330 core

    in vec3 vertexColor;

    out vec4 fragmentColor;

    void main()
    {
        fragmentColor = vec4(vertexColor, 1.0);
    }
    """;

// The HUD program draws the on-screen key options help: quads arrive
// pre-projected in clip space (the two-dimensional positions are baked
// onto the fixed vertex layout) and the fragment outputs the atlas
// color with its alpha; blending mixes it over the scene.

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

// HUD: the shared code-generated bitmap font (JOT.Core.Rendering.Hud)
// bakes the 5x7 glyphs plus a translucent bar. Text and bar vertices
// are built in 1280x720 design space and transformed per frame with a
// uniform scale, so resizing never stretches the glyphs. Unknown
// characters fail loudly inside the shared builder.

const string HudCharset = BitmapHud.Charset;

const string HudHelpText =
    "CONTROLS\n"
    + "H - HIDES THIS HELP\n"
    + "8/9/0 - TEXTURES/WIRE/CONTAINERS\n"
    + "V - DUKE CONTAINER\n"
    + "B - SKY DOME/BOX\n"
    + "G - BOX SAND/GRASS FLOOR\n"
    + "1 - ROTATE SKY FLOOR\n"
    + "2 - ROTATE SKY CEILING\n"
    + "3 - SWAP LEFT/RIGHT WALLS\n"
    + "4 - SWAP FRONT/BACK WALLS\n"
    + "C - CAMERA   Q/E - ZOOM\n"
    + "W/S - FORWARD/BACK\n"
    + "A/D - SIDESTEP\n"
    + "Z/X - DUKE UP/DOWN\n"
    + "F - DUKE HEIGHT 0\n"
    + "O - DUKE TO ORIGIN\n"
    + "MOUSE - LOOK OR DUKE FOLLOWS\n"
    + "SPACE - BOOM AT CONE\n"
    + "ESC - CLOSES";

// When the help is hidden a one-line reminder stays on screen so the
// help can be brought back without guessing.

const string HudHiddenText = "H HELP";

const float HudDesignWidth = 1280.0f;

const float HudDesignHeight = 720.0f;

// The scenario floor height and the sky box's edge length. The box
// geometry spans 0..SkyBoxSize in its own space and is placed with its
// bottom on the floor, so the walls and ceiling rise from the floor.
// The wall images were authored for a 200-unit-tall cube, so the box
// is 200 tall and the panorama maps floor-to-ceiling across it.

const float ScenarioFloorHeight = 0.0f;

const float SkyBoxSize = 200.0f;

// Duke may approach each box wall to within five units. The box is
// centred on X/Z and spans +/-SkyBoxSize/2, so the walkable limit is
// SkyBoxSize/2 - SkyBoxWalkMargin.

const float SkyBoxWalkMargin = 5.0f;

// The sky dome is a fixed world object with this radius. Duke may walk
// to within five units of its wall, so the walkable radius is
// SkyDomeRadius - 5. Keeping the dome fixed (instead of centred on the
// camera) keeps its horizon aligned with the floor at y = 0.

const float SkyDomeRadius = 60.0f;

const float SkyDomeWalkMargin = 5.0f;

// The sky box panorama is static. Keys 1-4 adjust the individual face
// images (floor, ceiling, left/right, front/back) so a set whose faces
// do not line up can be corrected at runtime.

float HudScale(
    float viewportWidth,
    float viewportHeight)
{
    return BitmapHud.Scale(viewportWidth, viewportHeight);
}

byte[] BuildHudAtlasPixels(
    IReadOnlyDictionary<char, int> cellsByCharacter,
    out int atlasWidth,
    out int atlasHeight)
{
    return BitmapHud.BuildAtlasPixels(
        cellsByCharacter,
        out atlasWidth,
        out atlasHeight);
}

float[] BuildHudTextVertices(
    string text,
    IReadOnlyDictionary<char, int> cellsByCharacter,
    float viewportWidth,
    float viewportHeight)
{
    return BitmapHud.BuildTextVertices(
        text,
        cellsByCharacter,
        viewportWidth,
        viewportHeight);
}

float[] BuildHudBarVertices(
    string text,
    float viewportWidth,
    float viewportHeight)
{
    return BitmapHud.BuildBarVertices(
        text,
        viewportWidth,
        viewportHeight);
}
// The sky box draws through its own program: the direction from the
// camera to each vertex is sampled by the cube map.

const string SkyBoxVertexShaderSource = """
    #version 330 core

    layout (location = 0) in vec3 position;

    uniform mat4 transform;

    // The sampling point in the box's local space. The box is a fixed
    // world object whose bottom sits on the floor, and the point is its
    // centre, so each side face maps across the full wall height: the
    // image horizon is at mid-height, with ground below and sky above.
    // The point does not move with the camera, so camera movement
    // leaves the sky in place.
    uniform vec3 uSkyCenter;

    out vec3 skyDirection;

    void main()
    {
        skyDirection = position - uSkyCenter;

        gl_Position = transform * vec4(position, 1.0);
    }
    """;

const string SkyBoxFragmentShaderSource = """
    #version 330 core

    in vec3 skyDirection;

    out vec4 fragmentColor;

    uniform samplerCube uSky;

    void main()
    {
        fragmentColor = texture(uSky, normalize(skyDirection));
    }
    """;

// Procedural ground plane centered on the origin. The caller states how
// many texture repeats span the plane, so the grass can keep its fine
// tiling while the sky box floor maps its image once.

float[] CreateGroundVertices(
    float halfSize,
    float uvTiles)
{
    const int stride = Mesh.ComponentsPerVertex;

    var vertices = new float[6 * stride];

    float[,] corners =
    {
        { -halfSize, -halfSize },
        { halfSize, -halfSize },
        { halfSize, halfSize },
        { -halfSize, halfSize },
    };

    // Two triangles, corners ordered counter-clockwise when viewed
    // from above (+Y), with rows: position, color, normal, uv.

    int[] indices =
    {
        0, 1, 2,
        0, 2, 3,
    };

    for (var i = 0; i < indices.Length; ++i)
    {
        var corner = indices[i];

        vertices[i * stride + 0] = corners[corner, 0];
        vertices[i * stride + 1] = 0.0f;
        vertices[i * stride + 2] = corners[corner, 1];

        vertices[i * stride + 3] = 1.0f;
        vertices[i * stride + 4] = 1.0f;
        vertices[i * stride + 5] = 1.0f;

        vertices[i * stride + 6] = 0.0f;
        vertices[i * stride + 7] = 1.0f;
        vertices[i * stride + 8] = 0.0f;

        vertices[i * stride + 9] = (corners[corner, 0] / halfSize + 1.0f) * 0.5f * uvTiles;
        vertices[i * stride + 10] = (1.0f - (corners[corner, 1] / halfSize + 1.0f) * 0.5f) * uvTiles;
    }

    return vertices;
}

// Rotates RGBA pixels 90 degrees clockwise. The old (x, y) lands at
// (width - 1 - y, x) in the rotated image, which turns the top edge
// into the right edge. The down sky face needs this turn so the sand
// floor lines up with the walls.

byte[] RotateImage90Clockwise(
    byte[] pixels,
    int width,
    int height)
{
    const int Channels = 4;

    var rotated = new byte[pixels.Length];

    for (var y = 0; y < height; ++y)
    {
        for (var x = 0; x < width; ++x)
        {
            var source = ((y * width) + x) * Channels;

            var targetX = width - 1 - y;

            var targetY = x;

            var target = ((targetY * height) + targetX) * Channels;

            rotated[target + 0] = pixels[source + 0];
            rotated[target + 1] = pixels[source + 1];
            rotated[target + 2] = pixels[source + 2];
            rotated[target + 3] = pixels[source + 3];
        }
    }

    return rotated;
}

// Rotates RGBA pixels 90 degrees counter-clockwise. The old (x, y)
// lands at (y, width - 1 - x) in the rotated image, which turns the
// right edge into the top edge. The up sky face needs this turn so the
// ceiling image lines up with the panorama.

byte[] RotateImage90CounterClockwise(
    byte[] pixels,
    int width,
    int height)
{
    const int Channels = 4;

    var rotated = new byte[pixels.Length];

    for (var y = 0; y < height; ++y)
    {
        for (var x = 0; x < width; ++x)
        {
            var source = ((y * width) + x) * Channels;

            var targetX = y;

            var targetY = width - 1 - x;

            var target = ((targetY * height) + targetX) * Channels;

            rotated[target + 0] = pixels[source + 0];
            rotated[target + 1] = pixels[source + 1];
            rotated[target + 2] = pixels[source + 2];
            rotated[target + 3] = pixels[source + 3];
        }
    }

    return rotated;
}

// Unprojects a window-space pointer position through a camera and
// intersects the ray with a horizontal plane at the given height. The
// overhead and external views use this to turn Duke toward the point
// under the pointer, which lets the pointer circle him through a full
// rotation. Returns false when the ray misses (sky, or a degenerate
// camera).

bool TryGetPointerGroundPoint(
    PerspectiveCamera camera,
    Vector2 pointer,
    int viewportWidth,
    int viewportHeight,
    float planeY,
    out Vector3 hit)
{
    hit = default;

    var viewProjection = camera.ViewMatrix * camera.ProjectionMatrix;

    if (!Matrix4x4.Invert(viewProjection, out var inverse))
    {
        return false;
    }

    var ndcX = pointer.X / MathF.Max(1.0f, viewportWidth) * 2.0f - 1.0f;
    var ndcY = 1.0f - pointer.Y / MathF.Max(1.0f, viewportHeight) * 2.0f;

    var near = Vector4.Transform(new Vector4(ndcX, ndcY, 0.0f, 1.0f), inverse);
    var far = Vector4.Transform(new Vector4(ndcX, ndcY, 1.0f, 1.0f), inverse);

    if (MathF.Abs(near.W) < 1e-9f || MathF.Abs(far.W) < 1e-9f)
    {
        return false;
    }

    near /= near.W;
    far /= far.W;

    var origin = new Vector3(near.X, near.Y, near.Z);
    var direction = new Vector3(
        far.X - near.X,
        far.Y - near.Y,
        far.Z - near.Z);

    if (MathF.Abs(direction.Y) < 1e-6f)
    {
        return false;
    }

    var distance = (planeY - origin.Y) / direction.Y;

    if (distance <= 0.0f)
    {
        return false;
    }

    hit = origin + direction * distance;

    return true;
}

// Bakes an imported mesh into triangle-soup vertices by expanding the
// index list. DrawArrays consumes the consecutive triples directly;
// index buffer glue arrives with a later step.

float[] BakeMeshVertices(
    ImportedMesh mesh,
    Vector3 color)
{
    const int stride = Mesh.ComponentsPerVertex;

    var vertices = new float[mesh.Indices.Length * stride];

    for (var i = 0; i < mesh.Indices.Length; ++i)
    {
        var source = (int)mesh.Indices[i];

        vertices[i * stride + 0] = mesh.Positions[source * 3 + 0];
        vertices[i * stride + 1] = mesh.Positions[source * 3 + 1];
        vertices[i * stride + 2] = mesh.Positions[source * 3 + 2];

        // The material base color rides in the vertex color, so models
        // without textures (cow, Duke) still render with their authored
        // colors; textured models usually carry white here.

        vertices[i * stride + 3] = color.X;
        vertices[i * stride + 4] = color.Y;
        vertices[i * stride + 5] = color.Z;

        if (source * 3 + 2 < mesh.Normals.Length)
        {
            vertices[i * stride + 6] = mesh.Normals[source * 3 + 0];
            vertices[i * stride + 7] = mesh.Normals[source * 3 + 1];
            vertices[i * stride + 8] = mesh.Normals[source * 3 + 2];
        }
        else
        {
            vertices[i * stride + 6] = 0.0f;
            vertices[i * stride + 7] = 1.0f;
            vertices[i * stride + 8] = 0.0f;
        }

        vertices[i * stride + 9] = mesh.UvCoordinates[source * 2 + 0];
        vertices[i * stride + 10] = mesh.UvCoordinates[source * 2 + 1];
    }

    return vertices;
}

Transform CreateTransform(
    Vector3 position,
    Vector3 scale,
    float yaw,
    float pitch)
{
    var transform = new Transform
    {
        Position = position,
        Rotation = Quaternion.CreateFromYawPitchRoll(yaw, pitch, 0.0f),
        Scale = scale
    };

    return transform;
}

// Builds the 12 edges of the unit cube centered at the origin, as
// line-pair vertices in the shared layout. AABB and OBB wireframes
// share this geometry and differ only by their model matrix; the color
// identifies the volume type.

float[] CreateUnitCubeEdgeVertices(
    Vector3 color)
{
    Span<Vector3> corners =
    [
        new Vector3(-0.5f, -0.5f, -0.5f),
        new Vector3(0.5f, -0.5f, -0.5f),
        new Vector3(0.5f, -0.5f, 0.5f),
        new Vector3(-0.5f, -0.5f, 0.5f),
        new Vector3(-0.5f, 0.5f, -0.5f),
        new Vector3(0.5f, 0.5f, -0.5f),
        new Vector3(0.5f, 0.5f, 0.5f),
        new Vector3(-0.5f, 0.5f, 0.5f),
    ];

    Span<int> edges =
    [
        0, 1, 1, 2, 2, 3, 3, 0, // bottom face
        4, 5, 5, 6, 6, 7, 7, 4, // top face
        0, 4, 1, 5, 2, 6, 3, 7, // pillars
    ];

    var vertices = new float[edges.Length * Mesh.ComponentsPerVertex];

    for (var i = 0; i < edges.Length; ++i)
    {
        var corner = corners[edges[i]];

        var vertex = i * Mesh.ComponentsPerVertex;

        vertices[vertex + 0] = corner.X;
        vertices[vertex + 1] = corner.Y;
        vertices[vertex + 2] = corner.Z;

        vertices[vertex + 3] = color.X;
        vertices[vertex + 4] = color.Y;
        vertices[vertex + 5] = color.Z;
        vertices[vertex + 6] = 0.0f;
        vertices[vertex + 7] = 1.0f;
        vertices[vertex + 8] = 0.0f;
        vertices[vertex + 9] = 0.0f;
        vertices[vertex + 10] = 0.0f;
    }

    return vertices;
}

// Builds three orthogonal unit-radius rings as a sphere wireframe. The
// per-instance model matrix scales by the radius and translates to the
// world center.

float[] CreateUnitSphereEdgeVertices(
    Vector3 color,
    int segments)
{
    const int stride = Mesh.ComponentsPerVertex;

    var vertices = new float[3 * segments * 2 * stride];

    var write = 0;

    void AddPoint(Vector3 point)
    {
        vertices[write + 0] = point.X;
        vertices[write + 1] = point.Y;
        vertices[write + 2] = point.Z;
        vertices[write + 3] = color.X;
        vertices[write + 4] = color.Y;
        vertices[write + 5] = color.Z;
        vertices[write + 6] = 0.0f;
        vertices[write + 7] = 1.0f;
        vertices[write + 8] = 0.0f;
        vertices[write + 9] = 0.0f;
        vertices[write + 10] = 0.0f;

        write += stride;
    }

    for (var i = 0; i < segments; ++i)
    {
        var angle0 = MathF.Tau * i / segments;
        var angle1 = MathF.Tau * (i + 1) / segments;

        // XY ring.

        AddPoint(new Vector3(MathF.Cos(angle0), MathF.Sin(angle0), 0.0f));
        AddPoint(new Vector3(MathF.Cos(angle1), MathF.Sin(angle1), 0.0f));

        // XZ ring.

        AddPoint(new Vector3(MathF.Cos(angle0), 0.0f, MathF.Sin(angle0)));
        AddPoint(new Vector3(MathF.Cos(angle1), 0.0f, MathF.Sin(angle1)));

        // YZ ring.

        AddPoint(new Vector3(0.0f, MathF.Cos(angle0), MathF.Sin(angle0)));
        AddPoint(new Vector3(0.0f, MathF.Cos(angle1), MathF.Sin(angle1)));
    }

    return vertices;
}

string FindAssetsDirectory()
{
    var directory = new DirectoryInfo(AppContext.BaseDirectory);
    while (directory is not null)
    {
        var assetsDirectory = Path.Combine(
            directory.FullName,
            "assets");

        if (Directory.Exists(assetsDirectory))
        {
            return assetsDirectory;
        }

        directory = directory.Parent!;
    }

    throw new DirectoryNotFoundException(
        $"Failed to locate the assets directory from '{AppContext.BaseDirectory}'.");
}

// Sky face synonyms. The first token in each group is the engine's cube
// face name; the rest are conventions used by the bundled sky box sets.
// Matching is case-insensitive and only accepts a token at the end of the
// file stem, separated by '_', '-', '.', a digit, or the start of the name,
// so "SkyBox2_down" and "sky_skylab_01rt" resolve without matching
// unrelated files such as preview.jpg.

var skyFaceSynonyms = new Dictionary<string, string[]>
{
    ["rt"] = ["rt", "right", "px", "east"],
    ["lf"] = ["lf", "left", "nx", "west", "lt"],
    ["up"] = ["up", "top", "py", "tp"],
    ["dn"] = ["dn", "down", "bottom", "ny"],
    ["bk"] = ["bk", "back", "pz", "south"],
    ["ft"] = ["ft", "front", "nz", "north"],
};

bool IsSkyImage(
    string path)
{
    var extension = Path.GetExtension(path);

    return extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
        || extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase)
        || extension.Equals(".png", StringComparison.OrdinalIgnoreCase)
        || extension.Equals(".bmp", StringComparison.OrdinalIgnoreCase)
        || extension.Equals(".tga", StringComparison.OrdinalIgnoreCase);
}

bool SkyStemEndsWithToken(
    string stem,
    string token)
{
    if (stem.Length < token.Length
        || !stem.EndsWith(token, StringComparison.OrdinalIgnoreCase))
    {
        return false;
    }

    if (stem.Length == token.Length)
    {
        return true;
    }

    var before = stem[stem.Length - token.Length - 1];

    return before == '_' || before == '-' || before == '.' || char.IsDigit(before);
}

// Resolves the six cube faces of one sky box folder, trying the common
// file naming conventions. Returns null when any face is missing.

Dictionary<string, string>? ResolveSkyBoxFaces(
    string directory)
{
    if (!Directory.Exists(directory))
    {
        return null;
    }

    var files = Directory
        .GetFiles(directory)
        .Where(IsSkyImage)
        .ToArray();

    var faces = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    foreach (var face in skyFaceSynonyms.Keys)
    {
        string? best = null;

        foreach (var file in files)
        {
            var stem = Path.GetFileNameWithoutExtension(file);

            foreach (var token in skyFaceSynonyms[face])
            {
                if (!SkyStemEndsWithToken(stem, token))
                {
                    continue;
                }

                // Several sets ship a duplicate variant (World_01 has both
                // SkyBox2_down and rgb_SkyBox2_down). Prefer the shortest
                // matching stem so the plain name wins.
                if (best is null
                    || stem.Length < Path.GetFileNameWithoutExtension(best).Length)
                {
                    best = file;
                }
            }
        }

        if (best is null)
        {
            return null;
        }

        faces[face] = best;
    }

    return faces;
}

string[] FindSkyBoxNames(
    string skyboxRoot)
{
    if (!Directory.Exists(skyboxRoot))
    {
        return [];
    }

    return Directory
        .GetDirectories(skyboxRoot)
        .Where(directory => ResolveSkyBoxFaces(directory) is not null)
        .Select(directory => Path.GetFileName(directory)!)
        .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
        .ToArray();
}

string[] FindSkyDomeFiles(
    string skydomeRoot)
{
    if (!Directory.Exists(skydomeRoot))
    {
        return [];
    }

    return Directory
        .GetFiles(skydomeRoot)
        .Where(IsSkyImage)
        .Select(Path.GetFileName)
        .Select(name => name!)
        .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
        .ToArray();
}

// Console input is read by one background thread and buffered, so a
// prompt that times out never leaves a second Console.ReadLine racing
// the next prompt for the same line. A redirected or closed stdin marks
// the buffer complete and returns null immediately, which means "keep
// the defaults" for automated runs.

var consoleLines = new BlockingCollection<string>();

_ = Task.Run(() =>
{
    while (true)
    {
        var line = Console.ReadLine();

        if (line is null)
        {
            break;
        }

        consoleLines.Add(line);
    }

    consoleLines.CompleteAdding();
});

string? ReadLineWithTimeout(
    TimeSpan timeout)
{
    try
    {
        return consoleLines.TryTake(out var line, timeout)
            ? line
            : null;
    }
    catch (InvalidOperationException)
    {
        return null;
    }
}

// Terminal sky picker: first asks whether to load a sky box or a sky
// dome, then lists only the choices for that kind. Enter, an invalid
// entry or the timeout at the first step keeps the current sky; at the
// second step it keeps the current texture for the kind just chosen.

void PromptForSkySelection(
    string skyboxRoot,
    string skydomeRoot,
    string currentBox,
    string currentDome,
    string currentMode,
    out string? selectedBox,
    out string? selectedDome,
    out string? selectedMode)
{
    selectedBox = null;
    selectedDome = null;
    selectedMode = null;

    var boxes = FindSkyBoxNames(skyboxRoot);
    var domes = FindSkyDomeFiles(skydomeRoot);

    if (boxes.Length == 0 && domes.Length == 0)
    {
        Console.WriteLine(
            "No sky box or sky dome textures were found; keeping the defaults.");

        return;
    }

    Console.WriteLine();

    Console.WriteLine("Sky selection");

    Console.WriteLine(
        $"  Load a skybox or a skydome? Press Enter, or wait 10 seconds, to keep the current default ({currentMode}).");

    var hasBoxes = boxes.Length > 0;

    var hasDomes = domes.Length > 0;

    var typeNumbers = new Dictionary<int, bool>();

    var typeIndex = 1;

    if (hasBoxes)
    {
        Console.WriteLine($"    {typeIndex}) Skybox");

        typeNumbers[typeIndex++] = true;
    }

    if (hasDomes)
    {
        Console.WriteLine($"    {typeIndex}) Skydome");

        typeNumbers[typeIndex] = false;
    }

    Console.Write("Selection: ");

    var typeAnswer = ReadLineWithTimeout(TimeSpan.FromSeconds(10));

    if (string.IsNullOrWhiteSpace(typeAnswer))
    {
        Console.WriteLine();

        Console.WriteLine(
            $"No selection made; keeping the current default sky ({currentMode}).");

        return;
    }

    var typeText = typeAnswer.Trim();

    bool chooseBox;

    if (int.TryParse(typeText, out var typeChoice)
        && typeNumbers.TryGetValue(typeChoice, out var boxChoice))
    {
        chooseBox = boxChoice;
    }
    else if (string.Equals(typeText, "skybox", StringComparison.OrdinalIgnoreCase)
        && hasBoxes)
    {
        chooseBox = true;
    }
    else if (string.Equals(typeText, "skydome", StringComparison.OrdinalIgnoreCase)
        && hasDomes)
    {
        chooseBox = false;
    }
    else
    {
        Console.WriteLine(
            $"'{typeText}' is not an available sky type; keeping the current default sky.");

        return;
    }

    string? PromptForAsset(
        string[] names,
        string current,
        string label)
    {
        Console.WriteLine();

        Console.WriteLine($"  {label}:");

        for (var i = 0; i < names.Length; ++i)
        {
            var marker = string.Equals(names[i], current, StringComparison.OrdinalIgnoreCase)
                ? " (default)"
                : string.Empty;

            Console.WriteLine($"    {i + 1,2}) {names[i]}{marker}");
        }

        Console.Write(
            $"Selection for {label} (Enter or 10 seconds keeps {current}): ");

        var answer = ReadLineWithTimeout(TimeSpan.FromSeconds(10));

        if (string.IsNullOrWhiteSpace(answer))
        {
            Console.WriteLine();

            Console.WriteLine($"No selection made; keeping {current}.");

            return null;
        }

        if (!int.TryParse(answer.Trim(), out var choice)
            || choice < 1
            || choice > names.Length)
        {
            Console.WriteLine(
                $"'{answer.Trim()}' is not an available {label}; keeping {current}.");

            return null;
        }

        var chosen = names[choice - 1];

        Console.WriteLine($"{label}: {chosen}.");

        return chosen;
    }

    if (chooseBox)
    {
        selectedMode = "box";

        selectedBox = PromptForAsset(boxes, currentBox, "skybox");
    }
    else
    {
        selectedMode = "dome";

        selectedDome = PromptForAsset(domes, currentDome, "skydome");
    }
}

// Terminal camera picker: lists the available views and keeps the
// current (third-person follow) camera when the user presses Enter,
// enters nothing, or lets the 10-second timeout expire. It runs before
// the sky prompt, so an unattended run falls through to the box/dome
// selection after 10 seconds.

string PromptForCameraSelection(
    IReadOnlyList<string> views,
    string current)
{
    Console.WriteLine();

    Console.WriteLine("Camera selection");

    Console.WriteLine(
        $"  Choose a starting camera. Press Enter, or wait 10 seconds, to keep the default ({current}).");

    for (var i = 0; i < views.Count; ++i)
    {
        var marker = string.Equals(
            views[i],
            current,
            StringComparison.OrdinalIgnoreCase)
            ? " (default)"
            : string.Empty;

        Console.WriteLine($"    {i + 1}) {views[i]}{marker}");
    }

    Console.Write("Selection: ");

    var answer = ReadLineWithTimeout(TimeSpan.FromSeconds(10));

    if (string.IsNullOrWhiteSpace(answer))
    {
        Console.WriteLine();

        Console.WriteLine(
            $"No selection made; keeping the default camera ({current}).");

        return current;
    }

    var text = answer.Trim();

    if (int.TryParse(text, out var choice)
        && choice >= 1
        && choice <= views.Count)
    {
        var chosenByNumber = views[choice - 1];

        Console.WriteLine($"Camera: {chosenByNumber}.");

        return chosenByNumber;
    }

    var chosenByName = views.FirstOrDefault(
        view => string.Equals(view, text, StringComparison.OrdinalIgnoreCase));

    if (chosenByName is null)
    {
        Console.WriteLine(
            $"'{text}' is not an available camera view; keeping {current}.");

        return current;
    }

    Console.WriteLine($"Camera: {chosenByName}.");

    return chosenByName;
}

var assetsDirectory = FindAssetsDirectory();

Console.WriteLine($"Assets directory: {assetsDirectory}");

// Sky selection: these defaults are the textures the template shipped
// with. The interactive prompt (or --skybox/--skydome) can replace them
// before the scene loads.

var selectedSkyBoxName = "majestic";

var selectedSkyDomeFile = "sky_englishspring.jpg";

var imageLoader = new StbImageLoader();

// Multiple camera views cycle on the C key: the orbit view over the
// scene, a grass-level cow-side view, a near-top-down view, two
// Duke-following views (first person at his eyes, third person behind
// him), and a Duke-following top-down view. Each aims through the
// Transform forward axis (identity looks down -Z; yaw turns around Y,
// pitch up is positive), computed from the view direction toward the
// looked-at point. The Duke cameras are repositioned every frame from
// his live transform and the mouse look; the top-down one only slides
// over his position and keeps looking straight down.

var cameraViews = new[]
{
    "orbit",
    "cow-side",
    "top-down",
    "duke-first-person",
    "duke-third-person",
    "duke-top-down",
};

var cameras = new List<PerspectiveCamera>();

PerspectiveCamera CreateCamera(
    Vector3 position,
    float yaw,
    float pitch)
{
    var camera = new PerspectiveCamera
    {
        AspectRatio = 1280.0f / 720.0f,
        FieldOfView = 60.0f * MathF.PI / 180.0f,
    };

    camera.Transform.Position = position;
    camera.Transform.Rotation = Quaternion.CreateFromYawPitchRoll(yaw, pitch, 0.0f);

    cameras.Add(camera);

    return camera;
}

// Orbit view over the scene (the original full view). Pulled back to
// frame the glTF model set, which spans several ground units.

_ = CreateCamera(
    new Vector3(0.0f, 3.0f, 11.0f),
    0.0f,
    -0.26f);

// Cow-side view: grass level looking across at the cow.

_ = CreateCamera(
    new Vector3(-8.0f, 1.6f, 2.5f),
    -0.876f,
    -0.30f);

// Near-top-down view over the whole ground plane.

_ = CreateCamera(
    new Vector3(0.0f, 17.0f, 0.0f),
    0.0f,
    -1.45f);

// Duke's first-person and third-person cameras start at his spawn and
// are repositioned every frame from his live transform.

var dukeCameraIndex = cameras.Count;

_ = CreateCamera(
    new Vector3(1.0f, 1.65f, 3.0f),
    2.2f,
    0.0f);

_ = CreateCamera(
    new Vector3(1.0f, 2.4f, 6.0f),
    2.2f,
    -0.25f);

// Top-down view that follows Duke: the position tracks him every frame
// while the fixed near-vertical look direction never changes, so the
// map stays a stable overhead view that pans with him.

var dukeTopDownCameraIndex = cameras.Count;

_ = CreateCamera(
    new Vector3(1.0f, 17.0f, 3.0f),
    0.0f,
    -1.45f);

// Third-person is the default: it follows Duke from behind, so the
// scene opens on the character rather than the fixed orbit view.

const string DefaultCameraView = "duke-third-person";

var activeCameraIndex = Array.FindIndex(
    cameraViews,
    view => string.Equals(
        view,
        DefaultCameraView,
        StringComparison.OrdinalIgnoreCase));

// Sun-like directional light over the scene. The shadow volume covers
// the whole ground plane and every model instance.

var directionalLight = new DirectionalLight
{
    Direction = Vector3.Normalize(new Vector3(0.5f, -1.0f, 0.35f)),
    Color = new Vector3(1.0f, 0.96f, 0.92f),
    AmbientStrength = 0.35f,
};

var lightViewProjection = directionalLight.CreateShadowViewProjection(
    extent: 20.0f,
    distance: 40.0f,
    nearPlane: 1.0f,
    farPlane: 100.0f);

// The sky containers and the composite view matrices follow the active
// camera; they are rebuilt every frame by the render loop.

// Optional frame limit for automated validation runs; without the
// argument the template runs until Escape is pressed.

int? frameLimit = null;

string? skyOption = null;

string? skyBoxOption = null;

string? skyDomeOption = null;

bool noPrompt = false;

string? cameraOption = null;

bool? grassOption = null;

for (var i = 0; i < args.Length; ++i)
{
    if (args[i] == "--frames" && i + 1 < args.Length)
    {
        frameLimit = int.Parse(args[++i]);
    }
    else if (args[i] == "--sky" && i + 1 < args.Length)
    {
        skyOption = args[++i];
    }
    else if (args[i] == "--skybox" && i + 1 < args.Length)
    {
        skyBoxOption = args[++i];
    }
    else if (args[i] == "--skydome" && i + 1 < args.Length)
    {
        skyDomeOption = args[++i];
    }
    else if (args[i] == "--no-prompt")
    {
        noPrompt = true;
    }
    else if (args[i] == "--camera" && i + 1 < args.Length)
    {
        cameraOption = args[++i];
    }
    else if (args[i] == "--grass" && i + 1 < args.Length)
    {
        grassOption = args[++i].ToLowerInvariant() switch
        {
            "on" => true,
            "off" => false,
            _ => throw new ArgumentException(
                $"Unknown --grass value '{args[i]}'; use on for the grass floor or off for the sky box sand."),
        };
    }
}

// Resolve an explicit --skybox/--skydome before the interactive prompt,
// and skip the prompt whenever a sky option was supplied. Picking a
// skybox switches to box mode and picking a skydome switches to dome
// mode, matching the texture the user asked for.

var skyboxRoot = Path.Combine(assetsDirectory, "textures", "skybox");

var skydomeRoot = Path.Combine(assetsDirectory, "textures", "skydome");

// Resolve an explicit --camera first. Without one, the terminal asks
// for a starting view; its 10-second timeout keeps the third-person
// default and then falls through to the sky selection below.

if (cameraOption is not null)
{
    var requested = Array.FindIndex(
        cameraViews,
        view => string.Equals(view, cameraOption, StringComparison.OrdinalIgnoreCase));

    if (requested < 0)
    {
        throw new ArgumentException(
            $"Unknown --camera value '{cameraOption}'; use one of "
            + $"{string.Join(", ", cameraViews)}.");
    }

    activeCameraIndex = requested;
}
else if (!noPrompt)
{
    var chosenCamera = PromptForCameraSelection(
        cameraViews,
        cameraViews[activeCameraIndex]);

    activeCameraIndex = Array.FindIndex(
        cameraViews,
        view => string.Equals(
            view,
            chosenCamera,
            StringComparison.OrdinalIgnoreCase));
}

if (skyBoxOption is not null)
{
    var available = FindSkyBoxNames(skyboxRoot);

    var match = Array.Find(
        available,
        name => string.Equals(name, skyBoxOption, StringComparison.OrdinalIgnoreCase));

    if (match is null)
    {
        throw new ArgumentException(
            $"Unknown --skybox value '{skyBoxOption}'; use one of {string.Join(", ", available)}.");
    }

    selectedSkyBoxName = match;

    skyOption ??= "box";
}

if (skyDomeOption is not null)
{
    var available = FindSkyDomeFiles(skydomeRoot);

    var match = available.FirstOrDefault(
            name => string.Equals(name, skyDomeOption, StringComparison.OrdinalIgnoreCase))
        ?? available.FirstOrDefault(
            name => string.Equals(
                Path.GetFileNameWithoutExtension(name),
                skyDomeOption,
                StringComparison.OrdinalIgnoreCase));

    if (match is null)
    {
        throw new ArgumentException(
            $"Unknown --skydome value '{skyDomeOption}'; use one of {string.Join(", ", available)}.");
    }

    selectedSkyDomeFile = match;

    skyOption ??= "dome";
}

if (skyOption is null && skyBoxOption is null && skyDomeOption is null && !noPrompt)
{
    PromptForSkySelection(
        skyboxRoot,
        skydomeRoot,
        selectedSkyBoxName,
        selectedSkyDomeFile,
        skyOption ?? "dome",
        out var promptedBox,
        out var promptedDome,
        out var promptedMode);

    if (promptedMode is not null)
    {
        skyOption = promptedMode;

        if (promptedBox is not null)
        {
            selectedSkyBoxName = promptedBox;
        }

        if (promptedDome is not null)
        {
            selectedSkyDomeFile = promptedDome;
        }
    }
}

Console.WriteLine(
    $"Starting camera: {cameraViews[activeCameraIndex]}.");

SimpleRenderer? renderer = null;

IShaderProgram? shaderProgram = null;

IShaderProgram? shadowShaderProgram = null;

IShaderProgram? skyBoxShaderProgram = null;

IShaderProgram? skyDomeShaderProgram = null;

IShadowRenderTarget? shadowRenderTarget = null;

IShaderProgram? containerShaderProgram = null;

ITexture2D? modelsTextureOff = null;

IShaderProgram? hudShaderProgram = null;

ITexture2D? hudAtlasTexture = null;

IVertexBuffer? hudBarBuffer = null;

IVertexBuffer? hudTextBuffer = null;

IVertexBuffer? hudHintBarBuffer = null;

IVertexBuffer? hudHintTextBuffer = null;

IVertexBuffer? aabbCubeBuffer = null;

IVertexBuffer? obbCubeBuffer = null;

IVertexBuffer? sphereWireBuffer = null;

SilkAudioDevice? audioDevice = null;

Listener? listener = null;

SoundEmitter? coneSound = null;

ITextureCubeMap? skyBoxTexture = null;

ITexture2D? skyDomeTexture = null;

IVertexBuffer? skyBoxBuffer = null;

IVertexBuffer? skyDomeBuffer = null;

var sceneItems = new List<SceneItem>();

// The sand floor is the sky box's own floor image (face 3) laid flat.

var skyFloorItemIndex = -1;

// Runtime sky box face adjustments. The six source images are kept in
// OpenGL cube map order (+X, -X, +Y, -Y, +Z, -Z) so the console keys
// can rebuild the cube map without re-reading the files. Keys 1 and 2
// add a quarter turn to the floor (face 3) and ceiling (face 2)
// images; keys 3 and 4 swap the left/right and front/back wall images
// by exchanging their entries in the source permutation. The flat sand
// floor reuses the floor face, so turning the floor also turns the
// visible ground plane.

var skyFaceSourcePixels = new byte[6][];

var skyFaceWidth = 0;

var skyFaceHeight = 0;

var skyFaceQuarterTurns = new int[6];

var skyFacePermutation = Enumerable.Range(0, 6).ToArray();

byte[] RotateImageQuarterTurns(
    byte[] pixels,
    int width,
    int height,
    int quarterTurns)
{
    var turns = ((quarterTurns % 4) + 4) % 4;

    var result = pixels;

    for (var i = 0; i < turns; ++i)
    {
        result = RotateImage90CounterClockwise(
            result,
            width,
            height);
    }

    return result;
}

byte[][] BuildSkyBoxFacePixels()
{
    var built = new byte[6][];

    for (var face = 0; face < 6; ++face)
    {
        var source = skyFaceSourcePixels[skyFacePermutation[face]];

        built[face] = RotateImageQuarterTurns(
            source,
            skyFaceWidth,
            skyFaceHeight,
            skyFaceQuarterTurns[face]);
    }

    return built;
}

void RebuildSkyBoxTexture()
{
    if (renderer is null || skyFaceWidth == 0)
    {
        return;
    }

    var rebuilt = BuildSkyBoxFacePixels();

    skyBoxTexture?.Dispose();

    skyBoxTexture = renderer.CreateTextureCubeMap(
        skyFaceWidth,
        skyFaceHeight,
        rebuilt);

    if (skyFloorItemIndex >= 0
        && skyFloorItemIndex < sceneItems.Count)
    {
        sceneItems[skyFloorItemIndex].Texture.Dispose();

        sceneItems[skyFloorItemIndex] = sceneItems[skyFloorItemIndex] with
        {
            Texture = renderer.CreateTexture(
                skyFaceWidth,
                skyFaceHeight,
                rebuilt[3]),
        };
    }
}

var skyMode = skyOption?.ToLowerInvariant() switch
{
    "off" => SkyMode.Off,
    "dome" => SkyMode.Dome,
    "box" => SkyMode.Box,
    null => SkyMode.Dome,
    _ => throw new ArgumentException(
        $"Unknown --sky value '{skyOption}'; use off, dome, or box."),
};

// The scenario floor is one plane at y = 0, drawn either as grass or as
// the sky box's sand. Both options share that height, so the models
// stand on whichever floor is selected and the sky box floor no longer
// sits far below the grass. The dome sky has no box floor, so it always
// uses the grass. In the box sky, G (or --grass off) switches between
// the two floors.

var useGrassFloor = grassOption ?? true;

// Duke's look state: the mouse pointer drives the target yaw/pitch and
// his body turns toward the pointer when idle or moving forward.
// Backward and sidestep input moves him without turning his body. The
// Duke cameras are rebuilt from these every frame.

var dukeLookYaw = 2.2f;

var dukeLookPitch = 0.0f;

var dukeFacingYaw = 2.2f;

// Pointer movement drives the two Duke views. A sweep across the window
// turns about a full circle, and the angle holds when the pointer cannot
// move any further at a window edge.

const float MouseLookRadiansPerPixel = 0.005f;

// Holding the pointer at a window edge keeps the view turning at this
// rate, so a full turn does not require lifting and repositioning the
// mouse.

const float MouseEdgeTurnRadiansPerSecond = 2.0f;

const float MouseEdgeMarginPixels = 2.0f;

var hasLastLookPointer = false;

var lastLookPointer = Vector2.Zero;

var pointerMovedSinceEnter = false;

const float DukeEyeHeight = 1.65f;

const float DukeTurnRadiansPerSecond = 9.0f;

// Duke's ground speed. The original template moved him at 2.5 units per
// second; doubling it keeps the controls responsive while the larger
// box and dome walk areas are explored.

const float DukeMoveUnitsPerSecond = 5.0f;

const float DukeTopDownHeight = 17.0f;

var volumeItems = new List<ModelVolume>();

ModelVolume? dukeVolume = null;

var dukeBlocked = false;

var showTextures = true;

var showContainers = false;

var wireframeTriangles = false;

// The full control list starts hidden; the one-line "H HELP" reminder
// stays on screen until the player asks for it.

var showHud = false;

var frameCount = 0;

// Collision test for a candidate Duke position. The sphere is the
// broad phase, the world AABB the middle phase, and the oriented box
// the narrow phase; all three supported volume types therefore take
// part in every movement test. The candidate position is applied to
// Duke's transform only for the duration of the test and restored, so
// the caller can then accept or reject each movement axis.

bool DukeCollidesAt(
    Vector3 position,
    out string? blocker)
{
    // The walkable area follows the active sky container. In dome mode
    // Duke may approach the fixed dome wall to within SkyDomeWalkMargin
    // (radius - 5). In box mode (and with the sky off) he may approach
    // each box wall to within SkyBoxWalkMargin, so the walkable limit is
    // half the box minus 5.

    if (skyMode == SkyMode.Dome)
    {
        var walkRadius = SkyDomeRadius - SkyDomeWalkMargin;

        if (position.X * position.X + position.Z * position.Z
            > walkRadius * walkRadius)
        {
            blocker = "the dome wall";

            return true;
        }
    }
    else
    {
        var walkLimit = SkyBoxSize * 0.5f - SkyBoxWalkMargin;

        if (MathF.Abs(position.X) > walkLimit
            || MathF.Abs(position.Z) > walkLimit)
        {
            blocker = skyMode == SkyMode.Box
                ? "the box wall"
                : "the ground edge";

            return true;
        }
    }

    var duke = dukeVolume!;

    var savedPosition = duke.Transform.Position;

    duke.Transform.Position = position;

    try
    {
        foreach (var other in volumeItems)
        {
            if (ReferenceEquals(other, duke))
            {
                continue;
            }

            if (!SphereIntersections.Intersects(
                    duke.WorldSphere,
                    other.WorldSphere))
            {
                continue;
            }

            if (!BoxIntersections.Intersects(
                    duke.WorldAabb,
                    other.WorldAabb))
            {
                continue;
            }

            if (!BoxIntersections.Intersects(
                    duke.WorldObb,
                    other.WorldObb))
            {
                continue;
            }

            blocker = other.Name;

            return true;
        }
    }
    finally
    {
        duke.Transform.Position = savedPosition;
    }

    blocker = null;

    return false;
}

// The window is created only after the terminal sky selection, so the
// prompt is never hidden behind a freshly opened window.

var window = new SilkWindow("JOT.NET Core Template", 1280, 720);

window.Run((currentWindow, deltaTime) =>
{
    if (renderer is null)
    {
        renderer = new SimpleRenderer(currentWindow.Graphics);

        shaderProgram = renderer.CreateShaderProgram(
            VertexShaderSource,
            FragmentShaderSource);

        skyBoxShaderProgram = renderer.CreateShaderProgram(
            SkyBoxVertexShaderSource,
            SkyBoxFragmentShaderSource);

        skyDomeShaderProgram = renderer.CreateShaderProgram(
            SkyDomeVertexShaderSource,
            SkyDomeFragmentShaderSource);

        shadowShaderProgram = renderer.CreateShaderProgram(
            ShadowVertexShaderSource,
            ShadowFragmentShaderSource);

        shadowRenderTarget = renderer.CreateShadowRenderTarget(1024);

        containerShaderProgram = renderer.CreateShaderProgram(
            ContainerVertexShaderSource,
            ContainerFragmentShaderSource);

        // White 1x1 texture for the texture-visibility toggle; drawn
        // over every model when textures are hidden.

        modelsTextureOff = renderer.CreateTexture(1, 1, [byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue]);

        // Bounding-volume wireframes: one shared unit cube for both the
        // world AABB (white) and the oriented box (yellow), and one
        // unit-radius three-ring sphere (cyan). Per-instance matrices
        // scale and place them, so moving Duke needs no buffer rebuild.

        aabbCubeBuffer = renderer.CreateVertexBuffer(
            new Mesh(
                "AABB unit cube",
                CreateUnitCubeEdgeVertices(new Vector3(1.0f, 1.0f, 1.0f))));

        obbCubeBuffer = renderer.CreateVertexBuffer(
            new Mesh(
                "OBB unit cube",
                CreateUnitCubeEdgeVertices(new Vector3(1.0f, 0.85f, 0.15f))));

        sphereWireBuffer = renderer.CreateVertexBuffer(
            new Mesh(
                "Bounding sphere wireframe",
                CreateUnitSphereEdgeVertices(
                    new Vector3(0.2f, 0.9f, 1.0f),
                    48)));

        // HUD: atlas texture plus the help text quads. The glyph cells
        // map in HudCharset order after the reserved cell 0 (bar).

        var hudCellsByCharacter = new Dictionary<char, int>();

        for (var i = 0; i < HudCharset.Length; ++i)
        {
            hudCellsByCharacter.Add(HudCharset[i], i + 1);
        }

        var hudAtlasPixels = BuildHudAtlasPixels(
            hudCellsByCharacter,
            out var hudAtlasWidth,
            out var hudAtlasHeight);

        hudAtlasTexture = renderer.CreateTexture(
            hudAtlasWidth,
            hudAtlasHeight,
            hudAtlasPixels);

        hudShaderProgram = renderer.CreateShaderProgram(
            HudVertexShaderSource,
            HudFragmentShaderSource);

        hudBarBuffer = renderer.CreateVertexBuffer(
            new Mesh(
                "hud bar",
                BuildHudBarVertices(
                    HudHelpText,
                    HudDesignWidth,
                    HudDesignHeight)));

        hudTextBuffer = renderer.CreateVertexBuffer(
            new Mesh(
                "hud text",
                BuildHudTextVertices(
                    HudHelpText,
                    hudCellsByCharacter,
                    HudDesignWidth,
                    HudDesignHeight)));

        hudHintBarBuffer = renderer.CreateVertexBuffer(
            new Mesh(
                "hud hint bar",
                BuildHudBarVertices(
                    HudHiddenText,
                    HudDesignWidth,
                    HudDesignHeight)));

        hudHintTextBuffer = renderer.CreateVertexBuffer(
            new Mesh(
                "hud hint text",
                BuildHudTextVertices(
                    HudHiddenText,
                    hudCellsByCharacter,
                    HudDesignWidth,
                    HudDesignHeight)));

        renderer.SetViewport(
            currentWindow.Width,
            currentWindow.Height);

        var texturesByPath = new Dictionary<string, ITexture2D>();

        ITexture2D CreateTextureFromFile(
            string texturePath)
        {
            if (texturesByPath.TryGetValue(texturePath, out var existing))
            {
                return existing;
            }

            var image = imageLoader.Load(texturePath);

            var texture = renderer.CreateTexture(
                image.Width,
                image.Height,
                image.Pixels);

            texturesByPath.Add(texturePath, texture);

            Console.WriteLine($"Loaded texture '{Path.GetFileName(texturePath)}' ({image.Width}x{image.Height}).");

            return texture;
        }

        // Floors sit at the ground height. The box grass and the sky box
        // sand match the box footprint exactly (200 x 200), so they end
        // at the wall bases instead of continuing beyond them. The sand
        // image maps once across that whole plane, which keeps the
        // entire texture visible up to the walls. The dome keeps its
        // original larger grass plane; the dome shell hides everything
        // beyond its radius, so its visible floor is unchanged.

        const float BoxFloorHalfSize = SkyBoxSize * 0.5f;

        const float DomeFloorHalfSize = 120.0f;

        var grassTexturePath = Path.Combine(
            assetsDirectory,
            "textures",
            "materials",
            "greengrass",
            "greengrass-lambertian.png");

        sceneItems.Add(
            new SceneItem(
                renderer.CreateVertexBuffer(
                    new Mesh(
                        "Box grass floor",
                        CreateGroundVertices(
                            BoxFloorHalfSize,
                            BoxFloorHalfSize * 0.8f))),
                CreateTextureFromFile(grassTexturePath),
                new Transform(),
                IsGround: true));

        sceneItems.Add(
            new SceneItem(
                renderer.CreateVertexBuffer(
                    new Mesh(
                        "Dome grass floor",
                        CreateGroundVertices(
                            DomeFloorHalfSize,
                            DomeFloorHalfSize * 0.8f))),
                CreateTextureFromFile(grassTexturePath),
                new Transform(),
                IsGround: true,
                IsDomeFloor: true));

        // Model instances: assets under assets/models (instance entries
        // carry their glTF/obj subfolder prefix); the material
        // textures come from assets/textures/materials. Every model
        // file fails loudly when missing or of a wrong format.

        var modelsDirectory = Path.Combine(assetsDirectory, "models");

        var materialTexturesDirectory = Path.Combine(
            assetsDirectory,
            "textures",
            "materials");

        using var modelImporter = new AssimpModelImporter();

        var modelsByFile = new Dictionary<string, ImportedModel>();

        ImportedModel ImportModel(
            string modelFile)
        {
            if (modelsByFile.TryGetValue(modelFile, out var existing))
            {
                return existing;
            }

            var model = modelImporter.Import(
                Path.Combine(modelsDirectory, modelFile));

            modelsByFile.Add(modelFile, model);

            var totalTriangles = 0;

            var boundsMin = new Vector3(float.MaxValue);
            var boundsMax = new Vector3(float.MinValue);

            foreach (var mesh in model.Meshes)
            {
                totalTriangles += mesh.Indices.Length / 3;

                for (var v = 0; v < mesh.Positions.Length; v += 3)
                {
                    var position = new Vector3(
                        mesh.Positions[v],
                        mesh.Positions[v + 1],
                        mesh.Positions[v + 2]);

                    boundsMin = Vector3.Min(boundsMin, position);
                    boundsMax = Vector3.Max(boundsMax, position);
                }
            }

            Console.WriteLine(
                $"Loaded model '{model.Name}': {model.Meshes.Count} mesh(es), "
                + $"{totalTriangles} triangles, "
                + $"bounds ({boundsMin.X:F1},{boundsMin.Y:F1},{boundsMin.Z:F1}).."
                + $"({boundsMax.X:F1},{boundsMax.Y:F1},{boundsMax.Z:F1}).");

            return model;
        }

        var sceneInstances = new (string ModelFile, string TextureDirectory, string TextureFile, Transform Transform)[]
        {
            // Scales normalize each model's import bounds (logged at
            // load) to comparable scene sizes. Positions are spread
            // across the ground plane so the volumes and the gaps
            // between them read clearly from every camera.

            ("glTF/cow.glb", "rockydirt", "rockydirt-lambertian.png",
                CreateTransform(new Vector3(-5.5f, 0.0f, -1.5f), new Vector3(0.4f), -1.2f, 0.0f)),
            ("glTF/Duck.glb", "stucco", "stucco-lambertian.png",
                CreateTransform(new Vector3(-3.0f, 0.0f, 3.0f), new Vector3(0.8f), 0.5f, 0.0f)),
            ("glTF/Duke.glb", "rustymetal", "rustymetal-lambertian.png",
                CreateTransform(new Vector3(1.0f, 0.0f, 3.0f), new Vector3(1.0f), 2.2f, 0.0f)),
            ("glTF/p-40_warhawk.glb", "metalcrate", "metalcrate-lambertian.png",
                CreateTransform(new Vector3(0.0f, 3.0f, -6.0f), new Vector3(0.35f), -1.9f, 0.15f)),
            ("glTF/star_wars_tie_fighter.glb", "rustymetal", "rustymetal-lambertian.png",
                CreateTransform(new Vector3(-5.0f, 3.2f, -8.0f), new Vector3(0.4f), -0.6f, -0.1f)),
            ("glTF/x_wing.glb", "metalcrate", "metalcrate-lambertian.png",
                CreateTransform(new Vector3(6.0f, 2.6f, -7.0f), new Vector3(15.0f), 0.9f, 0.1f)),
            ("obj/brick_cube.obj", "redbrick", "redbrick-lambertian.png",
                CreateTransform(new Vector3(4.0f, 0.0f, 0.8f), Vector3.One, 0.0f, 0.0f)),
            ("obj/brick_cube.obj", "redbrick", "redbrick-lambertian.png",
                CreateTransform(new Vector3(5.6f, 0.0f, -0.8f), Vector3.One, 0.7f, 0.0f)),
            ("obj/cone.obj", "stucco", "stucco-lambertian.png",
                CreateTransform(new Vector3(7.5f, 0.0f, -4.0f), new Vector3(2.2f, 2.8f, 2.2f), 0.0f, 0.0f)),
            ("obj/sphere.obj", "sand", "sand-lambertian.png",
                CreateTransform(new Vector3(-6.5f, 0.8f, 3.5f), new Vector3(0.8f), 0.0f, 0.0f)),
        };

        foreach (var instance in sceneInstances)
        {
            var model = ImportModel(instance.ModelFile);

            // The materials-directory texture is the fallback only for
            // meshes whose material points at an external texture file
            // (OBJ material libraries). Cow and Duke have neither a
            // texture nor UVs, so they render from their material base
            // colors over the white texel instead of a stand-in image.

            ITexture2D? fallbackTexture = null;

            ITexture2D FallbackTexture()
            {
                fallbackTexture ??= CreateTextureFromFile(
                    Path.Combine(
                        materialTexturesDirectory,
                        instance.TextureDirectory,
                        instance.TextureFile));

                return fallbackTexture;
            }

            // Per-mesh material textures: meshes whose material carries
            // a texture embedded in the model file (glTF binary) use
            // those pixels; external material textures use the
            // materials-directory file; everything else is untextured.

            var embeddedTextures = new Dictionary<int, ITexture2D>();
            var usesEmbeddedTextures = false;

            ITexture2D ResolveTexture(ImportedMesh mesh)
            {
                var material = model.Materials.Count > mesh.MaterialIndex
                    ? model.Materials[mesh.MaterialIndex]
                    : null;

                if (material?.DiffuseEmbeddedTexture is { } embedded)
                {
                    if (embeddedTextures.TryGetValue(
                            mesh.MaterialIndex,
                            out var existing))
                    {
                        return existing;
                    }

                    var embeddedTexture = renderer.CreateTexture(
                        embedded.Width,
                        embedded.Height,
                        embedded.Pixels);

                    embeddedTextures.Add(mesh.MaterialIndex, embeddedTexture);

                    usesEmbeddedTextures = true;

                    return embeddedTexture;
                }

                if (material?.DiffuseTexturePath is null)
                {
                    return modelsTextureOff!;
                }

                return FallbackTexture();
            }

            // Walk instance triangles once to collect the volume bounds,
            // then derive the tight bounding-sphere radius and the mesh
            // volume from the same local positions.

            var localMin = new Vector3(float.MaxValue);
            var localMax = new Vector3(float.MinValue);

            var localPositions = new List<Vector3>();

            foreach (var mesh in model.Meshes)
            {
                var material = model.Materials.Count > mesh.MaterialIndex
                    ? model.Materials[mesh.MaterialIndex]
                    : null;

                var materialColor = material?.DiffuseColor ?? Vector3.One;

                var baked = BakeMeshVertices(mesh, materialColor);

                sceneItems.Add(
                    new SceneItem(
                        renderer.CreateVertexBuffer(
                            new Mesh(
                                mesh.Name,
                                baked)),
                        ResolveTexture(mesh),
                        instance.Transform,
                        instance.ModelFile == "glTF/Duke.glb"));

                for (var v = 0; v < baked.Length; v += Mesh.ComponentsPerVertex)
                {
                    var position = new Vector3(
                        baked[v + 0],
                        baked[v + 1],
                        baked[v + 2]);

                    localPositions.Add(position);

                    localMin = Vector3.Min(localMin, position);
                    localMax = Vector3.Max(localMax, position);
                }
            }

            var localCenter = (localMin + localMax) * 0.5f;

            var maxRadiusSquared = 0.0f;

            foreach (var position in localPositions)
            {
                maxRadiusSquared = MathF.Max(
                    maxRadiusSquared,
                    Vector3.DistanceSquared(position, localCenter));
            }

            var localSphereRadius = MathF.Sqrt(maxRadiusSquared);

            // Signed tetrahedron volume; taking the absolute value lets
            // either winding order report a positive mesh volume.

            var signedVolume = 0.0f;

            for (var i = 0; i + 2 < localPositions.Count; i += 3)
            {
                signedVolume += Vector3.Dot(
                    localPositions[i],
                    Vector3.Cross(
                        localPositions[i + 1],
                        localPositions[i + 2]));
            }

            var localMeshVolume = MathF.Abs(signedVolume) / 6.0f;

            var kind = ModelVolume.ChooseKind(
                localMin,
                localMax,
                localSphereRadius,
                localMeshVolume,
                instance.Transform);

            var volume = new ModelVolume
            {
                Name = $"{model.Name} #{volumeItems.Count + 1}",
                Transform = instance.Transform,
                LocalMin = localMin,
                LocalMax = localMax,
                LocalSphere = new BoundingSphere(
                    localCenter,
                    localSphereRadius),
                Kind = kind,
            };

            Console.WriteLine(
                $"Container for '{volume.Name}': {kind} "
                + $"(mesh {localMeshVolume:F3}, sphere r {localSphereRadius:F3}).");

            volumeItems.Add(volume);

            if (instance.ModelFile == "glTF/Duke.glb")
            {
                dukeVolume = volume;
            }

            if (usesEmbeddedTextures)
            {
                Console.WriteLine(
                    $"Used embedded textures from '{model.Name}'.");
            }
        }

        // Sky dome: panoramic texture on the hemisphere geometry. The
        // spring panorama is the default because its sky stays blue down
        // to the horizon; the midafternoon panorama washes out to
        // near-white above its white lower half, which read as a
        // half-coloured, half-white dome at eye level. The terminal
        // prompt and --skydome can replace it.

        skyDomeTexture = CreateTextureFromFile(
            Path.Combine(
                skydomeRoot,
                selectedSkyDomeFile));

        var skyDome = new SkyDome(
            SkyDomeRadius,
            96,
            32);

        skyDomeBuffer = renderer.CreateVertexBuffer(skyDome.Geometry);

        Console.WriteLine($"Loaded sky dome texture ({skyDome.Geometry.VertexCount} dome vertices).");

        // Sky box: six-face cube map from the selected set, faces bound in
        // the OpenGL cube map order +X, -X, +Y, -Y, +Z, -Z. The face
        // resolver accepts the rt/lf/up/dn/bk/ft, PX/NX/PY/NY/PZ/NZ and
        // east/west/north/south/up/down naming conventions used by the
        // bundled sets.

        var boxDirectory = Path.Combine(
            skyboxRoot,
            selectedSkyBoxName);

        var boxFacePaths = ResolveSkyBoxFaces(boxDirectory)
            ?? throw new InvalidOperationException(
                $"Sky box '{selectedSkyBoxName}' does not provide all six faces.");

        var boxFaceNames = new[]
        {
            "rt",
            "lf",
            "up",
            "dn",
            // OpenGL's +Z face points behind a default camera looking
            // down -Z, so the "front" image belongs on -Z and "back" on
            // +Z. Binding them the other way mirrored the panorama.
            "bk",
            "ft",
        };

        var faceWidth = 0;
        var faceHeight = 0;

        // Starting in-plane turn for the floor (dn) image. Keys 1-4 can
        // re-turn or swap the faces at runtime without re-reading the
        // files; flip this to true when a set needs the floor pre-rotated
        // clockwise instead.

        var rotateSkyBoxFloorClockwise = false;

        for (var i = 0; i < boxFaceNames.Length; ++i)
        {
            var image = imageLoader.Load(boxFacePaths[boxFaceNames[i]]);

            if (faceWidth == 0)
            {
                faceWidth = image.Width;
                faceHeight = image.Height;
            }
            else if (image.Width != faceWidth || image.Height != faceHeight)
            {
                throw new InvalidOperationException(
                    $"Sky box face '{boxFaceNames[i]}' is {image.Width}x{image.Height} but faces must share {faceWidth}x{faceHeight}.");
            }

            // Keep the raw pixels; BuildSkyBoxFacePixels applies the
            // initial turns below plus any runtime adjustments. The down
            // (sand) and up (ceiling) faces start with a quarter turn so
            // they sit correctly against the walls; the wall images
            // already line up with the panorama. Three counter-clockwise
            // quarter turns equal one clockwise turn.

            skyFaceSourcePixels[i] = image.Pixels;

            skyFaceQuarterTurns[i] = boxFaceNames[i] switch
            {
                "dn" => rotateSkyBoxFloorClockwise ? 3 : 1,
                "up" => 1,
                _ => 0,
            };
        }

        skyFaceWidth = faceWidth;
        skyFaceHeight = faceHeight;

        var faces = BuildSkyBoxFacePixels();

        skyBoxTexture = renderer.CreateTextureCubeMap(
            faceWidth,
            faceHeight,
            faces);

        var skyBox = new SkyBox(SkyBoxSize);

        // Drop the box's own bottom face. The scenario floor plane is
        // the floor in both modes, so the cube's floor face is redundant
        // and would z-fight with (and cover) the grass plane at exactly
        // the same height. The geometry is ordered +Z, -Z, +X, -X, +Y,
        // -Y, so the bottom (-Y) face is index 5. Without it the walls
        // can start exactly on the floor at y = 0.
        //
        // SkyBox already spans 0..SkyBoxSize in Y, so its floor is the
        // local origin: the walls and ceiling sit above the floor
        // instead of straddling it. The sky shader samples directions,
        // so the anchor changes nothing about the panorama.

        const int FaceStride = 6 * Mesh.ComponentsPerVertex;

        var skyBoxVertices = skyBox.Geometry.Vertices;

        var bottomFaceOffset = 5 * FaceStride;

        var wallVertices = new float[skyBoxVertices.Length - FaceStride];

        Array.Copy(
            skyBoxVertices,
            0,
            wallVertices,
            0,
            bottomFaceOffset);

        Array.Copy(
            skyBoxVertices,
            bottomFaceOffset + FaceStride,
            wallVertices,
            bottomFaceOffset,
            skyBoxVertices.Length - bottomFaceOffset - FaceStride);

        skyBoxBuffer = renderer.CreateVertexBuffer(
            new Mesh("Sky box walls", wallVertices));

        Console.WriteLine($"Loaded sky box '{selectedSkyBoxName}' (6 faces at {faceWidth}x{faceHeight}).");

        Console.WriteLine(
            $"Sky box walls span 0..{SkyBoxSize:F0} above the floor plane.");

        Console.WriteLine(
            $"Box floor spans +/-{BoxFloorHalfSize:F0} on X/Z, matching the box walls.");

        Console.WriteLine(
            $"Dome/off floor spans +/-{DomeFloorHalfSize:F0} on X/Z (hidden beyond the dome).");

        // Sky box floor: the same sand as the cube's floor face, laid
        // flat at the shared ground height. It reuses the grass plane's
        // half size, so switching floors never moves the floor; only the
        // texture changes. G selects it in place of the grass. The image
        // maps once across the whole plane (no tiling), matching the
        // sky's single wrap. Key 1 turns this face (and therefore this
        // plane) without moving the panorama.

        skyFloorItemIndex = sceneItems.Count;

        sceneItems.Add(
            new SceneItem(
                renderer.CreateVertexBuffer(
                    new Mesh(
                        "Sky box floor",
                        CreateGroundVertices(
                            BoxFloorHalfSize,
                            1.0f))),
                renderer.CreateTexture(faceWidth, faceHeight, faces[3]),
                new Transform
                {
                    Position = new Vector3(0.0f, ScenarioFloorHeight, 0.0f),
                },
                IsGround: true,
                IsSkyboxFloor: true));

        // Step 6: positional audio. The boom sits at the cone but stays
        // silent until SPACE is pressed, then it plays one shot from the
        // cone's position. The listener follows the camera transform
        // each frame after the per-frame draw. The file must be
        // uncompressed 16-bit MONO PCM: OpenAL only spatializes mono
        // buffers (stereo sources ignore position).

        audioDevice = new SilkAudioDevice();

        listener = new Listener(audioDevice);

        var emitterWave = WaveFile.Load(
            Path.Combine(
                assetsDirectory,
                "sounds",
                "Effects",
                "explosion6.wav"));

        coneSound = new SoundEmitter(
            audioDevice,
            emitterWave.Samples,
            emitterWave.SampleRate,
            emitterWave.Channels)
        {
            Position = new Vector3(7.5f, 0.5f, -4.0f),
            Looping = false,
        };

        Console.WriteLine(
            $"Audio emitter ready at the cone ('explosion6.wav', {emitterWave.Seconds:F1}s at {emitterWave.SampleRate} Hz, {emitterWave.Channels} ch); press SPACE to fire it.");
    }

    // Input is handled before rendering so a toggle is visible on the
    // same frame it is pressed. WasKeyPressed reports one edge per
    // physical press, so holding a key cannot flip a toggle repeatedly.

    var keyboard = currentWindow.Input.Keyboard;

    if (keyboard.WasKeyPressed(KeyCode.H))
    {
        showHud = !showHud;

        Console.WriteLine($"Help visible: {showHud}.");
    }

    // SPACE fires the one-shot boom at the cone; the emitter never
    // loops, so the scene is silent unless the key is pressed. The
    // gain follows Duke's distance to the cone (inverse-square falloff
    // normalized to the 5-unit reference), so the boom is loud next to
    // the cone and faint across the ground plane.

    if (keyboard.WasKeyPressed(KeyCode.Space))
    {
        var conePosition = new Vector3(7.5f, 0.5f, -4.0f);

        var dukeDistance = dukeVolume is null
            ? 0.0f
            : Vector3.Distance(dukeVolume.Transform.Position, conePosition);

        coneSound!.Gain = Math.Clamp(
            1.0f / (1.0f + MathF.Pow(dukeDistance / 5.0f, 2.0f)),
            0.02f,
            1.0f);

        coneSound.Stop();

        coneSound.Play();

        Console.WriteLine(
            $"Boom fired at the cone (Duke {dukeDistance:F1} units away, gain {coneSound.Gain:F2}).");
    }

    // B switches directly between the dome and the box; Off stays
    // available through the --sky CLI option. 8 hides the active
    // container along with the model textures. G switches the box
    // sky's floor between the sand and the grass; both sit at the same
    // ground height.

    if (keyboard.WasKeyPressed(KeyCode.B))
    {
        skyMode = skyMode == SkyMode.Box
            ? SkyMode.Dome
            : SkyMode.Box;

        // Keep Duke inside the active container after a mode switch.
        // The dome's walkable circle is smaller than the box's square,
        // so switching from the box can leave him outside it. The box
        // clamp also keeps him clear of the walls when switching back.

        if (dukeVolume is not null)
        {
            var position = dukeVolume.Transform.Position;

            if (skyMode == SkyMode.Dome)
            {
                var walkRadius = SkyDomeRadius - SkyDomeWalkMargin;

                var horizontalLength = MathF.Sqrt(
                    position.X * position.X + position.Z * position.Z);

                if (horizontalLength > walkRadius)
                {
                    var scale = walkRadius / horizontalLength;

                    position.X *= scale;

                    position.Z *= scale;
                }
            }
            else
            {
                var walkLimit = SkyBoxSize * 0.5f - SkyBoxWalkMargin;

                position.X = Math.Clamp(position.X, -walkLimit, walkLimit);

                position.Z = Math.Clamp(position.Z, -walkLimit, walkLimit);
            }

            dukeVolume.Transform.Position = position;
        }

        Console.WriteLine($"Sky container: {skyMode}");
    }

    if (keyboard.WasKeyPressed(KeyCode.G))
    {
        useGrassFloor = !useGrassFloor;

        var floorName = useGrassFloor ? "grass" : "sky box sand";

        Console.WriteLine(
            skyMode == SkyMode.Box
                ? $"Floor: {floorName}."
                : $"Floor preference: {floorName} (the dome always uses grass).");
    }

    // Keys 1-4 adjust individual sky box face images: 1 and 2 turn the
    // floor and ceiling, 3 swaps the left/right walls, 4 swaps the
    // front/back walls. Each change rebuilds the cube map and the flat
    // sand floor immediately.

    if (keyboard.WasKeyPressed(KeyCode.Number1))
    {
        skyFaceQuarterTurns[3] = (skyFaceQuarterTurns[3] + 1) % 4;

        RebuildSkyBoxTexture();

        Console.WriteLine(
            "Sky box floor rotated 90 degrees (includes the flat sand floor).");
    }

    if (keyboard.WasKeyPressed(KeyCode.Number2))
    {
        skyFaceQuarterTurns[2] = (skyFaceQuarterTurns[2] + 1) % 4;

        RebuildSkyBoxTexture();

        Console.WriteLine(
            "Sky box ceiling rotated 90 degrees.");
    }

    if (keyboard.WasKeyPressed(KeyCode.Number3))
    {
        (skyFacePermutation[0], skyFacePermutation[1]) =
            (skyFacePermutation[1], skyFacePermutation[0]);

        RebuildSkyBoxTexture();

        Console.WriteLine(
            "Sky box left and right wall textures swapped.");
    }

    if (keyboard.WasKeyPressed(KeyCode.Number4))
    {
        (skyFacePermutation[4], skyFacePermutation[5]) =
            (skyFacePermutation[5], skyFacePermutation[4]);

        RebuildSkyBoxTexture();

        Console.WriteLine(
            "Sky box front and back wall textures swapped.");
    }

    // Cycle the active camera view on the C key.

    if (keyboard.WasKeyPressed(KeyCode.C))
    {
        activeCameraIndex = (activeCameraIndex + 1) % cameras.Count;

        // Start the next view from a clean pointer sample so switching
        // cameras never jumps the look direction.
        hasLastLookPointer = false;

        pointerMovedSinceEnter = false;

        Console.WriteLine(
            $"Camera view: {cameraViews[activeCameraIndex]}.");
    }

    // Debug toggle keys: 8 texture and sky visibility, 9 wireframe
    // triangles, 0 wireframe containers.

    if (keyboard.WasKeyPressed(KeyCode.Number8))
    {
        showTextures = !showTextures;

        Console.WriteLine(
            $"Textures and sky visible: {showTextures}.");
    }

    if (keyboard.WasKeyPressed(KeyCode.Number9))
    {
        wireframeTriangles = !wireframeTriangles;

        Console.WriteLine($"Wireframe triangles: {wireframeTriangles}.");
    }

    if (keyboard.WasKeyPressed(KeyCode.Number0))
    {
        showContainers = !showContainers;

        Console.WriteLine($"Containers visible: {showContainers}.");
    }

    // V cycles Duke's container through the three volume types and
    // turns the overlay on so the change is visible.

    if (keyboard.WasKeyPressed(KeyCode.V) && dukeVolume is not null)
    {
        dukeVolume.Kind = dukeVolume.Kind switch
        {
            BoundingVolumeKind.Aabb => BoundingVolumeKind.Obb,
            BoundingVolumeKind.Obb => BoundingVolumeKind.Sphere,
            _ => BoundingVolumeKind.Aabb,
        };

        showContainers = true;

        Console.WriteLine($"Duke container: {dukeVolume.Kind}.");
    }

    // The wireframe mode must be in place before the scene draws; the
    // HUD temporarily disables it and restores it below.

    renderer!.SetWireframe(wireframeTriangles);

    // The active camera drives the view: composite matrices and the
    // audio listener follow it every frame. The framebuffer viewport
    // and every camera's aspect ratio track the live window size, so
    // resizing or maximizing fills the whole display.

    var framebufferWidth = currentWindow.Width;

    var framebufferHeight = currentWindow.Height;

    renderer!.SetViewport(framebufferWidth, framebufferHeight);

    foreach (var camera in cameras)
    {
        camera.AspectRatio = (float)framebufferWidth / framebufferHeight;
    }

    // The HUD is baked once in 1280x720 design space; this transform
    // scales it uniformly (never stretching the glyphs) and anchors it
    // to the bottom-left of the current framebuffer.

    var hudScale = HudScale(framebufferWidth, framebufferHeight);

    var hudScaleX = HudDesignWidth * hudScale / framebufferWidth;

    var hudScaleY = HudDesignHeight * hudScale / framebufferHeight;

    var hudTransform =
        Matrix4x4.CreateScale(hudScaleX, hudScaleY, 1.0f)
        * Matrix4x4.CreateTranslation(
            hudScaleX - 1.0f,
            hudScaleY - 1.0f,
            0.0f);

    var activeCamera = cameras[activeCameraIndex];

    // Q widens the field of view (zoom out) and E narrows it (zoom
    // in), clamped so the perspective never inverts or collapses.
    // Held keys repeat every frame, and the active view keeps its own
    // field of view across camera switches.

    const float minFieldOfView = 20.0f * MathF.PI / 180.0f;

    const float maxFieldOfView = 90.0f * MathF.PI / 180.0f;

    const float zoomRadiansPerSecond = 50.0f * MathF.PI / 180.0f;

    var frameSeconds = (float)deltaTime;

    if (keyboard.IsKeyPressed(KeyCode.Q))
    {
        activeCamera.FieldOfView = MathF.Min(
            maxFieldOfView,
            activeCamera.FieldOfView + zoomRadiansPerSecond * frameSeconds);
    }

    if (keyboard.IsKeyPressed(KeyCode.E))
    {
        activeCamera.FieldOfView = MathF.Max(
            minFieldOfView,
            activeCamera.FieldOfView - zoomRadiansPerSecond * frameSeconds);
    }

    if (keyboard.WasKeyPressed(KeyCode.Q)
        || keyboard.WasKeyPressed(KeyCode.E))
    {
        Console.WriteLine(
            $"Camera field of view: {activeCamera.FieldOfView * 180.0f / MathF.PI:F0} degrees.");
    }

    // Mouse control adapts to the active camera so Duke follows the
    // pointer without fighting the camera:
    // - First person: the pointer movement is a look control (the camera
    //   sits in his head). Horizontal movement turns him, vertical
    //   movement tilts the view.
    // - Third person: the camera orbits behind Duke. Unprojecting the
    //   pointer onto the ground would move him, which moves the camera,
    //   which moves the ground point again, so he would spin forever.
    //   His yaw therefore follows the pointer movement instead: stable,
    //   and it can still turn him all the way around.
    // - External and overhead views: their cameras do not depend on
    //   Duke, so the pointer is unprojected onto his height plane and he
    //   turns to face the point under it, letting the pointer circle him
    //   through a full rotation.
    // Both Duke views use movement, not the absolute pointer position.
    // Holding the pointer at a window edge keeps the view turning at a
    // constant rate, so a full turn never needs the mouse to be lifted;
    // moving the pointer back inside stops the turn. The pointer is
    // ignored while it is outside the client area, and the cursor stays
    // visible.

    var mouse = currentWindow.Input.Mouse;

    var pointerInsideWindow =
        mouse.Position.X >= 0.0f
        && mouse.Position.X < currentWindow.Width
        && mouse.Position.Y >= 0.0f
        && mouse.Position.Y < currentWindow.Height;

    var firstPersonActive = activeCameraIndex == dukeCameraIndex;

    var thirdPersonActive = activeCameraIndex == dukeCameraIndex + 1;

    if (dukeVolume is not null && (firstPersonActive || thirdPersonActive))
    {
        var windowWidth = currentWindow.Width;

        var windowHeight = currentWindow.Height;

        var atLeftEdge = mouse.Position.X <= MouseEdgeMarginPixels;

        var atRightEdge = mouse.Position.X >= windowWidth - MouseEdgeMarginPixels;

        var atTopEdge = mouse.Position.Y <= MouseEdgeMarginPixels;

        var atBottomEdge = mouse.Position.Y >= windowHeight - MouseEdgeMarginPixels;

        if (pointerInsideWindow)
        {
            if (hasLastLookPointer)
            {
                var pointerDelta = mouse.Position - lastLookPointer;

                if (pointerDelta.LengthSquared() > 0.0f)
                {
                    pointerMovedSinceEnter = true;
                }

                // An axis at an edge is driven by the constant edge turn
                // below, so its pointer delta is ignored to avoid
                // turning twice.

                if (!atLeftEdge && !atRightEdge)
                {
                    dukeLookYaw -= pointerDelta.X * MouseLookRadiansPerPixel;
                }

                if (firstPersonActive
                    && !atTopEdge
                    && !atBottomEdge)
                {
                    dukeLookPitch = Math.Clamp(
                        dukeLookPitch - pointerDelta.Y * MouseLookRadiansPerPixel,
                        -MathF.PI / 3.0f,
                        MathF.PI / 3.0f);
                }
            }

            lastLookPointer = mouse.Position;

            hasLastLookPointer = true;
        }
        else
        {
            // Forget the last position so re-entering the window never
            // snaps the view by the distance travelled outside.
            hasLastLookPointer = false;
        }

        // Holding the pointer at an edge keeps the view turning at a
        // constant rate. The check also covers a pointer pushed outside
        // the window, so it keeps turning until the pointer comes back.

        if (pointerMovedSinceEnter)
        {
            var edgeTurn = MouseEdgeTurnRadiansPerSecond * frameSeconds;

            if (atLeftEdge)
            {
                dukeLookYaw += edgeTurn;
            }

            if (atRightEdge)
            {
                dukeLookYaw -= edgeTurn;
            }

            if (firstPersonActive)
            {
                if (atTopEdge)
                {
                    dukeLookPitch = Math.Clamp(
                        dukeLookPitch + edgeTurn,
                        -MathF.PI / 3.0f,
                        MathF.PI / 3.0f);
                }

                if (atBottomEdge)
                {
                    dukeLookPitch = Math.Clamp(
                        dukeLookPitch - edgeTurn,
                        -MathF.PI / 3.0f,
                        MathF.PI / 3.0f);
                }
            }
        }

        dukeLookYaw = MathF.Atan2(
            MathF.Sin(dukeLookYaw),
            MathF.Cos(dukeLookYaw));
    }
    else if (pointerInsideWindow && dukeVolume is not null)
    {
        hasLastLookPointer = false;

        pointerMovedSinceEnter = false;

        if (TryGetPointerGroundPoint(
            activeCamera,
            mouse.Position,
            currentWindow.Width,
            currentWindow.Height,
            dukeVolume.Transform.Position.Y,
            out var groundHit))
        {
            var towardPointer = new Vector2(
                groundHit.X - dukeVolume.Transform.Position.X,
                groundHit.Z - dukeVolume.Transform.Position.Z);

            if (towardPointer.LengthSquared() > 1e-4f)
            {
                dukeLookYaw = MathF.Atan2(
                    -towardPointer.X,
                    -towardPointer.Y);
            }
        }
    }

    // Duke moves relative to where he is looking: W forward, S
    // backward, A/D sidestep. Forward and idle turn his body toward the
    // pointer; backward and sidestep keep his facing fixed. Per-axis
    // collision sliding still applies, so a blocked X step leaves the Z
    // step free (and the reverse).

    if (dukeVolume is not null)
    {
        var forwardInput = (keyboard.IsKeyPressed(KeyCode.W) ? 1.0f : 0.0f)
            - (keyboard.IsKeyPressed(KeyCode.S) ? 1.0f : 0.0f);

        var rightInput = (keyboard.IsKeyPressed(KeyCode.D) ? 1.0f : 0.0f)
            - (keyboard.IsKeyPressed(KeyCode.A) ? 1.0f : 0.0f);

        var inputRadius = MathF.Sqrt(
            forwardInput * forwardInput
            + rightInput * rightInput);

        var targetYaw = inputRadius == 0.0f || forwardInput > 0.0f
            ? dukeLookYaw
            : dukeFacingYaw;

        if (inputRadius > 0.0f)
        {
            var forward = new Vector3(
                -MathF.Sin(dukeLookYaw),
                0.0f,
                -MathF.Cos(dukeLookYaw));

            var right = new Vector3(
                MathF.Cos(dukeLookYaw),
                0.0f,
                -MathF.Sin(dukeLookYaw));

            var direction = Vector3.Normalize(
                forward * forwardInput + right * rightInput);

            var distance = DukeMoveUnitsPerSecond * frameSeconds * inputRadius;

            var dukeMove = direction * distance;

            var duke = dukeVolume;

            var position = duke.Transform.Position;

            string? blockedBy = null;

            var candidateX = new Vector3(
                position.X + dukeMove.X,
                position.Y,
                position.Z);

            if (DukeCollidesAt(candidateX, out var xBlocker))
            {
                blockedBy = xBlocker;
            }
            else
            {
                position.X = candidateX.X;
            }

            var candidateZ = new Vector3(
                position.X,
                position.Y,
                position.Z + dukeMove.Z);

            if (DukeCollidesAt(candidateZ, out var zBlocker))
            {
                blockedBy ??= zBlocker;
            }
            else
            {
                position.Z = candidateZ.Z;
            }

            duke.Transform.Position = position;

            if (blockedBy is not null)
            {
                if (!dukeBlocked)
                {
                    Console.WriteLine($"Duke blocked by {blockedBy}.");

                    dukeBlocked = true;
                }
            }
            else if (dukeBlocked)
            {
                Console.WriteLine("Duke is clear.");

                dukeBlocked = false;
            }
        }

        // Z/X raise and lower Duke, above or below the floor, so the
        // volumes and the scene can be inspected from any height. F
        // drops him back onto the floor at height 0. Vertical movement
        // skips the horizontal collision test on purpose: it is a free
        // inspection control, not a physical climb.

        var riseInput = (keyboard.IsKeyPressed(KeyCode.Z) ? 1.0f : 0.0f)
            - (keyboard.IsKeyPressed(KeyCode.X) ? 1.0f : 0.0f);

        if (riseInput != 0.0f)
        {
            var raised = dukeVolume.Transform.Position;

            raised.Y = Math.Clamp(
                raised.Y + riseInput * 3.0f * frameSeconds,
                -10.0f,
                40.0f);

            dukeVolume.Transform.Position = raised;
        }

        if (keyboard.WasKeyPressed(KeyCode.F))
        {
            var grounded = dukeVolume.Transform.Position;

            grounded.Y = 0.0f;

            dukeVolume.Transform.Position = grounded;

            Console.WriteLine(
                "Duke height reset to the floor (X/Z unchanged).");
        }

        // O returns Duke to the world origin. Only the position changes:
        // his facing and the camera setup are left alone.

        if (keyboard.WasKeyPressed(KeyCode.O))
        {
            dukeVolume.Transform.Position = Vector3.Zero;

            Console.WriteLine(
                "Duke returned to the origin (position only).");
        }

        // Turn Duke toward the pointer when idle or moving forward, at
        // a bounded angular speed. S and A/D leave his facing alone.

        var yawDelta = MathF.Atan2(
            MathF.Sin(targetYaw - dukeFacingYaw),
            MathF.Cos(targetYaw - dukeFacingYaw));

        var maxTurn = DukeTurnRadiansPerSecond * frameSeconds;

        dukeFacingYaw += Math.Clamp(yawDelta, -maxTurn, maxTurn);

        dukeVolume.Transform.Rotation =
            Quaternion.CreateFromYawPitchRoll(dukeFacingYaw, 0.0f, 0.0f);

        // Rebuild the two Duke cameras from his live transform: the
        // first-person camera sits at his eyes and looks along the
        // pointer pitch, the third-person camera orbits behind the
        // pointer direction at eye height and looks slightly down.

        var flatForward = new Vector3(
            -MathF.Sin(dukeLookYaw),
            0.0f,
            -MathF.Cos(dukeLookYaw));

        var eyeHeight = DukeEyeHeight * dukeVolume.Transform.Scale.Y;

        var firstPersonCamera = cameras[dukeCameraIndex];

        firstPersonCamera.Transform.Position =
            dukeVolume.Transform.Position + new Vector3(0.0f, eyeHeight, 0.0f);

        firstPersonCamera.Transform.Rotation =
            Quaternion.CreateFromYawPitchRoll(dukeLookYaw, dukeLookPitch, 0.0f);

        var thirdPersonCamera = cameras[dukeCameraIndex + 1];

        var thirdPersonPosition =
            dukeVolume.Transform.Position
            + new Vector3(0.0f, eyeHeight + 1.0f, 0.0f)
            - flatForward * 6.0f;

        // Keep the third-person boom inside the fixed sky container.
        // Standing near a wall and looking inward would otherwise place
        // the camera just outside the shell, where the near wall fills
        // the view and hides Duke.

        const float cameraMargin = 0.5f;

        if (skyMode == SkyMode.Dome)
        {
            var maxRadius = SkyDomeRadius - cameraMargin;

            var horizontalLength = MathF.Sqrt(
                thirdPersonPosition.X * thirdPersonPosition.X
                + thirdPersonPosition.Z * thirdPersonPosition.Z);

            if (horizontalLength > maxRadius)
            {
                var scale = maxRadius / horizontalLength;

                thirdPersonPosition.X *= scale;

                thirdPersonPosition.Z *= scale;
            }
        }
        else
        {
            var boxLimit = SkyBoxSize * 0.5f - cameraMargin;

            thirdPersonPosition.X = Math.Clamp(
                thirdPersonPosition.X,
                -boxLimit,
                boxLimit);

            thirdPersonPosition.Z = Math.Clamp(
                thirdPersonPosition.Z,
                -boxLimit,
                boxLimit);
        }

        thirdPersonCamera.Transform.Position = thirdPersonPosition;

        thirdPersonCamera.Transform.Rotation =
            Quaternion.CreateFromYawPitchRoll(dukeLookYaw, -0.26f, 0.0f);

        // Top-down follow: slide over Duke's position and keep the
        // overhead look direction fixed.

        var topDownCamera = cameras[dukeTopDownCameraIndex];

        topDownCamera.Transform.Position = new Vector3(
            dukeVolume.Transform.Position.X,
            DukeTopDownHeight,
            dukeVolume.Transform.Position.Z);
    }

    var viewProjection = activeCamera.ViewMatrix * activeCamera.ProjectionMatrix;

    // The sky dome is a fixed world object: it is centred on the world
    // origin with its horizon on the floor at y = 0, so it never rises
    // or lowers with the camera. Duke's walkable radius keeps him inside
    // it, so the active camera always stays within the dome. The sky box
    // is also a fixed world object: its bottom sits on the scenario
    // floor at y = 0 and it never follows the camera, so camera switches
    // and Duke's Z/X height movement leave it where it is. The box
    // shader samples from the box centre, so the full side-face textures
    // map onto the walls: the image horizon is at mid-height, with
    // ground below and sky above. The face images themselves carry any
    // runtime turn or swap from keys 1-4. Depth testing stays on, so the
    // walls still hide the floor beyond them.

    var skyDomeModel = Matrix4x4.CreateTranslation(
        0.0f,
        ScenarioFloorHeight,
        0.0f);

    // The box is static: it is centred on the world origin and its
    // bottom sits on the floor, so it never moves with the camera.

    var skyBoxBottom = ScenarioFloorHeight;

    var skyBoxModel = Matrix4x4.CreateTranslation(
        0.0f,
        skyBoxBottom,
        0.0f);

    var skyBoxComposite = skyBoxModel * viewProjection;

    // Sample from the box centre. The walls span 0..200, so this maps
    // the full vertical extent of each side face onto them: the image
    // horizon sits at mid-height (y = 100), the lower half shows the
    // panorama's ground, and the upper half shows its sky. Sampling
    // from the floor instead would clip the side faces to their upper
    // half. The point is fixed in world space, so the panorama is
    // painted onto the static walls and does not follow the camera.

    var skyBoxCenterLocal = new Vector3(
        0.0f,
        SkyBoxSize * 0.5f,
        0.0f);

    renderer!.Clear(0.1f, 0.15f, 0.35f, 1.0f);

    // The audio listener follows the active camera: position and
    // orientation push into OpenAL every frame so the emitter mixes
    // relative to the view.

    listener!.Transform.Position = activeCamera.Transform.Position;
    listener.Transform.Rotation = activeCamera.Transform.Rotation;
    listener.Synchronize();

    // Shadow pass: depth of the ground and the models from the light.

    shadowRenderTarget!.Begin();

    foreach (var item in sceneItems)
    {
        renderer.DrawTriangles(
            item.Buffer,
            shadowShaderProgram!,
            "transform",
            item.Transform.WorldMatrix * lightViewProjection);
    }

    shadowRenderTarget.End();

    // The shadow pass left the shadow map's viewport active; restore
    // the backbuffer viewport before drawing the scene.

    renderer.SetViewport(framebufferWidth, framebufferHeight);

    // Configure the lit scene program once per frame: the light
    // globals and the shadow map on unit 1. Sampler uniforms require
    // the program to be bound first.

    shaderProgram!.Use();
    shaderProgram.SetUniform("uLightViewProj", lightViewProjection);
    shaderProgram.SetUniform("uLightDirection", directionalLight.DirectionToLight);
    shaderProgram.SetUniform("uLightColor", directionalLight.Color);
    shaderProgram.SetUniform("uAmbient", directionalLight.AmbientStrength);
    shaderProgram.SetUniform("uShadowMap", 1);

    shadowRenderTarget.BindDepth(1);

    // The sky renders first; the scene then draws over it. The box is a
    // fixed world object whose walls span 0..200, and it samples from its
    // own centre, so the full side-face textures map onto the walls and
    // camera movement does not shift them. Depth testing stays on, so the
    // walls hide the floor beyond them and the distant landscape reads
    // correctly. The texture toggle hides the active sky container
    // together with the model textures.

    if (showTextures && skyMode == SkyMode.Dome)
    {
        renderer.DrawTriangles(
            skyDomeBuffer!,
            skyDomeShaderProgram!,
            "uViewProjection",
            viewProjection,
            "uModel",
            skyDomeModel,
            skyDomeTexture!,
            "uTexture");
    }
    else if (showTextures && skyMode == SkyMode.Box)
    {
        skyBoxShaderProgram!.Use();

        skyBoxShaderProgram.SetUniform(
            "uSkyCenter",
            skyBoxCenterLocal);

        renderer.DrawTriangles(
            skyBoxBuffer!,
            skyBoxShaderProgram,
            "transform",
            skyBoxComposite,
            skyBoxTexture!,
            "uSky");
    }

    foreach (var item in sceneItems)
    {
        // Both floor styles sit at the same height; only the floor for
        // the active sky container is drawn. The dome (and the sky-off
        // mode) uses its own larger grass plane. The box shows its
        // wall-sized grass plane when G selects grass, otherwise the
        // wall-sized sand.

        if (item.IsSkyboxFloor)
        {
            if (skyMode != SkyMode.Box || useGrassFloor)
            {
                continue;
            }
        }
        else if (item.IsDomeFloor)
        {
            if (skyMode == SkyMode.Box)
            {
                continue;
            }
        }
        else if (item.IsGround)
        {
            if (skyMode != SkyMode.Box || !useGrassFloor)
            {
                continue;
            }
        }

        // First person looks out of Duke's own head, so his meshes are
        // skipped there to avoid rendering the inside of his model.

        if (activeCameraIndex == dukeCameraIndex && item.HideInFirstPerson)
        {
            continue;
        }

        renderer.DrawTriangles(
            item.Buffer,
            shaderProgram!,
            "uViewProjection",
            viewProjection,
            "uModel",
            item.Transform.WorldMatrix,
            showTextures ? item.Texture : modelsTextureOff!,
            "uTexture");
    }

    // Debug volumes draw last, on top, unaffected by lighting. Each
    // model instance shows only the volume that fits it best: its
    // chosen world AABB (white), oriented box (yellow) or bounding
    // sphere (cyan). Duke's volume follows his live transform because
    // the matrices are rebuilt per frame.

    if (showContainers)
    {
        foreach (var volume in volumeItems)
        {
            var buffer = volume.Kind switch
            {
                BoundingVolumeKind.Sphere => sphereWireBuffer!,
                BoundingVolumeKind.Aabb => aabbCubeBuffer!,
                _ => obbCubeBuffer!,
            };

            var model = volume.Kind switch
            {
                BoundingVolumeKind.Sphere => volume.SphereTransform,
                BoundingVolumeKind.Aabb => volume.AabbTransform,
                _ => volume.ObbTransform,
            };

            renderer.DrawLines(
                buffer,
                containerShaderProgram!,
                "uViewProjection",
                viewProjection,
                "uModel",
                model);
        }
    }

    // HUD: on-screen key options, drawn last in two-dimensional clip
    // space. Depth testing is suspended so the overlay covers the
    // scene, triangles stay filled, and alpha blending mixes the
    // translucent bar and glyph pixels; all state restores after.
    // H toggles the full help; while hidden a small "H HELP" reminder
    // stays visible.

    var hudBar = showHud ? hudBarBuffer! : hudHintBarBuffer!;

    var hudText = showHud ? hudTextBuffer! : hudHintTextBuffer!;

    renderer.SetWireframe(false);
    renderer.SetDepthTest(false);
    renderer.SetBlending(true);

    renderer.DrawTriangles(
        hudBar,
        hudShaderProgram!,
        "uViewProjection",
        hudTransform,
        hudAtlasTexture!,
        "uTexture");

    renderer.DrawTriangles(
        hudText,
        hudShaderProgram!,
        "uViewProjection",
        hudTransform,
        hudAtlasTexture!,
        "uTexture");

    renderer.SetBlending(false);
    renderer.SetDepthTest(true);
    renderer.SetWireframe(wireframeTriangles);

    ++frameCount;

    if (keyboard.WasKeyPressed(KeyCode.Escape)
        || (frameLimit is int limit && frameCount >= limit))
    {
        Console.WriteLine($"Emitter still playing at close: {coneSound!.IsPlaying}.");

        currentWindow.Close();

        Console.WriteLine($"Template closed normally after {frameCount} frames.");
    }
});

// The OpenAL device owns a native context; release it before process
// exit instead of leaving it to the destructors.

audioDevice?.Dispose();


// One model instance's local bounds plus the live transform that
// places them. Every instance exposes all three volume types, but the
// container overlay draws only the single volume that fits the model
// best: the choice minimises the empty space (container volume minus
// the mesh volume) so a rough ball shows its bounding sphere, an
// axis-aligned model its AABB, and a rotated model its oriented box.
// The world volumes and the matrices that draw the shared unit
// wireframes are computed on demand, so Duke's volume tracks his
// movement without rebuilding any vertex buffer.

internal enum BoundingVolumeKind
{
    Aabb,
    Obb,
    Sphere,
}

internal sealed class ModelVolume
{
    public required string Name { get; init; }

    public required Transform Transform { get; init; }

    public required Vector3 LocalMin { get; init; }

    public required Vector3 LocalMax { get; init; }

    public required BoundingSphere LocalSphere { get; init; }

    public required BoundingVolumeKind Kind { get; set; }

    // Picks the container with the least empty space around the mesh.
    // Ties prefer the cheaper axis-aligned box, then the oriented box,
    // then the sphere.

    public static BoundingVolumeKind ChooseKind(
        Vector3 localMin,
        Vector3 localMax,
        float localSphereRadius,
        float localMeshVolume,
        Transform transform)
    {
        var size = Vector3.Max(localMax - localMin, new Vector3(1e-4f));

        var scale = transform.Scale;

        var scaleVolume = MathF.Abs(scale.X * scale.Y * scale.Z);

        var obbVolume = size.X * size.Y * size.Z * scaleVolume;

        var worldAabb = new AxisAlignedBoundingBox(localMin, localMax)
            .Transform(transform.WorldMatrix);

        var aabbSize = Vector3.Max(worldAabb.Size, new Vector3(1e-4f));

        var aabbVolume = aabbSize.X * aabbSize.Y * aabbSize.Z;

        var center = (localMin + localMax) * 0.5f;

        var sphereRadius = new BoundingSphere(center, localSphereRadius)
            .Transform(transform.WorldMatrix)
            .Radius;

        var sphereVolume =
            4.0f / 3.0f * MathF.PI * sphereRadius * sphereRadius * sphereRadius;

        var meshVolume = MathF.Max(0.0f, localMeshVolume * scaleVolume);

        var emptyAabb = MathF.Max(0.0f, aabbVolume - meshVolume);

        var emptyObb = MathF.Max(0.0f, obbVolume - meshVolume);

        var emptySphere = MathF.Max(0.0f, sphereVolume - meshVolume);

        if (emptyAabb <= emptyObb * 1.001f && emptyAabb <= emptySphere)
        {
            return BoundingVolumeKind.Aabb;
        }

        if (emptyObb <= emptySphere)
        {
            return BoundingVolumeKind.Obb;
        }

        return BoundingVolumeKind.Sphere;
    }

    public AxisAlignedBoundingBox WorldAabb =>
        new AxisAlignedBoundingBox(LocalMin, LocalMax)
            .Transform(Transform.WorldMatrix);

    public OrientedBoundingBox WorldObb
    {
        get
        {
            var center = (LocalMin + LocalMax) * 0.5f;

            var extents = (LocalMax - LocalMin) * 0.5f;

            return new OrientedBoundingBox(
                    center,
                    extents,
                    Quaternion.Identity)
                .Transform(Transform.WorldMatrix);
        }
    }

    public BoundingSphere WorldSphere =>
        LocalSphere.Transform(Transform.WorldMatrix);

    public Matrix4x4 AabbTransform
    {
        get
        {
            var box = WorldAabb;

            return Matrix4x4.CreateScale(box.Size)
                * Matrix4x4.CreateTranslation(box.Center);
        }
    }

    public Matrix4x4 ObbTransform
    {
        get
        {
            var size = LocalMax - LocalMin;

            var center = (LocalMin + LocalMax) * 0.5f;

            return Matrix4x4.CreateScale(size)
                * Matrix4x4.CreateTranslation(center)
                * Transform.WorldMatrix;
        }
    }

    public Matrix4x4 SphereTransform
    {
        get
        {
            var sphere = WorldSphere;

            return Matrix4x4.CreateScale(sphere.Radius)
                * Matrix4x4.CreateTranslation(sphere.Center);
        }
    }
}

// Identifies one textured, positioned entry of the scene composition.

internal record SceneItem(
    IVertexBuffer Buffer,
    ITexture2D Texture,
    Transform Transform,
    bool HideInFirstPerson = false,
    bool IsGround = false,
    bool IsSkyboxFloor = false,
    bool IsDomeFloor = false);
