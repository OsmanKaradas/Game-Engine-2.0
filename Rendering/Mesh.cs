using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using SharpGLTF.Schema2;

namespace Rendering
{
    public class Mesh
    {
        const int stride = 16; // POSITION (3), UV(2), NORMAL(2), JointIDs(4), Weights(4)
        private readonly VAO vao;
        private readonly VBO vbo;
        private readonly EBO ebo;
        public Vertex[] vertices;
        private uint[] indices;
        public Vector3 minBounds { get; set; } = new(float.MaxValue);
        public Vector3 maxBounds { get; set; } = new(float.MinValue);

        public Vector3 size;

        public Mesh(float[] vertices, uint[] indices)
        {
            this.vao = vao;
            this.vbo = vbo;
            this.ebo = ebo;

            this.indices = indices;

            // float[] to Vertex[]
            if (vertices.Length % stride != 0)
                throw new ArgumentException("Invalid vertex data!");

            this.vertices = new Vertex[vertices.Length / stride];

            int n = 0;
            for(int i = 0; i < this.vertices.Length; i++)
            {
                Vector3 position = new(vertices[n], vertices[n + 1], vertices[n + 2]);
                Vector2 uv = new(vertices[n + 3], vertices[n + 4]);
                Vector3 normal = new(vertices[n + 5], vertices[n + 6], vertices[n + 7]);

                this.vertices[i] = new Vertex(position, uv, normal);

                minBounds = Vector3.ComponentMin(minBounds, position);
                maxBounds = Vector3.ComponentMax(maxBounds, position);

                n += stride;
            }

            size = maxBounds - minBounds;

            CreateBuffers(vertices, indices, out vao, out vbo, out ebo);
        }

        public Mesh(SharpGLTF.Schema2.Mesh mesh)
        {
            LoadGltfModel(mesh, out indices, out Vector3[] positions, out Vector2[] uvs, out Vector3[] normals, out Vector4i[] jointIDs, out Vector4[] weights);

            vertices = new Vertex[positions.Length];
            for(int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = new(positions[i], uvs[i], normals[i], jointIDs[i], weights[i]);
            }

            float[] tempVertices = new float[vertices.Length * stride];
            int n = 0;
            for(int i = 0; i < vertices.Length; i++)
            {
                tempVertices[n] = vertices[i].Position.X;
                tempVertices[n + 1] = vertices[i].Position.Y;
                tempVertices[n + 2] = vertices[i].Position.Z;

                tempVertices[n + 3] = vertices[i].UV.X;
                tempVertices[n + 4] = vertices[i].UV.Y;

                tempVertices[n + 5] = vertices[i].Normal.X;
                tempVertices[n + 6] = vertices[i].Normal.Y;
                tempVertices[n + 7] = vertices[i].Normal.Z;

                tempVertices[n + 8] = vertices[i].JointIDs.X;
                tempVertices[n + 9] = vertices[i].JointIDs.Y;
                tempVertices[n + 10] = vertices[i].JointIDs.Z;
                tempVertices[n + 11] = vertices[i].JointIDs.W;

                tempVertices[n + 12] = vertices[i].Weights.X;
                tempVertices[n + 13] = vertices[i].Weights.Y;
                tempVertices[n + 14] = vertices[i].Weights.Z;
                tempVertices[n + 15] = vertices[i].Weights.W;

                n += stride;
            }

            size = maxBounds - minBounds;

            CreateBuffers(tempVertices, indices, out vao, out vbo, out ebo);
        }

        public void Draw()
        {
            vao.Bind();

            GL.DrawElements(
                OpenTK.Graphics.OpenGL4.PrimitiveType.Triangles,
                indices.Length,
                DrawElementsType.UnsignedInt,
                0);
        }

        public void Delete()
        {
            vao?.Delete();
            vbo?.Delete();
            ebo?.Delete();
        }

