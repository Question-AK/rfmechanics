using System;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using HarmonyLib;
using System.Collections;
using System.Reflection;

namespace rfmechanics;

// Passive server-only protection. No activation packets, movement stats, hunger
// debit, announcements or persisted ability state. The cache is diagnostic/identity only.
public sealed class OrcSkinModSystem : ModSystem
{
    private sealed class Identity
    {
        internal EntityPlayer Self = null!;
        internal Action Changed = null!;
        internal bool Orc;
        internal string Last = "none";
    }
    private readonly Dictionary<string, Identity> identities = new();
    private ICoreServerAPI? sapi;
    private RFMechanicsConfig cfg = new();

    private bool coArmour;

    private Type? coInventory;

    private MethodInfo? coZoneSlots;

    private object? coTorso;

    private long nextBindMs;
    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Server;

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        try
        {
            cfg = api.LoadModConfig<RFMechanicsConfig>("rfmechanics.json") ?? new RFMechanicsConfig();
        }
        catch (Exception ex)
        {
            api.Logger.Warning("[rfmechanics] Orc skin defaults: {0}", ex.Message);
        }
        coArmour = api.ModLoader.IsModEnabled("combatoverhaul") || api.ModLoader.IsModEnabled("combatoverhaulfork") || api.ModLoader.IsModEnabled("overhaulliblegacycompat");
        api.Event.PlayerDisconnect += Remove;
        api.Event.PlayerJoin += Remove;
        api.Event.PlayerDeath += Death;
        api.ChatCommands.Create("rfskin").WithDescription("Read Orc natural protection and the last physical hit.").RequiresPlayer()
            .RequiresPrivilege(Privilege.chat)
            .HandleWith((TextCommandCallingArgs args) => TextCommandResult.Success(Describe((EntityPlayer)args.Caller.Entity)));
    }

    private Identity? Get(EntityPlayer self)
    {
        if (sapi == null || self.Player is not IServerPlayer player) return null;
        if (identities.TryGetValue(player.PlayerUID, out var identity) && identity.Self == self) return identity;
        Remove(player);
        identity = new Identity { Self = self };
        identity.Changed = () => { identity.Orc = RaceTraits.HasTrait(player, cfg.OrcTraitCode); identity.Last = "none"; };
        self.WatchedAttributes.RegisterModifiedListener("characterClass", identity.Changed);
        self.WatchedAttributes.RegisterModifiedListener("extraTraits", identity.Changed);
        identity.Changed();
        identities[player.PlayerUID] = identity;
        return identity;
    }

    private void Remove(IServerPlayer player)
    {
        if (identities.Remove(player.PlayerUID, out var identity))
            identity.Self.WatchedAttributes.UnregisterListener(identity.Changed);
    }
    private void Death(IServerPlayer player, DamageSource source) => Remove(player);

    internal void Protect(EntityPlayer self, DamageSource source, ref float damage)
    {
        if (sapi == null || !cfg.EnableOrcNaturalProtection || !PhysicalAttack(source))
        {
            return;
        }
        Identity identity = Get(self);
        if (identity == null || !identity.Orc)
        {
            return;
        }
        if (source.GetCauseEntity() is EntityPlayer)
        {
            identity.Last = "player attack, skin skipped";
            return;
        }
        int damageTier = source.DamageTier;
        if (OrcFistAttackPatch.IsOrcFist(self, source))
        {
            identity.Last = $"weapon T{damageTier}, Orc fist, skin skipped";
            return;
        }
        bool? flag = (cfg.EnableOrcSkinChestRule ? TorsoEmpty(self) : ((bool?)null));
        if (flag == false)
        {
            identity.Last = $"weapon T{damageTier}, chest covered, skin skipped";
            return;
        }
        float value = damage;
        int num = OrcFists.Band(self, cfg);
        damage = (float)((flag == true) ? BandProtect(num, damage, damageTier) : OrcSkinRules.Protect(damage, damageTier));
        string value2;
        if (flag == true)
        {
            value2 = $"{(BandBehavior.Band)num} skin";
        }
        else
        {
            value2 = (cfg.EnableOrcSkinChestRule ? "chest unread, T2 skin" : "T2 skin");
        }
        identity.Last = $"weapon T{damageTier}, {value2}, HP {value:F3} to {damage:F3}";
    }

    private double BandProtect(int band, double damage, int tier)
    {
        return band switch
        {
            2 => OrcSkinRules.ProtectTiered(damage, tier, cfg.OrcSkinBulkyFlat, cfg.OrcSkinBulkyRelative, cfg.OrcSkinBulkyTier), 
            1 => OrcSkinRules.ProtectTiered(damage, tier, cfg.OrcSkinStandardFlat, cfg.OrcSkinStandardRelative, cfg.OrcSkinStandardTier), 
            _ => OrcSkinRules.ProtectFixed(damage, cfg.OrcSkinLeanFlat, cfg.OrcSkinLeanRelative), 
        };
    }

    private bool? TorsoEmpty(EntityPlayer self)
    {
        IInventory inventory = self.Player?.InventoryManager?.GetOwnInventory("character");
        if (inventory == null)
        {
            return null;
        }
        int num = 13;
        int num2;
        if (inventory.Count > num)
        {
            ItemSlot? itemSlot = inventory[num];
            num2 = ((itemSlot != null && !itemSlot.Empty) ? 1 : 0);
        }
        else
        {
            num2 = 0;
        }
        bool flag = (byte)num2 != 0;
        if (!coArmour)
        {
            return !flag;
        }
        if (!BindCombatArmour() || !coInventory.IsInstanceOfType(inventory))
        {
            return null;
        }
        if (!(coZoneSlots.Invoke(inventory, new object[1] { coTorso }) is IEnumerable enumerable))
        {
            return null;
        }
        return !flag && !enumerable.GetEnumerator().MoveNext();
    }

    private bool BindCombatArmour()
    {
        if (coZoneSlots != null)
        {
            return true;
        }
        if (sapi == null || sapi.World.ElapsedMilliseconds < nextBindMs)
        {
            return false;
        }
        Type type = AccessTools.TypeByName("CombatOverhaul.Armor.ArmorInventory");
        Type type2 = AccessTools.TypeByName("CombatOverhaul.DamageSystems.DamageZone");
        MethodInfo methodInfo = ((type == null || type2 == null) ? null : AccessTools.Method(type, "GetNotEmptyZoneSlots", new Type[1] { type2 }));
        if (methodInfo == null || !Enum.IsDefined(type2, "Torso"))
        {
            nextBindMs = sapi.World.ElapsedMilliseconds + 60000;
            sapi.Logger.Warning("[rfmechanics] Orc skin: Combat Overhaul ArmorInventory.GetNotEmptyZoneSlots(Torso) not found, chest rule keeps the T2 skin");
            return false;
        }
        coTorso = Enum.Parse(type2, "Torso");
        coInventory = type;
        coZoneSlots = methodInfo;
        return true;
    }

    internal static bool PhysicalAttack(DamageSource source) =>
        source.Duration <= TimeSpan.Zero
        && source.Type is EnumDamageType.BluntAttack or EnumDamageType.PiercingAttack or EnumDamageType.SlashingAttack
        && source.Source is EnumDamageSource.Entity or EnumDamageSource.Player or EnumDamageSource.Unknown;

    internal string Describe(EntityPlayer self)
    {
        Identity identity = Get(self);
        if (identity == null || !identity.Orc || !self.Alive || !cfg.EnableOrcNaturalProtection)
        {
            return "Orc skin=off\nLast: " + (identity?.Last ?? "none");
        }
        if (!cfg.EnableOrcSkinChestRule)
        {
            return "Orc skin=T2, chest rule off\nLast: " + identity.Last;
        }
        bool? flag = TorsoEmpty(self);
        string text;
        if (flag.HasValue)
        {
            text = (flag.Value ? $"chest bare, {(BandBehavior.Band)OrcFists.Band(self, cfg)}" : "chest covered, off");
        }
        else
        {
            text = "chest unread, T2";
        }
        return "Orc skin=" + text + "\nLast: " + identity.Last;
    }

    public override void Dispose()
    {
        if (sapi != null)
        {
            sapi.Event.PlayerDisconnect -= Remove; sapi.Event.PlayerJoin -= Remove; sapi.Event.PlayerDeath -= Death;
            foreach (var identity in identities.Values) identity.Self.WatchedAttributes.UnregisterListener(identity.Changed);
            identities.Clear();
        }
        base.Dispose();
    }
}
