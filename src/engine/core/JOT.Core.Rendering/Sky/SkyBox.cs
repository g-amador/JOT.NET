using JOT.Core.Rendering.Meshes;

namespace JOT.Core.Rendering.Sky;

/// <summary>
/// Represents a sky cube textured through a cube map.
///
/// The geometry spans 0..size in Y, so its floor sits at the local
/// origin and the walls and ceiling rise above it; it is centred on
/// X/Z. Callers place it, and shader code samples the cube map by the
/// direction from a fixed sampling point, which then acts as the view
/// direction. There is no geometry below the local origin.
/// </summary>
public sealed class SkyBox
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SkyBox"/> class.
    /// </summary>
    /// <param name="size">Cube edge length in world units.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the size is not positive.
    /// </exception>
    public SkyBox(float size)
    {
        if (size <= 0.0f)
        {
            throw new ArgumentOutOfRangeException(
                nameof(size),
                size,
                "Sky box size must be positive.");
        }

        Geometry = new Mesh(
            "SkyBox",
            CreateVertices(size / 2.0f));
    }

    /// <summary>
    /// Gets the sky cube mesh.
    /// </summary>
    public Mesh Geometry { get; }

    private static float[] CreateVertices(
        float half)
    {
        const int FaceCount = 6;

        const int VerticesPerFace = 6;

        // One triangle pair per face, ordered +Z, -Z, +X, -X, +Y, -Y.
        // Sampling is by direction, so the order only matters to callers
        // that slice the geometry (for example to drop the -Y floor).

        var faces = new[]
        {
            new[] { -half, -half,  half,  half, -half,  half,  half,  half,  half, -half, half,  half },
            new[] {  half, -half, -half, -half, -half, -half, -half,  half, -half,  half, half, -half },
            new[] {  half, -half,  half,  half, -half, -half,  half,  half, -half,  half, half,  half },
            new[] { -half, -half, -half, -half, -half,  half, -half,  half,  half, -half, half, -half },
            new[] { -half,  half,  half,  half,  half,  half,  half,  half, -half, -half, half, -half },
            new[] { -half, -half, -half,  half, -half, -half,  half, -half,  half, -half, -half,  half },
        };

        Span<int> cornerPattern =
        [
            0, 1, 2,
            0, 2, 3,
        ];

        var vertices = new float[FaceCount * VerticesPerFace * Mesh.ComponentsPerVertex];

        var current = 0;

        for (var face = 0; face < FaceCount; ++face)
        {
            var corners = faces[face];

            for (var i = 0; i < VerticesPerFace; ++i)
            {
                var corner = cornerPattern[i] * 3;

                vertices[current++] = corners[corner + 0];
                // The face table is centred on the origin. Shift Y up by
                // half so the finished cube spans 0..size with its floor
                // exactly at the local origin and no geometry below it.
                vertices[current++] = corners[corner + 1] + half;
                vertices[current++] = corners[corner + 2];
                vertices[current++] = 1.0f;
                vertices[current++] = 1.0f;
                vertices[current++] = 1.0f;
                // The sky box is not lit; the normal is a placeholder
                // required by the fixed vertex layout.
                vertices[current++] = 0.0f;
                vertices[current++] = 1.0f;
                vertices[current++] = 0.0f;
                vertices[current++] = 0.0f;
                vertices[current++] = 0.0f;
            }
        }

        return vertices;
    }
}
