
using System;
using OpenTK.Mathematics;

public class Rigidbody
{
    private const float Gravity = -9.81f;

    // Transform. Position is the centre of mass in world space.
    public Vector3 Position { get; set; }
    public Vector3 Velocity { get; set; }
    public Vector3 Acceleration;

    // Rotation. Angular velocity is in world space, in radians per second.
    public Quaternion Orientation { get; set; } = Quaternion.Identity;
    public Vector3 AngularVelocity { get; set; }

    // Orientation last written back to the GameObject. A different value on the GameObject
    // means it was changed from outside the physics (editor, game code).
    public Quaternion SyncedOrientation { get; internal set; } = Quaternion.Identity;

    // Inverse principal inertia of the box, along its own local axes.
    public Vector3 InverseInertiaLocal { get; private set; }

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
    public Vector3 force;
    public Vector3 torque;

    public Rigidbody()
    {
    }

    // Apply force over the next simulation step, through the centre of mass.
    public void AddForce(Vector3 value)
    {
        if (!IsStatic)
            force += value;
    }

    // Apply force at a world-space point. Off-centre forces also cause torque.
    public void AddForceAtPoint(Vector3 value, Vector3 worldPoint)
    {
        if (IsStatic)
            return;

        force += value;
        torque += Vector3.Cross(worldPoint - Position, value);
    }

    // Apply a torque over the next simulation step.
    public void AddTorque(Vector3 value)
    {
        if (!IsStatic)
            torque += value;
    }

    // Inertia of a solid box with these half extents, using the current Mass.
    public void SetBoxInertia(Vector3 halfExtents)
    {
        if (IsStatic || Mass <= 0f)
        {
            InverseInertiaLocal = Vector3.Zero;
            return;
        }

        // Full sizes are 2 * half extents. For a solid box, I_x = m/12 * (h_y² + h_z²) with full sizes,
        // which is m/3 * (e_y² + e_z²) with half extents.
        float ex2 = halfExtents.X * halfExtents.X;
        float ey2 = halfExtents.Y * halfExtents.Y;
        float ez2 = halfExtents.Z * halfExtents.Z;

        InverseInertiaLocal = new Vector3(
            InverseOrZero(Mass / 3f * (ey2 + ez2)),
            InverseOrZero(Mass / 3f * (ex2 + ez2)),
            InverseOrZero(Mass / 3f * (ex2 + ey2)));
    }

    // Applies the world-space inverse inertia tensor to a vector.
    // I⁻¹ = Σ invI_k · (axis_k axis_kᵀ), where axis_k are the body axes in world space.
    public Vector3 ApplyInverseInertia(Vector3 v)
    {
        if (IsStatic)
            return Vector3.Zero;

        Matrix4 rotation = Matrix4.CreateFromQuaternion(Orientation);

        Vector3 axisX = (new Vector4(Vector3.UnitX, 0f) * rotation).Xyz;
        Vector3 axisY = (new Vector4(Vector3.UnitY, 0f) * rotation).Xyz;
        Vector3 axisZ = (new Vector4(Vector3.UnitZ, 0f) * rotation).Xyz;

        return axisX * (InverseInertiaLocal.X * Vector3.Dot(axisX, v))
             + axisY * (InverseInertiaLocal.Y * Vector3.Dot(axisY, v))
             + axisZ * (InverseInertiaLocal.Z * Vector3.Dot(axisZ, v));
    }

    // Integrate physics.
    public void Update(float deltaTime)
    {
        if (IsStatic)
        {
            Velocity = Vector3.Zero;
            AngularVelocity = Vector3.Zero;
            Acceleration = Vector3.Zero;
            force = Vector3.Zero;
            torque = Vector3.Zero;
            return;
        }

        if (Mass <= 0f)
            throw new InvalidOperationException(
                "Mass must be greater than zero.");

        // Linear: semi-implicit Euler integration.
        Acceleration = force / Mass;

        if (UseGravity)
            Acceleration.Y += Gravity;

        Velocity += Acceleration * deltaTime;
        Position += Velocity * deltaTime;

        Velocity *= MathF.Exp(-LinearDamping * deltaTime);

        // Angular: torque changes angular velocity, then angular velocity rotates the orientation.
        AngularVelocity += ApplyInverseInertia(torque) * deltaTime;
        AngularVelocity *= MathF.Exp(-AngularDamping * deltaTime);

        IntegrateOrientation(deltaTime);

        // Clear forces for the next step.
        force = Vector3.Zero;
        torque = Vector3.Zero;
    }

    // Rotates the orientation by angular velocity over deltaTime, around a world-space axis.
    private void IntegrateOrientation(float deltaTime)
    {
        float speed = AngularVelocity.Length;

        if (speed < 1e-8f)
            return;

        Quaternion delta = Quaternion.FromAxisAngle(
            AngularVelocity / speed,
            speed * deltaTime);

        Orientation = Normalize(delta * Orientation);
    }

    private static Quaternion Normalize(Quaternion q)
    {
        float length = MathF.Sqrt(q.X * q.X + q.Y * q.Y + q.Z * q.Z + q.W * q.W);

        return new Quaternion(
            q.X / length,
            q.Y / length,
            q.Z / length,
            q.W / length);
    }

    private static float InverseOrZero(float inertia)
    {
        return inertia > 1e-8f ? 1f / inertia : 0f;
    }
}
