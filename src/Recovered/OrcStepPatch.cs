using Vintagestory.API.Common;

namespace rfmechanics;

internal static class OrcStepPatch
{
    internal static bool TryScale(EntityPlayer player, RFMechanicsConfig? cfg, out float pitch, out float volume)
    {
        pitch = 1f;
        volume = 1f;
        if (cfg == null || !cfg.EnableOrcBandVoice)
        {
            return false;
        }
        int step = OrcBandVoice.StepOf(player);
        pitch = (float)OrcVoiceRules.StepPitch(cfg.OrcStepPitchByStep, step);
        volume = (float)OrcVoiceRules.StepVolume(cfg.OrcStepVolumeByStep, step);
        return true;
    }
}
