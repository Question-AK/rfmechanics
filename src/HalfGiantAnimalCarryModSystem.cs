using System;
using System.Collections.Generic;
using System.IO;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace rfmechanics;

public sealed class HalfGiantAnimalCarryModSystem : ModSystem
{
    private const string CarriedAnimalPath = "carriedanimal";
    private const string ClassNameKey = "classname";
    internal const string CreatureCodeKey = "creaturecode";
    private const string SerializedKey = "animalSerialized";
    private const string CaptureIdentityKey = "carryIdentity";
    private const string CapturedAtMillisecondsKey = "capturedAtMs";
    private const string DisplayItemKey = "displayitem";
    private const string SourceEntityIdKey = "sourceEntityId";

    // Vanilla stone-throw launch geometry, so the aim line and accuracy match CollectibleBehaviorThrowable.
    private const double ThrowDispersion = 0.75;
    private const double ThrowVerticalOffset = 0.1;
    private const double ThrowHorizontalOffset = 0.4;
    private const double ThrowForwardOffset = -0.21;
    private const double ThrowParallaxDistance = 20;
    // OnGround can still hold the captured creature's last state until its first physics tick after spawning.
    private const long MinimumFlightMilliseconds = 150;
    private static readonly AssetLocation ThrowSound = new("game", "sounds/player/throw");
    private static readonly AssetLocation HitNotifySound = new("game", "sounds/player/projectilehit");

    private readonly HashSet<string> releasedCaptureIdentities = new(StringComparer.Ordinal);
    private readonly List<ThrownCreature> thrownCreatures = new();
    private readonly Cuboidd thrownBox = new();
    private readonly Cuboidd targetBox = new();

