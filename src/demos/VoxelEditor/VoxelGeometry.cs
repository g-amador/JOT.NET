using JOT.Core.Rendering.Meshes;

namespace JOT.Demos.VoxelEditor;

/// <summary>
/// Shared cube-face geometry for the renderer and the glTF exporter.
/// Every face contributes two triangles (six corners) and a unit
/// normal pointing out of the cell.
/// </summary>
internal static class VoxelGeometry
{
    public static readonly Int3[] Directions =
    [
        new(1, 0, 0),
        new(-1, 0, 0),
        new(0, 1, 0),
        new(0, -1, 0),
        new(0, 0, 1),
        new(0, 0, -1),
    ];

    // Corner offsets in the same order as Directions. Two triangles per
    // face; winding is irrelevant because the demo never enables face
    // culling.
    public static readonly Int3[][] Corners =
    [
        [new(1, 0, 0), new(1, 1, 0), new(1, 1, 1),
         new(1, 0, 0), new(1, 1, 1), new(1, 0, 1)],
        [new(0, 0, 0), new(0, 0, 1), new(0, 1, 1),
         new(0, 0, 0), new(0, 1, 1), new(0, 1, 0)],
        [new(0, 1, 0), new(0, 1, 1), new(1, 1, 1),
         new(0, 1, 0), new(1, 1, 1), new(1, 1, 0)],
        [new(0, 0, 0), new(1, 0, 0), new(1, 0, 1),
         new(0, 0, 0), new(1, 0, 1), new(0, 0, 1)],
        [new(0, 0, 1), new(1, 0, 1), new(1, 1, 1),
         new(0, 0, 1), new(1, 1, 1), new(0, 1, 1)],
        [new(0, 0, 0), new(0, 1, 0), new(1, 1, 0),
         new(0, 0, 0), new(1, 1, 0), new(1, 0, 0)],
    ];
}

/// <summary>
/// Converts the sparse voxel grid into one interleaved vertex buffer:
/// only faces exposed to an empty neighbor are emitted.
/// </summary>
internal static class VoxelMeshBuilder
{
    public static Mesh Build(VoxelWorld world)
    {
        ArgumentNullException.ThrowIfNull(world);

        var vertices = new List<float>(world.Count * 6 * 11);

        foreach (var pair in world.Blocks)
        {
            var cell = pair.Key;

            var color = VoxelMaterials.Get(pair.Value).Color;

            for (var face = 0; face < VoxelGeometry.Directions.Length; ++face)
            {
                var direction = VoxelGeometry.Directions[face];

                if (world.Contains(cell + direction))
                {
                    continue;
                }

                foreach (var corner in VoxelGeometry.Corners[face])
                {
                    vertices.Add(cell.X + corner.X);
                    vertices.Add(cell.Y + corner.Y);
                    vertices.Add(cell.Z + corner.Z);

                    vertices.Add(color.X);
                    vertices.Add(color.Y);
                    vertices.Add(color.Z);

                    vertices.Add(direction.X);
                    vertices.Add(direction.Y);
                    vertices.Add(direction.Z);

                    vertices.Add(0.0f);
                    vertices.Add(0.0f);
                }
            }
        }

        return new Mesh("VoxelWorld", vertices.ToArray());
    }
}
