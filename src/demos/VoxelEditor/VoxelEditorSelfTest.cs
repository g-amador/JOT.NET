using System.Numerics;

namespace JOT.Demos.VoxelEditor;

/// <summary>
/// Headless validation for the editor: texture atlas, per-material face
/// UV mapping, model naming and deletion, embedded-buffer export, exact
/// reload and Assimp import.
/// </summary>
internal static class VoxelEditorSelfTest
{
    /// <summary>
    /// Runs every check and returns a process exit code.
    /// </summary>
    public static int Run()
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

        var world = VoxelScenes.CreateSelfTest();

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
                    VoxelModelFiles.NextName("demo-check", namingFolder)
                        == "demo-check1");

                File.WriteAllText(
                    VoxelModelFiles.PathFor(namingFolder, "demo-check1"),
                    "{}");

                Check(
                    "F5 skips an existing demo-check1 and saves demo-check2",
                    VoxelModelFiles.NextName("demo-check", namingFolder)
                        == "demo-check2");

                Check(
                    "F5 advances an already numbered name",
                    VoxelModelFiles.NextName("demo-check2", namingFolder)
                        == "demo-check3");

                File.WriteAllText(
                    VoxelModelFiles.PathFor(namingFolder, "keep-me"),
                    "{}");

                File.WriteAllText(
                    VoxelModelFiles.PathFor(namingFolder, "delete-me"),
                    "{}");

                VoxelModelFiles.Delete(namingFolder, "delete-me");

                Check(
                    "F7 deletes only the selected model",
                    !File.Exists(
                        VoxelModelFiles.PathFor(namingFolder, "delete-me"))
                        && File.Exists(
                            VoxelModelFiles.PathFor(namingFolder, "keep-me")));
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

    private static int CountVisibleTriangles(VoxelWorld world)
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
}
