using System;
using System.Collections.Generic;
using ProtoBuf;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace rfmechanics;

[ProtoContract]
public sealed class OrcHuntStatus
{
    [ProtoMember(1)] public long[] BloodIds = Array.Empty<long>();
    [ProtoMember(2)] public bool Engaged;
    [ProtoMember(3)] public float Bonus;
    [ProtoMember(4)] public bool ProviderAvailable;
}

// No persisted pursuit/stance state. Speed is server-owned; client packets only
// carry eligible blood IDs and presentation state, never accept target/stat claims.
public sealed class OrcHuntModSystem : ModSystem
{
    private const string Channel = "rfmechanics:orc-hunt-v1", Stat = "rf-orc-pursuit";
    private sealed class Hunt
    {
        internal EntityPlayer Self = null!;
        internal Entity? Target;
        internal Vec3d Previous = new();
        internal int Dimension;
        internal double Charge, Loss, ScanAt, LastHint = -100000;
        internal float Bonus;
        internal bool Episode;
        internal readonly List<Entity> Blood = new();
    }
    private readonly Dictionary<string, Hunt> hunts = new();
    private ICoreServerAPI? sapi;
    private ICoreClientAPI? capi;
    private IServerNetworkChannel? server;
    private EntityPartitioning? partitions;
    private OrcBloodSource? blood;

    private OrcSharedCarcassModSystem? carcasses;
    private RFMechanicsConfig cfg = new();
    private long tick;
    private double lastStatus;
    private long toggleAt;
    internal bool Stance { get; private set; }
    internal readonly HashSet<long> BloodIds = new();
    private OrcHuntStatus status = new();
    internal bool HasBlood => FreshStatus && BloodIds.Count > 0;
    private bool FreshStatus => capi != null && capi.World.ElapsedMilliseconds - lastStatus < 2000;
    internal bool IsBlood(Entity e)
    {
        if (FreshStatus && BloodIds.Contains(e.EntityId))
        {
            if (!e.Alive)
            {
                return OrcSharedCarcass.IsStamped(e);
            }
            return true;
        }
        return false;
    }

