using System.Text.Json;

namespace JOT.Demos.VoxelEditor;

/// <summary>
/// Writes a voxel world as a single text glTF 2.0 `.gltf` document. The
/// binary buffer is embedded as a base64 `data:` URI, so the save folder
/// holds only model files and never a sidecar `.bin`. Geometry is one
/// primitive per block material (visible faces only), and the exact
/// sparse grid is stored in the standard `extras` object so a reload is
/// lossless even when a block is fully enclosed and contributes no
/// faces.
/// </summary>
internal static class VoxelGltfExporter
{
    private const int PositionComponentType = 5126; // FLOAT
    private const int IndexComponentType = 5125;    // UNSIGNED_INT
    private const int ArrayBuffer = 34962;
    private const int ElementArrayBuffer = 34963;

    public static void Export(
        string path,
        VoxelWorld world)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(world);

        if (world.Count == 0)
        {
            throw new InvalidOperationException(
                "Cannot export an empty voxel world; place at least one block.");
        }

        var fullPath = Path.GetFullPath(path);

        if (!string.Equals(
                Path.GetExtension(fullPath),
                ".gltf",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "Voxel export writes text glTF only; use a .gltf "
                + "extension (not .glb).",
                nameof(path));
        }

        var directory = Path.GetDirectoryName(fullPath)
            ?? throw new InvalidOperationException(
                $"Cannot determine the directory of '{fullPath}'.");

        Directory.CreateDirectory(directory);

        var primitives = BuildPrimitives(world);

        var binary = WriteBinary(primitives);

        var bufferUri = "data:application/octet-stream;base64,"
            + Convert.ToBase64String(binary);

        var bufferViews = new List<Dictionary<string, object?>>();

        var accessors = new List<Dictionary<string, object?>>();

        for (var index = 0; index < primitives.Count; ++index)
        {
            var primitive = primitives[index];

            primitive.PositionAccessor = AddAccessor(
                accessors,
                AddView(
                    bufferViews,
                    primitive.PositionOffset,
                    primitive.PositionLength,
                    ArrayBuffer),
                PositionComponentType,
                primitive.Positions.Count / 3,
                "VEC3",
                primitive.Minimum,
                primitive.Maximum);

            primitive.NormalAccessor = AddAccessor(
                accessors,
                AddView(
                    bufferViews,
                    primitive.NormalOffset,
                    primitive.NormalLength,
                    ArrayBuffer),
                PositionComponentType,
                primitive.Normals.Count / 3,
                "VEC3",
                null,
                null);

            primitive.IndexAccessor = AddAccessor(
                accessors,
                AddView(
                    bufferViews,
                    primitive.IndexOffset,
                    primitive.IndexLength,
                    ElementArrayBuffer),
                IndexComponentType,
                primitive.Indices.Count,
                "SCALAR",
                null,
                null);
        }

        var document = new Dictionary<string, object?>
        {
            ["asset"] = new Dictionary<string, object?>
            {
                ["version"] = "2.0",
                ["generator"] = "JOT.NET VoxelEditor",
            },
            ["scene"] = 0,
            ["scenes"] = new[]
            {
                new Dictionary<string, object?>
                {
                    ["nodes"] = new[] { 0 },
                },
            },
            ["nodes"] = new[]
            {
                new Dictionary<string, object?>
                {
                    ["name"] = "VoxelWorld",
                    ["mesh"] = 0,
                },
            },
            ["meshes"] = new[]
            {
                new Dictionary<string, object?>
                {
                    ["name"] = "VoxelWorld",
                    ["primitives"] = primitives.Select(
                        primitive => new Dictionary<string, object?>
                        {
                            ["attributes"] = new Dictionary<string, object?>
                            {
                                ["POSITION"] = primitive.PositionAccessor,
                                ["NORMAL"] = primitive.NormalAccessor,
                            },
                            ["indices"] = primitive.IndexAccessor,
                            ["material"] = primitive.MaterialIndex,
                            ["mode"] = 4,
                        }).ToArray(),
                },
            },
            ["materials"] = VoxelMaterials.All.Select(
                material => new Dictionary<string, object?>
                {
                    ["name"] = material.Name,
                    ["pbrMetallicRoughness"] =
                        new Dictionary<string, object?>
                        {
                            ["baseColorFactor"] = new[]
                            {
                                material.Color.X,
                                material.Color.Y,
                                material.Color.Z,
                                1.0f,
                            },
                            ["metallicFactor"] = 0.0f,
                            ["roughnessFactor"] = 0.9f,
                        },
                }).ToArray(),
            ["buffers"] = new[]
            {
                new Dictionary<string, object?>
                {
                    ["uri"] = bufferUri,
                    ["byteLength"] = binary.Length,
                },
            },
            ["bufferViews"] = bufferViews,
            ["accessors"] = accessors,
            ["extras"] = new Dictionary<string, object?>
            {
                ["jotVoxels"] = new Dictionary<string, object?>
                {
                    ["version"] = 1,
                    ["blocks"] = world.Blocks
                        .OrderBy(pair => pair.Key.X)
                        .ThenBy(pair => pair.Key.Y)
                        .ThenBy(pair => pair.Key.Z)
                        .Select(pair => new Dictionary<string, object?>
                        {
                            ["x"] = pair.Key.X,
                            ["y"] = pair.Key.Y,
                            ["z"] = pair.Key.Z,
                            ["type"] = pair.Value,
                        })
                        .ToArray(),
                },
            },
        };

