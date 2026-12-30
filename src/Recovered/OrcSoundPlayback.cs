using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace rfmechanics;

public static class OrcSoundPlayback
{
    public const string RoarFallback = "game:sounds/creature/bear/aggro";

    private static readonly HashSet<string> missingLogged = new HashSet<string>();

    public static string Resolve(ICoreAPI api, string asset, string fallback)
    {
        if (string.IsNullOrWhiteSpace(asset))
        {
            return fallback;
        }
        string domainAndPath = (asset.EndsWith(".ogg") ? asset : (asset + ".ogg"));
        if (api.Assets.Exists(new AssetLocation(domainAndPath)))
        {
            return asset;
        }
        bool flag;
        lock (missingLogged)
        {
            flag = missingLogged.Add(asset);
        }
        if (flag)
        {
            api.Logger.Warning("[rfmechanics] Orc sound asset {0} not found; playing {1} instead", asset, fallback);
        }
        return fallback;
    }

    public static void Play(ICoreAPI api, OrcSoundLayer[] layers, Vec3d at, float stepPitch, float volumeMultiplier, float range)
    {
        double x = at.X;
        double y = at.Y;
        double z = at.Z;
        for (int i = 0; i < layers.Length; i++)
        {
            OrcSoundLayer layer = layers[i];
            if (i == 0 || layer.DelayMs <= 0)
            {
                PlayLayer(api, layer, x, y, z, stepPitch, volumeMultiplier, range);
                continue;
            }
            api.Event.RegisterCallback((float _) =>
            {
                PlayLayer(api, layer, x, y, z, stepPitch, volumeMultiplier, range);
            }, layer.DelayMs);
        }
    }

    private static void PlayLayer(ICoreAPI api, OrcSoundLayer layer, double x, double y, double z, float stepPitch, float volumeMultiplier, float range)
    {
        AssetLocation location = new AssetLocation(Resolve(api, layer.Asset, "game:sounds/creature/bear/aggro"));
        api.World.PlaySoundAt(location, x, y, z, null, layer.Pitch * stepPitch, range, layer.Volume * volumeMultiplier);
    }
}
