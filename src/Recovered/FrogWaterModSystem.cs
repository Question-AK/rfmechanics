using System;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class FrogWaterModSystem : ModSystem
{
    private ICoreServerAPI? sapi;

    private RFMechanicsConfig config = new RFMechanicsConfig();

    private long tickId;

    public override bool ShouldLoad(EnumAppSide side)
    {
        return side == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        try
        {
            config = api.LoadModConfig<RFMechanicsConfig>("rfmechanics.json") ?? new RFMechanicsConfig();
        }
        catch (Exception ex)
        {
            api.Logger.Warning("[rfmechanics] Frog water refill using defaults: {0}", ex.Message);
        }
        tickId = api.Event.RegisterGameTickListener(Tick, 250);
    }

    private void Tick(float dt)
    {
        if (sapi == null || !config.EnableFrogWaterRefill || !HodThirst.TryBind(sapi))
        {
            return;
        }
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        for (int i = 0; i < allOnlinePlayers.Length; i++)
        {
            EntityPlayer entity = allOnlinePlayers[i].Entity;
            if (entity == null || !RaceFeedbackModSystem.HasBehaviorState(entity) || !entity.Alive)
            {
                continue;
            }
            PlayerRaceBehavior? behavior = entity.GetBehavior<PlayerRaceBehavior>();
            if (behavior == null || behavior.Race != PlayerRace.Frog)
            {
                continue;
            }
            double num = FrogWaterRefill.RateFor(entity, config);
            if (!(num <= 0.0))
            {
                EntityBehavior behavior2 = HodThirst.GetBehavior(entity);
                if (behavior2 != null)
                {
                    HodThirst.ModifyThirst(behavior2, (float)(num * (double)dt));
                }
            }
        }
    }

    public override void Dispose()
    {
        sapi?.Event.UnregisterGameTickListener(tickId);
        base.Dispose();
    }
}
