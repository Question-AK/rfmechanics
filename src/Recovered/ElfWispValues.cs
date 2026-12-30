using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace rfmechanics;

internal sealed class ElfWispValues
{
    private sealed class Key
    {
        internal string Name = "";

        internal double Min;

        internal double Max;

        internal bool Whole;

        internal double[] Default;

        internal Action<ElfWispValues, double[]> Set;
    }

    internal int[] SpringTint;

    internal int[] SummerTint;

    internal int[] AutumnTint;

    internal int[] WinterTint;

    internal int[] OffTint;

    internal int[] RainTint;

    internal double RainTintMix;

    internal Vec3f GlimpseColor = new Vec3f();

    internal double CueMinHalfSize;

    internal double CueMinPixels;

    internal double HeightRatio;

    internal double AmbientSizeScale;

    internal double CueAlpha;

    internal double AmbientAlpha;

    internal double GlimpseAlpha;

    internal double CueLife;

    internal double CueNearFadeStart;

    internal double CueNearFadeLength;

    internal double CueFarFadeShare;

    internal double AmbientLifeMin;

    internal double AmbientLifeSpan;

    internal double AmbientFadeIn;

    internal double AmbientFadeOut;

    internal double GlimpseFadeIn;

    internal double GlimpseFadeOut;

    internal double AmbientSpeedMin;

    internal double AmbientSpeedSpan;

    internal double BobAmplitude;

    internal double BobFrequency;

    internal double BobPhaseStep;

    internal double AmbientHeightMin;

    internal double AmbientHeightSpan;

    internal double RainSinkDepth;

    internal double FlickerShareMin;

    internal double FlickerShareSpan;

    internal double FlickerDepthMin;

    internal double FlickerDepthSpan;

    internal double JitterAmplitudeMin;

    internal double JitterAmplitudeSpan;

    internal double FlickerHzA;

    internal double FlickerHzASpan;

    internal double FlickerHzB;

    internal double FlickerHzBSpan;

    internal double JitterHz;

    internal double JitterHzSpan;

    internal Vec4f EllipseA = new Vec4f();

    internal Vec4f EllipseB = new Vec4f();

    internal Vec2f EllipseAEdge = new Vec2f();

    internal Vec2f EllipseBEdge = new Vec2f();

    internal Vec2f GlimpseBroken = new Vec2f();

    internal Vec2f GlimpseFeetFade = new Vec2f();

    internal Vec2f GlimpseTopFade = new Vec2f();

    internal float EllipseBWeight;

    internal float CueDiscardAlpha;

    internal float GlimpseDiscardAlpha;

    internal Vec3f GlimpseBand = new Vec3f();

    internal readonly ElfWispLookSettings Wisp = new ElfWispLookSettings();

    internal readonly ElfWispMotionSettings Motion = new ElfWispMotionSettings();

    internal readonly ElfWispAwarenessSettings Awareness = new ElfWispAwarenessSettings();

    internal readonly ElfWispJobSettings Jobs = new ElfWispJobSettings();

    internal readonly ElfWispChimeSettings Chime = new ElfWispChimeSettings();

    internal readonly ElfWispSongSettings Song = new ElfWispSongSettings();

    internal double OutlineWidth;

    internal double OutlineRim;

    internal double OutlineWaveAmplitude;

    internal double OutlineWaveSpeed;

    internal double OutlineWaveFrequency;

    internal double OutlineAlpha;

    internal double HaloSize;

    internal double CoreSize;

    internal double CoreAlpha;

    internal double CoreEdge;

    internal double CoreSpin;

    internal double CoreBob;

    internal double CoreBobHz;

    internal double TailLength;

    internal double TailSpeedLength;

    internal double TailMax;

    internal double TailTaper;

    internal double TailFade;

    internal double TailRise;

    internal double SparkleRate;

    internal double SparkleLife;

    internal double SparkleRise;

    internal double SparkleScale;

    internal double SparkleSpread;

    internal int CanopyBlocks;

    internal Vec2f HaloEdge = new Vec2f();

    private static readonly Vec4f RoundHalo = new Vec4f(0f, 0f, 1f, 1f);

