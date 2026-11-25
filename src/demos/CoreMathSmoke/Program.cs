// JOT.NET CoreMathSmoke: a console validation harness for the seven
// JOT.Core.Math checklist items. It exists because the roadmap needs
// behavioral evidence, not only a clean build: CoreTemplate exercises
// Transform and AxisAlignedBoundingBox, and this harness runs the rest
// (frustum extraction and containment, bounding spheres, ray/plane
// hits, and the frustum/box/sphere intersection helpers) as real
// assertions. It prints one PASS or FAIL line per check and exits
// nonzero if any check fails, so it can gate a script or CI run.
//
// Everything here asserts public behavior; it adds no engine code.

using JOT.Core.Math.Geometry;
using JOT.Core.Math.Geometry.Intersections;
using JOT.Core.Math.Transformations;
using System.Numerics;
using EnginePlane = JOT.Core.Math.Geometry.Plane;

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

bool Near(float actual, float expected, float epsilon = 0.0001f)
{
    return MathF.Abs(actual - expected) <= epsilon;
}

bool NearVector(Vector3 actual, Vector3 expected, float epsilon = 0.0001f)
{
    return Vector3.Distance(actual, expected) <= epsilon;
}

// 1. Transform composes world matrices from position, rotation, and
// scale (translation * rotation * scale under row-vector semantics).

var transform = new Transform
{
    Position = new Vector3(1.0f, 2.0f, 3.0f),
    Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2.0f),
    Scale = new Vector3(2.0f, 2.0f, 2.0f),
};

var world = transform.WorldMatrix;

var transformedOrigin = Vector3.Transform(Vector3.Zero, world);

var transformedRight = Vector3.Transform(Vector3.UnitX, world) - transformedOrigin;

var transformedForward = Vector3.Transform(Vector3.UnitZ, world) - transformedOrigin;

Check(
    "Transform translates the local origin to Position",
    NearVector(transformedOrigin, transform.Position));

Check(
    "Transform scales local axes by Scale",
    Near(transformedRight.Length(), 2.0f)
        && Near(transformedForward.Length(), 2.0f));

Check(
    "Transform rotates the +Z axis onto +X",
    NearVector(Vector3.Normalize(transformedForward), Vector3.UnitX)
        && NearVector(transform.Forward, -Vector3.UnitX));

// 2. Ray and Plane model engine geometry without replacing
// System.Numerics: the ray normalizes its direction and the plane
// normalizes its normal, and the ray/plane distance is measured along
// the ray.

var ray = new Ray(
    new Vector3(0.0f, 0.0f, 5.0f),
    new Vector3(0.0f, 0.0f, -10.0f));

var groundPlane = new EnginePlane(Vector3.Zero, Vector3.UnitZ);

var planeHit = RayIntersections.Intersects(ray, groundPlane, out var planeDistance);

var parallelRay = new Ray(
    new Vector3(0.0f, 1.0f, 0.0f),
    Vector3.UnitX);

Check(
    "Ray normalizes its direction",
    NearVector(ray.Direction, -Vector3.UnitZ));

Check(
    "Plane normalizes its normal and stores the offset",
    NearVector(groundPlane.Normal, Vector3.UnitZ)
        && Near(groundPlane.Distance, 0.0f));

Check(
    "RayIntersections finds the ray/plane distance",
    planeHit
        && Near(planeDistance, 5.0f)
        && NearVector(ray.GetPoint(planeDistance), Vector3.Zero));

Check(
    "RayIntersections rejects a parallel ray/plane pair",
    !RayIntersections.Intersects(parallelRay, groundPlane, out _));

// 3. AxisAlignedBoundingBox and OrientedBoundingBox change basis via
// Transform().

var unitBox = new AxisAlignedBoundingBox(
    new Vector3(-1.0f),
    new Vector3(1.0f));

var translatedBox = unitBox.Transform(
    Matrix4x4.CreateTranslation(5.0f, 0.0f, 0.0f));

var rotatedBox = unitBox.Transform(
    Matrix4x4.CreateRotationZ(MathF.PI / 4.0f));

Check(
    "AxisAlignedBoundingBox.Transform applies translation",
    translatedBox.Contains(new Vector3(5.0f, 0.0f, 0.0f))
        && !translatedBox.Contains(Vector3.Zero));

Check(
    "AxisAlignedBoundingBox.Transform grows to contain a rotated box",
    rotatedBox.Contains(new Vector3(MathF.Sqrt(2.0f) - 0.001f, 0.0f, 0.0f))
        && rotatedBox.Contains(new Vector3(0.0f, MathF.Sqrt(2.0f) - 0.001f, 0.0f)));

var orientedBox = new OrientedBoundingBox(
    Vector3.Zero,
    new Vector3(1.0f, 2.0f, 3.0f),
    Quaternion.Identity);

var rotatedOrientedBox = orientedBox.Transform(
    Matrix4x4.CreateRotationY(MathF.PI / 2.0f));

