using System;
using System.Collections.Generic;
using EFT;
using EFT.CameraControl;
using EFT.Ballistics;
using EFT.InventoryLogic;
using NightCamera=BSG.CameraEffects.NightVision;
using HeatCamera=global::ThermalVision;
using UnityEngine;
using Path = Nocturne.Kit.Path;
using Span = Nocturne.Q4Signal.Span;
using Strip = Nocturne.Q4Signal.Strip;
namespace Nocturne
{
    // The local Q4 only. Cache allocation and UI layout, never line of sight.
    internal sealed partial class Fusion
    {
        readonly ThermalChannel channel=new ThermalChannel();
        HeatCamera heat;
        NightCamera nightEffect;
        readonly Q4Night nightChannel=new Q4Night();
        bool assisted;
        internal bool Infrared {get;set;}
        internal bool Assisted=>assisted && nightChannel.Active;
        internal bool NightRunning=>!assisted && nightChannel.Active;
        internal bool Running=>channel.Active || Assisted;
        internal int VisibleCount=>used;
        internal int CandidateCount{get;private set;}
        internal float Gain=>nightEffect?nightChannel.Level:channel.Level;
        internal int ThermalFloor { set { channel.Floor=Mathf.Clamp(value,12,84); } }
        internal bool ReversePalette { set { channel.Reverse=value; } }
        float warnAfter;
        void Missing(string why){
            if(Time.unscaledTime<warnAfter)return;
            warnAfter=Time.unscaledTime+10;
            Debug.LogWarning("NOCTURNE / Q4 thermal unavailable: "+why);
        }
        Camera camera;
        float sampleTime,deadline,gain=1,desired=1;
        Exposure probe;
        bool pending, automatic;
        int serial, used, frame;
        GUIStyle label;
        readonly RaycastHit[] hits=new RaycastHit[48];
        readonly List<Candidate> queue=new List<Candidate>(48);
        readonly List<Display> displays=new List<Display>(12);
        readonly Dictionary<int,History> tracks=new Dictionary<int,History>();
        readonly List<int> expired=new List<int>();
        readonly Q4Signal.Plane mask=new Q4Signal.Plane();
        readonly Strip[] strips=new Strip[80];
        readonly Collider[] unique=new Collider[80];
        int collected;
        float signal=1;
        internal int CachedPlanes=>displays.Count;
        internal int UsedRays {get;private set;}
        struct Candidate { internal Component target; internal PlayerBones bones; internal Stand dummy; internal bool practice; internal float distance; }
        struct History { internal Span area; internal int frame; internal float time; }
        sealed class Display
        {
            internal Rect region,box;
            internal string text;
            internal int meters=-1;
            internal Texture2D texture;
            byte[] rgba;
            internal void Set(Q4Signal.Plane mask, Span span, float dist)
            {
                if (!texture)
                {
                    // Alpha-only texture swizzles vary across backends. Provide
                    // actual white RGB to IMGUI and vary just the coverage.
                    texture=new Texture2D(Q4Signal.Plane.W,Q4Signal.Plane.H,TextureFormat.RGBA32,false,true)
                    { name="NOCTURNE / Q4", wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear };
                    rgba=new byte[mask.Pixels.Length*4];
                    for(int i=0;i<rgba.Length;i++) rgba[i]=255;
                }
                for(int i=0;i<mask.Pixels.Length;i++) rgba[i*4+3]=mask.Pixels[i];
                texture.LoadRawTextureData(rgba);
                texture.Apply(false,false);
                var b=mask.Texture;
                region=new Rect(b.Left,b.Top,b.W,b.H);
                box=new Rect(span.Left,span.Top,span.W,span.H);
                int m=Mathf.RoundToInt(dist);
                if (meters!=m) { meters=m; text=m+" m"; }
            }
        }
        void CancelMeter()
        {
            ++serial;
            pending=false;
            automatic=false;
            sampleTime=0;
            gain=desired=1;
            if(probe)
            {
                probe.Detach();
                probe.enabled=false;
                UnityEngine.Object.Destroy(probe);
            }
            probe=null;
        }
        public void Reset(bool stop=true,bool stopNight=true)
        {
            UsedRays=0;
            if (ReferenceEquals(camera,null) && ReferenceEquals(heat,null) && !pending && used==0 && !probe) return;
            used=0;
            tracks.Clear();
            ClearRange();
            queue.Clear();
            Array.Clear(unique,0,unique.Length);
            collected=0;
            CancelMeter();
            camera=null;heat=null;nightEffect=null;assisted=false;
            try{channel.Restore(stop);}
            finally{nightChannel.Restore(stopNight);}
        }
        public void Dispose()
        {
            Reset();
            channel.Dispose();
            foreach(var d in displays) if (d.texture) UnityEngine.Object.Destroy(d.texture);
            displays.Clear();
        }
        void Adjust(bool adaptive)
        {
            float now=Time.unscaledTime;
            if(!adaptive || !SystemInfo.supportsAsyncGPUReadback)
            {
                if(automatic)CancelMeter();
                return;
            }
            automatic=true;
            if(pending && now>deadline) { CancelMeter();sampleTime=now+.65f;return; }
            gain=Q4Signal.Adapt(gain,desired,Time.unscaledDeltaTime);
            if(pending || now<sampleTime) return;
            if(!probe)probe=camera.gameObject.AddComponent<Exposure>();
            pending=true;
            deadline=now+1.25f;
            sampleTime=now+.105f;
            int id=serial;
            // Low-rate measurement only. Ignore late replies from a different camera or mode.
            bool isNight=nightEffect;

            bool ir=isNight && assisted;
            float measuredAuto=gain;
            probe.Request(camera,l =>
            {
                if(serial!=id || !pending)return;
                pending=false;
                // NV intensity is a linear multiplier, unlike the White Hot ramp.
                // Gain is applied on top of the selected manual exposure. In
                // IR mode invert the automatic part only. Keep the low light
                // boost bounded so hot reflectors do not wash out the room.
                if(l<0 || !Q4Signal.Valid(l))desired=1;
                else if(ir)desired=Q4Signal.InfraredTarget(l,measuredAuto);
                else if(isNight)desired=Mathf.Clamp(.17f*measuredAuto/Mathf.Max(.01f,l),.23f,3.35f);
                else desired=Q4Signal.HeatTarget(l,measuredAuto,channel.Floor);
                if(l<0)sampleTime=Time.unscaledTime+1f;
            });
        }
        Path Trace(Vector3 start, Vector3 finish, Player self, Component target)
        {
            Vector3 delta = finish - start;
            float d = delta.magnitude;
            if (d < .05f)
                return Path.Blocked;
            int n = Physics.RaycastNonAlloc(start, delta / d, hits, d, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (n >= hits.Length)
                return Path.Blocked;
            Path path = Path.Clear;
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider;
                if (!c) return Path.Blocked;
                var t = c.transform;
                if (t.IsChildOf(((Component)self).transform) || t.IsChildOf(((Component)target).transform))
                    continue;
                var bc = c.GetComponentInParent<BallisticCollider>();
                if (bc is BodyPartCollider bp && (ReferenceEquals(bp.Player, target) || ReferenceEquals(bp.Player, self)))
                    continue;
                if (!bc)
                {
                    var mat = c.sharedMaterial;
                    var name = mat ? mat.name : string.Empty;
                    if (name.IndexOf("glass", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        path = Kit.Merge(path, Path.Glass);
                        continue;
                    }
                    if (name.IndexOf("fabric", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("cloth", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        path = Path.Cloth;
                        continue;
                    }
                    return Path.Blocked;
                }
                switch (bc.TypeOfMaterial)
                {
                    case MaterialType.Glass:
                    case MaterialType.GlassShattered:
                    case MaterialType.GlassVisor:
                        path = Kit.Merge(path, Path.Glass);
                        break;
                    case MaterialType.Fabric:
                        path = Path.Cloth;
                        break;
                    default:
                        return Path.Blocked;
                }
            }
            return path;
        }
        Vector3 start, right, up;
        float width,height,focal;
        Vector3 Project(Vector3 w)
        {
            var q=camera.WorldToViewportPoint(w);
            return new Vector3(q.x*width,(1-q.y)*height,q.z);
        }
        // Real capsule orientation (a crouched or prone player is not a
        // column of vertical dots). Approximate non-capsule volumes conservatively.
        bool ProjectCollider(Collider c,int parts,Player self,Component target,ref int rays,out Strip strip)
        {
            strip=default;
            var bounds=c.bounds;
            var center=bounds.center;
            var ext=bounds.extents;
            if(ext.sqrMagnitude<.000001f) return false;
            Vector3 axis;
            float radius;
            if(c is CapsuleCollider cap)
            {
                var t=cap.transform;
                var dir=cap.direction==0?Vector3.right:cap.direction==1?Vector3.up:Vector3.forward;
                var scale=t.lossyScale;
                float transverse=Mathf.Max(Mathf.Abs(scale[(cap.direction+1)%3]),Mathf.Abs(scale[(cap.direction+2)%3]));
                center=t.TransformPoint(cap.center);
                radius=cap.radius*transverse;
                axis=t.TransformDirection(dir)*Mathf.Max(0,cap.height*.5f*Mathf.Abs(scale[cap.direction])-radius);
            }
            else
            {
                if(c is MeshCollider mesh && !mesh.convex)return false;
                radius=Mathf.Min(ext.x,Mathf.Min(ext.y,ext.z));
                var dir=ext.x>ext.y&&ext.x>ext.z? Vector3.right : ext.z>ext.y ? Vector3.forward:Vector3.up;
                axis=dir*(Mathf.Max(ext.x,Mathf.Max(ext.y,ext.z))-radius);
            }
            return ProjectPart(c,center,axis,radius,parts,self,target,ref rays,out strip);
        }
        bool ProjectPart(Collider c,Vector3 center,Vector3 axis,float radius,int parts,Player self,Component target,ref int rays,out Strip strip)
        {
            strip=default;
            if(!(radius>.001f && radius<.65f) || axis.sqrMagnitude>.8f)return false;
            var a=Project(center-axis);
            var b=Project(center+axis);
            if(a.z<=camera.nearClipPlane || b.z<=camera.nearClipPlane) return false;
            float px=Mathf.Clamp(focal*(radius*2/(a.z+b.z)),1.02f,height*.16f);
            float length=new Vector2(b.x-a.x,b.y-a.y).magnitude;
            int samples=Q4Signal.Probes(px*2,length,rays,parts);
            if(samples==0)return false;
            strip=new Strip(a.x,a.y,b.x,b.y,px,samples);
            if(!strip.Bounds.Crop(width,height).Valid)return false;
            Vector3 across=right*(-strip.V)-up*strip.U;
            Vector3 along=right*strip.U-up*strip.V;
            for(int j=0;j<samples;j++)
            {
                var point=center+Strip.Row(j)*(axis+along*(radius*.56f))+Strip.Side(j)*across*(radius*.65f);
                if(c && !(c is CapsuleCollider) && !(c is SphereCollider))
                    point=c.ClosestPoint(point);
                var projected=Project(point);
                if(projected.z<=camera.nearClipPlane || projected.x<0 || projected.y<0 || projected.x>width || projected.y>height)
                    continue;
                --rays;
                strip.Set(j, Trace(start,point,self,target));
            }
            return strip.Visible;
        }
        void Measure(Player self, Candidate candidate, ref int rays)
        {
            var player=candidate.target;
            int n=0;
            if(candidate.bones)
            foreach(var part in candidate.bones.BodyPartColliders)
            {
                if(!part)continue;
                var c=part.Collider;
                if(!c || !c.enabled || !c.gameObject.activeInHierarchy)continue;
                bool duplicate=false;
                for(int i=0;i<n;++i)
                    if(ReferenceEquals(unique[i],c)){duplicate=true;break;}
                if(duplicate)continue;
                unique[n++]=c;
                if(n==unique.Length)break;
            }
            collected=Math.Max(collected,n);
            int count=0;
            for(int k=0;k<n && rays>0;k++)
            {
                if(ProjectCollider(unique[k],n-k,self,player,ref rays,out var strip))
                    strips[count++]=strip;
            }
            if(candidate.dummy!=null){
                int remaining=candidate.dummy.Segments.Count;
                foreach(var segment in candidate.dummy.Segments){
                    if(rays<=0)break;
                    if(!segment.a || !segment.b)continue;
                    var a=segment.a.position;
                    var b=segment.b.position;
                    if(ProjectPart(null,(a+b)*.5f,(b-a)*.5f,segment.radius,remaining--,self,player,ref rays,out var strip))
                        strips[count++]=strip;
                }
            }
            // The camera renders real hot surfaces. Retain their details at close
            // range. Use more assistance only for distant or veiled signatures.
            float accent=Assisted ? .78f : candidate.practice ? .41f : .075f+.34f*Q4Signal.Smooth(Q4Signal.Unit((candidate.distance-60)/240));
            if(count==0 || !mask.Render(strips,count,width,height,signal,accent))return;
            int key=player.GetInstanceID();
            float now=Time.unscaledTime;
            var area=mask.Detected;
            float gap=Mathf.Max(2,height/440);
            if(tracks.TryGetValue(key,out var last) && last.frame+1==frame)
                area=Q4Signal.Follow(last.area,area,now-last.time,gap*.84f);
            tracks[key]=new History{area=area,frame=frame,time=now};
            if(used==displays.Count)displays.Add(new Display());
            displays[used].Set(mask,area.Pad(gap).Crop(width,height),candidate.distance);
            ++used;
        }
        static Camera ActiveCamera(CameraManager manager,Player self)
        {
            var cam=manager?.Camera;
            return (!cam || !cam.isActiveAndEnabled) && self is HideoutPlayer ? Camera.main : cam;
        }
        static T OnCamera<T>(CameraManager manager,Camera cam,T current) where T:MonoBehaviour
        {
            if(current && current.gameObject==cam.gameObject)return current;
            var attached=cam.GetComponent<T>();
            if(attached)return attached;
            return current && manager?.Camera==cam && current.gameObject.activeInHierarchy?current:null;
        }
        // Keep the native thermal observer from re-enabling heat when the
        // physical goggles are lowered again or the first-person camera changes.
        public bool ScanNight(Player self,bool adaptive,float brightness,bool assist=false)
        {
            var manager=CameraManager.Instance;
            var cam=ActiveCamera(manager,self);
            if(!cam || !cam.isActiveAndEnabled){Reset();return true;}
            var nv=OnCamera(manager,cam,manager?.NightVision);
            if(!nv){Reset();return false;}
            if(cam!=camera || nightEffect!=nv || assisted!=assist){
                Reset();
                camera=cam;
                nightEffect=nv;
                assisted=assist;
            }
            var hot=OnCamera(manager,cam,manager?.ThermalVision);
            if(hot){
                if(hot.InProcessSwitching)hot.FastForwardSwitch();
                if(hot.On)hot.Switch(false);
                if(hot.InProcessSwitching)hot.FastForwardSwitch();
            }
            nightChannel.Enable(nv,assist);
            if(!nightChannel.Active){Reset();return false;}
            Adjust(adaptive);
            nightChannel.Gain(Mathf.Clamp(gain*brightness,assist?.048f:.10f,4f));
            return true;
        }
        public void Scan(GameWorld world,Player self,float range,bool adaptive,int budget,float brightness=1,float sensitivity=1,
            ThermalVisionTemplate template=null,bool showTargets=true)
        {
            signal=Mathf.Clamp(sensitivity,.25f,2); UsedRays=0;
            var manager=CameraManager.Instance;
            var cam=ActiveCamera(manager,self);
            if(!cam || !cam.isActiveAndEnabled){Reset();Missing("no active player camera");return;}
            // The native heat buffer cannot recover the near-IR image.
            // Reuse the single NV pass so geometry, clipping, laser switches
            // and occlusion are exactly those of EFT's night sensor.
            if(Infrared && ScanNight(self,adaptive,Q4Signal.IrBase*brightness,true) && Assisted){
                ScanTargets(world,self,range,budget,showTargets);
                return;
            }
            var effect=OnCamera(manager,cam,manager?.ThermalVision);
            var utilities=effect?effect.ThermalVisionUtilities:null;
            if(!effect || utilities?.MaskDescription==null || utilities.ValuesCoefs==null){
                // A custom range camera may not have EFT's thermal pass. Only in
                // the hideout, use an achromatic backdrop plus measured signatures.
                // Recheck the native pass every frame and prefer it as soon as ready.
                if((world is HideoutGameWorld || self is HideoutPlayer) &&
                   ScanNight(self,adaptive,brightness*.62f,true) && Assisted){
                    ScanTargets(world,self,range,budget,showTargets);
                    return;
                }
                Reset();Missing("no initialized ThermalVision on the active camera");return;
            }
            if(cam!=camera || heat!=effect){
                Reset();
                camera=cam;
                heat=effect;
            }
            used=0;
            if(Infrared)Missing("IR sensor unavailable on this camera. WhiteHot has no near-IR.");
            if(heat.InProcessSwitching)heat.FastForwardSwitch();
            if(!channel.Bind(heat,template)){
                Missing("thermal settings not initialized");
                return;
            }
            // Some hideout cameras retain the last NV state independently of
            // the helmet. Never feed an already-green night image into WhiteHot.
            var night=OnCamera(manager,cam,manager?.NightVision);
            if(night && night.InProcessSwitching)night.FastForwardSwitch();
            if(night && night.On){
                night.Switch(false);
                if(night.InProcessSwitching)night.FastForwardSwitch();
            }
            if(!heat.On){
                // The hideout does not run the raid thermal observer.
                heat.Switch(true);
                if(heat.InProcessSwitching)heat.FastForwardSwitch();
                if(!heat.On){Missing("switch did not engage");return;}
                heat.SetMaterialProperties();
            }
            Adjust(adaptive);
            channel.Gain(Mathf.Clamp(gain*brightness,.15f,4f));
            ScanTargets(world,self,range,budget,showTargets);
        }
        void ScanTargets(GameWorld world,Player self,float range,int budget,bool showTargets)
        {
            var cam=camera;
            frame=Time.frameCount;
            used=0;
            queue.Clear();
            CandidateCount=0;
            if(!showTargets || (!world && !(self is HideoutPlayer)) || Screen.width<2 || Screen.height<2){
                tracks.Clear();return;
            }
            width=Screen.width; height=Screen.height;
            var tr=cam.transform;
            start=tr.position; right=tr.right; up=tr.up;
            focal=.5f*height*Mathf.Abs(cam.projectionMatrix.m11);
            if(!Q4Signal.Valid(focal) || focal<1)return;
            bool practice=world is HideoutGameWorld || self is HideoutPlayer;
            if(world && world.AllAlivePlayersList!=null)
                foreach(var p in world.AllAlivePlayersList)
                {
                    if(!p || p==self || p.IsYourPlayer || p.HealthController?.IsAlive!=true || !p.PlayerBones || p.PlayerBones.BodyPartColliders==null)
                        continue;
                    AddTarget(new Candidate{target=p,bones=p.PlayerBones,practice=practice},p.Position+Vector3.up,range);
                }
            if(practice)RangeCandidates(world,self,range);
            CandidateCount=queue.Count;
            int remaining=Mathf.Clamp(budget,128,4096);
            for(int i=0;i<queue.Count;i++)
            {
                int limit=Q4Signal.Quota(remaining,queue.Count-i);
                if(limit==0)continue;
                int left=limit;
                Measure(self,queue[i],ref left);
                UsedRays+=limit-left;
                remaining-=limit-left;
            }
            Array.Clear(unique,0,collected);
            collected=0;
            queue.Clear();
            expired.Clear();
            foreach(var entry in tracks)
                if(entry.Value.frame!=frame)expired.Add(entry.Key);
            for(int j=0;j<expired.Count;j++)tracks.Remove(expired[j]);
        }
        static void Box(Rect r)
        {
            var pixel = Texture2D.whiteTexture;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1), pixel);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 1, r.width, 1), pixel);
            GUI.DrawTexture(new Rect(r.x, r.y, 1, r.height), pixel);
            GUI.DrawTexture(new Rect(r.xMax - 1, r.y, 1, r.height), pixel);
        }
        public void Draw()
        {
            if(used==0 || !camera || !Running || frame!=Time.frameCount || Screen.width!=width || Screen.height!=height)return;
            if(label==null)label=new GUIStyle(GUI.skin.label)
            { alignment=TextAnchor.MiddleCenter, fontStyle=FontStyle.Normal, padding=new RectOffset() };
            label.fontSize=Mathf.Clamp(Mathf.RoundToInt(height/68f),12,26);
            int depth=GUI.depth;
            var color=GUI.color;
            var matrix=GUI.matrix;
            try
            {
                GUI.matrix=Matrix4x4.identity;
                GUI.depth=-60;
                GUI.color=Color.white;
                for(int i=0;i<used;i++) GUI.DrawTexture(displays[i].region,displays[i].texture);
                for(int i=0;i<used;i++)
                {
                    var f=displays[i];
                    var r=f.box;
                    var text=new Rect(Mathf.Clamp(r.center.x-55,0,Mathf.Max(0,width-110)),Mathf.Max(0,r.y-label.fontSize-7),110,label.fontSize+6);
                    GUI.color=new Color(0,0,0,.62f);
                    Box(new Rect(r.x+1,r.y+1,r.width,r.height));
                    label.normal.textColor=Color.black;
                    GUI.Label(new Rect(text.x+1,text.y+1,text.width,text.height),f.text,label);
                    GUI.color=new Color(1,1,1,.91f);
                    Box(r);
                    label.normal.textColor=Color.white;
                    GUI.Label(text,f.text,label);
                }
            }
            finally { GUI.color=color; GUI.depth=depth; GUI.matrix=matrix; }
        }
    }
}
