using System;
using System.Collections.Generic;
using ProtoBuf;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace rfmechanics;

[ProtoContract]
public sealed class RaceFeedbackNotice
{
    [ProtoMember(1)] public long EntityId;
    [ProtoMember(2)] public string Key = "";
    [ProtoMember(3)] public int Race;
}

public sealed class RaceFeedbackModSystem : ModSystem
{
    private const string Channel = "rfmechanics:feedback-v1";
    private ICoreClientAPI? capi;
    private ICoreServerAPI? sapi;
    private IServerNetworkChannel? server;
    private RaceFeedbackHud? hud;
    private long clientTick, serverTick, localEntity, lastShow = -100000;

    private long lastHalflingShow = -100000L;
    private PlayerRace localRace;
    private int lastPriority, smellRevision = -1;
    private string lastGroup = "";
    private bool? clamber, watch, stonebrace;

    private bool? bog;
    private bool discovered, concentrated;
    private readonly Dictionary<string, long> shown = new();
    private readonly Dictionary<string, State> states = new();

    private sealed class State
    {
        internal long Entity;
        internal PlayerRace Race;
        internal int Depth;
        internal bool Aura, Frenzy;
        internal double TreeSince = -1, TunnelSince = -1;
        internal bool TreeNotified, TunnelNotified;
    }