        private void LoadGltfModel(SharpGLTF.Schema2.Mesh mesh, out uint[] Indices, out Vector3[] Positions, out Vector2[] UVs, out Vector3[] Normals, out Vector4i[] JointIDs, out Vector4[] Weights)
        {
            // Load the model
            var positions = new List<Vector3>();
            var indices = new List<uint>();
            var uvs = new List<Vector2>();
            var normals = new List<Vector3>();
            var jointIDs = new List<Vector4i>();
            var weights = new List<Vector4>();

            foreach (var prim in mesh.Primitives)
            {
                if (prim.DrawPrimitiveType != SharpGLTF.Schema2.PrimitiveType.TRIANGLES)
                    throw new NotSupportedException($"Mesh '{mesh.Name}' has a non-triangle primitive ({prim.DrawPrimitiveType}).");

                var positionAccessor = prim.GetVertexAccessor("POSITION");
                var uvAccesor = prim.GetVertexAccessor("TEXCOORD_0");
                var normalAccesor = prim.GetVertexAccessor("NORMAL");
                var boneAccesor = prim.GetVertexAccessor("JOINTS_0");
                var weightsAcessor = prim.GetVertexAccessor("WEIGHTS_0");

                uint baseVertex = (uint)positions.Count;

                // Extract vertices & Set Bounds
                foreach (var pos in positionAccessor.AsVector3Array())
                {
                    minBounds = Vector3.ComponentMin(minBounds, new Vector3(pos.X, pos.Y, pos.Z));
                    maxBounds = Vector3.ComponentMax(maxBounds, new Vector3(pos.X, pos.Y, pos.Z));

                    positions.Add(new(pos.X, pos.Y, pos.Z));
                }


                // Extract indices
                foreach (var idx in prim.GetIndices())
                    indices.Add(baseVertex + idx);

                // Extract UVs
                if (uvAccesor != null)
                {
                    foreach (var uv in uvAccesor.AsVector2Array())
                    {
                        uvs.Add(new Vector2(uv.X, uv.Y));
                    }
                }

                //Extract Normals
                if (normalAccesor != null)
                {
                    foreach (var norm in normalAccesor.AsVector3Array())
                    {
                        normals.Add(new Vector3(norm.X, norm.Y, norm.Z));
                    }
                }

                for (int i = 0; i < indices.Count; i++)
                {
                    if (indices[i] >= positions.Count)
                        throw new InvalidDataException($"Index out of range in model '{mesh.Name}': index {indices[i]} >= vertex count {positions.Count}");
                }

                if (boneAccesor != null && weightsAcessor != null)
                {
                    var jointsArray = boneAccesor.AsVector4Array();
                    var weightsArray = weightsAcessor.AsVector4Array();

                    for (int i = 0; i < jointsArray.Count; i++)
                    {
                        var j = jointsArray[i];
                        var w = weightsArray[i];

                        jointIDs.Add(new Vector4i((int)j.X, (int)j.Y, (int)j.Z, (int)j.W));
                        weights.Add(new Vector4(w.X, w.Y, w.Z, w.W));
                    }
                }

                while (uvs.Count < positions.Count) uvs.Add(Vector2.Zero);

                // if normals missing or wrong size
                if (normals.Count != positions.Count)
                {
                    normals = CalculateSmoothNormals(positions, indices);
                }

                while(jointIDs.Count < positions.Count) jointIDs.Add(Vector4i.Zero);

                while(weights.Count < positions.Count) weights.Add(Vector4.Zero);
            }

            Indices = indices.ToArray();
            Positions = positions.ToArray();
            UVs = uvs.ToArray();
            Normals = normals.ToArray();
            JointIDs = jointIDs.ToArray();
            Weights = weights.ToArray();

            size = maxBounds - minBounds;
        }

        private static List<Vector3> CalculateSmoothNormals(List<Vector3> positions, List<uint> indices)
        {
            List<Vector3> normals = new List<Vector3>(new Vector3[positions.Count]);

            for (int i = 0; i < indices.Count; i += 3)
            {
                Vector3 v1 = positions[(int)indices[i]];
                Vector3 v2 = positions[(int)indices[i + 1]];
                Vector3 v3 = positions[(int)indices[i + 2]];

                Vector3 u = v2 - v1;
                Vector3 v = v3 - v1;

                Vector3 normal = Vector3.Cross(u, v);

                normals[(int)indices[i]] += normal;
                normals[(int)indices[i + 1]] += normal;
                normals[(int)indices[i + 2]] += normal;
            }

            for (int i = 0; i < normals.Count; i++)
            {
                normals[i] = normals[i].LengthSquared > 1e-8f ? Vector3.Normalize(normals[i]) : Vector3.UnitY;
            }

            return normals;
        }

