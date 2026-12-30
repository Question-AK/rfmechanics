using System.Runtime.CompilerServices;
using Vintagestory.GameContent;

namespace rfmechanics;

internal static class GoblinPlacedClutter
{
    internal const string Key = "rfmechanics:goblinPlaced";

    private static readonly object Marker = new object();

    private static readonly ConditionalWeakTable<BEBehaviorShapeFromAttributes, object> marked = new ConditionalWeakTable<BEBehaviorShapeFromAttributes, object>();

    internal static bool IsMarked(BEBehaviorShapeFromAttributes shape)
    {
        object value;
        return marked.TryGetValue(shape, out value);
    }

    internal static void Set(BEBehaviorShapeFromAttributes shape, bool value)
    {
        if (value)
        {
            marked.AddOrUpdate(shape, Marker);
        }
        else
        {
            marked.Remove(shape);
        }
    }
}
