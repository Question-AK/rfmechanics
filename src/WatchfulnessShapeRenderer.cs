using System;
using System.Reflection;
using OpenTK.Graphics.OpenGL4;
using Vintagestory.API.Client;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;
using Vintagestory.API.Common;

namespace rfmechanics;

// Borrow the renderer's current GPU mesh and pose read-only. Do not retessellate,
// call entity render callbacks a second time, or mutate shared materials/animation state.
internal sealed class WatchfulnessShapeRenderer : IDisposable
{
    private const int JointCap = 230;
    private static readonly FieldInfo? MeshField = typeof(EntityShapeRenderer).GetField("meshRefOpaque",BindingFlags.Instance|BindingFlags.NonPublic);
    private readonly ICoreClientAPI api;

    private IShaderProgram? bandShader;

    private IShaderProgram? outlineShader;
    private int animationBuffer;

    private bool bandReady;

    private bool outlineReady;

    private bool outlineWarned;

    private int stencilBits = -1;
    internal WatchfulnessShapeRenderer(ICoreClientAPI api)
    {
        this.api=api; api.Event.ReloadShader+=Load; Load();
    }
    private bool Load()
    {
        using (new WatchfulnessRenderState(api))
        {
            outlineWarned = false;
            bandShader?.Dispose();
            outlineShader?.Dispose();
            bandShader = Compile("rfwatchglimpse", out bandReady);
            outlineShader = Compile("rfwispoutline", out outlineReady);
            return bandReady && outlineReady;
        }
    }

    private IShaderProgram Compile(string name, out bool ok)
    {
        IShaderProgram shaderProgram = api.Shader.NewShaderProgram();
        shaderProgram.VertexShader = api.Shader.NewShader(EnumShaderType.VertexShader);
        shaderProgram.FragmentShader = api.Shader.NewShader(EnumShaderType.FragmentShader);
        shaderProgram.AssetDomain = "rfmechanics";
        api.Shader.RegisterFileShaderProgram(name, shaderProgram);
        ok = shaderProgram.Compile();
        if (!ok)
        {
            return shaderProgram;
        }
        if (animationBuffer == 0)
        {
            animationBuffer = GL.GenBuffer();
        }
        GL.BindBuffer(BufferTarget.UniformBuffer, animationBuffer);
        GL.BufferData(BufferTarget.UniformBuffer, 14720, IntPtr.Zero, BufferUsageHint.DynamicDraw);
        int uniformBlockIndex = GL.GetUniformBlockIndex(shaderProgram.ProgramId, "WatchAnimation");
        if (uniformBlockIndex < 0)
        {
            ok = false;
            return shaderProgram;
        }
        GL.UniformBlockBinding(shaderProgram.ProgramId, uniformBlockIndex, 0);
        return shaderProgram;
    }
    internal bool CanDraw(Entity e)
    {
        IAnimator animator = e.AnimManager?.Animator;
        if ((bandReady || outlineReady) && e.IsRendered && e.Properties.Client.Renderer is EntityShapeRenderer obj && MeshField?.GetValue(obj) is MultiTextureMeshRef { Initialized: not false, Disposed: false } && animator != null && animator.MaxJointId > 0 && animator.MaxJointId <= 230)
        {
            return animator.Matrices.Length >= animator.MaxJointId * 16;
        }
        return false;
    }

