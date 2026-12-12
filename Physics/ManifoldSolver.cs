using System;
using System.Collections.Generic;
using OpenTK.Mathematics;

// Sequential impulses with accumulated per-contact constraints.
internal static class ManifoldSolver
{
    private const int Iterations = 16;
    private const float Epsilon = 0.000001f;
    private const float BounceThreshold = 1f;

    private struct Contact
    {
        public Vector3 Ra, Rb;
        public float TargetVelocity, NormalImpulse;
        public Vector3 FrictionImpulse;
    }

    public static void Solve(Rigidbody a, Rigidbody b, Vector3 normal, List<Vector3> points)
    {
        float invMassA = a.IsStatic || a.Mass <= 0f ? 0f : 1f / a.Mass;
        float invMassB = b.IsStatic || b.Mass <= 0f ? 0f : 1f / b.Mass;
        if (invMassA + invMassB <= 0f || points.Count == 0) return;

        Vector3 comA = a.Position + Vector3.Transform(a.CenterOfMass, a.Orientation);
        Vector3 comB = b.Position + Vector3.Transform(b.CenterOfMass, b.Orientation);
        float restitution = MathF.Min(a.Restitution, b.Restitution);
        float staticFriction = MathF.Sqrt(a.StaticFriction * b.StaticFriction);
        float dynamicFriction = MathF.Sqrt(a.DynamicFriction * b.DynamicFriction);
        var contacts = new Contact[points.Count];
        for (int i = 0; i < points.Count; i++)
        {
            contacts[i].Ra = points[i] - comA;
            contacts[i].Rb = points[i] - comB;
            float speed = Vector3.Dot(RelativeVelocity(a, b, contacts[i].Ra, contacts[i].Rb), normal);
            contacts[i].TargetVelocity = speed < -BounceThreshold ? -restitution * speed : 0f;
        }

        for (int iteration = 0; iteration < Iterations; iteration++)
        {
            for (int i = 0; i < contacts.Length; i++)
            {
                ref Contact contact = ref contacts[i];
                Vector3 relativeVelocity = RelativeVelocity(a, b, contact.Ra, contact.Rb);
                float normalSpeed = Vector3.Dot(relativeVelocity, normal);
                float normalMass = EffectiveMass(a, b, contact.Ra, contact.Rb, normal, invMassA, invMassB);
                if (normalMass <= Epsilon) continue;
                float oldNormal = contact.NormalImpulse;
                contact.NormalImpulse = MathF.Max(0f, oldNormal + (contact.TargetVelocity - normalSpeed) / normalMass);
                Apply(a, b, contact.Ra, contact.Rb, normal * (contact.NormalImpulse - oldNormal));

                relativeVelocity = RelativeVelocity(a, b, contact.Ra, contact.Rb);
                Vector3 tangentVelocity = relativeVelocity - normal * Vector3.Dot(relativeVelocity, normal);
                Vector3 proposed = contact.FrictionImpulse;
                if (tangentVelocity.LengthSquared > Epsilon * Epsilon)
                {
                    Vector3 tangent = tangentVelocity.Normalized();
                    float tangentMass = EffectiveMass(a, b, contact.Ra, contact.Rb, tangent, invMassA, invMassB);
                    if (tangentMass > Epsilon) proposed -= tangent * (tangentVelocity.Length / tangentMass);
                }
                float staticLimit = staticFriction * contact.NormalImpulse;
                if (proposed.LengthSquared > staticLimit * staticLimit && proposed.LengthSquared > Epsilon * Epsilon)
                    proposed = proposed.Normalized() * (dynamicFriction * contact.NormalImpulse);
                Apply(a, b, contact.Ra, contact.Rb, proposed - contact.FrictionImpulse);
                contact.FrictionImpulse = proposed;
            }
        }
    }

    private static Vector3 RelativeVelocity(Rigidbody a, Rigidbody b, Vector3 ra, Vector3 rb) =>
        b.Velocity + Vector3.Cross(b.AngularVelocity, rb) - a.Velocity - Vector3.Cross(a.AngularVelocity, ra);

    private static float EffectiveMass(Rigidbody a, Rigidbody b, Vector3 ra, Vector3 rb, Vector3 direction, float invMassA, float invMassB)
    {
        Vector3 wa = InverseInertia(a, Vector3.Cross(ra, direction));
        Vector3 wb = InverseInertia(b, Vector3.Cross(rb, direction));
        return invMassA + invMassB + Vector3.Dot(Vector3.Cross(wa, ra) + Vector3.Cross(wb, rb), direction);
    }

    private static void Apply(Rigidbody a, Rigidbody b, Vector3 ra, Vector3 rb, Vector3 impulse)
    {
        if (!a.IsStatic && a.Mass > 0f)
        {
            a.Velocity -= impulse / a.Mass;
            a.AngularVelocity += InverseInertia(a, Vector3.Cross(ra, -impulse));
        }
        if (!b.IsStatic && b.Mass > 0f)
        {
            b.Velocity += impulse / b.Mass;
            b.AngularVelocity += InverseInertia(b, Vector3.Cross(rb, impulse));
        }
    }

    private static Vector3 InverseInertia(Rigidbody body, Vector3 value)
    {
        if (body.IsStatic || body.Mass <= 0f) return Vector3.Zero;
        Vector3 inertia = body.GetLocalInertia(body.InertiaHalfExtents);
        Vector3 local = Vector3.Transform(value, Quaternion.Invert(body.Orientation));
        Vector3 result = new(inertia.X > Epsilon ? local.X / inertia.X : 0f,
                             inertia.Y > Epsilon ? local.Y / inertia.Y : 0f,
                             inertia.Z > Epsilon ? local.Z / inertia.Z : 0f);
        return Vector3.Transform(result, body.Orientation);
    }
}
