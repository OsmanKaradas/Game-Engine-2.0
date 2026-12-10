using SharpGLTF.Schema2;
using OpenTK.Mathematics;
using OpenTK.Graphics.OpenGL4;

public class Armature
{
    Skin skin = null!;
    public Dictionary<string, Joint> joints = new();

    public Armature(Dictionary<string, Joint> joints)
    {
        this.joints = joints;
    }

    public Armature(Skin skin)
    {
        for (int i = 0; i < skin.JointsCount; i++)
        {
            var j = skin.Joints[i];

            var m = skin.InverseBindMatrices[i];
            Matrix4 inverseBindMatrix = new(
                m.M11, m.M12, m.M13, m.M14,
                m.M21, m.M22, m.M23, m.M24,
                m.M31, m.M32, m.M33, m.M34,
                m.M41, m.M42, m.M43, m.M44
            );

            System.Numerics.Matrix4x4 mat = j.LocalMatrix;
            Matrix4 localMatrix = new(
                mat.M11, mat.M12, mat.M13, mat.M14,
                mat.M21, mat.M22, mat.M23, mat.M24,
                mat.M31, mat.M32, mat.M33, mat.M34,
                mat.M41, mat.M42, mat.M43, mat.M44
            );

            var joint = new Joint(
                i,
                j.Name,
                inverseBindMatrix,
                localMatrix,
                new List<Joint>()
            );

            joints.Add(joint.Name, joint);
        }

        for (int i = 0; i < skin.JointsCount; i++)
        {
            var joint = skin.Joints[i];
            if (joint.VisualParent != null && joints.ContainsKey(joint.VisualParent.Name))
            {
                joints[joint.Name].Parent = joints[joint.VisualParent.Name];
            }

            foreach (var child in joint.VisualChildren)
            {
                if (joints.ContainsKey(child.Name))
                    joints[joint.Name].Children.Add(joints[child.Name]);
            }
        }
    }

    private Skin LoadSkin(string filePath)
    {
        try
        {
            var scene = ModelRoot.Load("Models/" + filePath);

            if (scene.LogicalScenes.Count <= 0)
                throw new ArgumentException("No Armature Found!");

            return scene.LogicalSkins[0];
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            return null!;
        }
    }

    public void UploadTransforms(Shader shader)
    {
        Matrix4[] finalMatrices = new Matrix4[joints.Count];

        foreach (var joint in joints.Values)
        {
            finalMatrices[joint.ID] = GetFinalMatrix(joint);
        }

        float[] f = new float[finalMatrices.Length * 16];
        for (int i = 0; i < finalMatrices.Length; i++)
        {
            var m = finalMatrices[i];
            float[] fA = new[]
            {
                m.M11, m.M12, m.M13, m.M14,
                m.M21, m.M22, m.M23, m.M24,
                m.M31, m.M32, m.M33, m.M34,
                m.M41, m.M42, m.M43, m.M44
            };

            int offset = i * 16;
            for (int j = 0; j < 16; j++)
            {
                f[offset + j] = fA[j];
            }
        }

        shader.Use();
        int loc = GL.GetUniformLocation(shader.Handle, "jointTransforms");
        GL.UniformMatrix4(loc, finalMatrices.Length, false, f);

        shader.SetInt("jointCount", joints.Count);
    }

    private Matrix4 GetFinalMatrix(Joint joint)
    {
        Matrix4 global = GetGlobalMatrix(joint);

        joint.FinalMatrix = joint.Offset * global;

        return joint.FinalMatrix;
    }

    private Matrix4 GetGlobalMatrix(Joint joint)
    {
        Matrix4 local = joint.GetLocalMatrix();

        if (joint.Parent != null)
            return local * GetGlobalMatrix(joint.Parent);
        else
            return local;
    }

    public List<Vector3> GetBoneDebugLines()
    {
        var lines = new List<Vector3>();
        foreach (Joint joint in joints.Values)
        {
            Vector3 bonePos = GetGlobalMatrix(joint).ExtractTranslation();

            if (joint.Parent != null)
            {
                Vector3 parentPos = GetGlobalMatrix(joint.Parent).ExtractTranslation();
                lines.Add(parentPos);
                lines.Add(bonePos);
            }
        }
        return lines;
    }

    public void SetBindPose()
    {
        foreach (Joint joint in joints.Values)
        {
            Matrix4 bindMatrix = joint.Offset.Inverted();

            // If the bone has a parent, compute local relative to parent
            if (joint.Parent != null)
            {
                Matrix4 parentBind = joint.Parent.Offset.Inverted();
                Matrix4 localBind = bindMatrix * parentBind.Inverted();

                joint.Position = localBind.ExtractTranslation();
                var rot = localBind.ExtractRotation();
                joint.Rotation = new Quaternion(rot.X, rot.Y, rot.Z, rot.W);
                joint.Scale = localBind.ExtractScale();
            }
            else
            {
                joint.Position = bindMatrix.ExtractTranslation();
                var rot = bindMatrix.ExtractRotation();
                joint.Rotation = new Quaternion(rot.X, rot.Y, rot.Z, rot.W);
                joint.Scale = bindMatrix.ExtractScale();
            }
        }
    }

    // The matrices UploadTransforms sends to the shader, indexed by joint ID.
    public Matrix4[] ComputeFinalMatrices()
    {
        Matrix4[] finalMatrices = new Matrix4[joints.Count];

        foreach (var joint in joints.Values)
            finalMatrices[joint.ID] = GetFinalMatrix(joint);

        return finalMatrices;
    }
}