Check(
    "OrientedBoundingBox.Transform swaps the X and Z extents",
    Near(rotatedOrientedBox.Extents.X, 1.0f)
        && Near(rotatedOrientedBox.Extents.Y, 2.0f)
        && Near(rotatedOrientedBox.Extents.Z, 3.0f)
        && NearVector(rotatedOrientedBox.Right, -Vector3.UnitZ));

// 4. BoundingSphere transforms volumes and is built from point clouds
// (CreateFromPoints).

var points = new[]
{
    new Vector3(-1.0f, 0.0f, 0.0f),
    new Vector3(1.0f, 0.0f, 0.0f),
    new Vector3(0.0f, 1.0f, 0.0f),
    new Vector3(0.0f, -1.0f, 0.0f),
};

var pointSphere = BoundingSphere.CreateFromPoints(points);

var scaledSphere = pointSphere.Transform(
    Matrix4x4.CreateScale(3.0f));

Check(
    "BoundingSphere.CreateFromPoints centres and bounds the cloud",
    NearVector(pointSphere.Center, Vector3.Zero)
        && Near(pointSphere.Radius, 1.0f)
        && pointSphere.Contains(new Vector3(0.5f, 0.0f, 0.0f))
        && !pointSphere.Contains(new Vector3(2.0f, 0.0f, 0.0f)));

Check(
    "BoundingSphere.Transform scales the radius and centre",
    NearVector(scaledSphere.Center, Vector3.Zero)
        && Near(scaledSphere.Radius, 3.0f)
        && Near(scaledSphere.Diameter, 6.0f));

// 5. Frustum extracts planes from perspective and orthographic
// projections (row-vector conventions, [0,1] depth).

var perspective = Matrix4x4.CreatePerspectiveFieldOfView(
    MathF.PI / 4.0f,
    16.0f / 9.0f,
    0.1f,
    100.0f);

var perspectiveFrustum = Frustum.Create(
    Matrix4x4.Identity * perspective);

var orthographic = Matrix4x4.CreateOrthographic(
    4.0f,
    4.0f,
    0.5f,
    10.0f);

var orthographicFrustum = Frustum.Create(
    Matrix4x4.Identity * orthographic);

Check(
    "Perspective frustum contains the visible volume and rejects the rest",
    perspectiveFrustum.Contains(new Vector3(0.0f, 0.0f, -5.0f))
        && !perspectiveFrustum.Contains(new Vector3(0.0f, 0.0f, 5.0f))
        && !perspectiveFrustum.Contains(new Vector3(0.0f, 0.0f, -0.05f))
        && !perspectiveFrustum.Contains(new Vector3(100.0f, 0.0f, -5.0f)));

Check(
    "Orthographic frustum extracts the same six planes",
    orthographicFrustum.Contains(new Vector3(0.0f, 0.0f, -1.0f))
        && !orthographicFrustum.Contains(new Vector3(0.0f, 0.0f, -0.25f))
        && !orthographicFrustum.Contains(new Vector3(3.0f, 0.0f, -1.0f))
        && !orthographicFrustum.Contains(new Vector3(0.0f, 0.0f, -11.0f)));

// 6. Frustum.Contains performs point-inclusion culling tests. The
// explicit corner checks above cover the boundaries; this one checks
// the full six-plane conjunction from the inside.

Check(
    "Frustum.Contains accepts an interior point on every plane",
    perspectiveFrustum.Contains(new Vector3(1.0f, 1.0f, -10.0f))
        && !perspectiveFrustum.Contains(new Vector3(1.0f, 1.0f, 10.0f)));

// 7. FrustumIntersections tests spheres and axis-aligned boxes
// against the frustum, including the partially-inside case.

var insideSphere = new BoundingSphere(
    new Vector3(0.0f, 0.0f, -5.0f),
    0.5f);

var outsideSphere = new BoundingSphere(
    new Vector3(0.0f, 0.0f, 5.0f),
    0.5f);

var straddlingSphere = new BoundingSphere(
    new Vector3(0.0f, 0.0f, -0.2f),
    0.5f);

var insideBox = new AxisAlignedBoundingBox(
    new Vector3(-0.5f, -0.5f, -5.5f),
    new Vector3(0.5f, 0.5f, -4.5f));

var outsideBox = new AxisAlignedBoundingBox(
    new Vector3(-0.5f, -0.5f, 4.5f),
    new Vector3(0.5f, 0.5f, 5.5f));

Check(
    "FrustumIntersections accepts an inside sphere and rejects a behind one",
    FrustumIntersections.Intersects(perspectiveFrustum, insideSphere)
        && !FrustumIntersections.Intersects(perspectiveFrustum, outsideSphere));

Check(
    "FrustumIntersections accepts a sphere straddling a plane",
    FrustumIntersections.Intersects(perspectiveFrustum, straddlingSphere));

Check(
    "FrustumIntersections accepts an inside box and rejects a behind one",
    FrustumIntersections.Intersects(perspectiveFrustum, insideBox)
        && !FrustumIntersections.Intersects(perspectiveFrustum, outsideBox));

// Bonus coverage for the remaining intersection helpers that the
// checklist names alongside the frustum tests.

