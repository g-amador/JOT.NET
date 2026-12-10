// JOT.NET RayDemo: a smallpt-faithful CPU Monte Carlo path tracer,
// previewed live in an engine window (after Kevin Beason's 99-line
// smallpt, 2008).
//
// Scene: the modified Cornell box from smallpt, with its original
// constants — a diffuse luminaire on the ceiling between a red and a
// blue wall, a mirror sphere and a glass sphere on a white floor,
// viewed by a camera outside the room. The six walls are spheres of
// radius 1e5, so ray-sphere intersection covers the whole scene.
//
// Every statistically material feature of smallpt is ported, plus its
// two published modifications (kevinbeason.com/smallpt/#mods):
//
//  - Global illumination via unbiased Monte Carlo path tracing.
//  - Ray-sphere intersection for the entire scene description.
//  - Ideal diffuse, ideal specular, and dielectric glass BRDFs.
//  - Cosine importance sampling of the hemisphere for diffuse
//    reflection.
//  - Soft shadows from the diffuse luminaire via explicit light
//    sampling (the first modification): direct radiance from diffuse
//    vertices is concentrated by solid-angle sampling of the lamp
//    (cone sampling over the sub-tended solid angle); the resulting
//    indirect bounce suppresses the lamp's emission so the estimator
//    stays unbiased (nothing is double counted).
//  - Antialiasing via super-sampling with an importance-sampled tent
//    distribution across 2x2 subpixels (four strata per pixel).
//  - Russian roulette terminates paths deeper than five bounces with
//    a probability matching the largest albedo channel.
//  - Russian roulette and splitting for selecting reflection and/or
//    refraction of the glass BRDF: both branches are traced weighted
//    by their Fresnel probabilities while the path is shallow, then
//    share one ray through Fresnel-probability Russian roulette.
//  - Non-branching ray tree (the second modification): deeper glass
//    paths scatter through a single Fresnel-probability ray, and the
//    diffuse bounce continues one cosine-sampled indirect ray.
//
// Parallelism: a background render task advances one full pass (one
// radiance sample per subpixel) at a time, striped over all logical
// cores — the C# counterpart of smallpt's OpenMP row loop. The window
// shows the running mean converging toward the final image. The
// display may race in-flight writes of the newest pass by a frame;
// tears, if any, heal on the next pass. --threads N overrides the
// worker count, and every completed pass prints its number,
// percentage and elapsed time.
//
// GPU tracing is later work outside Core/Infrastructure: it would need
// float render targets and pixel readback, while the engine graphics
// layer currently exposes only RGBA8 textures and no float targets or
// compute dispatch. The CPU tracer stays the validated fallback, so
// nothing is scaffolded here for the GPU path.
//
// The two artifacts of the C++ original — fitting the 99-line
// 72-column listing and the sub-4096-byte binary — have no C#
// counterpart and are not reproduced here.
//
// Interactive setup (the default when no flags are given, or when
// --interactive is passed): the terminal asks for the scene, the
// pass budget (samples per subpixel) and one of five standard 16:9
// resolutions, with per-pass and total time estimates measured from
// a 64x36 calibration pass. All passes render before any window
// opens; the finished image then appears in the display window with
// no progressive preview. Command-line flags keep the original
// progressive-preview mode for headless validation. Every completed
// pass prints its number, percentage and elapsed time, so a long
// render shows steady progress instead of only the first and last
// milestones. Tracing is striped over every logical core by default;
// --threads N overrides the worker count.
//
// Model rendering: an optional triangle mesh imported from
// assets/models is traversed through a BVH with Möller–Trumbore
// intersection and shaded with its material diffuse color. The
// default scene stays the ray-sphere smallpt Cornell box so the
// original validation is unchanged.
//
// Output: none on disk. The window closes on Escape.

using JOT.Infrastructure.Assimp.Importing;
using JOT.Infrastructure.Silk.Graphics;
using JOT.Infrastructure.Silk.Input;
using JOT.Infrastructure.Silk.Windowing;
using System.Numerics;

// Render configuration; overridable through the command line. The
// window starts at the Core Template size (1280x720) while the tracer
// works at a smaller resolution and the display quad upscales it to
// fill the framebuffer.

var width = 640;

var height = 360;

var windowWidth = 1280;

var windowHeight = 720;

var samplesPerSubPixel = 250;
var frameLimit = -1;
var secondsLimit = -1;
var modelPath = (string?)null;

// Tracing threads default to every logical core; --threads makes the
// parallel scaling measurable and lets a low-core machine stay
// responsive while the window redraws.

var threadCount = Environment.ProcessorCount;

var interactiveMode = args.Contains("--interactive") || args.Length == 0;

for (var i = 0; i < args.Length - 1; ++i)
{
    if (args[i] == "--width")
    {
        width = int.Parse(args[i + 1]);
    }
    else if (args[i] == "--height")
    {
        height = int.Parse(args[i + 1]);
    }
    else if (args[i] == "--window-width")
    {
        windowWidth = int.Parse(args[i + 1]);
    }
    else if (args[i] == "--window-height")
    {
        windowHeight = int.Parse(args[i + 1]);
    }
    else if (args[i] == "--samples")
    {
        samplesPerSubPixel = int.Parse(args[i + 1]);
    }
    else if (args[i] == "--frames")
    {
        frameLimit = int.Parse(args[i + 1]);
    }
    else if (args[i] == "--seconds")
    {
        secondsLimit = int.Parse(args[i + 1]);
    }
    else if (args[i] == "--model")
    {
        modelPath = args[i + 1];
    }
    else if (args[i] == "--threads")
    {
        threadCount = int.Parse(args[i + 1]);
    }
}

if (width <= 0 || height <= 0)
{
    throw new ArgumentException(
        $"Invalid render resolution: {width}x{height}.");
}

if (windowWidth <= 0 || windowHeight <= 0)
{
    throw new ArgumentException(
        $"Invalid window size: {windowWidth}x{windowHeight}.");
}

if (samplesPerSubPixel <= 0)
{
    throw new ArgumentException(
        $"Invalid sample count: {samplesPerSubPixel}.");
}

if (threadCount <= 0)
{
    throw new ArgumentException(
        $"Invalid thread count: {threadCount}.");
}

// The modified Cornell box, in smallpt's original frame: radius,
// center, emission, albedo, brdf. Walls are giant spheres.

var spheres = new Sphere[]
{
    new(1e5,  new Vec3(1e5 + 1, 40.8, 81.6),   Vec3.Zero, new Vec3(.75, .25, .25),    Brdf.Diffuse),  // Left, red
    new(1e5,  new Vec3(-1e5 + 99, 40.8, 81.6), Vec3.Zero, new Vec3(.25, .25, .75),    Brdf.Diffuse),  // Right, blue
    new(1e5,  new Vec3(50, 40.8, 1e5),         Vec3.Zero, new Vec3(.75, .75, .75),    Brdf.Diffuse),  // Back
    new(1e5,  new Vec3(50, 40.8, -1e5 + 170),  Vec3.Zero, Vec3.Zero,                  Brdf.Diffuse),  // Front
    new(1e5,  new Vec3(50, 1e5, 81.6),         Vec3.Zero, new Vec3(.75, .75, .75),    Brdf.Diffuse),  // Bottom
    new(1e5,  new Vec3(50, -1e5 + 81.6, 81.6), Vec3.Zero, new Vec3(.75, .75, .75),    Brdf.Diffuse),  // Top
    new(16.5, new Vec3(27, 16.5, 47),          Vec3.Zero, new Vec3(.999, .999, .999), Brdf.Specular), // Mirror
    new(16.5, new Vec3(73, 16.5, 78),          Vec3.Zero, new Vec3(.999, .999, .999), Brdf.Glass),    // Glass
    new(600,  new Vec3(50, 681.6 - .27, 81.6), new Vec3(12, 12, 12), Vec3.Zero,       Brdf.Diffuse),  // Luminaire
};

