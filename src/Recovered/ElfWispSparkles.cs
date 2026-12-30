using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace rfmechanics;

internal sealed class ElfWispSparkles
{
    private readonly ICoreClientAPI api;

    private double last;

    internal bool On => api.Settings.Int["particleLevel"] > 0;

    internal ElfWispSparkles(ICoreClientAPI api)
    {
        this.api = api;
    }

    internal double FrameChance(double now, double rate)
    {
        double num = Math.Clamp(now - last, 0.0, 0.25);
        last = now;
        return rate * num;
    }

    internal void Emit(double x, double y, double z, double chance, int r, int g, int b, double alpha, ElfWispValues look)
    {
        Spawn(x, y, z, chance, r, g, b, alpha, look, (float)look.SparkleRise * 0.5f, (float)look.SparkleRise * 0.5f);
    }

    internal void Drip(double x, double y, double z, double chance, int r, int g, int b, double alpha, ElfWispValues look)
    {
        Spawn(x, y, z, chance, r, g, b, alpha, look, 0f - (float)look.Motion.DripSpeed, (float)look.Motion.DripSpeed * 0.5f);
    }

    private void Spawn(double x, double y, double z, double chance, int r, int g, int b, double alpha, ElfWispValues look, float minVy, float addVy)
    {
        if (!(alpha <= 0.01) && !(api.World.Rand.NextDouble() >= chance))
        {
            double sparkleSpread = look.SparkleSpread;
            float num = (float)look.SparkleScale;
            api.World.SpawnParticles(new SimpleParticleProperties
            {
                MinQuantity = 1f,
                AddQuantity = 0f,
                MinPos = new Vec3d(x - sparkleSpread, y - sparkleSpread, z - sparkleSpread),
                AddPos = new Vec3d(sparkleSpread * 2.0, sparkleSpread * 2.0, sparkleSpread * 2.0),
                MinVelocity = new Vec3f(-0.05f, minVy, -0.05f),
                AddVelocity = new Vec3f(0.1f, addVy, 0.1f),
                LifeLength = (float)look.SparkleLife,
                addLifeLength = 0f,
                GravityEffect = 0f,
                ParticleModel = EnumParticleModel.Quad,
                MinSize = num * 0.6f,
                MaxSize = num,
                Color = OrcSmellVisuals.MeshColor(r, g, b, (float)alpha),
                WithTerrainCollision = false,
                VertexFlags = 255,
                OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -255f),
                SizeEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -0.5f)
            });
        }
    }
}
