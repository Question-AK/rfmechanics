using System;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace rfmechanics;

internal sealed class ElfWispLights
{
    private sealed class WispLight : IPointLight
    {
        internal bool Added;

        public Vec3f Color { get; } = new Vec3f();

        public Vec3d Pos { get; } = new Vec3d();
    }

    internal const double ForcedRadius = 3.0;

    internal const int LanternId = -1;

    private const double MinRange = 0.05;

    private const double TestSeconds = 10.0;

    private const double TestRange = 6.0;

    private readonly ICoreClientAPI api;

    private readonly WispLight[] pool;

    private readonly WispLight test = new WispLight();

    private readonly double[] distanceSq;

    private readonly double[] x;

    private readonly double[] y;

    private readonly double[] z;

    private readonly double[] range;

    private readonly double[] effective;

    private readonly bool[] eligible;

    private readonly bool[] claimed;

    private readonly int[] ids;

    private readonly int[] r;

    private readonly int[] g;

    private readonly int[] b;

    private readonly int[] chosen;

    private readonly int[] slotOf;

    private readonly int[] owner;

    private readonly int[] slotR;

    private readonly int[] slotG;

    private readonly int[] slotB;

    private readonly double[] level;

    private readonly double[] slotX;

    private readonly double[] slotY;

    private readonly double[] slotZ;

    private readonly double[] slotRange;

    private int count;

    private double testUntil;

    internal int Forced = -1;

    internal bool Failed { get; private set; }

    internal int Active { get; private set; }

    internal int Capacity => pool.Length;

    internal ElfWispLights(ICoreClientAPI api, int capacity)
    {
        this.api = api;
        pool = new WispLight[capacity];
        for (int i = 0; i < capacity; i++)
        {
            pool[i] = new WispLight();
        }
        distanceSq = new double[capacity];
        x = new double[capacity];
        y = new double[capacity];
        z = new double[capacity];
        range = new double[capacity];
        effective = new double[capacity];
        eligible = new bool[capacity];
        claimed = new bool[capacity];
        ids = new int[capacity];
        r = new int[capacity];
        g = new int[capacity];
        b = new int[capacity];
        chosen = new int[capacity];
        slotOf = new int[capacity];
        owner = new int[capacity];
        slotR = new int[capacity];
        slotG = new int[capacity];
        slotB = new int[capacity];
        level = new double[capacity];
        slotX = new double[capacity];
        slotY = new double[capacity];
        slotZ = new double[capacity];
        slotRange = new double[capacity];
        ResetSlots();
    }

    internal void Offer(int id, double distSq, bool shines, double wx, double wy, double wz, int red, int green, int blue, double lightRange)
    {
        if (count < pool.Length)
        {
            int num = count++;
            ids[num] = id;
            distanceSq[num] = distSq;
            eligible[num] = shines && lightRange >= ElfWispRules.LightFloor(0.05, ElfWispRules.SlotOf(owner, id) >= 0);
            x[num] = wx;
            y[num] = wy;
            z[num] = wz;
            r[num] = red;
            g[num] = green;
            b[num] = blue;
            range[num] = lightRange;
        }
    }

    internal void Update(int cap, double dt, double now, double easeSeconds)
    {
        if (Failed)
        {
            RemoveAllLights();
            return;
        }
        try
        {
            int num = ElfWispRules.AssignLightSlots(distanceSq, eligible, ids, count, cap, owner, level, effective, claimed, chosen, slotOf);
            for (int i = 0; i < num; i++)
            {
                int num2 = slotOf[i];
                int num3 = chosen[i];
                if (num2 >= 0)
                {
                    slotX[num2] = x[num3];
                    slotY[num2] = y[num3];
                    slotZ[num2] = z[num3];
                    slotR[num2] = r[num3];
                    slotG[num2] = g[num3];
                    slotB[num2] = b[num3];
                    slotRange[num2] = range[num3];
                }
            }
            int num4 = 0;
            for (int j = 0; j < pool.Length; j++)
            {
                if (owner[j] == int.MinValue)
                {
                    continue;
                }
                level[j] = ElfWispLookRules.EaseLevel(level[j], claimed[j] ? 1 : 0, dt, easeSeconds);
                WispLight wispLight = pool[j];
                double num5 = slotRange[j] * level[j];
                if (num5 < (wispLight.Added ? 0.025 : 0.05))
                {
                    Remove(wispLight);
                    if (!claimed[j] && level[j] <= 0.0)
                    {
                        owner[j] = int.MinValue;
                    }
                    continue;
                }
                wispLight.Pos.Set(slotX[j], slotY[j], slotZ[j]);
                SetColor(wispLight.Color, slotR[j], slotG[j], slotB[j], num5);
                if (!wispLight.Added)
                {
                    api.Render.AddPointLight(wispLight);
                    wispLight.Added = true;
                }
                num4++;
            }
            Active = num4;
            if (test.Added && now >= testUntil)
            {
                Remove(test);
            }
        }
        catch (Exception e)
        {
            Fail(e);
            RemoveAllLights();
        }
        count = 0;
    }

    internal void RemoveAllLights()
    {
        count = 0;
        Active = 0;
        ResetSlots();
        WispLight[] array = pool;
        foreach (WispLight light in array)
        {
            Remove(light);
        }
        Remove(test);
    }

    private void ResetSlots()
    {
        for (int i = 0; i < owner.Length; i++)
        {
            owner[i] = int.MinValue;
            level[i] = 0.0;
            claimed[i] = false;
        }
    }

    internal bool Test(double wx, double wy, double wz, double now)
    {
        if (Failed)
        {
            return false;
        }
        try
        {
            test.Pos.Set(wx, wy, wz);
            SetColor(test.Color, 255, 0, 0, 6.0);
            testUntil = now + 10.0;
            if (!test.Added)
            {
                api.Render.AddPointLight(test);
                test.Added = true;
            }
            return true;
        }
        catch (Exception e)
        {
            Fail(e);
            RemoveAllLights();
            return false;
        }
    }

    private static void SetColor(Vec3f color, int red, int green, int blue, double lightRange)
    {
        double num = Math.Sqrt((double)red * (double)red + (double)green * (double)green + (double)blue * (double)blue);
        float num2 = ((num > 0.0) ? ((float)(Math.Max(0.0, lightRange) / num)) : 0f);
        color.Set((float)blue * num2, (float)green * num2, (float)red * num2);
    }

    private void Remove(WispLight light)
    {
        if (!light.Added)
        {
            return;
        }
        light.Added = false;
        try
        {
            api.Render.RemovePointLight(light);
        }
        catch (Exception e)
        {
            Fail(e);
        }
    }

    private void Fail(Exception e)
    {
        if (!Failed)
        {
            Failed = true;
            api.Logger.Warning("[rfmechanics] Elf wisp point lights unavailable, shining wisps brighten their halo instead: {0}", e.Message);
        }
    }
}
