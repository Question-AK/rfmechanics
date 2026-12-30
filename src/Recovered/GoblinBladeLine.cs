using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace rfmechanics;

internal static class GoblinBladeLine
{
    private sealed record Axis(double[] Guard, double[] Tip);

    private static readonly float[] FpStartDefault = new float[3] { 0.22f, -0.22f, 0.5f };

    private static readonly float[] FpEndDefault = new float[3] { 0.16f, 0.05f, 0.75f };

    private static readonly Dictionary<string, Axis?> measured = new Dictionary<string, Axis>();

    private static readonly Matrixf matrix = new Matrixf();

    private static bool warnedHandFallback;

    internal static Vec3d Point(ICoreClientAPI capi, EntityPlayer holder, bool firstPerson, float[] view, RFMechanicsConfig cfg, double t, bool left = false)
    {
        if (!firstPerson)
        {
            return ThirdPerson(capi, holder, cfg, t, left);
        }
        return FirstPerson(capi, holder, view, cfg, t, left);
    }

    private static Vec3d FirstPerson(ICoreClientAPI capi, EntityPlayer self, float[] view, RFMechanicsConfig cfg, double t, bool left)
    {
        float[] array = Triple(cfg.GoblinCoatDripFpStart, FpStartDefault);
        float[] array2 = Triple(cfg.GoblinCoatDripFpEnd, FpEndDefault);
        double num = GoblinCoatDripRules.FirstPersonScale(capi.Settings.Int["fieldOfView"], capi.Settings.Int["fpHandsFoV"]);
        double num2 = ((!left) ? 1 : (-1));
        return GoblinFlyGeometry.ViewPoint(GoblinFlyGeometry.Camera(self.CameraPos, view), view, num2 * GoblinCoatDripRules.Lerp(array[0], array2[0], t) * num, GoblinCoatDripRules.Lerp(array[1], array2[1], t) * num, GoblinCoatDripRules.Lerp(array[2], array2[2], t));
    }

    private static Vec3d ThirdPerson(ICoreClientAPI capi, EntityPlayer holder, RFMechanicsConfig cfg, double t, bool left)
    {
        ItemSlot itemSlot = (left ? holder.LeftHandItemSlot : holder.RightHandItemSlot);
        ItemStack itemStack = itemSlot?.Itemstack;
        if (itemSlot == null || itemStack == null || !ItemFishingPole.LoadHeldItemModelMatrix(matrix, holder, itemSlot, capi, !left))
        {
            if (!warnedHandFallback)
            {
                warnedHandFallback = true;
                capi.Logger.Notification("[rfmechanics] Goblin blade line: hand attachment unreadable, using the fixed hand offset");
            }
            return GoblinFlyGeometry.ThirdPersonHand(holder);
        }
        Axis axis = AxisFor(capi, itemStack, cfg);
        float[] array = Mat4f.MulWithVec4(matrix.Values, (float)GoblinCoatDripRules.Lerp(axis.Guard[0], axis.Tip[0], t), (float)GoblinCoatDripRules.Lerp(axis.Guard[1], axis.Tip[1], t), (float)GoblinCoatDripRules.Lerp(axis.Guard[2], axis.Tip[2], t), 1f);
        Vec3d cameraPos = capi.World.Player.Entity.CameraPos;
        return new Vec3d(cameraPos.X + (double)array[0], cameraPos.Y + (double)array[1], cameraPos.Z + (double)array[2]);
    }

    private static Axis AxisFor(ICoreClientAPI capi, ItemStack stack, RFMechanicsConfig cfg)
    {
        string key = stack.Collectible.Code?.ToString() ?? "";
        if (!measured.TryGetValue(key, out Axis value))
        {
            value = Measure(capi, stack);
            measured[key] = value;
        }
        return value ?? new Axis(new double[3], new double[3]
        {
            0.0,
            GoblinCoatDripRules.BladeBlocks(cfg.GoblinCoatDripBladeBlocks),
            0.0
        });
    }

    private static Axis? Measure(ICoreClientAPI capi, ItemStack stack)
    {
        AssetLocation assetLocation = stack.Item?.Shape?.Base;
        Shape shape = ((assetLocation == null) ? null : capi.TesselatorManager.GetCachedShape(assetLocation));
        if (shape?.Elements == null)
        {
            return null;
        }
        double[] array = new double[3]
        {
            double.MaxValue,
            double.MaxValue,
            double.MaxValue
        };
        double[] array2 = new double[3]
        {
            double.MinValue,
            double.MinValue,
            double.MinValue
        };
        ShapeElement[] elements = shape.Elements;
        for (int i = 0; i < elements.Length; i++)
        {
            Expand(elements[i], 0.0, 0.0, 0.0, array, array2);
        }
        for (int j = 0; j < 3; j++)
        {
            array[j] /= 16.0;
            array2[j] /= 16.0;
            if (array[j] > array2[j])
            {
                return null;
            }
        }
        int num = GoblinCoatDripRules.LongAxis(array2[0] - array[0], array2[1] - array[1], array2[2] - array[2]);
        bool flag = GoblinCoatDripRules.GuardAtMin(array[num], array2[num]);
        double[] array3 = new double[3];
        double[] array4 = new double[3];
        for (int k = 0; k < 3; k++)
        {
            array3[k] = (array4[k] = (array[k] + array2[k]) / 2.0);
        }
        array3[num] = (flag ? array[num] : array2[num]);
        array4[num] = (flag ? array2[num] : array[num]);
        return new Axis(array3, array4);
    }

    private static void Expand(ShapeElement element, double ox, double oy, double oz, double[] min, double[] max)
    {
        double[] array = element.From;
        double[] to = element.To;
        if (array == null || to == null || array.Length < 3 || to.Length < 3)
        {
            return;
        }
        double[] array2 = new double[3]
        {
            ox + array[0],
            oy + array[1],
            oz + array[2]
        };
        for (int i = 0; i < 3; i++)
        {
            double num = Math.Min(array[i], to[i]) + (array2[i] - array[i]);
            double num2 = Math.Max(array[i], to[i]) + (array2[i] - array[i]);
            if (num < min[i])
            {
                min[i] = num;
            }
            if (num2 > max[i])
            {
                max[i] = num2;
            }
        }
        if (element.Children != null)
        {
            ShapeElement[] children = element.Children;
            for (int j = 0; j < children.Length; j++)
            {
                Expand(children[j], array2[0], array2[1], array2[2], min, max);
            }
        }
    }

    private static float[] Triple(float[]? configured, float[] fallback)
    {
        if (configured == null || configured.Length < 3)
        {
            return fallback;
        }
        for (int i = 0; i < 3; i++)
        {
            if (float.IsNaN(configured[i]) || float.IsInfinity(configured[i]))
            {
                return fallback;
            }
        }
        return configured;
    }
}