const int lampIndex = 8;

const double Epsilon = 1e-4;

const double VacuumIndex = 1.0;

const double GlassIndex = 1.5;

// The smallpt camera: outside the room, slightly pitched down.

var cameraOrigin = new Vec3(50, 52, 295.6);

var cameraDirection = Vec3.Normalize(new Vec3(0, -0.042612, -1));

// Optional imported triangle-mesh scene geometry, traversed by a BVH.
// It stays null for the default smallpt Cornell box.

TriangleMesh? sceneMesh = null;

// Scene 2 replaces the mirror and glass spheres with the imported
// model centred in the room, so the model is the only object on the
// floor and the two spheres cannot overlap it.

var includeMirrorSphere = true;

var includeGlassSphere = true;

// Nearest hit across the whole scene: ray-sphere tests for the smallpt
// Cornell box, plus an optional triangle-mesh BVH. Spheres keep their
// original b∓sqrt(det) candidate order; the triangulated mesh reports
// its own nearest hit. The result is a common Hit so the radiance
// path shades both geometry kinds the same way.

bool SceneHit(
    in Ray ray,
    out double distance,
    out Hit hit)
{
    var nearest = 1e20;
    var nearestHit = default(Hit);
    var found = false;

    for (var i = 0; i < spheres.Length; ++i)
    {
        if (!includeMirrorSphere && i == 6)
        {
            continue;
        }

        if (!includeGlassSphere && i == 7)
        {
            continue;
        }

        var sphere = spheres[i];

        var op = sphere.Center - ray.Origin;

        var b = Vec3.Dot(op, ray.Direction);

        var discriminant = b * b
            - Vec3.Dot(op, op)
            + sphere.Radius * sphere.Radius;

        if (discriminant < 0)
        {
            continue;
        }

        var root = Math.Sqrt(discriminant);

        var candidate = b - root;

        if (candidate <= Epsilon || candidate >= nearest)
        {
            candidate = b + root;
        }

        if (candidate > Epsilon && candidate < nearest)
        {
            nearest = candidate;

            var position = ray.Origin + ray.Direction * candidate;

            nearestHit = new Hit(
                position,
                Vec3.Normalize(position - sphere.Center),
                sphere.Emission,
                sphere.Albedo,
                sphere.Brdf,
                i == lampIndex);

            found = true;
        }
    }

    if (sceneMesh is not null
        && sceneMesh.TryIntersect(
            ray,
            nearest,
            out var triangleDistance,
            out var triangleHit))
    {
        nearest = triangleDistance;
        nearestHit = triangleHit;
        found = true;
    }

    distance = nearest;
    hit = nearestHit;

    return found;
}

// Explicit light sampling (the first smallpt modification): cone
// sampling of the lamp's sub-tended solid angle. The contribution
// divided by the cone's solid angle concentrates direct radiance,
// which is where the soft shadows of the diffuse luminaire emerge;
// the plain bounce below suppresses lamp emission so nothing is
// double counted.

Vec3 SampleLampDirect(
    in Vec3 position,
    in Vec3 normal,
    ref ulong state)
{
    var lamp = spheres[lampIndex];

    var toLamp = lamp.Center - position;

    var distanceSquared = Vec3.Dot(toLamp, toLamp);

    var lampDirection = Vec3.Normalize(toLamp);

    // Orthonormal basis of the sampling cone.

    var axis = Math.Abs(lampDirection.X) > .1
        ? new Vec3(0, 1, 0)
        : Vec3.UnitX;

    var coneU = Vec3.Normalize(Vec3.Cross(axis, lampDirection));

    var coneV = Vec3.Cross(lampDirection, coneU);

    var cosineMax = Math.Sqrt(
        1 - lamp.Radius * lamp.Radius / distanceSquared);

    var cosine = 1 - Random(ref state) * (1 - cosineMax);

    var sine = Math.Sqrt(1 - cosine * cosine);

    var azimuth = 2 * Math.PI * Random(ref state);

    var direction = coneU * (Math.Cos(azimuth) * sine)
        + coneV * (Math.Sin(azimuth) * sine)
        + lampDirection * cosine;

    // The soft shadow test: a shadow ray through the scene; only the
    // lamp visible from the shading point contributes.

    if (SceneHit(new Ray(position, direction), out _, out var shadowHit)
        && shadowHit.IsLamp)
    {
        var radianceCosine = Vec3.Dot(direction, normal);

        if (radianceCosine > 0)
        {
            return spheres[lampIndex].Emission
                * (radianceCosine / (2 * Math.PI * (1 - cosineMax)));
        }
    }

    return Vec3.Zero;
}

// Path radiance in smallpt's structure, with the two published
// modifications wired in: explicit light sampling at diffuse
// vertices, and a ray tree that branches only while paths are
// shallow.

