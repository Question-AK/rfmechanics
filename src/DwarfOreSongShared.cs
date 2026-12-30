using System;
using System.Collections.Generic;
using ProtoBuf;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace rfmechanics;

// Only coarse impressions cross the network. Never send ore coordinates or a block list.
[ProtoContract]
public sealed class OreSongRequest
{
    [ProtoMember(1)] public int Id;
    [ProtoMember(2)] public int X;
    [ProtoMember(3)] public int Y;
    [ProtoMember(4)] public int Z;
    [ProtoMember(5)] public bool Cancel;
}

[ProtoContract]
public sealed class OreSongReply
{
    [ProtoMember(1)] public int Id;
    // settling, answer, cancelled, busy, invalid, disabled
    [ProtoMember(2)] public string State = "";
    [ProtoMember(3)] public bool Incomplete;
    [ProtoMember(4)] public int ListenMs;
    [ProtoMember(5)] public int RestMs;
    [ProtoMember(6)] public OreSongVoice[] Voices = Array.Empty<OreSongVoice>();
    [ProtoMember(7)] public int MaxVoices = 3;

    [ProtoMember(9)]
    public int SpacingMs;

    [ProtoMember(10)]
    public int MaterialCount;

    [ProtoMember(11)]
    public bool Harmony;
}

[ProtoContract]
public sealed class OreSongVoice
{
    [ProtoMember(1)] public string Material = "unknown";
    [ProtoMember(2)] public string Asset = "unknown";
    [ProtoMember(3)] public int Bearing; // 12 world-aligned sectors, never exact azimuth
    [ProtoMember(4)] public int Elevation; // -1, 0, 1
    [ProtoMember(5)] public int DistanceBand; // 0: enveloping, 1: near, 2: far, 3: distant
    [ProtoMember(6)] public float Fullness;
    [ProtoMember(7)] public float Grade;
}

internal readonly record struct OreSongMaterial(int Id, string Name, string Asset, float Grade);

public static class OreSongRules
{
    internal const int MinRadius = 16;

    internal const int MaxRadius = 96;

    internal const int MaxSoloVoices = 3;

    internal const int MaxChoirVoices = 5;

    internal const string Channel = "rfmechanics:oresong-v2";
    internal const double Reach = 2;
    internal const double MoveToleranceSq = 0.04; // 20cm; tolerate resting-position corrections
    internal const int TickMs = 50;
    internal const int MaxSearchMs = 12000;
    internal const int MaxReplyVoices = 12;

    public static double RadiusForDepth(double depth, double radiusMid, double depthMid, double radiusDeep, double depthDeep, double hardMax)
    {
        double val;
        if (depth <= 0.0)
        {
            val = 16.0;
        }
        else if (depth < depthMid)
        {
            val = 16.0 + (radiusMid - 16.0) * depth / depthMid;
        }
        else
        {
            val = ((!(depth < depthDeep)) ? radiusDeep : (radiusMid + (radiusDeep - radiusMid) * (depth - depthMid) / (depthDeep - depthMid)));
        }
        return Math.Max(16.0, Math.Min(val, Math.Min(96.0, hardMax)));
    }

    public static int VoicesForChoir(int dwarvesInRange, int maxClusters, int choirVoices)
    {
        int num = Math.Min(Math.Max(maxClusters, 1), 3);
        if (dwarvesInRange < 2)
        {
            return num;
        }
        return Math.Max(num, Math.Min(Math.Max(choirVoices, 1), 5));
    }

    internal static bool IsSeated(EntityPlayer entity, bool server)
    {
        var controls = server ? entity.ServerControls : entity.Controls;
        return entity.Alive && controls.FloorSitting && !controls.TriesToMove
            && !controls.Jump && !controls.LeftMouseDown && !controls.RightMouseDown
            && !entity.Swimming && entity.MountedOn == null
            && entity.RightHandItemSlot.Empty;
    }

