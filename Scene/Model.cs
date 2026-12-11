public static class Model
{
    public static void CreatePlane(out float[] vertices, out uint[] indices)
    {
        vertices = new float[]
        {
            // Position              UV               Normal
            -0.5f, 0f, -0.5f,      0f, 0f,          0f, 1f, 0f,         0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,
             0.5f, 0f, -0.5f,      1f, 0f,          0f, 1f, 0f,         0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,
             0.5f, 0f,  0.5f,      1f, 1f,          0f, 1f, 0f,         0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,
            -0.5f, 0f,  0.5f,      0f, 1f,          0f, 1f, 0f,         0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f
        };

        indices = new uint[]
        {
            0, 2, 1,
            0, 3, 2
        };
    }

    public static void CreateCube(out float[] vertices, out uint[] indices)
    {
        vertices = new float[]
        {
            // FRONT: POSITION            UV              NORMAL                JointIDs             Weights
            -0.5f, -0.5f,  0.5f,         0f, 0f,         0f, 0f, 1f,        0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,    // 0
             0.5f, -0.5f,  0.5f,         1f, 0f,         0f, 0f, 1f,        0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,    // 1
             0.5f,  0.5f,  0.5f,         1f, 1f,         0f, 0f, 1f,        0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,    // 2
            -0.5f,  0.5f,  0.5f,         0f, 1f,         0f, 0f, 1f,        0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,    // 3

            // BACK
             0.5f, -0.5f, -0.5f,         0f, 0f,         0f, 0f, -1f,        0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,    // 4
            -0.5f, -0.5f, -0.5f,         1f, 0f,         0f, 0f, -1f,        0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,    // 5
            -0.5f,  0.5f, -0.5f,         1f, 1f,         0f, 0f, -1f,        0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,    // 6
             0.5f,  0.5f, -0.5f,         0f, 1f,         0f, 0f, -1f,        0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,    // 7

            // LEFT
            -0.5f, -0.5f, -0.5f,         0f, 0f,         -1f, 0f, 0f,        0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,    // 8
            -0.5f, -0.5f,  0.5f,         1f, 0f,         -1f, 0f, 0f,        0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,    // 9
            -0.5f,  0.5f,  0.5f,         1f, 1f,         -1f, 0f, 0f,        0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,    // 10
            -0.5f,  0.5f, -0.5f,         0f, 1f,         -1f, 0f, 0f,        0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,    // 11

            // RIGHT
            0.5f, -0.5f,  0.5f,          0f, 0f,         1f, 0f, 0f,         0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,    // 12
            0.5f, -0.5f, -0.5f,          1f, 0f,         1f, 0f, 0f,         0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,    // 13
            0.5f,  0.5f, -0.5f,          1f, 1f,         1f, 0f, 0f,         0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,    // 14
            0.5f,  0.5f,  0.5f,          0f, 1f,         1f, 0f, 0f,         0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,    // 15

            // TOP
            -0.5f,  0.5f,  0.5f,         0f, 0f,         0f, 1f, 0f,         0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,    // 16
             0.5f,  0.5f,  0.5f,         1f, 0f,         0f, 1f, 0f,         0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,    // 17
             0.5f,  0.5f, -0.5f,         1f, 1f,         0f, 1f, 0f,         0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,    // 18
            -0.5f,  0.5f, -0.5f,         0f, 1f,         0f, 1f, 0f,         0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,    // 19

            // BOTTOM
            -0.5f, -0.5f, -0.5f,         0f, 0f,         0f, -1f, 0f,        0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,    // 20
             0.5f, -0.5f, -0.5f,         1f, 0f,         0f, -1f, 0f,        0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,    // 21
             0.5f, -0.5f,  0.5f,         1f, 1f,         0f, -1f, 0f,        0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f,    // 22
            -0.5f, -0.5f,  0.5f,         0f, 1f,         0f, -1f, 0f,        0f, 0f, 0f, 0f,      0f, 0f, 0f, 0f    // 23
        };

        indices = new uint[]
        {
            0,  1,  2,   2,  3,  0, // Vorderseite
            4,  5,  6,   6,  7,  4, // Rückseite
            8,  9, 10,  10, 11,  8, // Links
            12, 13, 14,  14, 15, 12, // Rechts
            16, 17, 18,  18, 19, 16, // Oben
            20, 21, 22,  22, 23, 20  // Unten
        };
    }

    public static void CreateSphere(int segments, out float[] vertices, out uint[] indices)
    {
        var vertexList = new List<float>();
        var indexList = new List<uint>();

        for (int y = 0; y <= segments; y++)
        {
            float v = (float)y / segments;
            float pitch = v * MathF.PI;

            for (int x = 0; x <= segments; x++)
            {
                float u = (float)x / segments;
                float yaw = u * MathF.Tau;

                float px = MathF.Sin(pitch) * MathF.Cos(yaw);
                float py = MathF.Cos(pitch);
                float pz = MathF.Sin(pitch) * MathF.Sin(yaw);

                // Position: 3 floats
                vertexList.Add(px);
                vertexList.Add(py);
                vertexList.Add(pz);

                // UV: 2 floats
                vertexList.Add(u);
                vertexList.Add(v);

                // Normale: 3 floats
                vertexList.Add(px);
                vertexList.Add(py);
                vertexList.Add(pz);

                // JointIDs: 4 floats
                vertexList.Add(0f);
                vertexList.Add(0f);
                vertexList.Add(0f);
                vertexList.Add(0f);

                // Weights: 4 floats
                vertexList.Add(0f);
                vertexList.Add(0f);
                vertexList.Add(0f);
                vertexList.Add(0f);
            }
        }

        for (int y = 0; y < segments; y++)
        {
            for (int x = 0; x < segments; x++)
            {
                uint topLeft = (uint)(y * (segments + 1) + x);
                uint bottomLeft = topLeft + (uint)(segments + 1);

                indexList.Add(topLeft);
                indexList.Add(bottomLeft);
                indexList.Add(topLeft + 1);

                indexList.Add(topLeft + 1);
                indexList.Add(bottomLeft);
                indexList.Add(bottomLeft + 1);
            }
        }

        vertices = vertexList.ToArray();
        indices = indexList.ToArray();
    }
}