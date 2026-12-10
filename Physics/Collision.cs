
using OpenTK.Mathematics;


using OpenTK.Mathematics;

public static class Collision
{
    private const float PositionCorrectionPercent = 0.8f;
    private const float PositionSlop = 0.001f;
    private const float Epsilon = 0.000001f;


    public static bool ResolveCollision(
        Rigidbody a,
        Rigidbody b,
        OBB boxA,
        OBB boxB)
    {
        if (!SAT.Intersects(
            boxA, boxB,
            out Vector3 normal,
            out float penetration))
        {
            return false;
        }

        Vector3 pointA = GetSupportFaceCenter(boxA, normal);
        Vector3 pointB = GetSupportFaceCenter(boxB, -normal);

        Vector3 contactPoint;

        if (a.IsStatic && !b.IsStatic)
        {
            contactPoint = pointB;
        }
        else if (b.IsStatic && !a.IsStatic)
        {
            contactPoint = pointA;
        }
        else
        {
            contactPoint = (pointA + pointB) * 0.5f;
        }

        // Apply collision impulse.
        ApplyImpulse(
            a,
            b,
            normal,
            contactPoint,
            boxA.Center,
            boxB.Center,
            boxA.HalfExtents,
            boxB.HalfExtents
        );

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

    private static void ApplyImpulse(
        Rigidbody a,
        Rigidbody b,
        Vector3 normal,
        Vector3 contactPoint,
        Vector3 centerA,
        Vector3 centerB,
        Vector3 halfExtentsA,
        Vector3 halfExtentsB)
    {
        float invMassA = GetInverseMass(a);
        float invMassB = GetInverseMass(b);

        if (invMassA + invMassB <= 0f)
            return;

        // Lever arms from centers of mass.
        Vector3 ra = contactPoint - centerA;
        Vector3 rb = contactPoint - centerB;

        // Velocity at contact points.
        Vector3 velocityA =
            a.Velocity + Vector3.Cross(a.AngularVelocity, ra);

        Vector3 velocityB =
            b.Velocity + Vector3.Cross(b.AngularVelocity, rb);

        Vector3 relativeVelocity = velocityB - velocityA;

        float velocityAlongNormal =
            Vector3.Dot(relativeVelocity, normal);

        if (velocityAlongNormal >= 0f)
            return;

        float restitution = MathF.Min(
            a.Restitution,
            b.Restitution);

        // Effective mass includes rotational inertia.
        Vector3 crossA = Vector3.Cross(ra, normal);
        Vector3 crossB = Vector3.Cross(rb, normal);

        Vector3 angularA = ApplyInverseInertia(
            a, crossA, halfExtentsA);

        Vector3 angularB = ApplyInverseInertia(
            b, crossB, halfExtentsB);

        float rotationalMass =
            Vector3.Dot(
                Vector3.Cross(angularA, ra)
                + Vector3.Cross(angularB, rb),
                normal);

        float denominator =
            invMassA + invMassB + rotationalMass;

        if (denominator <= Epsilon)
            return;

        float j = -(1f + restitution)
                  * velocityAlongNormal
                  / denominator;

        Vector3 impulse = normal * j;

        ApplyImpulseToBody(a, -impulse, ra, halfExtentsA);
        ApplyImpulseToBody(b, impulse, rb, halfExtentsB);

        // --------------------------------
        // FRICTION
        // --------------------------------

        velocityA =
            a.Velocity + Vector3.Cross(a.AngularVelocity, ra);

        velocityB =
            b.Velocity + Vector3.Cross(b.AngularVelocity, rb);

        relativeVelocity = velocityB - velocityA;

        Vector3 tangent = relativeVelocity
            - Vector3.Dot(relativeVelocity, normal) * normal;

        if (tangent.LengthSquared < Epsilon)
            return;

        tangent.Normalize();

        Vector3 tangentCrossA = Vector3.Cross(ra, tangent);
        Vector3 tangentCrossB = Vector3.Cross(rb, tangent);

        Vector3 tangentAngularA = ApplyInverseInertia(
            a, tangentCrossA, halfExtentsA);

        Vector3 tangentAngularB = ApplyInverseInertia(
            b, tangentCrossB, halfExtentsB);

        float tangentDenominator =
            invMassA + invMassB +
            Vector3.Dot(
                Vector3.Cross(tangentAngularA, ra)
                + Vector3.Cross(tangentAngularB, rb),
                tangent);

        if (tangentDenominator <= Epsilon)
            return;

        float jt = -Vector3.Dot(relativeVelocity, tangent)
                   / tangentDenominator;

        float staticFriction = MathF.Sqrt(
            a.StaticFriction * b.StaticFriction);

        float dynamicFriction = MathF.Sqrt(
            a.DynamicFriction * b.DynamicFriction);

        Vector3 frictionImpulse;

        float maxStaticFriction = j * staticFriction;
        float maxDynamicFriction = j * dynamicFriction;

        if (MathF.Abs(jt) <= maxStaticFriction)
        {
            // Static friction
            frictionImpulse = tangent * jt;
        }
        else
        {
            // Dynamic friction
            float clampedJt = Math.Clamp(
                jt,
                -maxDynamicFriction,
                maxDynamicFriction);

            frictionImpulse = tangent * clampedJt;
        }

        ApplyImpulseToBody(
            a, -frictionImpulse, ra, halfExtentsA);

        ApplyImpulseToBody(
            b, frictionImpulse, rb, halfExtentsB);
    }

    private static void ApplyImpulseToBody(
        Rigidbody body,
        Vector3 impulse,
        Vector3 leverArm,
        Vector3 halfExtents)
    {
        if (body.IsStatic)
            return;

        // Linear velocity change.
        body.Velocity += impulse / body.Mass;

        // Angular velocity change.
        Vector3 angularImpulse =
            Vector3.Cross(leverArm, impulse);

        body.AngularVelocity += ApplyInverseInertia(
            body, angularImpulse, halfExtents);
    }

    // Applies the inverse world-space inertia tensor.
    private static Vector3 ApplyInverseInertia(
        Rigidbody body,
        Vector3 value,
        Vector3 halfExtents)
    {
        if (body.IsStatic)
            return Vector3.Zero;

        Vector3 inertia = body.GetLocalInertia(halfExtents);

        Quaternion inverseRotation =
            Quaternion.Invert(body.Orientation);

        Vector3 localValue = Vector3.Transform(
            value, inverseRotation);

        Vector3 localResult = new(
            inertia.X > Epsilon ? localValue.X / inertia.X : 0f,
            inertia.Y > Epsilon ? localValue.Y / inertia.Y : 0f,
            inertia.Z > Epsilon ? localValue.Z / inertia.Z : 0f
        );

        return Vector3.Transform(
            localResult, body.Orientation);
    }

    private static Vector3 GetSupportPoint(
        OBB box,
        Vector3 direction)
    {
        Vector3 result = box.Center;

        for (int i = 0; i < 3; i++)
        {
            float sign =
                Vector3.Dot(box.Axes[i], direction) >= 0f
                    ? 1f
                    : -1f;

            Vector3 axis = box.Axes[i];

            float extent = i switch
            {
                0 => box.HalfExtents.X,
                1 => box.HalfExtents.Y,
                _ => box.HalfExtents.Z
            };

            result += axis * extent * sign;
        }

        return result;
    }

    private static Vector3 GetSupportFaceCenter(
        OBB box,
        Vector3 direction)
    {
        int bestAxis = 0;
        float bestDot = MathF.Abs(
            Vector3.Dot(box.Axes[0], direction));

        for (int i = 1; i < 3; i++)
        {
            float dot = MathF.Abs(
                Vector3.Dot(box.Axes[i], direction));

            if (dot > bestDot)
            {
                bestDot = dot;
                bestAxis = i;
            }
        }

        Vector3 axis = box.Axes[bestAxis];

        float extent = bestAxis switch
        {
            0 => box.HalfExtents.X,
            1 => box.HalfExtents.Y,
            _ => box.HalfExtents.Z
        };

        float sign = Vector3.Dot(axis, direction) >= 0f
            ? 1f
            : -1f;

        return box.Center + axis * extent * sign;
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
        collisionNormal = Vector3.Zero;
        penetration = float.MaxValue;

        Vector3 centerDifference = b.Center - a.Center;

        // Test the three axes of A.
        for (int i = 0; i < 3; i++)
        {
            if (!TestAxis(
                a, b, centerDifference,
                a.Axes[i],
                ref collisionNormal,
                ref penetration))
                return false;
        }

        // Test the three axes of B.
        for (int i = 0; i < 3; i++)
        {
            if (!TestAxis(
                a, b, centerDifference,
                b.Axes[i],
                ref collisionNormal,
                ref penetration))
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
                    axis,
                    ref collisionNormal,
                    ref penetration))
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
        ref Vector3 collisionNormal,
        ref float penetration)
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
        if (overlap < penetration)
        {
            penetration = overlap;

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

