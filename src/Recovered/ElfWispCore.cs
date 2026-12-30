using System;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace rfmechanics;

internal sealed class ElfWispCore : IDisposable
{
    private readonly ICoreClientAPI api;

    private readonly float[] modelView = new float[16];

    private readonly Vec4f color = new Vec4f();

    private IShaderProgram? shader;

    private MeshRef? meshRef;

    private bool shaderFailed;

    private string? meshFailure;

    internal string? Failure
    {
        get
        {
            if (!shaderFailed)
            {
                return meshFailure;
            }
            return "shader rfwispcore did not compile";
        }
    }

    internal bool Available => Failure == null;

    internal ElfWispCore(ICoreClientAPI api)
    {
        this.api = api;
        api.Event.ReloadShader += LoadShader;
        LoadShader();
    }

    private bool LoadShader()
    {
        shader?.Dispose();
        shader = api.Shader.NewShaderProgram();
        shader.VertexShader = api.Shader.NewShader(EnumShaderType.VertexShader);
        shader.FragmentShader = api.Shader.NewShader(EnumShaderType.FragmentShader);
        shader.AssetDomain = "rfmechanics";
        api.Shader.RegisterFileShaderProgram("rfwispcore", shader);
        shaderFailed = !shader.Compile();
        if (shaderFailed)
        {
            Report();
        }
        return !shaderFailed;
    }

    private void Report()
    {
        api.Logger.Warning("[rfmechanics] Elf wisp core unavailable, drawing a bright quad instead: {0}", Failure);
    }

    internal void Draw(float[] projection, float[] view, double px, double py, double pz, double size, double spin, int r, int g, int b, double alpha, double edge)
    {
        if (!Available || shader == null)
        {
            return;
        }
        try
        {
            if (meshRef == null)
            {
                meshRef = api.Render.UploadMesh(Build()) ?? throw new InvalidOperationException("mesh upload returned null");
            }
            float num = (float)size;
            Mat4f.Translate(modelView, view, (float)px, (float)py, (float)pz);
            Mat4f.RotateY(modelView, modelView, (float)spin);
            Mat4f.RotateX(modelView, modelView, (float)(spin * 0.6));
            Mat4f.Scale(modelView, modelView, num, num, num);
            color.Set((float)r / 255f, (float)g / 255f, (float)b / 255f, (float)Math.Clamp(alpha, 0.0, 1.0));
            shader.Use();
            shader.UniformMatrix("projectionMatrix", projection);
            shader.UniformMatrix("modelViewMatrix", modelView);
            shader.Uniform("coreColor", color);
            shader.Uniform("coreEdge", (float)edge);
            api.Render.RenderMesh(meshRef);
            shader.Stop();
        }
        catch (Exception ex)
        {
            shader.Stop();
            meshFailure = ex.Message;
            Report();
        }
    }

    private static MeshData Build()
    {
        MeshData meshData = new MeshData(72, 108, withNormals: false, withUv: true, withRgba: true, withFlags: false);
        AddCube(meshData, 1f, 0f, 0f, 0f);
        AddCube(meshData, 0.85f, 0.79f, 0.52f, 0f);
        AddCube(meshData, 0.7f, 0.3f, 0.95f, 0.6f);
        return meshData;
    }

    private static void AddCube(MeshData mesh, float half, float rx, float ry, float rz)
    {
        float[] array = new float[3];
        for (int i = 0; i < 3; i++)
        {
            for (int j = -1; j <= 1; j += 2)
            {
                int verticesCount = mesh.VerticesCount;
                for (int k = 0; k < 4; k++)
                {
                    float num = ((k == 1 || k == 2) ? 1 : 0);
                    float num2 = ((k >= 2) ? 1 : 0);
                    array[i] = (float)j * half;
                    array[(i + 1) % 3] = (num * 2f - 1f) * half;
                    array[(i + 2) % 3] = (num2 * 2f - 1f) * half;
                    Rotate(array, rx, ry, rz, out var x, out var y, out var z);
                    mesh.AddVertex(x, y, z, num, num2, -1);
                }
                mesh.AddIndex(verticesCount);
                mesh.AddIndex(verticesCount + 1);
                mesh.AddIndex(verticesCount + 2);
                mesh.AddIndex(verticesCount);
                mesh.AddIndex(verticesCount + 2);
                mesh.AddIndex(verticesCount + 3);
            }
        }
    }

    private static void Rotate(float[] p, float rx, float ry, float rz, out float x, out float y, out float z)
    {
        float num = MathF.Cos(rx);
        float num2 = MathF.Sin(rx);
        float num3 = MathF.Cos(ry);
        float num4 = MathF.Sin(ry);
        float num5 = MathF.Cos(rz);
        float num6 = MathF.Sin(rz);
        float num7 = p[1] * num - p[2] * num2;
        float num8 = p[1] * num2 + p[2] * num;
        float num9 = p[0] * num3 + num8 * num4;
        z = (0f - p[0]) * num4 + num8 * num3;
        x = num9 * num5 - num7 * num6;
        y = num9 * num6 + num7 * num5;
    }

    public void Dispose()
    {
        api.Event.ReloadShader -= LoadShader;
        meshRef?.Dispose();
        shader?.Dispose();
    }
}
