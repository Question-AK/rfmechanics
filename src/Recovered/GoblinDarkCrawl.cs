using Vintagestory.API.Common;

namespace rfmechanics;

internal static class GoblinDarkCrawl
{
    private const string CrawlSource = "cad_crawl";

    private const int PlayerModelDarkLight = 3;

    internal static bool IsCrawling(EntityPlayer player)
    {
        return player.Stats["walkspeed"]?.ValuesByKey.ContainsKey("cad_crawl") ?? false;
    }

    internal static double ExtraDelta(EntityPlayer player, RFMechanicsConfig cfg, string ownSource)
    {
        EntityFloatStats entityFloatStats = player.Stats["walkspeed"];
        if (entityFloatStats == null)
        {
            return 0.0;
        }
        double num = 0.0;
        if (entityFloatStats.ValuesByKey.TryGetValue(ownSource, out var value) && value != null)
        {
            num = value.Value * value.Weight;
        }
        double darknessDelta = 0.0;
        if (player.World.BlockAccessor.GetLightLevel(player.Pos.AsBlockPos, EnumLightLevelType.MaxTimeOfDayLight) < 3)
        {
            darknessDelta = player.Stats.GetBlended("darknessWalkSpeed") - 1f;
        }
        return GoblinDarkSpeedRules.CrawlExtraDelta(cfg.GoblinDarkCrawlSpeedFactor, (double)entityFloatStats.GetBlended() - num, darknessDelta);
    }
}
