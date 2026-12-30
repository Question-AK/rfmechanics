using System;
using System.Collections.Generic;
using System.Diagnostics;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace rfmechanics;

public sealed class DwarfCreakModSystem : ModSystem
{
    private struct Seen
    {
        public double Instability;

        public double CachedAt;

        public double LastSeen;
    }

    private const string Channel = "rfmechanics:dwarf-creak-v1";

    private const int TickMs = 1000;

    private const int FadeTickMs = 50;

    private const double TickSlackSeconds = 0.1;

    private const float SoundRange = 16f;

    private const int MaxScanRadius = 3;

    private const int MaxColumns = 49;

    private const double StillEpsilonBlocks = 0.05;

    private static readonly AssetLocation CreakSound = new AssetLocation("game", "sounds/block/quern");

    private readonly Dictionary<(int X, int Y, int Z, int Dim), Seen> seen = new Dictionary<(int, int, int, int), Seen>();

    private readonly List<(int X, int Y, int Z, int Dim)> expired = new List<(int, int, int, int)>();

    private readonly double[] columnInstability = new double[49];

    private readonly BlockPos?[] columnPos = new BlockPos[49];

    private ICoreClientAPI? capi;

    private RFMechanicsConfig serverConfig = new RFMechanicsConfig();

    private DwarfCreakSettings? received;

    private double sinceCheck;

    private double stillSeconds;

    private double lastX;

    private double lastZ;

    private bool hasLastPos;

    private bool disabled;

    private double pitch = 0.85;

    private double maxVolume = 0.9;

    private double fadeMs = 300.0;

    private bool logCost;

    private ILoadedSound? loop;

    private Vec3f loopAt = new Vec3f();

    private bool loopMoved;

    private double targetVolume;

    private double currentVolume;

    public override void Start(ICoreAPI api)
    {
        base.Start(api);
        api.Network.RegisterChannel("rfmechanics:dwarf-creak-v1").RegisterMessageType<DwarfCreakSettings>();
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        base.StartServerSide(api);
        try
        {
            serverConfig = api.LoadModConfig<RFMechanicsConfig>("rfmechanics.json") ?? new RFMechanicsConfig();
        }
        catch (Exception ex)
        {
            api.Logger.Warning("[rfmechanics] Cave-in creak sync using defaults: {0}", ex.Message);
        }
        api.Event.PlayerNowPlaying += (IServerPlayer player) =>
        {
            api.Network.GetChannel("rfmechanics:dwarf-creak-v1").SendPacket(DwarfCreakSettings.From(serverConfig), player);
        };
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        base.StartClientSide(api);
        capi = api;
        try
        {
            RFMechanicsConfig rFMechanicsConfig = api.LoadModConfig<RFMechanicsConfig>("rfmechanics.json") ?? new RFMechanicsConfig();
            pitch = Finite(rFMechanicsConfig.DwarfCreakPitch, 0.85, 0.25, 4.0);
            maxVolume = Finite(rFMechanicsConfig.DwarfCreakMaxVolume, 0.9, 0.0, 1.0);
            fadeMs = Finite(rFMechanicsConfig.DwarfCreakFadeMs, 300.0, 0.0, 5000.0);
            logCost = rFMechanicsConfig.DwarfCreakLogCost;
        }
        catch
        {
        }
        api.Network.GetChannel("rfmechanics:dwarf-creak-v1").SetMessageHandler((DwarfCreakSettings settings) =>
        {
            received = settings;
        });
        api.Event.RegisterGameTickListener(OnTick, 1000);
        api.Event.RegisterGameTickListener(OnFadeTick, 50);
        api.Event.LeaveWorld += OnLeaveWorld;
    }

    private void OnLeaveWorld()
    {
        received = null;
        seen.Clear();
        ResetStill();
        targetVolume = (currentVolume = 0.0);
        StopLoop();
    }

    private void ResetStill()
    {
        stillSeconds = 0.0;
        hasLastPos = false;
    }

    private void Silence()
    {
        targetVolume = 0.0;
        seen.Clear();
    }

