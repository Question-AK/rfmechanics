using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class GnomeBurstModSystem : ModSystem
{
    private sealed class Burst
    {
        internal readonly EntityPlayer Self;

        internal readonly long StartMs;

        internal Burst(EntityPlayer self, long startMs)
        {
            Self = self;
            StartMs = startMs;
        }
    }

    private readonly Dictionary<string, Burst> active = new Dictionary<string, Burst>();

    private ICoreServerAPI? sapi;

    private long serverTick;

    internal RFMechanicsConfig Config { get; private set; } = new RFMechanicsConfig();

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        try
        {
            Config = api.LoadModConfig<RFMechanicsConfig>("rfmechanics.json") ?? new RFMechanicsConfig();
        }
        catch (Exception ex)
        {
            api.Logger.Warning("[rfmechanics] Gnome burst using defaults: {0}", ex.Message);
        }
        api.Event.PlayerDisconnect += Stop;
        api.Event.PlayerDeath += Death;
        serverTick = api.Event.RegisterGameTickListener(Tick, 250);
    }

    internal bool TryStart(IServerPlayer player)
    {
        if (sapi != null)
        {
            EntityPlayer entity = player.Entity;
            if (entity != null && entity.Alive && GnomeTrickModSystem.IsGnome(entity))
            {
                if (active.ContainsKey(player.PlayerUID) || !CooldownReady(entity))
                {
                    return false;
                }
                long elapsedMilliseconds = sapi.World.ElapsedMilliseconds;
                entity.WatchedAttributes.SetLong("rfgnome-burstms", elapsedMilliseconds);
                entity.Stats.Set("walkspeed", "rf-gnome-burst", Config.GnomeBurstBonus);
                active[player.PlayerUID] = new Burst(entity, elapsedMilliseconds);
                sapi.World.PlaySoundFor(GnomeBurst.Sound, player, randomizePitch: false, 16f, 0.6f);
                CallIfSeen(player, entity);
                return true;
            }
        }
        return false;
    }

    private void CallIfSeen(IServerPlayer player, EntityPlayer self)
    {
        double gnomeBurstCallSeenRange = Config.GnomeBurstCallSeenRange;
        if (sapi == null || !(gnomeBurstCallSeenRange > 0.0) || GnomePropStance.IsActive(self))
        {
            return;
        }
        double num = Config.GnomeBurstCallConeDegrees * (Math.PI / 180.0);
        Vec3d vec3d = Eye(self);
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        for (int i = 0; i < allOnlinePlayers.Length; i++)
        {
            if (!(allOnlinePlayers[i] is IServerPlayer { Entity: { } entity } serverPlayer) || entity == self || !entity.Alive || entity.Pos.Dimension != self.Pos.Dimension || serverPlayer.WorldData.CurrentGameMode == EnumGameMode.Spectator || GnomeTrickModSystem.IsGnome(entity))
            {
                continue;
            }
            Vec3d vec3d2 = Eye(entity);
            double num2 = vec3d.X - vec3d2.X;
            double num3 = vec3d.Y - vec3d2.Y;
            double num4 = vec3d.Z - vec3d2.Z;
            double num5 = Math.Sqrt(num2 * num2 + num3 * num3 + num4 * num4);
            if (num5 > 0.0 && !(num5 > gnomeBurstCallSeenRange))
            {
                Vec3f viewVector = entity.Pos.GetViewVector();
                double val = ((double)viewVector.X * num2 + (double)viewVector.Y * num3 + (double)viewVector.Z * num4) / num5;
                if (Math.Acos(Math.Max(-1.0, Math.Min(1.0, val))) <= num && HasClearLine(vec3d2, vec3d))
                {
                    sapi.World.PlaySoundAt(GnomeBurst.CallSound, self, null, randomizePitch: true, Config.GnomeNoiseHearRange);
                    sapi.Logger.Debug("[rfmechanics] gnome burst call for {0}: seen by {1}", player.PlayerName, serverPlayer.PlayerName);
                    break;
                }
            }
        }
    }

    private static Vec3d Eye(EntityPlayer entity)
    {
        return new Vec3d(entity.Pos.X, entity.Pos.InternalY + entity.LocalEyePos.Y, entity.Pos.Z);
    }

    private bool HasClearLine(Vec3d from, Vec3d to)
    {
        BlockSelection blockSelection = null;
        EntitySelection entitySelection = null;
        sapi.World.RayTraceForSelection(from, to, ref blockSelection, ref entitySelection, (BlockPos pos, Block block) =>
        {
            Cuboidf[] collisionBoxes = block.GetCollisionBoxes(sapi.World.BlockAccessor, pos);
            return collisionBoxes != null && collisionBoxes.Length > 0;
        }, (Entity _) => false);
        return blockSelection == null;
    }

    private bool CooldownReady(EntityPlayer self)
    {
        long num = self.WatchedAttributes.GetLong("rfgnome-burstms", long.MinValue);
        if (num == long.MinValue)
        {
            return true;
        }
        long elapsedMilliseconds = self.World.ElapsedMilliseconds;
        if (elapsedMilliseconds >= num)
        {
            return (double)(elapsedMilliseconds - num) >= Config.GnomeBurstCooldownSeconds * 1000.0;
        }
        return true;
    }

    private void Tick(float dt)
    {
        if (sapi == null || active.Count == 0)
        {
            return;
        }
        long elapsedMilliseconds = sapi.World.ElapsedMilliseconds;
        double num = Config.GnomeBurstSeconds * 1000.0;
        KeyValuePair<string, Burst>[] array = active.ToArray();
        for (int i = 0; i < array.Length; i++)
        {
            var (text2, burst2) = array[i];
            double num2 = 1.0 - (double)(elapsedMilliseconds - burst2.StartMs) / num;
            if (num2 <= 0.0 || !burst2.Self.Alive || sapi.World.PlayerByUid(text2)?.Entity != burst2.Self)
            {
                Stop(text2);
            }
            else
            {
                burst2.Self.Stats.Set("walkspeed", "rf-gnome-burst", (float)((double)Config.GnomeBurstBonus * num2));
            }
        }
    }

    private void Stop(string uid)
    {
        if (active.Remove(uid, out Burst value))
        {
            value.Self.Stats?.Remove("walkspeed", "rf-gnome-burst");
        }
    }

    private void Stop(IServerPlayer player)
    {
        Stop(player.PlayerUID);
    }

    private void Death(IServerPlayer player, DamageSource _)
    {
        Stop(player.PlayerUID);
    }

    public override void Dispose()
    {
        if (sapi != null)
        {
            sapi.Event.UnregisterGameTickListener(serverTick);
            sapi.Event.PlayerDisconnect -= Stop;
            sapi.Event.PlayerDeath -= Death;
            string[] array = active.Keys.ToArray();
            foreach (string uid in array)
            {
                Stop(uid);
            }
        }
        active.Clear();
        base.Dispose();
    }
}
