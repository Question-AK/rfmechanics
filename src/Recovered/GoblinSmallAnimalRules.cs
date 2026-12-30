namespace rfmechanics;

public static class GoblinSmallAnimalRules
{
    public static double ScaledRoll(double rnd, double chance, double factor, double cap)
    {
        if (!(rnd > 0.0) || !(rnd < 1.0) || !(chance > 0.0) || !(factor > 1.0))
        {
            return rnd;
        }
        double num = chance * factor;
        if (num > cap)
        {
            num = cap;
        }
        if (!(num > chance))
        {
            return rnd;
        }
        return rnd * chance / num;
    }
}
