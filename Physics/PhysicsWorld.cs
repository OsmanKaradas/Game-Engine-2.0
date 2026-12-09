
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
        OBB box = OBB.FromGameObject(obj);

        // The centre of mass is the mesh bounds centre, not the model origin.
        body.Position = box.Center;
        body.Orientation = obj.Orientation;
        body.SyncedOrientation = obj.Orientation;
        body.SetBoxInertia(box.HalfExtents);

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

            PullExternalOrientation(obj, body);

            body.Update(deltaTime);

            if (!body.IsStatic)
                WriteBack(obj, body);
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

                    // Synchronize corrected poses.
                    if (!a.IsStatic)
                        WriteBack(objA, a);

                    if (!b.IsStatic)
                        WriteBack(objB, b);
                }
            }
        }
    }

    // Copies the body's simulated pose back to its GameObject.
    private static void WriteBack(GameObject obj, Rigidbody body)
    {
        obj.Orientation = body.Orientation;
        body.SyncedOrientation = body.Orientation;

        obj.Position = body.Position - obj.GetCenterOffset();
    }

    // Picks up rotation changed on the GameObject from outside the physics, such as the editor or game code.
    private static void PullExternalOrientation(GameObject obj, Rigidbody body)
    {
        if (!obj.Orientation.Equals(body.SyncedOrientation))
        {
            body.Orientation = obj.Orientation;
            body.SyncedOrientation = obj.Orientation;
        }
    }
}
