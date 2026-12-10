using JOT.Core.Rendering.Meshes;
using System.Numerics;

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

    // Texture coordinates matching Corners, one per face corner, in the
    // same face order. V is 0 at the face top so the shared atlas tiles
    // appear upright on every side, the top, and the bottom.
    public static readonly Vector2[][] FaceUvs =
    [
        [new(0, 1), new(0, 0), new(1, 0),
         new(0, 1), new(1, 0), new(1, 1)],
        [new(0, 1), new(1, 1), new(1, 0),
         new(0, 1), new(1, 0), new(0, 0)],
        [new(0, 1), new(0, 0), new(1, 0),
         new(0, 1), new(1, 0), new(1, 1)],
        [new(0, 0), new(1, 0), new(1, 1),
         new(0, 0), new(1, 1), new(0, 1)],
        [new(0, 1), new(1, 1), new(1, 0),
         new(0, 1), new(1, 0), new(0, 0)],
        [new(1, 1), new(1, 0), new(0, 0),
         new(1, 1), new(0, 0), new(0, 1)],
    ];
}

/// <summary>
/// Converts the sparse voxel grid into one interleaved vertex buffer:
/// only faces exposed to an empty neighbor are emitted. Face texture
/// coordinates address the material atlas tile for the block's palette
/// entry.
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

            var material = VoxelMaterials.Get(pair.Value);

            for (var face = 0; face < VoxelGeometry.Directions.Length; ++face)
            {
                var direction = VoxelGeometry.Directions[face];

                if (world.Contains(cell + direction))
                {
                    continue;
                }

                var corners = VoxelGeometry.Corners[face];

                var uvs = VoxelGeometry.FaceUvs[face];

                for (var corner = 0; corner < corners.Length; ++corner)
                {
                    var uv = VoxelTextures.MapTileUv(
                        material.Id,
                        uvs[corner].X,
                        uvs[corner].Y);

                    vertices.Add(cell.X + corners[corner].X);
                    vertices.Add(cell.Y + corners[corner].Y);
                    vertices.Add(cell.Z + corners[corner].Z);

                    vertices.Add(material.Color.X);
                    vertices.Add(material.Color.Y);
                    vertices.Add(material.Color.Z);

                    vertices.Add(direction.X);
                    vertices.Add(direction.Y);
                    vertices.Add(direction.Z);

                    vertices.Add(uv.X);
                    vertices.Add(uv.Y);
                }
            }
        }

        return new Mesh("VoxelWorld", vertices.ToArray());
    }
}
