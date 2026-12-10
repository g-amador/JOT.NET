using System.Numerics;

namespace JOT.Demos.VoxelEditor;

/// <summary>
/// Integer grid coordinate of one voxel cell.
/// </summary>
internal readonly record struct Int3(int X, int Y, int Z)
{
    public static Int3 operator +(Int3 left, Int3 right)
    {
        return new Int3(
            left.X + right.X,
            left.Y + right.Y,
            left.Z + right.Z);
    }

    public override string ToString()
    {
        return $"({X}, {Y}, {Z})";
    }
}

/// <summary>
/// One selectable block material: the texture folder under
/// <c>assets/textures/materials</c>, the average color that becomes the
/// glTF base color factor, and the display name. The first entry has no
/// texture (plain shaded blocks).
/// </summary>
internal readonly record struct VoxelMaterial(
    byte Id,
    string Name,
    Vector3 Color,
    string Texture);

/// <summary>
/// The block palette exposed by the editor. IDs are one-based because
/// zero is reserved as "empty" in the saved grid. The palette order also
/// fixes the material atlas tile order.
/// </summary>
internal static class VoxelMaterials
{
    public static readonly VoxelMaterial[] All =
    [
        new(1, "None", new Vector3(0.78f, 0.80f, 0.83f), string.Empty),
        new(2, "Asphalt", new Vector3(0.33f, 0.33f, 0.35f), "asphalt"),
        new(3, "Greengrass", new Vector3(0.30f, 0.52f, 0.22f), "greengrass"),
        new(4, "Hedge", new Vector3(0.22f, 0.42f, 0.20f), "hedge"),
        new(5, "Metalcrate", new Vector3(0.55f, 0.55f, 0.52f), "metalcrate"),
        new(6, "Oldgirder", new Vector3(0.42f, 0.27f, 0.20f), "oldgirder"),
        new(7, "Pebbles", new Vector3(0.52f, 0.50f, 0.47f), "pebbles"),
        new(8, "Redbrick", new Vector3(0.55f, 0.26f, 0.20f), "redbrick"),
        new(9, "Rockandmortar", new Vector3(0.50f, 0.48f, 0.45f), "rockandmortar"),
        new(10, "Rockwall", new Vector3(0.44f, 0.42f, 0.39f), "rockwall"),
        new(11, "Rockydirt", new Vector3(0.40f, 0.32f, 0.24f), "rockydirt"),
        new(12, "Roughcedar", new Vector3(0.50f, 0.34f, 0.20f), "roughcedar"),
        new(13, "Rustymetal", new Vector3(0.50f, 0.31f, 0.21f), "rustymetal"),
        new(14, "Sand", new Vector3(0.76f, 0.69f, 0.51f), "sand"),
        new(15, "Stucco", new Vector3(0.72f, 0.70f, 0.65f), "stucco"),
    ];

    /// <summary>
    /// Gets the palette entry used when no texture is selected.
    /// </summary>
    public static VoxelMaterial None => All[0];

    public static int Count => All.Length;

    public static VoxelMaterial Get(byte id)
    {
        if (id < 1 || id > All.Length)
        {
            throw new ArgumentOutOfRangeException(
                nameof(id),
                id,
                $"Block type must be from 1 to {All.Length}.");
        }

        return All[id - 1];
    }
}

/// <summary>
/// A sparse voxel grid: only occupied cells are stored.
/// </summary>
internal sealed class VoxelWorld
{
    private readonly Dictionary<Int3, byte> _blocks = [];

    public IReadOnlyDictionary<Int3, byte> Blocks => _blocks;

    public int Count => _blocks.Count;

    public bool Contains(Int3 cell)
    {
        return _blocks.ContainsKey(cell);
    }

    public bool TryGet(Int3 cell, out byte type)
    {
        return _blocks.TryGetValue(cell, out type);
    }

    /// <summary>
    /// Adds a block when the cell is empty. Returns false when the cell
    /// is already occupied.
    /// </summary>
    public bool Set(Int3 cell, byte type)
    {
        VoxelMaterials.Get(type);

        if (_blocks.ContainsKey(cell))
        {
            return false;
        }

        _blocks.Add(cell, type);

        return true;
    }

    public bool Remove(Int3 cell)
    {
        return _blocks.Remove(cell);
    }

    public bool HasSameBlocks(VoxelWorld other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (_blocks.Count != other._blocks.Count)
        {
            return false;
        }

        foreach (var pair in _blocks)
        {
            if (!other._blocks.TryGetValue(pair.Key, out var type)
                || type != pair.Value)
            {
                return false;
            }
        }

        return true;
    }
}
