using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using System.Collections.Generic;

namespace rfmechanics
{
    /// <summary>
    /// Telescopic vision: holding the shared "rfraceability" hotkey (default R) while cached as an
    /// elf eases the FOV down to ElfZoomFovMult; releasing eases it back to 1.0. No attunement gate
    /// -- every elf has this at all times, gated only by PlayerRaceBehavior.IsElf.
    ///
    /// Recomputes the zoom target every tick from live conditions rather than latching a
    /// press/release flag, so it structurally cannot get stuck -- release, opening a GUI, and
    /// death all fall out of the same recompute for free (see EvaluateWantsZoom). Teleport is
    /// deliberately not special-cased: a teleport while the key is held just leaves the view
    /// zoomed, and release clears it next tick like any other release.
    ///
    /// Attached to /client/behaviors/- ONLY (deviates from seraph-elfidentity.json's dual-side
    /// attach) -- nothing server-side ever calls GetBehavior&lt;RFElfZoomBehavior&gt;(), FOV/camera
    /// state has no server-authoritative counterpart, so a server-side instance would be dead code.
    ///
    /// LOCAL PLAYER ONLY: attached to every humanoid player entity, including remote players'
    /// client-side representations -- EntityControls is synced per-entity so their held-item
    /// animations render correctly. Without the clientWorld.Player.Entity==entity guard, a
    /// nearby player's own key state would drive this client's own static FOV state (raw
    /// keyboard state is read from this client's Input, not per-entity, so the guard is what
    /// keeps a remote player's copy of this behavior from also reacting to it).
    /// </summary>
    public class RFElfZoomBehavior : EntityBehavior
    {
        private static float currentFovMult = 1f;

        /// <summary>Read by RFElfZoomFovPatch.AdjustFov from static/Harmony-patch context.</summary>
        public static float CurrentFovMult => currentFovMult;
        // Read-only observation gate uses this local behavior's evaluated intent and current
        // camera transition. Does not alter the shared key or the independent zoom lifecycle.
        internal bool IsObserving => targetFovMult < 0.999f && currentFovMult < 0.999f;

        private float targetFovMult = 1f;
        private float zoomKeyHeldMs;

        private bool chordLatched;

        private readonly List<int> otherBindingMasks = new List<int>();

        public RFElfZoomBehavior(Entity entity) : base(entity) { }

        public override string PropertyName() => "rfelfzoom";

        public override void OnGameTick(float deltaTime)
        {
            if (entity.World.Side == EnumAppSide.Client && entity.World is IClientWorldAccessor { Player: var player } && player?.Entity == entity)
            {
                RFMechanicsConfig config = RFMechanicsModSystem.Config;
                bool flag = config != null && EvaluateWantsZoom(config, deltaTime);
                targetFovMult = (((config?.EnableElfZoom ?? false) & flag) ? ((float)config.ElfZoomFovMult) : 1f);
                StepTowardTarget(deltaTime, config);
            }
        }

        /// <summary>Held-key check, same polling shape as OrcSmellFocusModSystem.OnRenderFrame:
        /// reads the resolved key's raw hardware state each tick rather than latching a
        /// press/release event, so it respects live rebinding for free. ElfZoomEngageDelayMs is
        /// kept as a short hold-to-engage delay (no longer absorbing a tick/render scheduling
        /// race -- that only applied to the old RightMouseDown/HandUse trigger -- just a
        /// deliberate small debounce against a stray tap).
        ///
        /// Does not read Controls while mounted, unlike the old RightMouseDown check would have
        /// -- Input.KeyboardKeyStateRaw is independent of SystemPlayerControl's mount routing, so
        /// zoom now works on horseback too.</summary>
        private bool EvaluateWantsZoom(RFMechanicsConfig cfg, float deltaTime)
        {
            if (!entity.Alive)
            {
                zoomKeyHeldMs = 0f;
                return false;
            }
            if (!(entity.Api is ICoreClientAPI coreClientAPI))
            {
                return false;
            }
            if (!coreClientAPI.Input.HotKeys.TryGetValue("rfraceability", out var value) || !coreClientAPI.Input.KeyboardKeyStateRaw[value.CurrentMapping.KeyCode])
            {
                EndPress(coreClientAPI, cfg);
                return false;
            }
            if (!chordLatched && ChordHeld(coreClientAPI, value))
            {
                chordLatched = true;
            }
            if (chordLatched)
            {
                zoomKeyHeldMs = 0f;
                return false;
            }
            zoomKeyHeldMs += deltaTime * 1000f;
            PlayerRaceBehavior behavior = entity.GetBehavior<PlayerRaceBehavior>();
            if (behavior == null || !behavior.IsElf)
            {
                return false;
            }
            if (!coreClientAPI.Input.MouseGrabbed)
            {
                return false;
            }
            return (double)zoomKeyHeldMs >= cfg.ElfZoomEngageDelayMs;
        }