    private readonly Dictionary<string, long> lastRockPull = new Dictionary<string, long>();
    private ICoreServerAPI? sapi;
    private TagSetFast animalTag;
    private bool animalTagAvailable;

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        animalTagAvailable = api.EntityTagRegistry.TryCreateTagSet(out animalTag, "animal") == TagRegistryError.None;
        api.Event.RegisterGameTickListener(TickThrownCreatures, 50);
        api.Event.PlayerDisconnect += ForgetRockPull;
        api.ChatCommands.Create("rfhalfgiantcarry").WithDescription("Capture an eligible animal or drifter into a Half-Giant's offhand, release one carried in either hand, or pull a corner rock loose.").RequiresPrivilege(Privilege.chat)
            .BeginSubCommand("use")
            .HandleWith((TextCommandCallingArgs args) => Use(args.Caller.Player))
            .EndSubCommand()
            .BeginSubCommand("pull")
            .HandleWith((TextCommandCallingArgs args) => PullRock(args.Caller.Player))
            .EndSubCommand();
    }

    private TextCommandResult Use(IPlayer? player)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (sapi == null || player?.Entity == null || config == null)
        {
            return TextCommandResult.Success("Animal carrying is unavailable.");
        }
        if (!config.EnableHalfGiantAnimalCarry)
        {
            return TextCommandResult.Success("Animal carrying is disabled.");
        }
        if (!RaceTraits.HasTrait(player, config.HalfGiantTraitCode))
        {
            return TextCommandResult.Success("Only Half-Giants can carry animals.");
        }
        ItemSlot leftHandItemSlot = player.Entity.LeftHandItemSlot;
        if (leftHandItemSlot != null && IsCarriedAnimal(leftHandItemSlot.Itemstack))
        {
            return Release(player, leftHandItemSlot, config);
        }
        ItemSlot activeHotbarSlot = player.InventoryManager.ActiveHotbarSlot;
        if (activeHotbarSlot != null && IsCarriedAnimal(activeHotbarSlot.Itemstack))
        {
            return Release(player, activeHotbarSlot, config);
        }
        if (leftHandItemSlot != null)
        {
            return Capture(player, leftHandItemSlot, config);
        }
        return TextCommandResult.Success("Your offhand is unavailable.");
    }

    private TextCommandResult PullRock(IPlayer? player)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (sapi == null || player?.Entity == null || config == null)
        {
            return TextCommandResult.Success("Animal carrying is unavailable.");
        }
        if (!config.EnableHalfGiantRockPull)
        {
            return TextCommandResult.Success("Rocks cannot be pulled loose.");
        }
        if (!RaceTraits.HasTrait(player, config.HalfGiantTraitCode))
        {
            return TextCommandResult.Success("Only Half-Giants can pull rocks loose.");
        }
        long elapsedMilliseconds = sapi.World.ElapsedMilliseconds;
        if (lastRockPull.TryGetValue(player.PlayerUID, out var value) && (double)(elapsedMilliseconds - value) < config.HalfGiantRockPullSeconds * 1000.0)
        {
            return TextCommandResult.Success("Rocks cannot be pulled loose.");
        }
        lastRockPull[player.PlayerUID] = elapsedMilliseconds;
        return HalfGiantRockPull.Pull(sapi, player, config);
    }

    private void ForgetRockPull(IServerPlayer player)
    {
        lastRockPull.Remove(player.PlayerUID);
    }

    private TextCommandResult Capture(IPlayer player, ItemSlot offhand, RFMechanicsConfig config)
    {
        if (!offhand.Empty)
        {
            return TextCommandResult.Success("Your offhand must be empty.");
        }
        Entity entity = player.CurrentEntitySelection?.Entity ?? FindNearbyCarryTarget(player.Entity, config);
        if (!(entity is EntityAgent entityAgent) || entity is EntityPlayer)
        {
            return TextCommandResult.Success("Look at a living animal or drifter to carry it.");
        }
        if (!entity.Alive || entity.Pos.Dimension != player.Entity.Pos.Dimension)
        {
            return TextCommandResult.Success("That creature cannot be carried.");
        }
        HalfGiantCarryAdmission halfGiantCarryAdmission = HalfGiantAnimalCarryRules.Admit(animalTagAvailable && animalTag.IsFullyContainedIn(in entity.Tags), entity.Code.Path, config.HalfGiantAnimalCarryTagExemptCodePathPrefixes);
        if (halfGiantCarryAdmission == HalfGiantCarryAdmission.Refused)
        {
            return TextCommandResult.Success("That creature cannot be carried.");
        }
        double maximumReach = HalfGiantAnimalCarryRules.CaptureReach(halfGiantCarryAdmission, config.HalfGiantAnimalCarryReach, config.HalfGiantAnimalCarryTagExemptReach);
        if (!IsWithinReach(player.Entity, entity, maximumReach))
        {
            return TextCommandResult.Success("That creature is out of reach.");
        }
        if (!sapi.World.Claims.TryAccess(player, entity.Pos.AsBlockPos, EnumBlockAccessFlags.BuildOrBreak))
        {
            return TextCommandResult.Success("You do not have permission to carry that creature here.");
        }
        if (!HasOwnerAccess(player, entityAgent))
        {
            return TextCommandResult.Success("That creature belongs to someone else.");
        }
        if (!IsOrdinary(entityAgent))
        {
            return TextCommandResult.Success("Mounted, tethered, or laden creatures cannot be carried.");
        }
        string text = entity.Code.ToShortString();
        if (!TryGetSizeLimit(config, entity.Properties, text, out var maximumVolume, out var maximumDimension))
        {
            return TextCommandResult.Success("The carry size reference is unavailable.");
        }
        Vec2f collisionBoxSize = entity.Properties.CollisionBoxSize;
        double volume = collisionBoxSize.X * collisionBoxSize.X * collisionBoxSize.Y;
        double longestDimension = Math.Max(collisionBoxSize.X, collisionBoxSize.Y);
        if (HalfGiantAnimalCarryRules.MatchesPrefix(config.HalfGiantAnimalCarryDenyCodePathPrefixes, entity.Code.Path) || !HalfGiantAnimalCarryRules.IsEligible(enabled: true, isHalfGiant: true, isLivingAnimal: true, hasEmptyOffhand: true, isVisibleAndInReach: true, hasClaimAccess: true, hasOwnerAccess: true, isOrdinary: true, volume, longestDimension, maximumVolume, maximumDimension, text, config.HalfGiantAnimalCarryAllowCodes, config.HalfGiantAnimalCarryDenyCodes))
        {
            return TextCommandResult.Success("That creature is too large or not allowed for carrying.");
        }
        if (!TrySerialize(entityAgent, out string className, out byte[] bytes) || !TryDeserialize(className, text, bytes, out Entity _))
        {
            return TextCommandResult.Success("That creature's state could not be safely preserved.");
        }
        if (!TryResolveDisplayItem(config, text, out string displayItem))
        {
            return TextCommandResult.Success("No compatible carried-animal appearance is available.");
        }
        Item item = sapi.World.GetItem(new AssetLocation("rfmechanics", "carriedanimal"));
        if (item == null)
        {
            return TextCommandResult.Success("The carried-animal item is unavailable.");
        }
        ItemStack itemStack = new ItemStack(item);
        string value = Guid.NewGuid().ToString("N");
        itemStack.Attributes.SetString("classname", className);
        itemStack.Attributes.SetString("creaturecode", text);
        itemStack.Attributes.SetBytes("animalSerialized", bytes);
        itemStack.Attributes.SetString("carryIdentity", value);
        itemStack.Attributes.SetLong("capturedAtMs", sapi.World.ElapsedMilliseconds);
        itemStack.Attributes.SetString("displayitem", displayItem);
        itemStack.Attributes.SetLong("sourceEntityId", entityAgent.EntityId);
        itemStack.Attributes.SetString("capturedBy", player.PlayerUID);
        itemStack.Attributes.SetFloat("creatureSize", entity.Properties.Client?.Size ?? 0f);
        itemStack.Attributes.SetFloat("holderSize", player.Entity.Properties.Client?.Size ?? 0f);
        offhand.Itemstack = itemStack;
        try
        {
            entityAgent.Die(EnumDespawnReason.PickedUp);
        }
        catch (Exception ex)
        {
            offhand.Itemstack = null;
            offhand.MarkDirty();
            sapi.Logger.Error("[rfmechanics] Animal carry capture rollback for {0}: {1}", text, ex);
            return TextCommandResult.Success("The creature could not be carried; it was left in place.");
        }
        MarkHandSlotDirty(player, offhand);
        return TextCommandResult.Success("Creature carried in offhand.");
    }

    private TextCommandResult Release(IPlayer player, ItemSlot carrySlot, RFMechanicsConfig config)
    {
        ItemStack itemstack = carrySlot.Itemstack;
        if (!TryReadSnapshot(itemstack, out string className, out string creatureCode, out byte[] bytes, out string captureIdentity))
        {
            return TextCommandResult.Success("This carried animal is damaged and was not consumed.");
        }
        if (releasedCaptureIdentities.Contains(captureIdentity))
        {
            return TextCommandResult.Success("This carried animal has already been released.");
        }
        if (HalfGiantAnimalCarryRules.IsWithinReleaseGuard(sapi.World.ElapsedMilliseconds - itemstack.Attributes.GetLong("capturedAtMs", 0L), config.HalfGiantAnimalCarryReleaseGuardMilliseconds))
        {
            return TextCommandResult.Success("The animal just settled in; wait a moment before releasing it.");
        }
        BlockSelection currentBlockSelection = player.CurrentBlockSelection;
        if (currentBlockSelection == null || currentBlockSelection.Position.dimension != player.Entity.Pos.Dimension || !CanReachBlock(player.Entity, currentBlockSelection, config.HalfGiantAnimalCarryReach))
        {
            return TextCommandResult.Success("Look at a nearby clear place to release the animal.");
        }
        if (!sapi.World.Claims.TryAccess(player, currentBlockSelection.Position, EnumBlockAccessFlags.BuildOrBreak))
        {
            return TextCommandResult.Success("You do not have permission to release an animal there.");
        }
        if (!TryDeserialize(className, creatureCode, bytes, out Entity entity) || !(entity is EntityAgent))
        {
            return TextCommandResult.Success("This carried animal cannot be restored and was not consumed.");
        }
        EntityProperties entityType = sapi.World.GetEntityType(entity.Code);
        if (entityType == null)
        {
            return TextCommandResult.Success("This carried animal cannot be restored and was not consumed.");
        }
        Vec3d vec3d = ReleasePosition(currentBlockSelection);
        entity.Pos.SetPosWithDimension(vec3d);
        entity.Pos.Yaw = player.Entity.Pos.Yaw + (float)Math.PI;
        entity.Pos.Motion.Set(0.0, 0.0, 0.0);
        entity.PositionBeforeFalling.Set(entity.Pos.X, entity.Pos.Y, entity.Pos.Z);
        entity.Attributes.SetString("origin", "playerplaced");
        entity.WatchedAttributes.SetBool("noSpawnAnim", value: true);
        Cuboidf entityBoxRel = entityType.SpawnCollisionBox.OmniNotDownGrowBy(0.1f);
        bool collisionFree = !sapi.World.CollisionTester.IsColliding(sapi.World.BlockAccessor, entityBoxRel, vec3d, alsoCheckTouch: false);
        if (!HalfGiantAnimalCarryRules.CanRelease(snapshotIsValid: true, collisionFree, hasClaimAccess: true, isHalfGiant: true, wasReleased: false))
        {
            return TextCommandResult.Success("There is not enough clear space; the carried animal remains safe in your hand.");
        }
        try
        {
            sapi.World.SpawnEntity(entity);
        }
        catch (Exception ex)
        {
            sapi.Logger.Error("[rfmechanics] Animal carry release preserved {0}: {1}", creatureCode, ex);
            return TextCommandResult.Success("The animal could not be released and remains in your hand.");
        }
        releasedCaptureIdentities.Add(captureIdentity);
        if (HalfGiantAnimalCarryRules.ShouldConsumeCapture(spawned: true))
        {
            carrySlot.TakeOut(1);
            MarkHandSlotDirty(player, carrySlot);
        }
        return TextCommandResult.Success("Animal released.");
    }

    internal void Throw(IServerPlayer player, ItemSlot carrySlot, bool fullyCharged)
    {
        RFMechanicsConfig? config = RFMechanicsModSystem.Config;
        EntityPlayer? thrower = player.Entity;
        if (sapi == null || thrower == null || config == null || !config.EnableHalfGiantAnimalCarry || !config.EnableHalfGiantAnimalThrow)
            return;
        if (carrySlot != player.InventoryManager.ActiveHotbarSlot || !IsCarriedAnimal(carrySlot.Itemstack))
            return;
        if (!RaceTraits.HasTrait(player, config.HalfGiantTraitCode))
        {
            Tell(player, "Only Half-Giants can throw a carried creature.");
            return;
        }

        if (!TryReadSnapshot(carrySlot.Itemstack!, out string className, out string creatureCode, out byte[] bytes, out string captureIdentity))
        {
            Tell(player, "This carried animal is damaged and was not consumed.");
            return;
        }
        if (releasedCaptureIdentities.Contains(captureIdentity))
        {
            Tell(player, "This carried animal has already been released.");
            return;
        }
        if (!TryDeserialize(className, creatureCode, bytes, out Entity? entity) || entity is not EntityAgent)
        {
            Tell(player, "This carried animal cannot be restored and was not consumed.");
            return;
        }
        EntityProperties? entityType = sapi.World.GetEntityType(entity.Code);
        if (entityType == null)
        {
            Tell(player, "This carried animal cannot be restored and was not consumed.");
            return;
        }

        (FastVec3d launch, FastVec3d aim) = EntityProjectileBase.GetProjectileDirection(
            thrower, ThrowDispersion, ThrowVerticalOffset, ThrowHorizontalOffset, ThrowForwardOffset, ThrowParallaxDistance);
        Vec2f collisionSize = entityType.CollisionBoxSize;
        var position = new Vec3d(launch.X, launch.Y - collisionSize.Y * 0.5, launch.Z);
        Cuboidf collisionBox = entityType.SpawnCollisionBox.OmniNotDownGrowBy(0.1f);
        if (sapi.World.CollisionTester.IsColliding(sapi.World.BlockAccessor, collisionBox, position, false))
        {
            Tell(player, "There is no room to throw it here; the carried animal remains safe in your hand.");
            return;
        }

        double volume = collisionSize.X * collisionSize.X * collisionSize.Y;
        double speed = HalfGiantAnimalCarryRules.ChargedThrowSpeed(
            HalfGiantAnimalCarryRules.ThrowSpeed(volume, config.HalfGiantAnimalThrowFullSpeedVolume, config.HalfGiantAnimalThrowSpeed, config.HalfGiantAnimalThrowMinimumSpeed),
            fullyCharged, config.HalfGiantThrowFullChargeSpeedMultiplier);
        entity.Pos.SetPosWithDimension(position);
        entity.Pos.Yaw = thrower.Pos.Yaw;
        entity.Pos.Motion.Set(aim.X * speed, aim.Y * speed, aim.Z * speed);
        entity.PositionBeforeFalling.Set(entity.Pos.X, entity.Pos.Y, entity.Pos.Z);
        entity.Attributes.SetString("origin", "playerplaced");
        entity.WatchedAttributes.SetBool("noSpawnAnim", true);

        try
        {
            sapi.World.SpawnEntity(entity);
        }
        catch (Exception error)
        {
            sapi.Logger.Error("[rfmechanics] Animal throw preserved {0}: {1}", creatureCode, error);
            Tell(player, "The animal could not be thrown and remains in your hand.");
            return;
        }

        releasedCaptureIdentities.Add(captureIdentity);
        if (HalfGiantAnimalCarryRules.ShouldConsumeCapture(true))
        {
            carrySlot.TakeOut(1);
            carrySlot.MarkDirty();
        }

        sapi.World.PlaySoundAt(ThrowSound, thrower, null, false, 8f);
        bool isHostile = !(animalTagAvailable && animalTag.IsFullyContainedIn(entity.Tags));
        thrownCreatures.Add(new ThrownCreature(entity, player, thrower.EntityId, isHostile, volume, sapi.World.ElapsedMilliseconds));
    }

    private void TickThrownCreatures(float dt)
    {
        RFMechanicsConfig? config = RFMechanicsModSystem.Config;
        if (thrownCreatures.Count == 0 || sapi == null) return;

        long now = sapi.World.ElapsedMilliseconds;
        for (int i = thrownCreatures.Count - 1; i >= 0; i--)
        {
            ThrownCreature flight = thrownCreatures[i];
            Entity creature = flight.Creature;
            long flightMilliseconds = now - flight.LaunchedAtMilliseconds;
            if (config == null || !creature.Alive || creature.State != EnumEntityState.Active
                || flightMilliseconds > config.HalfGiantAnimalThrowFlightTimeoutSeconds * 1000)
            {
                thrownCreatures.RemoveAt(i);
                continue;
            }

            HitCreaturesInPath(flight, config);
            if (HalfGiantAnimalCarryRules.HasLanded(creature.OnGround || creature.Swimming || creature.FeetInLiquid, flightMilliseconds, MinimumFlightMilliseconds))
            {
                thrownCreatures.RemoveAt(i);
                Land(flight, config);
            }
        }
    }

    private void HitCreaturesInPath(ThrownCreature flight, RFMechanicsConfig config)
    {
        Entity creature = flight.Creature;
        thrownBox.SetAndTranslate(creature.CollisionBox, creature.Pos.X, creature.Pos.Y, creature.Pos.Z);
        float range = Math.Max(creature.CollisionBox.Width, creature.CollisionBox.Height) + 2f;
        Entity[] nearby = sapi!.World.GetEntitiesAround(creature.Pos.XYZ, range, range, candidate => candidate.Alive && candidate is EntityAgent);
        foreach (Entity target in nearby)
        {
            targetBox.SetAndTranslate(target.CollisionBox, target.Pos.X, target.Pos.Y, target.Pos.Z);
            if (!targetBox.IntersectsOrTouches(thrownBox)) continue;

            bool canDamage = HalfGiantAnimalCarryRules.CanDamage(
                target is EntityPlayer, target is EntityAgent, sapi.Server.Config.AllowPvP,
                flight.Thrower.HasPrivilege("attackplayers"), flight.Thrower.HasPrivilege("attackcreatures"));
            if (!HalfGiantAnimalCarryRules.ShouldHit(flight.HitEntityIds, target.EntityId, flight.ThrowerEntityId, creature.EntityId, canDamage))
                continue;

            float damage = HalfGiantAnimalCarryRules.HitDamage(
                flight.Volume, config.HalfGiantAnimalThrowDamagePerVolume, config.HalfGiantAnimalThrowMinimumDamage, config.HalfGiantAnimalThrowMaximumDamage);
            bool damaged = target.ReceiveDamage(new DamageSource
            {
                Source = EnumDamageSource.Player,
                SourceEntity = creature,
                CauseEntity = flight.Thrower.Entity,
                Type = EnumDamageType.BluntAttack
            }, damage);
            if (damaged && flight.Thrower.ConnectionState == EnumClientState.Playing)
                sapi.World.PlaySoundFor(HitNotifySound, flight.Thrower, false, 24f);
        }
    }

    private void Land(ThrownCreature flight, RFMechanicsConfig config)
    {
        Entity creature = flight.Creature;
        bool throwerCanBuild = sapi!.World.Claims.TestAccess(flight.Thrower, creature.Pos.AsBlockPos, EnumBlockAccessFlags.BuildOrBreak) == EnumWorldAccessResponse.Granted;
        if (HalfGiantAnimalCarryRules.Landing(flight.IsHostile, config.HalfGiantAnimalThrowRemovesHostilesInForeignClaims, throwerCanBuild) != HalfGiantThrowLanding.RemoveWithoutDrops)
            return;

        // Removed, not Death: no corpse, harvest or death drops.
        creature.Die(EnumDespawnReason.Removed);
        Tell(flight.Thrower, "The thrown creature landed in a claim where you cannot build, and it was removed.");
    }

    private static void MarkHandSlotDirty(IPlayer player, ItemSlot slot)
    {
        slot.MarkDirty();
        player.InventoryManager.BroadcastHotbarSlot();
    }

    private static void Tell(IServerPlayer player, string message)
    {
        if (player.ConnectionState == EnumClientState.Playing)
            player.SendMessage(GlobalConstants.GeneralChatGroup, message, EnumChatType.Notification);
    }

    private sealed class ThrownCreature
    {
        public ThrownCreature(Entity creature, IServerPlayer thrower, long throwerEntityId, bool isHostile, double volume, long launchedAtMilliseconds)
        {
            Creature = creature;
            Thrower = thrower;
            ThrowerEntityId = throwerEntityId;
            IsHostile = isHostile;
            Volume = volume;
            LaunchedAtMilliseconds = launchedAtMilliseconds;
        }

        public Entity Creature { get; }
        public IServerPlayer Thrower { get; }
        public long ThrowerEntityId { get; }
        public bool IsHostile { get; }
        public double Volume { get; }
        public long LaunchedAtMilliseconds { get; }
        public HashSet<long> HitEntityIds { get; } = new();
    }

    private bool TryGetSizeLimit(RFMechanicsConfig config, EntityProperties properties, string creatureCode, out double maximumVolume, out double maximumDimension)
    {
        maximumVolume = config.HalfGiantAnimalCarryMaximumVolume;
        maximumDimension = config.HalfGiantAnimalCarryMaximumDimension;
        if (config.HalfGiantAnimalCarrySizeOverrides.TryGetValue(creatureCode, out HalfGiantAnimalCarrySizeOverride? overrideSize))
        {
            if (overrideSize.MaximumVolume > 0) maximumVolume = overrideSize.MaximumVolume;
            if (overrideSize.MaximumDimension > 0) maximumDimension = overrideSize.MaximumDimension;
        }

        // The reference limits volume only; a bear's height would otherwise refuse tall, lighter sheep.
        if (maximumDimension <= 0) maximumDimension = double.PositiveInfinity;
        if (maximumVolume > 0) return true;

        EntityProperties? reference = sapi!.World.GetEntityType(AssetLocation.Create(config.HalfGiantAnimalCarryReferenceEntityCode));
        if (reference == null) return false;
        Vec2f referenceSize = reference.CollisionBoxSize;
        maximumVolume = referenceSize.X * referenceSize.X * referenceSize.Y;
        return maximumVolume > 0;
    }

    private bool TryResolveDisplayItem(RFMechanicsConfig config, string creatureCode, out string displayItem)
    {
        displayItem = "";
        if (config.HalfGiantAnimalCarryDisplayItems.TryGetValue(creatureCode, out string? configured))
        {
            if (sapi!.World.GetItem(AssetLocation.Create(configured)) == null) return false;
            displayItem = configured;
            return true;
        }

        AssetLocation entityCode = AssetLocation.Create(creatureCode);
        AssetLocation candidate = new(entityCode.Domain, "creature-" + entityCode.Path);
        if (sapi!.World.GetItem(candidate) == null) return false;
        displayItem = candidate.ToShortString();
        return true;
    }

    private bool TrySerialize(Entity entity, out string className, out byte[] bytes)
    {
        className = sapi!.World.Api.ClassRegistry.GetEntityClassName(entity.GetType());
        bytes = Array.Empty<byte>();
        if (string.IsNullOrWhiteSpace(className)) return false;
        try
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            entity.ToBytes(writer, false);
            bytes = stream.ToArray();
            return bytes.Length > 0;
        }
        catch (Exception error)
        {
            sapi.Logger.Error("[rfmechanics] Animal carry serialization failed for {0}: {1}", entity.Code, error);
            return false;
        }
    }

    private bool TryDeserialize(string className, string creatureCode, byte[] bytes, out Entity? entity)
    {
        entity = null;
        try
        {
            string remappedCode = creatureCode;
            IServerWorldAccessor world = sapi!.World;
            if (world.RemappedEntities.TryGetValue(remappedCode, out string? remapped)) remappedCode = remapped;
            EntityProperties? properties = sapi.World.GetEntityType(AssetLocation.Create(remappedCode));
            if (properties == null) return false;

            entity = sapi.World.Api.ClassRegistry.CreateEntity(className);
            if (entity == null) return false;
            using var stream = new MemoryStream(bytes, writable: false);
            using var reader = new BinaryReader(stream);
            entity.FromBytes(reader, false, world.RemappedEntities);
            return true;
        }
        catch (Exception error)
        {
            sapi!.Logger.Error("[rfmechanics] Animal carry restoration validation failed for {0}: {1}", creatureCode, error);
            entity = null;
            return false;
        }
    }

    private static bool TryReadSnapshot(ItemStack stack, out string className, out string creatureCode, out byte[] bytes, out string captureIdentity)
    {
        className = stack.Attributes.GetString(ClassNameKey);
        creatureCode = stack.Attributes.GetString(CreatureCodeKey);
        bytes = stack.Attributes.GetBytes(SerializedKey);
        captureIdentity = stack.Attributes.GetString(CaptureIdentityKey);
        return HalfGiantAnimalCarryRules.IsSnapshotValid(className, creatureCode, bytes, captureIdentity);
    }

    private static bool IsCarriedAnimal(ItemStack? stack)
    {
        return stack?.Collectible?.Code.Domain == "rfmechanics" && stack.Collectible.Code.Path == CarriedAnimalPath;
    }

    private static bool HasOwnerAccess(IPlayer player, EntityAgent target)
    {
        EntityBehaviorOwnable? ownable = target.GetBehavior<EntityBehaviorOwnable>();
        if (ownable != null && !ownable.IsOwner(player.Entity)) return false;
        ITreeAttribute? ownedBy = target.WatchedAttributes.GetTreeAttribute("ownedby");
        string? ownerUid = ownedBy?.GetString("uid");
        return string.IsNullOrEmpty(ownerUid) || ownerUid == player.PlayerUID;
    }

    private static bool IsOrdinary(EntityAgent target)
    {
        if (target.MountedOn != null || target.WatchedAttributes["clothIds"] != null) return false;
        if (target.GetBehavior<EntityBehaviorSeatable>()?.AnyMounted() == true) return false;

        bool hasInventory = false;
        target.WalkInventory(slot =>
        {
            hasInventory |= !slot.Empty;
            return !hasInventory;
        });
        return !hasInventory;
    }

    // Chasing a moving animal often misses its exact hitbox under the crosshair (CurrentEntitySelection null).
    // This fallback only runs then, so it never overrides a direct hit; eligibility/reach are re-checked downstream unchanged.
    private Entity? FindNearbyCarryTarget(EntityPlayer player, RFMechanicsConfig config)
    {
        double num = config.HalfGiantAnimalCarryConeDegrees * (Math.PI / 180.0);
        double num2 = Math.Max(config.HalfGiantAnimalCarryReach, config.HalfGiantAnimalCarryTagExemptReach);
        if (!double.IsFinite(num) || num <= 0.0 || !double.IsFinite(num2) || num2 <= 0.0)
        {
            return null;
        }
        Vec3d vec3d = new Vec3d(player.Pos.X, player.Pos.InternalY + player.LocalEyePos.Y, player.Pos.Z);
        Vec3f viewVector = player.Pos.GetViewVector();
        Entity[] entitiesAround = sapi.World.GetEntitiesAround(player.Pos.XYZ, (float)num2, (float)num2, (Entity candidate) => candidate.Alive && candidate.Pos.Dimension == player.Pos.Dimension && candidate is EntityAgent && !(candidate is EntityPlayer));
        List<HalfGiantCarryCandidate> list = new List<HalfGiantCarryCandidate>(entitiesAround.Length);
        Entity[] array = entitiesAround;
        foreach (Entity entity in array)
        {
            HalfGiantCarryAdmission halfGiantCarryAdmission = HalfGiantAnimalCarryRules.Admit(animalTagAvailable && animalTag.IsFullyContainedIn(in entity.Tags), entity.Code.Path, config.HalfGiantAnimalCarryTagExemptCodePathPrefixes);
            if (halfGiantCarryAdmission == HalfGiantCarryAdmission.Refused)
            {
                continue;
            }
            double num4 = HalfGiantAnimalCarryRules.CaptureReach(halfGiantCarryAdmission, config.HalfGiantAnimalCarryReach, config.HalfGiantAnimalCarryTagExemptReach);
            Cuboidd cuboidd = new Cuboidd().SetAndTranslate(entity.SelectionBox, entity.Pos.X, entity.Pos.InternalY, entity.Pos.Z);
            double num5 = cuboidd.ShortestDistanceFrom(vec3d.X, vec3d.Y, vec3d.Z);
            if (!(num5 > num4))
            {
                double num6 = entity.Pos.X - vec3d.X;
                double num7 = entity.Pos.InternalY - vec3d.Y;
                double num8 = entity.Pos.Z - vec3d.Z;
                double num9 = Math.Sqrt(num6 * num6 + num7 * num7 + num8 * num8);
                if (num9 > 0.0)
                {
                    double val = ((double)viewVector.X * num6 + (double)viewVector.Y * num7 + (double)viewVector.Z * num8) / num9;
                    double angleRadians = Math.Acos(Math.Max(-1.0, Math.Min(1.0, val)));
                    Vec3d to = new Vec3d((cuboidd.MinX + cuboidd.MaxX) / 2.0, (cuboidd.MinY + cuboidd.MaxY) / 2.0, (cuboidd.MinZ + cuboidd.MaxZ) / 2.0);
                    bool hasLineOfSight = HasCollisionLineOfSight(vec3d, to);
                    list.Add(new HalfGiantCarryCandidate(entity.EntityId, angleRadians, num5, hasLineOfSight));
                }
            }
        }
        long? num10 = HalfGiantAnimalCarryRules.SelectNearestInCone(list, num);
        if (!num10.HasValue)
        {
            return null;
        }
        array = entitiesAround;
        foreach (Entity entity2 in array)
        {
            if (entity2.EntityId == num10.Value)
            {
                return entity2;
            }
        }
        return null;
    }

    private bool HasCollisionLineOfSight(Vec3d from, Vec3d to)
    {
        BlockSelection blockSelection = null;
        EntitySelection entitySelection = null;
        sapi.World.RayTraceForSelection(from, to, ref blockSelection, ref entitySelection, (BlockPos pos, Block block) =>
        {
            Cuboidf[] collisionBoxes = block.GetCollisionBoxes(sapi.World.BlockAccessor, pos);
            return collisionBoxes != null && collisionBoxes.Length > 0;
        }, (Entity _) => false);
        return blockSelection == null;
    }

    // Line of sight comes from the server's own per-tick look trace (CurrentEntity/BlockSelection), which excludes the player.
    // A second unfiltered eye-to-centre trace hit the Half-Giant's own box and dropped close targets, so only distance is checked here.
    private static bool IsWithinReach(EntityPlayer player, Entity target, double maximumReach)
    {
        if (!double.IsFinite(maximumReach) || maximumReach <= 0 || player.Pos.Dimension != target.Pos.Dimension) return false;
        var box = new Cuboidd().SetAndTranslate(target.SelectionBox, target.Pos.X, target.Pos.InternalY, target.Pos.Z);
        return box.ShortestDistanceFrom(player.Pos.X, player.Pos.InternalY + player.LocalEyePos.Y, player.Pos.Z) <= maximumReach;
    }

    private static bool CanReachBlock(EntityPlayer player, BlockSelection selection, double maximumReach)
    {
        if (!double.IsFinite(maximumReach) || maximumReach <= 0) return false;
        var from = new Vec3d(player.Pos.X, player.Pos.InternalY + player.LocalEyePos.Y, player.Pos.Z);
        return from.SquareDistanceTo(selection.FullPosition) <= maximumReach * maximumReach;
    }

    private static Vec3d ReleasePosition(BlockSelection selection)
    {
        return new Vec3d(
            selection.Position.X + (selection.DidOffset ? 0 : selection.Face.Normali.X) + 0.5,
            selection.Position.InternalY + (selection.DidOffset ? 0 : selection.Face.Normali.Y),
            selection.Position.Z + (selection.DidOffset ? 0 : selection.Face.Normali.Z) + 0.5)
        {
            Y = selection.Position.InternalY + (selection.DidOffset ? 0 : selection.Face.Normali.Y)
        };
    }

    public override void Dispose()
    {
        if (sapi != null)
        {
            sapi.Event.PlayerDisconnect -= ForgetRockPull;
        }
        base.Dispose();
    }
}
