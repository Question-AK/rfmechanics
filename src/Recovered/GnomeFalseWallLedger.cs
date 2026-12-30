using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace rfmechanics;

internal static class GnomeFalseWallLedger
{
    internal const string Key = "rfgnome-walls";

    public static int Count(EntityPlayer owner)
    {
        return Read(owner).Count;
    }

    public static BlockPos? Oldest(EntityPlayer owner)
    {
        List<BlockPos> list = Read(owner);
        if (list.Count != 0)
        {
            return list[0];
        }
        return null;
    }

    public static BlockPos? OldestLoaded(EntityPlayer owner, IWorldAccessor world)
    {
        return Read(owner).Find((BlockPos w) => world.BlockAccessor.GetChunkAtBlockPos(w) != null);
    }

    public static void Add(EntityPlayer owner, BlockPos pos)
    {
        List<BlockPos> list = Read(owner);
        list.Add(pos.Copy());
        Write(owner, list);
    }

    public static bool Remove(EntityPlayer owner, BlockPos pos)
    {
        List<BlockPos> list = Read(owner);
        int num = list.FindIndex((BlockPos w) => Same(w, pos));
        if (num < 0)
        {
            return false;
        }
        list.RemoveAt(num);
        Write(owner, list);
        return true;
    }

    public static void Prune(EntityPlayer owner, IWorldAccessor world)
    {
        List<BlockPos> list = Read(owner);
        int count = list.Count;
        list.RemoveAll((BlockPos w) => world.BlockAccessor.GetChunkAtBlockPos(w) != null && !(world.BlockAccessor.GetBlock(w) is BlockFalseWall));
        if (list.Count != count)
        {
            Write(owner, list);
        }
    }

    public static EntityPlayer? RemoveFromAnyOwner(IWorldAccessor world, BlockPos pos)
    {
        EntityPlayer entityPlayer = null;
        IPlayer[] allOnlinePlayers = world.AllOnlinePlayers;
        foreach (IPlayer player in allOnlinePlayers)
        {
            if (player.Entity != null && player.Entity.WatchedAttributes.HasAttribute("rfgnome-walls") && Remove(player.Entity, pos) && entityPlayer == null)
            {
                entityPlayer = player.Entity;
            }
        }
        return entityPlayer;
    }

    private static bool Same(BlockPos a, BlockPos b)
    {
        if (a.X == b.X && a.InternalY == b.InternalY)
        {
            return a.Z == b.Z;
        }
        return false;
    }

    private static List<BlockPos> Read(EntityPlayer owner)
    {
        List<BlockPos> list = new List<BlockPos>();
        int[] array = (owner.WatchedAttributes.GetAttribute("rfgnome-walls") as IntArrayAttribute)?.value;
        if (array == null)
        {
            return list;
        }
        for (int i = 0; i + 2 < array.Length; i += 3)
        {
            list.Add(new BlockPos(array[i], array[i + 1], array[i + 2]));
        }
        return list;
    }

    private static void Write(EntityPlayer owner, List<BlockPos> walls)
    {
        int[] array = new int[walls.Count * 3];
        for (int i = 0; i < walls.Count; i++)
        {
            array[i * 3] = walls[i].X;
            array[i * 3 + 1] = walls[i].InternalY;
            array[i * 3 + 2] = walls[i].Z;
        }
        owner.WatchedAttributes.SetAttribute("rfgnome-walls", new IntArrayAttribute(array));
        owner.WatchedAttributes.MarkPathDirty("rfgnome-walls");
    }
}
