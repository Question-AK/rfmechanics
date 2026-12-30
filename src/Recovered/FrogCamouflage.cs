using System;
using System.Reflection;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace rfmechanics;

internal sealed class FrogCamouflage
{
    internal static float? MinAlphaOverride;

    internal static float? TintStrengthOverride;

    private const float SampleIntervalSeconds = 0.5f;

    private static readonly FieldInfo? RenderRangeField = typeof(EntityBehaviorNameTag).GetField("renderRange", BindingFlags.Instance | BindingFlags.NonPublic);

    private readonly Entity entity;

    private readonly ICoreClientAPI capi;

    private readonly BlockPos samplePos = new BlockPos(0);

    private float progress;

    private bool writing;

    private int lastWritten = -1;

    private float sampleAccum;

    private bool hasTint;

    private float tintR = 1f;

    private float tintG = 1f;

    private float tintB = 1f;

    private EntityBehaviorNameTag? nameTag;

    private int savedRenderRange;

    private bool tagHidden;

    internal FrogCamouflage(Entity entity, ICoreClientAPI capi)
    {
        this.entity = entity;
        this.capi = capi;
    }

    internal void Tick(float dt, RFMechanicsConfig cfg)
    {
        int num;
        int num2;
        if (cfg.EnableFrogCamouflage && entity.Alive)
        {
            num = (FrogBogStance.IsActive(entity) ? 1 : 0);
            if (num != 0)
            {
                num2 = (FrogBogStance.IsCamouflaged(entity) ? 1 : 0);
                goto IL_0034;
            }
        }
        else
        {
            num = 0;
        }
        num2 = 0;
        goto IL_0034;
        IL_0034:
        bool flag = (byte)num2 != 0;
        bool flag2 = num != 0 && FrogBogStance.IsCamouflageHeld(entity);
        if (!flag && progress <= 0f && !writing)
        {
            return;
        }
        float num3 = Math.Max(0.05f, (float)cfg.FrogCamouflageFadeSeconds);
        float num4 = Math.Max(0.05f, (float)cfg.FrogCamouflageRecoverSeconds);
        if (flag)
        {
            progress = Math.Min(1f, progress + dt / num3);
        }
        else if (!flag2)
        {
            progress = Math.Max(0f, progress - dt / num4);
        }
        if (flag | flag2)
        {
            sampleAccum += dt;
            if (!hasTint || sampleAccum >= 0.5f)
            {
                sampleAccum = 0f;
                SampleGround();
            }
        }
        float num5 = GameMath.Clamp(MinAlphaOverride ?? ((float)cfg.FrogCamouflageMinAlpha), 0f, 1f);
        float strength = (hasTint ? (GameMath.Clamp(TintStrengthOverride ?? ((float)cfg.FrogCamouflageTintStrength), 0f, 1f) * progress) : 0f);
        float num6 = 1f - progress * (1f - num5);
        int renderColor = entity.RenderColor;
        int num7 = ((renderColor == lastWritten) ? 16777215 : (renderColor & 0xFFFFFF));
        int num8 = Tint((num7 >> 16) & 0xFF, tintR, strength);
        int num9 = Tint((num7 >> 8) & 0xFF, tintG, strength);
        int num10 = Tint(num7 & 0xFF, tintB, strength);
        int renderColor2 = ((int)Math.Round(num6 * 255f) << 24) | (num8 << 16) | (num9 << 8) | num10;
        entity.RenderColor = renderColor2;
        lastWritten = renderColor2;
        writing = progress > 0f;
        SetNameTagHidden(num6 < (float)cfg.FrogCamouflageNametagAlpha);
    }

    private static int Tint(int channel, float factor, float strength)
    {
        return GameMath.Clamp((int)Math.Round((float)channel * (1f - strength + strength * factor)), 0, 255);
    }

    internal void Restore()
    {
        if (writing && entity.RenderColor == lastWritten)
        {
            entity.RenderColor = -1;
        }
        progress = 0f;
        writing = false;
        hasTint = false;
        SetNameTagHidden(hide: false);
    }

    private void SampleGround()
    {
        BlockPos asBlockPos = entity.Pos.AsBlockPos;
        IBlockAccessor blockAccessor = capi.World.BlockAccessor;
        int num = 0;
        float num2 = 0f;
        float num3 = 0f;
        float num4 = 0f;
        samplePos.dimension = asBlockPos.dimension;
        for (int i = -1; i <= 1; i++)
        {
            for (int j = -1; j <= 1; j++)
            {
                samplePos.Set(asBlockPos.X + i, asBlockPos.Y - 1, asBlockPos.Z + j);
                Block block = blockAccessor.GetBlock(samplePos);
                if (block.Id != 0 && !block.IsLiquid() && block.SideSolid[BlockFacing.UP.Index])
                {
                    int color = block.GetColor(capi, samplePos);
                    if (color != -1)
                    {
                        num2 += (float)((color >> 16) & 0xFF);
                        num3 += (float)((color >> 8) & 0xFF);
                        num4 += (float)(color & 0xFF);
                        num++;
                    }
                }
            }
        }
        hasTint = num > 0;
        if (hasTint)
        {
            tintR = num2 / ((float)num * 255f);
            tintG = num3 / ((float)num * 255f);
            tintB = num4 / ((float)num * 255f);
        }
    }

    private void SetNameTagHidden(bool hide)
    {
        if (hide == tagHidden || RenderRangeField == null)
        {
            return;
        }
        if (nameTag == null)
        {
            nameTag = entity.GetBehavior<EntityBehaviorNameTag>();
        }
        if (nameTag != null)
        {
            if (hide)
            {
                savedRenderRange = (int)(RenderRangeField.GetValue(nameTag) ?? ((object)999));
            }
            RenderRangeField.SetValue(nameTag, (!hide) ? savedRenderRange : 0);
            tagHidden = hide;
        }
    }
}
