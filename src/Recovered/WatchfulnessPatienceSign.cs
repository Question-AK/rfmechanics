using System;
using OpenTK.Graphics.OpenGL4;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace rfmechanics;

internal sealed class WatchfulnessPatienceSign : IRenderer, IDisposable
{
    private static readonly AssetLocation ExhaleSound = new AssetLocation("survival", "sounds/effect/swoosh");

    private const int TextureSize = 128;

    private const float MinDrawAlpha = 0.002f;

    private const double Inner = 0.4;

    private const double Outer = 1.2;

    private readonly ICoreClientAPI api;

    private readonly WatchfulnessSignClock clock = new WatchfulnessSignClock();

    private readonly Vec4f tint = new Vec4f();

    private double maxAlpha = 0.35;

    private int texture;

    private bool textureFailed;

    public double RenderOrder => 0.6;

    public int RenderRange => 1;

    internal WatchfulnessPatienceSign(ICoreClientAPI api)
    {
        this.api = api;
        api.Event.RegisterRenderer(this, EnumRenderStage.Ortho, "rfpatiencesign");
    }

    internal void Advance(RFMechanicsConfig? cfg, double ramp, float deltaTime, EntityPlayer? player)
    {
        bool flag = cfg?.EnableElfPatienceSign ?? false;
        maxAlpha = cfg?.ElfPatienceSignMaxAlpha ?? 0.35;
        if (clock.Advance(deltaTime, flag ? ramp : 0.0, cfg?.ElfPatienceSignFadeSeconds ?? 1.0) && cfg != null && player != null)
        {
            float num = (float)WatchfulnessSignRules.ExhaleVolume(cfg.ElfPatienceExhaleVolume);
            if (num > 0f)
            {
                api.World.PlaySoundAt(ExhaleSound, player, null, randomizePitch: false, 8f, num);
            }
        }
    }

    internal void Stop()
    {
        clock.Stop();
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        float num = (float)WatchfulnessSignRules.Alpha(clock.Level, maxAlpha);
        if (!(num < 0.002f) && EnsureTexture())
        {
            tint.Set(num, num, num, num);
            api.Render.Render2DTexturePremultipliedAlpha(texture, 0f, 0f, api.Render.FrameWidth, api.Render.FrameHeight, 50f, tint);
        }
    }

    private bool EnsureTexture()
    {
        if (texture != 0)
        {
            return true;
        }
        if (textureFailed)
        {
            return false;
        }
        try
        {
            byte[] array = new byte[65536];
            for (int i = 0; i < 128; i++)
            {
                for (int j = 0; j < 128; j++)
                {
                    double num = ((double)j + 0.5) / 128.0 * 2.0 - 1.0;
                    double num2 = ((double)i + 0.5) / 128.0 * 2.0 - 1.0;
                    double num3 = Math.Clamp((Math.Sqrt(num * num + num2 * num2) - 0.4) / 0.7999999999999999, 0.0, 1.0);
                    array[(i * 128 + j) * 4 + 3] = (byte)Math.Round(255.0 * num3 * num3 * (3.0 - 2.0 * num3));
                }
            }
            using (new WatchfulnessRenderState(api))
            {
                GL.ActiveTexture(TextureUnit.Texture0);
                int num4 = GL.GenTexture();
                GL.BindTexture(TextureTarget.Texture2D, num4);
                GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba8, 128, 128, 0, PixelFormat.Rgba, PixelType.UnsignedByte, array);
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, 9729);
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, 9729);
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, 33071);
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, 33071);
                texture = num4;
                return true;
            }
        }
        catch (Exception ex)
        {
            textureFailed = true;
            api.Logger.Warning("[rfmechanics] Elf patience sign texture failed: {0}", ex.Message);
            return false;
        }
    }

    public void Dispose()
    {
        api.Event.UnregisterRenderer(this, EnumRenderStage.Ortho);
        if (texture != 0)
        {
            GL.DeleteTexture(texture);
        }
        texture = 0;
    }
}
