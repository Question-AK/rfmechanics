using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;

namespace rfmechanics;

internal static class ElfBowAimSync
{
    internal const string AttributeKey = "rfmechanics:elfBowAim";

    internal const string SwayKey = "sway";

    internal const string TireDelayMultKey = "tireDelayMult";

    internal const string TiredSwayKey = "tiredSway";

    internal static void Apply(Entity entity, bool isElf, RFMechanicsConfig cfg)
    {
        if (!isElf || !cfg.EnableElfBowAim)
        {
            if (entity.WatchedAttributes.HasAttribute("rfmechanics:elfBowAim"))
            {
                entity.WatchedAttributes.RemoveAttribute("rfmechanics:elfBowAim");
            }
            return;
        }
        float num = (float)cfg.ElfBowAimSway;
        float num2 = (float)cfg.ElfBowTireDelayMult;
        float num3 = (float)cfg.ElfBowTiredSway;
        ITreeAttribute treeAttribute = entity.WatchedAttributes.GetTreeAttribute("rfmechanics:elfBowAim");
        if (treeAttribute == null || treeAttribute.GetFloat("sway") != num || treeAttribute.GetFloat("tireDelayMult") != num2 || treeAttribute.GetFloat("tiredSway") != num3)
        {
            TreeAttribute treeAttribute2 = new TreeAttribute();
            treeAttribute2.SetFloat("sway", num);
            treeAttribute2.SetFloat("tireDelayMult", num2);
            treeAttribute2.SetFloat("tiredSway", num3);
            entity.WatchedAttributes.SetAttribute("rfmechanics:elfBowAim", treeAttribute2);
        }
    }
}
