using System;
using System.Globalization;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.API.Util;

namespace rfmechanics;

public sealed class OrcBiggest : ModSystem
{
    private sealed class ClaimAttempt
    {
        public long AtMs;

        public string Who = "";

        public string Prey = "";

        public double Volume;

        public int Outcome;

        public string HolderName = "";
    }

    internal const string SaveKey = "rfmechanics:orc-biggest";

    private const int KeepTickMs = 5000;

    private const int AbsenceTickMs = 3600000;

    private const long SoonMs = 5000L;

    private ICoreServerAPI? sapi;

    private OrcRendModSystem? rend;

    private OrcBiggestHolder? holder;

    private ClaimAttempt? lastAttempt;

    private long lastKeepTickMs;

    public override bool ShouldLoad(EnumAppSide side)
    {
        return side == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        rend = api.ModLoader.GetModSystem<OrcRendModSystem>();
        if (rend != null)
        {
            rend.Rent += OnRent;
        }
        api.Event.SaveGameLoaded += Load;
        api.Event.GameWorldSave += Store;
        api.Event.PlayerNowPlaying += Login;
        api.Event.PlayerDisconnect += Logout;
        lastKeepTickMs = api.World.ElapsedMilliseconds;
        api.Event.RegisterGameTickListener(KeepTick, 5000);
        api.Event.RegisterGameTickListener((float _) =>
        {
            CheckAbsence(restampOnline: true);
        }, 3600000);
    }

    public override void Dispose()
    {
        if (rend != null)
        {
            rend.Rent -= OnRent;
        }
    }

