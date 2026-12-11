
using System;
using System.Collections.Generic;
using OpenTK.Mathematics;

public class PhysicsWorld
{
    private readonly List<GameObject> objects = new();

    private const float FixedDeltaTime = 1f / 60f;
    private const int SolverIterations = 4;

    private float accumulator;

    public void AddBody(GameObject obj)
    {
        if (obj.Rigidbody == null)
            throw new InvalidOperationException(
                "GameObject has no Rigidbody.");

        if (objects.Contains(obj))
            return;

        Rigidbody body = obj.Rigidbody;

        body.Position = obj.Position;
        body.Orientation = obj.Rotation;

        // Center of mass in scaled local coordinates.
        body.CenterOfMass = obj.Mesh.GetCenterOfMass() * obj.Scale;

        // Approximate the object's inertia using its bounding box.
        Vector3 halfExtents =
            (obj.Mesh.maxBounds - obj.Mesh.minBounds) * 0.5f;

        halfExtents *= new Vector3(
            MathF.Abs(obj.Scale.X),
            MathF.Abs(obj.Scale.Y),
            MathF.Abs(obj.Scale.Z)
        );

        if (!body.IsStatic)
            body.SetBoxInertia(halfExtents);

        objects.Add(obj);
    }

    public void RemoveBody(GameObject obj)
    {
        objects.Remove(obj);
    }

    public void Update(float deltaTime)
    {
        accumulator += MathF.Min(deltaTime, 0.25f);

        while (accumulator >= FixedDeltaTime)
        {
            Simulate(FixedDeltaTime);
            accumulator -= FixedDeltaTime;
        }
    }

    private void Simulate(float deltaTime)
    {
        // 1. Integrate forces.
        foreach (GameObject obj in objects)
        {
            if (!obj.IsActive) continue;

            Rigidbody body = obj.Rigidbody!;

            body.Update(deltaTime);

            if (!body.IsStatic){
                obj.Position = body.Position;
                obj.Rotation = body.Orientation;
            }
        }

        // 2. Collision detection and resolution.
        for (int iteration = 0;
             iteration < SolverIterations;
             iteration++)
        {
            for (int i = 0; i < objects.Count; i++)
            {
                GameObject objA = objects[i];

                if(!objA.IsActive) continue;

                for (int j = i + 1; j < objects.Count; j++)
                {
                    GameObject objB = objects[j];

                    if(!objB.IsActive) continue;

                    Rigidbody a = objA.Rigidbody!;
                    Rigidbody b = objB.Rigidbody!;

                    if (a.IsStatic && b.IsStatic)
                        continue;

                    // Generate current OBBs.
                    OBB boxA = OBB.FromGameObject(objA);
                    OBB boxB = OBB.FromGameObject(objB);

                    Collision.ResolveCollision(
                        a, b, boxA, boxB);

                    // Synchronize corrected transforms.
                    if (!a.IsStatic)
                    {
                        objA.Position = a.Position;
                        objA.Rotation = a.Orientation;
                    }

                    if (!b.IsStatic)
                    {
                        objB.Position = b.Position;
                        objB.Rotation = b.Orientation;
                    }
                }
            }
        }
    }

    public bool Raycast(Ray ray, float maxDistance, out RayHit hit)
    {
        hit = default;
        float best = maxDistance;
        bool found = false;

        foreach (GameObject obj in objects)
        {
            if (!obj.IsActive) continue;

            OBB box = OBB.FromGameObject(obj);
            if (!RayTests.VsOBB(ray, box, out float t, out Vector3 normal)) continue;
            if (t > best) continue;

            best = t;
            found = true;
            hit = new RayHit
            {
                Object = obj,
                Distance = t,
                Point = ray.PointAt(t),
                Normal = normal
            };
        }

        return found;
    }
}
