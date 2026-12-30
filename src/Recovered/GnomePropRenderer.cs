using System;
using System.Collections.Generic;
using System.Reflection;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace rfmechanics;

public sealed class GnomePropRenderer : ModSystem, IRenderer, IDisposable
{
    private sealed class Prop
    {
        internal EntityPlayer Entity;

        internal MultiTextureMeshRef Mesh;

        internal EntityBehaviorNameTag? NameTag;

        internal int SavedRenderRange;

        internal bool Visible;

        internal long Seen;
    }

    private const int TickMs = 50;

    private const float VignetteAlpha = 0.2f;

    private const double EaseSeconds = 0.5;

    private const float GhostAlpha = 0.4f;

    private static readonly FieldInfo? RenderRangeField = typeof(EntityBehaviorNameTag).GetField("renderRange", BindingFlags.Instance | BindingFlags.NonPublic);

    internal static readonly FieldInfo? SpectatorField = typeof(EntityShapeRenderer).GetField("isSpectator", BindingFlags.Instance | BindingFlags.NonPublic);

    private static readonly Dictionary<long, Prop> props = new Dictionary<long, Prop>();

    private readonly Dictionary<string, MultiTextureMeshRef?> meshes = new Dictionary<string, MultiTextureMeshRef>();

    private readonly List<long> stale = new List<long>();

    private readonly float[] model = Mat4f.Create();

    private readonly Vec4f tint = new Vec4f();

    private readonly Vec4f ghostTint = new Vec4f(1f, 1f, 1f, 0.4f);

    private readonly List<(EntityPlayer Entity, MultiTextureMeshRef Mesh)> ghosts = new List<(EntityPlayer, MultiTextureMeshRef)>();

    private ICoreClientAPI? capi;

    private long tickId;

    private long tickCount;

    private bool selfPropped;

    private float vignette;

    private int vignetteTexture = -1;

    public double RenderOrder => 0.6;

