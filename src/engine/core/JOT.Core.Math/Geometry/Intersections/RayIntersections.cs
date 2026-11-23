using System.Numerics;

namespace JOT.Core.Math.Geometry.Intersections;

/// <summary>
/// Provides ray intersection tests.
/// </summary>
public static class RayIntersections
{
    /// <summary>
    /// Determines whether a ray intersects a plane.
    /// </summary>
    /// <param name="ray">
    /// Ray to test.
    /// </param>
    /// <param name="plane">
    /// Plane to test.
    /// </param>
    /// <param name="distance">
    /// Distance from the ray origin to the intersection point.
    /// </param>
    /// <returns>
    /// <c>true</c> if an intersection occurs; otherwise <c>false</c>.
    /// </returns>
    public static bool Intersects(
        Ray ray,
        Plane plane,
        out float distance)
    {
        const float epsilon = 0.00001f;

        var denominator =
            Vector3.Dot(
                plane.Normal,
                ray.Direction);

        if (System.MathF.Abs(denominator) < epsilon)
        {
            distance = 0.0f;
            return false;
        }

        distance =
            -(Vector3.Dot(
                plane.Normal,
                ray.Origin) + plane.Distance)
            / denominator;

        return distance >= 0.0f;
    }

    /// <summary>
    /// Determines whether a ray intersects a sphere.
    /// </summary>
    /// <param name="ray">
    /// Ray to test.
    /// </param>
    /// <param name="sphere">
    /// Sphere to test.
    /// </param>
    /// <returns>
    /// <c>true</c> if an intersection occurs; otherwise <c>false</c>.
    /// </returns>
    public static bool Intersects(
        Ray ray,
        BoundingSphere sphere)
    {
        var offset =
            sphere.Center - ray.Origin;

        var projection =
            Vector3.Dot(
                offset,
                ray.Direction);

        var distanceSquared =
            Vector3.Dot(offset, offset)
            - projection * projection;

        return distanceSquared
            <= sphere.Radius * sphere.Radius;
    }

    /// <summary>
    /// Determines whether a ray intersects an axis-aligned bounding box
    /// and returns the distance along the ray to the entry point.
    /// </summary>
    /// <param name="ray">
    /// Ray to test.
    /// </param>
    /// <param name="box">
    /// Box to test.
    /// </param>
    /// <param name="distance">
    /// Distance from the ray origin to the nearest intersection.
    /// </param>
    /// <returns>
    /// <c>true</c> if the ray intersects the box; otherwise
    /// <c>false</c>.
    /// </returns>
    public static bool Intersects(
        Ray ray,
        AxisAlignedBoundingBox box,
        out float distance)
    {
        const float epsilon = 0.00001f;

        var near = 0.0f;
        var far = float.MaxValue;

        if (!IntersectsSlab(
                ray.Origin.X,
                ray.Direction.X,
                box.Min.X,
                box.Max.X,
                epsilon,
                ref near,
                ref far)
            || !IntersectsSlab(
                ray.Origin.Y,
                ray.Direction.Y,
                box.Min.Y,
                box.Max.Y,
                epsilon,
                ref near,
                ref far)
            || !IntersectsSlab(
                ray.Origin.Z,
                ray.Direction.Z,
                box.Min.Z,
                box.Max.Z,
                epsilon,
                ref near,
                ref far))
        {
            distance = 0.0f;
            return false;
        }

        distance = near;
        return true;
    }

    private static bool IntersectsSlab(
        float origin,
        float direction,
        float minimum,
        float maximum,
        float epsilon,
        ref float near,
        ref float far)
    {
        if (System.MathF.Abs(direction) < epsilon)
        {
            return origin >= minimum && origin <= maximum;
        }

        var inverse = 1.0f / direction;

        var first = (minimum - origin) * inverse;

        var second = (maximum - origin) * inverse;

        if (first > second)
        {
            (first, second) = (second, first);
        }

        near = System.MathF.Max(near, first);

        far = System.MathF.Min(far, second);

        return far >= near;
    }
}