    public override void Start(ICoreAPI api) => api.Network.RegisterChannel(Channel).RegisterMessageType<RaceFeedbackNotice>();
    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        api.Network.GetChannel(Channel).SetMessageHandler<RaceFeedbackNotice>(notice => {
            var self = api.World.Player?.Entity;
            if (HasBehaviorState(self) && self?.EntityId == notice.EntityId && (int)(self.GetBehavior<PlayerRaceBehavior>()?.Race ?? PlayerRace.None) == notice.Race)
                Show(notice.Key);
        });
        clientTick = api.Event.RegisterGameTickListener(ClientTick, 100);
        api.Event.LeaveWorld += ClearClient;
    }
    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api; server = api.Network.GetChannel(Channel);
        serverTick = api.Event.RegisterGameTickListener(ServerTick, 500);
        api.Event.PlayerDisconnect += Remove;
        api.Event.PlayerDeath += Death;
        api.Event.DidBreakBlock += Mined;
    }
    internal static void Send(Entity entity, string key)
    {
        if (!HasBehaviorState(entity) || entity.World.Side != EnumAppSide.Server || entity is not EntityPlayer player) return;
        var system = entity.Api.ModLoader.GetModSystem<RaceFeedbackModSystem>();
        if (entity.World.PlayerByUid(player.PlayerUID) is IServerPlayer recipient)
            system.server?.SendPacket(new RaceFeedbackNotice { EntityId = entity.EntityId, Key = key,
                Race = (int)(entity.GetBehavior<PlayerRaceBehavior>()?.Race ?? PlayerRace.None) }, recipient);
    }
    internal static void Local(ICoreClientAPI api, string key) => api.ModLoader.GetModSystem<RaceFeedbackModSystem>().Show(key);

    // Stance replies can also be lifecycle resets. Only actual transitions are acknowledged.
    internal void Clamber(bool active)
    {
        EnsureClientIdentity();
        if (clamber == active) return;
        clamber = active; Show(active ? "clamber-on" : "clamber-off");
    }
    internal void Watch(bool active)
    {
        EnsureClientIdentity();
        if (watch == active || watch == null && !active) { watch = active; return; }
        watch = active; discovered = false;
        Show(active ? "watch-on" : "watch-off");
    }

    internal void Stonebrace(bool active, bool refused, int band)
    {
        EnsureClientIdentity();
        if (refused)
        {
            stonebrace = false;
            Show("stonebrace-sunlit");
            return;
        }
        if (stonebrace == active || (!stonebrace.HasValue && !active))
        {
            stonebrace = active;
            return;
        }
        stonebrace = active;
        Show((!active) ? "stonebrace-off" : (band switch
        {
            2 => "stonebrace-on-deep", 
            1 => "stonebrace-on-shallow", 
            _ => "stonebrace-on", 
        }));
    }

    internal void Bog(bool active)
    {
        EnsureClientIdentity();
        if (bog == active || (!bog.HasValue && !active))
        {
            bog = active;
            return;
        }
        bog = active;
        Show(active ? "bog-on" : "bog-off");
    }
    internal void Discovered()
    {
        EnsureClientIdentity();
        if (watch != true || discovered) return;
        // Retry on a later legitimate glimpse if another line is still being read.
        discovered = Show("watch-discovered");
    }
    internal void Smell(bool active)
    {
        EnsureClientIdentity(); concentrated = false; smellRevision = OrcSmellShared.StanceRevision;
        Show(active ? "smell-on" : "smell-off");
    }
    private void EnsureClientIdentity()
    {
        var self = capi?.World.Player?.Entity;
        if (!HasBehaviorState(self)) { ClearClient(); return; }
        var race = self!.GetBehavior<PlayerRaceBehavior>()?.Race ?? PlayerRace.None;
        if (self?.Alive != true || self.EntityId != localEntity || race != localRace)
        {
            ClearClient(); localEntity = self?.EntityId ?? 0; localRace = race;
        }
    }
    private void ClearClient()
    {
        hud?.Dispose();
        hud = null;
        shown.Clear();
        lastShow = (lastHalflingShow = -100000L);
        lastPriority = 0;
        lastGroup = "";
        clamber = (watch = (stonebrace = (bog = null)));
        discovered = (concentrated = false);
        smellRevision = -1;
        localEntity = 0L;
        localRace = PlayerRace.None;
    }
    private void ClientTick(float dt)
    {
        EnsureClientIdentity();
        if (capi == null || localRace != PlayerRace.Orc) return;
        if (smellRevision != OrcSmellShared.StanceRevision)
        { smellRevision = OrcSmellShared.StanceRevision; concentrated = false; }
        if (!concentrated && OrcSmellShared.FocusActive && OrcSmellShared.Quality >= 0.995f)
            concentrated = Show("smell-focused");
    }
    private bool Show(string key)
    {
        if (capi != null)
        {
            RFMechanicsConfig? config = RFMechanicsModSystem.Config;
            if (config != null && config.EnableRacialFeedback)
            {
                EnsureClientIdentity();
                EntityPlayer entityPlayer = capi.World.Player?.Entity;
                if (entityPlayer == null || !entityPlayer.Alive || localRace == PlayerRace.None)
                {
                    return false;
                }
                (PlayerRace, int, int) tuple = Spec(key);
                if (tuple.Item1 != localRace)
                {
                    return false;
                }
                long elapsedMilliseconds = capi.World.ElapsedMilliseconds;
                bool flag = tuple.Item2 == 3;
                if (!flag && shown.TryGetValue(key, out var value) && elapsedMilliseconds - value < tuple.Item3 * 1000)
                {
                    return false;
                }
                if (RaceFeedbackRules.HeldByShownLine(elapsedMilliseconds - lastShow, tuple.Item2, lastPriority, flag, RaceFeedbackRules.IsKeyReply(key)))
                {
                    return false;
                }
                bool flag2 = key.StartsWith("halfling-");
                if (flag2 && elapsedMilliseconds - lastHalflingShow < 60000)
                {
                    return false;
                }
                if (flag && lastGroup == key && elapsedMilliseconds - lastShow < 1000)
                {
                    return false;
                }
                string key2;
                if (key.StartsWith("clamber-"))
                {
                    key2 = "rfmechanics:" + key;
                }
                else
                {
                    key2 = (key.StartsWith("stonebrace-") ? ("rfmechanics:dwarf-" + key) : ("rfmechanics:feedback-" + key));
                }
                if (hud == null)
                {
                    hud = new RaceFeedbackHud(capi);
                }
                hud.Show(Lang.Get(key2), entityPlayer.EntityId, localRace);
                lastShow = elapsedMilliseconds;
                lastPriority = tuple.Item2;
                lastGroup = key;
                shown[key] = elapsedMilliseconds;
                if (flag2)
                {
                    lastHalflingShow = elapsedMilliseconds;
                }
                return true;
            }
        }
        return false;
    }
    private static (PlayerRace Race, int Priority, int Cooldown) Spec(string key)
    {
        switch (key)
        {
        case "clamber-on":
        case "clamber-off":
            return (Race: PlayerRace.Goblin, Priority: 3, Cooldown: 0);
        case "spit-empty":
        case "spit-coated":
        case "rot-spit":
        case "spit-repaired":
        case "spit-last":
        case "spit-full":
        case "spit-invalid":
            return (Race: PlayerRace.Goblin, Priority: 2, Cooldown: 5);
        case "spit-still-coated":
            return (Race: PlayerRace.Goblin, Priority: 2, Cooldown: 5);
        case "miasma-off":
        case "miasma-on":
        case "tunnel":
            return (Race: PlayerRace.Goblin, Priority: 1, Cooldown: 120);
        case "watch-on":
        case "watch-off":
            return (Race: PlayerRace.Elf, Priority: 3, Cooldown: 0);
        case "watch-discovered":
            return (Race: PlayerRace.Elf, Priority: 1, Cooldown: 0);
        case "woodland":
            return (Race: PlayerRace.Elf, Priority: 1, Cooldown: 120);
        case "depth-1":
        case "depth-2":
        case "depth-3":
            return (Race: PlayerRace.Dwarf, Priority: 1, Cooldown: 120);
        case "stonebrace-on":
        case "stonebrace-sunlit":
        case "stonebrace-on-deep":
        case "stonebrace-on-shallow":
        case "stonebrace-off":
            return (Race: PlayerRace.Dwarf, Priority: 3, Cooldown: 0);
        case "smell-on":
        case "smell-off":
            return (Race: PlayerRace.Orc, Priority: 3, Cooldown: 0);
        case "smell-focused":
            return (Race: PlayerRace.Orc, Priority: 1, Cooldown: 0);
        case "blood":
            return (Race: PlayerRace.Orc, Priority: 2, Cooldown: 15);
        case "rend-stale":
        case "rend-empty":
        case "rend-again":
        case "rend-toobig":
            return (Race: PlayerRace.Orc, Priority: 2, Cooldown: 3);
        case "gnome-walls-far":
            return (Race: PlayerRace.Gnome, Priority: 2, Cooldown: 3);
        case "frenzy-off":
        case "frenzy-on":
        case "burn":
            return (Race: PlayerRace.Orc, Priority: 1, Cooldown: 60);
        case "bog-on":
        case "bog-off":
            return (Race: PlayerRace.Frog, Priority: 3, Cooldown: 0);
        case "leap-thirsty":
            return (Race: PlayerRace.Frog, Priority: 2, Cooldown: 5);
        case "halfling-fed":
        case "halfling-wellfed":
        case "halfling-hungry":
            return (Race: PlayerRace.Halfling, Priority: 1, Cooldown: 60);
        case "halfling-loud-feet":
        case "halfling-quiet-feet":
            return (Race: PlayerRace.Halfling, Priority: 1, Cooldown: 60);
        case "halfling-hearth":
            return (Race: PlayerRace.Halfling, Priority: 1, Cooldown: 300);
        default:
            return (Race: PlayerRace.None, Priority: 0, Cooldown: 0);
        }
    }

    private void Remove(IServerPlayer player) => states.Remove(player.PlayerUID);
    private void Death(IServerPlayer player, DamageSource _) => Remove(player);

    // Online players can be visible during delayed spawn before Entity.Initialize.
    // GetBehavior dereferences SidedProperties; Alive alone does not make it safe.
    internal static bool HasBehaviorState(Entity? entity) =>
        entity?.World != null && entity.Api != null && entity.SidedProperties?.Behaviors != null;

    private State? GetState(IServerPlayer player)
    {
        var e = player.Entity;
        if (!HasBehaviorState(e) || !e.Alive) { Remove(player); return null; }
        var race = e.GetBehavior<PlayerRaceBehavior>()?.Race ?? PlayerRace.None;
        if (!states.TryGetValue(player.PlayerUID, out var state) || state.Entity != e.EntityId || state.Race != race)
        {
            state = new State { Entity = e.EntityId, Race = race,
                Aura = GoblinRotAuraState.ReadVisual(e).Active,
                Frenzy = FrenzyBehavior.CurrentSpeedBonus(e) >= 0.03 };
            states[player.PlayerUID] = state;
        }
        return state;
    }
    private void ServerTick(float dt)
    {
        if (sapi == null) return;
        double now = sapi.World.ElapsedMilliseconds / 1000.0;
        foreach (var online in sapi.World.AllOnlinePlayers)
        {
            if (online is not IServerPlayer player) continue;
            var e = player.Entity;
            var s = GetState(player);
            if (s == null) continue;
            if (s.Race == PlayerRace.Goblin)
            {
                bool aura = GoblinRotAuraState.ReadVisual(e).Active;
                if (aura != s.Aura) { Send(e, aura ? "miasma-on" : "miasma-off"); s.Aura = aura; }
                Sustained(e, Stat(e, "tunneling") > 0.001, now, ref s.TunnelSince, ref s.TunnelNotified, "tunnel");
            }
            if (s.Race == PlayerRace.Elf)
                Sustained(e, Stat(e, "treeproximity") >= 0.04, now, ref s.TreeSince, ref s.TreeNotified, "woodland");
            if (s.Race == PlayerRace.Orc)
            {
                float bonus = FrenzyBehavior.CurrentSpeedBonus(e);
                bool frenzy = s.Frenzy ? bonus > 0.01 : bonus >= 0.03;
                if (frenzy != s.Frenzy) { Send(e, frenzy ? "frenzy-on" : "frenzy-off"); s.Frenzy = frenzy; }
            }
        }
    }
    private static float Stat(Entity e, string source) => e.Stats["walkspeed"].ValuesByKey.TryGetValue(source, out var v) ? v.Value : 0;
    private static void Sustained(Entity e, bool active, double now, ref double since, ref bool notified, string key)
    {
        if (!active) { since = -1; notified = false; return; }
        if (since < 0) since = now;
        if (!notified && now - since >= 4) { Send(e, key); notified = true; }
    }
    private void Mined(IServerPlayer player, int oldId, BlockSelection selection)
    {
        if (sapi == null)
        {
            return;
        }
        RFMechanicsConfig? config = RFMechanicsModSystem.Config;
        if (config == null || !config.EnableMiningCurve)
        {
            return;
        }
        State state = GetState(player);
        if (state == null || state.Race != PlayerRace.Dwarf)
        {
            return;
        }
        EnumBlockMaterial blockMaterial = sapi.World.GetBlock(oldId).BlockMaterial;
        if (blockMaterial == EnumBlockMaterial.Ore || blockMaterial == EnumBlockMaterial.Stone)
        {
            int num = OrcMetabolismFeedbackRules.DepthBand(RFMechanicsModSystem.ComputeDepthFrac(sapi.World.BlockAccessor, selection.Position));
            if (num > state.Depth)
            {
                state.Depth = num;
                Send(player.Entity, "depth-" + num);
            }
        }
    }
    public override void Dispose()
    {
        if (capi != null) { capi.Event.UnregisterGameTickListener(clientTick); capi.Event.LeaveWorld -= ClearClient; }
        if (sapi != null) {
            sapi.Event.UnregisterGameTickListener(serverTick); sapi.Event.PlayerDisconnect -= Remove;
            sapi.Event.PlayerDeath -= Death; sapi.Event.DidBreakBlock -= Mined;
        }
        ClearClient(); states.Clear(); base.Dispose();
    }
}