    internal static bool InReach(EntityPlayer entity, BlockPos wall, bool server)
    {
        var pos = entity.Pos; // Server entities already expose authoritative Pos in 1.22.
        if (pos.Dimension != wall.dimension) return false;
        // Distance to the closest point on the selected block, from the eyes.
        double x = pos.X, y = pos.Y + entity.LocalEyePos.Y, z = pos.Z;
        double dx = x - GameMath.Clamp(x, wall.X, wall.X + 1.0);
        double dy = y - GameMath.Clamp(y, wall.Y, wall.Y + 1.0);
        double dz = z - GameMath.Clamp(z, wall.Z, wall.Z + 1.0);
        return dx * dx + dy * dy + dz * dz <= Reach * Reach;
    }

    internal static bool IsStone(Block block) => block != null && block.Id != 0
        && (block.BlockMaterial == EnumBlockMaterial.Stone || block.BlockMaterial == EnumBlockMaterial.Ore);

    internal static string ResolveMaterial(string type)
    {
        return OreSongScoreRules.ResolveMaterial(type);
    }

    internal static string AssetFor(string material, bool moddedEquivalents = true)
    {
        switch (material)
        {
        case "nativecopper":
        case "malachite":
            return "nativecopper";
        case "magnetite":
        case "hematite":
        case "limonite":
            return "iron";
        case "anthracite":
        case "lignite":
        case "bituminouscoal":
            return "coal";
        case "nativesilver":
        case "bismuthinite":
        case "chromite":
        case "ilmenite":
        case "nativegold":
        case "sphalerite":
        case "diamond":
        case "emerald":
        case "olivine":
        case "coal":
        case "iron":
        case "galena":
        case "quartz":
        case "cassiterite":
            return material;
        case "chalcopyrite":
        case "tetrahedrite":
        case "chalcocite":
        case "bornite":
        case "azurite":
            if (moddedEquivalents)
            {
                return "nativecopper";
            }
            break;
        case "siderite":
        case "bogiron":
        case "pyrite":
            if (moddedEquivalents)
            {
                return "iron";
            }
            break;
        case "stannite":
        case "teallite":
        case "franckeite":
            if (moddedEquivalents)
            {
                return "cassiterite";
            }
            break;
        case "hemimorphite":
        case "smithsonite":
            if (moddedEquivalents)
            {
                return "sphalerite";
            }
            break;
        case "wulfenite":
        case "cerussite":
        case "vanadinite":
            if (moddedEquivalents)
            {
                return "galena";
            }
            break;
        case "acanthite":
        case "freibergite":
            if (moddedEquivalents)
            {
                return "nativesilver";
            }
            break;
        case "nativebismuth":
            if (moddedEquivalents)
            {
                return "bismuthinite";
            }
            break;
        }
        return "unknown";
    }

    internal static float GradeFor(Block block) => block.Variant["grade"] switch
    {
        "poor" => 0f, "medium" => 0.4f, "rich" => 0.75f, "bountiful" => 1f,
        _ => block.Variant["potential"] switch { "low" => 0f, "medium" => 0.5f, "high" => 1f, _ => 0.5f }
    };

    internal static Dictionary<int, OreSongMaterial> BuildLookup(IWorldAccessor world, bool moddedEquivalents)
    {
        Dictionary<int, OreSongMaterial> dictionary = new Dictionary<int, OreSongMaterial>();
        Dictionary<string, int> dictionary2 = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (Block block in world.Blocks)
        {
            if (block == null || block.BlockMaterial != EnumBlockMaterial.Ore)
            {
                continue;
            }
            string text = block.Variant["type"];
            if (!string.IsNullOrEmpty(text))
            {
                string text2 = ResolveMaterial(text);
                if (!dictionary2.TryGetValue(text2, out var value))
                {
                    value = (dictionary2[text2] = dictionary2.Count);
                }
                dictionary[block.Id] = new OreSongMaterial(value, text2, AssetFor(text2, moddedEquivalents), GradeFor(block));
            }
        }
        return dictionary;
    }
}