Vec3 Radiance(
    in Ray ray,
    int depth,
    bool suppressLamp,
    ref ulong state)
{
    if (!SceneHit(ray, out _, out var hit))
    {
        return Vec3.Zero;
    }

    var position = hit.Position;

    // Triangle hits carry an interpolated normal; sphere hits carry
    // the outward radial normal. Both are flipped to face the ray so
    // the diffuse hemisphere and the glass entering test agree.

    var normal = hit.Normal;

    var forwardNormal = Vec3.Dot(normal, ray.Direction) < 0
        ? normal
        : -normal;

    var albedo = hit.Albedo;

    if (suppressLamp && hit.IsLamp)
    {
        // The explicit light sample at the previous diffuse vertex
        // accounted for this emission; counting it again would be
        // double.

        return Vec3.Zero;
    }

    ++depth;

    // Russian roulette beyond the fixed depth budget, by the largest
    // albedo channel.

    if (depth > 5)
    {
        var survival = Math.Max(albedo.X, Math.Max(albedo.Y, albedo.Z));

        if (Random(ref state) >= survival)
        {
            return hit.Emission;
        }

        albedo /= survival;
    }

    var mirrored = ray.Direction
        - normal * (2 * Vec3.Dot(ray.Direction, normal));

    if (hit.Brdf == Brdf.Specular)
    {
        return hit.Emission
            + Vec3.Mult(albedo, Radiance(
                new Ray(position, mirrored),
                depth,
                false,
                ref state));
    }

    if (hit.Brdf == Brdf.Glass)
    {
        var entering = Vec3.Dot(normal, forwardNormal) > 0;

        var indexRatio = entering
            ? VacuumIndex / GlassIndex
            : GlassIndex / VacuumIndex;

        var incidenceCosine = Vec3.Dot(ray.Direction, forwardNormal);

        var transmissionSquared = 1 - indexRatio * indexRatio
            * (1 - incidenceCosine * incidenceCosine);

        if (transmissionSquared < 0)
        {
            // Total internal reflection.

            return hit.Emission
                + Vec3.Mult(albedo, Radiance(
                    new Ray(position, mirrored),
                    depth,
                    false,
                    ref state));
        }

        var refracted = Vec3.Normalize(
            ray.Direction * indexRatio
            - normal
                * ((entering ? 1 : -1)
                    * (incidenceCosine * indexRatio
                        + Math.Sqrt(transmissionSquared))));

        var exteriorCosine = 1 - (entering
            ? -incidenceCosine
            : Vec3.Dot(refracted, normal));

        var indexDelta = GlassIndex - VacuumIndex;
        var indexSum = GlassIndex + VacuumIndex;

        var baseReflectance = indexDelta * indexDelta / (indexSum * indexSum);

        var fresnelReflectance = baseReflectance
            + (1 - baseReflectance)
                * Power5(exteriorCosine);

        // Russian roulette and splitting for selecting reflection
        // and/or refraction (smallpt): while paths are shallow, both
        // branches are traced, weighted by their Fresnel
        // probabilities; deeper, one branch is traced through
        // Fresnel-probability Russian roulette. Branches are traced
        // lazily — only the selected one — so the ray tree stays
        // non-branching beyond the shallow stratum.

        var reflectProbability = .25 + .5 * fresnelReflectance;

        var secondary = depth > 2
            ? Random(ref state) < reflectProbability
                ? Radiance(new Ray(position, mirrored), depth, false, ref state)
                    * (fresnelReflectance / reflectProbability)
                : Radiance(new Ray(position, refracted), depth, false, ref state)
                    * ((1 - fresnelReflectance)
                        / (1 - reflectProbability))
            : Radiance(new Ray(position, mirrored), depth, false, ref state)
                    * fresnelReflectance
                + Radiance(new Ray(position, refracted), depth, false, ref state)
                    * (1 - fresnelReflectance);

        return hit.Emission + Vec3.Mult(albedo, secondary);
    }

    // Ideal diffuse: cosine importance sampling of the hemisphere.

    var w = forwardNormal;

    var u = Vec3.Normalize(
        Vec3.Cross(
            Math.Abs(w.X) > .1 ? new Vec3(0, 1, 0) : Vec3.UnitX,
            w));

    var v = Vec3.Cross(w, u);

    var azimuth = 2 * Math.PI * Random(ref state);

    var hemisphere = Random(ref state);
    var hemisphereRoot = Math.Sqrt(hemisphere);

    var direction = Vec3.Normalize(
        u * (Math.Cos(azimuth) * hemisphereRoot)
        + v * (Math.Sin(azimuth) * hemisphereRoot)
        + w * Math.Sqrt(1 - hemisphere));

    // Explicit light sampling of the luminaire.

    var direct = SampleLampDirect(position, forwardNormal, ref state);

    // One non-branching indirect bounce; lamp emission is suppressed
    // along it because the solid-angle sample above accounted for it.

    var indirect = Radiance(
        new Ray(position, direction),
        depth,
        true,
        ref state);

    return hit.Emission
        + Vec3.Mult(albedo, direct + indirect);
}

// Schlick's fifth-power falloff, kept named for readability in the
// glass branch above.

double Power5(
    double value)
{
    var squared = value * value;

    return squared * squared * value;
}

// xoshiro-style 64-bit shift register with a per-thread state, the
// counterpart of smallpt's per-thread erand48 state. Returns uniform
// [0, 1).

double Random(ref ulong state)
{
    state ^= state >> 12;
    state ^= state << 25;
    state ^= state >> 27;

    var mixed = state * 2685821657736338717UL;

    return (mixed >> 11) * (1.0 / 9007199254740992.0);
}

// Locates the repository's assets folder by walking up from the build
// output, so the interactive model default and a relative --model path
// both resolve no matter where the demo is launched from.

string FindRepositoryRoot()
{
    var directory = new DirectoryInfo(AppContext.BaseDirectory);

    while (directory is not null)
    {
        if (Directory.Exists(Path.Combine(directory.FullName, "assets")))
        {
            return directory.FullName;
        }

        directory = directory.Parent;
    }

    throw new DirectoryNotFoundException(
        $"Failed to locate the assets directory from '{AppContext.BaseDirectory}'.");
}

string ResolveModelPath(string path)
{
    if (Path.IsPathRooted(path) && File.Exists(path))
    {
        return path;
    }

    var direct = Path.GetFullPath(path);

    if (File.Exists(direct))
    {
        return direct;
    }

    var repositoryRoot = FindRepositoryRoot();

    var fromRoot = Path.Combine(repositoryRoot, path);

    if (File.Exists(fromRoot))
    {
        return fromRoot;
    }

    var relative = path
        .Replace('/', Path.DirectorySeparatorChar)
        .Replace('\\', Path.DirectorySeparatorChar);

    var assetsPrefix = "assets" + Path.DirectorySeparatorChar;

    if (relative.StartsWith(assetsPrefix, StringComparison.OrdinalIgnoreCase))
    {
        relative = relative[assetsPrefix.Length..];
    }

    var fromAssets = Path.Combine(
        repositoryRoot,
        "assets",
        relative);

    if (File.Exists(fromAssets))
    {
        return fromAssets;
    }

    throw new FileNotFoundException(
        $"Model file not found: '{path}'.",
        path);
}

// Imports a model through the engine's Assimp glue, normalizes it to a
// 30-unit longest side, and centres it in the Cornell box on the floor
// (scene 2 hides both the mirror and the glass sphere).

