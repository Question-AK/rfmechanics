using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using System.Diagnostics;
using System.Linq;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;

namespace rfmechanics;

internal sealed partial class WatchfulnessRenderer
{
    private sealed class AmbientWisp
    {
        internal readonly int Serial = nextAmbientSerial++;

        internal readonly Vec3d Position = new Vec3d();

        internal double Born;

        internal double Life;

        internal double Yaw;

        internal double Speed;

        internal double DriftSeconds = double.PositiveInfinity;

        internal double LightRadius;

        internal bool Shines;

        internal readonly Vec3d At = new Vec3d();

        internal double Phase;

        internal double Fade = 1.0;

        internal double FadeSeconds;

        internal double Droop;

        internal double LastX;

        internal double LastZ;

        internal double Vx;

        internal double Vz;

        internal bool Fading;

        internal bool Summoned;

        internal bool Anchor;

        internal bool AnchorDrifts;

        internal readonly Vec3d Home = new Vec3d();

        internal Sample? Target;

        internal readonly Vec3d Follow = new Vec3d();

        internal double Called = -1.0;

        internal double StageAt;

        internal double HoverSeconds;

        internal double LoopYaw;

        internal double Glow = 1.0;

        internal double Held;

        internal double Calm;

        internal double Pulse;

        internal double PulseAt;

        internal ElfWispAwarenessStage Stage;

        internal readonly Vec3d Shift = new Vec3d();

        internal ElfWispJob Job;

        internal Entity? SeekEntity;

        internal long SeekId;

        internal double OffsetY;

        internal double Side;

        internal double Ahead;

        internal double GapUntil;

        internal double Slide;

        internal bool Joined;

        internal bool JoinDart;

        internal int JoinGoalN;

        internal double JoinGx;

        internal double JoinGy;

        internal double JoinGz;

        internal double JoinNextAt;

        internal double LeaveAt;

        internal double Skew;

        internal double Veil = 1.0;

        internal double VeilAt;

        internal bool Veiled;
    }

    
    
    private readonly WatchfulnessShapeRenderer shapes;
    private sealed class Glimpse
    {
        internal Sample Source = null!;
        internal double Born;

        internal double Life;

        internal double Spent;
        internal bool Traced, Submitted, PeakLogged;
    }
    private readonly List<Glimpse> glimpses = new List<Glimpse>(12);

    private readonly WatchfulnessOutline outline = new WatchfulnessOutline();

    private int glimpseCap = 2;

    private double glimpseLife = 1.05;
    private bool glimpseRequested;
    private double previewDeadline;
    private double focusAt;
    private bool Zooming => api.Input.MouseGrabbed && self?.GetBehavior<RFElfZoomBehavior>()?.IsObserving == true;
    private bool Tracing => now <= traceUntil || RFMechanicsModSystem.Config?.WatchfulnessDiagnostics == true;

