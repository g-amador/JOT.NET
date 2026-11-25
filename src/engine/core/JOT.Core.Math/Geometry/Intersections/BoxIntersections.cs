using System.Numerics;

namespace JOT.Core.Math.Geometry.Intersections;

/// <summary>
/// Provides bounding box intersection tests.
/// </summary>
public static class BoxIntersections
{
    /// <summary>
    /// Determines whether two axis-aligned bounding boxes intersect.
    /// </summary>
    /// <param name="first">
    /// First box.
    /// </param>
    /// <param name="second">
    /// Second box.
    /// </param>
    /// <returns>
    /// <c>true</c> if the boxes intersect; otherwise <c>false</c>.
    /// </returns>
    public static bool Intersects(
        AxisAlignedBoundingBox first,
        AxisAlignedBoundingBox second)
    {
        return
            first.Min.X <= second.Max.X &&
            first.Max.X >= second.Min.X &&

            first.Min.Y <= second.Max.Y &&
            first.Max.Y >= second.Min.Y &&

            first.Min.Z <= second.Max.Z &&
            first.Max.Z >= second.Min.Z;
    }

    /// <summary>
    /// Determines whether an axis-aligned bounding box intersects an
    /// oriented bounding box.
    /// </summary>
    /// <param name="first">
    /// Axis-aligned box.
    /// </param>
    /// <param name="second">
    /// Oriented box.
    /// </param>
    /// <returns>
    /// <c>true</c> if the boxes intersect; otherwise <c>false</c>.
    /// </returns>
    public static bool Intersects(
        AxisAlignedBoundingBox first,
        OrientedBoundingBox second)
    {
        var firstAsOriented = new OrientedBoundingBox(
            first.Center,
            first.Extents,
            Quaternion.Identity);

        return Intersects(firstAsOriented, second);
    }

    /// <summary>
    /// Determines whether an oriented bounding box intersects an
    /// axis-aligned bounding box.
    /// </summary>
    /// <param name="first">
    /// Oriented box.
    /// </param>
    /// <param name="second">
    /// Axis-aligned box.
    /// </param>
    /// <returns>
    /// <c>true</c> if the boxes intersect; otherwise <c>false</c>.
    /// </returns>
    public static bool Intersects(
        OrientedBoundingBox first,
        AxisAlignedBoundingBox second)
    {
        return Intersects(second, first);
    }

    /// <summary>
    /// Determines whether two oriented bounding boxes intersect using
    /// the separating-axis test over both boxes' axes and their nine
    /// pairwise cross products.
    /// </summary>
    /// <param name="first">
    /// First box.
    /// </param>
    /// <param name="second">
    /// Second box.
    /// </param>
    /// <returns>
    /// <c>true</c> if the boxes intersect; otherwise <c>false</c>.
    /// </returns>
    public static bool Intersects(
        OrientedBoundingBox first,
        OrientedBoundingBox second)
    {
        var offset = second.Center - first.Center;

        // Both boxes' face normals.

        if (!OverlapsOnAxis(first, second, offset, first.Right)
            || !OverlapsOnAxis(first, second, offset, first.Up)
            || !OverlapsOnAxis(first, second, offset, first.Forward)
            || !OverlapsOnAxis(first, second, offset, second.Right)
            || !OverlapsOnAxis(first, second, offset, second.Up)
            || !OverlapsOnAxis(first, second, offset, second.Forward))
        {
            return false;
        }

        // The nine edge-pair cross products. Parallel edge pairs
        // produce a zero axis that carries no separating information
        // and is skipped.

        if (!OverlapsOnCrossAxis(first, second, offset, first.Right, second.Right)
            || !OverlapsOnCrossAxis(first, second, offset, first.Right, second.Up)
            || !OverlapsOnCrossAxis(first, second, offset, first.Right, second.Forward)
            || !OverlapsOnCrossAxis(first, second, offset, first.Up, second.Right)
            || !OverlapsOnCrossAxis(first, second, offset, first.Up, second.Up)
            || !OverlapsOnCrossAxis(first, second, offset, first.Up, second.Forward)
            || !OverlapsOnCrossAxis(first, second, offset, first.Forward, second.Right)
            || !OverlapsOnCrossAxis(first, second, offset, first.Forward, second.Up)
            || !OverlapsOnCrossAxis(first, second, offset, first.Forward, second.Forward))
        {
            return false;
        }

        return true;
    }

    private static bool OverlapsOnCrossAxis(
        OrientedBoundingBox first,
        OrientedBoundingBox second,
        Vector3 offset,
        Vector3 firstAxis,
        Vector3 secondAxis)
    {
        var axis = Vector3.Cross(firstAxis, secondAxis);

        if (axis.LengthSquared() <= 1e-10f)
        {
            return true;
        }

        return OverlapsOnAxis(first, second, offset, axis);
    }

    private static bool OverlapsOnAxis(
        OrientedBoundingBox first,
        OrientedBoundingBox second,
        Vector3 offset,
        Vector3 axis)
    {
        axis = Vector3.Normalize(axis);

        var distance = MathF.Abs(Vector3.Dot(offset, axis));

        var firstProjection =
            first.Extents.X * MathF.Abs(Vector3.Dot(first.Right, axis))
            + first.Extents.Y * MathF.Abs(Vector3.Dot(first.Up, axis))
            + first.Extents.Z * MathF.Abs(Vector3.Dot(first.Forward, axis));

        var secondProjection =
            second.Extents.X * MathF.Abs(Vector3.Dot(second.Right, axis))
            + second.Extents.Y * MathF.Abs(Vector3.Dot(second.Up, axis))
            + second.Extents.Z * MathF.Abs(Vector3.Dot(second.Forward, axis));

        return distance <= firstProjection + secondProjection;
    }
}
