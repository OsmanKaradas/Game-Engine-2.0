using OpenTK.Mathematics;

public struct Ray
{
    public Vector3 Origin;
    public Vector3 Direction; // normalized

    public Ray(Vector3 origin, Vector3 direction)
    {
        Origin = origin;
        Direction = direction.Normalized();
    }

    public Vector3 PointAt(float t) => Origin + Direction * t;
}

public struct RayHit
{
    public GameObject Object;
    public float Distance;
    public Vector3 Point;
    public Vector3 Normal;
}

public static class RayTests
{
    public static bool VsOBB(Ray ray, OBB box, out float distance, out Vector3 normal)
    {
        distance = 0f;
        normal = Vector3.Zero;

        Vector3 p = ray.Origin - box.Center;
        float tEnter = float.NegativeInfinity;
        float tExit = float.PositiveInfinity;
        Vector3 enterNormal = Vector3.Zero;

        for (int i = 0; i < 3; i++)
        {
            Vector3 axis = box.Axes[i];
            float halfExtent = i == 0 ? box.HalfExtents.X
                             : i == 1 ? box.HalfExtents.Y
                             : box.HalfExtents.Z;

            float origin = Vector3.Dot(p, axis);
            float dir = Vector3.Dot(ray.Direction, axis);

            if (MathF.Abs(dir) < 1e-8f)
            {
                // Parallel to this slab: miss if it starts outside.
                if (MathF.Abs(origin) > halfExtent) return false;
                continue;
            }

            float t1 = (-halfExtent - origin) / dir; // -axis face
            float t2 = ( halfExtent - origin) / dir; // +axis face
            Vector3 n1 = -axis;
            Vector3 n2 = axis;

            if (t1 > t2)
            {
                (t1, t2) = (t2, t1);
                (n1, n2) = (n2, n1);
            }

            if (t1 > tEnter) { tEnter = t1; enterNormal = n1; }
            if (t2 < tExit) tExit = t2;

            if (tEnter > tExit) return false; // slabs don't overlap
        }

        if (tExit < 0f) return false;  // box is behind the ray
        if (tEnter < 0f) return false; // origin inside the box: ignored here

        distance = tEnter;
        normal = enterNormal;
        return true;
    }
}