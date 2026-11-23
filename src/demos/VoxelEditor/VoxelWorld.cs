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
/// One selectable block material.
/// </summary>
internal readonly record struct VoxelMaterial(
    byte Id,
    string Name,
    Vector3 Color);

/// <summary>
/// The block palette exposed by the editor. IDs are one-based because
/// zero is reserved as "empty" in the saved grid.
/// </summary>
internal static class VoxelMaterials
{
    public static readonly VoxelMaterial[] All =
    [
        new(1, "Grass", new Vector3(0.30f, 0.62f, 0.25f)),
        new(2, "Dirt", new Vector3(0.45f, 0.30f, 0.18f)),
        new(3, "Stone", new Vector3(0.52f, 0.52f, 0.55f)),
        new(4, "Wood", new Vector3(0.55f, 0.36f, 0.18f)),
        new(5, "Brick", new Vector3(0.65f, 0.28f, 0.22f)),
        new(6, "Sand", new Vector3(0.82f, 0.74f, 0.45f)),
    ];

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
