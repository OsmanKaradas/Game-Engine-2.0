
using OpenTK.Mathematics;

public static class Collision
{
    private const float PositionCorrectionPercent = 0.8f;
    private const float PositionSlop = 0.001f;

    public static bool ResolveCollision(
        Rigidbody a,
        Rigidbody b,
        OBB boxA,
        OBB boxB)
    {
        if (!SAT.Intersects(
            boxA, boxB,
            out Vector3 normal,
            out float penetration,
            out int axisA, out int axisB))
        {
            return false;
        }

        // Resolve the actual contact features, not an arbitrary face center.
        ManifoldSolver.Solve(a, b, normal, BoxContacts.Generate(boxA, boxB, normal, axisA, axisB));

        // Correct positional overlap.
        CorrectPosition(
            a,
            b,
            normal,
            penetration
        );

        return true;
    }


    private static void CorrectPosition(
        Rigidbody a,
        Rigidbody b,
        Vector3 normal,
        float penetration)
    {
        float invMassA = GetInverseMass(a);
        float invMassB = GetInverseMass(b);

        float totalInverseMass = invMassA + invMassB;

        if (totalInverseMass <= 0f)
            return;

        float magnitude =
            MathF.Max(penetration - PositionSlop, 0f)
            / totalInverseMass
            * PositionCorrectionPercent;

        Vector3 correction = normal * magnitude;

        a.Position -= correction * invMassA;
        b.Position += correction * invMassB;
    }

    private static float GetInverseMass(Rigidbody body)
    {
        if (body.IsStatic || body.Mass <= 0f)
            return 0f;

        return 1f / body.Mass;
    }
}


public struct OBB
{
    public Vector3 Center;
    public Vector3 HalfExtents;

    // Three normalized world-space axes.
    public Vector3[] Axes;

    public OBB(
        Vector3 center,
        Vector3 halfExtents,
        Vector3 axisX,
        Vector3 axisY,
        Vector3 axisZ)
    {
        Center = center;
        HalfExtents = halfExtents;

        Axes =
        [
            axisX.Normalized(),
            axisY.Normalized(),
            axisZ.Normalized()
        ];
    }

    public static OBB FromGameObject(GameObject obj)
    {
        Vector3 min = obj.Mesh.minBounds;
        Vector3 max = obj.Mesh.maxBounds;

        Vector3 localCenter = (min + max) * 0.5f;
        Vector3 localHalfExtents = (max - min) * 0.5f;

        Matrix4 model = obj.GetModelMatrix();

        // Transform the local center into world space.
        Vector3 center = (new Vector4(localCenter, 1f) * model).Xyz;

        // Transform the local axes into world directions.
        Vector3 axisX = (new Vector4(Vector3.UnitX, 0f) * model).Xyz.Normalized();
        Vector3 axisY = (new Vector4(Vector3.UnitY, 0f) * model).Xyz.Normalized();
        Vector3 axisZ = (new Vector4(Vector3.UnitZ, 0f) * model).Xyz.Normalized();

        Vector3 halfExtents = new(
            localHalfExtents.X * MathF.Abs(obj.Scale.X),
            localHalfExtents.Y * MathF.Abs(obj.Scale.Y),
            localHalfExtents.Z * MathF.Abs(obj.Scale.Z)
        );

        return new OBB(
            center,
            halfExtents,
            axisX,
            axisY,
            axisZ
        );
    }
}

public static class SAT
{
    private const float Epsilon = 0.000001f;

    public static bool Intersects(
        OBB a,
        OBB b,
        out Vector3 collisionNormal,
        out float penetration)
    {
        return Intersects(a, b, out collisionNormal, out penetration, out _, out _);
    }

    // One nonnegative index selects a face; two select an edge pair.
    public static bool Intersects(
        OBB a, OBB b, out Vector3 collisionNormal, out float penetration,
        out int axisA, out int axisB)
    {
        collisionNormal = Vector3.Zero;
        penetration = float.MaxValue;
        axisA = -1;
        axisB = -1;

        Vector3 centerDifference = b.Center - a.Center;

        // Test the three axes of A.
        for (int i = 0; i < 3; i++)
        {
            if (!TestAxis(
                a, b, centerDifference,
                a.Axes[i], i, -1,
                ref collisionNormal,
                ref penetration, ref axisA, ref axisB))
                return false;
        }

        // Test the three axes of B.
        for (int i = 0; i < 3; i++)
        {
            if (!TestAxis(
                a, b, centerDifference,
                b.Axes[i], -1, i,
                ref collisionNormal,
                ref penetration, ref axisA, ref axisB))
                return false;
        }

        // Test the nine cross-product axes.
        for (int i = 0; i < 3; i++)
        {
            for (int j = 0; j < 3; j++)
            {
                Vector3 axis = Vector3.Cross(
                    a.Axes[i],
                    b.Axes[j]
                );

                // Parallel axes produce a zero vector.
                if (axis.LengthSquared < Epsilon)
                    continue;

                if (!TestAxis(
                    a, b, centerDifference,
                    axis, i, j,
                    ref collisionNormal,
                    ref penetration, ref axisA, ref axisB))
                    return false;
            }
        }

        return true;
    }

    private static bool TestAxis(
        OBB a,
        OBB b,
        Vector3 centerDifference,
        Vector3 axis,
        int featureA, int featureB,
        ref Vector3 collisionNormal,
        ref float penetration, ref int axisA, ref int axisB)
    {
        axis = axis.Normalized();

        // Project both boxes onto the test axis.
        float radiusA = GetProjectionRadius(a, axis);
        float radiusB = GetProjectionRadius(b, axis);

        float distance = MathF.Abs(
            Vector3.Dot(centerDifference, axis)
        );

        float overlap = radiusA + radiusB - distance;

        // A separating axis exists.
        if (overlap < 0f)
            return false;

        // Keep the axis with the smallest penetration.
        // Prefer a face when a nearly parallel edge axis has the same overlap.
        bool isEdgeAxis = featureA >= 0 && featureB >= 0;
        if (overlap < penetration - (isEdgeAxis ? 0.0001f : 0f))
        {
            penetration = overlap;
            axisA = featureA;
            axisB = featureB;

            // Orient normal from A toward B.
            collisionNormal =
                Vector3.Dot(centerDifference, axis) < 0f
                    ? -axis
                    : axis;
        }

        return true;
    }

    private static float GetProjectionRadius(OBB box, Vector3 axis)
    {
        return
            box.HalfExtents.X *
                MathF.Abs(Vector3.Dot(box.Axes[0], axis)) +

            box.HalfExtents.Y *
                MathF.Abs(Vector3.Dot(box.Axes[1], axis)) +

            box.HalfExtents.Z *
                MathF.Abs(Vector3.Dot(box.Axes[2], axis));
    }
}