    public int RenderRange => 99;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Client;
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        api.Event.RegisterRenderer(this, EnumRenderStage.Opaque, "rfgnomeprop");
        api.Event.RegisterRenderer(this, EnumRenderStage.AfterOIT, "rfgnomepropghost");
        api.Event.RegisterRenderer(this, EnumRenderStage.Ortho, "rfgnomepropvignette");
        tickId = api.Event.RegisterGameTickListener(Tick, 50);
    }

    internal static bool HideFromThisViewer(Entity entity)
    {
        if (props.Count == 0 || !props.TryGetValue(entity.EntityId, out Prop value))
        {
            return false;
        }
        value.Visible = true;
        entity.IsRendered = false;
        return true;
    }

    private void Tick(float dt)
    {
        EntityPlayer entityPlayer = capi?.World.Player?.Entity;
        if (entityPlayer == null)
        {
            return;
        }
        bool flag = GnomeTrickModSystem.IsGnome(entityPlayer);
        selfPropped = flag && GnomePropStance.IsActive(entityPlayer);
        tickCount++;
        ghosts.Clear();
        if (!flag)
        {
            IPlayer[] allOnlinePlayers = capi.World.AllOnlinePlayers;
            for (int i = 0; i < allOnlinePlayers.Length; i++)
            {
                EntityPlayer entity = allOnlinePlayers[i].Entity;
                if (entity != null && entity.EntityId != entityPlayer.EntityId)
                {
                    MultiTextureMeshRef multiTextureMeshRef = PropMesh(entity);
                    if (multiTextureMeshRef != null)
                    {
                        Hide(entity, multiTextureMeshRef);
                    }
                }
            }
        }
        else
        {
            IPlayer[] allOnlinePlayers = capi.World.AllOnlinePlayers;
            for (int i = 0; i < allOnlinePlayers.Length; i++)
            {
                EntityPlayer entity2 = allOnlinePlayers[i].Entity;
                if (entity2 != null)
                {
                    MultiTextureMeshRef multiTextureMeshRef2 = PropMesh(entity2);
                    if (multiTextureMeshRef2 != null)
                    {
                        ghosts.Add((entity2, multiTextureMeshRef2));
                    }
                }
            }
        }
        stale.Clear();
        foreach (KeyValuePair<long, Prop> prop in props)
        {
            if (prop.Value.Seen != tickCount)
            {
                stale.Add(prop.Key);
            }
        }
        foreach (long item in stale)
        {
            SetNameTagHidden(props[item], hide: false);
            props.Remove(item);
        }
    }

    private MultiTextureMeshRef? PropMesh(EntityPlayer target)
    {
        if (!GnomePropStance.IsActive(target) || !GnomeTrickModSystem.IsGnome(target))
        {
            return null;
        }
        string text = GnomePropStance.BlockCode(target);
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }
        if (!meshes.TryGetValue(text, out MultiTextureMeshRef value))
        {
            Block block = capi.World.GetBlock(new AssetLocation(text));
            value = ((block == null || block.Id == 0) ? null : capi.TesselatorManager.GetDefaultBlockMeshRef(block));
            meshes[text] = value;
        }
        return value;
    }

    private void Hide(EntityPlayer target, MultiTextureMeshRef mesh)
    {
        if (props.TryGetValue(target.EntityId, out Prop value) && value.Entity != target)
        {
            SetNameTagHidden(value, hide: false);
            value = null;
        }
        if (value == null)
        {
            value = new Prop
            {
                Entity = target
            };
            props[target.EntityId] = value;
            SetNameTagHidden(value, hide: true);
            if (target.Properties.Client.Renderer is EntityShapeRenderer obj)
            {
                SpectatorField?.SetValue(obj, true);
            }
        }
        value.Mesh = mesh;
        value.Seen = tickCount;
    }

    private static void SetNameTagHidden(Prop prop, bool hide)
    {
        if (RenderRangeField == null)
        {
            return;
        }
        if (prop.NameTag == null)
        {
            prop.NameTag = prop.Entity.GetBehavior<EntityBehaviorNameTag>();
        }
        if (prop.NameTag != null)
        {
            if (hide)
            {
                prop.SavedRenderRange = (int)(RenderRangeField.GetValue(prop.NameTag) ?? ((object)999));
            }
            RenderRangeField.SetValue(prop.NameTag, (!hide) ? prop.SavedRenderRange : 0);
        }
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        if (capi == null)
        {
            return;
        }
        switch (stage)
        {
        case EnumRenderStage.Ortho:
            RenderVignette(deltaTime);
            break;
        case EnumRenderStage.AfterOIT:
            if (ghosts.Count > 0)
            {
                RenderProps(capi, ghost: true);
            }
            break;
        default:
            if (props.Count > 0)
            {
                RenderProps(capi, ghost: false);
            }
            break;
        }
    }

    private void RenderProps(ICoreClientAPI api, bool ghost)
    {
        IClientPlayer player = api.World.Player;
        Vec3d cameraPos = player.Entity.CameraPos;
        IRenderAPI render = api.Render;
        IShaderProgram currentActiveShader = render.CurrentActiveShader;
        currentActiveShader?.Stop();
        render.GlDisableCullFace();
        render.GlToggleBlend(blend: true);
        IStandardShaderProgram standardShaderProgram = render.PreparedStandardShader(0, 0, 0);
        try
        {
            standardShaderProgram.ViewMatrix = render.CameraMatrixOriginf;
            standardShaderProgram.ProjectionMatrix = render.CurrentProjectionMatrix;
            if (ghost)
            {
                standardShaderProgram.RgbaTint = ghostTint;
                bool flag = player.CameraMode == EnumCameraMode.FirstPerson;
                {
                    foreach (var (entityPlayer, mmr) in ghosts)
                    {
                        if (entityPlayer.IsRendered && (!flag || entityPlayer != player.Entity))
                        {
                            PlaceBlock(api, standardShaderProgram, cameraPos, entityPlayer.Pos);
                            render.RenderMultiTextureMesh(mmr, "tex");
                        }
                    }
                    return;
                }
            }
            foreach (Prop value in props.Values)
            {
                if (value.Visible)
                {
                    value.Visible = false;
                    PlaceBlock(api, standardShaderProgram, cameraPos, value.Entity.Pos);
                    render.RenderMultiTextureMesh(value.Mesh, "tex");
                }
            }
        }
        finally
        {
            standardShaderProgram.Stop();
            currentActiveShader?.Use();
        }
    }

    private void PlaceBlock(ICoreClientAPI api, IStandardShaderProgram shader, Vec3d camera, EntityPos pos)
    {
        shader.RgbaLightIn = api.World.BlockAccessor.GetLightRGBs((int)Math.Floor(pos.X), (int)pos.InternalY, (int)Math.Floor(pos.Z));
        Mat4f.Identity(model);
        Mat4f.Translate(model, model, (float)(pos.X - 0.5 - camera.X), (float)(pos.InternalY - camera.Y), (float)(pos.Z - 0.5 - camera.Z));
        shader.ModelMatrix = model;
    }

    private void RenderVignette(float deltaTime)
    {
        float num = (selfPropped ? 0.2f : 0f);
        float num2 = ((float.IsFinite(deltaTime) && deltaTime > 0f) ? deltaTime : 0f);
        vignette += (num - vignette) * (float)(1.0 - Math.Exp((double)(-3f * num2) / 0.5));
        if (num <= 0f && vignette < 0.002f)
        {
            vignette = 0f;
        }
        if (!(vignette <= 0f))
        {
            if (vignetteTexture < 0)
            {
                vignetteTexture = capi.Render.GetOrLoadTexture(DwarfStonebraceVignetteModSystem.Texture);
            }
            tint.Set(vignette, vignette, vignette, vignette);
            capi.Render.Render2DTexturePremultipliedAlpha(vignetteTexture, 0f, 0f, capi.Render.FrameWidth, capi.Render.FrameHeight, 50f, tint);
        }
    }

    public override void Dispose()
    {
        if (capi != null)
        {
            capi.Event.UnregisterRenderer(this, EnumRenderStage.Opaque);
            capi.Event.UnregisterRenderer(this, EnumRenderStage.AfterOIT);
            capi.Event.UnregisterRenderer(this, EnumRenderStage.Ortho);
            capi.Event.UnregisterGameTickListener(tickId);
        }
        foreach (Prop value in props.Values)
        {
            SetNameTagHidden(value, hide: false);
        }
        props.Clear();
        base.Dispose();
    }
}