TriangleMesh LoadModelScene(string path)
{
    using var importer = new AssimpModelImporter();

    var model = importer.Import(path);

    var minimum = new Vec3(
        double.MaxValue,
        double.MaxValue,
        double.MaxValue);

    var maximum = new Vec3(
        double.MinValue,
        double.MinValue,
        double.MinValue);

    foreach (var mesh in model.Meshes)
    {
        for (var index = 0; index + 2 < mesh.Positions.Length; index += 3)
        {
            var position = new Vec3(
                mesh.Positions[index],
                mesh.Positions[index + 1],
                mesh.Positions[index + 2]);

            minimum = new Vec3(
                Math.Min(minimum.X, position.X),
                Math.Min(minimum.Y, position.Y),
                Math.Min(minimum.Z, position.Z));

            maximum = new Vec3(
                Math.Max(maximum.X, position.X),
                Math.Max(maximum.Y, position.Y),
                Math.Max(maximum.Z, position.Z));
        }
    }

    var size = maximum - minimum;

    var longestSide = Math.Max(size.X, Math.Max(size.Y, size.Z));

    if (longestSide <= 0)
    {
        throw new InvalidOperationException(
            $"Model '{path}' contains no non-degenerate geometry.");
    }

    var scale = 30.0 / longestSide;

    var center = (minimum + maximum) * .5;

    var target = new Vec3(
        50.0,
        .15 + size.Y * scale * .5,
        81.6);

    Vec3 Place(Vec3 position)
    {
        return (position - center) * scale + target;
    }

    var triangles = new List<Triangle>();

    foreach (var mesh in model.Meshes)
    {
        var material = mesh.MaterialIndex >= 0
            && mesh.MaterialIndex < model.Materials.Count
                ? model.Materials[mesh.MaterialIndex]
                : null;

        var color = material?.DiffuseColor ?? Vector3.One;

        var albedo = color.X + color.Y + color.Z > .001
            ? new Vec3(color.X, color.Y, color.Z)
            : new Vec3(.8, .75, .7);

        Vec3 Normal(int vertex)
        {
            var offset = vertex * 3;

            if (offset + 2 >= mesh.Normals.Length)
            {
                return Vec3.Zero;
            }

            return new Vec3(
                mesh.Normals[offset],
                mesh.Normals[offset + 1],
                mesh.Normals[offset + 2]);
        }

        for (var index = 0; index + 2 < mesh.Indices.Length; index += 3)
        {
            var i0 = (int)mesh.Indices[index];
            var i1 = (int)mesh.Indices[index + 1];
            var i2 = (int)mesh.Indices[index + 2];

            var p0 = Place(new Vec3(
                mesh.Positions[i0 * 3],
                mesh.Positions[i0 * 3 + 1],
                mesh.Positions[i0 * 3 + 2]));

            var p1 = Place(new Vec3(
                mesh.Positions[i1 * 3],
                mesh.Positions[i1 * 3 + 1],
                mesh.Positions[i1 * 3 + 2]));

            var p2 = Place(new Vec3(
                mesh.Positions[i2 * 3],
                mesh.Positions[i2 * 3 + 1],
                mesh.Positions[i2 * 3 + 2]));

            var faceNormal = Vec3.Normalize(
                Vec3.Cross(p1 - p0, p2 - p0));

            var n0 = TryNormalize(Normal(i0), faceNormal);
            var n1 = TryNormalize(Normal(i1), faceNormal);
            var n2 = TryNormalize(Normal(i2), faceNormal);

            triangles.Add(new Triangle(
                p0,
                p1,
                p2,
                n0,
                n1,
                n2,
                albedo));
        }
    }

    if (triangles.Count == 0)
    {
        throw new InvalidOperationException(
            $"Model '{path}' produced no triangles.");
    }

    Console.WriteLine(
        $"  Imported '{model.Name}': {model.Meshes.Count} mesh(es), "
        + $"{triangles.Count} triangles, "
        + $"scaled {scale:F4}x to a 30-unit longest side, "
        + $"centred at ({target.X:F1}, {target.Y:F1}, {target.Z:F1}).");

    return new TriangleMesh(triangles.ToArray());
}

Vec3 TryNormalize(Vec3 value, Vec3 fallback)
{
    var lengthSquared = Vec3.Dot(value, value);

    return lengthSquared > 1e-12
        ? value / Math.Sqrt(lengthSquared)
        : fallback;
}

// Measures one full pass at 64x36 on all logical cores, so the
// resolution prompt can show a time estimate derived from this
// machine's measured per-pass cost (scaled by pixel count and pass
// count). The calibration uses the same scene and camera convention
// as the real render; its samples are discarded. 64x36 is 16:9, so
// its camera basis matches the five offered resolutions.

double MeasurePassSeconds()
{
    const int calibrationWidth = 64;

    const int calibrationHeight = 36;

    var calibrationRight = new Vec3(
        calibrationWidth * .5135 / calibrationHeight);

    var calibrationUp = Vec3.Normalize(
        Vec3.Cross(calibrationRight, cameraDirection)) * .5135;

    var calibrationAccumulator =
        new Vec3[calibrationWidth * calibrationHeight * 4];

    var nextColumn = -1;

    var workers = new Thread[threadCount];

    var calibrationStopwatch =
        System.Diagnostics.Stopwatch.StartNew();

    for (var workerIndex = 0; workerIndex < workers.Length; ++workerIndex)
    {
        var worker = workerIndex;

        workers[workerIndex] = new Thread(
            () =>
            {
                var state = 0x9E3779B97F4A7C15UL
                    ^ (ulong)(uint)(worker * 1013904223u + 40503u);

                int column;

                while ((column = Interlocked.Increment(ref nextColumn))
                    < calibrationWidth)
                {
                    for (var row = 0; row < calibrationHeight; ++row)
                    {
                        var pixel = row * calibrationWidth + column;

                        var smallY = calibrationHeight - 1 - row;

                        var stratum = pixel * 4;

                        for (var subY = 0; subY < 2; ++subY)
                        {
                            for (var subX = 0; subX < 2; ++subX)
                            {
                                var r1 = 2 * Random(ref state);
                                var r2 = 2 * Random(ref state);

                                var tentX = r1 < 1
                                    ? Math.Sqrt(r1) - 1
                                    : 1 - Math.Sqrt(2 - r1);

                                var tentY = r2 < 1
                                    ? Math.Sqrt(r2) - 1
                                    : 1 - Math.Sqrt(2 - r2);

                                var filmX = ((subX + .5 + tentX) / 2
                                    + column) / calibrationWidth - .5;

                                var filmY = ((subY + .5 + tentY) / 2
                                    + smallY) / calibrationHeight - .5;

                                var direction = calibrationRight * filmX
                                    + calibrationUp * filmY
                                    + cameraDirection;

                                calibrationAccumulator[
                                    stratum + subY * 2 + subX]
                                    += Radiance(
                                        new Ray(
                                            cameraOrigin + direction * 140,
                                            Vec3.Normalize(direction)),
                                        0,
                                        false,
                                        ref state);
                            }
                        }
                    }
                }
            },
            64 * 1024 * 1024)
        {
            IsBackground = true,
            Name = $"JOT-RayDemo-Calibration-{workerIndex}",
        };

        workers[workerIndex].Start();
    }

    foreach (var worker in workers)
    {
        worker.Join();
    }

    return Math.Max(calibrationStopwatch.Elapsed.TotalSeconds, 0.001);
}

// Terminal-first setup: the scene and all parameters are chosen
// before any window exists. The five standard resolutions are all
// 16:9, matching the smallpt camera's aspect convention.

string Ask(string prompt, string defaultValue)
{
    Console.Write(prompt);

    var line = Console.ReadLine();

    if (line is null)
    {
        throw new InvalidOperationException(
            "Input ended before the render setup completed.");
    }

    line = line.Trim();

    return line.Length == 0 ? defaultValue : line;
}

int AskInt(string prompt, int minimum, int maximum, int defaultValue)
{
    while (true)
    {
        var line = Ask(prompt, defaultValue.ToString());

        if (int.TryParse(line, out var value)
            && value >= minimum
            && value <= maximum)
        {
            return value;
        }

        Console.WriteLine(
            $"Enter a number from {minimum} to {maximum}.");
    }
}

string FormatSeconds(double seconds)
{
    if (seconds < 60)
    {
        return $"{seconds:F1} s";
    }

    if (seconds < 3600)
    {
        return $"{seconds / 60:F1} min";
    }

    return $"{seconds / 3600:F1} h";
}

