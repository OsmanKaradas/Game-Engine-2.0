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

    // Angular motion (world space)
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

    private Vector3 force;
    public Vector3 torque;

    public Rigidbody() { }

    public Vector3 WorldCenterOfMass =>
        Position + Vector3.Transform(CenterOfMass, Orientation);

    public void AddForce(Vector3 value)
    {
        if (!IsStatic)
            force += value;
    }

    public void AddTorque(Vector3 value)
    {
        if (!IsStatic)
            torque += value;
    }

    // Apply force at a world-space point; produces torque about the COM
    public void AddForceAtPosition(Vector3 value, Vector3 worldPosition)
    {
        if (IsStatic)
            return;

        force += value;
        torque += Vector3.Cross(worldPosition - WorldCenterOfMass, value);
    }

    // Multiply a world-space torque by the world-space inverse inertia tensor
    public Vector3 ApplyInverseInertia(Vector3 worldVector)
    {
        if (IsStatic)
            return Vector3.Zero;

        Quaternion inverseRotation = Quaternion.Invert(Orientation);
        Vector3 localVector = Vector3.Transform(worldVector, inverseRotation);

        Vector3 localResult = new Vector3(
            InertiaTensor.X > 1e-6f ? localVector.X / InertiaTensor.X : 0f,
            InertiaTensor.Y > 1e-6f ? localVector.Y / InertiaTensor.Y : 0f,
            InertiaTensor.Z > 1e-6f ? localVector.Z / InertiaTensor.Z : 0f
        );

        return Vector3.Transform(localResult, Orientation);
    }

    // Integrate orientation from world-space angular velocity
    private void IntegrateRotation(float deltaTime)
    {
        float angularSpeed = AngularVelocity.Length;
        if (angularSpeed < 1e-6f)
            return;

        Vector3 axis = AngularVelocity / angularSpeed;
        float angle = angularSpeed * deltaTime;

        Quaternion deltaRotation = Quaternion.FromAxisAngle(axis, angle);
        Orientation = Quaternion.Normalize(deltaRotation * Orientation);
    }

    // Box inertia about the center of mass, in local space
    public void SetBoxInertia(Vector3 halfExtents)
    {
        float m = Mass / 3f;
        InertiaTensor = new Vector3(
            m * (halfExtents.Y * halfExtents.Y + halfExtents.Z * halfExtents.Z),
            m * (halfExtents.X * halfExtents.X + halfExtents.Z * halfExtents.Z),
            m * (halfExtents.X * halfExtents.X + halfExtents.Y * halfExtents.Y)
        );
    }

    public void Update(float deltaTime)
    {
        if (IsStatic)
        {
            Velocity = Vector3.Zero;
            AngularVelocity = Vector3.Zero;
            Acceleration = Vector3.Zero;
            AngularAcceleration = Vector3.Zero;
            force = Vector3.Zero;
            torque = Vector3.Zero;
            return;
        }

        if (Mass <= 0f)
            throw new InvalidOperationException("Mass must be greater than zero.");

        // -------------------------
        // LINEAR MOTION
        // -------------------------

        Acceleration = force / Mass;

        if (UseGravity)
            Acceleration = new(Acceleration.X, Acceleration.Y + Gravity, Acceleration.Z);

        Velocity += Acceleration * deltaTime;
        Position += Velocity * deltaTime;

        Velocity *= MathF.Exp(-LinearDamping * deltaTime);

        // -------------------------
        // ANGULAR MOTION
        // -------------------------

        Quaternion inverseRotation = Quaternion.Invert(Orientation);

        // Convert world-space values into local space.
        Vector3 localTorque = Vector3.Transform(
            torque, inverseRotation);

        Vector3 localAngularVelocity = Vector3.Transform(
            AngularVelocity, inverseRotation);

        // Calculate angular momentum: L = I * omega.
        Vector3 angularMomentum = new(
            InertiaTensor.X * localAngularVelocity.X,
            InertiaTensor.Y * localAngularVelocity.Y,
            InertiaTensor.Z * localAngularVelocity.Z
        );

        // Gyroscopic term: omega x (I * omega).
        Vector3 gyroscopicTorque = Vector3.Cross(
            localAngularVelocity, angularMomentum);

        // Euler's rigid-body equation:
        // alpha = I^-1 * (torque - omega x (I * omega)).
        Vector3 netTorque = localTorque - gyroscopicTorque;

        Vector3 localAngularAcceleration = new(
            InertiaTensor.X > 1e-6f
                ? netTorque.X / InertiaTensor.X : 0f,

            InertiaTensor.Y > 1e-6f
                ? netTorque.Y / InertiaTensor.Y : 0f,

            InertiaTensor.Z > 1e-6f
                ? netTorque.Z / InertiaTensor.Z : 0f
        );

        // Convert angular acceleration back into world space.
        AngularAcceleration = Vector3.Transform(
            localAngularAcceleration, Orientation);

        // Integrate angular velocity.
        AngularVelocity += AngularAcceleration * deltaTime;

        // Apply angular damping.
        AngularVelocity *= MathF.Exp(-AngularDamping * deltaTime);

        // Integrate orientation.
        IntegrateRotation(deltaTime);

        // -------------------------
        // CLEAR ACCUMULATED FORCES
        // -------------------------

        force = Vector3.Zero;
        torque = Vector3.Zero;
    }
}