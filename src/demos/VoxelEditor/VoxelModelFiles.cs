namespace JOT.Demos.VoxelEditor;

/// <summary>
/// Model-file naming and deletion for the editor's save folder. Names
/// are lowercase letters, digits and minus, so they are always safe to
/// use as file names.
/// </summary>
internal static class VoxelModelFiles
{
    /// <summary>
    /// Longest accepted model name.
    /// </summary>
    public const int MaxNameLength = 32;

    /// <summary>
    /// Name used when the caller supplies no usable model name.
    /// </summary>
    public const string DefaultName = "model";

    /// <summary>
    /// Normalizes a user-supplied name to lowercase letters, digits and
    /// minus signs.
    /// </summary>
    public static string NormalizeName(string? value)
    {
        var builder = new System.Text.StringBuilder();

        foreach (var character in value ?? string.Empty)
        {
            if (builder.Length >= MaxNameLength)
            {
                break;
            }

            if (character is >= 'a' and <= 'z'
                or >= 'A' and <= 'Z'
                or >= '0' and <= '9')
            {
                builder.Append(char.ToLowerInvariant(character));
            }
            else if (character is '-' or '_' or ' ')
            {
                builder.Append('-');
            }
        }

        var name = builder.ToString().Trim('-');

        return name.Length == 0 ? DefaultName : name;
    }

    /// <summary>
    /// Returns the next model name in the folder: a name that already
    /// ends in digits advances that number (demo-check1 -> demo-check2),
    /// and any other name gains a 1 (demo-check -> demo-check1). Names
    /// already present are skipped, so a save never overwrites a model.
    /// </summary>
    public static string NextName(string? current, string folder)
    {
        var normalized = NormalizeName(current);

        var digitStart = normalized.Length;

        while (digitStart > 0 && char.IsAsciiDigit(normalized[digitStart - 1]))
        {
            --digitStart;
        }

        var baseName = normalized[..digitStart];

        var number = 1;

        if (digitStart < normalized.Length
            && int.TryParse(normalized[digitStart..], out var parsed)
            && parsed < int.MaxValue)
        {
            number = parsed + 1;
        }

        if (baseName.Length == 0)
        {
            baseName = DefaultName;

            number = 1;
        }

        while (File.Exists(PathFor(folder, baseName + number.ToString())))
        {
            ++number;
        }

        return baseName + number.ToString();
    }

    /// <summary>
    /// Returns the full path of one model.
    /// </summary>
    public static string PathFor(string folder, string name)
    {
        return Path.Combine(folder, name + ".gltf");
    }

    /// <summary>
    /// Deletes exactly the named model; every other file in the folder is
    /// left untouched.
    /// </summary>
    public static void Delete(string folder, string name)
    {
        File.Delete(PathFor(folder, name));
    }
}