    private static RFMechanicsConfig? Enabled()
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null || !config.EnableOrcBiggest)
        {
            return null;
        }
        return config;
    }

    private void Load()
    {
        holder = null;
        byte[] data = sapi.WorldManager.SaveGame.GetData("rfmechanics:orc-biggest");
        if (data != null && data.Length != 0)
        {
            try
            {
                holder = SerializerUtil.Deserialize<OrcBiggestHolder>(data);
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[rfmechanics] Da Biggest holder unreadable, title left free: {0}", ex);
            }
            if (holder != null && string.IsNullOrEmpty(holder.Uid))
            {
                holder = null;
            }
        }
        CheckAbsence(restampOnline: false);
    }

    private void Store()
    {
        sapi?.WorldManager.SaveGame.StoreData("rfmechanics:orc-biggest", (holder == null) ? Array.Empty<byte>() : SerializerUtil.Serialize(holder));
    }

    private IServerPlayer? Online(string uid)
    {
        if (!(sapi.World.PlayerByUid(uid) is IServerPlayer { ConnectionState: EnumClientState.Playing, Entity: not null } serverPlayer))
        {
            return null;
        }
        return serverPlayer;
    }

    private static void Mark(EntityPlayer? entity, bool biggest)
    {
        if (entity != null)
        {
            if (biggest)
            {
                entity.WatchedAttributes.SetBool("rf-orc-biggest", value: true);
            }
            else if (entity.WatchedAttributes.GetBool("rf-orc-biggest"))
            {
                entity.WatchedAttributes.SetBool("rf-orc-biggest", value: false);
            }
        }
    }

    private void Remember(Entity? entity)
    {
        if (holder != null && entity != null)
        {
            holder.HasPos = true;
            holder.X = entity.Pos.X;
            holder.Y = entity.Pos.Y;
            holder.Z = entity.Pos.Z;
        }
    }

    private void Login(IServerPlayer player)
    {
        RFMechanicsConfig rFMechanicsConfig = Enabled();
        bool flag = rFMechanicsConfig != null && holder != null && holder.Uid == player.PlayerUID;
        if (flag && OrcBiggestRules.AbsenceLapsed(holderOnline: false, holder.LastLoginUtcMs, OrcState.NowMs, rFMechanicsConfig.OrcBiggestAbsenceDays))
        {
            Remember(player.Entity);
            Free();
            flag = false;
        }
        else if (flag)
        {
            holder.LastLoginUtcMs = OrcState.NowMs;
            Remember(player.Entity);
            Store();
        }
        Mark(player.Entity, flag);
    }

    private void Logout(IServerPlayer player)
    {
        if (holder != null && !(holder.Uid != player.PlayerUID))
        {
            Remember(player.Entity);
            Store();
        }
    }

    private void OnRent(EntityPlayer orc, Entity carcass, double scale)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config != null)
        {
            Vec2f collisionBoxSize = carcass.Properties.CollisionBoxSize;
            double num = OrcRendRules.BodyVolume(collisionBoxSize.X, collisionBoxSize.Y);
            bool flag = holder != null;
            int num2 = OrcBiggestRules.ClaimOutcome(config.EnableOrcBiggest, OrcFists.IsOrc(orc, config), OrcFists.Band(orc, config), MatchesCode(carcass.Code, config.OrcBiggestPreyCodes), num, config.OrcBiggestPreyMinVolume, flag, flag && holder.Uid == orc.PlayerUID);
            lastAttempt = new ClaimAttempt
            {
                AtMs = OrcState.NowMs,
                Who = (orc.Player?.PlayerName ?? orc.PlayerUID),
                Prey = carcass.Code.ToShortString(),
                Volume = num,
                Outcome = num2,
                HolderName = ((num2 == 6) ? HolderName() : "")
            };
            switch (num2)
            {
            case 2:
                holder.KeepOnlineMs = 0L;
                Remember(orc);
                Store();
                break;
            case 1:
                Claim(orc);
                break;
            }
        }
    }

    private static bool MatchesCode(AssetLocation? code, string[]? patterns)
    {
        if (code == null || patterns == null)
        {
            return false;
        }
        foreach (string text in patterns)
        {
            if (!string.IsNullOrEmpty(text) && WildcardUtil.Match(new AssetLocation(text), code))
            {
                return true;
            }
        }
        return false;
    }

    private string HolderName()
    {
        string text;
        if (holder != null)
        {
            text = sapi.PlayerData.GetPlayerDataByUid(holder.Uid)?.LastKnownPlayername;
            if (text == null)
            {
                return holder.Uid;
            }
        }
        else
        {
            text = "";
        }
        return text;
    }

    private void KeepTick(float dt)
    {
        long elapsedMilliseconds = sapi.World.ElapsedMilliseconds;
        long elapsedMs = elapsedMilliseconds - lastKeepTickMs;
        lastKeepTickMs = elapsedMilliseconds;
        RFMechanicsConfig rFMechanicsConfig = Enabled();
        if (rFMechanicsConfig == null || holder == null)
        {
            return;
        }
        IServerPlayer serverPlayer = Online(holder.Uid);
        holder.KeepOnlineMs = OrcBiggestRules.Accrue(holder.KeepOnlineMs, serverPlayer != null, elapsedMs);
        if (serverPlayer != null)
        {
            Remember(serverPlayer.Entity);
            if (OrcBiggestRules.KeepLapsed(holder.KeepOnlineMs, rFMechanicsConfig.OrcBiggestKeepOnlineHours))
            {
                Free();
            }
        }
    }

    private void CheckAbsence(bool restampOnline)
    {
        RFMechanicsConfig rFMechanicsConfig = Enabled();
        if (rFMechanicsConfig != null && holder != null)
        {
            bool flag = Online(holder.Uid) != null;
            if (flag & restampOnline)
            {
                holder.LastLoginUtcMs = OrcState.NowMs;
                Store();
            }
            else if (OrcBiggestRules.AbsenceLapsed(flag, holder.LastLoginUtcMs, OrcState.NowMs, rFMechanicsConfig.OrcBiggestAbsenceDays))
            {
                Free();
            }
        }
    }

    private void Claim(EntityPlayer orc)
    {
        if (holder != null)
        {
            Mark(Online(holder.Uid)?.Entity, biggest: false);
        }
        long nowMs = OrcState.NowMs;
        holder = new OrcBiggestHolder
        {
            Uid = orc.PlayerUID,
            ClaimedUtcMs = nowMs,
            LastLoginUtcMs = nowMs
        };
        Remember(orc);
        Mark(orc, biggest: true);
        Store();
        Roar(orc.Pos.XYZ);
    }

    private void Free()
    {
        if (holder != null)
        {
            OrcBiggestHolder orcBiggestHolder = holder;
            holder = null;
            Mark(Online(orcBiggestHolder.Uid)?.Entity, biggest: false);
            Store();
            if (orcBiggestHolder.HasPos)
            {
                Roar(new Vec3d(orcBiggestHolder.X, orcBiggestHolder.Y, orcBiggestHolder.Z));
            }
        }
    }

    private void Roar(Vec3d at)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (sapi == null || config == null)
        {
            return;
        }
        OrcRoar.PlayFarToAllOrcs(sapi, at, 3);
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        for (int i = 0; i < allOnlinePlayers.Length; i++)
        {
            if (allOnlinePlayers[i] is IServerPlayer { Entity: not null } serverPlayer && RaceTraits.HasTrait(serverPlayer, config.OrcTraitCode))
            {
                double distance = serverPlayer.Entity.Pos.XYZ.DistanceTo(at);
                if (OrcRoarRules.Listener(isOrc: true, distance, config.OrcRoarNearRange, config.OrcRoarFarRange) != 2)
                {
                    OrcRoar.SendFar(sapi, serverPlayer, at, 3);
                }
            }
        }
    }

    internal string Show()
    {
        RFMechanicsConfig rFMechanicsConfig = RFMechanicsModSystem.Config ?? new RFMechanicsConfig();
        string text = (rFMechanicsConfig.EnableOrcBiggest ? "" : " (EnableOrcBiggest is false)");
        if (holder == null)
        {
            return "No one holds Da Biggest." + text;
        }
        string text2 = HolderName();
        CultureInfo invariantCulture = CultureInfo.InvariantCulture;
        string text3 = DateTimeOffset.FromUnixTimeMilliseconds(holder.ClaimedUtcMs).UtcDateTime.ToString("yyyy-MM-dd HH:mm 'UTC'", invariantCulture);
        string text4 = DateTimeOffset.FromUnixTimeMilliseconds(holder.LastLoginUtcMs).UtcDateTime.ToString("yyyy-MM-dd HH:mm 'UTC'", invariantCulture);
        string text5 = ((double)holder.KeepOnlineMs / 3600000.0).ToString("0.##", invariantCulture) + " of " + rFMechanicsConfig.OrcBiggestKeepOnlineHours.ToString("0.##", invariantCulture);
        return "Da Biggest: " + text2 + ((Online(holder.Uid) != null) ? " (online)" : " (offline)") + ", claimed " + text3 + ", online hours since last qualifying Rend " + text5 + ", last login " + text4 + "." + text;
    }

    internal string Why()
    {
        string text = ((RFMechanicsModSystem.Config ?? new RFMechanicsConfig()).EnableOrcBiggest ? "" : " (EnableOrcBiggest is false)");
        string text2 = ((holder == null) ? "Holder: none." : ("Holder: " + HolderName() + ((Online(holder.Uid) != null) ? " (online)." : " (offline).")));
        ClaimAttempt claimAttempt = lastAttempt;
        if (claimAttempt == null)
        {
            return text2 + text + " No Orc Rend has reached Da Biggest since the server started.";
        }
        CultureInfo invariantCulture = CultureInfo.InvariantCulture;
        string text3 = DateTimeOffset.FromUnixTimeMilliseconds(claimAttempt.AtMs).UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss 'UTC'", invariantCulture);
        string text4 = OrcBiggestRules.OutcomeLabel(claimAttempt.Outcome) + ((claimAttempt.Outcome == 6) ? (": " + claimAttempt.HolderName) : "");
        return text2 + text + " Last claim attempt: " + text3 + ", " + claimAttempt.Who + ", prey " + claimAttempt.Prey + ", volume " + claimAttempt.Volume.ToString("0.00", invariantCulture) + ", outcome: " + text4 + ".";
    }

    internal bool Clear()
    {
        if (holder == null)
        {
            return false;
        }
        string uid = holder.Uid;
        Free();
        SnapSize(Online(uid)?.Entity);
        return true;
    }

    private static void SnapSize(EntityPlayer? entity)
    {
        entity?.GetBehavior<BandBehavior>()?.SnapSize();
    }

    internal string? Set(IServerPlayer target)
    {
        RFMechanicsConfig rFMechanicsConfig = Enabled();
        if (rFMechanicsConfig == null)
        {
            return "EnableOrcBiggest is false.";
        }
        if (target.Entity == null || !OrcFists.IsOrc(target.Entity, rFMechanicsConfig))
        {
            return target.PlayerName + " is not an Orc.";
        }
        if (holder != null && holder.Uid == target.PlayerUID)
        {
            return target.PlayerName + " already holds Da Biggest.";
        }
        Claim(target.Entity);
        SnapSize(target.Entity);
        return null;
    }

    internal string? KeepSoon()
    {
        RFMechanicsConfig rFMechanicsConfig = Enabled();
        if (rFMechanicsConfig == null || holder == null)
        {
            return "No one holds Da Biggest.";
        }
        holder.KeepOnlineMs = Math.Max(0L, OrcBiggestRules.KeepMs(rFMechanicsConfig.OrcBiggestKeepOnlineHours) - 5000);
        Store();
        return null;
    }

    internal string? AbsenceSoon()
    {
        RFMechanicsConfig rFMechanicsConfig = Enabled();
        if (rFMechanicsConfig == null || holder == null)
        {
            return "No one holds Da Biggest.";
        }
        holder.LastLoginUtcMs = OrcState.NowMs - OrcBiggestRules.AbsenceMs(rFMechanicsConfig.OrcBiggestAbsenceDays) + 5000;
        Store();
        sapi.Event.RegisterCallback((float _) =>
        {
            CheckAbsence(restampOnline: false);
        }, 6000);
        return null;
    }
}
