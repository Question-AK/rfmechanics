using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace rfmechanics;

public interface IGnomeTrick
{
    string Code { get; }

    string LangKey { get; }

    int CharmCost(RFMechanicsConfig cfg);

    bool TryPerform(IServerPlayer player, BlockSelection aim, RFMechanicsConfig cfg);
}