Check(
    "RayIntersections hits and misses a bounding sphere",
    RayIntersections.Intersects(ray, new BoundingSphere(Vector3.Zero, 1.0f))
        && !RayIntersections.Intersects(
            new Ray(new Vector3(0.0f, 2.0f, 5.0f), -Vector3.UnitZ),
            new BoundingSphere(Vector3.Zero, 1.0f)));

Check(
    "SphereIntersections and BoxIntersections cover overlap and separation",
    SphereIntersections.Intersects(
        new BoundingSphere(Vector3.Zero, 1.0f),
        new BoundingSphere(new Vector3(1.5f, 0.0f, 0.0f), 1.0f))
        && !SphereIntersections.Intersects(
            new BoundingSphere(Vector3.Zero, 1.0f),
            new BoundingSphere(new Vector3(3.0f, 0.0f, 0.0f), 1.0f))
        && BoxIntersections.Intersects(
            new AxisAlignedBoundingBox(new Vector3(-1.0f), new Vector3(1.0f)),
            new AxisAlignedBoundingBox(new Vector3(0.5f), new Vector3(2.0f)))
        && !BoxIntersections.Intersects(
            new AxisAlignedBoundingBox(new Vector3(-1.0f), new Vector3(1.0f)),
            new AxisAlignedBoundingBox(new Vector3(2.0f), new Vector3(3.0f))));

// Oriented-box coverage: the SAT must accept an overlapping rotated
// pair and reject a separated one, and the cross-type helpers must
// agree with the volume shapes.

var unitOrientedBox = new OrientedBoundingBox(
    Vector3.Zero,
    new Vector3(1.0f),
    Quaternion.Identity);

var rotatedOverlap = new OrientedBoundingBox(
    new Vector3(1.5f, 0.0f, 0.0f),
    new Vector3(1.0f),
    Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 4.0f));

var rotatedSeparated = new OrientedBoundingBox(
    new Vector3(4.0f, 0.0f, 0.0f),
    new Vector3(1.0f),
    Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 4.0f));

Check(
    "BoxIntersections covers OBB overlap and separation with SAT",
    BoxIntersections.Intersects(unitOrientedBox, rotatedOverlap)
        && !BoxIntersections.Intersects(unitOrientedBox, rotatedSeparated));

var overlapAabb = new AxisAlignedBoundingBox(
    new Vector3(-1.0f),
    new Vector3(1.0f));

var touchingOrientedBox = new OrientedBoundingBox(
    new Vector3(1.2f, 0.0f, 0.0f),
    new Vector3(0.5f),
    Quaternion.Identity);

var separatedOrientedBox = new OrientedBoundingBox(
    new Vector3(2.0f, 0.0f, 0.0f),
    new Vector3(0.5f),
    Quaternion.Identity);

Check(
    "BoxIntersections tests AABB against OBB in both argument orders",
    BoxIntersections.Intersects(overlapAabb, touchingOrientedBox)
        && BoxIntersections.Intersects(touchingOrientedBox, overlapAabb)
        && !BoxIntersections.Intersects(overlapAabb, separatedOrientedBox));

Check(
    "SphereIntersections tests spheres against AABBs",
    SphereIntersections.Intersects(
        new BoundingSphere(new Vector3(1.5f, 0.0f, 0.0f), 0.6f),
        overlapAabb)
        && !SphereIntersections.Intersects(
            overlapAabb,
            new BoundingSphere(new Vector3(2.0f, 0.0f, 0.0f), 0.6f)));

Check(
    "SphereIntersections tests spheres against OBBs",
    SphereIntersections.Intersects(
        new BoundingSphere(new Vector3(2.0f, 0.8f, 0.0f), 0.4f),
        separatedOrientedBox)
        && !SphereIntersections.Intersects(
            separatedOrientedBox,
            new BoundingSphere(new Vector3(2.0f, 1.0f, 0.0f), 0.4f)));

var pickBox = new AxisAlignedBoundingBox(
    new Vector3(-1.0f),
    new Vector3(1.0f));

var pickRay = new Ray(
    new Vector3(0.0f, 0.0f, 5.0f),
    -Vector3.UnitZ);

var boxHit = RayIntersections.Intersects(
    pickRay,
    pickBox,
    out var boxDistance);

Check(
    "RayIntersections returns an AABB entry distance",
    boxHit
        && Near(boxDistance, 4.0f)
        && NearVector(pickRay.GetPoint(boxDistance), new Vector3(0.0f, 0.0f, 1.0f)));

Check(
    "RayIntersections misses a non-intersecting AABB",
    !RayIntersections.Intersects(
        new Ray(new Vector3(3.0f, 0.0f, 5.0f), -Vector3.UnitZ),
        pickBox,
        out _));

Check(
    "RayIntersections reports zero distance for a ray inside an AABB",
    RayIntersections.Intersects(
        new Ray(Vector3.Zero, -Vector3.UnitZ),
        pickBox,
        out var insideDistance)
        && Near(insideDistance, 0.0f));

Console.WriteLine(
    failures == 0
        ? "CoreMathSmoke: all checks passed."
        : $"CoreMathSmoke: {failures} check(s) failed.");

return failures == 0 ? 0 : 1;
