using System;

namespace rfmechanics;

public sealed class TreeExtent
{
    public bool HasLeaf { get; private set; }

    public bool HasLog { get; private set; }

    public int MinLeafX { get; private set; }

    public int MaxLeafX { get; private set; }

    public int MinLeafZ { get; private set; }

    public int MaxLeafZ { get; private set; }

    public int TopLeafY { get; private set; }

    public int LowestLogY { get; private set; }

    public void AddLeaf(int x, int y, int z)
    {
        if (!HasLeaf)
        {
            int minLeafX = (MaxLeafX = x);
            MinLeafX = minLeafX;
            minLeafX = (MaxLeafZ = z);
            MinLeafZ = minLeafX;
            TopLeafY = y;
            HasLeaf = true;
        }
        else
        {
            MinLeafX = Math.Min(MinLeafX, x);
            MaxLeafX = Math.Max(MaxLeafX, x);
            MinLeafZ = Math.Min(MinLeafZ, z);
            MaxLeafZ = Math.Max(MaxLeafZ, z);
            TopLeafY = Math.Max(TopLeafY, y);
        }
    }

    public void AddLog(int y)
    {
        LowestLogY = (HasLog ? Math.Min(LowestLogY, y) : y);
        HasLog = true;
    }

    public bool Holds(int x, int y, int z)
    {
        int num = 1;
        if (HasLeaf && HasLog && x >= MinLeafX - num && x <= MaxLeafX + num && z >= MinLeafZ - num && z <= MaxLeafZ + num && y >= LowestLogY)
        {
            return y <= TopLeafY + num;
        }
        return false;
    }
}
