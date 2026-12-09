
using System;
using OpenTK.Mathematics;

public class Rigidbody
{
    private const float Gravity = -9.81f;

    // Transform
    public Vector3 Position { get; set; }
    public Vector3 Velocity { get; set; }
    public Vector3 Acceleration;

    // Physics properties
    public float Mass { get; set; } = 1f;
    public float Restitution { get; set; } = 0.2f;
    public float LinearDamping { get; set; } = 2f;
    public float StaticFriction { get; set; } = 0.6f;
    public float DynamicFriction { get; set; } = 0.4f;

    public bool UseGravity { get; set; } = true;
    public bool IsStatic { get; set; } = false;

    // Accumulated forces
    public Vector3 force;

    public Rigidbody()
    {
    }

    // Apply force over the next simulation step.
    public void AddForce(Vector3 value)
    {
        if (!IsStatic)
            force += value;
    }

    // Integrate physics.
    public void Update(float deltaTime)
    {
        if (IsStatic)
        {
            Velocity = Vector3.Zero;
            Acceleration = Vector3.Zero;
            force = Vector3.Zero;
            return;
        }

        if (Mass <= 0f)
            throw new InvalidOperationException(
                "Mass must be greater than zero.");

        // Calculate acceleration from forces.
        Acceleration = force / Mass;

        if (UseGravity)
            Acceleration.Y += Gravity;

        // Semi-implicit Euler integration.
        Velocity += Acceleration * deltaTime;
        Position += Velocity * deltaTime;

        Velocity *= MathF.Exp(-LinearDamping * deltaTime);

        // Clear forces for the next step.
        force = Vector3.Zero;
    }
}
