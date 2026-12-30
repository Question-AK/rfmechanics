using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace rfmechanics;

internal sealed class GoblinFlySprites
{
    private readonly ICoreClientAPI capi;

    private readonly MeshRef mesh;

    private readonly Matrixf matrix = new Matrixf();

    private IShaderProgram? shader;

    private int texture = -1;

    private bool disposed;

    internal GoblinFlySprites(ICoreClientAPI api)
    {
        capi = api;
        MeshData meshData = new MeshData();
        meshData.SetXyz(new float[24]
        {
            -1f, -1f, 0f, 1f, -1f, 0f, 1f, 1f, 0f, -1f,
            1f, 0f, 0f, -1f, 1f, 0f, -1f, -1f, 0f, 1f,
            -1f, 0f, 1f, 1f
        });
        meshData.SetUv(new float[16]
        {
            0f, 0f, 1f, 0f, 1f, 1f, 0f, 1f, 0f, 0f,
            1f, 0f, 1f, 1f, 0f, 1f
        });
        meshData.SetVerticesCount(8);
        meshData.SetIndices(new int[12]
        {
            0, 1, 2, 0, 2, 3, 4, 5, 6, 4,
            6, 7
        });
        meshData.SetIndicesCount(12);
        mesh = api.Render.UploadMesh(meshData);
        capi.Event.ReloadShader += LoadShader;
        LoadShader();
    }

    private bool LoadShader()
    {
        shader?.Dispose();
        shader = capi.Shader.NewShaderProgram();
        shader.VertexShader = capi.Shader.NewShader(EnumShaderType.VertexShader);
        shader.FragmentShader = capi.Shader.NewShader(EnumShaderType.FragmentShader);
        shader.AssetDomain = "rfmechanics";
        capi.Shader.RegisterFileShaderProgram("rfspitflies", shader);
        return shader.Compile();
    }

    internal void Draw(List<GoblinSpriteFly> flies, Vec3d origin, Vec3d camera)
    {
        if (disposed || flies.Count == 0 || shader == null)
        {
            return;
        }
        texture = ((texture < 0) ? capi.Render.GetOrLoadTexture(new AssetLocation("rfmechanics", "entity/rotflies/fly.png")) : texture);
        flies.Sort((GoblinSpriteFly a, GoblinSpriteFly b) => b.Position.SquareDistanceTo(camera).CompareTo(a.Position.SquareDistanceTo(camera)));
        IRenderAPI render = capi.Render;
        IShaderProgram currentActiveShader = render.CurrentActiveShader;
        currentActiveShader?.Stop();
        render.GLEnableDepthTest();
        render.GLDepthMask(on: false);
        render.GlToggleBlend(blend: true);
        try
        {
            shader.Use();
            shader.UniformMatrix("projectionMatrix", render.CurrentProjectionMatrix);
            shader.BindTexture2D("tex2d", texture, 0);
            shader.Uniform("rgbaTint", new Vec4f(1f, 1f, 1f, 1f));
            foreach (GoblinSpriteFly fly in flies)
            {
                Vec3d vec3d = fly.Position - origin;
                matrix.Identity().Translate((float)vec3d.X, (float)vec3d.Y, (float)vec3d.Z);
                matrix.ReverseMul(render.CameraMatrixOriginf);
                matrix.Values[0] = (matrix.Values[5] = (matrix.Values[10] = 1f));
                matrix.Values[1] = (matrix.Values[2] = (matrix.Values[4] = 0f));
                matrix.Values[6] = (matrix.Values[8] = (matrix.Values[9] = 0f));
                float num = (float)fly.Size / 2f;
                matrix.Scale(num, num, num);
                shader.Uniform("opacity", fly.Alpha);
                shader.UniformMatrix("modelViewMatrix", matrix.Values);
                render.RenderMesh(mesh);
            }
        }
        finally
        {
            shader.Stop();
            render.GLDepthMask(on: true);
            render.GlToggleBlend(blend: false);
            currentActiveShader?.Use();
        }
    }

    internal void Dispose()
    {
        if (!disposed)
        {
            disposed = true;
            capi.Event.ReloadShader -= LoadShader;
            mesh.Dispose();
            shader?.Dispose();
        }
    }
}
