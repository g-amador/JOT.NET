using JOT.Infrastructure.Assimp.Importing;
using System.Text.Json;

namespace JOT.Demos.VoxelEditor;

/// <summary>
/// Reads the editor's text glTF back into the exact voxel grid. The
/// lossless grid lives in the standard `extras` object
/// (`extras.jotVoxels`); the triangle geometry is still normal glTF,
/// which the validation path proves by importing the same file through
/// Assimp.
/// </summary>
internal static class VoxelGltfImporter
{
    private const int SupportedVersion = 1;

    public static VoxelWorld Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                $"Voxel file not found: '{path}'.",
                path);
        }

        var text = File.ReadAllText(path);

        if (!text.TrimStart().StartsWith('{'))
        {
            throw new InvalidOperationException(
                $"'{path}' is not a text glTF file (expected JSON, "
                + "not a binary .glb).");
        }

        using var document = JsonDocument.Parse(text);

        var root = document.RootElement;

        if (!root.TryGetProperty("asset", out var asset)
            || !asset.TryGetProperty("version", out var assetVersion)
            || assetVersion.GetString() != "2.0")
        {
            throw new InvalidOperationException(
                $"'{path}' does not declare glTF asset version 2.0.");
        }

        if (!root.TryGetProperty("extras", out var extras)
            || !extras.TryGetProperty("jotVoxels", out var voxels))
        {
            throw new InvalidOperationException(
                $"'{path}' has no extras.jotVoxels grid; only files "
                + "written by VoxelEditor can be reloaded exactly.");
        }

        var version = voxels.GetProperty("version").GetInt32();

        if (version != SupportedVersion)
        {
            throw new InvalidOperationException(
                $"Unsupported jotVoxels version {version} in '{path}' "
                + $"(expected {SupportedVersion}).");
        }

        var world = new VoxelWorld();

        foreach (var block in voxels.GetProperty("blocks").EnumerateArray())
        {
            var cell = new Int3(
                block.GetProperty("x").GetInt32(),
                block.GetProperty("y").GetInt32(),
                block.GetProperty("z").GetInt32());

            var type = block.GetProperty("type").GetByte();

            if (!world.Set(cell, type))
            {
                throw new InvalidOperationException(
                    $"'{path}' repeats the voxel cell {cell}.");
            }
        }

        return world;
    }

    /// <summary>
    /// Imports the written file through the engine's Assimp glue and
    /// returns its triangle count. Used by the self-test to prove the
    /// JSON document with its embedded buffer is a real glTF, not only
    /// editor metadata.
    /// </summary>
    public static int ValidateWithAssimp(string path)
    {
        using var importer = new AssimpModelImporter();

        var model = importer.Import(path);

        var triangles = 0;

        foreach (var mesh in model.Meshes)
        {
            if (mesh.Indices.Length % 3 != 0)
            {
                throw new InvalidOperationException(
                    $"Imported mesh '{mesh.Name}' does not hold whole triangles.");
            }

            triangles += mesh.Indices.Length / 3;
        }

        if (model.Meshes.Count == 0 || triangles == 0)
        {
            throw new InvalidOperationException(
                $"Assimp imported '{path}' without geometry.");
        }

        return triangles;
    }
}
