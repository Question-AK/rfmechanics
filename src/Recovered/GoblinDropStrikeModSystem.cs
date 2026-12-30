using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class GoblinDropStrikeModSystem : ModSystem
{
    private const int TickMs = 100;

    private ICoreServerAPI? sapi;

    private long tickId;

    private readonly Dictionary<string, GoblinFallTracker> trackers = new Dictionary<string, GoblinFallTracker>();

    private readonly Dictionary<string, double> leapUntil = new Dictionary<string, double>();

    private double Now => (double)sapi.World.ElapsedMilliseconds / 1000.0;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        api.Event.PlayerDisconnect += Detach;
        tickId = api.Event.RegisterGameTickListener(Tick, 100);
        GoblinMeleeHooks.Hit += OnHit;
    }

    private void Tick(float dt)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (sapi == null || config == null)
        {
            return;
        }
        if (!config.EnableGoblinDropStrike)
        {
            trackers.Clear();
            leapUntil.Clear();
            return;
        }
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        foreach (IPlayer player in allOnlinePlayers)
        {
            EntityPlayer entity = player.Entity;
            if (entity != null)
            {
                if (!entity.Alive || !GoblinScoutingPatch.IsGoblin(entity, config))
                {
                    trackers.Remove(player.PlayerUID);
                    leapUntil.Remove(player.PlayerUID);
                }
                else
                {
                    Sample(entity);
                }
            }
        }
    }

    private GoblinFallTracker Sample(EntityPlayer self)
    {
        if (!trackers.TryGetValue(self.PlayerUID, out GoblinFallTracker value))
        {
            value = new GoblinFallTracker();
            trackers[self.PlayerUID] = value;
        }
        bool braced = self.Controls.IsClimbing || self.Controls.Gliding || self.FeetInLiquid;
        value.Update(self.Pos.Y, self.OnGround, braced, Now);
        return value;
    }

    internal bool IsDropStrike(EntityPlayer attacker, ItemStack? weapon, RFMechanicsConfig cfg)
    {
        if (sapi == null || !cfg.EnableGoblinDropStrike || !GoblinDaggerMatch.IsDagger(attacker.World, weapon))
        {
            return false;
        }
        GoblinFallTracker goblinFallTracker = Sample(attacker);
        double now = Now;
        double value;
        return GoblinDropStrikeRules.IsStrike(goblinFallTracker.InWindow(now, cfg.GoblinDropStrikeMinFallBlocks, cfg.GoblinDropStrikeWindowSeconds), cfg.EnableGoblinDropStrikeInAir, goblinFallTracker.InAir(attacker.Pos.Y, cfg.GoblinDropStrikeMinFallBlocks), leapUntil.TryGetValue(attacker.PlayerUID, out value) && GoblinDropStrikeRules.InLeapWindow(now, value));
    }

    internal void GrantLeapWindow(EntityPlayer player, double seconds)
    {
        if (sapi != null && seconds > 0.0)
        {
            leapUntil[player.PlayerUID] = Now + seconds;
        }
    }

    private void OnHit(EntityPlayer attacker, Entity target, DamageSource source, ItemSlot? slot, ref float damage)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config != null)
        {
            damage *= GoblinDropStrikeRules.Multiplier(IsDropStrike(attacker, slot?.Itemstack, config), target is EntityPlayer, config.GoblinDropStrikeBonus);
        }
    }

    private void Detach(IServerPlayer player)
    {
        trackers.Remove(player.PlayerUID);
        leapUntil.Remove(player.PlayerUID);
    }

    public override void Dispose()
    {
        GoblinMeleeHooks.Hit -= OnHit;
        if (sapi != null)
        {
            sapi.Event.UnregisterGameTickListener(tickId);
            sapi.Event.PlayerDisconnect -= Detach;
        }
        trackers.Clear();
        leapUntil.Clear();
        sapi = null;
        base.Dispose();
    }
}
