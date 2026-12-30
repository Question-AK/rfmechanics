using System;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace rfmechanics;

internal static class GoblinRotAuraState
{
    internal const string LevelKey = "rfmechanics:rotAuraLevel";
    internal const string MealDayKey = "rfmechanics:rotAuraMealDay";
    internal const string SnapshotKey = "rfmechanics:rotAura";

    private static readonly string[] LeanKeys = new string[3] { "leanX", "leanY", "leanZ" };

    internal static GoblinAuraShape Read(Entity entity, RFMechanicsConfig cfg)
    {
        var wa = entity.WatchedAttributes;
        return GoblinAuraMath.Evaluate(wa.HasAttribute(MealDayKey), wa.GetDouble(LevelKey),
            entity.World.Calendar.TotalDays - wa.GetDouble(MealDayKey, entity.World.Calendar.TotalDays), cfg);
    }

    internal static void EatRot(Entity entity, RFMechanicsConfig cfg)
    {
        Migrate(entity, cfg);
        Set(entity, GoblinAuraMath.AfterBite(Read(entity, cfg), cfg), entity.World.Calendar.TotalDays);
        entity.GetBehavior<GoblinRotAuraBehavior>()?.Refresh();
    }

    internal static void Set(Entity entity, double level, double mealDay)
    {
        entity.WatchedAttributes.SetDouble(LevelKey, Math.Clamp(level, 0, 1));
        entity.WatchedAttributes.SetDouble(MealDayKey, mealDay);
    }

    internal static void Clear(Entity entity)
    {
        // Prevent importing the old signal again after an explicit clear.
        entity.WatchedAttributes.SetBool("rfmechanics:rotAuraMigrated", true);
        entity.WatchedAttributes.RemoveAttribute(MealDayKey);
        entity.WatchedAttributes.SetDouble(LevelKey, 0);
        GoblinRotAuraRegistry.ClearSource(entity.EntityId);
        Publish(entity, default);
    }

    internal static void Migrate(Entity entity, RFMechanicsConfig cfg)
    {
        var wa = entity.WatchedAttributes;
        if (wa.GetBool("rfmechanics:rotAuraMigrated")) return;
        wa.SetBool("rfmechanics:rotAuraMigrated", true);
        if (wa.HasAttribute(MealDayKey)) return;
        // Only the old literal-rot signal proves a meal. Never import spoiled-food intake.
        double raw = wa.GetDouble("rfmechanics:rotFlies");
        if (!double.IsFinite(raw) || raw <= 0 || !wa.HasAttribute("rfmechanics:rotFliesUpdatedHours")) return;
        double mealHours = wa.GetDouble("rfmechanics:rotFliesUpdatedHours");
        double nowHours = entity.World.Calendar.TotalHours;
        double hoursPerDay = Math.Max(1, entity.World.Calendar.HoursPerDay);
        if (!double.IsFinite(mealHours) || mealHours > nowHours) return;
        double age = (nowHours - mealHours) / hoursPerDay;
        double level = Math.Clamp(raw / GoblinAuraMath.FiniteClamp(cfg.GoblinRotFliesCap, 5, 0.01, 100), 0, 1);
        if (GoblinAuraMath.Evaluate(true, level, age, cfg).Active)
            Set(entity, level, entity.World.Calendar.TotalDays - age);
    }

