using System.Collections.Generic;
using Vintagestory.API.Common;

namespace rfmechanics;

public class GnomeTrickRegistry : ModSystem
{
    private readonly List<IGnomeTrick> tricks = new List<IGnomeTrick>();

    public IReadOnlyList<IGnomeTrick> Tricks => tricks;

    public override double ExecuteOrder()
    {
        return 0.01;
    }

    public void Register(IGnomeTrick trick)
    {
        tricks.Add(trick);
    }

    public IGnomeTrick? Find(string code)
    {
        foreach (IGnomeTrick trick in tricks)
        {
            if (trick.Code == code)
            {
                return trick;
            }
        }
        return null;
    }
}
