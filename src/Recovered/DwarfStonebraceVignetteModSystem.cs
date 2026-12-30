using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace rfmechanics;

public sealed class DwarfStonebraceVignetteModSystem : ModSystem, IRenderer, IDisposable
{
    private const double EaseSeconds = 0.5;

    internal static readonly AssetLocation Texture = new AssetLocation("rfmechanics", "textures/gui/stonebrace-vignette.png");

    private readonly Vec4f tint = new Vec4f();

    private ICoreClientAPI? capi;

    private bool enabled;

    private float maxAlpha;

    private float alpha;

    private int textureId = -1;

    public double RenderOrder => 0.6;

    public int RenderRange => 1;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Client;
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        RFMechanicsConfig rFMechanicsConfig = RFMechanicsModSystem.Config ?? new RFMechanicsConfig();
        enabled = rFMechanicsConfig.DwarfStonebraceFeedbackEnabled;
        maxAlpha = (double.IsFinite(rFMechanicsConfig.DwarfStonebraceVignetteMaxAlpha) ? ((float)Math.Clamp(rFMechanicsConfig.DwarfStonebraceVignetteMaxAlpha, 0.0, 1.0)) : 0.35f);
        api.Event.RegisterRenderer(this, EnumRenderStage.Ortho, "rfstonebracevignette");
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        if (capi == null)
        {
            return;
        }
        float num = (float)DwarfStonebraceRules.VignetteFraction(enabled ? (capi.World.Player?.Entity?.WatchedAttributes.GetFloat("rfmechanics:stonebrace")).GetValueOrDefault() : 0f) * maxAlpha;
        float num2 = ((float.IsFinite(deltaTime) && deltaTime > 0f) ? deltaTime : 0f);
        alpha += (num - alpha) * (float)(1.0 - Math.Exp((double)(-3f * num2) / 0.5));
        if (num <= 0f && alpha < 0.002f)
        {
            alpha = 0f;
        }
        if (!(alpha <= 0f))
        {
            if (textureId < 0)
            {
                textureId = capi.Render.GetOrLoadTexture(Texture);
            }
            tint.Set(alpha, alpha, alpha, alpha);
            capi.Render.Render2DTexturePremultipliedAlpha(textureId, 0f, 0f, capi.Render.FrameWidth, capi.Render.FrameHeight, 50f, tint);
        }
    }

    public override void Dispose()
    {
        capi?.Event.UnregisterRenderer(this, EnumRenderStage.Ortho);
        base.Dispose();
    }
}