    internal bool Draw(Entity e, float[] view, float[] projection, Vec3f min, Vec3f max, float alpha, ElfWispValues look, WatchfulnessOutline? outline = null)
    {
        if (!CanDraw(e))
        {
            return false;
        }
        if (outline != null && !outlineReady)
        {
            if (!outlineWarned)
            {
                outlineWarned = true;
                api.Logger.Warning("[rfmechanics] Elf glimpse outline shader did not compile; using bands");
            }
            outline = null;
        }
        IShaderProgram shaderProgram = ((outline != null) ? outlineShader : bandShader);
        if (shaderProgram == null || ((outline != null) ? (!outlineReady) : (!bandReady)))
        {
            return false;
        }
        EntityShapeRenderer entityShapeRenderer = (EntityShapeRenderer)e.Properties.Client.Renderer;
        MultiTextureMeshRef mesh = (MultiTextureMeshRef)MeshField.GetValue(entityShapeRenderer);
        IAnimator animator = e.AnimManager.Animator;
        using WatchfulnessRenderState watchfulnessRenderState = new WatchfulnessRenderState(api);
        IShaderProgram currentActiveShader = api.Render.CurrentActiveShader;
        currentActiveShader?.Stop();
        try
        {
            shaderProgram.Use();
            WatchfulnessRenderState.BeginCue();
            GL.Disable(EnableCap.CullFace);
            GL.BindSampler(0, 0);
            GL.BindBuffer(BufferTarget.UniformBuffer, animationBuffer);
            GL.BufferSubData(BufferTarget.UniformBuffer, IntPtr.Zero, animator.MaxJointId * 16 * 4, animator.Matrices);
            GL.BindBufferBase(BufferRangeTarget.UniformBuffer, 0, animationBuffer);
            shaderProgram.UniformMatrix("projectionMatrix", projection);
            shaderProgram.UniformMatrix("viewMatrix", view);
            shaderProgram.UniformMatrix("modelMatrix", entityShapeRenderer.ModelMat);
            shaderProgram.Uniform("clipMin", min);
            shaderProgram.Uniform("clipMax", max);
            shaderProgram.Uniform("glimpseAlpha", alpha);
            shaderProgram.Uniform("jointCount", animator.MaxJointId);
            if (outline == null)
            {
                look.ApplyGlimpseShader(shaderProgram);
                Pass(shaderProgram, mesh, outlined: false, 0, 0f, new Vec3f());
            }
            else
            {
                Vec3f wave = new Vec3f((float)look.OutlineWaveAmplitude, (float)look.OutlineWaveSpeed, (float)look.OutlineWaveFrequency);
                shaderProgram.Uniform("discardAlpha", look.GlimpseDiscardAlpha);
                shaderProgram.Uniform("glimpseColor", outline.Colour);
                shaderProgram.Uniform("outlineCentre", outline.Centre);
                shaderProgram.Uniform("eyePosition", outline.Eye);
                shaderProgram.Uniform("outlineTime", outline.Time);
                shaderProgram.Uniform("outlineRim", (float)look.OutlineRim);
                if (StencilBits() > 0)
                {
                    watchfulnessRenderState.SaveStencil();
                    GL.Enable(EnableCap.StencilTest);
                    GL.StencilMask(255);
                    GL.ClearStencil(0);
                    GL.Clear(ClearBufferMask.StencilBufferBit);
                    GL.ColorMask(0, r: false, g: false, b: false, a: false);
                    GL.StencilFunc(StencilFunction.Always, 1, 255);
                    GL.StencilOp(StencilOp.Keep, StencilOp.Keep, StencilOp.Replace);
                    Pass(shaderProgram, mesh, outlined: true, 1, 0f, new Vec3f());
                    GL.ColorMask(0, r: true, g: true, b: true, a: true);
                    GL.StencilFunc(StencilFunction.Equal, 0, 255);
                    GL.StencilOp(StencilOp.Keep, StencilOp.Keep, StencilOp.Incr);
                    Pass(shaderProgram, mesh, outlined: true, 2, (float)look.OutlineWidth, wave);
                    GL.Clear(ClearBufferMask.StencilBufferBit);
                }
                else
                {
                    Pass(shaderProgram, mesh, outlined: true, 3, 0f, wave);
                }
            }
            return true;
        }
        finally
        {
            shaderProgram.Stop();
            currentActiveShader?.Use();
        }
    }

    private void Pass(IShaderProgram program, MultiTextureMeshRef mesh, bool outlined, int mode, float push, Vec3f wave)
    {
        if (outlined)
        {
            program.Uniform("outlineMode", mode);
            program.Uniform("outlinePush", push);
            program.Uniform("outlineWave", wave);
        }
        for (int i = 0; i < mesh.meshrefs.Length; i++)
        {
            if (!mesh.meshrefs[i].Disposed && mesh.meshrefs[i].Initialized)
            {
                program.BindTexture2D("entityTex", mesh.textureids[i], 0);
                api.Render.RenderMesh(mesh.meshrefs[i]);
            }
        }
    }

    private int StencilBits()
    {
        if (stencilBits >= 0)
        {
            return stencilBits;
        }
        int integer = GL.GetInteger(GetPName.DrawFramebufferBinding);
        FramebufferAttachment attachment = ((integer == 0) ? FramebufferAttachment.Stencil : FramebufferAttachment.StencilAttachment);
        GL.GetFramebufferAttachmentParameter(FramebufferTarget.DrawFramebuffer, attachment, FramebufferParameterName.FramebufferAttachmentObjectType, out var @params);
        int params2 = 0;
        if (@params != 0)
        {
            GL.GetFramebufferAttachmentParameter(FramebufferTarget.DrawFramebuffer, attachment, FramebufferParameterName.FramebufferAttachmentStencilSize, out params2);
        }
        stencilBits = Math.Max(0, params2);
        api.Logger.Notification($"[rfmechanics] Elf glimpse outline: {((stencilBits > 0) ? "stencil" : "rim")} (stencil bits {stencilBits}, framebuffer {integer})");
        return stencilBits;
    }
    public void Dispose()
    {
        api.Event.ReloadShader -= Load;
        bandShader?.Dispose();
        outlineShader?.Dispose();
        if (animationBuffer != 0)
        {
            GL.DeleteBuffer(animationBuffer);
        }
        animationBuffer = 0;
        bandReady = (outlineReady = false);
    }
}