    private void OnTick(float dt)
    {
        if (capi == null || disabled || capi.IsGamePaused)
        {
            return;
        }
        RFMechanicsConfig cfg = RFMechanicsModSystem.Config ?? new RFMechanicsConfig();
        DwarfCreakSettings dwarfCreakSettings = received ?? DwarfCreakSettings.From(cfg);
        EntityPlayer entityPlayer = capi.World.Player?.Entity;
        bool stanceHeld = entityPlayer != null && entityPlayer.WatchedAttributes.GetFloat("rfmechanics:stonebrace") > 0f;
        TrackStill(entityPlayer, dt);
        if (dwarfCreakSettings.Enable && entityPlayer != null && entityPlayer.Alive)
        {
            PlayerRaceBehavior? behavior = entityPlayer.GetBehavior<PlayerRaceBehavior>();
            if (behavior != null && behavior.Race == PlayerRace.Dwarf)
            {
                if (capi.World.Config.GetString("caveIns") != "on" || !capi.World.Config.GetBool("allowFallingBlocks"))
                {
                    Silence();
                    return;
                }
                double num = Finite(dwarfCreakSettings.CheckSeconds, 2.0, 0.5, 60.0);
                sinceCheck += dt;
                if (!DwarfCreakRules.MayCreak(stillSeconds, Finite(dwarfCreakSettings.StillSeconds, 2.0, 0.0, 60.0), stanceHeld))
                {
                    targetVolume = 0.0;
                    sinceCheck = num;
                }
                else if (!(sinceCheck + 0.1 < num))
                {
                    sinceCheck = 0.0;
                    try
                    {
                        Check(entityPlayer, dwarfCreakSettings);
                        return;
                    }
                    catch (Exception ex)
                    {
                        disabled = true;
                        Silence();
                        capi.Logger.Warning("[rfmechanics] Cave-in creak disabled: {0}", ex);
                        return;
                    }
                }
                return;
            }
        }
        Silence();
    }

    private void OnFadeTick(float dt)
    {
        if (capi == null)
        {
            return;
        }
        currentVolume = DwarfCreakRules.FadeStep(currentVolume, targetVolume, (double)dt * 1000.0, fadeMs);
        if (currentVolume <= 0.0)
        {
            StopLoop();
            return;
        }
        if (loop == null)
        {
            loop = capi.World.LoadSound(new SoundParams
            {
                Location = CreakSound,
                Position = loopAt.Clone(),
                Pitch = (float)pitch,
                Volume = 0f,
                ShouldLoop = true,
                DisposeOnFinish = false,
                Range = 16f
            });
            loop?.Start();
            loopMoved = false;
        }
        else if (loopMoved)
        {
            loop.SetPosition(loopAt.Clone());
            loopMoved = false;
        }
        loop?.SetVolume((float)currentVolume);
    }

    private void StopLoop()
    {
        if (loop != null)
        {
            loop.Stop();
            loop.Dispose();
            loop = null;
        }
    }

    private void TrackStill(EntityPlayer? self, float dt)
    {
        if (self == null || !self.Alive)
        {
            ResetStill();
            return;
        }
        double x = self.Pos.X;
        double z = self.Pos.Z;
        double num = x - lastX;
        double num2 = z - lastZ;
        bool num3 = !hasLastPos || num * num + num2 * num2 > 0.0025000000000000005;
        lastX = x;
        lastZ = z;
        hasLastPos = true;
        bool flag = num3 || self.Controls.TriesToMove || !self.OnGround || self.Swimming;
        stillSeconds = (flag ? 0.0 : (stillSeconds + (double)dt));
    }

