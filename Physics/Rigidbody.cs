
using System;
using OpenTK.Mathematics;

public class Rigidbody
{
    private const float Gravity = -9.81f;

    // Transform
    public Vector3 Position { get; set; }
    public Quaternion Orientation { get; set; } = Quaternion.Identity;

    // Linear motion
    public Vector3 Velocity { get; set; }
    public Vector3 Acceleration { get; set; }

    // Angular motion
    public Vector3 AngularVelocity { get; set; }
    public Vector3 AngularAcceleration { get; set; }

    // Center of mass in local coordinates
    public Vector3 CenterOfMass { get; set; }

    // Diagonal inertia tensor in local coordinates
    public Vector3 InertiaTensor { get; set; } = Vector3.One;

    // Physics properties
    public float Mass { get; set; } = 1f;
    public float Restitution { get; set; } = 0.2f;
    public float LinearDamping { get; set; } = 2f;
    public float AngularDamping { get; set; } = 0.5f;

    public float StaticFriction { get; set; } = 0.6f;
    public float DynamicFriction { get; set; } = 0.4f;

    public bool UseGravity { get; set; } = true;
    public bool IsStatic { get; set; } = false;

    // Accumulated forces and torques
    private Vector3 force;
    private Vector3 torque;

    public Rigidbody()
    {
    }

    // Apply force at the center of mass
    public void AddForce(Vector3 value)
    {
        if (!IsStatic)
            force += value;
    }

    // Apply torque directly
    public void AddTorque(Vector3 value)
    {
        if (!IsStatic)
            torque += value;
    }

    // Apply force at a world-space position
    public void AddForceAtPosition(Vector3 value, Vector3 worldPosition)
    {
        if (IsStatic)
            return;

        force += value;

        Vector3 worldCOM = Position +
            Vector3.Transform(CenterOfMass, Orientation);

        Vector3 leverArm = worldPosition - worldCOM;

        torque += Vector3.Cross(leverArm, value);
    }

    // Calculate inverse inertia tensor multiplication
    public Vector3 ApplyInverseInertia(Vector3 worldVector)
    {
        if (IsStatic)
            return Vector3.Zero;

        Quaternion inverseRotation = Quaternion.Invert(Orientation);

        Vector3 localVector =
            Vector3.Transform(worldVector, inverseRotation);

        Vector3 localResult = new Vector3(
            InertiaTensor.X > 1e-6f
                ? localVector.X / InertiaTensor.X : 0f,

            InertiaTensor.Y > 1e-6f
                ? localVector.Y / InertiaTensor.Y : 0f,

            InertiaTensor.Z > 1e-6f
                ? localVector.Z / InertiaTensor.Z : 0f
        );

        return Vector3.Transform(localResult, Orientation);
    }

    // Integrate orientation using angular velocity
    private void IntegrateRotation(float deltaTime)
    {
        float angularSpeed = AngularVelocity.Length;

        if (angularSpeed < 1e-6f)
            return;

        Vector3 axis = AngularVelocity / angularSpeed;
        float angle = angularSpeed * deltaTime;

        Quaternion deltaRotation =
            Quaternion.FromAxisAngle(axis, angle);

        Orientation = Quaternion.Normalize(
            deltaRotation * Orientation
        );
    }

    // Calculate inertia tensor for a box
    public void SetBoxInertia(Vector3 halfExtents)
    {
        InertiaTensor = new Vector3(
            Mass / 3f * (halfExtents.Y * halfExtents.Y +
                         halfExtents.Z * halfExtents.Z),

            Mass / 3f * (halfExtents.X * halfExtents.X +
                         halfExtents.Z * halfExtents.Z),

            Mass / 3f * (halfExtents.X * halfExtents.X +
                         halfExtents.Y * halfExtents.Y)
        );
    }

    public void Update(float deltaTime)
    {
        if (IsStatic)
        {
            Velocity = Vector3.Zero;
            Acceleration = Vector3.Zero;
            AngularVelocity = Vector3.Zero;
            AngularAcceleration = Vector3.Zero;

            force = Vector3.Zero;
            torque = Vector3.Zero;
            return;
        }

        if (Mass <= 0f)
            throw new InvalidOperationException(
                "Mass must be greater than zero."
            );

        // Save old world-space center of mass
        Vector3 oldWorldCOM = Position +
            Vector3.Transform(CenterOfMass, Orientation);

        // Linear acceleration
        Acceleration = force / Mass;

        if (UseGravity)
            Acceleration = new(Acceleration.X, Acceleration.Y + Gravity, Acceleration.Z);

        // Linear integration
        Velocity += Acceleration * deltaTime;
        Velocity *= MathF.Exp(-LinearDamping * deltaTime);

        Vector3 newWorldCOM = oldWorldCOM + Velocity * deltaTime;

        // Angular acceleration
        AngularAcceleration = ApplyInverseInertia(torque);

        // Angular integration
        AngularVelocity += AngularAcceleration * deltaTime;
        AngularVelocity *= MathF.Exp(-AngularDamping * deltaTime);

        IntegrateRotation(deltaTime);

        // Keep the center of mass consistent when the body rotates
        Position = newWorldCOM -
            Vector3.Transform(CenterOfMass, Orientation);

        // Clear accumulated forces and torques
        force = Vector3.Zero;
        torque = Vector3.Zero;
    }


}
