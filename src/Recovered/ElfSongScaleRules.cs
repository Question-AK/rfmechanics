using System;
using System.Collections.Generic;

namespace rfmechanics;

public static class ElfSongScaleRules
{
    public sealed class TreeRoot
    {
        public readonly int X;

        public readonly int Y;

        public readonly int Z;

        private readonly int startX;

        private readonly int startY;

        private readonly int startZ;

        private readonly HashSet<long> logs;

        private readonly HashSet<long> band;

        internal TreeRoot(int startX, int startY, int startZ, long root, HashSet<long> logs, HashSet<long> band)
        {
            this.startX = startX;
            this.startY = startY;
            this.startZ = startZ;
            X = KeyX(root) + startX;
            Y = KeyY(root) + startY;
            Z = KeyZ(root) + startZ;
            this.logs = logs;
            this.band = band;
        }

        public bool Saw(int x, int y, int z)
        {
            return logs.Contains(Key(x - startX, y - startY, z - startZ));
        }

        public bool InBand(int x, int y, int z)
        {
            return band.Contains(Key(x - startX, y - startY, z - startZ));
        }

        public bool Owns(int x, int y, int z, bool baseIsLog)
        {
            if (baseIsLog)
            {
                return Saw(x, y, z);
            }
            for (int i = -1; i <= 1; i++)
            {
                for (int j = -1; j <= 1; j++)
                {
                    for (int k = -1; k <= 1; k++)
                    {
                        if (Saw(x + i, y + j, z + k))
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        public List<KeyValuePair<int, int>> Columns(Func<int, int> toColumn)
        {
            HashSet<long> hashSet = new HashSet<long>();
            List<KeyValuePair<int, int>> list = new List<KeyValuePair<int, int>>();
            foreach (long log in logs)
            {
                for (int i = -1; i <= 1; i += 2)
                {
                    for (int j = -1; j <= 1; j += 2)
                    {
                        int num = toColumn(KeyX(log) + startX + i);
                        int num2 = toColumn(KeyZ(log) + startZ + j);
                        if (hashSet.Add(((long)num << 32) | (uint)num2))
                        {
                            list.Add(new KeyValuePair<int, int>(num, num2));
                        }
                    }
                }
            }
            return list;
        }
    }

    public const double DefaultWindowHours = 24.0;

    public const int ReachLimit = 8;

    public const int RootBand = 2;

    private const long Offset = 1048576L;

    private const long Mask = 2097151L;

    public static int Reach(int logs, int refLogs, int capLogs, double reachBase, int reachMax, double season)
    {
        return Clamp((int)Math.Round(Math.Min(NonNegative(reachBase) * SizeFactor(logs, refLogs, capLogs) * NonNegative(season), 8.0), MidpointRounding.AwayFromZero), 1, Clamp(reachMax, 1, 8));
    }

    public static int LogsPerDay(int logs, int refLogs, int capLogs, double perDayBase, int perDayMax, double season)
    {
        int num = Math.Max(1, perDayMax);
        return Clamp((int)Math.Floor(Math.Min(NonNegative(perDayBase) * SizeFactor(logs, refLogs, capLogs) * NonNegative(season), num)), 1, num);
    }

    private static double SizeFactor(int logs, int refLogs, int capLogs)
    {
        return Math.Sqrt((double)Clamp(logs, 0, Math.Max(1, capLogs)) / (double)Math.Max(1, refLogs));
    }

    public static double WindowHours(double hours)
    {
        if (!double.IsNaN(hours) && !double.IsInfinity(hours) && !(hours <= 0.0))
        {
            return hours;
        }
        return 24.0;
    }

    public static int UsedInWindow(double windowStartHours, int logsUsed, double nowHours, double windowHours)
    {
        if (logsUsed <= 0)
        {
            return 0;
        }
        double num = nowHours - windowStartHours;
        if (!(num < 0.0) && !(num >= WindowHours(windowHours)))
        {
            return logsUsed;
        }
        return 0;
    }

    public static bool IsSpent(double windowStartHours, int logsUsed, double nowHours, double windowHours, int logsPerDay)
    {
        return UsedInWindow(windowStartHours, logsUsed, nowHours, windowHours) >= Math.Max(1, logsPerDay);
    }

    public static void Spend(double windowStartHours, int logsUsed, double nowHours, double windowHours, out double newStartHours, out int newUsed)
    {
        int num = UsedInWindow(windowStartHours, logsUsed, nowHours, windowHours);
        newStartHours = ((num == 0) ? nowHours : windowStartHours);
        newUsed = num + 1;
    }

    public static ElfTreeRecordFate Prune(bool trunkGone, bool recovering, bool windowOpen)
    {
        if (trunkGone)
        {
            return ElfTreeRecordFate.Remove;
        }
        if (recovering)
        {
            return ElfTreeRecordFate.Keep;
        }
        if (!windowOpen)
        {
            return ElfTreeRecordFate.Remove;
        }
        return ElfTreeRecordFate.ClearScar;
    }

    public static void Fold(double startA, int usedA, double startB, int usedB, double nowHours, double windowHours, out double newStartHours, out int newUsed)
    {
        int num = UsedInWindow(startA, usedA, nowHours, windowHours);
        int num2 = UsedInWindow(startB, usedB, nowHours, windowHours);
        newUsed = num + num2;
        double num3;
        if (num != 0)
        {
            num3 = ((num2 == 0) ? startA : Math.Min(startA, startB));
        }
        else
        {
            num3 = startB;
        }
        newStartHours = num3;
    }

    public static bool FindRoot(int x, int y, int z, Func<int, int, int, bool> isLog, Func<int, int, int, bool> isGround, int cap, out int rootX, out int rootY, out int rootZ)
    {
        TreeRoot treeRoot = Search(x, y, z, isLog, isGround, cap);
        rootX = treeRoot?.X ?? x;
        rootY = treeRoot?.Y ?? y;
        rootZ = treeRoot?.Z ?? z;
        return treeRoot != null;
    }

    public static TreeRoot Search(int x, int y, int z, Func<int, int, int, bool> isLog, Func<int, int, int, bool> isGround, int cap)
    {
        cap = Math.Max(1, cap);
        if (!isLog(x, y, z))
        {
            return null;
        }
        HashSet<long> hashSet = new HashSet<long> { Key(0, 0, 0) };
        HashSet<long> hashSet2 = new HashSet<long> { Key(0, 0, 0) };
        SortedDictionary<int, Queue<long>> sortedDictionary = new SortedDictionary<int, Queue<long>>();
        Push(sortedDictionary, Key(0, 0, 0));
        long num = 0L;
        bool flag = false;
        while (sortedDictionary.Count > 0)
        {
            long num2 = Pop(sortedDictionary);
            int num3 = KeyX(num2);
            int num4 = KeyY(num2);
            int num5 = KeyZ(num2);
            if (isGround(num3 + x, num4 + y - 1, num5 + z))
            {
                num = num2;
                flag = true;
                break;
            }
            for (int i = -1; i <= 1; i++)
            {
                for (int j = -1; j <= 1; j++)
                {
                    for (int k = -1; k <= 1; k++)
                    {
                        if ((i | j | k) == 0)
                        {
                            continue;
                        }
                        long num6 = Key(num3 + i, num4 + j, num5 + k);
                        if (hashSet.Add(num6) && isLog(num3 + i + x, num4 + j + y, num5 + k + z))
                        {
                            hashSet2.Add(num6);
                            if (hashSet2.Count > cap)
                            {
                                return null;
                            }
                            Push(sortedDictionary, num6);
                        }
                    }
                }
            }
        }
        if (!flag)
        {
            return null;
        }
        int num7 = KeyY(num) + 2;
        long num8 = num;
        HashSet<long> hashSet3 = new HashSet<long> { num };
        HashSet<long> hashSet4 = new HashSet<long> { num };
        Queue<long> queue = new Queue<long>();
        queue.Enqueue(num);
        while (queue.Count > 0)
        {
            long num9 = queue.Dequeue();
            int num10 = KeyX(num9);
            int num11 = KeyY(num9);
            int num12 = KeyZ(num9);
            if (Lower(num9, num8) && isGround(num10 + x, num11 + y - 1, num12 + z))
            {
                num8 = num9;
            }
            for (int l = -1; l <= 1; l++)
            {
                for (int m = -1; m <= 1; m++)
                {
                    for (int n = -1; n <= 1; n++)
                    {
                        if ((l | m | n) != 0 && num11 + m <= num7 && hashSet4.Count < cap)
                        {
                            long item = Key(num10 + l, num11 + m, num12 + n);
                            if (hashSet3.Add(item) && isLog(num10 + l + x, num11 + m + y, num12 + n + z))
                            {
                                hashSet4.Add(item);
                                hashSet2.Add(item);
                                queue.Enqueue(item);
                            }
                        }
                    }
                }
            }
        }
        return new TreeRoot(x, y, z, num8, hashSet2, hashSet4);
    }

    private static bool Lower(long a, long b)
    {
        if (KeyY(a) != KeyY(b))
        {
            return KeyY(a) < KeyY(b);
        }
        if (KeyX(a) != KeyX(b))
        {
            return KeyX(a) < KeyX(b);
        }
        return KeyZ(a) < KeyZ(b);
    }

    private static void Push(SortedDictionary<int, Queue<long>> levels, long key)
    {
        int key2 = KeyY(key);
        if (!levels.ContainsKey(key2))
        {
            levels[key2] = new Queue<long>();
        }
        levels[key2].Enqueue(key);
    }

    private static long Pop(SortedDictionary<int, Queue<long>> levels)
    {
        using (SortedDictionary<int, Queue<long>>.Enumerator enumerator = levels.GetEnumerator())
        {
            if (enumerator.MoveNext())
            {
                KeyValuePair<int, Queue<long>> current = enumerator.Current;
                long result = current.Value.Dequeue();
                if (current.Value.Count == 0)
                {
                    levels.Remove(current.Key);
                }
                return result;
            }
        }
        throw new InvalidOperationException("empty");
    }

    private static int Clamp(int value, int min, int max)
    {
        return Math.Max(min, Math.Min(max, value));
    }

    private static double NonNegative(double value)
    {
        if (!double.IsNaN(value) && !double.IsInfinity(value) && !(value < 0.0))
        {
            return value;
        }
        return 0.0;
    }

    private static long Key(int x, int y, int z)
    {
        return ((((long)x + 1048576L) & 0x1FFFFF) << 42) | ((((long)y + 1048576L) & 0x1FFFFF) << 21) | (((long)z + 1048576L) & 0x1FFFFF);
    }

    private static int KeyX(long key)
    {
        return (int)(((key >> 42) & 0x1FFFFF) - 1048576);
    }

    private static int KeyY(long key)
    {
        return (int)(((key >> 21) & 0x1FFFFF) - 1048576);
    }

    private static int KeyZ(long key)
    {
        return (int)((key & 0x1FFFFF) - 1048576);
    }
}
