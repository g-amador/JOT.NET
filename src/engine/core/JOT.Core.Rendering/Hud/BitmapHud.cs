using JOT.Core.Rendering.Meshes;

namespace JOT.Core.Rendering.Hud;

/// <summary>
/// A small code-generated bitmap font for on-screen help text.
///
/// The atlas holds a 5x7 glyph per character with a one-pixel dark
/// outline packed into 7x9 cells, so the linear texture filter never
/// crosses into a neighbouring glyph. Cell 0 of the atlas holds the
/// translucent bar texel sampled by the help background. Characters
/// outside the atlas fail loudly, matching the asset rules.
/// </summary>
public static class BitmapHud
{
    /// <summary>
    /// Characters baked into the atlas. Space and newline are handled by
    /// the text layout and must not appear here.
    /// </summary>
    public const string Charset =
        "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-./:|";

    /// <summary>
    /// Number of atlas cells per row.
    /// </summary>
    public const int AtlasColumns = 8;

    /// <summary>
    /// Glyph cell width in texels (5 glyph pixels plus two outline
    /// columns).
    /// </summary>
    public const int CellWidth = 7;

    /// <summary>
    /// Glyph cell height in texels (7 glyph pixels plus two outline
    /// rows).
    /// </summary>
    public const int CellHeight = 9;

    /// <summary>
    /// Extra vertical pixels between text lines at base scale.
    /// </summary>
    public const int LineGapPixels = 3;

    /// <summary>
    /// Design-space width the Core Template bakes its HUD against.
    /// </summary>
    public const float DesignWidth = 1280.0f;

    /// <summary>
    /// Design-space height the Core Template bakes its HUD against.
    /// </summary>
    public const float DesignHeight = 720.0f;

    /// <summary>
    /// Base glyph size multiplier at design scale.
    /// </summary>
    public const float BaseGlyphPixelScale = 3.0f;

    /// <summary>
    /// Number of atlas rows: one cell for the bar texel plus one cell
    /// per character.
    /// </summary>
    public static int AtlasRows =>
        (Charset.Length + 1 + AtlasColumns - 1) / AtlasColumns;

    /// <summary>
    /// Maps every atlas character to its cell index (the bar occupies
    /// cell 0).
    /// </summary>
    public static IReadOnlyDictionary<char, int> CreateCells()
    {
        var cells = new Dictionary<char, int>(Charset.Length);

        for (var i = 0; i < Charset.Length; ++i)
        {
            cells.Add(Charset[i], i + 1);
        }

        return cells;
    }

    /// <summary>
    /// Uniform scale for a framebuffer: the smaller of width/design and
    /// height/design, so text never stretches.
    /// </summary>
    public static float Scale(
        float viewportWidth,
        float viewportHeight)
    {
        return MathF.Max(
            0.1f,
            MathF.Min(
                viewportWidth / DesignWidth,
                viewportHeight / DesignHeight));
    }

