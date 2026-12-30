using System;

namespace rfmechanics;

public static class OreSongChoirRules
{
    public const int MaxGatherMs = 30000;

    public const double DefaultGatherSeconds = 6.0;

    public static int GatherMs(double seconds)
    {
        if (double.IsNaN(seconds) || double.IsInfinity(seconds))
        {
            seconds = 6.0;
        }
        return (int)Math.Round(Math.Max(0.0, Math.Min(seconds * 1000.0, 30000.0)));
    }

    public static bool Joinable(bool alive, bool sameDimension, bool isDwarf, bool inSession, double distanceSq, double range)
    {
        if ((alive & sameDimension & isDwarf) && !inSession)
        {
            return distanceSq <= range * range;
        }
        return false;
    }

    public static OreSongKnockStart Start(bool openChoirTakesKnock, int gatherMs, int joinableOthers)
    {
        if (openChoirTakesKnock)
        {
            return OreSongKnockStart.JoinChoir;
        }
        if (gatherMs <= 0 || joinableOthers <= 0)
        {
            return OreSongKnockStart.Solo;
        }
        return OreSongKnockStart.OpenChoir;
    }

    public static bool CanJoin(long sinceOpenedMs, int gatherMs, double distanceSq, double range, bool inSession, bool choirAnswered)
    {
        if (!inSession && !choirAnswered && sinceOpenedMs < gatherMs)
        {
            return distanceSq <= range * range;
        }
        return false;
    }

    public static bool Gathered(long sinceOpenedMs, int gatherMs, int joinableLeft)
    {
        if (joinableLeft > 0)
        {
            return sinceOpenedMs >= gatherMs;
        }
        return true;
    }

    public static bool ChoirAnswers(long sinceOpenedMs, int gatherMs, int settleMs, int joinableLeft, bool allQueriesDone, int maxSearchMs)
    {
        if (!Gathered(sinceOpenedMs, gatherMs, joinableLeft) || sinceOpenedMs < settleMs)
        {
            return false;
        }
        if (!allQueriesDone)
        {
            return sinceOpenedMs >= maxSearchMs;
        }
        return true;
    }

    public static bool SoloAnswers(long sinceStartMs, int settleMs, bool queryDone, int maxSearchMs)
    {
        if (sinceStartMs >= settleMs)
        {
            if (!queryDone)
            {
                return sinceStartMs >= maxSearchMs;
            }
            return true;
        }
        return false;
    }

    public static int[] NearestPartners(double[] distanceSq, int maxPartners)
    {
        int[] array = new int[distanceSq.Length];
        for (int i = 0; i < array.Length; i++)
        {
            array[i] = i;
        }
        Array.Sort(array, (int a, int b) =>
        {
            int num2 = distanceSq[a].CompareTo(distanceSq[b]);
            return (num2 == 0) ? a.CompareTo(b) : num2;
        });
        int num = Math.Max(0, Math.Min(maxPartners, array.Length));
        int[] array2 = new int[num];
        Array.Copy(array, array2, num);
        return array2;
    }

    public static bool PartnerVoiceKept(int startMs, long elapsedMs, int listenMs)
    {
        if (startMs >= elapsedMs)
        {
            return startMs < listenMs;
        }
        return false;
    }

    public static int[] RelayedVoices(string[] sentAssets, string[] answeredAssets, int maxVoices)
    {
        int[] sentIndex;
        return RelayedVoices(sentAssets, answeredAssets, maxVoices, out sentIndex);
    }

    public static int[] RelayedVoices(string[] sentAssets, string[] answeredAssets, int maxVoices, out int[] sentIndex)
    {
        sentIndex = new int[0];
        if (sentAssets == null || answeredAssets == null)
        {
            return new int[0];
        }
        int num = Math.Max(0, Math.Min(maxVoices, answeredAssets.Length));
        int[] array = new int[num];
        int[] array2 = new int[num];
        bool[] array3 = new bool[answeredAssets.Length];
        int num2 = 0;
        for (int i = 0; i < sentAssets.Length; i++)
        {
            if (num2 >= num)
            {
                break;
            }
            for (int j = 0; j < answeredAssets.Length; j++)
            {
                if (!array3[j] && string.Equals(sentAssets[i], answeredAssets[j], StringComparison.Ordinal))
                {
                    array3[j] = true;
                    array[num2] = j;
                    array2[num2] = i;
                    num2++;
                    break;
                }
            }
        }
        Array.Resize(ref array, num2);
        Array.Resize(ref array2, num2);
        sentIndex = array2;
        return array;
    }

    public static int PartnerSemitones(int semitone, int harmonySemitones)
    {
        return semitone + harmonySemitones;
    }
}
