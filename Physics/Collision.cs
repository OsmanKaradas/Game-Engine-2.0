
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

        Vector3 contactPoint = (pointA + pointB) * 0.5f;

        // Calculate impulses before changing positions.
        ApplyImpulse(a, b, normal, contactPoint);

        // Remove remaining penetration.
        CorrectPosition(a, b, normal, penetration);

        return true;
    }

    private static Vector3 GetSupportFaceCenter(
        OBB box,
        Vector3 direction)
    {
        // Find the box axis most aligned with the contact direction.
        int bestAxis = 0;
        float maxAlignment = 0f;

        for (int i = 0; i < 3; i++)
        {
            float alignment = MathF.Abs(
                Vector3.Dot(direction, box.Axes[i]));

            if (alignment > maxAlignment)
            {
                maxAlignment = alignment;
                bestAxis = i;
            }
        }

        // Move from the center to the center of the selected face.
        float sign = Vector3.Dot(
            direction, box.Axes[bestAxis]) >= 0f ? 1f : -1f;

        return box.Center +
            box.Axes[bestAxis] *
            box.HalfExtents[bestAxis] *
            sign;
    }

    private static Vector3 GetSupportPoint(OBB box, Vector3 direction)
    {
        Vector3 result = box.Center;

        for (int i = 0; i < 3; i++)
        {
            float projection =
                Vector3.Dot(direction, box.Axes[i]);

            if (MathF.Abs(projection) < 1e-5f)
                continue;

            float sign = projection > 0f ? 1f : -1f;

            result += box.Axes[i] *
                    box.HalfExtents[i] * sign;
        }

        return result;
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
        Vector3 contactPoint)
    {
        float invMassA = GetInverseMass(a);
        float invMassB = GetInverseMass(b);

        if (invMassA + invMassB <= 0f)
            return;

        // World-space centers of mass.
        Vector3 comA = a.Position +
            Vector3.Transform(a.CenterOfMass, a.Orientation);

        Vector3 comB = b.Position +
            Vector3.Transform(b.CenterOfMass, b.Orientation);

        // Lever arms from center of mass to contact point.
        Vector3 rA = contactPoint - a.CenterOfMass;
        Vector3 rB = contactPoint - b.CenterOfMass;

        // Velocity at contact points.
        Vector3 velocityA =
            a.Velocity + Vector3.Cross(a.AngularVelocity, rA);

        Vector3 velocityB =
            b.Velocity + Vector3.Cross(b.AngularVelocity, rB);

        Vector3 relativeVelocity = velocityB - velocityA;

        float velocityAlongNormal =
            Vector3.Dot(relativeVelocity, normal);

        if (velocityAlongNormal >= 0f)
            return;

        float restitution = MathF.Min(
            a.Restitution,
            b.Restitution
        );

        // Calculate rotational contribution to the denominator.
        Vector3 rnA = Vector3.Cross(rA, normal);
        Vector3 rnB = Vector3.Cross(rB, normal);

        Vector3 angularA = a.ApplyInverseInertia(rnA);
        Vector3 angularB = b.ApplyInverseInertia(rnB);

        float angularEffectA =
            Vector3.Dot(normal, Vector3.Cross(angularA, rA));

        float angularEffectB =
            Vector3.Dot(normal, Vector3.Cross(angularB, rB));

        float denominator =
            invMassA + invMassB +
            angularEffectA + angularEffectB;

        if (denominator <= Epsilon)
            return;

        // Normal impulse.
        float j = -(1f + restitution) *
                  velocityAlongNormal / denominator;

        Vector3 impulse = normal * j;

        ApplyImpulseToBody(a, -impulse, rA, invMassA);
        ApplyImpulseToBody(b, impulse, rB, invMassB);

        // --------------------------------
        // FRICTION
        // --------------------------------

        velocityA =
            a.Velocity + Vector3.Cross(a.AngularVelocity, rA);

        velocityB =
            b.Velocity + Vector3.Cross(b.AngularVelocity, rB);

        relativeVelocity = velocityB - velocityA;

        Vector3 tangent = relativeVelocity -
            Vector3.Dot(relativeVelocity, normal) * normal;

        if (tangent.LengthSquared < Epsilon)
            return;

        tangent.Normalize();

        Vector3 rtA = Vector3.Cross(rA, tangent);
        Vector3 rtB = Vector3.Cross(rB, tangent);

        float frictionDenominator =
            invMassA + invMassB +
            Vector3.Dot(
                tangent,
                Vector3.Cross(a.ApplyInverseInertia(rtA), rA)
            ) +
            Vector3.Dot(
                tangent,
                Vector3.Cross(b.ApplyInverseInertia(rtB), rB)
            );

        if (frictionDenominator <= Epsilon)
            return;

        float jt = -Vector3.Dot(relativeVelocity, tangent)
                   / frictionDenominator;

        float staticFriction = MathF.Sqrt(
            a.StaticFriction * b.StaticFriction
        );

        float dynamicFriction = MathF.Sqrt(
            a.DynamicFriction * b.DynamicFriction
        );

        float maxStaticFriction = j * staticFriction;

        Vector3 frictionImpulse;

        if (MathF.Abs(jt) <= maxStaticFriction)
        {
            frictionImpulse = tangent * jt;
        }
        else
        {
            frictionImpulse =
                tangent * (-j * dynamicFriction);
        }

        ApplyImpulseToBody(a, -frictionImpulse, rA, invMassA);
        ApplyImpulseToBody(b, frictionImpulse, rB, invMassB);
    }

    private static void ApplyImpulseToBody(
        Rigidbody body,
        Vector3 impulse,
        Vector3 leverArm,
        float inverseMass)
    {
        if (inverseMass <= 0f)
            return;

        body.Velocity += impulse * inverseMass;

        Vector3 angularImpulse =
            Vector3.Cross(leverArm, impulse);

        body.AngularVelocity +=
            body.ApplyInverseInertia(angularImpulse);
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
        Vector3 center =
            (new Vector4(localCenter, 1f) * model).Xyz;

        // Transform the local axes into world directions.
        // Normalize them so that scale is not applied twice.
        Vector3 axisX =
            (new Vector4(Vector3.UnitX, 0f) * model).Xyz.Normalized();

        Vector3 axisY =
            (new Vector4(Vector3.UnitY, 0f) * model).Xyz.Normalized();

        Vector3 axisZ =
            (new Vector4(Vector3.UnitZ, 0f) * model).Xyz.Normalized();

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

    private static float GetProjectionRadius(
        OBB box,
        Vector3 axis)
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