if (interactiveMode)
{
    Console.WriteLine("JOT.NET RayDemo - interactive render setup");
    Console.WriteLine();
    Console.WriteLine("Scene:");
    Console.WriteLine(
        "  1 - Default smallpt Cornell box (mirror and glass spheres)");
    Console.WriteLine(
        "  2 - Cornell box with an imported triangle model "
        + "(BVH, centred in the room, spheres hidden)");

    var sceneChoice = AskInt("Scene choice [1]: ", 1, 2, 1);

    if (sceneChoice == 2 && modelPath is null)
    {
        // The imported-model option offers every glTF asset in
        // assets/models/glTF instead of a fixed scene. A --model
        // argument skips the picker.

        var modelChoices = new (string File, string Description)[]
        {
            ("cow.glb", "cow"),
            ("Duck.glb", "rubber duck"),
            ("Duke.glb", "Duke"),
            ("p-40_warhawk.glb", "P-40 Warhawk"),
            ("star_wars_tie_fighter.glb", "TIE fighter"),
            ("x_wing.glb", "X-wing"),
        };

        Console.WriteLine();
        Console.WriteLine("Imported model:");

        for (var index = 0; index < modelChoices.Length; ++index)
        {
            Console.WriteLine(
                $"  {index + 1} - {modelChoices[index].Description} "
                + $"({modelChoices[index].File})");
        }

        var modelChoice = AskInt(
            "Model choice [1]: ",
            1,
            modelChoices.Length,
            1);

        modelPath =
            $"assets/models/glTF/{modelChoices[modelChoice - 1].File}";
    }

    Console.WriteLine();
    Console.WriteLine(
        "Each pass adds one sample per subpixel, so the pass budget");
    Console.WriteLine("is the samples-per-subpixel count.");
    samplesPerSubPixel = AskInt(
        "Passes (samples per subpixel) [250]: ",
        1,
        100000,
        250);

    Console.WriteLine();
    Console.WriteLine(
        "Measuring one pass at 64x36 on all logical cores...");

    var calibrationSeconds = MeasurePassSeconds();

    Console.WriteLine(
        $"Measured {calibrationSeconds:F3} s per pass at 64x36.");

    var resolutions = new (int Width, int Height)[]
    {
        (320, 180),
        (640, 360),
        (960, 540),
        (1280, 720),
        (1920, 1080),
    };

    Console.WriteLine();
    Console.WriteLine($"Resolution (passes: {samplesPerSubPixel}):");

    for (var index = 0; index < resolutions.Length; ++index)
    {
        var (candidateWidth, candidateHeight) = resolutions[index];

        var perPass = calibrationSeconds
            * (candidateWidth * (double)candidateHeight)
            / (64 * 36);

        var total = perPass * samplesPerSubPixel;

        Console.WriteLine(
            $"  {index + 1} - {candidateWidth}x{candidateHeight}  "
            + $"(~{FormatSeconds(perPass)}/pass, "
            + $"~{FormatSeconds(total)} total)");
    }

    Console.WriteLine(
        "Estimates scale linearly with pixel count; actual time can");
    Console.WriteLine(
        "differ, especially when the accumulator exceeds cache.");

    var resolutionChoice = AskInt(
        "Resolution choice [2]: ",
        1,
        resolutions.Length,
        2);

    width = resolutions[resolutionChoice - 1].Width;
    height = resolutions[resolutionChoice - 1].Height;

    Console.WriteLine();
    Console.WriteLine(
        $"Rendering {width}x{height} with {samplesPerSubPixel} passes "
        + $"on {threadCount} threads; "
        + "the window opens only after the image is complete.");
}
else
{
    Console.WriteLine(
        $"Rendering {width}x{height}, {samplesPerSubPixel} samples per "
        + $"subpixel ({samplesPerSubPixel * 4} per pixel) on "
        + $"{threadCount} threads, displayed in a "
        + $"{windowWidth}x{windowHeight} window.");
}

// Load the optional model after the interactive scene choice so the
// calibration pass measures the same geometry as the final render.

if (modelPath is not null)
{
    var resolvedModelPath = ResolveModelPath(modelPath);

    Console.WriteLine($"Loading model: {resolvedModelPath}");

    sceneMesh = LoadModelScene(resolvedModelPath);

    includeMirrorSphere = false;

    includeGlassSphere = false;

    Console.WriteLine(
        $"  BVH: {sceneMesh.TriangleCount} triangles "
        + $"({sceneMesh.NodeCount} nodes).");
}

// The smallpt camera basis follows the chosen resolution's aspect.

var cameraRight = new Vec3(width * .5135 / height);
var cameraUp = Vec3.Normalize(
    Vec3.Cross(cameraRight, cameraDirection)) * .5135;

// Progressive accumulation: one Vec3 radiance sum per stratum (four
// strata per pixel, rows bottom to top).

var accumulator = new Vec3[width * height * 4];

var passCount = 0;

var passTarget = samplesPerSubPixel;

var renderCompleted = new ManualResetEventSlim(false);

var stopwatch = System.Diagnostics.Stopwatch.StartNew();

// The render task runs alongside the window loop, advancing the
// accumulator one full pass (one radiance sample per stratum) at a
// time, striped over the configured tracing threads through
// dynamically claimed columns — the C# counterpart of smallpt's
// OpenMP row loop. The tracing runs on dedicated threads with generous
// stacks: Russian roulette chains through the mirror and glass
// surfaces are unbounded by design (smallpt relies on the same), and
// pooled threads carry only small default stacks. A cyclic barrier
// pairs every pass release with its completion so pass boundaries are
// exact.

var activePass = 0;

var nextColumn = -1L;

var passBarrier = new Barrier(threadCount + 1);

for (var threadIndex = 0; threadIndex < threadCount; ++threadIndex)
{
    var workerIndex = threadIndex;

    var worker = new Thread(
        () =>
        {
            // One long-lived state per thread, shaped by the pass so
            // the sample streams stay uncorrelated across passes.

            var state = 0x9E3779B97F4A7C15UL
                ^ (ulong)(uint)(workerIndex * 1013904223u + 40503u);

            for (; ; )
            {
                passBarrier.SignalAndWait();

                if (renderCompleted.IsSet)
                {
                    return;
                }

                var pass = Volatile.Read(ref activePass);

                long claimed;

                while ((claimed = Interlocked.Increment(ref nextColumn)) < width)
                {
                    var column = (int)claimed;

                    // smallpt rasterizes rows bottom to top; the
                    // camera formula expects that row number.

                    for (var row = 0; row < height; ++row)
                    {
                        var pixel = row * width + column;

                        var smallY = height - 1 - row;

                        var stratum = pixel * 4;

                        for (var subY = 0; subY < 2; ++subY)
                        {
                            for (var subX = 0; subX < 2; ++subX)
                            {
                                accumulator[stratum + subY * 2 + subX]
                                    += Radiance(
                                        SubPixelRay(
                                            column,
                                            smallY,
                                            subX,
                                            subY,
                                            ref state),
                                        0,
                                        false,
                                        ref state);
                            }
                        }
                    }
                }
            }
        },
        64 * 1024 * 1024)
    {
        IsBackground = true,
        Name = $"JOT-RayDemo-Tracer-{threadIndex}",
    };

    worker.Start();
}