    /// <summary>
    /// Builds the RGBA atlas pixels for the fixed character set.
    /// </summary>
    public static byte[] BuildAtlasPixels(
        IReadOnlyDictionary<char, int> cellsByCharacter,
        out int atlasWidth,
        out int atlasHeight)
    {
        ArgumentNullException.ThrowIfNull(cellsByCharacter);

        atlasWidth = AtlasColumns * CellWidth;

        atlasHeight = AtlasRows * CellHeight;

        var pixels = new byte[atlasWidth * atlasHeight * 4];

        var patterns = GetGlyphPatterns();

        // Bar texel: centered in cell 0 so quads sample a single texel.

        SetTexel(
            pixels,
            atlasWidth,
            CellWidth / 2,
            CellHeight / 2,
            12,
            18,
            36,
            210);

        for (var i = 0; i < patterns.Length; ++i)
        {
            var glyphCell = cellsByCharacter[patterns[i].Name];

            var cellX = (glyphCell % AtlasColumns) * CellWidth;
            var cellY = glyphCell / AtlasColumns * CellHeight;

            var rows = patterns[i].Rows;

            // Outline pass: every empty texel touching a '#' eight
            // neighbour becomes dark, so the glyph keeps its shape
            // against bright sky or ground.

            for (var row = 0; row < rows.Length; ++row)
            {
                for (var column = 0; column < rows[row].Length; ++column)
                {
                    if (rows[row][column] == '#')
                    {
                        continue;
                    }

                    var touchesGlyph = false;

                    for (var dy = -1; dy <= 1 && !touchesGlyph; ++dy)
                    {
                        for (var dx = -1; dx <= 1; ++dx)
                        {
                            var neighbourRow = row + dy;

                            var neighbourColumn = column + dx;

                            if (neighbourRow >= 0
                                && neighbourRow < rows.Length
                                && neighbourColumn >= 0
                                && neighbourColumn < rows[neighbourRow].Length
                                && rows[neighbourRow][neighbourColumn] == '#')
                            {
                                touchesGlyph = true;

                                break;
                            }
                        }
                    }

                    if (touchesGlyph)
                    {
                        SetTexel(
                            pixels,
                            atlasWidth,
                            cellX + 1 + column,
                            cellY + 1 + row,
                            10,
                            14,
                            28,
                            byte.MaxValue);
                    }
                }
            }

            // Glyph pass: warm white over the outline.

            for (var row = 0; row < rows.Length; ++row)
            {
                for (var column = 0; column < rows[row].Length; ++column)
                {
                    if (rows[row][column] == '#')
                    {
                        SetTexel(
                            pixels,
                            atlasWidth,
                            cellX + 1 + column,
                            cellY + 1 + row,
                            255,
                            236,
                            190,
                            byte.MaxValue);
                    }
                }
            }
        }

        return pixels;
    }

    /// <summary>
    /// Bakes text into clip-space quads on the fixed interleaved vertex
    /// layout. The block is bottom-left anchored and newline starts a new
    /// line below the previous one.
    /// </summary>
    public static float[] BuildTextVertices(
        string text,
        IReadOnlyDictionary<char, int> cellsByCharacter,
        float viewportWidth,
        float viewportHeight)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(cellsByCharacter);

        const int stride = Mesh.ComponentsPerVertex;

        var scale = Scale(viewportWidth, viewportHeight);

        var glyphPixelScale = BaseGlyphPixelScale * scale;

        var glyphAdvance = CellWidth * glyphPixelScale;

        var lineCount = 1;

        foreach (var character in text)
        {
            if (character == '\n')
            {
                ++lineCount;
            }
        }

        var lineAdvance = (CellHeight + LineGapPixels) * glyphPixelScale;

        // Pixel coordinates are top-origin (ClipY flips them). The
        // block is anchored so its last line keeps the original
        // 36-pixel bottom margin, and earlier lines stack above it.

        var textPixelX = 12.0f * scale;

        var textPixelY = viewportHeight
            - 36.0f * scale
            - (lineCount - 1) * lineAdvance;

        var glyphCount = 0;

        foreach (var character in text)
        {
            if (character != ' '
                && character != '\n'
                && !cellsByCharacter.ContainsKey(character))
            {
                throw new ArgumentException(
                    $"Character '{character}' has no glyph in the HUD font atlas.");
            }

            if (character is not ' ' and not '\n')
            {
                ++glyphCount;
            }
        }

        var vertices = new float[glyphCount * 6 * stride];

        var write = 0;

        var penX = textPixelX;

        var linePixelY = textPixelY;

