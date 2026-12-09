using OpenTK.Mathematics;
using Rendering;

public class GameObject
{
    public Mesh Mesh {get; set;}
    public Armature Armature {get; set;}
    public Rigidbody Rigidbody {get; set;}
    public Material Material {get; set;}
    public Vector3 Position {get; set;} = Vector3.Zero;

    // Source of truth for rotation. Physics integrates this directly, which avoids gimbal lock.
    public Quaternion Orientation {get; set;} = Quaternion.Identity;

    // Euler view of Orientation (radians, applied X then Y then Z), used by the editor and existing code.
    public Vector3 Rotation
    {
        get => QuaternionToEuler(Orientation);
        set => Orientation = EulerToQuaternion(value);
    }

    public Vector3 Scale {get; set;} = Vector3.One;

    public String Name {get; set;} = "Game Object";
    public bool IsActive {get; set;} = true;

    public GameObject(){}

    public Matrix4 GetModelMatrix()
    {
        return Matrix4.CreateScale(Scale)
            * Matrix4.CreateFromQuaternion(Orientation)
            * Matrix4.CreateTranslation(Position);
    }

    // World-space vector from the origin to the centre of the mesh bounds, ignoring translation.
    // Physics treats the bounds centre as the centre of mass, so Position = centre - this offset.
    public Vector3 GetCenterOffset()
    {
        Vector3 localCenter = (Mesh.minBounds + Mesh.maxBounds) * 0.5f;
        Matrix4 rotationAndScale = Matrix4.CreateScale(Scale)
            * Matrix4.CreateFromQuaternion(Orientation);

        return (new Vector4(localCenter, 1f) * rotationAndScale).Xyz;
    }

    // Matches the old Rx * Ry * Rz composition: rotate about X first, then Y, then Z.
    private static Quaternion EulerToQuaternion(Vector3 euler)
    {
        Quaternion qx = Quaternion.FromAxisAngle(Vector3.UnitX, euler.X);
        Quaternion qy = Quaternion.FromAxisAngle(Vector3.UnitY, euler.Y);
        Quaternion qz = Quaternion.FromAxisAngle(Vector3.UnitZ, euler.Z);

        return qz * qy * qx;
    }

    // Inverse of EulerToQuaternion, read from the rotation matrix elements.
    private static Vector3 QuaternionToEuler(Quaternion q)
    {
        Matrix4 m = Matrix4.CreateFromQuaternion(q);

        float y = MathF.Asin(Math.Clamp(-m.M13, -1f, 1f));
        float x = MathF.Atan2(m.M23, m.M33);
        float z = MathF.Atan2(m.M12, m.M11);

        return new Vector3(x, y, z);
    }
}