// One orchestrator phase-pairs the passes: a first SignalAndWait
// releases the workers into a pass, a second waits for its
// completion. When the pass budget is reached — or the window closed
// early — the workers observe the completion flag at the next
// release and exit; being background threads they never block the
// process on the way out.

Exception? renderFailure = null;

ThreadPool.QueueUserWorkItem(
    _ =>
    {
        try
        {
            for (var pass = 0; pass < passTarget && !renderCompleted.IsSet; ++pass)
            {
                passBarrier.SignalAndWait();

                passBarrier.SignalAndWait();

                passCount = pass + 1;

                Console.WriteLine(
                    $"  pass {passCount}/{passTarget} "
                    + $"({passCount * 100 / passTarget}%, "
                    + $"{stopwatch.Elapsed.TotalSeconds:F1}s).");

                Volatile.Write(ref activePass, pass + 1);

                nextColumn = -1;
            }
        }
        catch (Exception exception)
        {
            renderFailure = exception;
        }
        finally
        {
            renderCompleted.Set();
        }
    });

// Camera ray through one stratum of one pixel, jittered by the
// importance-sampled tent distribution (smallpt's camera loop; the
// origin is pushed forward so rays start inside the interior).

Ray SubPixelRay(
    int pixelX,
    int smallY,
    int subX,
    int subY,
    ref ulong state)
{
    // Tent: fold two uniforms into a triangular distribution.

    var r1 = 2 * Random(ref state);
    var r2 = 2 * Random(ref state);

    var tentX = r1 < 1 ? Math.Sqrt(r1) - 1 : 1 - Math.Sqrt(2 - r1);
    var tentY = r2 < 1 ? Math.Sqrt(r2) - 1 : 1 - Math.Sqrt(2 - r2);

    var filmX = ((subX + .5 + tentX) / 2 + pixelX) / width - .5;
    var filmY = ((subY + .5 + tentY) / 2 + smallY) / height - .5;

    var direction = cameraRight * filmX
        + cameraUp * filmY
        + cameraDirection;

    return new Ray(
        cameraOrigin + direction * 140,
        Vec3.Normalize(direction));
}

// Interactive mode renders every pass before the window exists: the
// terminal is the only output until the image is complete. The
// display stopwatch restarts here so --seconds limits the display,
// not the render. Progressive mode (any command-line flags without
// --interactive) keeps the live preview below.

if (interactiveMode)
{
    renderCompleted.Wait();

    var failure = Volatile.Read(ref renderFailure);

    if (failure is not null)
    {
        throw new InvalidOperationException(
            "The render failed.",
            failure);
    }

    Console.WriteLine(
        $"Render complete in {stopwatch.Elapsed.TotalSeconds:F1}s "
        + $"({passTarget} passes).");

    stopwatch.Restart();

    Console.WriteLine(
        "Displaying the finished image; press Escape to close.");
}

// Display: a fullscreen quad textured with the final mean of the
// accumulator, tone mapped exactly like smallpt's toInt (clamp,
// gamma 2.2). The accumulator stores row 0 at the top of the image;
// GL texture uploads sample that row at v = 0, so the quad's top edge
// carries v = 0 and the image appears upright. The window starts at
// 1280x720 (the Core Template size) while the tracer renders at a
// smaller resolution by default; the quad upscales to the live
// framebuffer and the viewport follows window resizes.

var window = new SilkWindow(
    interactiveMode
        ? $"JOT.NET RayDemo — smallpt Cornell box"
            + (sceneMesh is null ? string.Empty : " + model")
            + $" ({width}x{height}, {passTarget} passes)"
        : "JOT.NET RayDemo — smallpt Cornell box"
            + (sceneMesh is null ? string.Empty : " + model"),
    windowWidth,
    windowHeight);

const string DisplayVertexShaderSource = """
    #version 330 core

    layout (location = 0) in vec3 position;
    layout (location = 1) in vec3 color;
    layout (location = 2) in vec3 normal;
    layout (location = 3) in vec2 uv;

    out vec2 vertexUv;

    void main()
    {
        vertexUv = uv;

        gl_Position = vec4(position.xy, 0.0, 1.0);
    }
    """;

const string DisplayFragmentShaderSource = """
    #version 330 core

    in vec2 vertexUv;

    out vec4 fragmentColor;

    uniform sampler2D uTexture;

    void main()
    {
        fragmentColor = vec4(texture(uTexture, vertexUv).rgb, 1.0);
    }
    """;

IShaderProgram? displayProgram = null;

IVertexBuffer? quadBuffer = null;

ITexture2D? displayTexture = null;

var uploadedPass = -1;

var frameCount = 0;

// Tone-maps the current pass mean into RGBA pixels. Each stratum's
// sample sum divides by the pass count before the smallpt weight of
// one quarter per stratum is applied.

void BakeDisplayPixels(
    byte[] pixels,
    int passes)
{
    var stratumMean = .25 / passes;

    for (var pixel = 0; pixel < width * height; ++pixel)
    {
        Vec3 mean = default;

        for (var sub = 0; sub < 4; ++sub)
        {
            mean += accumulator[pixel * 4 + sub] * stratumMean;
        }

        BakeChannel(pixels, pixel, mean.X, 0);
        BakeChannel(pixels, pixel, mean.Y, 1);
        BakeChannel(pixels, pixel, mean.Z, 2);

        pixels[pixel * 4 + 3] = byte.MaxValue;
    }
}

void BakeChannel(
    byte[] pixels,
    int pixel,
    double value,
    int channel)
{
    var clamped = Math.Clamp(value, 0.0, 1.0);

    var gamma = Math.Pow(clamped, 1.0 / 2.2);

    pixels[pixel * 4 + channel] = (byte)Math.Round(gamma * byte.MaxValue);
}

