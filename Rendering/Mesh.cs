using OpenTK.Graphics.OpenGL4;

namespace Rendering
{
    public class Mesh
    {
        private readonly VAO vao;
        private readonly VBO vbo;
        private readonly EBO ebo;
        private readonly int indexCount;

        public Mesh(float[] vertices, uint[] indices)
        {
            indexCount = indices.Length;

            vao = new VAO();
            vao.Bind();

            vbo = new VBO(vertices);
            vbo.Bind();

            ebo = new EBO(indices);
            ebo.Bind();

            int stride = 8 * sizeof(float);

            // Position: attribute 0, offset 0
            GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, stride, 0);
            GL.EnableVertexAttribArray(0);

            // UV: attribute 1, offset 3 floats
            GL.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, stride, 3 * sizeof(float));
            GL.EnableVertexAttribArray(1);

            // Normal: attribute 2, offset 5 floats
            GL.VertexAttribPointer(2, 3, VertexAttribPointerType.Float, false, stride, 5 * sizeof(float));
            GL.EnableVertexAttribArray(2);

            VAO.Unbind();
            VBO.Unbind();
        }

        public void Draw()
        {
            vao.Bind();

            GL.DrawElements(
                PrimitiveType.Triangles,
                indexCount,
                DrawElementsType.UnsignedInt,
                0);
        }

        public void Delete()
        {
            vao.Delete();
            vbo.Delete();
            ebo.Delete();
        }
    }
}