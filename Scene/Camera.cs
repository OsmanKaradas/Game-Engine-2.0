using OpenTK.Mathematics;

public class Camera
{
    public Vector3 Position { get; private set; }

    public float Speed { get; set; } = 2.5f;
    public float Sensitivity { get; set; } = 0.1f;
    public float FieldOfView { get; private set; } = 45f;

    public float Yaw { get; private set; } = -90f;
    public float Pitch { get; private set; } = 0f;

    public Vector3 Front { get; private set; } = -Vector3.UnitZ;
    public Vector3 Up { get; private set; } = Vector3.UnitY;
    public Vector3 Right { get; private set; } = Vector3.UnitX;

    public Vector2 LastMousePos { get; set; }

    public Camera(Vector3 position, float speed, float sensitivity, float fieldOfView)
    {
        Position = position;
        Speed = speed;
        Sensitivity = sensitivity;
        FieldOfView = fieldOfView;
    }

    public Matrix4 GetViewMatrix()
    {
        return Matrix4.LookAt(Position, Position + Front, Up);
    }


    public Matrix4 GetProjectionMatrix(float aspectRatio, float nearPlane = 0.1f, float farPlane = 100f)
    {
        return Matrix4.CreatePerspectiveFieldOfView(
            MathHelper.DegreesToRadians(FieldOfView),
            aspectRatio,
            nearPlane,
            farPlane);
    }

    public void Move(bool forward, bool backward, bool left, bool right, bool up, bool down, float deltaTime)
    {
        float velocity = Speed * deltaTime;

        if (forward)  Position += Front * velocity;
        if (backward) Position -= Front * velocity;
        if (left)     Position -= Right * velocity;
        if (right)    Position += Right * velocity;
        if (up)       Position += Vector3.UnitY * velocity;
        if (down)     Position -= Vector3.UnitY * velocity;
    }

    public void Look(float deltaX, float deltaY)
    {
        Yaw += deltaX * Sensitivity;
        Pitch -= deltaY * Sensitivity;
        Pitch = MathHelper.Clamp(Pitch, -89f, 89f);

        UpdateCameraVectors();
    }

    private void UpdateCameraVectors()
    {
        float yawRadians = MathHelper.DegreesToRadians(Yaw);
        float pitchRadians = MathHelper.DegreesToRadians(Pitch);

        Front = new Vector3(
            MathF.Cos(yawRadians) * MathF.Cos(pitchRadians),
            MathF.Sin(pitchRadians),
            MathF.Sin(yawRadians) * MathF.Cos(pitchRadians));

        Front = Vector3.Normalize(Front);
        Right = Vector3.Normalize(Vector3.Cross(Front, Vector3.UnitY));
        Up = Vector3.Normalize(Vector3.Cross(Right, Front));
    }
}