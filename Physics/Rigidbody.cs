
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
    public Vector3 Acceleration;

    // Angular motion (radians per second)
    public Vector3 AngularVelocity { get; set; }
    public Vector3 AngularAcceleration;


    // Physics properties
    public float Mass { get; set; } = 1f;
    public float Restitution { get; set; } = 0.2f;

    public float LinearDamping { get; set; } = 2f;
    public float AngularDamping { get; set; } = 3f;

    public float StaticFriction { get; set; } = 0.6f;
    public float DynamicFriction { get; set; } = 0.4f;

    public Vector3 InertiaHalfExtents { get; set; } = Vector3.One * 0.5f;
    public Vector3 CenterOfMass { get; set; }
    public Vector3 WorldCenterOfMass =>
        Position + Vector3.Transform(CenterOfMass, Orientation);

    public bool UseGravity { get; set; } = true;
    public bool IsStatic { get; set; } = false;

    // Accumulated forces
    public Vector3 force;
    public Vector3 torque;

    public Rigidbody()
    {
    }

    // Apply force over the next simulation step.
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

    // Apply force at a world-space position.
    public void AddForceAtPosition(Vector3 value, Vector3 point)
    {
        if (IsStatic)
            return;

        force += value;

        Vector3 leverArm = point - WorldCenterOfMass;
        torque += Vector3.Cross(leverArm, value);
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
            Acceleration.Y += Gravity;

        // Velocity is measured at the center of mass; Position is the mesh origin.
        Vector3 worldCenterOfMass = WorldCenterOfMass;
        Velocity += Acceleration * deltaTime;
        worldCenterOfMass += Velocity * deltaTime;

        Velocity *= MathF.Exp(-LinearDamping * deltaTime);

        // -------------------------
        // ANGULAR MOTION
        // -------------------------

        Vector3 inertia = GetLocalInertia(InertiaHalfExtents);

        Quaternion inverseRotation =
            Quaternion.Invert(Orientation);

        // Convert torque to local coordinates.
        Vector3 localTorque = Vector3.Transform(
            torque, inverseRotation);

        // Calculate local angular acceleration.
        Vector3 localAngularVelocity = Vector3.Transform(
            AngularVelocity, inverseRotation);

        Vector3 angularMomentum = new(
            inertia.X * localAngularVelocity.X,
            inertia.Y * localAngularVelocity.Y,
            inertia.Z * localAngularVelocity.Z
        );

        Vector3 gyroscopicTorque = Vector3.Cross(
            localAngularVelocity, angularMomentum);

        Vector3 netTorque = localTorque - gyroscopicTorque;

        Vector3 localAngularAcceleration = new(
            inertia.X > 0.000001f
                ? netTorque.X / inertia.X : 0f,

            inertia.Y > 0.000001f
                ? netTorque.Y / inertia.Y : 0f,

            inertia.Z > 0.000001f
                ? netTorque.Z / inertia.Z : 0f
        );

        AngularAcceleration = Vector3.Transform(
            localAngularAcceleration, Orientation);

        AngularVelocity += AngularAcceleration * deltaTime;

        AngularVelocity *= MathF.Exp(
            -AngularDamping * deltaTime);

        // Integrate orientation.
        float angularSpeed = AngularVelocity.Length;

        if (angularSpeed > 0.000001f)
        {
            Vector3 axis = AngularVelocity / angularSpeed;

            Quaternion deltaRotation =
                Quaternion.FromAxisAngle(
                    axis,
                    angularSpeed * deltaTime);

            Orientation = Quaternion.Normalize(
                deltaRotation * Orientation);
        }

        // Keep the center of mass on its integrated path while the mesh rotates.
        Position = worldCenterOfMass - Vector3.Transform(CenterOfMass, Orientation);

        // -------------------------
        // CLEAR ACCUMULATED FORCES
        // -------------------------

        force = Vector3.Zero;
        torque = Vector3.Zero;
    }


    // Box inertia tensor in local coordinates.
    public Vector3 GetLocalInertia(Vector3 halfExtents)
    {
        float x = halfExtents.X * 2f;
        float y = halfExtents.Y * 2f;
        float z = halfExtents.Z * 2f;

        return new Vector3(
            Mass / 12f * (y * y + z * z),
            Mass / 12f * (x * x + z * z),
            Mass / 12f * (x * x + y * y)
        );
    }

    public Vector3 ApplyInverseInertia(Vector3 worldVector)
    {
        if (IsStatic || Mass <= 0f)
            return Vector3.Zero;

        // Transform the vector into local space.
        Quaternion inverseRotation = Quaternion.Invert(Orientation);

        Vector3 localVector = Vector3.Transform(
            worldVector,
            inverseRotation
        );

        // Calculate local-space inverse inertia tensor.
        Vector3 inertia = GetLocalInertia(InertiaHalfExtents);

        Vector3 localResult = new Vector3(
            inertia.X > 0.000001f ? localVector.X / inertia.X : 0f,
            inertia.Y > 0.000001f ? localVector.Y / inertia.Y : 0f,
            inertia.Z > 0.000001f ? localVector.Z / inertia.Z : 0f
        );

        // Transform the result back into world space.
        return Vector3.Transform(localResult, Orientation);
    }
}