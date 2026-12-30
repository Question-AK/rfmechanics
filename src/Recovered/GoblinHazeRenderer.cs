using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace rfmechanics;

internal sealed class GoblinHazeRenderer
{
    private readonly ICoreClientAPI capi;

    private readonly MeshRef mesh;

    private readonly int whiteTexture;

    private readonly float[] model = Mat4f.Create();

    internal GoblinHazeRenderer(ICoreClientAPI api)
    {
        capi = api;
        mesh = capi.Render.UploadMesh(CubeMeshUtil.GetCube(0.5f, 0.5f, 0.5f, new Vec3f(-0.5f, -0.5f, -0.5f)));
        whiteTexture = capi.Render.LoadTextureFromRgba(new int[1] { -1 }, 1, 1, linearMag: false, 0);
    }

    internal void Draw(List<GoblinHazeCube> cubes, Vec3d origin, Vec3d camera)
    {
        if (cubes.Count == 0)
        {
            return;
        }
        cubes.Sort((GoblinHazeCube a, GoblinHazeCube b) => b.Position.SquareDistanceTo(camera).CompareTo(a.Position.SquareDistanceTo(camera)));
        IRenderAPI render = capi.Render;
        IShaderProgram currentActiveShader = render.CurrentActiveShader;
        currentActiveShader?.Stop();
        IStandardShaderProgram standardShaderProgram = null;
        render.GlToggleBlend(blend: true);
        render.GLEnableDepthTest();
        render.GLDepthMask(on: false);
        try
        {
            standardShaderProgram = render.PreparedStandardShader((int)camera.X, (int)camera.Y, (int)camera.Z);
            standardShaderProgram.Tex2D = whiteTexture;
            standardShaderProgram.ViewMatrix = render.CameraMatrixOriginf;
            standardShaderProgram.ProjectionMatrix = render.CurrentProjectionMatrix;
            standardShaderProgram.DontWarpVertices = 1;
            standardShaderProgram.NormalShaded = 1;
            standardShaderProgram.AlphaTest = 0.01f;
            standardShaderProgram.Oit = false;
            foreach (GoblinHazeCube cube in cubes)
            {
                Vec3d vec3d = cube.Position - origin;
                Mat4f.Identity(model);
                Mat4f.Translate(model, model, (float)vec3d.X, (float)vec3d.Y, (float)vec3d.Z);
                Mat4f.Scale(model, model, (float)cube.Size, (float)(cube.Size * 0.7), (float)cube.Size);
                standardShaderProgram.ModelMatrix = model;
                standardShaderProgram.RgbaTint = new Vec4f(0.11f, 0.13f, 0.055f, cube.Alpha);
                standardShaderProgram.RgbaLightIn = capi.World.BlockAccessor.GetLightRGBs(new BlockPos((int)Math.Floor(cube.Position.X), (int)Math.Floor(cube.Position.Y), (int)Math.Floor(cube.Position.Z), cube.Dimension));
                render.RenderMesh(mesh);
            }
        }
        finally
        {
            standardShaderProgram?.Stop();
            render.GLDepthMask(on: true);
            render.GlToggleBlend(blend: false);
            currentActiveShader?.Use();
        }
    }

    internal void Dispose()
    {
        mesh.Dispose();
        capi.Render.GLDeleteTexture(whiteTexture);
    }
}
