using JOT.Infrastructure.Assimp.Importing;
using System.Numerics;

namespace JOT.Demos.VoxelEditor;

/// <summary>
/// Builds one square material atlas from the lambertian PNGs under
/// <c>assets/textures/materials</c>. Every palette entry owns one tile,
/// laid out in the palette order, so block faces and the on-screen
/// picker swatches share the same texture. Tile 0 is the "no texture"
/// entry: solid white, which lets the block's vertex color show through
/// unmodified.
/// </summary>
internal static class VoxelTextures
{
    /// <summary>
    /// Edge length in pixels of one atlas tile.
    /// </summary>
    public const int TileSize = 256;

    /// <summary>
    /// Number of tiles per atlas row.
    /// </summary>
    public const int Columns = 4;

    /// <summary>
    /// Number of atlas rows; one tile per palette entry.
    /// </summary>
    public const int Rows = 4;

    /// <summary>
    /// Atlas width in pixels.
    /// </summary>
    public const int AtlasWidth = TileSize * Columns;

    /// <summary>
    /// Atlas height in pixels.
    /// </summary>
    public const int AtlasHeight = TileSize * Rows;

    /// <summary>
    /// Finds the shared material texture folder by walking up from the
    /// build output, the same lookup the other demos use for assets.
    /// </summary>
    /// <exception cref="DirectoryNotFoundException">
    /// Thrown when the folder is not present above the build output.
    /// </exception>
    public static string FindMaterialsFolder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate = Path.Combine(
                directory.FullName,
                "assets",
                "textures",
                "materials");

            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "Could not find assets/textures/materials relative to the "
            + "build output.");
    }

    /// <summary>
    /// Loads every palette texture and writes it, downsampled to
    /// <see cref="TileSize"/>, into its atlas tile. Missing textures
    /// fail loudly, matching the asset rules used by the other demos.
    /// </summary>
    /// <param name="materialsFolder">
    /// The folder that holds the per-material subfolders.
    /// </param>
    /// <returns>RGBA pixels, four bytes per texel, rows top to bottom.</returns>
    public static byte[] BuildAtlasPixels(string materialsFolder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(materialsFolder);

        // The whole atlas starts white: tile 0 (None) stays white, and
        // any unused tiles never show.

        var pixels = new byte[AtlasWidth * AtlasHeight * 4];

        for (var offset = 0; offset < pixels.Length; offset += 4)
        {
            pixels[offset + 0] = byte.MaxValue;
            pixels[offset + 1] = byte.MaxValue;
            pixels[offset + 2] = byte.MaxValue;
            pixels[offset + 3] = byte.MaxValue;
        }

        var loader = new StbImageLoader();

        for (var index = 1; index < VoxelMaterials.Count; ++index)
        {
            var material = VoxelMaterials.All[index];

            var path = Path.Combine(
                materialsFolder,
                material.Texture,
                material.Texture + "-lambertian.png");

            if (!File.Exists(path))
            {
                throw new FileNotFoundException(
                    $"Material texture not found: '{path}'.",
                    path);
            }

            var image = loader.Load(path);

            var tile = GetTile(material.Id);

            BlitDownsampled(
                pixels,
                image,
                tile.Column * TileSize,
                tile.Row * TileSize);
        }

        return pixels;
    }

    /// <summary>
    /// Maps one palette ID to its atlas tile.
    /// </summary>
    /// <param name="id">One-based palette ID.</param>
    /// <returns>Zero-based tile column and row.</returns>
    public static (int Column, int Row) GetTile(byte id)
    {
        var tile = id - 1;

        return (tile % Columns, tile / Columns);
    }

    /// <summary>
    /// Maps a coordinate inside a block face (0 to 1) onto the material's
    /// own atlas tile, inset by half a texel so the linear filter never
    /// reaches a neighbouring tile.
    /// </summary>
    /// <param name="id">One-based palette ID.</param>
    /// <param name="u">Horizontal face coordinate.</param>
    /// <param name="v">Vertical face coordinate (0 is the face top).</param>
    /// <returns>Atlas texture coordinate.</returns>
    public static Vector2 MapTileUv(byte id, float u, float v)
    {
        var tile = GetTile(id);

        return new Vector2(
            (tile.Column * TileSize + u * (TileSize - 1) + 0.5f)
                / AtlasWidth,
            (tile.Row * TileSize + v * (TileSize - 1) + 0.5f)
                / AtlasHeight);
    }

    /// <summary>
    /// Returns the atlas rectangle covered by one tile, used by the
    /// picker swatch quads.
    /// </summary>
    /// <param name="id">One-based palette ID.</param>
    /// <returns>U0, V0 (top-left) and U1, V1 (bottom-right).</returns>
    public static (float U0, float V0, float U1, float V1) GetTileRect(byte id)
    {
        var tile = GetTile(id);

        var left = (tile.Column * TileSize + 0.5f) / AtlasWidth;
        var right = ((tile.Column + 1) * TileSize - 0.5f) / AtlasWidth;
        var top = (tile.Row * TileSize + 0.5f) / AtlasHeight;
        var bottom = ((tile.Row + 1) * TileSize - 0.5f) / AtlasHeight;

        return (left, top, right, bottom);
    }

    private static void BlitDownsampled(
        byte[] destination,
        RawImage image,
        int outputLeft,
        int outputTop)
    {
        // Box filter: every destination texel averages the source texels
        // it covers, so 1024x1024 photos shrink to 256x256 tiles without
        // aliasing.

        for (var outputY = 0; outputY < TileSize; ++outputY)
        {
            var sourceTop = outputY * image.Height / TileSize;

            var sourceBottom = Math.Max(
                sourceTop + 1,
                (outputY + 1) * image.Height / TileSize);

            for (var outputX = 0; outputX < TileSize; ++outputX)
            {
                var sourceLeft = outputX * image.Width / TileSize;

                var sourceRight = Math.Max(
                    sourceLeft + 1,
                    (outputX + 1) * image.Width / TileSize);

                var red = 0;
                var green = 0;
                var blue = 0;
                var alpha = 0;
                var count = 0;

                for (var sourceY = sourceTop; sourceY < sourceBottom; ++sourceY)
                {
                    for (var sourceX = sourceLeft;
                        sourceX < sourceRight;
                        ++sourceX)
                    {
                        var source =
                            (sourceY * image.Width + sourceX) * 4;

                        red += image.Pixels[source + 0];
                        green += image.Pixels[source + 1];
                        blue += image.Pixels[source + 2];
                        alpha += image.Pixels[source + 3];
                        ++count;
                    }
                }

                var target = ((outputTop + outputY) * AtlasWidth
                    + outputLeft
                    + outputX) * 4;

                destination[target + 0] = (byte)(red / count);
                destination[target + 1] = (byte)(green / count);
                destination[target + 2] = (byte)(blue / count);
                destination[target + 3] = (byte)(alpha / count);
            }
        }
    }
}
