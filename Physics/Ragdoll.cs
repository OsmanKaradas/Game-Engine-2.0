using OpenTK.Mathematics;

public abstract class RagdollJoint
{
    public Rigidbody BodyA;
    public Rigidbody BodyB;

    public Vector3 LocalAnchorA;
    public Vector3 LocalAnchorB;

    public abstract void Solve(float deltaTime);
}


public class BallSocketJoint
{
    public Rigidbody BodyA { get; }
    public Rigidbody BodyB { get; }

    // Anchor positions relative to each body's origin.
    public Vector3 LocalAnchorA { get; }
    public Vector3 LocalAnchorB { get; }

    public float BiasFactor { get; set; } = 0.2f;
    public float MaxBias { get; set; } = 2.0f;

    public BallSocketJoint(
        Rigidbody bodyA,
        Rigidbody bodyB,
        Vector3 worldAnchor)
    {
        BodyA = bodyA;
        BodyB = bodyB;

        Quaternion inverseA = Quaternion.Invert(bodyA.Orientation);
        Quaternion inverseB = Quaternion.Invert(bodyB.Orientation);

        LocalAnchorA = Vector3.Transform(
            worldAnchor - bodyA.Position,
            inverseA);

        LocalAnchorB = Vector3.Transform(
            worldAnchor - bodyB.Position,
            inverseB);
    }

    public void Solve(float deltaTime)
    {
        if (deltaTime <= 0f)
            return;

        Vector3 anchorA =
            BodyA.Position +
            Vector3.Transform(LocalAnchorA, BodyA.Orientation);

        Vector3 anchorB =
            BodyB.Position +
            Vector3.Transform(LocalAnchorB, BodyB.Orientation);

        Vector3 rA = anchorA - BodyA.WorldCenterOfMass;
        Vector3 rB = anchorB - BodyB.WorldCenterOfMass;

        Vector3 error = anchorB - anchorA;

        Vector3 velocityA =
            BodyA.Velocity +
            Vector3.Cross(BodyA.AngularVelocity, rA);

        Vector3 velocityB =
            BodyB.Velocity +
            Vector3.Cross(BodyB.AngularVelocity, rB);

        Vector3 relativeVelocity = velocityB - velocityA;

        float inverseMassA =
            BodyA.IsStatic ? 0f : 1f / BodyA.Mass;

        float inverseMassB =
            BodyB.IsStatic ? 0f : 1f / BodyB.Mass;

        Vector3 bias = error * (BiasFactor / deltaTime);

        if (bias.Length > MaxBias)
            bias = bias.Normalized() * MaxBias;

        // Solve one axis at a time.
        for (int i = 0; i < 3; i++)
        {
            Vector3 axis = i switch
            {
                0 => Vector3.UnitX,
                1 => Vector3.UnitY,
                _ => Vector3.UnitZ
            };

            Vector3 torqueA = Vector3.Cross(rA, axis);
            Vector3 torqueB = Vector3.Cross(rB, axis);

            Vector3 angularA =
                BodyA.ApplyInverseInertia(torqueA);

            Vector3 angularB =
                BodyB.ApplyInverseInertia(torqueB);

            float effectiveMass =
                inverseMassA +
                inverseMassB +
                Vector3.Dot(
                    axis,
                    Vector3.Cross(angularA, rA) +
                    Vector3.Cross(angularB, rB));

            if (effectiveMass < 0.000001f)
                continue;

            float velocityError =
                Vector3.Dot(relativeVelocity, axis);

            float positionalBias =
                Vector3.Dot(bias, axis);

            float impulseMagnitude =
                -(velocityError + positionalBias) /
                effectiveMass;

            Vector3 impulse = axis * impulseMagnitude;

            ApplyImpulse(BodyA, -impulse, rA);
            ApplyImpulse(BodyB, impulse, rB);

            // Update relative velocity for the next axis.
            velocityA =
                BodyA.Velocity +
                Vector3.Cross(BodyA.AngularVelocity, rA);

            velocityB =
                BodyB.Velocity +
                Vector3.Cross(BodyB.AngularVelocity, rB);

            relativeVelocity = velocityB - velocityA;
        }
    }