        private void EndPress(ICoreClientAPI capi, RFMechanicsConfig cfg)
        {
            float num = zoomKeyHeldMs;
            bool flag = chordLatched;
            zoomKeyHeldMs = 0f;
            chordLatched = false;
            if (!flag && ElfLogRotateRules.IsTap(num, cfg.ElfZoomEngageDelayMs) && capi.Input.MouseGrabbed)
            {
                PlayerRaceBehavior? behavior = entity.GetBehavior<PlayerRaceBehavior>();
                if (behavior != null && behavior.IsElf)
                {
                    capi.ModLoader.GetModSystem<ElfLogRotate>()?.SendTap();
                }
            }
        }

        private bool ChordHeld(ICoreClientAPI capi, HotKey own)
        {
            bool[] keyboardKeyStateRaw = capi.Input.KeyboardKeyStateRaw;
            int num = ElfLogRotateRules.ModifierMask(keyboardKeyStateRaw[1] || keyboardKeyStateRaw[2], keyboardKeyStateRaw[3] || keyboardKeyStateRaw[4], keyboardKeyStateRaw[5] || keyboardKeyStateRaw[6]);
            if (num == 0)
            {
                return false;
            }
            otherBindingMasks.Clear();
            foreach (KeyValuePair<string, HotKey> hotKey in capi.Input.HotKeys)
            {
                KeyCombination currentMapping = hotKey.Value.CurrentMapping;
                if (!(hotKey.Key == "rfraceability") && currentMapping.KeyCode == own.CurrentMapping.KeyCode)
                {
                    otherBindingMasks.Add(ElfLogRotateRules.ModifierMask(currentMapping.Shift, currentMapping.Ctrl, currentMapping.Alt));
                }
            }
            return ElfLogRotateRules.ChordBlocks(num, otherBindingMasks);
        }

        private void StepTowardTarget(float deltaTime, RFMechanicsConfig? cfg)
        {
            double num = ElfZoomRules.TransitionMs(targetFovMult < currentFovMult, cfg?.ElfZoomInTransitionMs ?? 700.0, cfg?.ElfZoomTransitionMs ?? 400.0);
            float num2 = ((num > 0.0) ? (1f / (float)(num / 1000.0)) : float.MaxValue) * deltaTime;
            if (currentFovMult < targetFovMult)
            {
                currentFovMult = Math.Min(targetFovMult, currentFovMult + num2);
            }
            else if (currentFovMult > targetFovMult)
            {
                currentFovMult = Math.Max(targetFovMult, currentFovMult - num2);
            }
        }

        /// <summary>Snaps to 1.0 immediately rather than coasting the eased tween down over a
        /// corpse -- the recompute above already zeroes the target via entity.Alive, but without
        /// this override the visual transition still plays out over ElfZoomTransitionMs.</summary>
        public override void OnEntityDeath(DamageSource damageSourceForDeath)
        {
            targetFovMult = 1f;
            currentFovMult = 1f;
            zoomKeyHeldMs = 0f;
            chordLatched = false;
        }

        /// <summary>Called from RFMechanicsModSystem.Dispose() on client teardown.
        /// EnumDespawnReason.Disconnect is the wrong hook for this: it means "the last player
        /// left the server" (a world-unload signal), not "this client disconnected."</summary>
        public static void ResetStaticState()
        {
            currentFovMult = 1f;
        }
    }
}
