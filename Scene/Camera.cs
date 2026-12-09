using OpenTK.Mathematics;

public class Camera
{
    public Vector3 Position { get; private set; }

    public float Speed { get; set; } = 2.5f;
    public float Sensitivity { get; set; } = 0.1f;
    public float FieldOfView { get; private set; } = 45f;

    public float Yaw { get; private set; } = -90f;
    public float Pitch { get; private set; } = 0f;

    public Vector3 Front { get; private set; } = Vector3.UnitZ;
    public Vector3 Up { get; private set; } = Vector3.UnitY;
    public Vector3 Right { get; private set; } = Vector3.UnitX;

    public Vector2 LastMousePos { get; set; }

    public Movement movement { get; }= new();
    public Camera(Vector3 position, float speed, float sensitivity, float fieldOfView)
    {
        Position = position;
        Speed = speed;
        Sensitivity = sensitivity;
        FieldOfView = fieldOfView;
        UpdateCameraVectors();
    }

    public Matrix4 GetViewMatrix()
    {
        return Matrix4.LookAt(Position, Position + Front, Up);
    }


    public Matrix4 GetProjectionMatrix(float aspectRatio, float nearPlane = 0.1f, float farPlane = 100f)
    {
        aspectRatio = MathF.Max(aspectRatio, 0.0001f);
        return Matrix4.CreatePerspectiveFieldOfView(
            MathHelper.DegreesToRadians(FieldOfView),
            aspectRatio,
            nearPlane,
            farPlane);
    }

    public void Move(
        bool forward,
        bool backward,
        bool left,
        bool right,
        bool up,
        bool down,
        float deltaTime)
    {
        deltaTime = MathF.Min(deltaTime, 0.1f);

        Vector3 direction = Vector3.Zero;

        if (forward)  direction += Front;
        if (backward) direction -= Front;
        if (left)     direction -= Right;
        if (right)    direction += Right;
        if (up)       direction += Vector3.UnitY;
        if (down)     direction -= Vector3.UnitY;

        bool isMoving = direction.LengthSquared > 0f;

        float speed = movement.UpdateSpeed(isMoving, deltaTime);

        if (isMoving)
        {
            direction = Vector3.Normalize(direction);
            Position += direction * speed * deltaTime;
        }
    }

    public void Look(float deltaX, float deltaY)
    {
        Yaw = (Yaw + deltaX * Sensitivity) % 360f;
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

    public class Movement
    {
        public float currentSpeed { get; private set; } = 0f;

        private const float maxSpeed = 12f;
        private const float maxAcceleration = 24f;
        private const float deceleration = 8f;

        public float UpdateSpeed(bool isMoving, float deltaTime)
        {
            if (isMoving)
            {
                float acceleration =
                    maxAcceleration * (1f - currentSpeed / maxSpeed);

                currentSpeed += acceleration * deltaTime;
                currentSpeed = Math.Min(currentSpeed, maxSpeed);
            }
            else
            {
                currentSpeed = Math.Max(
                    currentSpeed - deceleration * deltaTime, 0f);
            }

            return currentSpeed;
        }
    }
}