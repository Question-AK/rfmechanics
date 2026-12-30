using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace rfmechanics;

internal sealed class ElfWispRainForesight
{
    internal const int MaxSamples = 48;

    internal const double MaxLeadHours = 72.0;

    private readonly ICoreClientAPI api;

    private readonly double[] series = new double[49];

    private readonly Vec3d sampledFrom = new Vec3d();

    private WeatherSystemBase? weather;

    private bool failed;

    private bool sampled;

    private bool hasArrival;

    private double sampledAtSeconds;

    private double sampledAtHours;

    private double arrivalHours;

    internal ElfWispRainForesight(ICoreClientAPI api)
    {
        this.api = api;
    }

    internal void Reset()
    {
        sampled = (hasArrival = false);
    }

    internal static double Lead(RFMechanicsConfig cfg)
    {
        if (!cfg.ElfWispRainForesight || !double.IsFinite(cfg.ElfWispRainForesightHours))
        {
            return 0.0;
        }
        return Math.Clamp(cfg.ElfWispRainForesightHours, 0.0, 72.0);
    }

    internal double Strength(RFMechanicsConfig cfg, ElfWispMotionSettings motion, Vec3d body, int dimension, double nowSeconds)
    {
        double num = Lead(cfg);
        if (failed || num <= 0.0 || dimension != 0)
        {
            Reset();
            return 0.0;
        }
        try
        {
            IClientGameCalendar calendar = api.World.Calendar;
            double totalHours = calendar.TotalHours;
            if (weather == null)
            {
                weather = api.ModLoader.GetModSystem<WeatherSystemBase>();
            }
            if (weather == null)
            {
                Reset();
                return 0.0;
            }
            if (totalHours < sampledAtHours || ElfWispMotionRules.ForetellDue(sampled, nowSeconds - sampledAtSeconds, body.SquareDistanceTo(sampledFrom), motion))
            {
                Sample(motion, body, calendar, num, nowSeconds, totalHours);
            }
            return ElfWispMotionRules.ForetellStrength(hasArrival, arrivalHours, totalHours, num, motion.ForetellMaxStrength);
        }
        catch (Exception ex)
        {
            failed = true;
            Reset();
            api.Logger.Warning("[rfmechanics] Elf rain foretell disabled: {0}", ex.Message);
            return 0.0;
        }
    }

    private void Sample(ElfWispMotionSettings motion, Vec3d body, IGameCalendar calendar, double lead, double nowSeconds, double hours)
    {
        int num = Math.Clamp(motion.ForetellSamples, 1, 48);
        double num2 = lead / (double)num;
        double totalDays = calendar.TotalDays;
        double num3 = num2 / (double)Math.Max(1f, calendar.HoursPerDay);
        for (int i = 0; i <= num; i++)
        {
            series[i] = weather.GetPrecipitation(body.X, body.Y, body.Z, totalDays + (double)i * num3);
        }
        hasArrival = ElfWispMotionRules.TryForetellArrival(series, num + 1, num2, 0.15, out var hours2);
        arrivalHours = hours + hours2;
        sampled = true;
        sampledAtSeconds = nowSeconds;
        sampledAtHours = hours;
        sampledFrom.Set(body);
    }
}