window.Run((currentWindow, deltaTime) =>
{
    var failure = Volatile.Read(ref renderFailure);

    if (failure is not null)
    {
        throw new InvalidOperationException(
            "The render failed.",
            failure);
    }

    if (displayProgram is null)
    {
        displayProgram = currentWindow.Graphics.CreateShaderProgram(
            DisplayVertexShaderSource,
            DisplayFragmentShaderSource);

        // Fullscreen quad on the fixed vertex layout (position,
        // color, normal, uv). The rendered image's row 0 is its top
        // edge and a GL texture upload samples row 0 at v = 0, so the
        // quad's top vertices carry v = 0 and its bottom vertices
        // v = 1. (The earlier mapping put v = 0 at the bottom and
        // displayed every image upside down.)

        quadBuffer = currentWindow.Graphics.CreateVertexBuffer(
        [
            // position          color                 normal                uv
            -1.0f,  1.0f, 0.0f, 1.0f, 1.0f, 1.0f, 0.0f, 0.0f, 1.0f, 0.0f, 0.0f,
             1.0f,  1.0f, 0.0f, 1.0f, 1.0f, 1.0f, 0.0f, 0.0f, 1.0f, 1.0f, 0.0f,
             1.0f, -1.0f, 0.0f, 1.0f, 1.0f, 1.0f, 0.0f, 0.0f, 1.0f, 1.0f, 1.0f,
            -1.0f,  1.0f, 0.0f, 1.0f, 1.0f, 1.0f, 0.0f, 0.0f, 1.0f, 0.0f, 0.0f,
             1.0f, -1.0f, 0.0f, 1.0f, 1.0f, 1.0f, 0.0f, 0.0f, 1.0f, 1.0f, 1.0f,
            -1.0f, -1.0f, 0.0f, 1.0f, 1.0f, 1.0f, 0.0f, 0.0f, 1.0f, 0.0f, 1.0f,
        ]);

        currentWindow.Graphics.SetDepthTest(false);
    }

    // Refresh the display texture whenever a new pass landed.

    var currentPass = Volatile.Read(ref passCount);

    if (currentPass != uploadedPass && currentPass > 0)
    {
        var pixels = new byte[width * height * 4];

        BakeDisplayPixels(pixels, currentPass);

        displayTexture?.Dispose();

        displayTexture = currentWindow.Graphics.CreateTexture(
            width,
            height,
            pixels);

        uploadedPass = currentPass;
    }

    // Track the live framebuffer size: a resized or maximized window
    // still receives the full texture instead of a corner of it.

    currentWindow.Graphics.SetViewport(
        currentWindow.Width,
        currentWindow.Height);

    currentWindow.Graphics.Clear(0.0f, 0.0f, 0.0f, 1.0f);

    if (displayTexture is not null)
    {
        displayProgram!.Use();
        displayProgram.SetUniform("uTexture", 0);

        displayTexture.Bind(0);

        currentWindow.Graphics.DrawTriangles(quadBuffer!);
    }

    if (currentWindow.Input.Keyboard.WasKeyPressed(KeyCode.Escape)
        || (frameLimit >= 0 && ++frameCount >= frameLimit)
        || (secondsLimit >= 0 && stopwatch.Elapsed.TotalSeconds >= secondsLimit)
        || (!interactiveMode && Volatile.Read(ref passCount) >= passTarget))
    {
        Console.WriteLine(
            $"Closed at pass {Volatile.Read(ref passCount)}/{passTarget}.");

        renderCompleted.Set();

        currentWindow.Close();
    }
});

// One scene hit shared by spheres and triangles. IsLamp marks the
// smallpt luminaire so explicit light sampling can accept only it on
// a shadow ray.

internal readonly record struct Hit(
    Vec3 Position,
    Vec3 Normal,
    Vec3 Emission,
    Vec3 Albedo,
    Brdf Brdf,
    bool IsLamp);

// One diffuse triangle with per-vertex normals for smooth shading.

internal readonly record struct Triangle(
    Vec3 V0,
    Vec3 V1,
    Vec3 V2,
    Vec3 N0,
    Vec3 N1,
    Vec3 N2,
    Vec3 Albedo);

// One BVH node: bounds plus either two child indices or a triangle
// range. Leaves carry Count > 0; interior nodes carry Start = 0.

internal readonly record struct BvhNode(
    Vec3 Min,
    Vec3 Max,
    int Left,
    int Right,
    int Start,
    int Count)
{
    public bool IsLeaf => Count > 0;
}

// Demo-local bounding volume hierarchy over an imported triangle
// mesh. Construction is a median split on the widest centroid axis;
// traversal is an explicit stack of node indices with a slab test
// against each node's bounds. Möller–Trumbore supplies the hit point,
// barycentrics and interpolated normal.

internal sealed class TriangleMesh
{
    private const double Epsilon = 1e-4;

    private const int LeafSize = 4;

    private readonly Triangle[] _triangles;

    private readonly int[] _indices;

    private readonly BvhNode[] _nodes;

    public TriangleMesh(Triangle[] triangles)
    {
        ArgumentNullException.ThrowIfNull(triangles);

        if (triangles.Length == 0)
        {
            throw new ArgumentException(
                "A triangle mesh needs at least one triangle.",
                nameof(triangles));
        }

        _triangles = triangles;
        _indices = new int[triangles.Length];

        for (var index = 0; index < _indices.Length; ++index)
        {
            _indices[index] = index;
        }

        var nodes = new List<BvhNode>();

        Build(nodes, 0, _indices.Length);

        _nodes = nodes.ToArray();
    }

    public int TriangleCount => _triangles.Length;

    public int NodeCount => _nodes.Length;

    public bool TryIntersect(
        in Ray ray,
        double maxDistance,
        out double distance,
        out Hit hit)
    {
        distance = maxDistance;
        hit = default;

        if (_nodes.Length == 0)
        {
            return false;
        }

        var found = false;

        Span<int> stack = stackalloc int[64];

        var stackCount = 0;

        stack[stackCount++] = 0;

        while (stackCount > 0)
        {
            var node = _nodes[stack[--stackCount]];

            if (!IntersectsBounds(node, ray, distance))
            {
                continue;
            }

            if (node.IsLeaf)
            {
                for (var index = node.Start;
                    index < node.Start + node.Count;
                    ++index)
                {
                    if (TryHitTriangle(
                        _triangles[_indices[index]],
                        ray,
                        distance,
                        out var triangleDistance,
                        out var triangleHit))
                    {
                        distance = triangleDistance;
                        hit = triangleHit;
                        found = true;
                    }
                }
            }
            else
            {
                if (stackCount + 2 > stack.Length)
                {
                    throw new InvalidOperationException(
                        "The triangle BVH traversal stack overflowed.");
                }

                stack[stackCount++] = node.Left;
                stack[stackCount++] = node.Right;
            }
        }

        return found;
    }

    private int Build(
        List<BvhNode> nodes,
        int start,
        int count)
    {
        var minimum = new Vec3(
            double.MaxValue,
            double.MaxValue,
            double.MaxValue);

        var maximum = new Vec3(
            double.MinValue,
            double.MinValue,
            double.MinValue);

        for (var index = start; index < start + count; ++index)
        {
            var triangle = _triangles[_indices[index]];

            minimum = Min(minimum, triangle.V0);
            minimum = Min(minimum, triangle.V1);
            minimum = Min(minimum, triangle.V2);

            maximum = Max(maximum, triangle.V0);
            maximum = Max(maximum, triangle.V1);
            maximum = Max(maximum, triangle.V2);
        }

        var nodeIndex = nodes.Count;

        nodes.Add(default);

        if (count <= LeafSize)
        {
            nodes[nodeIndex] = new BvhNode(
                minimum,
                maximum,
                -1,
                -1,
                start,
                count);

            return nodeIndex;
        }

        var centroidMinimum = new Vec3(
            double.MaxValue,
            double.MaxValue,
            double.MaxValue);

        var centroidMaximum = new Vec3(
            double.MinValue,
            double.MinValue,
            double.MinValue);

        for (var index = start; index < start + count; ++index)
        {
            var centroid = Centroid(_triangles[_indices[index]]);

            centroidMinimum = Min(centroidMinimum, centroid);
            centroidMaximum = Max(centroidMaximum, centroid);
        }

        var extent = centroidMaximum - centroidMinimum;

        var axis = extent.X > extent.Y
            ? extent.X > extent.Z ? 0 : 2
            : extent.Y > extent.Z ? 1 : 2;

        Array.Sort(
            _indices,
            start,
            count,
            Comparer<int>.Create(
                (left, right) => Axis(
                    Centroid(_triangles[left]),
                    axis).CompareTo(Axis(
                        Centroid(_triangles[right]),
                        axis))));

        var middle = start + count / 2;

        var leftChild = Build(nodes, start, middle - start);

        var rightChild = Build(nodes, middle, start + count - middle);

        nodes[nodeIndex] = new BvhNode(
            minimum,
            maximum,
            leftChild,
            rightChild,
            0,
            0);

        return nodeIndex;
    }

