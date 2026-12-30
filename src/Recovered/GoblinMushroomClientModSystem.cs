using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace rfmechanics;

public sealed class GoblinMushroomClientModSystem : ModSystem, IRenderer, IDisposable
{
    private const double EaseSeconds = 0.5;

    private const string CameraShakeSetting = "cameraShakeStrength";

    private ICoreClientAPI? capi;

    private double shakeEstimate;

    private float dullAlpha;

    private float dullFade;

    private float sepiaBase;

    private bool sepiaApplied;

    public double RenderOrder => 0.6;

    public int RenderRange => 1;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Client;
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        api.Event.RegisterRenderer(this, EnumRenderStage.Ortho, "rfgoblinmushroom");
        api.Event.RegisterRenderer(this, EnumRenderStage.AfterPostProcessing, "rfgoblinmushroom-sepia");
        api.Event.RegisterRenderer(this, EnumRenderStage.AfterFinalComposition, "rfgoblinmushroom-sepia-end");
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        if (capi == null)
        {
            return;
        }
        switch (stage)
        {
        case EnumRenderStage.AfterPostProcessing:
            ApplySepia();
            return;
        case EnumRenderStage.AfterFinalComposition:
            RestoreSepia();
            return;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        EntityPlayer entityPlayer = capi.World.Player?.Entity;
        int num = ((config != null && config.EnableGoblinMushrooms && entityPlayer != null) ? GoblinMushroom.GetPhase(entityPlayer) : 0);
        if (num != 0 || !(shakeEstimate <= 0.0) || !(dullAlpha <= 0f) || !(dullFade <= 0f))
        {
            float dt = ((float.IsFinite(deltaTime) && deltaTime > 0f) ? deltaTime : 0f);
            UpdateShake(config, num, dt);
            UpdateDull(config, num, dt);
        }
    }

    private void UpdateShake(RFMechanicsConfig? cfg, int phase, float dt)
    {
        float num = capi.Settings.Float.Get("cameraShakeStrength", 1f);
        double target = ((num > 0f) ? (GoblinMushroomRules.ShakeTarget(phase, cfg?.GoblinMushroomShakeStrength ?? 0.0) * (double)num) : 0.0);
        shakeEstimate = GoblinMushroomRules.ShakeEstimateAfter(shakeEstimate, target, dt, out var toAdd);
        if (toAdd > 0.0)
        {
            capi.World.AddCameraShake((float)(toAdd / (double)num));
        }
    }

    private void UpdateDull(RFMechanicsConfig? cfg, int phase, float dt)
    {
        if (cfg != null && cfg.EnableGoblinMushroomDullShader)
        {
            dullAlpha = 0f;
            UpdateDullFade(cfg, phase, dt);
            return;
        }
        dullFade = 0f;
        float num = (float)GoblinMushroomRules.DullAlphaTarget(phase, cfg?.GoblinMushroomDullAlpha ?? 0.0);
        dullAlpha += (num - dullAlpha) * (float)(1.0 - Math.Exp((double)(-3f * dt) / 0.5));
        if (num <= 0f && dullAlpha < 0.002f)
        {
            dullAlpha = 0f;
        }
        if (!(dullAlpha <= 0f))
        {
            int a = Math.Clamp((int)(dullAlpha * 255f), 0, 255);
            capi.Render.RenderRectangle(0f, 0f, 50f, capi.Render.FrameWidth, capi.Render.FrameHeight, ColorUtil.ToRgba(a, 72, 72, 78));
        }
    }

    private void UpdateDullFade(RFMechanicsConfig cfg, int phase, float dt)
    {
        bool flag = phase == 2;
        double num = (flag ? cfg.GoblinMushroomDullFadeInSeconds : cfg.GoblinMushroomDullFadeOutSeconds);
        float num2 = ((double.IsFinite(num) && num > 0.0) ? (dt / (float)num) : 1f);
        dullFade = Math.Clamp(dullFade + (flag ? num2 : (0f - num2)), 0f, 1f);
    }

    private void ApplySepia()
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (!(dullFade <= 0f) && config != null && config.EnableGoblinMushroomDullShader)
        {
            float num = dullFade * (float)GoblinMushroomRules.DullAlphaTarget(2, config.GoblinMushroomDullAlpha);
            if (!(num <= 0f))
            {
                DefaultShaderUniforms shaderUniforms = capi.Render.ShaderUniforms;
                sepiaBase = shaderUniforms.ExtraSepia;
                sepiaApplied = true;
                shaderUniforms.ExtraSepia = Math.Max(sepiaBase, num);
            }
        }
    }

    private void RestoreSepia()
    {
        if (sepiaApplied)
        {
            sepiaApplied = false;
            capi.Render.ShaderUniforms.ExtraSepia = sepiaBase;
        }
    }

    public override void Dispose()
    {
        RestoreSepia();
        capi?.Event.UnregisterRenderer(this, EnumRenderStage.AfterFinalComposition);
        capi?.Event.UnregisterRenderer(this, EnumRenderStage.AfterPostProcessing);
        capi?.Event.UnregisterRenderer(this, EnumRenderStage.Ortho);
        base.Dispose();
    }
}
