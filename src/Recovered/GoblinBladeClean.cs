using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

internal sealed class GoblinBladeClean
{
    private readonly Dictionary<string, long> lastCleanMs = new Dictionary<string, long>();

    internal static bool EarthInAim(IWorldAccessor world, BlockSelection? blockSel)
    {
        if (blockSel != null)
        {
            return GoblinEarth.IsGoblinEarth(world, world.BlockAccessor.GetBlock(blockSel.Position));
        }
        return false;
    }

    internal void Clean(IServerPlayer player, ItemSlot hand, BlockSelection blockSel, RFMechanicsConfig cfg)
    {
        IWorldAccessor world = player.Entity.World;
        long elapsedMilliseconds = world.ElapsedMilliseconds;
        if (!lastCleanMs.TryGetValue(player.PlayerUID, out var value) || GoblinBladeCleanRules.CooldownReady(elapsedMilliseconds, value, cfg.GoblinBladeCleanCooldownMs))
        {
            lastCleanMs[player.PlayerUID] = elapsedMilliseconds;
            ItemStack? itemstack = hand.Itemstack;
            GoblinWeaponCoat.Store(itemstack, GoblinBladeCleanRules.Clean(GoblinWeaponCoat.HitsLeft(itemstack), earthInAim: true));
            hand.MarkDirty();
            Block block = world.BlockAccessor.GetBlock(blockSel.Position);
            if (block.Sounds?.Hit != null)
            {
                world.PlaySoundAt(block.Sounds.Hit, blockSel.Position, 0.0);
            }
            Puff(world, blockSel, cfg);
        }
    }

    private static void Puff(IWorldAccessor world, BlockSelection blockSel, RFMechanicsConfig cfg)
    {
        int goblinBladeCleanPuffCount = cfg.GoblinBladeCleanPuffCount;
        if (goblinBladeCleanPuffCount > 0)
        {
            int[] goblinBladeCleanPuffColorRgb = cfg.GoblinBladeCleanPuffColorRgb;
            int[] array = ((goblinBladeCleanPuffColorRgb != null && goblinBladeCleanPuffColorRgb.Length >= 3) ? goblinBladeCleanPuffColorRgb : new int[3] { 45, 50, 20 });
            Vec3d fullPosition = blockSel.FullPosition;
            Vec3f vec3f = blockSel.Face?.Normalf ?? new Vec3f(0f, 1f, 0f);
            world.SpawnParticles(new SimpleParticleProperties
            {
                Color = ColorUtil.ToRgba(230, GameMath.Clamp(array[0], 0, 255), GameMath.Clamp(array[1], 0, 255), GameMath.Clamp(array[2], 0, 255)),
                MinQuantity = goblinBladeCleanPuffCount,
                AddQuantity = 0f,
                MinPos = fullPosition.AddCopy(-0.08, -0.08, -0.08),
                AddPos = new Vec3d(0.16, 0.16, 0.16),
                MinVelocity = new Vec3f(vec3f.X * 0.6f - 0.4f, vec3f.Y * 0.6f, vec3f.Z * 0.6f - 0.4f),
                AddVelocity = new Vec3f(0.8f, 0.6f, 0.8f),
                MinSize = 0.4f,
                MaxSize = 0.8f,
                LifeLength = 0.6f,
                addLifeLength = 0.3f,
                GravityEffect = 0.6f,
                WindAffected = false,
                WithTerrainCollision = true,
                ParticleModel = EnumParticleModel.Quad
            });
        }
    }
}