    internal static void Publish(Entity entity, GoblinAuraShape shape, bool nest = false)
    {
        double num = Math.Round(shape.Radius, 3);
        float num2 = (float)Math.Round(shape.Fade, 3);
        double num3 = Math.Round(shape.Level, 3);
        ITreeAttribute treeAttribute = entity.WatchedAttributes.GetTreeAttribute("rfmechanics:rotAura");
        if (treeAttribute == null || treeAttribute.GetDouble("radius") != num || treeAttribute.GetInt("vertical") != shape.VerticalHalfExtent || treeAttribute.GetFloat("fade") != num2 || treeAttribute.GetDouble("level") != num3 || treeAttribute.GetBool("nest") != nest)
        {
            TreeAttribute treeAttribute2 = new TreeAttribute();
            treeAttribute2.SetDouble("radius", num);
            treeAttribute2.SetInt("vertical", shape.VerticalHalfExtent);
            treeAttribute2.SetFloat("fade", num2);
            treeAttribute2.SetDouble("level", num3);
            treeAttribute2.SetBool("nest", nest);
            string[] leanKeys = LeanKeys;
            foreach (string key in leanKeys)
            {
                treeAttribute2.SetFloat(key, (shape.Active && treeAttribute != null) ? treeAttribute.GetFloat(key) : 0f);
            }
            entity.WatchedAttributes.SetAttribute("rfmechanics:rotAura", treeAttribute2);
            entity.WatchedAttributes.MarkPathDirty("rfmechanics:rotAura");
        }
    }

    internal static void PublishLean(Entity entity, double x, double y, double z)
    {
        ITreeAttribute treeAttribute = entity.WatchedAttributes.GetTreeAttribute("rfmechanics:rotAura");
        if (treeAttribute == null)
        {
            return;
        }
        float[] array = new float[3]
        {
            (float)Math.Round(x, 2),
            (float)Math.Round(y, 2),
            (float)Math.Round(z, 2)
        };
        bool flag = false;
        for (int i = 0; i < 3; i++)
        {
            if (treeAttribute.GetFloat(LeanKeys[i]) != array[i])
            {
                treeAttribute.SetFloat(LeanKeys[i], array[i]);
                flag = true;
            }
        }
        if (flag)
        {
            entity.WatchedAttributes.MarkPathDirty("rfmechanics:rotAura");
        }
    }

    internal static Vec3d? ReadLean(Entity entity)
    {
        ITreeAttribute treeAttribute = entity.WatchedAttributes.GetTreeAttribute("rfmechanics:rotAura");
        if (treeAttribute == null)
        {
            return null;
        }
        double num = treeAttribute.GetFloat(LeanKeys[0]);
        double num2 = treeAttribute.GetFloat(LeanKeys[1]);
        double num3 = treeAttribute.GetFloat(LeanKeys[2]);
        double num4 = Math.Sqrt(num * num + num2 * num2 + num3 * num3);
        if (!double.IsFinite(num4) || num4 < 0.01)
        {
            return null;
        }
        return new Vec3d(num, num2, num3);
    }

    internal static void AddSunAge(Entity entity, double days)
    {
        SyncedTreeAttribute watchedAttributes = entity.WatchedAttributes;
        if (days > 0.0 && watchedAttributes.HasAttribute("rfmechanics:rotAuraMealDay"))
        {
            watchedAttributes.SetDouble("rfmechanics:rotAuraMealDay", watchedAttributes.GetDouble("rfmechanics:rotAuraMealDay") - days);
        }
    }

    internal static bool ReadNest(Entity entity)
    {
        return entity.WatchedAttributes.GetTreeAttribute("rfmechanics:rotAura")?.GetBool("nest") ?? false;
    }

    // Local client config cannot invent a different active radius.
    internal static GoblinAuraShape ReadVisual(Entity entity)
    {
        var tree = entity.WatchedAttributes.GetTreeAttribute(SnapshotKey);
        if (tree == null) return default;
        double radius = tree.GetDouble("radius");
        float fade = tree.GetFloat("fade");
        if (!double.IsFinite(radius) || !float.IsFinite(fade) || radius <= 0 || fade <= 0) return default;
        return new(Math.Clamp(radius, 0, 15), Math.Clamp(tree.GetInt("vertical"), 1, 8), 0,
            Math.Clamp(fade, 0, 1), GoblinAuraMath.FiniteClamp(tree.GetDouble("level"), 0, 0, 1), 0);
    }
}