    public override void Start(ICoreAPI api) => api.Network.RegisterChannel(Channel).RegisterMessageType<OrcHuntStatus>();
    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        api.Network.GetChannel(Channel).SetMessageHandler<OrcHuntStatus>(packet =>
        {
            status = packet; lastStatus = api.World.ElapsedMilliseconds;
            BloodIds.Clear(); foreach (long id in packet.BloodIds) BloodIds.Add(id);
            if (packet.Engaged) RaceFeedbackModSystem.Local(api, "blood");
        });
        api.Event.LeaveWorld += ClearClient;
        api.ChatCommands.Create("rfhunttest").WithDescription("Report Orc sniff and real bleeding integration state; does not create bleeding.")
            .HandleWith(_ => {
                string report = $"Orc hunt: stance={Stance}, focus={OrcSmellShared.FocusActive}, resting={OrcSmellShared.Resting}, sitting={OrcSmellShared.Sitting}, speed={OrcSmellShared.Speed:F2}, darkness={OrcSmellShared.FocusWeight:F2}, quality={OrcSmellShared.Quality:F2}, provider={status.ProviderAvailable && FreshStatus}, blood={ (FreshStatus ? BloodIds.Count : 0)}, pursuit={status.Bonus:P0}";
                api.Logger.Notification("[rfmechanics] {0}", report);
                return TextCommandResult.Success(report);
            });
    }
    internal bool TryToggle()
    {
        if (capi?.World.Player?.Entity?.Alive != true || RFMechanicsModSystem.Config?.SmellEnabled != true
            || !RFMechanicsModSystem.Config.EnableOrcHunting) return false;
        if (capi.World.ElapsedMilliseconds < toggleAt) return true;
        toggleAt = capi.World.ElapsedMilliseconds + 250;
        Stance = !Stance;
        OrcSmellShared.StanceRevision++;
        OrcSmellShared.Quality = 0;
        OrcSmellShared.SensoryActive = Stance;
        capi.ModLoader.GetModSystem<RaceFeedbackModSystem>().Smell(Stance);
        return true;
    }
    internal void ClearClient() { Stance = false; BloodIds.Clear(); status = new(); lastStatus = -100000; toggleAt = 0; }
    internal static void ClampPursuitSpeed(Entity entity, RFMechanicsConfig config, float frenzy)
    {
        var values = entity.Stats["walkspeed"].ValuesByKey;
        if (values.TryGetValue(Stat, out var value))
        {
            float limit = (float)Math.Max(0, Math.Clamp(config.OrcHuntCombinedSpeedBonusCap, 0, 1) - frenzy);
            if (value.Value > limit) entity.Stats.Set("walkspeed", Stat, limit);
        }
    }

    internal bool BloodWithin(EntityPlayer self, double range)
    {
        if (!hunts.TryGetValue(self.PlayerUID, out Hunt value) || value.Self != self)
        {
            return false;
        }
        double num = range * range;
        foreach (Entity item in value.Blood)
        {
            if (item.Alive && item.Pos.Dimension == self.Pos.Dimension && (double)item.Pos.SquareDistanceTo(self.Pos) <= num)
            {
                return true;
            }
        }
        return false;
    }
    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        try
        {
            cfg = api.LoadModConfig<RFMechanicsConfig>("rfmechanics.json") ?? new RFMechanicsConfig();
        }
        catch (Exception ex)
        {
            api.Logger.Warning("[rfmechanics] Orc hunt defaults: {0}", ex.Message);
        }
        blood = new OrcBloodSource(api);
        partitions = api.ModLoader.GetModSystem<EntityPartitioning>();
        carcasses = api.ModLoader.GetModSystem<OrcSharedCarcassModSystem>();
        server = api.Network.GetChannel("rfmechanics:orc-hunt-v1");
        api.Logger.Notification("[rfmechanics] Orc hunting bleeding providers: BloodTrail={0}, Hunter={1}, Blooded orcs={2}. Presence is not an active bleeding target.", blood.BloodTrail, blood.Hunter, RFMechanicsModSystem.Config?.EnableRend ?? false);
        api.Event.PlayerDisconnect += Remove;
        api.Event.PlayerDeath += Death;
        api.Event.PlayerJoin += Remove;
        tick = api.Event.RegisterGameTickListener(Tick, 200);
    }
    private void Remove(IServerPlayer player)
    {
        player.Entity?.Stats.Remove("walkspeed", Stat);
        if (hunts.Remove(player.PlayerUID, out var hunt)) hunt.Self.Stats.Remove("walkspeed", Stat);
    }
    private void Death(IServerPlayer player, DamageSource _) { Remove(player); server?.SendPacket(new OrcHuntStatus(), player); }
    private bool Valid(Entity target, EntityPlayer self)
    {
        bool flag = OrcSharedCarcass.IsKillScent(target, self, cfg);
        double num = (flag ? Math.Clamp(cfg.OrcKillScentRange, 4.0, 64.0) : Math.Clamp(cfg.OrcBloodRange, 4.0, 64.0));
        if (target != self && (target.Alive | flag) && sapi.World.LoadedEntities.TryGetValue(target.EntityId, out var value) && value == target && target.Pos.Dimension == self.Pos.Dimension && (flag || !cfg.OrcTargetSwimmingBreaksBlood || !target.Swimming) && (double)target.Pos.SquareDistanceTo(self.Pos) <= num * num && (target is EntityPlayer || OrcSmellClassifier.IsSmellableFauna(target)))
        {
            if (!flag)
            {
                return blood.IsBleeding(target);
            }
            return true;
        }
        return false;
    }
    private void Tick(float dt)
    {
        if (sapi == null || blood == null)
        {
            return;
        }
        double num = (double)sapi.World.ElapsedMilliseconds / 1000.0;
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        foreach (IPlayer obj in allOnlinePlayers)
        {
            if (!(obj is IServerPlayer serverPlayer))
            {
                continue;
            }
            EntityPlayer self = serverPlayer.Entity;
            if (!cfg.EnableOrcHunting || !RaceFeedbackModSystem.HasBehaviorState(self) || !self.Alive || !RaceTraits.HasTrait(serverPlayer, cfg.OrcTraitCode))
            {
                if (hunts.ContainsKey(serverPlayer.PlayerUID))
                {
                    Remove(serverPlayer);
                    server?.SendPacket(new OrcHuntStatus(), serverPlayer);
                }
                continue;
            }
            if (!hunts.TryGetValue(serverPlayer.PlayerUID, out Hunt hunt) || hunt.Self != self)
            {
                Remove(serverPlayer);
                hunt = new Hunt
                {
                    Self = self,
                    Previous = self.Pos.XYZ,
                    Dimension = self.Pos.Dimension,
                    ScanAt = num + (double)(self.EntityId % 5) * 0.04
                };
                hunts[serverPlayer.PlayerUID] = hunt;
            }
            double num2 = self.Pos.X - hunt.Previous.X;
            double num3 = self.Pos.Z - hunt.Previous.Z;
            double num4 = Math.Sqrt(num2 * num2 + num3 * num3);
            bool flag = (double)dt > 0.5 || num4 > 4.0 || hunt.Dimension != self.Pos.Dimension;
            hunt.Previous.Set(self.Pos.XYZ);
            hunt.Dimension = self.Pos.Dimension;
            if (flag)
            {
                hunt.Charge = (hunt.Loss = 0.0);
                hunt.Target = null;
                hunt.Blood.Clear();
                hunt.Episode = false;
                hunt.ScanAt = num;
            }
            if (num >= hunt.ScanAt && blood.Available)
            {
                hunt.ScanAt = num + OrcFrenzyRules.ScanIntervalSeconds(cfg.EnableOrcBloodFrenzy, cfg.OrcBloodScanIntervalMs);
                hunt.Blood.Clear();
                int visits = 0;
                partitions.WalkEntities(self.Pos.X, self.Pos.Y, self.Pos.Z, Math.Clamp(cfg.OrcBloodRange, 4.0, 64.0), (Entity e) =>
                {
                    if (++visits > 256)
                    {
                        return false;
                    }
                    if (hunt.Blood.Count < 32 && Valid(e, self))
                    {
                        hunt.Blood.Add(e);
                    }
                    return true;
                }, null, EnumEntitySearchType.Creatures);
                if (carcasses != null)
                {
                    foreach (Entity carcass in carcasses.Carcasses)
                    {
                        if (hunt.Blood.Count < 32 && !hunt.Blood.Contains(carcass) && Valid(carcass, self))
                        {
                            hunt.Blood.Add(carcass);
                        }
                    }
                }
            }
            hunt.Blood.RemoveAll((Entity e) => !Valid(e, self));
            if (hunt.Target == null || !Valid(hunt.Target, self))
            {
                Entity entity = null;
                double num5 = double.MaxValue;
                foreach (Entity item in hunt.Blood)
                {
                    double num6 = item.Pos.SquareDistanceTo(self.Pos);
                    if (num6 < num5)
                    {
                        num5 = num6;
                        entity = item;
                    }
                }
                if (entity != null && entity != hunt.Target)
                {
                    hunt.Charge = 0.0;
                    hunt.Target = entity;
                }
            }
            bool flag2 = hunt.Target != null && Valid(hunt.Target, self);
            double num7 = (flag2 ? (hunt.Target.Pos.X - self.Pos.X) : 0.0);
            double num8 = (flag2 ? (hunt.Target.Pos.Z - self.Pos.Z) : 0.0);
            double num9 = Math.Sqrt(num7 * num7 + num8 * num8);
            double num10 = ((num4 > 0.0001 && num9 > 0.05) ? ((num2 * num7 + num3 * num8) / (num4 * num9)) : 0.0);
            bool num11 = (!flag & flag2) && self.Controls.Sprint && self.Controls.TriesToMove && !self.Controls.IsFlying && num4 / Math.Max(0.01, dt) >= 1.0 && num10 >= Math.Clamp(cfg.OrcPursuitDirectionCosine, 0.0, 1.0);
            bool engaged = false;
            if (num11)
            {
                hunt.Loss = 0.0;
                hunt.Charge = Math.Min(1.0, hunt.Charge + Math.Clamp(dt, 0.0, 0.25) / Math.Clamp(cfg.OrcPursuitRampSeconds, 1.0, 30.0));
                if (!hunt.Episode)
                {
                    hunt.Episode = true;
                    if (num - hunt.LastHint >= 15.0)
                    {
                        engaged = true;
                        hunt.LastHint = num;
                    }
                }
            }
            else
            {
                hunt.Loss += Math.Clamp(dt, 0.0, 0.25);
                if (hunt.Loss > Math.Clamp(cfg.OrcPursuitGraceSeconds, 0.0, 5.0))
                {
                    hunt.Charge = Math.Max(0.0, hunt.Charge - Math.Clamp(dt, 0.0, 0.25) / Math.Clamp(cfg.OrcPursuitDecaySeconds, 0.5, 20.0));
                }
                if (hunt.Charge <= 0.0 && hunt.Loss >= 5.0)
                {
                    hunt.Episode = false;
                    hunt.Target = null;
                }
            }
            float num12 = (cfg.EnableOrcBloodFrenzy ? 0f : ((float)Math.Min(hunt.Charge * Math.Clamp(cfg.OrcPursuitMaxSpeedBonus, 0.0, 0.5), Math.Max(0.0, Math.Clamp(cfg.OrcHuntCombinedSpeedBonusCap, 0.0, 1.0) - (double)FrenzyBehavior.CurrentSpeedBonus(self)))));
            float num13 = (self.Stats["walkspeed"].ValuesByKey.TryGetValue("rf-orc-pursuit", out var value) ? value.Value : 0f);
            if ((double)Math.Abs(num12 - num13) > 0.001 || (num12 == 0f && num13 != 0f))
            {
                if (num12 == 0f)
                {
                    self.Stats.Remove("walkspeed", "rf-orc-pursuit");
                }
                else
                {
                    self.Stats.Set("walkspeed", "rf-orc-pursuit", num12);
                }
                hunt.Bonus = num12;
            }
            long[] array = new long[hunt.Blood.Count];
            for (int num14 = 0; num14 < array.Length; num14++)
            {
                array[num14] = hunt.Blood[num14].EntityId;
            }
            server.SendPacket(new OrcHuntStatus
            {
                BloodIds = array,
                Bonus = num12,
                Engaged = engaged,
                ProviderAvailable = blood.Available
            }, serverPlayer);
        }
    }
    public override void Dispose()
    {
        if (sapi != null)
        {
            sapi.Event.UnregisterGameTickListener(tick); sapi.Event.PlayerDisconnect -= Remove;
            sapi.Event.PlayerJoin -= Remove; sapi.Event.PlayerDeath -= Death;
            foreach (var hunt in hunts.Values) hunt.Self.Stats.Remove("walkspeed", Stat);
        }
        if (capi != null) capi.Event.LeaveWorld -= ClearClient;
        hunts.Clear(); ClearClient(); base.Dispose();
    }
}
