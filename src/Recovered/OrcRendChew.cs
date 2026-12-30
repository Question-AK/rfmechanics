using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

internal sealed class OrcRendChew
{
    private sealed class Playing
    {
        public ILoadedSound Sound;

        public double Seconds;
    }

    private const string Channel = "rfmechanics:orc-rend-chew-v1";

    private const int TickMs = 50;

    private readonly Dictionary<long, Playing> playing = new Dictionary<long, Playing>();

    private readonly List<ILoadedSound> fading = new List<ILoadedSound>();

    private readonly List<long> expired = new List<long>();

    private ICoreClientAPI? capi;

    private ICoreServerAPI? sapi;

    private IClientNetworkChannel? client;

    private IServerNetworkChannel? server;

    private long tick;

    private long ownId;

    internal static void Register(ICoreAPI api)
    {
        api.Network.RegisterChannel("rfmechanics:orc-rend-chew-v1").RegisterMessageType<OrcRendChewMessage>();
    }

    internal void Init(ICoreClientAPI api)
    {
        capi = api;
        client = api.Network.GetChannel("rfmechanics:orc-rend-chew-v1");
        client.SetMessageHandler<OrcRendChewMessage>(OnClientMessage);
        tick = api.Event.RegisterGameTickListener(Tick, 50);
        api.Event.LeaveWorld += StopAll;
    }

    internal void Init(ICoreServerAPI api)
    {
        sapi = api;
        server = api.Network.GetChannel("rfmechanics:orc-rend-chew-v1");
        server.SetMessageHandler<OrcRendChewMessage>(Relay);
    }

    internal void Begin(EntityPlayer self)
    {
        if (capi != null && client != null)
        {
            RFMechanicsConfig? config = RFMechanicsModSystem.Config;
            if (config != null && config.EnableOrcRendChew && StartSound(self))
            {
                ownId = self.EntityId;
                client.SendPacket(new OrcRendChewMessage
                {
                    EntityId = ownId,
                    Start = true
                });
            }
        }
    }

    internal void End()
    {
        if (ownId != 0L && client != null)
        {
            Stop(ownId, fade: true);
            ownId = 0L;
            client.SendPacket(new OrcRendChewMessage
            {
                Start = false
            });
        }
    }

    private void OnClientMessage(OrcRendChewMessage message)
    {
        if (capi == null || message.EntityId == capi.World.Player?.Entity?.EntityId)
        {
            return;
        }
        if (!message.Start)
        {
            Stop(message.EntityId, fade: true);
            return;
        }
        Entity entityById = capi.World.GetEntityById(message.EntityId);
        if (entityById != null)
        {
            RFMechanicsConfig? config = RFMechanicsModSystem.Config;
            if (config != null && config.EnableOrcRendChew)
            {
                StartSound(entityById);
            }
        }
    }

    private bool StartSound(Entity orc)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        float num = ((config == null) ? 0f : ((float)OrcRendChewRules.Volume(config.OrcRendChewVolume)));
        if (config == null || num <= 0f || string.IsNullOrEmpty(config.OrcRendChewSound))
        {
            return false;
        }
        Stop(orc.EntityId, fade: true);
        ILoadedSound loadedSound = capi.World.LoadSound(new SoundParams
        {
            Location = new AssetLocation(config.OrcRendChewSound),
            Position = MouthAt(orc),
            Volume = num,
            Pitch = (float)OrcRendChewRules.Pitch(config.OrcRendChewPitch),
            ShouldLoop = false,
            DisposeOnFinish = false,
            Range = (float)OrcRendChewRules.Range(config.OrcRendChewRange)
        });
        if (loadedSound == null)
        {
            return false;
        }
        loadedSound.Start();
        playing[orc.EntityId] = new Playing
        {
            Sound = loadedSound
        };
        return true;
    }

    private static Vec3f MouthAt(Entity orc)
    {
        return new Vec3f((float)orc.Pos.X, (float)(orc.Pos.Y + ((orc is EntityPlayer entityPlayer) ? entityPlayer.LocalEyePos.Y : 1.0)), (float)orc.Pos.Z);
    }

    private void Tick(float dt)
    {
        if (capi == null)
        {
            return;
        }
        double holdSeconds = RFMechanicsModSystem.Config?.RendHoldSeconds ?? 1.5;
        expired.Clear();
        foreach (KeyValuePair<long, Playing> item in playing)
        {
            item.Value.Seconds += dt;
            Entity entityById = capi.World.GetEntityById(item.Key);
            if (entityById == null || OrcRendChewRules.TimedOut(item.Value.Seconds, holdSeconds))
            {
                expired.Add(item.Key);
            }
            else
            {
                item.Value.Sound.SetPosition(MouthAt(entityById));
            }
        }
        foreach (long item2 in expired)
        {
            Stop(item2, fade: true);
        }
        for (int num = fading.Count - 1; num >= 0; num--)
        {
            if (fading[num].HasStopped)
            {
                fading[num].Dispose();
                fading.RemoveAt(num);
            }
        }
    }

    private void Stop(long id, bool fade)
    {
        if (playing.Remove(id, out Playing value))
        {
            double num = OrcRendChewRules.FadeSeconds(RFMechanicsModSystem.Config?.OrcRendChewFadeSeconds ?? 0.3);
            if (fade && num > 0.0)
            {
                value.Sound.FadeOutAndStop((float)num);
                fading.Add(value.Sound);
            }
            else
            {
                value.Sound.Stop();
                value.Sound.Dispose();
            }
        }
    }

    private void StopAll()
    {
        expired.Clear();
        expired.AddRange(playing.Keys);
        foreach (long item in expired)
        {
            Stop(item, fade: false);
        }
        foreach (ILoadedSound item2 in fading)
        {
            item2.Stop();
            item2.Dispose();
        }
        fading.Clear();
        ownId = 0L;
    }

    private void Relay(IServerPlayer from, OrcRendChewMessage message)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        EntityPlayer entity = from.Entity;
        if (sapi == null || server == null || config == null || !config.EnableOrcRendChew || !config.EnableRend || entity == null)
        {
            return;
        }
        if (message.Start)
        {
            if (!entity.Alive || !RaceFeedbackModSystem.HasBehaviorState(entity))
            {
                return;
            }
            PlayerRaceBehavior? behavior = entity.GetBehavior<PlayerRaceBehavior>();
            if (behavior == null || behavior.Race != PlayerRace.Orc)
            {
                return;
            }
        }
        OrcRendChewMessage message2 = new OrcRendChewMessage
        {
            EntityId = entity.EntityId,
            Start = message.Start
        };
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        foreach (IPlayer player in allOnlinePlayers)
        {
            if (player is IServerPlayer serverPlayer && !(player.PlayerUID == from.PlayerUID) && player.Entity != null && player.Entity.Pos.Dimension == entity.Pos.Dimension && OrcRendChewRules.InRange(player.Entity.Pos.X - entity.Pos.X, player.Entity.Pos.Y - entity.Pos.Y, player.Entity.Pos.Z - entity.Pos.Z, config.OrcRendChewRange))
            {
                server.SendPacket(message2, serverPlayer);
            }
        }
    }

    internal void Dispose()
    {
        if (capi != null)
        {
            capi.Event.UnregisterGameTickListener(tick);
            capi.Event.LeaveWorld -= StopAll;
        }
        StopAll();
    }
}
