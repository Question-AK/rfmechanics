using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace rfmechanics;

public sealed class OrcBandVoice : ModSystem
{
    private const int TickMs = 250;

    private readonly HashSet<long> shifted = new HashSet<long>();

    private ICoreClientAPI? capi;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Client;
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        api.Event.RegisterGameTickListener(Tick, 250);
        api.Event.LeaveWorld += shifted.Clear;
    }

    internal static int StepOf(Entity entity)
    {
        return OrcVoiceRules.Step(entity.WatchedAttributes.GetInt("rf-orc-band"), entity.WatchedAttributes.GetBool("rf-orc-biggest"));
    }

    private void Tick(float dt)
    {
        if (capi == null)
        {
            return;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        bool flag = config?.EnableOrcBandVoice ?? false;
        IPlayer[] allOnlinePlayers = capi.World.AllOnlinePlayers;
        for (int i = 0; i < allOnlinePlayers.Length; i++)
        {
            EntityPlayer entity = allOnlinePlayers[i].Entity;
            if (entity == null || entity.talkUtil == null)
            {
                continue;
            }
            int num;
            if (flag)
            {
                PlayerRaceBehavior? behavior = entity.GetBehavior<PlayerRaceBehavior>();
                num = ((behavior != null && behavior.Race == PlayerRace.Orc) ? 1 : 0);
            }
            else
            {
                num = 0;
            }
            bool flag2 = (byte)num != 0;
            if (flag2 || shifted.Contains(entity.EntityId))
            {
                double num2 = OrcVoiceRules.VoicePitch(entity.WatchedAttributes.GetString("voicepitch"), flag2, config?.OrcVoicePitchOffsetByStep, flag2 ? StepOf(entity) : 0);
                if (OrcVoiceRules.NeedsWrite(entity.talkUtil.pitchModifier, num2))
                {
                    entity.talkUtil.pitchModifier = (float)num2;
                }
                if (flag2)
                {
                    shifted.Add(entity.EntityId);
                }
                else
                {
                    shifted.Remove(entity.EntityId);
                }
            }
        }
    }
}
