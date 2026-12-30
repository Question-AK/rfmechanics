using System;
using System.Collections.Concurrent;
using System.Linq;
using Vintagestory.API.Common;

namespace rfmechanics;

public static class GoblinDaggerMatch
{
    private static readonly ConcurrentDictionary<CollectibleObject, bool> cache = new ConcurrentDictionary<CollectibleObject, bool>();

    private static string[]? cachedFor;

    public static bool IsDagger(IWorldAccessor world, ItemStack? stack)
    {
        CollectibleObject collectibleObject = stack?.Collectible;
        string[] entries = RFMechanicsModSystem.Config?.GoblinDaggerCodes;
        if (collectibleObject == null || entries == null || entries.Length == 0)
        {
            return false;
        }
        if (cachedFor != entries)
        {
            cache.Clear();
            cachedFor = entries;
        }
        return cache.GetOrAdd(collectibleObject, (CollectibleObject c) => Evaluate(world, c, stack, entries));
    }

    private static bool Evaluate(IWorldAccessor world, CollectibleObject collectible, ItemStack stack, string[] entries)
    {
        string[] tagNames = (GoblinDaggerRules.WantsTags(entries) ? world.Api.CollectibleTagRegistry.SlowEnumerateTagNames(collectible.GetTags(stack)).ToArray() : Array.Empty<string>());
        return GoblinDaggerRules.Matches(entries, collectible.Code?.ToString() ?? "", collectible.Tool?.ToString() ?? "", tagNames);
    }
}
