using System.Numerics;

namespace JOT.Core.Math.Geometry.Intersections;

/// <summary>
/// Provides bounding sphere intersection tests.
/// </summary>
public static class SphereIntersections
{
    /// <summary>
    /// Determines whether two spheres intersect.
    /// </summary>
    /// <param name="first">
    /// First sphere.
    /// </param>
    /// <param name="second">
    /// Second sphere.
    /// </param>
    /// <returns>
    /// <c>true</c> if the spheres intersect; otherwise <c>false</c>.
    /// </returns>
    public static bool Intersects(
        BoundingSphere first,
        BoundingSphere second)
    {
        var radius =
            first.Radius + second.Radius;

        return Vector3.DistanceSquared(
            first.Center,
            second.Center)
            <= radius * radius;
    }

    /// <summary>
    /// Determines whether a sphere intersects an axis-aligned bounding
    /// box.
    /// </summary>
    /// <param name="sphere">
    /// Sphere to test.
    /// </param>
    /// <param name="box">
    /// Axis-aligned box to test.
    /// </param>
    /// <returns>
    /// <c>true</c> if the volumes intersect; otherwise <c>false</c>.
    /// </returns>
    public static bool Intersects(
        BoundingSphere sphere,
        AxisAlignedBoundingBox box)
    {
        var closestPoint = Vector3.Clamp(
            sphere.Center,
            box.Min,
            box.Max);

        return Vector3.DistanceSquared(
            closestPoint,
            sphere.Center)
            <= sphere.Radius * sphere.Radius;
    }

    /// <summary>
    /// Determines whether an axis-aligned bounding box intersects a
    /// sphere.
    /// </summary>
    /// <param name="box">
    /// Axis-aligned box to test.
    /// </param>
    /// <param name="sphere">
    /// Sphere to test.
    /// </param>
    /// <returns>
    /// <c>true</c> if the volumes intersect; otherwise <c>false</c>.
    /// </returns>
    public static bool Intersects(
        AxisAlignedBoundingBox box,
        BoundingSphere sphere)
    {
        return Intersects(sphere, box);
    }

    /// <summary>
    /// Determines whether a sphere intersects an oriented bounding box.
    /// The sphere center is moved into the box's local frame, where the
    /// closest point on the box is a component-wise clamp.
    /// </summary>
    /// <param name="sphere">
    /// Sphere to test.
    /// </param>
    /// <param name="box">
    /// Oriented box to test.
    /// </param>
    /// <returns>
    /// <c>true</c> if the volumes intersect; otherwise <c>false</c>.
    /// </returns>
    public static bool Intersects(
        BoundingSphere sphere,
        OrientedBoundingBox box)
    {
        var localCenter = Vector3.Transform(
            sphere.Center - box.Center,
            Quaternion.Inverse(box.Rotation));

        var closestPoint = Vector3.Clamp(
            localCenter,
            -box.Extents,
            box.Extents);

        return Vector3.DistanceSquared(
            closestPoint,
            localCenter)
            <= sphere.Radius * sphere.Radius;
    }

    /// <summary>
    /// Determines whether an oriented bounding box intersects a sphere.
    /// </summary>
    /// <param name="box">
    /// Oriented box to test.
    /// </param>
    /// <param name="sphere">
    /// Sphere to test.
    /// </param>
    /// <returns>
    /// <c>true</c> if the volumes intersect; otherwise <c>false</c>.
    /// </returns>
    public static bool Intersects(
        OrientedBoundingBox box,
        BoundingSphere sphere)
    {
        return Intersects(sphere, box);
    }
}