    internal bool Redesign => sync.Settings?.EnableElfWispRedesign ?? false;
    private void StartTrace() { traceUntil = api.World.ElapsedMilliseconds / 1000.0 + 6; traceBudget = 160; }
    private void Trace(string message)
    {
        if (!Tracing || traceBudget-- <= 0) return;
        api.Logger.Notification("[rfmechanics] Watchfulness trace: {0}", message);
    }
    internal TextCommandResult RequestPreview(bool shape)
    {
        if (failed || !stance.Active) return TextCommandResult.Error("Enable elf Watchfulness first; renderer must be available.");
        StartTrace();
        previewDeadline = api.World.ElapsedMilliseconds / 1000.0 + 10;
        if (shape) glimpseRequested = true; else previewRequested = true;
        return TextCommandResult.Success(shape
            ? "GLIMPSE PREVIEW armed for 10s: close chat, aim centrally and hold racial zoom. Skips observation and look-away gate once; living/focus/terrain checks remain. Not normal discovery validation."
            : "AWARENESS PREVIEW armed for 10s: close chat without zoom for synthetic wisps at 10, 25 and 38 metres. Terrain still blocks; not a detection test.");
    }
    private void PreviewAwareness(float[] view)
    {
        cues.Clear();
        double[] distances = { 10, 25, 38 };
        for (int i = 0; i < distances.Length; i++)
        {
            double slope = (i-1) * 0.45 / projection[0];
            double z = -distances[i]/Math.Sqrt(1+slope*slope), x = slope * -z;
            var cue = new Cue { Born = now, Traced = true };
            cue.Position.Set(camera.X + view[0]*x + view[2]*z,
                camera.Y + view[4]*x + view[6]*z, camera.Z + view[8]*x + view[10]*z);
            cues.Add(cue);
            Trace($"synthetic awareness emitted slot={i+1} distance={distances[i]}m (not normal detection)");
        }
    }
    private double AwarenessHalfSize(Vec3d p, float[] view)
    {
        double num = (double)view[2] * (p.X - origin.X) + (double)view[6] * (p.Y - origin.Y) + (double)view[10] * (p.Z - origin.Z) + (double)view[14];
        return Math.Max(look.CueMinHalfSize, look.CueMinPixels * Math.Max(0.01, 0.0 - num) / (double)Math.Max(1f, projection[0] * (float)api.Render.FrameWidth));
    }
    private bool Attention(Vec3d p, float[] view, bool grace = false)
    {
        double num = p.X - origin.X;
        double num2 = p.Y - origin.Y;
        double num3 = p.Z - origin.Z;
        double num4 = (double)view[0] * num + (double)view[4] * num2 + (double)view[8] * num3 + (double)view[12];
        double num5 = (double)view[1] * num + (double)view[5] * num2 + (double)view[9] * num3 + (double)view[13];
        double num6 = (double)view[2] * num + (double)view[6] * num2 + (double)view[10] * num3 + (double)view[14];
        double num7 = (double)projection[11] * num6 + (double)projection[15];
        if (num7 <= 0.0)
        {
            return false;
        }
        double num8 = (double)projection[0] * num4 / num7 / ElfWispLookRules.AimHalfX(grace, look.Wisp.AimTolerance);
        double num9 = (double)projection[5] * num5 / num7 / ElfWispLookRules.AimHalfY(grace, look.Wisp.AimTolerance);
        return num8 * num8 + num9 * num9 <= 1.0;
    }
    private void TargetCentre(Sample sample)
    {
        Position(sample.Entity, point);
        point.Y += (sample.Entity.SelectionBox.Y1 + sample.Entity.SelectionBox.Y2) * 0.5;
    }
    private void SampleFocus(RFMechanicsConfig cfg, float[] view)
    {
        double num = Math.Clamp(now - focusAt, 0.0, 0.15);
        focusAt = now;
        if (glimpseRequested && now > previewDeadline)
        {
            glimpseRequested = false;
            Trace("glimpse preview expired before zoom");
        }
        bool flag = glimpseRequested && Zooming && api.Input.MouseGrabbed;
        if (flag)
        {
            glimpseRequested = false;
            StartTrace();
        }
        int num2 = 0;
        int num3 = 0;
        double num4 = WatchfulnessPatienceRules.ObservationSeconds(cfg.WatchfulnessObservationSeconds, cfg.ElfPatienceObservationSeconds, patienceRamp);
        foreach (Sample sample in samples.Values)
        {
            if (!Valid(sample.Entity))
            {
                sample.Observation = 0.0;
                continue;
            }
            TargetCentre(sample);
            if (!Zooming)
            {
                sample.Observation = 0.0;
                continue;
            }
            if (glimpses.Exists((Glimpse g) => g.Source == sample))
            {
                sample.Observation = 0.0;
                continue;
            }
            if (!Attention(point, view) || !((double)point.SquareDistanceTo(body) <= radius * radius) || num2 >= 8)
            {
                sample.Observation = Math.Max(0.0, sample.Observation - num * 2.0);
                continue;
            }
            num2++;
            if (!ClearRay(point.X, point.Y, point.Z))
            {
                sample.Observation = 0.0;
                continue;
            }
            sample.Observation += num;
            if ((!flag && sample.Observation < num4) || glimpses.Count >= glimpseCap)
            {
                continue;
            }
            sample.Observation = 0.0;
            if (!shapes.CanDraw(sample.Entity))
            {
                Trace("discovery unavailable: renderer/mesh/animation unsupported or not ready");
                continue;
            }
            if (!ShapeVisible(sample, out Vec3f _, out Vec3f _, out string _))
            {
                Trace("discovery withheld: solid viewing volume or occlusion budget");
                continue;
            }
            Glimpse glimpse = new Glimpse
            {
                Source = sample,
                Born = now,
                Life = glimpseLife,
                Traced = Tracing
            };
            glimpses.Add(glimpse);
            num3++;
            if (!flag)
            {
                spotted.Add(sample.Entity.EntityId);
                api.ModLoader.GetModSystem<RaceFeedbackModSystem>().Discovered();
            }
            if (glimpse.Traced)
            {
                Trace($"glimpse emitted preview={flag}, observation={num4:0.0}s, distance={point.DistanceTo(body):0.0}m");
            }
        }
        if (flag)
        {
            string message = $"GLIMPSE PREVIEW: {num3} emitted, {num2} focused candidates checked; retained/submitted evidence is in client log. No normal observation validation.";
            api.ShowChatMessage(message);
            Trace(message);
        }
    }
    private bool ShapeVisible(Sample sample, out Vec3f clipMin, out Vec3f clipMax, out string reason)
    {
        var e=sample.Entity; var box=e.SelectionBox;
        // Shader clips geometry to this same box. This makes the occlusion proof independent
        // of animations, tails or modded meshes extending beyond their selection bounds.
        double minX=e.Pos.X+box.X1-0.25, maxX=e.Pos.X+box.X2+0.25;
        double minY=e.Pos.InternalY+box.Y1+0.06, maxY=e.Pos.InternalY+box.Y2+0.25;
        double minZ=e.Pos.Z+box.Z1-0.25, maxZ=e.Pos.Z+box.Z2+0.25;
        clipMin=new Vec3f((float)(minX-origin.X),(float)(minY-origin.Y),(float)(minZ-origin.Z));
        clipMax=new Vec3f((float)(maxX-origin.X),(float)(maxY-origin.Y),(float)(maxZ-origin.Z));
        return ClearVolume(minX-0.002,minY-0.002,minZ-0.002,maxX+0.002,maxY+0.002,maxZ+0.002, out reason);
    }
    private void DrawGlimpses(float[] view, float dt)
    {
        bool flag = Redesign && glimpses.Count > 0;
        if (flag)
        {
            PrepareWisp(sync.Settings);
        }
        for (int num = glimpses.Count - 1; num >= 0; num--)
        {
            Glimpse glimpse = glimpses[num];
            Entity entity = glimpse.Source.Entity;
            TargetCentre(glimpse.Source);
            string text = ((!Valid(entity)) ? "invalid/dead/despawned" : null);
            if (glimpse.Source.Position.SquareDistanceTo(entity.Pos.X, entity.Pos.InternalY, entity.Pos.Z) > 4f)
            {
                text = "teleport";
            }
            if ((double)point.SquareDistanceTo(body) > radius * radius)
            {
                text = "range";
            }
            if (Zooming && Attention(point, view, grace: true))
            {
                glimpse.Spent = 0.0;
            }
            else
            {
                glimpse.Spent += Math.Max(0f, Math.Min(dt, 0.25f));
            }
            if (glimpse.Spent >= glimpse.Life)
            {
                text = "expired";
            }
            if (!OnScreen(point, view))
            {
                text = "off-screen";
            }
            Vec3f clipMin = new Vec3f();
            Vec3f clipMax = new Vec3f();
            if (text == null && !ShapeVisible(glimpse.Source, out clipMin, out clipMax, out string reason))
            {
                text = reason;
            }
            if (text != null)
            {
                if (glimpse.Traced)
                {
                    Trace($"glimpse retired={text}, submitted={glimpse.Submitted}, age={now - glimpse.Born:0.000}s");
                }
                glimpses.RemoveAt(num);
                glimpse.Source.Observation = 0.0;
            }
            else
            {
                float num2 = (float)((flag ? (look.OutlineAlpha * wispLook.HaloAlpha) : look.GlimpseAlpha) * Math.Min(1.0, (now - glimpse.Born) / look.GlimpseFadeIn) * SmoothFade((glimpse.Life - glimpse.Spent) / look.GlimpseFadeOut));
                if (flag)
                {
                    outline.Colour.Set((float)wispLook.HaloR / 255f, (float)wispLook.HaloG / 255f, (float)wispLook.HaloB / 255f);
                    outline.Centre.Set((float)(point.X - origin.X), (float)(point.Y - origin.Y), (float)(point.Z - origin.Z));
                    outline.Eye.Set((float)(camera.X - origin.X), (float)(camera.Y - origin.Y), (float)(camera.Z - origin.Z));
                    outline.Time = (float)(now - glimpse.Born);
                }
                bool flag2 = shapes.Draw(entity, view, projection, clipMin, clipMax, num2, look, flag ? outline : null);
                if (glimpse.Traced && (!glimpse.Submitted || (!glimpse.PeakLogged && now - glimpse.Born >= 0.2)))
                {
                    Trace($"glimpse retained -> submitted={flag2}, alpha={num2:0.000}, {ProjectedBounds(clipMin, clipMax, view)}, geometry=animated entity mesh, framebuffer visibility unverified");
                    if (now - glimpse.Born >= 0.2)
                    {
                        glimpse.PeakLogged = true;
                    }
                }
                glimpse.Submitted |= flag2;
            }
        }
    }
    private static double SmoothFade(double remaining)
    {
        double t = Math.Clamp(remaining, 0, 1);
        return t*t*(3-2*t);
    }
    private string ProjectedBounds(Vec3f min,Vec3f max,float[] view)
    {
        double left=1e9,right=-1e9,bottom=1e9,top=-1e9;
        for(int c=0;c<8;c++)
        {
            double x=(c&1)==0?min.X:max.X,y=(c&2)==0?min.Y:max.Y,z=(c&4)==0?min.Z:max.Z;
            double vx=view[0]*x+view[4]*y+view[8]*z+view[12];
            double vy=view[1]*x+view[5]*y+view[9]*z+view[13];
            double vz=view[2]*x+view[6]*y+view[10]*z+view[14];
            double w=projection[11]*vz+projection[15];
            if(w<=0) return "clip volume crosses camera";
            double nx=projection[0]*vx/w,ny=projection[5]*vy/w;
            left=Math.Min(left,nx);right=Math.Max(right,nx);bottom=Math.Min(bottom,ny);top=Math.Max(top,ny);
        }
        return $"clipCentreNdc=({(left+right)/2:0.000},{(bottom+top)/2:0.000}), clipSize=({(right-left)*api.Render.FrameWidth/2:0.0},{(top-bottom)*api.Render.FrameHeight/2:0.0})px";
    }
}