    private static void ApplyImpulse(
        Rigidbody body,
        Vector3 impulse,
        Vector3 leverArm)
    {
        if (body.IsStatic)
            return;

        body.Velocity += impulse / body.Mass;

        Vector3 torque = Vector3.Cross(leverArm, impulse);

        body.AngularVelocity +=
            body.ApplyInverseInertia(torque);
    }
}

public class HingeJoint
{
    public Rigidbody BodyA { get; }
    public Rigidbody BodyB { get; }

    public Vector3 LocalAnchorA { get; }
    public Vector3 LocalAnchorB { get; }

    public Vector3 LocalAxisA { get; }
    public Vector3 LocalAxisB { get; }

    public float BiasFactor { get; set; } = 0.2f;
    public float MaxBias { get; set; } = 2f;

    public HingeJoint(
        Rigidbody bodyA,
        Rigidbody bodyB,
        Vector3 worldAnchor,
        Vector3 worldAxis)
    {
        BodyA = bodyA;
        BodyB = bodyB;

        Quaternion inverseA = Quaternion.Invert(bodyA.Orientation);
        Quaternion inverseB = Quaternion.Invert(bodyB.Orientation);

        LocalAnchorA = Vector3.Transform(
            worldAnchor - bodyA.Position, inverseA);

        LocalAnchorB = Vector3.Transform(
            worldAnchor - bodyB.Position, inverseB);

        worldAxis.Normalize();

        LocalAxisA = Vector3.Transform(worldAxis, inverseA);
        LocalAxisB = Vector3.Transform(worldAxis, inverseB);
    }

    public void Solve(float dt)
    {
        if (dt <= 0f)
            return;

        SolveAnchor(dt);
        SolveAxisAlignment(dt);
    }

    private void SolveAnchor(float dt)
    {
        Vector3 pA = BodyA.Position +
            Vector3.Transform(LocalAnchorA, BodyA.Orientation);

        Vector3 pB = BodyB.Position +
            Vector3.Transform(LocalAnchorB, BodyB.Orientation);

        Vector3 rA = pA - BodyA.WorldCenterOfMass;
        Vector3 rB = pB - BodyB.WorldCenterOfMass;

        Vector3 vA = BodyA.Velocity +
            Vector3.Cross(BodyA.AngularVelocity, rA);

        Vector3 vB = BodyB.Velocity +
            Vector3.Cross(BodyB.AngularVelocity, rB);

        Vector3 relativeVelocity = vB - vA;
        Vector3 bias = (pB - pA) * (BiasFactor / dt);

        if (bias.Length > MaxBias)
            bias = bias.Normalized() * MaxBias;

        SolveLinearAxis(Vector3.UnitX, rA, rB,
            relativeVelocity, bias);

        vA = BodyA.Velocity +
            Vector3.Cross(BodyA.AngularVelocity, rA);

        vB = BodyB.Velocity +
            Vector3.Cross(BodyB.AngularVelocity, rB);

        relativeVelocity = vB - vA;

        SolveLinearAxis(Vector3.UnitY, rA, rB,
            relativeVelocity, bias);

        vA = BodyA.Velocity +
            Vector3.Cross(BodyA.AngularVelocity, rA);

        vB = BodyB.Velocity +
            Vector3.Cross(BodyB.AngularVelocity, rB);

        relativeVelocity = vB - vA;

        SolveLinearAxis(Vector3.UnitZ, rA, rB,
            relativeVelocity, bias);
    }

