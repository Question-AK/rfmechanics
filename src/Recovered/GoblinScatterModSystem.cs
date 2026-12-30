using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class GoblinScatterModSystem : ModSystem
{
    private const string SelfName = "scatter";

    private const string AllyName = "scatter-ally";

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        GoblinMeleeHooks.Hit += OnHit;
    }

    private static void OnHit(EntityPlayer attacker, Entity target, DamageSource source, ItemSlot? slot, ref float damage)
    {
        RFMechanicsConfig cfg = RFMechanicsModSystem.Config;
        if (cfg == null || !cfg.EnableGoblinScatter)
        {
            return;
        }
        double num = GoblinScatterRules.SelfBonus(GoblinDaggerMatch.IsDagger(attacker.World, slot?.Itemstack), cfg.GoblinScatterSelfSpeedBonus);
        if (num <= 0.0)
        {
            return;
        }
        GoblinTimedSpeed.Set(attacker, "scatter", num, cfg.GoblinScatterSeconds);
        Vec3d xYZ = attacker.Pos.XYZ;
        float num2 = (float)cfg.GoblinScatterAllyRange;
        IPlayer[] playersAround = attacker.World.GetPlayersAround(xYZ, num2, num2, (IPlayer player) => player.PlayerUID != attacker.PlayerUID && RaceTraits.HasTrait(player, cfg.GoblinTraitCode));
        for (int num3 = 0; num3 < playersAround.Length; num3++)
        {
            Entity entity = playersAround[num3].Entity;
            if (entity != null && entity.Alive)
            {
                double num4 = GoblinScatterRules.AllyBonus(entity.Pos.SquareDistanceTo(xYZ), cfg.GoblinScatterAllyRange, cfg.GoblinScatterAllySpeedBonus);
                if (num4 > 0.0)
                {
                    GoblinTimedSpeed.Set(entity, "scatter-ally", num4, cfg.GoblinScatterSeconds);
                }
            }
        }
    }

    public override void Dispose()
    {
        GoblinMeleeHooks.Hit -= OnHit;
        base.Dispose();
    }
}
