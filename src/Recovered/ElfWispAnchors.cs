using System;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace rfmechanics;

internal sealed class ElfWispAnchors
{
    private const int Cap = 24;

    private const int Below = 2;

    private const int Above = 10;

    private const double MaxAge = 30.0;

    private readonly double[] x = new double[24];

    private readonly double[] y = new double[24];

    private readonly double[] z = new double[24];

    private readonly double[] seen = new double[24];

    private readonly bool[] trunk = new bool[24];

    private readonly BlockPos pos = new BlockPos(0);

    private int count;

    private int next;

    internal int Count => count;

    internal void Clear()
    {
        count = (next = 0);
    }

    internal void Probe(IBlockAccessor accessor, Random rand, double bodyX, double bodyY, double bodyZ, int dimension, double radius, int probes, double now)
    {
        Expire(bodyX, bodyZ, radius, now);
        int num = Math.Max(1, (int)Math.Ceiling(radius));
        int num2 = (int)Math.Floor(bodyX);
        int num3 = (int)Math.Floor(bodyY);
        int num4 = (int)Math.Floor(bodyZ);
        for (int i = 0; i < probes; i++)
        {
            int num5 = num2 + rand.Next(-num, num + 1);
            int num6 = num3 + rand.Next(-2, 11);
            int num7 = num4 + rand.Next(-num, num + 1);
            pos.Set(num5, num6 % 32768, num7);
            pos.dimension = dimension;
            if (accessor.GetChunkAtBlockPos(pos) != null)
            {
                Block block = accessor.GetBlock(pos, 1);
                bool flag = TreeBlockClassifier.IsLivingTrunkPath(block.Code?.Path);
                if (flag || block.BlockMaterial == EnumBlockMaterial.Leaves)
                {
                    Remember((double)num5 + 0.5, (double)num6 + 0.5, (double)num7 + 0.5, flag, now);
                }
            }
        }
    }

    internal bool Pick(Random rand, bool wantTrunk, out double ax, out double ay, out double az)
    {
        ax = (ay = (az = 0.0));
        if (count == 0)
        {
            return false;
        }
        int num = 0;
        for (int i = 0; i < count; i++)
        {
            if (trunk[i] == wantTrunk)
            {
                num++;
            }
        }
        int num2 = rand.Next((num > 0) ? num : count);
        for (int j = 0; j < count; j++)
        {
            if ((num <= 0 || trunk[j] == wantTrunk) && num2-- <= 0)
            {
                ax = x[j];
                ay = y[j];
                az = z[j];
                return true;
            }
        }
        return false;
    }

    private void Remember(double ax, double ay, double az, bool isTrunk, double now)
    {
        for (int i = 0; i < count; i++)
        {
            if (x[i] == ax && y[i] == ay && z[i] == az)
            {
                seen[i] = now;
                trunk[i] = isTrunk;
                return;
            }
        }
        int num = ((count < 24) ? count++ : (next++ % 24));
        x[num] = ax;
        y[num] = ay;
        z[num] = az;
        trunk[num] = isTrunk;
        seen[num] = now;
    }

    private void Expire(double bodyX, double bodyZ, double radius, double now)
    {
        double num = (radius + 4.0) * (radius + 4.0);
        for (int num2 = count - 1; num2 >= 0; num2--)
        {
            double num3 = x[num2] - bodyX;
            double num4 = z[num2] - bodyZ;
            if (!(now - seen[num2] <= 30.0) || !(num3 * num3 + num4 * num4 <= num))
            {
                count--;
                x[num2] = x[count];
                y[num2] = y[count];
                z[num2] = z[count];
                trunk[num2] = trunk[count];
                seen[num2] = seen[count];
            }
        }
    }
}
