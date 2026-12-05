using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using SharpGLTF.Schema2;

namespace Rendering
{
    public class Mesh
    {
        const int stride = 8; // POSITION (3), UV(2), NORMAL(2)
        private readonly VAO vao;
        private readonly VBO vbo;
        private readonly EBO ebo;
        public Vertex[] vertices;
        private uint[] indices;
        public Vector3 minBounds;
        public Vector3 maxBounds;

        public Mesh(float[] vertices, uint[] indices)
        {

            this.indices = indices;
            // float[] to Vertex[]
            if (vertices.Length % stride != 0)
                throw new ArgumentException("Invalid vertex data!");

            this.vertices = new Vertex[vertices.Length / stride];
            Vector3 pos; Vector2 uv; Vector3 normal;
            int n = 0;
            for(int i = 0; i < this.vertices.Length; i++)
            {
                pos.X = vertices[n];
                pos.Y = vertices[n + 1];
                pos.Z = vertices[n + 2];

                uv.X = vertices[n + 3];
                uv.Y = vertices[n + 4];

                normal.X = vertices[n + 5];
                normal.Y = vertices[n + 6];
                normal.Z = vertices[n + 7];

                this.vertices[i] = new Vertex(pos, uv, normal);

                n += stride;
            }

            CreateBuffers(vertices, indices, out vao, out vbo, out ebo);
        }

        public Mesh(SharpGLTF.Schema2.Mesh mesh)
        {
            LoadGltfModel(mesh, out indices, out Vector3[] positions, out Vector2[] uvs, out Vector3[] normals);
            vertices = new Vertex[positions.Length];
            for(int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = new(positions[i], uvs[i], normals[i]);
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

                n += stride;
            }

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
            vao.Delete();
            vbo.Delete();
            ebo.Delete();
        }

        private void LoadGltfModel(SharpGLTF.Schema2.Mesh mesh, out uint[] Indices, out Vector3[] Positions, out Vector2[] UVs, out Vector3[] Normals)
        {
            // Load the model
            var positions = new List<Vector3>();
            var indices = new List<uint>();
            var uvs = new List<Vector2>();
            var normals = new List<Vector3>();

            foreach (var prim in mesh.Primitives)
            {
                var positionAccessor = prim.GetVertexAccessor("POSITION");
                var uvAccesor = prim.GetVertexAccessor("TEXCOORD_0");
                var normalAccesor = prim.GetVertexAccessor("NORMAL");

                // Extract vertices
                foreach (var pos in positionAccessor.AsVector3Array())
                {
                    positions.Add(new(pos.X, pos.Y, pos.Z));
                }


                // Extract indices
                foreach (var idx in prim.GetIndices())
                {
                    indices.Add(idx);
                }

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
            }

            while (uvs.Count < positions.Count) uvs.Add(Vector2.Zero);

            // if normals missing or wrong size
            if (normals.Count != positions.Count)
            {
                normals = CalculateSmoothNormals(positions, indices);
            }

            Indices = indices.ToArray();
            Positions = positions.ToArray();
            UVs = uvs.ToArray();
            Normals = normals.ToArray();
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

            // Position: attribute 0, offset 0
            GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, strideSize, 0);
            GL.EnableVertexAttribArray(0);

            // UV: attribute 1, offset 3 floats
            GL.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, strideSize, 3 * sizeof(float));
            GL.EnableVertexAttribArray(1);

            // Normal: attribute 2, offset 5 floats
            GL.VertexAttribPointer(2, 3, VertexAttribPointerType.Float, false, strideSize, 5 * sizeof(float));
            GL.EnableVertexAttribArray(2);

            VAO.Unbind();
            VBO.Unbind();
        }
    }
}