        var json = JsonSerializer.Serialize(
            document,
            new JsonSerializerOptions
            {
                WriteIndented = true,
            });

        File.WriteAllText(fullPath, json);
    }

    private static int AddView(
        List<Dictionary<string, object?>> views,
        long byteOffset,
        long byteLength,
        int target)
    {
        views.Add(new Dictionary<string, object?>
        {
            ["buffer"] = 0,
            ["byteOffset"] = byteOffset,
            ["byteLength"] = byteLength,
            ["target"] = target,
        });

        return views.Count - 1;
    }

    private static int AddAccessor(
        List<Dictionary<string, object?>> accessors,
        int view,
        int componentType,
        int count,
        string type,
        float[]? minimum,
        float[]? maximum)
    {
        var accessor = new Dictionary<string, object?>
        {
            ["bufferView"] = view,
            ["componentType"] = componentType,
            ["count"] = count,
            ["type"] = type,
        };

        if (minimum is not null && maximum is not null)
        {
            accessor["min"] = minimum;
            accessor["max"] = maximum;
        }

        accessors.Add(accessor);

        return accessors.Count - 1;
    }

    private static List<PrimitiveData> BuildPrimitives(VoxelWorld world)
    {
        var primitives = new List<PrimitiveData>();

        for (var materialIndex = 0;
            materialIndex < VoxelMaterials.Count;
            ++materialIndex)
        {
            var type = (byte)(materialIndex + 1);

            var primitive = new PrimitiveData
            {
                MaterialIndex = materialIndex,
            };

            foreach (var pair in world.Blocks)
            {
                if (pair.Value != type)
                {
                    continue;
                }

                var cell = pair.Key;

                for (var face = 0;
                    face < VoxelGeometry.Directions.Length;
                    ++face)
                {
                    var direction = VoxelGeometry.Directions[face];

                    if (world.Contains(cell + direction))
                    {
                        continue;
                    }

                    foreach (var corner in VoxelGeometry.Corners[face])
                    {
                        primitive.Positions.Add(cell.X + corner.X);
                        primitive.Positions.Add(cell.Y + corner.Y);
                        primitive.Positions.Add(cell.Z + corner.Z);

                        primitive.Normals.Add(direction.X);
                        primitive.Normals.Add(direction.Y);
                        primitive.Normals.Add(direction.Z);
                    }

                    var baseVertex = (uint)(primitive.Positions.Count / 3 - 6);

                    for (var corner = 0; corner < 6; ++corner)
                    {
                        primitive.Indices.Add(baseVertex + (uint)corner);
                    }
                }
            }

            if (primitive.Positions.Count == 0)
            {
                continue;
            }

            var minimum = new[]
            {
                float.MaxValue,
                float.MaxValue,
                float.MaxValue,
            };

            var maximum = new[]
            {
                float.MinValue,
                float.MinValue,
                float.MinValue,
            };

            for (var index = 0; index < primitive.Positions.Count; index += 3)
            {
                for (var axis = 0; axis < 3; ++axis)
                {
                    var value = primitive.Positions[index + axis];

                    minimum[axis] = Math.Min(minimum[axis], value);
                    maximum[axis] = Math.Max(maximum[axis], value);
                }
            }

            primitive.Minimum = minimum;
            primitive.Maximum = maximum;

            primitives.Add(primitive);
        }

        return primitives;
    }

    private static byte[] WriteBinary(
        List<PrimitiveData> primitives)
    {
        using var stream = new MemoryStream();

        using var writer = new BinaryWriter(stream);

        foreach (var primitive in primitives)
        {
            Align(writer);

            primitive.PositionOffset = stream.Position;

            foreach (var value in primitive.Positions)
            {
                writer.Write(value);
            }

            primitive.PositionLength = stream.Position - primitive.PositionOffset;

            Align(writer);

            primitive.NormalOffset = stream.Position;

            foreach (var value in primitive.Normals)
            {
                writer.Write(value);
            }

            primitive.NormalLength = stream.Position - primitive.NormalOffset;

            Align(writer);

            primitive.IndexOffset = stream.Position;

            foreach (var value in primitive.Indices)
            {
                writer.Write(value);
            }

            primitive.IndexLength = stream.Position - primitive.IndexOffset;
        }

        writer.Flush();

        return stream.ToArray();
    }

    private static void Align(BinaryWriter writer)
    {
        while (writer.BaseStream.Position % 4 != 0)
        {
            writer.Write((byte)0);
        }
    }

    private sealed class PrimitiveData
    {
        public int MaterialIndex { get; init; }

        public List<float> Positions { get; } = [];

        public List<float> Normals { get; } = [];

        public List<uint> Indices { get; } = [];

        public float[] Minimum { get; set; } = [];

        public float[] Maximum { get; set; } = [];

        public int PositionAccessor { get; set; }

        public int NormalAccessor { get; set; }

        public int IndexAccessor { get; set; }

        public long PositionOffset { get; set; }

        public long NormalOffset { get; set; }

        public long IndexOffset { get; set; }

        public long PositionLength { get; set; }

        public long NormalLength { get; set; }

        public long IndexLength { get; set; }
    }
}
