using JOT.Core.Rendering.Meshes;

namespace JOT.Core.Rendering.Sky;

/// <summary>
/// Represents a panoramic sky dome.
///
/// The geometry is a rounded upper hemisphere with a short skirt just
/// below the horizon so it closes against the ground plane; callers
/// place it (the template fixes it at the origin) and shader code
/// samples the panorama by the latitude-longitude UV layout.
/// </summary>
public sealed class SkyDome
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SkyDome"/> class.
    /// </summary>
    /// <param name="radius">Dome radius in world units.</param>
    /// <param name="slices">Number of segments around the dome.</param>
    /// <param name="stacks">Number of segments from zenith to horizon.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the radius is not positive or the segment counts are
    /// outside their supported ranges.
    /// </exception>
    public SkyDome(
        float radius,
        int slices = 32,
        int stacks = 8)
    {
        if (radius <= 0.0f)
        {
            throw new ArgumentOutOfRangeException(
                nameof(radius),
                radius,
                "Sky dome radius must be positive.");
        }

        if (slices < 3)
        {
            throw new ArgumentOutOfRangeException(
                nameof(slices),
                slices,
                "Sky dome slices must be at least three.");
        }

        if (stacks < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(stacks),
                stacks,
                "Sky dome stacks must be at least one.");
        }

        Geometry = new Mesh(
            "SkyDome",
            CreateVertices(radius, slices, stacks));
    }

    /// <summary>
    /// Gets the sky dome mesh.
    /// </summary>
    public Mesh Geometry { get; }

    private static float[] CreateVertices(
        float radius,
        int slices,
        int stacks)
    {
        // A short skirt below the horizon closes the seam against the
        // ground without wrapping the panorama's white lower half
        // around the dome (which read as a square backdrop). The
        // below-horizon vertices sample the horizon row, so the skirt
        // stays sky-coloured.
        var maxPolarAngle = MathF.PI / 2.0f * 1.03f;

        var vertices = new float[slices * stacks * 6 * Mesh.ComponentsPerVertex];

        var current = 0;

        for (var stack = 0; stack < stacks; ++stack)
        {
            var theta0 = maxPolarAngle * stack / stacks;
            var theta1 = maxPolarAngle * (stack + 1) / stacks;

            for (var slice = 0; slice < slices; ++slice)
            {
                var phi0 = 2.0f * MathF.PI * slice / slices;
                var phi1 = 2.0f * MathF.PI * (slice + 1) / slices;

                var a = ComputeVertex(radius, theta0, phi0);
                var b = ComputeVertex(radius, theta1, phi0);
                var c = ComputeVertex(radius, theta1, phi1);
                var d = ComputeVertex(radius, theta0, phi1);

                current = WriteTriangle(
                    vertices,
                    current,
                    a,
                    b,
                    c);

                current = WriteTriangle(
                    vertices,
                    current,
                    a,
                    c,
                    d);
            }
        }

        return vertices;
    }

    private static (float X, float Y, float Z, float U, float V) ComputeVertex(
        float radius,
        float theta,
        float phi)
    {
        // These panoramas are equirectangular full spheres: the sky
        // fills the top half and everything from the horizon (V = 0.5)
        // down is white filler. Map the dome's zenith-to-horizon arc
        // onto that sky band and hold the below-horizon skirt at the
        // horizon row, so the white lower half is never sampled.
        // horizonV stays just above 0.5 so linear filtering never
        // reaches the first white row.

        const float horizonV = 0.49f;

        var v = theta <= MathF.PI / 2.0f
            ? theta / (MathF.PI / 2.0f) * horizonV
            : horizonV;

        return (
            radius * MathF.Sin(theta) * MathF.Cos(phi),
            radius * MathF.Cos(theta),
            radius * MathF.Sin(theta) * MathF.Sin(phi),
            phi / (2.0f * MathF.PI),
            v);
    }

    private static int WriteTriangle(
        float[] vertices,
        int current,
        (float X, float Y, float Z, float U, float V) a,
        (float X, float Y, float Z, float U, float V) b,
        (float X, float Y, float Z, float U, float V) c)
    {
        current = WriteVertex(
            vertices,
            current,
            a);

        current = WriteVertex(
            vertices,
            current,
            b);

        return WriteVertex(
            vertices,
            current,
            c);
    }

    private static int WriteVertex(
        float[] vertices,
        int current,
        (float X, float Y, float Z, float U, float V) vertex)
    {
        vertices[current++] = vertex.X;
        vertices[current++] = vertex.Y;
        vertices[current++] = vertex.Z;
        vertices[current++] = 1.0f;
        vertices[current++] = 1.0f;
        vertices[current++] = 1.0f;
        // The sky dome is not lit; the normal is a placeholder required
        // by the fixed vertex layout.
        vertices[current++] = 0.0f;
        vertices[current++] = 1.0f;
        vertices[current++] = 0.0f;
        vertices[current++] = vertex.U;
        vertices[current++] = vertex.V;

        return current;
    }
}