    private static readonly Key[] Keys = new Key[209]
    {
        Season("seasonTintSpring", ElfSeason.Spring, (ElfWispValues v, int[] c) =>
        {
            v.SpringTint = c;
        }),
        Season("seasonTintSummer", ElfSeason.Summer, (ElfWispValues v, int[] c) =>
        {
            v.SummerTint = c;
        }),
        Season("seasonTintAutumn", ElfSeason.Autumn, (ElfWispValues v, int[] c) =>
        {
            v.AutumnTint = c;
        }),
        Season("seasonTintWinter", ElfSeason.Winter, (ElfWispValues v, int[] c) =>
        {
            v.WinterTint = c;
        }),
        Colour("seasonOffTint", (ElfWispValues v, int[] c) =>
        {
            v.OffTint = c;
        }, 190, 229, 235),
        Colour("rainTint", (ElfWispValues v, int[] c) =>
        {
            v.RainTint = c;
        }, 140, 162, 192),
        K("rainTintMix", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.RainTintMix = a[0];
        }, 0.65),
        K("glimpseColor", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.GlimpseColor = new Vec3f(F(a[0]), F(a[1]), F(a[2]));
        }, 0.7, 0.86, 0.91),
        K("cueMinHalfSize", 0.05, 8.0, (ElfWispValues v, double[] a) =>
        {
            v.CueMinHalfSize = a[0];
        }, 0.65),
        K("cueMinPixels", 0.0, 512.0, (ElfWispValues v, double[] a) =>
        {
            v.CueMinPixels = a[0];
        }, 28.0),
        K("wispHeightRatio", 0.05, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.HeightRatio = a[0];
        }, 0.7),
        K("ambientSizeScale", 0.05, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.AmbientSizeScale = a[0];
        }, 0.45),
        K("cueAlpha", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.CueAlpha = a[0];
        }, 0.9),
        K("ambientAlpha", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.AmbientAlpha = a[0];
        }, 0.55),
        K("glimpseAlpha", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.GlimpseAlpha = a[0];
        }, 0.3),
        K("cueLife", 0.05, 10.0, (ElfWispValues v, double[] a) =>
        {
            v.CueLife = a[0];
        }, 0.9),
        K("cueNearFadeStart", 0.0, 64.0, (ElfWispValues v, double[] a) =>
        {
            v.CueNearFadeStart = a[0];
        }, 5.0),
        K("cueNearFadeLength", 0.01, 64.0, (ElfWispValues v, double[] a) =>
        {
            v.CueNearFadeLength = a[0];
        }, 2.0),
        K("cueFarFadeShare", 0.001, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.CueFarFadeShare = a[0];
        }, 0.08),
        K("ambientLifeMin", 0.1, 60.0, (ElfWispValues v, double[] a) =>
        {
            v.AmbientLifeMin = a[0];
        }, 4.0),
        K("ambientLifeSpan", 0.0, 60.0, (ElfWispValues v, double[] a) =>
        {
            v.AmbientLifeSpan = a[0];
        }, 3.0),
        K("ambientFadeIn", 0.01, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.AmbientFadeIn = a[0];
        }, 0.25),
        K("ambientFadeOut", 0.01, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.AmbientFadeOut = a[0];
        }, 0.4),
        K("glimpseFadeIn", 0.001, 10.0, (ElfWispValues v, double[] a) =>
        {
            v.GlimpseFadeIn = a[0];
        }, 0.08),
        K("glimpseFadeOut", 0.001, 10.0, (ElfWispValues v, double[] a) =>
        {
            v.GlimpseFadeOut = a[0];
        }, 0.45),
        K("glimpseAimTolerance", 0.5, 3.0, (ElfWispValues v, double[] a) =>
        {
            v.Wisp.AimTolerance = a[0];
        }, 1.5),
        K("ambientSpeedMin", 0.0, 5.0, (ElfWispValues v, double[] a) =>
        {
            v.AmbientSpeedMin = a[0];
        }, 0.15),
        K("ambientSpeedSpan", 0.0, 5.0, (ElfWispValues v, double[] a) =>
        {
            v.AmbientSpeedSpan = a[0];
        }, 0.25),
        K("ambientBobAmplitude", 0.0, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.BobAmplitude = a[0];
        }, 0.2),
        K("ambientBobFrequency", 0.0, 20.0, (ElfWispValues v, double[] a) =>
        {
            v.BobFrequency = a[0];
        }, 0.9),
        K("ambientBobPhaseStep", 0.0, 10.0, (ElfWispValues v, double[] a) =>
        {
            v.BobPhaseStep = a[0];
        }, 2.399963),
        K("ambientHeightMin", 0.0, 16.0, (ElfWispValues v, double[] a) =>
        {
            v.AmbientHeightMin = a[0];
        }, 1.2),
        K("ambientHeightSpan", 0.0, 16.0, (ElfWispValues v, double[] a) =>
        {
            v.AmbientHeightSpan = a[0];
        }, 2.8),
        K("rainSinkDepth", 0.0, 8.0, (ElfWispValues v, double[] a) =>
        {
            v.RainSinkDepth = a[0];
        }, 0.9),
        K("stormFlickerShareMin", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.FlickerShareMin = a[0];
        }, 0.15),
        K("stormFlickerShareSpan", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.FlickerShareSpan = a[0];
        }, 0.45),
        K("stormFlickerDepthMin", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.FlickerDepthMin = a[0];
        }, 0.25),
        K("stormFlickerDepthSpan", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.FlickerDepthSpan = a[0];
        }, 0.65),
        K("stormJitterAmplitudeMin", 0.0, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.JitterAmplitudeMin = a[0];
        }, 0.5),
        K("stormJitterAmplitudeSpan", 0.0, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.JitterAmplitudeSpan = a[0];
        }, 0.7),
        K("stormFlickerHzA", 0.0, 60.0, (ElfWispValues v, double[] a) =>
        {
            v.FlickerHzA = a[0];
        }, 9.0),
        K("stormFlickerHzASpan", 0.0, 60.0, (ElfWispValues v, double[] a) =>
        {
            v.FlickerHzASpan = a[0];
        }, 5.0),
        K("stormFlickerHzB", 0.0, 60.0, (ElfWispValues v, double[] a) =>
        {
            v.FlickerHzB = a[0];
        }, 17.0),
        K("stormFlickerHzBSpan", 0.0, 60.0, (ElfWispValues v, double[] a) =>
        {
            v.FlickerHzBSpan = a[0];
        }, 8.0),
        K("stormJitterHz", 0.0, 60.0, (ElfWispValues v, double[] a) =>
        {
            v.JitterHz = a[0];
        }, 0.06),
        K("stormJitterHzSpan", 0.0, 60.0, (ElfWispValues v, double[] a) =>
        {
            v.JitterHzSpan = a[0];
        }, 0.06),
        K("cueEllipseA", -4.0, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.EllipseA = new Vec4f(F(a[0]), F(a[1]), F(a[2]), F(a[3]));
        }, -0.22, 0.12, 0.72, 0.26),
        K("cueEllipseAEdge", 0.0, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.EllipseAEdge = new Vec2f(F(a[0]), F(a[1]));
        }, 0.2, 1.0),
        K("cueEllipseB", -4.0, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.EllipseB = new Vec4f(F(a[0]), F(a[1]), F(a[2]), F(a[3]));
        }, 0.27, -0.17, 0.5, 0.2),
        K("cueEllipseBEdge", 0.0, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.EllipseBEdge = new Vec2f(F(a[0]), F(a[1]));
        }, 0.1, 1.0),
        K("cueEllipseBWeight", 0.0, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.EllipseBWeight = F(a[0]);
        }, 0.8),
        K("cueDiscardAlpha", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.CueDiscardAlpha = F(a[0]);
        }, 0.002),
        K("glimpseBand", 0.0, 200.0, (ElfWispValues v, double[] a) =>
        {
            v.GlimpseBand = new Vec3f(F(a[0]), F(a[1]), F(a[2]));
        }, 4.0, 19.0, 2.0),
        K("glimpseBroken", -2.0, 2.0, (ElfWispValues v, double[] a) =>
        {
            v.GlimpseBroken = new Vec2f(F(a[0]), F(a[1]));
        }, -0.3, 0.25),
        K("glimpseFeetFade", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.GlimpseFeetFade = new Vec2f(F(a[0]), F(a[1]));
        }, 0.0, 0.08),
        K("glimpseTopFade", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.GlimpseTopFade = new Vec2f(F(a[0]), F(a[1]));
        }, 0.86, 1.0),
        K("glimpseDiscardAlpha", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.GlimpseDiscardAlpha = F(a[0]);
        }, 0.004),
        Colour("wispCoreSpring", (ElfWispValues v, int[] c) =>
        {
            v.Wisp.SpringCore = c;
        }, 225, 255, 220),
        Colour("wispCoreSummer", (ElfWispValues v, int[] c) =>
        {
            v.Wisp.SummerCore = c;
        }, 255, 255, 255),
        Colour("wispCoreAutumn", (ElfWispValues v, int[] c) =>
        {
            v.Wisp.AutumnCore = c;
        }, 225, 205, 255),
        Colour("wispCoreWinter", (ElfWispValues v, int[] c) =>
        {
            v.Wisp.WinterCore = c;
        }, 60, 60, 70),
        Colour("wispHaloSpring", (ElfWispValues v, int[] c) =>
        {
            v.Wisp.SpringHalo = c;
        }, 120, 230, 110),
        Colour("wispHaloSummer", (ElfWispValues v, int[] c) =>
        {
            v.Wisp.SummerHalo = c;
        }, 110, 180, 255),
        Colour("wispHaloAutumn", (ElfWispValues v, int[] c) =>
        {
            v.Wisp.AutumnHalo = c;
        }, 175, 110, 230),
        Colour("wispHaloWinter", (ElfWispValues v, int[] c) =>
        {
            v.Wisp.WinterHalo = c;
        }, 190, 195, 205),
        K("wispHaloAlphaSpring", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.Wisp.SpringHaloAlpha = a[0];
        }, 1.0),
        K("wispHaloAlphaSummer", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.Wisp.SummerHaloAlpha = a[0];
        }, 1.0),
        K("wispHaloAlphaAutumn", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.Wisp.AutumnHaloAlpha = a[0];
        }, 1.0),
        K("wispHaloAlphaWinter", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.Wisp.WinterHaloAlpha = a[0];
        }, 0.45),
        K("wispMoonWhiten", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.Wisp.MoonWhiten = a[0];
        }, 0.8),
        K("wispMoonScale", 1.0, 1.4, (ElfWispValues v, double[] a) =>
        {
            v.Wisp.MoonScale = a[0];
        }, 1.4),
        K("wispDayAlpha", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.Wisp.DayAlpha = a[0];
        }, 0.3),
        K("wispDuskLight", 0.0, 2.0, (ElfWispValues v, double[] a) =>
        {
            v.Wisp.DuskLight = a[0];
        }, 0.4),
        K("wispDayLight", 0.0, 2.0, (ElfWispValues v, double[] a) =>
        {
            v.Wisp.DayLight = a[0];
        }, 0.8),
        K("wispLightEaseSeconds", 0.5, 10.0, (ElfWispValues v, double[] a) =>
        {
            v.Wisp.LightEase = a[0];
        }, 1.0),
        K("wispLeafVeil", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.Wisp.LeafVeil = a[0];
        }, 1.0),
        K("wispLeafVeilSeconds", 0.5, 10.0, (ElfWispValues v, double[] a) =>
        {
            v.Wisp.LeafVeilSeconds = a[0];
        }, 0.5),
        K("wispLeafVeilCheckSeconds", 0.05, 2.0, (ElfWispValues v, double[] a) =>
        {
            v.Wisp.LeafVeilCheck = a[0];
        }, 0.2),
        K("wispCanopyBlocks", 0.0, 16.0, (ElfWispValues v, double[] a) =>
        {
            v.CanopyBlocks = (int)a[0];
        }, 8.0),
        K("wispHaloSize", 0.05, 8.0, (ElfWispValues v, double[] a) =>
        {
            v.HaloSize = a[0];
        }, 1.25),
        K("wispHaloEdge", 0.0, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.HaloEdge = new Vec2f(F(a[0]), F(a[1]));
        }, 0.05, 1.0),
        K("wispCoreSize", 0.0, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.CoreSize = a[0];
        }, 0.3),
        K("wispCoreAlpha", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.CoreAlpha = a[0];
        }, 0.85),
        K("wispCoreEdge", 0.001, 0.5, (ElfWispValues v, double[] a) =>
        {
            v.CoreEdge = a[0];
        }, 0.35),
        K("wispCoreSpin", 0.0, 10.0, (ElfWispValues v, double[] a) =>
        {
            v.CoreSpin = a[0];
        }, 0.6),
        K("wispCoreBob", 0.0, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.CoreBob = a[0];
        }, 0.12),
        K("wispCoreBobHz", 0.0, 10.0, (ElfWispValues v, double[] a) =>
        {
            v.CoreBobHz = a[0];
        }, 0.4),
        K("wispTailLength", 0.0, 16.0, (ElfWispValues v, double[] a) =>
        {
            v.TailLength = a[0];
        }, 0.6),
        K("wispTailSpeedLength", 0.0, 16.0, (ElfWispValues v, double[] a) =>
        {
            v.TailSpeedLength = a[0];
        }, 1.5),
        K("wispTailMax", 0.0, 16.0, (ElfWispValues v, double[] a) =>
        {
            v.TailMax = a[0];
        }, 3.0),
        K("wispTailTaper", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.TailTaper = a[0];
        }, 0.65),
        K("wispTailFade", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.TailFade = a[0];
        }, 0.55),
        K("wispTailRise", 0.0, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.TailRise = a[0];
        }, 0.6),
        K("wispSparkleRate", 0.0, 20.0, (ElfWispValues v, double[] a) =>
        {
            v.SparkleRate = a[0];
        }, 3.0),
        K("wispSparkleLife", 0.05, 10.0, (ElfWispValues v, double[] a) =>
        {
            v.SparkleLife = a[0];
        }, 1.4),
        K("wispSparkleRise", 0.0, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.SparkleRise = a[0];
        }, 0.35),
        K("wispSparkleScale", 0.01, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.SparkleScale = a[0];
        }, 0.3),
        K("wispSparkleSpread", 0.0, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.SparkleSpread = a[0];
        }, 0.25),
        K("wispCurveAmount", 0.0, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.Motion.CurveAmount = a[0];
        }, 0.6),
        K("wispCurveSpeed", 0.0, 10.0, (ElfWispValues v, double[] a) =>
        {
            v.Motion.CurveSpeed = a[0];
        }, 0.8),
        K("wispTerrainFade", 0.05, 5.0, (ElfWispValues v, double[] a) =>
        {
            v.Motion.TerrainFade = a[0];
        }, 0.3),
        K("wispOverFade", 0.05, 10.0, (ElfWispValues v, double[] a) =>
        {
            v.Motion.OverFade = a[0];
        }, 1.5),
        K("wispSpawnSeconds", 0.05, 30.0, (ElfWispValues v, double[] a) =>
        {
            v.Motion.SpawnSeconds = a[0];
        }, 0.6),
        K("wispStillSeconds", 0.0, 120.0, (ElfWispValues v, double[] a) =>
        {
            v.Motion.StillSeconds = a[0];
        }, 4.0),
        K("wispDriftSpeed", 0.0, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.Motion.DriftSpeed = a[0];
        }, 0.35),
        K("wispDriftStop", 0.0, 16.0, (ElfWispValues v, double[] a) =>
        {
            v.Motion.DriftStop = a[0];
        }, 2.5),
        K("wispScatterSpeed", 0.0, 16.0, (ElfWispValues v, double[] a) =>
        {
            v.Motion.ScatterSpeed = a[0];
        }, 3.0),
        K("wispRainSlow", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.Motion.RainSlow = a[0];
        }, 0.4),
        K("wispRainDim", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.Motion.RainDim = a[0];
        }, 0.6),
        K("wispRainDroopSeconds", 0.05, 10.0, (ElfWispValues v, double[] a) =>
        {
            v.Motion.RainDroopSeconds = a[0];
        }, 1.5),
        K("wispDripSpeed", 0.0, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.Motion.DripSpeed = a[0];
        }, 0.6),
        K("wispDripDroop", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.Motion.DripDroop = a[0];
        }, 0.75),
        K("wispForetellSeconds", 5.0, 3600.0, (ElfWispValues v, double[] a) =>
        {
            v.Motion.ForetellSeconds = a[0];
        }, 120.0),
        K("wispForetellSamples", 1.0, 48.0, (ElfWispValues v, double[] a) =>
        {
            v.Motion.ForetellSamples = (int)a[0];
        }, 12.0),
        K("wispForetellMoveBlocks", 0.0, 256.0, (ElfWispValues v, double[] a) =>
        {
            v.Motion.ForetellMoveBlocks = a[0];
        }, 64.0),
        K("wispForetellMaxStrength", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.Motion.ForetellMaxStrength = a[0];
        }, 0.6),
        K("wispRoamSpring", 0.0, 16.0, (ElfWispValues v, double[] a) =>
        {
            v.Motion.SpringRoam = a[0];
        }, 5.0),
        K("wispRoamSummer", 0.0, 16.0, (ElfWispValues v, double[] a) =>
        {
            v.Motion.SummerRoam = a[0];
        }, 3.0),
        K("wispRoamAutumn", 0.0, 16.0, (ElfWispValues v, double[] a) =>
        {
            v.Motion.AutumnRoam = a[0];
        }, 2.5),
        K("wispRoamWinter", 0.0, 16.0, (ElfWispValues v, double[] a) =>
        {
            v.Motion.WinterRoam = a[0];
        }, 1.2),
        K("wispAnchorProbes", 0.0, 32.0, (ElfWispValues v, double[] a) =>
        {
            v.Motion.AnchorProbes = (int)a[0];
        }, 4.0),
        K("wispSeekerScanSeconds", 0.2, 10.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.ScanSeconds = a[0];
        }, 1.0),
        K("wispSeekerRingMin", 1.0, 16.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.RingMin = a[0];
        }, 3.0),
        K("wispSeekerRingMax", 1.0, 16.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.RingMax = a[0];
        }, 5.0),
        K("wispSeekerHeightMin", 0.0, 8.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.HeightMin = a[0];
        }, 1.5),
        K("wispSeekerHeightMax", 0.0, 8.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.HeightMax = a[0];
        }, 3.0),
        K("wispSeekerSpeed", 0.1, 16.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.SeekerSpeed = a[0];
        }, 2.0),
        K("wispSeekerFollowLag", 0.05, 10.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.SeekerLag = a[0];
        }, 1.5),
        K("wispSeekerUnderground", 0.0, 32.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.Underground = a[0];
        }, 3.0),
        K("wispSeekerCooldown", 0.0, 120.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.Cooldown = a[0];
        }, 8.0),
        K("wispSeekerFigureHeight", 2.0, 3.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.FigureHeight = a[0];
        }, 2.5),
        K("wispWandererShare", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.WandererShare = a[0];
        }, 0.4),
        K("wispWandererMin", 1.0, 64.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.WandererMin = a[0];
        }, 8.0),
        K("wispWandererMax", 1.0, 64.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.WandererMax = a[0];
        }, 24.0),
        K("wispWandererSpeed", 0.0, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.WandererSpeed = a[0];
        }, 0.3),
        K("wispLanternWalkSpeed", 0.05, 8.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.WalkSpeed = a[0];
        }, 0.5),
        K("wispLanternWalkSeconds", 0.0, 30.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.WalkSeconds = a[0];
        }, 1.0),
        K("wispLanternRollSeconds", 1.0, 120.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.RollSeconds = a[0];
        }, 10.0),
        K("wispLanternStopSeconds", 0.0, 60.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.StopSeconds = a[0];
        }, 3.0),
        K("wispLanternAheadMin", 0.5, 16.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.AheadMin = a[0];
        }, 2.0),
        K("wispLanternAheadMax", 0.5, 16.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.AheadMax = a[0];
        }, 4.0),
        K("wispLanternHeightMin", 0.0, 8.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.LanternHeightMin = a[0];
        }, 2.0),
        K("wispLanternHeightMax", 0.0, 8.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.LanternHeightMax = a[0];
        }, 2.5),
        K("wispLanternLag", 0.05, 10.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.LanternLag = a[0];
        }, 0.6),
        K("wispLanternLightFade", 0.05, 10.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.LightFade = a[0];
        }, 1.0),
        K("wispLanternGapMin", 0.0, 5.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.GapMin = a[0];
        }, 0.4),
        K("wispLanternGapMax", 0.0, 5.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.GapMax = a[0];
        }, 1.5),
        K("wispCalmFadeSeconds", 0.05, 10.0, (ElfWispValues v, double[] a) =>
        {
            v.Jobs.CalmFade = a[0];
        }, 1.0),
        K("awarenessReach", 0.0, 64.0, (ElfWispValues v, double[] a) =>
        {
            v.Awareness.Reach = a[0];
        }, 16.0),
        K("awarenessSpeed", 0.1, 1.5, (ElfWispValues v, double[] a) =>
        {
            v.Awareness.Speed = a[0];
        }, 1.5),
        K("awarenessFade", 0.05, 10.0, (ElfWispValues v, double[] a) =>
        {
            v.Awareness.Fade = a[0];
        }, 2.0),
        K("awarenessLoopSeconds", 1.0, 1.5, (ElfWispValues v, double[] a) =>
        {
            v.Awareness.LoopSeconds = a[0];
        }, 1.2),
        K("awarenessLoopSize", 0.8, 1.2, (ElfWispValues v, double[] a) =>
        {
            v.Awareness.LoopSize = a[0];
        }, 1.0),
        K("awarenessHoverHeight", 1.5, 3.0, (ElfWispValues v, double[] a) =>
        {
            v.Awareness.HoverHeight = a[0];
        }, 2.0),
        K("awarenessHoverMin", 15.0, 30.0, (ElfWispValues v, double[] a) =>
        {
            v.Awareness.HoverMin = a[0];
        }, 15.0),
        K("awarenessHoverMax", 15.0, 30.0, (ElfWispValues v, double[] a) =>
        {
            v.Awareness.HoverMax = a[0];
        }, 30.0),
        K("awarenessAckSeconds", 0.4, 0.6, (ElfWispValues v, double[] a) =>
        {
            v.Awareness.AckSeconds = a[0];
        }, 0.5),
        K("awarenessAckBrighten", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.Awareness.AckBrighten = a[0];
        }, 0.6),
        K("awarenessAckDip", 0.3, 0.5, (ElfWispValues v, double[] a) =>
        {
            v.Awareness.AckDip = a[0];
        }, 0.4),
        K("awarenessPulseAmount", 0.0, 0.3, (ElfWispValues v, double[] a) =>
        {
            v.Awareness.PulseAmount = a[0];
        }, 0.12),
        K("awarenessPulseHz", 0.1, 2.0, (ElfWispValues v, double[] a) =>
        {
            v.Awareness.PulseHz = a[0];
        }, 0.6),
        K("outlineWidth", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.OutlineWidth = a[0];
        }, 0.06),
        K("outlineRim", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.OutlineRim = a[0];
        }, 0.55),
        K("outlineWaveAmplitude", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.OutlineWaveAmplitude = a[0];
        }, 0.035),
        K("outlineWaveSpeed", 0.0, 30.0, (ElfWispValues v, double[] a) =>
        {
            v.OutlineWaveSpeed = a[0];
        }, 3.0),
        K("outlineWaveFrequency", 0.0, 60.0, (ElfWispValues v, double[] a) =>
        {
            v.OutlineWaveFrequency = a[0];
        }, 6.0),
        K("outlineAlpha", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.OutlineAlpha = a[0];
        }, 0.75),
        K("chimeVolume", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.Chime.Volume = a[0];
        }, 0.18),
        K("chimeVolumeSpring", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.Chime.VolumeSpring = a[0];
        }, 1.0),
        K("chimeVolumeSummer", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.Chime.VolumeSummer = a[0];
        }, 1.0),
        K("chimeVolumeAutumn", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.Chime.VolumeAutumn = a[0];
        }, 0.8),
        K("chimeVolumeWinter", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.Chime.VolumeWinter = a[0];
        }, 0.45),
        K("chimeSpringSemitones", -12.0, 12.0, (ElfWispValues v, double[] a) =>
        {
            v.Chime.SpringSemitones = (int)a[0];
        }, 7.0),
        K("chimeSummerSemitones", -12.0, 12.0, (ElfWispValues v, double[] a) =>
        {
            v.Chime.SummerSemitones = (int)a[0];
        }, 3.0),
        K("chimeAutumnSemitones", -12.0, 12.0, (ElfWispValues v, double[] a) =>
        {
            v.Chime.AutumnSemitones = (int)a[0];
        }, -2.0),
        K("chimeWinterSemitones", -12.0, 12.0, (ElfWispValues v, double[] a) =>
        {
            v.Chime.WinterSemitones = (int)a[0];
        }, -7.0),
        K("chimeNotes", 1.0, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.Chime.Notes = (int)a[0];
        }, 4.0),
        K("chimeNotesMin", 1.0, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.Chime.NotesMin = (int)a[0];
        }, 1.0),
        K("chimeNoteGap", 0.1, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.Chime.NoteGap = a[0];
        }, 0.24),
        K("chimeGapSpread", 0.0, 0.9, (ElfWispValues v, double[] a) =>
        {
            v.Chime.GapSpread = a[0];
        }, 0.5),
        K("chimeVolumeSpread", 0.0, 0.6, (ElfWispValues v, double[] a) =>
        {
            v.Chime.VolumeSpread = a[0];
        }, 0.3),
        K("chimeRange", 4.0, 64.0, (ElfWispValues v, double[] a) =>
        {
            v.Chime.Range = a[0];
        }, 24.0),
        K("chimeCooldown", 0.1, 30.0, (ElfWispValues v, double[] a) =>
        {
            v.Chime.Cooldown = a[0];
        }, 4.0),
        K("wispSongRange", 0.0, 64.0, (ElfWispValues v, double[] a) =>
        {
            v.Song.Range = a[0];
        }, 16.0),
        K("wispSongSoundRange", 4.0, 64.0, (ElfWispValues v, double[] a) =>
        {
            v.Song.SoundRange = a[0];
        }, 16.0),
        K("wispSongIntervalMin", 5.0, 300.0, (ElfWispValues v, double[] a) =>
        {
            v.Song.IntervalMin = a[0];
        }, 20.0),
        K("wispSongIntervalMax", 5.0, 300.0, (ElfWispValues v, double[] a) =>
        {
            v.Song.IntervalMax = a[0];
        }, 40.0),
        K("wispSongNotesMin", 2.0, 6.0, (ElfWispValues v, double[] a) =>
        {
            v.Song.NotesMin = (int)a[0];
        }, 2.0),
        K("wispSongNotesMax", 2.0, 6.0, (ElfWispValues v, double[] a) =>
        {
            v.Song.NotesMax = (int)a[0];
        }, 6.0),
        K("wispSongVolumeMin", 0.1, 0.5, (ElfWispValues v, double[] a) =>
        {
            v.Song.VolumeMin = a[0];
        }, 0.1),
        K("wispSongVolumeMax", 0.1, 0.5, (ElfWispValues v, double[] a) =>
        {
            v.Song.VolumeMax = a[0];
        }, 0.5),
        K("wispSongGapMin", 0.2, 3.0, (ElfWispValues v, double[] a) =>
        {
            v.Song.GapMin = a[0];
        }, 0.3),
        K("wispSongGapMax", 0.2, 3.0, (ElfWispValues v, double[] a) =>
        {
            v.Song.GapMax = a[0];
        }, 1.2),
        K("wispJoinMax", 0.0, 3.0, (ElfWispValues v, double[] a) =>
        {
            v.Song.JoinMax = (int)a[0];
        }, 3.0),
        K("wispJoinRange", 0.0, 16.0, (ElfWispValues v, double[] a) =>
        {
            v.Song.JoinRange = a[0];
        }, 12.0),
        K("wispJoinSpeed", 0.5, 16.0, (ElfWispValues v, double[] a) =>
        {
            v.Song.JoinSpeed = a[0];
        }, 4.0),
        K("wispJoinDartReach", 0.0, 4.0, (ElfWispValues v, double[] a) =>
        {
            v.Song.DartReach = a[0];
        }, 1.2),
        K("wispJoinDartChance", 0.0, 1.0, (ElfWispValues v, double[] a) =>
        {
            v.Song.DartChance = a[0];
        }, 0.25),
        K("wispJoinDriftSpeed", 0.1, 8.0, (ElfWispValues v, double[] a) =>
        {
            v.Song.DriftSpeed = a[0];
        }, 0.9),
        K("wispJoinDriftSeconds", 1.0, 30.0, (ElfWispValues v, double[] a) =>
        {
            v.Song.DriftSeconds = a[0];
        }, 4.0),
        K("wispJoinRoamRadiusMin", 0.5, 8.0, (ElfWispValues v, double[] a) =>
        {
            v.Song.RoamRadiusMin = a[0];
        }, 1.5),
        K("wispJoinRoamRadiusMax", 0.5, 8.0, (ElfWispValues v, double[] a) =>
        {
            v.Song.RoamRadiusMax = a[0];
        }, 5.0),
        K("wispJoinRoamHeightMin", 0.0, 8.0, (ElfWispValues v, double[] a) =>
        {
            v.Song.RoamHeightMin = a[0];
        }, 0.5),
        K("wispJoinRoamHeightMax", 0.0, 8.0, (ElfWispValues v, double[] a) =>
        {
            v.Song.RoamHeightMax = a[0];
        }, 4.0),
        K("wispJoinLingerMin", 0.0, 30.0, (ElfWispValues v, double[] a) =>
        {
            v.Song.LingerMin = a[0];
        }, 2.0),
        K("wispJoinLingerMax", 0.0, 30.0, (ElfWispValues v, double[] a) =>
        {
            v.Song.LingerMax = a[0];
        }, 4.0),
        K("wispHarmonyShare", 0.0, 0.8, (ElfWispValues v, double[] a) =>
        {
            v.Song.HarmonyShare = a[0];
        }, 0.5),
        K("wispHarmonyGapMin", 0.5, 30.0, (ElfWispValues v, double[] a) =>
        {
            v.Song.HarmonyGapMin = a[0];
        }, 1.5),
        K("wispHarmonyGapMax", 0.5, 30.0, (ElfWispValues v, double[] a) =>
        {
            v.Song.HarmonyGapMax = a[0];
        }, 4.0)
    };

    private static readonly string[] TextKeys = new string[2] { "chimeSounds", "wispSongSound" };

    internal static int KeyCount => Keys.Length + TextKeys.Length;

    internal void SeasonTint(ElfSeason season, out int r, out int g, out int b)
    {
        int[] array = season switch
        {
            ElfSeason.Spring => SpringTint, 
            ElfSeason.Summer => SummerTint, 
            ElfSeason.Autumn => AutumnTint, 
            _ => WinterTint, 
        };
        r = array[0];
        g = array[1];
        b = array[2];
    }

    internal void ApplyCueShader(IShaderProgram shader)
    {
        shader.Uniform("ellipseA", EllipseA);
        shader.Uniform("edgeA", EllipseAEdge);
        shader.Uniform("ellipseB", EllipseB);
        shader.Uniform("edgeB", EllipseBEdge);
        shader.Uniform("weightB", EllipseBWeight);
        shader.Uniform("discardAlpha", CueDiscardAlpha);
    }

    internal void ApplyWispShader(IShaderProgram shader)
    {
        shader.Uniform("ellipseA", RoundHalo);
        shader.Uniform("edgeA", HaloEdge);
        shader.Uniform("ellipseB", RoundHalo);
        shader.Uniform("edgeB", HaloEdge);
        shader.Uniform("weightB", 0f);
        shader.Uniform("discardAlpha", CueDiscardAlpha);
    }

    internal void ApplyGlimpseShader(IShaderProgram shader)
    {
        shader.Uniform("glimpseColor", GlimpseColor);
        shader.Uniform("bandFrequency", GlimpseBand);
        shader.Uniform("brokenEdge", GlimpseBroken);
        shader.Uniform("feetFade", GlimpseFeetFade);
        shader.Uniform("topFade", GlimpseTopFade);
        shader.Uniform("discardAlpha", GlimpseDiscardAlpha);
    }

    private static Key K(string name, double min, double max, Action<ElfWispValues, double[]> set, params double[] defaults)
    {
        return new Key
        {
            Name = name,
            Min = min,
            Max = max,
            Set = set,
            Default = defaults
        };
    }

    private static Key Colour(string name, Action<ElfWispValues, int[]> set, int r, int g, int b)
    {
        Key key = new Key();
        key.Name = name;
        key.Min = 0.0;
        key.Max = 255.0;
        key.Whole = true;
        key.Set = (ElfWispValues v, double[] a) =>
        {
            set(v, new int[3]
            {
                (int)a[0],
                (int)a[1],
                (int)a[2]
            });
        };
        key.Default = new double[3] { r, g, b };
        return key;
    }

    private static Key Season(string name, ElfSeason season, Action<ElfWispValues, int[]> set)
    {
        ElfSeasonRules.Tint(season, out var r, out var g, out var b);
        return Colour(name, set, r, g, b);
    }

    private static float F(double value)
    {
        return (float)value;
    }

    internal static bool IsKey(string name)
    {
        if (!Keys.Any((Key k) => k.Name == name))
        {
            return TextKeys.Contains(name);
        }
        return true;
    }

    internal static ElfWispValues Defaults()
    {
        ElfWispValues elfWispValues = new ElfWispValues();
        Key[] keys = Keys;
        foreach (Key key in keys)
        {
            key.Set(elfWispValues, key.Default);
        }
        elfWispValues.Chime.Sounds = new string[1] { "game:sounds/voice/altoflute" };
        return elfWispValues;
    }

    internal static ElfWispValues Build(JObject? preset, JObject? defaults, List<string> problems, out int fromFile)
    {
        ElfWispValues elfWispValues = new ElfWispValues();
        fromFile = 0;
        Key[] keys = Keys;
        foreach (Key key in keys)
        {
            JToken jToken = preset?[key.Name] ?? defaults?[key.Name];
            double[] read = null;
            string why;
            if (jToken == null)
            {
                if (defaults != null)
                {
                    problems.Add("missing " + key.Name);
                }
            }
            else if (!TryRead(key, jToken, out read, out why))
            {
                problems.Add(key.Name + " " + why);
            }
            key.Set(elfWispValues, read ?? key.Default);
            if (read != null)
            {
                fromFile++;
            }
        }
        string[] textKeys = TextKeys;
        foreach (string text in textKeys)
        {
            JToken jToken2 = preset?[text] ?? defaults?[text];
            if (jToken2 == null)
            {
                if (defaults != null)
                {
                    problems.Add("missing " + text);
                }
            }
            else if (text == "chimeSounds")
            {
                string[] array = ((jToken2 is JArray source) ? (from v in source.OfType<JValue>()
                    where v.Type == JTokenType.String && !string.IsNullOrWhiteSpace((string?)(JToken?)v)
                    select ((string?)(JToken?)v).Trim()).ToArray() : Array.Empty<string>());
                if (array.Length != 0)
                {
                    elfWispValues.Chime.Sounds = array;
                    fromFile++;
                }
                else
                {
                    problems.Add(text + " needs a list of sound paths");
                }
            }
            else if (jToken2 is JValue { Type: JTokenType.String } jValue && !string.IsNullOrWhiteSpace((string?)(JToken?)jValue))
            {
                elfWispValues.Song.Sound = ((string?)(JToken?)jValue).Trim();
                fromFile++;
            }
            else
            {
                problems.Add(text + " needs a sound path");
            }
        }
        return elfWispValues;
    }

    private static bool TryRead(Key key, JToken token, out double[]? read, out string why)
    {
        read = null;
        why = "";
        int num = key.Default.Length;
        JToken[] array;
        if (num != 1)
        {
            array = ((token is JArray jArray && jArray.Count == num) ? jArray.ToArray() : Array.Empty<JToken>());
        }
        else
        {
            array = new JToken[1] { token };
        }
        if (array.Length != num)
        {
            why = $"needs {num} numbers";
            return false;
        }
        double[] array2 = new double[num];
        for (int i = 0; i < num; i++)
        {
            if (array[i].Type != JTokenType.Float && array[i].Type != JTokenType.Integer)
            {
                why = "is not a number";
                return false;
            }
            double num2 = array[i].Value<double>();
            if (!double.IsFinite(num2) || num2 < key.Min || num2 > key.Max)
            {
                why = $"is outside {key.Min}..{key.Max}";
                return false;
            }
            if (key.Whole && num2 != Math.Floor(num2))
            {
                why = "needs whole numbers";
                return false;
            }
            array2[i] = num2;
        }
        read = array2;
        return true;
    }
}