        for (var i = 0; i < text.Length; ++i)
        {
            if (text[i] == '\n')
            {
                penX = textPixelX;

                linePixelY += lineAdvance;

                continue;
            }

            if (text[i] == ' ')
            {
                penX += glyphAdvance;

                continue;
            }

            var cell = cellsByCharacter[text[i]];

            var column = cell % AtlasColumns;
            var row = cell / AtlasColumns;

            // Sample the whole padded cell (glyph plus outline), texel
            // center to texel center, so the outline is drawn but linear
            // filtering never reaches a neighbor cell.

            var u0 = (column * CellWidth + 0.5f)
                / (AtlasColumns * CellWidth);
            var u1 = (column * CellWidth + CellWidth - 0.5f)
                / (AtlasColumns * CellWidth);
            var v0 = (row * CellHeight + 0.5f)
                / (AtlasRows * CellHeight);
            var v1 = (row * CellHeight + CellHeight - 0.5f)
                / (AtlasRows * CellHeight);

            var x0 = ClipX(penX, viewportWidth);
            var x1 = ClipX(penX + glyphAdvance, viewportWidth);

            var y0 = ClipY(linePixelY, viewportHeight);
            var y1 = ClipY(
                linePixelY + CellHeight * glyphPixelScale,
                viewportHeight);

            float[,] corners =
            {
                { x0, y0 },
                { x1, y0 },
                { x1, y1 },
                { x0, y1 },
            };

            float[,] cornerUvs =
            {
                { u0, v0 },
                { u1, v0 },
                { u1, v1 },
                { u0, v1 },
            };

            int[] quadIndices = { 0, 1, 2, 0, 2, 3 };

            foreach (var corner in quadIndices)
            {
                vertices[write + 0] = corners[corner, 0];
                vertices[write + 1] = corners[corner, 1];
                vertices[write + 2] = 0.0f;
                vertices[write + 3] = 1.0f;
                vertices[write + 4] = 1.0f;
                vertices[write + 5] = 1.0f;
                vertices[write + 6] = 0.0f;
                vertices[write + 7] = 0.0f;
                vertices[write + 8] = 1.0f;
                vertices[write + 9] = cornerUvs[corner, 0];
                vertices[write + 10] = cornerUvs[corner, 1];

                write += stride;
            }

            penX += glyphAdvance;
        }

        if (write != vertices.Length)
        {
            throw new InvalidOperationException(
                "HUD glyph mesh build covered unexpected vertex data.");
        }