    private void SolveLinearAxis(
        Vector3 axis,
        Vector3 rA,
        Vector3 rB,
        Vector3 relativeVelocity,
        Vector3 bias)
    {
        float invMassA = BodyA.IsStatic ? 0f : 1f / BodyA.Mass;
        float invMassB = BodyB.IsStatic ? 0f : 1f / BodyB.Mass;

        Vector3 angularA = BodyA.ApplyInverseInertia(
            Vector3.Cross(rA, axis));

        Vector3 angularB = BodyB.ApplyInverseInertia(
            Vector3.Cross(rB, axis));

        float effectiveMass =
            invMassA + invMassB +
            Vector3.Dot(axis,
                Vector3.Cross(angularA, rA) +
                Vector3.Cross(angularB, rB));

        if (effectiveMass < 0.000001f)
            return;

        float velocityError = Vector3.Dot(relativeVelocity, axis);
        float positionalBias = Vector3.Dot(bias, axis);

        float lambda =
            -(velocityError + positionalBias) / effectiveMass;

        Vector3 impulse = axis * lambda;

        ApplyImpulse(BodyA, -impulse, rA);
        ApplyImpulse(BodyB, impulse, rB);
    }

    private void SolveAxisAlignment(float dt)
    {
        Vector3 axisA = Vector3.Transform(
            LocalAxisA, BodyA.Orientation).Normalized();

        Vector3 axisB = Vector3.Transform(
            LocalAxisB, BodyB.Orientation).Normalized();

        Vector3 error = Vector3.Cross(axisA, axisB);

        // The correction torque must be perpendicular
        // to the hinge axis.
        Vector3 relativeAngularVelocity =
            BodyB.AngularVelocity - BodyA.AngularVelocity;

        Vector3 bias = error * (BiasFactor / dt);

        if (bias.Length > MaxBias)
            bias = bias.Normalized() * MaxBias;

        Vector3 correction =
            relativeAngularVelocity + bias;

        // Remove the component around the hinge axis.
        correction -= axisA * Vector3.Dot(correction, axisA);

        Vector3 impulse =
            SolveAngularConstraint(correction, axisA);

        ApplyAngularImpulse(BodyA, -impulse);
        ApplyAngularImpulse(BodyB, impulse);
    }

    private Vector3 SolveAngularConstraint(
        Vector3 correction,
        Vector3 hingeAxis)
    {
        Vector3 tangent1 = Vector3.Cross(
            hingeAxis,
            MathF.Abs(hingeAxis.X) < 0.9f
                ? Vector3.UnitX
                : Vector3.UnitY).Normalized();

        Vector3 tangent2 = Vector3.Cross(
            hingeAxis, tangent1).Normalized();

        float k11 = AngularEffectiveMass(tangent1, tangent1);
        float k12 = AngularEffectiveMass(tangent1, tangent2);
        float k21 = AngularEffectiveMass(tangent2, tangent1);
        float k22 = AngularEffectiveMass(tangent2, tangent2);

        float c1 = Vector3.Dot(correction, tangent1);
        float c2 = Vector3.Dot(correction, tangent2);

        float determinant = k11 * k22 - k12 * k21;

        if (MathF.Abs(determinant) < 0.000001f)
            return Vector3.Zero;

        float x = (-c1 * k22 + c2 * k12) / determinant;
        float y = (-c2 * k11 + c1 * k21) / determinant;

        return tangent1 * x + tangent2 * y;
    }

    private float AngularEffectiveMass(Vector3 a, Vector3 b)
    {
        return Vector3.Dot(
            a,
            BodyA.ApplyInverseInertia(b) +
            BodyB.ApplyInverseInertia(b));
    }

    private static void ApplyImpulse(
        Rigidbody body,
        Vector3 impulse,
        Vector3 r)
    {
        if (body.IsStatic)
            return;

        body.Velocity += impulse / body.Mass;

        body.AngularVelocity += body.ApplyInverseInertia(
            Vector3.Cross(r, impulse));
    }

    private static void ApplyAngularImpulse(
        Rigidbody body,
        Vector3 impulse)
    {
        if (body.IsStatic)
            return;

        body.AngularVelocity +=
            body.ApplyInverseInertia(impulse);
    }
}
