using System;
using System.Collections.Generic;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(BlockMeal), "OnBeforeRender")]
internal static class HalflingPackedLunchRenderPatch
{
    private sealed class BlockAtlasSource : ITexPositionSource
    {
        private readonly ICoreClientAPI capi;

        private readonly Shape shape;

        public Size2i? AtlasSize => capi.BlockTextureAtlas.Size;

        public TextureAtlasPosition? this[string textureCode]
        {
            get
            {
                if (!shape.Textures.TryGetValue(textureCode, out var value))
                {
                    return capi.BlockTextureAtlas.UnknownTexturePosition;
                }
                capi.BlockTextureAtlas.GetOrInsertTexture(value, out var _, out var texPos);
                return texPos ?? capi.BlockTextureAtlas.UnknownTexturePosition;
            }
        }

        public BlockAtlasSource(ICoreClientAPI capi, Shape shape)
        {
            this.capi = capi;
            this.shape = shape;
        }
    }

    private static readonly AssetLocation ShapeLocation = new AssetLocation("rfmechanics", "shapes/item/packedlunch.json");

    private static readonly Dictionary<string, MultiTextureMeshRef?> meshRefsByWrap = new Dictionary<string, MultiTextureMeshRef>();

    [HarmonyPostfix]
    public static void Postfix(ICoreClientAPI capi, ItemStack itemstack, ref ItemRenderInfo renderinfo)
    {
        if (HalflingPackedLunchMark.IsPacked(itemstack))
        {
            string text = itemstack.Attributes.GetString("rfmechanics:packedlunchwrap") ?? DefaultWrap();
            if (!meshRefsByWrap.TryGetValue(text, out MultiTextureMeshRef value))
            {
                value = Build(capi, text);
                meshRefsByWrap[text] = value;
            }
            if (value != null)
            {
                renderinfo.ModelRef = value;
            }
        }
    }

    private static string DefaultWrap()
    {
        string[] halflingPackedLunchWraps = RFMechanicsModSystem.Config.HalflingPackedLunchWraps;
        if (halflingPackedLunchWraps.Length == 0)
        {
            return "";
        }
        return halflingPackedLunchWraps[0];
    }

    private static MultiTextureMeshRef? Build(ICoreClientAPI capi, string wrapCode)
    {
        Shape shape = Shape.TryGet(capi, ShapeLocation);
        if (shape == null)
        {
            return null;
        }
        BlockAtlasSource blockAtlasSource = new BlockAtlasSource(capi, shape);
        capi.Tesselator.TesselateShape("rfmechanics packed lunch", shape, out var modeldata, blockAtlasSource, null, 0, 0, 0);
        int? num = WrapAverageColor(capi, wrapCode);
        if (num.HasValue)
        {
            Tint(modeldata, num.Value, blockAtlasSource["linen"].AvgColor);
        }
        return capi.Render.UploadMultiTextureMesh(modeldata);
    }

    private static int? WrapAverageColor(ICoreClientAPI capi, string wrapCode)
    {
        int? num = capi.World.GetItem(new AssetLocation(wrapCode))?.FirstTexture?.Baked?.TextureSubId;
        if (num.HasValue)
        {
            return capi.ItemTextureAtlas.GetAverageColor(num.Value);
        }
        return null;
    }

    private static void Tint(MeshData mesh, int wrapColor, int linenColor)
    {
        byte b = Channel(wrapColor, linenColor, 0);
        byte b2 = Channel(wrapColor, linenColor, 8);
        byte b3 = Channel(wrapColor, linenColor, 16);
        for (int i = 0; i < mesh.VerticesCount; i++)
        {
            mesh.Rgba[i * 4] = b;
            mesh.Rgba[i * 4 + 1] = b2;
            mesh.Rgba[i * 4 + 2] = b3;
        }
    }

    private static byte Channel(int wrapColor, int linenColor, int shift)
    {
        return (byte)Math.Min(255, ((wrapColor >> shift) & 0xFF) * 255 / Math.Max(1, (linenColor >> shift) & 0xFF));
    }

    internal static void DisposeMeshes()
    {
        foreach (MultiTextureMeshRef value in meshRefsByWrap.Values)
        {
            value?.Dispose();
        }
        meshRefsByWrap.Clear();
    }
}