        return vertices;
    }

    /// <summary>
    /// Bakes the translucent bar quad that sits behind the help text.
    /// The bar spans the longest line and all lines, bottom-left
    /// anchored.
    /// </summary>
    public static float[] BuildBarVertices(
        string text,
        float viewportWidth,
        float viewportHeight)
    {
        ArgumentNullException.ThrowIfNull(text);

        const int stride = Mesh.ComponentsPerVertex;

        var scale = Scale(viewportWidth, viewportHeight);

        var glyphPixelScale = BaseGlyphPixelScale * scale;

        var glyphAdvance = CellWidth * glyphPixelScale;

        var lineAdvance = (CellHeight + LineGapPixels) * glyphPixelScale;

        var lines = text.Split('\n');

        var longestLineLength = 0;

        foreach (var line in lines)
        {
            longestLineLength = System.Math.Max(longestLineLength, line.Length);
        }

        var textPixelX = 12.0f * scale;

        var textPixelY = viewportHeight
            - 36.0f * scale
            - (lines.Length - 1) * lineAdvance;

        // Pixel coordinates are top-origin, so the first line sits above
        // the last line and later lines increase pixel Y.

        var barPixelX = textPixelX - 6.0f * scale;
        var barPixelWidth = longestLineLength * glyphAdvance + 12.0f * scale;
        var barPixelTop = textPixelY - 4.0f * scale;
        var barPixelBottom = textPixelY
            + (lines.Length - 1) * lineAdvance
            + CellHeight * glyphPixelScale
            + 4.0f * scale;

        var u = BarU;
        var v = BarV;

        var x0 = ClipX(barPixelX, viewportWidth);
        var x1 = ClipX(barPixelX + barPixelWidth, viewportWidth);

        var y0 = ClipY(barPixelBottom, viewportHeight);
        var y1 = ClipY(barPixelTop, viewportHeight);

        var vertices = new float[6 * stride];

        float[,] corners =
        {
            { x0, y0 },
            { x1, y0 },
            { x1, y1 },
            { x0, y1 },
        };

        int[] quadIndices = { 0, 1, 2, 0, 2, 3 };

        var write = 0;

        foreach (var corner in quadIndices)
        {
            vertices[write + 0] = corners[corner, 0];
            vertices[write + 1] = corners[corner, 1];
            vertices[write + 2] = 0.0f;
            vertices[write + 3] = 1.0f;
            vertices[write + 4] = 1.0f;
            vertices[write + 5] = 1.0f;
            vertices[write + 6] = 0.0f;
            vertices[write + 7] = 0.0f;
            vertices[write + 8] = 1.0f;
            vertices[write + 9] = u;
            vertices[write + 10] = v;

            write += stride;
        }

        return vertices;
    }

    /// <summary>
    /// U coordinate of the dedicated bar texel.
    /// </summary>
    public static float BarU =>
        (CellWidth / 2.0f) / (AtlasColumns * CellWidth);

    /// <summary>
    /// V coordinate of the dedicated bar texel.
    /// </summary>
    public static float BarV =>
        (CellHeight / 2.0f) / (AtlasRows * CellHeight);

    private static float ClipX(
        float pixelX,
        float viewportWidth)
    {
        return pixelX / (viewportWidth * 0.5f) - 1.0f;
    }

    private static float ClipY(
        float pixelY,
        float viewportHeight)
    {
        return 1.0f - pixelY / (viewportHeight * 0.5f);
    }

    private static void SetTexel(
        byte[] pixels,
        int atlasWidth,
        int x,
        int y,
        byte red,
        byte green,
        byte blue,
        byte alpha)
    {
        var offset = (y * atlasWidth + x) * 4;

        pixels[offset + 0] = red;
        pixels[offset + 1] = green;
        pixels[offset + 2] = blue;
        pixels[offset + 3] = alpha;
    }

    private static (char Name, string[] Rows)[] GetGlyphPatterns()
    {
        return
        [
            ('0', [".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###."]),
            ('1', ["..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###."]),
            ('2', [".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####"]),
            ('3', ["####.", "....#", "....#", ".###.", "....#", "....#", "####."]),
            ('4', ["...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#."]),
            ('5', ["#####", "#....", "####.", "....#", "....#", "#...#", ".###."]),
            ('6', ["..##.", ".#...", "#....", "####.", "#...#", "#...#", ".###."]),
            ('7', ["#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..."]),
            ('8', [".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###."]),
            ('9', [".###.", "#...#", "#...#", ".####", "....#", "...#.", ".##.."]),
            ('A', [".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"]),
            ('B', ["####.", "#...#", "#...#", "####.", "#...#", "#...#", "####."]),
            ('C', [".####", "#....", "#....", "#....", "#....", "#....", ".####"]),
            ('D', ["####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####."]),
            ('E', ["#####", "#....", "#....", "####.", "#....", "#....", "#####"]),
            ('F', ["#####", "#....", "#....", "####.", "#....", "#....", "#...."]),
            ('G', [".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".###."]),
            ('H', ["#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"]),
            ('I', ["#####", "..#..", "..#..", "..#..", "..#..", "..#..", "#####"]),
            ('J', ["..###", "...#.", "...#.", "...#.", "...#.", "#..#.", ".##.."]),
            ('K', ["#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#"]),
            ('L', ["#....", "#....", "#....", "#....", "#....", "#....", "#####"]),
            ('M', ["#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#"]),
            ('N', ["#...#", "##..#", "##..#", "#.#.#", "#..##", "#..##", "#...#"]),
            ('O', [".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###."]),
            ('P', ["####.", "#...#", "#...#", "####.", "#....", "#....", "#...."]),
            ('Q', [".###.", "#...#", "#...#", "#...#", "#.#.#", ".###.", "....#"]),
            ('R', ["####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#"]),
            ('S', [".####", "#....", "#....", ".###.", "....#", "....#", "####."]),
            ('T', ["#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.."]),
            ('U', ["#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###."]),
            ('V', ["#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.."]),
            ('W', ["#...#", "#...#", "#...#", "#.#.#", "#.#.#", "##.##", "#...#"]),
            ('X', ["#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#"]),
            ('Y', ["#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.."]),
            ('Z', ["#####", "....#", "...#.", "..#..", ".#...", "#....", "#####"]),
            ('-', [".....", ".....", ".....", "#####", ".....", ".....", "....."]),
            ('.', [".....", ".....", ".....", ".....", ".....", ".##..", ".##.."]),
            ('/', ["....#", "....#", "...#.", "..#..", ".#...", "#....", "#...."]),
            (':', [".....", "..#..", "..#..", ".....", "..#..", "..#..", "....."]),
            ('|', ["..#..", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.."]),
        ];
    }
}