        private static void CreateBuffers(float[] vertices, uint[] indices, out VAO vao, out VBO vbo, out EBO ebo)
        {
            vao = new VAO();
            vao.Bind();

            vbo = new VBO(vertices);
            vbo.Bind();

            ebo = new EBO(indices);
            ebo.Bind();

            int strideSize = stride * sizeof(float);

            // Position: attribute 0
            GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, strideSize, 0);
            GL.EnableVertexAttribArray(0);

            // UV: attribute 1
            GL.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, strideSize, 3 * sizeof(float));
            GL.EnableVertexAttribArray(1);

            // Normal: attribute 2
            GL.VertexAttribPointer(2, 3, VertexAttribPointerType.Float, false, strideSize, 5 * sizeof(float));
            GL.EnableVertexAttribArray(2);

            // JointIDs: attribute 3
            GL.VertexAttribPointer(3, 4, VertexAttribPointerType.Float, false, strideSize, 8 * sizeof(float));
            GL.EnableVertexAttribArray(3);

            // Weights: attribute 4
            GL.VertexAttribPointer(4, 4, VertexAttribPointerType.Float, false, strideSize, 12 * sizeof(float));
            GL.EnableVertexAttribArray(4);

            VAO.Unbind();
            VBO.Unbind();
        }

        public void UpdateSkinnedBounds(Matrix4[] jointMatrices)
        {
            Vector3 min = new(float.MaxValue);
            Vector3 max = new(float.MinValue);

            foreach (Vertex v in vertices)
            {
                Vector3 p = SkinPosition(v, jointMatrices);
                min = Vector3.ComponentMin(min, p);
                max = Vector3.ComponentMax(max, p);
            }

            minBounds = min;
            maxBounds = max;
            size = max - min;
        }

        private static Vector3 SkinPosition(Vertex v, Matrix4[] joints)
        {
            Vector4 p = new(v.Position, 1f);
            Vector4 skinned = Vector4.Zero;
            float validWeight = 0f;

            AddJoint(ref skinned, ref validWeight, p, v.JointIDs.X, v.Weights.X, joints);
            AddJoint(ref skinned, ref validWeight, p, v.JointIDs.Y, v.Weights.Y, joints);
            AddJoint(ref skinned, ref validWeight, p, v.JointIDs.Z, v.Weights.Z, joints);
            AddJoint(ref skinned, ref validWeight, p, v.JointIDs.W, v.Weights.W, joints);

            if (validWeight <= 0.0001f)
                return v.Position;

            return (skinned / validWeight).Xyz;
        }

        private static void AddJoint(ref Vector4 skinned, ref float validWeight,
                                    Vector4 p, int jointID, float weight, Matrix4[] joints)
        {
            if (weight <= 0f || jointID < 0 || jointID >= joints.Length)
                return;

            // Row-vector convention, as in the rest of the engine.
            skinned += (p * joints[jointID]) * weight;
            validWeight += weight;
        }

        public Vector3 GetCenterOfMass()
        {
            Vector3 weightedCentroid = Vector3.Zero;
            float totalVolume = 0f;

            for(int i = 0; i < indices.Count(); i += 3)
            {
                Vector3 a = vertices[indices[i]].Position;
                Vector3 b = vertices[indices[i + 1]].Position;
                Vector3 c = vertices[indices[i + 2]].Position;

                float volume = Vector3.Dot(a, Vector3.Cross(b, c)) / 6f;
                Vector3 centroid = (a + b + c) / 4f;

                weightedCentroid += volume * centroid;
                totalVolume += volume;
            }

            if (MathF.Abs(totalVolume) < 1e-6f)
                return Vector3.Zero;

            return weightedCentroid / totalVolume;
        }
    }
}