    private void Check(Entity self, DwarfCreakSettings settings)
    {
        IClientWorldAccessor world = capi.World;
        double num = (double)world.ElapsedMilliseconds / 1000.0;
        double num2 = Finite(settings.CacheSeconds, 10.0, 0.0, 600.0);
        double minInstability = Finite(settings.MinInstability, 0.5, 0.0, 1.0);
        int num3 = Math.Clamp(settings.ScanHeight, 1, 16);
        int num4 = Math.Clamp(settings.ScanRadius, 0, 3);
        int num5 = 2 * num4 + 1;
        int num6 = num5 * num5;
        Prune(num, num2);
        int num7 = (int)Math.Floor(self.Pos.X);
        int num8 = (int)Math.Floor(self.Pos.Z);
        int dimension = self.Pos.Dimension;
        int y = (int)Math.Floor(self.Pos.Y + (double)(self.SelectionBox?.Y2 ?? 1.8f)) + 1;
        IBlockAccessor blockAccessor = world.BlockAccessor;
        int num9 = 0;
        long num10 = (logCost ? Stopwatch.GetTimestamp() : 0);
        Array.Fill(columnInstability, double.NaN);
        for (int i = 0; i < num6; i++)
        {
            int num11;
            if (i != 0)
            {
                num11 = ((i <= num6 / 2) ? (i - 1) : i);
            }
            else
            {
                num11 = num6 / 2;
            }
            BlockPos blockPos = new BlockPos(num7 + num11 % num5 - num4, y, num8 + num11 / num5 - num4, dimension);
            BlockBehaviorUnstableRock blockBehaviorUnstableRock = null;
            int num12 = 0;
            while (num12 < num3)
            {
                blockBehaviorUnstableRock = blockAccessor.GetBlock(blockPos).GetBehavior<BlockBehaviorUnstableRock>();
                if (blockBehaviorUnstableRock != null)
                {
                    break;
                }
                num12++;
                blockPos.Y++;
            }
            if (blockBehaviorUnstableRock != null)
            {
                (int, int, int, int) key = (blockPos.X, blockPos.Y, blockPos.Z, dimension);
                if (!seen.TryGetValue(key, out var value) || !DwarfCreakRules.CacheValid(num - value.CachedAt, num2))
                {
                    value.Instability = LookUp(blockBehaviorUnstableRock, blockPos);
                    value.CachedAt = num;
                    num9++;
                }
                value.LastSeen = num;
                seen[key] = value;
                columnInstability[i] = value.Instability;
                columnPos[i] = blockPos;
            }
        }
        if (logCost)
        {
            double num13 = (double)(Stopwatch.GetTimestamp() - num10) * 1000.0 / (double)Stopwatch.Frequency;
            capi.Logger.Debug("[rfmechanics] Cave-in creak: scan {0} lookups {1:F3} ms", num9, num13);
        }
        int num14 = DwarfCreakRules.Best(columnInstability);
        if (num14 < 0)
        {
            targetVolume = 0.0;
            return;
        }
        targetVolume = DwarfCreakRules.Volume(columnInstability[num14], minInstability, maxVolume);
        BlockPos blockPos2 = columnPos[num14];
        Vec3f vec3f = new Vec3f((float)blockPos2.X + 0.5f, (float)blockPos2.Y + 0.5f, (float)blockPos2.Z + 0.5f);
        if (vec3f.X != loopAt.X || vec3f.Y != loopAt.Y || vec3f.Z != loopAt.Z)
        {
            loopAt = vec3f;
            loopMoved = true;
        }
    }

    private double LookUp(BlockBehaviorUnstableRock rock, BlockPos pos)
    {
        if (!logCost)
        {
            return rock.getInstability(pos);
        }
        long timestamp = Stopwatch.GetTimestamp();
        double instability = rock.getInstability(pos);
        double num = (double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency;
        capi.Logger.Debug("[rfmechanics] Cave-in creak: getInstability {0:F3} ms at {1} -> {2:F2}", num, pos, instability);
        return instability;
    }

    private void Prune(double now, double retainSeconds)
    {
        expired.Clear();
        foreach (KeyValuePair<(int, int, int, int), Seen> item in seen)
        {
            if (now - item.Value.LastSeen > retainSeconds)
            {
                expired.Add(item.Key);
            }
        }
        foreach (var item2 in expired)
        {
            seen.Remove(item2);
        }
    }

    private static double Finite(double value, double fallback, double min, double max)
    {
        return Math.Clamp(double.IsFinite(value) ? value : fallback, min, max);
    }
}