    private static bool IntersectsBounds(
        in BvhNode node,
        in Ray ray,
        double maxDistance)
    {
        var minimum = 0.0;

        var maximum = maxDistance;

        return IntersectsSlab(
                ray.Origin.X,
                ray.Direction.X,
                node.Min.X,
                node.Max.X,
                ref minimum,
                ref maximum)
            && IntersectsSlab(
                ray.Origin.Y,
                ray.Direction.Y,
                node.Min.Y,
                node.Max.Y,
                ref minimum,
                ref maximum)
            && IntersectsSlab(
                ray.Origin.Z,
                ray.Direction.Z,
                node.Min.Z,
                node.Max.Z,
                ref minimum,
                ref maximum);
    }

    private static bool IntersectsSlab(
        double origin,
        double direction,
        double minimum,
        double maximum,
        ref double near,
        ref double far)
    {
        if (Math.Abs(direction) < 1e-12)
        {
            return origin >= minimum && origin <= maximum;
        }

        var inverse = 1.0 / direction;

        var first = (minimum - origin) * inverse;

        var second = (maximum - origin) * inverse;

        if (first > second)
        {
            (first, second) = (second, first);
        }

        near = Math.Max(near, first);

        far = Math.Min(far, second);

        return far >= near;
    }

    private static bool TryHitTriangle(
        in Triangle triangle,
        in Ray ray,
        double maxDistance,
        out double distance,
        out Hit hit)
    {
        distance = maxDistance;
        hit = default;

        var edge1 = triangle.V1 - triangle.V0;

        var edge2 = triangle.V2 - triangle.V0;

        var p = Vec3.Cross(ray.Direction, edge2);

        var determinant = Vec3.Dot(edge1, p);

        if (Math.Abs(determinant) < 1e-12)
        {
            return false;
        }

        var inverse = 1.0 / determinant;

        var offset = ray.Origin - triangle.V0;

        var u = Vec3.Dot(offset, p) * inverse;

        if (u is < 0 or > 1)
        {
            return false;
        }

        var q = Vec3.Cross(offset, edge1);

        var v = Vec3.Dot(ray.Direction, q) * inverse;

        if (v < 0 || u + v > 1)
        {
            return false;
        }

        var candidate = Vec3.Dot(edge2, q) * inverse;

        if (candidate <= Epsilon || candidate >= maxDistance)
        {
            return false;
        }

        var normal = TryNormalize(
            triangle.N0 * (1 - u - v)
                + triangle.N1 * u
                + triangle.N2 * v,
            Vec3.Normalize(Vec3.Cross(edge1, edge2)));

        distance = candidate;

        hit = new Hit(
            ray.Origin + ray.Direction * candidate,
            normal,
            Vec3.Zero,
            triangle.Albedo,
            Brdf.Diffuse,
            false);

        return true;
    }

    private static Vec3 Centroid(Triangle triangle)
    {
        return (triangle.V0 + triangle.V1 + triangle.V2) / 3.0;
    }

    private static Vec3 TryNormalize(Vec3 value, Vec3 fallback)
    {
        var lengthSquared = Vec3.Dot(value, value);

        return lengthSquared > 1e-12
            ? value / Math.Sqrt(lengthSquared)
            : fallback;
    }

    private static double Axis(Vec3 value, int axis)
    {
        return axis switch
        {
            0 => value.X,
            1 => value.Y,
            _ => value.Z,
        };
    }

    private static Vec3 Min(Vec3 left, Vec3 right)
    {
        return new Vec3(
            Math.Min(left.X, right.X),
            Math.Min(left.Y, right.Y),
            Math.Min(left.Z, right.Z));
    }

    private static Vec3 Max(Vec3 left, Vec3 right)
    {
        return new Vec3(
            Math.Max(left.X, right.X),
            Math.Max(left.Y, right.Y),
            Math.Max(left.Z, right.Z));
    }
}

// One Cornell box participant: a sphere with emission, albedo and a
// BRDF class. Walls are spheres of radius 1e5, as in smallpt.

internal readonly record struct Sphere(
    double Radius,
    Vec3 Center,
    Vec3 Emission,
    Vec3 Albedo,
    Brdf Brdf);

internal enum Brdf
{
    Diffuse,
    Specular,
    Glass,
}

internal readonly record struct Ray(
    Vec3 Origin,
    Vec3 Direction);

// Double-precision 3-vector with the operator surface the tracer
// needs; System.Numerics is single precision, too weak for
// double-precision path tracing accumulation math.

internal readonly record struct Vec3(
    double X,
    double Y,
    double Z)
{
    // smallpt's Vec(x_) fills the remaining channels with zero.

    public Vec3(double x)
        : this(x, 0, 0)
    {
    }

    public static Vec3 UnitX => new(1, 0, 0);

    public static Vec3 Zero => default;

    public static Vec3 operator +(Vec3 left, Vec3 right)
    {
        return new Vec3(left.X + right.X, left.Y + right.Y, left.Z + right.Z);
    }

    public static Vec3 operator -(Vec3 left, Vec3 right)
    {
        return new Vec3(left.X - right.X, left.Y - right.Y, left.Z - right.Z);
    }

    public static Vec3 operator -(Vec3 value)
    {
        return new Vec3(-value.X, -value.Y, -value.Z);
    }

    public static Vec3 operator *(Vec3 left, double scalar)
    {
        return new Vec3(left.X * scalar, left.Y * scalar, left.Z * scalar);
    }

    public static Vec3 operator *(double scalar, Vec3 right)
    {
        return right * scalar;
    }

    public static Vec3 operator /(Vec3 left, double scalar)
    {
        return new Vec3(left.X / scalar, left.Y / scalar, left.Z / scalar);
    }

    public static double Dot(Vec3 left, Vec3 right)
    {
        return left.X * right.X + left.Y * right.Y + left.Z * right.Z;
    }

    public static Vec3 Cross(Vec3 left, Vec3 right)
    {
        return new Vec3(
            left.Y * right.Z - left.Z * right.Y,
            left.Z * right.X - left.X * right.Z,
            left.X * right.Y - left.Y * right.X);
    }

    public static Vec3 Normalize(Vec3 value)
    {
        return value / Math.Sqrt(Dot(value, value));
    }

    // Component-wise product (smallpt's mult), used for the albedo
    // absorption of secondary radiance.

    public static Vec3 Mult(Vec3 left, Vec3 right)
    {
        return new Vec3(left.X * right.X, left.Y * right.Y, left.Z * right.Z);
    }
}
