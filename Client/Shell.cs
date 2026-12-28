using EFT;
using EFT.InventoryLogic;
using EFT.AssetsManager;
using UnityEngine;
using System;
using System.Collections.Generic;
using HarmonyLib;
namespace Nocturne
{
    public partial class Plugin
    {
        static void Dress(object __instance, PlayerBody __0, GameObject __1)
        {
            if (!app || !__0 || !__1)
                return;
            try
            {
                var slot = AccessTools.Field(__instance.GetType(), "_slot")?.GetValue(__instance) as Slot;
                var item = slot?.ContainedItem;
                string id = item?.StringTemplateId;
                if (id == null || !id.StartsWith(Kit.Prefix, StringComparison.Ordinal))
                    return;
                Refit(__0);
                var kit = __1.GetComponent<Shell>() ?? __1.AddComponent<Shell>();
                kit.Wear(__0, item);
            }
            catch (Exception e) { app.Logger.LogWarning("Dress " + e.Message); }
        }
        static void Reuse(AssetPoolObject __instance)
        {
            if (__instance && __instance.TryGetComponent<Shell>(out var shell))
                shell.Remove();
        }
    }

    public partial class Plugin
    {
        // Both Item Overlook and the compact inspection panel have a final positioning step.
        static void InspectReady(GameObject __0, Item ____currentItem, EFT.UI.WeaponModding.WeaponPreview __instance)
        {
            if (!app)return;
            if(__instance && PackStand.Bind(__instance,____currentItem,__0))return;
            if (!__0 || ____currentItem == null)return;
            if (____currentItem.StringTemplateId?.StartsWith(Kit.Prefix, StringComparison.Ordinal) == true)
            {
                Inspect(____currentItem, __0);
                if(__0.TryGetComponent<Shell>(out var shell))shell.Place(__instance);
            }
            else if (__0.TryGetComponent<Shell>(out var old)) old.Remove();
        }
        static void Inspect(Item __0, GameObject __result)
        {
            if (!app || !__result || __0 == null || !__0.StringTemplateId.StartsWith(Kit.Prefix, StringComparison.Ordinal))
                return;
            try
            {
                string name = Shell.Label(__0.StringTemplateId);
                if (!Gallery.Get(name))
                    return;
                var shell = __result.GetComponent<Shell>() ?? __result.AddComponent<Shell>();
                shell.Show(name, __0);
            }
            catch (Exception e) { app.Logger.LogWarning("NOC preview " + e.Message); }
        }
    }
    public sealed partial class Shell : MonoBehaviour
    {
        VisorDrive gaze;
        readonly GearDetail detail = new GearDetail();
        readonly List<GameObject> pieces = new List<GameObject>();
        readonly List<Renderer> hidden = new List<Renderer>();
        PlayerBody body;
        UnityEngine.Object skeletonSource,skinSource;
        static UnityEngine.Object SkinOf(PlayerBody actor,string name)
        {
            var key=name=="helmet"?EBodyModelPart.Head:EBodyModelPart.Body;
            return actor.BodySkins!=null && actor.BodySkins.TryGetValue(key,out var skin)?skin:null;
        }
        string preview;
        int layer;
        static bool Attachment(Transform t, Transform root)
        {
            while (t && t != root)
            {
                if (t.name.StartsWith("mod_", StringComparison.OrdinalIgnoreCase) || t.name.StartsWith("NOC / ", StringComparison.Ordinal))
                    return true;
                t = t.parent;
            }
            return false;
        }
        public static string Label(string id)
        {
            if (id == null || id.Length != 24 || !id.StartsWith(Kit.Prefix, StringComparison.Ordinal)) return null;
            if (id == Kit.Tag)
                return "tag";
            if (id == Kit.Id(1))
                return "helmet";
            if (id == Kit.Id(2))
                return "chest";
            if (id == Kit.Id(3))
                return "rig";
            if (id == Kit.Id(4))
                return "pack";
            if (id == Kit.Id(5))
                return "quad";
            int n = Convert.ToInt32(id.Substring(Kit.Prefix.Length), 16);
            return n >= 10 && n <= 14 ? "hard" : n >= 20 && n < 50 ? (n % 2 == 0 ? "hard" : "soft") : null;
        }
        static readonly EquipmentSlot[] watched = { EquipmentSlot.Headwear, EquipmentSlot.ArmorVest, EquipmentSlot.TacticalVest, EquipmentSlot.Backpack };
        static readonly string[] ids = { Kit.Id(1), Kit.Id(2), Kit.Id(3), Kit.Id(4) };
        internal static bool HasKit(PlayerBody active)
        {
            if (active.Equipment == null) return false;
            for (int i=0;i<watched.Length;i++)
                if (active.Equipment.GetSlot(watched[i])?.ContainedItem?.StringTemplateId == ids[i]) return true;
            return false;
        }
        internal static void Reconcile(PlayerBody active)
        {
            if (active.Equipment == null) return;
            for (int i=0;i<watched.Length;i++)
            {
                var item = active.Equipment.GetSlot(watched[i])?.ContainedItem;
                if (item?.StringTemplateId != ids[i]) continue;
                var model = active.GetSlotViewByItem(item)?.Model;
                if (!model || !model.activeInHierarchy) continue;
                var kit = model.GetComponent<Shell>() ?? model.AddComponent<Shell>();
                if (!kit.ReadyFor(active,item)) kit.Wear(active,item);
            }
        }
        bool ReadyFor(PlayerBody active,Item item)
        {
            if (body != active || source != item || pieces.Count == 0 || skeletonSource!=active.SkeletonRootJoint ||
                skinSource!=SkinOf(active,Label(item.StringTemplateId))) return false;
            foreach (var piece in pieces) if (!piece) return false;
            return true;
        }
        void Sources(out Bounds bounds)
        {
            bounds = new Bounds();
            layer = gameObject.layer;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (!r || r.forceRenderingOff || !(r is MeshRenderer || r is SkinnedMeshRenderer) || Attachment(r.transform, transform))
                    continue;
                if (hidden.Count == 0)
                {
                    bounds = r.bounds;
                    layer = r.gameObject.layer;
                }
                else
                    bounds.Encapsulate(r.bounds);
                hidden.Add(r);
            }
        }
        bool Add(string label, Transform bone, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            var part = Gallery.Add(label, bone, pos, rot, scale, layer);
            if (!part)
                return false;
            pieces.Add(part);
            RegisterDamage(label, part);
            if (label == "helmet") helmetRoot = part.transform;
            return true;
        }
        void Attach(string label, Transform bone, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            if (bone)
                Add(label, bone, bone.InverseTransformPoint(pos), Quaternion.Inverse(bone.rotation) * rot, scale);
        }
        internal void Show(string name, Item item)
        {
            if (body || !Gallery.Get(name) || name != Label(item?.StringTemplateId)) return;
            if (preview == name && ReferenceEquals(source,item) && pieces.Count>0 && pieces[0])
            {
                // UI layers can change between the factory and the camera positioning callback.
                if (hidden.Count > 0 && hidden[0]) layer = hidden[0].gameObject.layer;
                foreach (var piece in pieces) if (piece) piece.layer=layer;
                if (optic) optic.layer=layer;
                SetVisible(true);
                return;
            }
            Remove();
            source = item;
            Sources(out var bounds);
            if (hidden.Count == 0) return;
            try
            {
                var target = Gallery.Get(name).bounds;
                if (name == "chest")
                {
                    target.Encapsulate(new Bounds(new Vector3(0,-.302f,0)+Gallery.Get("hip").bounds.center,Gallery.Get("hip").bounds.size));
                    target.Encapsulate(new Bounds(new Vector3(0,.035f,0),new Vector3(.634f,.30f,.22f)));
                }
                float ratio = bounds.size.magnitude / target.size.magnitude;
                var scale = Vector3.one * (ratio > .01f ? Mathf.Clamp(ratio, .5f, 1.45f) : 1f);
                var center = transform.InverseTransformPoint(bounds.center);
                if (!(center.sqrMagnitude < 4f)) center = Vector3.zero;
                var position = center - Vector3.Scale(target.center,scale);
                if (!Add(name,transform,position,Quaternion.identity,scale)) { Remove(); return; }
                preview=name;
                if (name == "chest")
                {
                    // Same pieces and attachment axes as Art/Studio.py, all relative to the chest.
                    var torso = pieces[0].transform;
                    Add("hip", torso, new Vector3(0,-.302f,0),Quaternion.identity,Vector3.one);
                    for (int side=-1;side<=1;side+=2)
                    {
                        var r = Quaternion.Euler(0,0,13*side) * Quaternion.Euler(0,76*side,0);
                        var pad = Gallery.Add(side<0?"plaincap":"pauldron",torso,
                            new Vector3(.215f*side,.010f,0),r,new Vector3(side*1.07f,1.035f,1.07f),layer);
                        if (!pad) continue;
                        pieces.Add(pad);
                        RegisterDamage("guard",pad,side<0?5:6);
                    }
                }
                SetVisible(true);
                if (helmetRoot) SyncOptic();
                UpdateDamage();
            }
            catch { Remove(); throw; }
        }
        // Measure the actor's bare skull in the helmet frame just once at
        // bind time. Restrict the envelope to the cranium to exclude the neck.
        static void HeadFit(PlayerBody actor,Transform head,Quaternion rot,ref Vector3 origin,ref Vector3 size)
        {
            if(actor.BodySkins==null || !actor.BodySkins.TryGetValue(EBodyModelPart.Head,out var skin) || !skin)return;
            Mesh sample=null;
            try{
                var inv=Quaternion.Inverse(rot);
                foreach(var renderer in skin.GetRenderers()){
                    if(!(renderer is SkinnedMeshRenderer sr) || !sr || !sr.sharedMesh || !sr.enabled)continue;
                    if(!sample)sample=new Mesh();
                    sr.BakeMesh(sample);
                    var vertices=sample.vertices;
                    float top=-1;
                    for(int i=0;i<vertices.Length;i++){
                        var p=inv*(sr.transform.TransformPoint(vertices[i])-head.position);
                        vertices[i]=p;
                        if(p.sqrMagnitude<.105f && p.y>top)top=p.y;
                    }
                    if(!(top>.064f && top<.27f))continue;
                    float left=1,right=-1,back=1,front=-1;
                    foreach(var p in vertices){
                        if(p.y<top-.185f || p.sqrMagnitude>.105f)continue;
                        left=Math.Min(left,p.x);right=Math.Max(right,p.x);
                        back=Math.Min(back,p.z);front=Math.Max(front,p.z);
                    }
                    float width=right-left,depth=front-back;
                    if(!(width>.115f && width<.25f && depth>.135f && depth<.30f))continue;
                    size=new Vector3(Mathf.Clamp((width+.041f)/.206f,1.135f,1.255f),1.235f,
                        Mathf.Clamp((depth+.066f)/.274f,1.12f,1.235f));
                    origin=head.position+rot*new Vector3((left+right)*.5f,top-.136f,(front+back)*.5f-.012f);
                    return;
                }
            }catch(Exception e){Debug.LogWarning("NOC / using head joint for N-01: "+e.Message);}
            finally{if(sample)Destroy(sample);}
        }
        internal void Wear(PlayerBody active, Item item)
        {
            Remove();
            source = item;
            var label = Label(item.StringTemplateId);
            if (!Gallery.Get(label) || label == "quad" || label == "hard" || label == "soft")
                return;
            if (Tailor.First(active)) return;
            var joints = new JointMap(active,EBodyModelPart.Body);
            if (!Fit.Frame(active,joints,out var frame)) return;
            var center=frame.Center;
            var rot=frame.Rotation;
            var up = rot * Vector3.up;
            var forward = rot * Vector3.forward;
            Sources(out _);
            if (hidden.Count == 0) layer=joints.Layer;
            body = active;
            skeletonSource=active.SkeletonRootJoint;
            skinSource=SkinOf(active,label);
            try
            {
                if (label == "helmet")
                {
                    if (!frame.Head)
                    {
                        Remove();
                        return;
                    }
                    Transform mount = null;
                    foreach (var node in GetComponentsInChildren<Transform>(true))
                        if (string.Equals(node.name, "mod_nvg", StringComparison.OrdinalIgnoreCase))
                        {
                            mount = node;
                            break;
                        }
                    var pos=frame.Head.position+up*.042f;
                    if(mount){
                        var dir=Vector3.ProjectOnPlane(mount.position-pos,up);
                        if(dir.sqrMagnitude>.0025f && dir.sqrMagnitude<.09f)
                            rot=Quaternion.LookRotation(dir,up);
                    }
                    var size=new Vector3(1.16f,1.23f,1.15f);
                    HeadFit(active,frame.Head,rot,ref pos,ref size);
                    Attach("helmet",frame.Head,pos,rot,size);
                    if (helmetRoot && helmetRoot.GetComponent<MeshFilter>().sharedMesh.subMeshCount==3)
                    {
                        try { gaze=new VisorDrive(helmetRoot,frame.Head,active); }
                        catch(Exception e) {Debug.LogWarning("NOC / passive visor: "+e.Message);}
                    }
                }
                else if (label == "pack")
                    Attach("pack", frame.Spine, center - forward * .213f - up * .034f, rot * Quaternion.Euler(0, 180, 0),new Vector3(1.06f,1.08f,1.06f));
                else
                {
                    Attach(label,frame.Spine,center,rot,label=="rig"?
                        new Vector3(1.09f,1.08f,1.10f):new Vector3(1.085f,1.075f,1.07f));
                    if (label == "chest" && pieces.Count > 0)
                    {
                        Attach("hip",frame.Pelvis,frame.Belt,frame.HipRotation,new Vector3(1.055f,1.12f,1.05f));
                        var legs = new JointMap(active,EBodyModelPart.Feet);
                        foreach (int zone in Fit.Zones)
                        {
                            var part = Fit.Piece(active, zone<10 ? joints : legs,frame,zone,true,layer);
                            if (!part) continue;
                            pieces.Add(part);
                            RegisterDamage("guard",part,zone);
                        }
                    }
                }
                if (pieces.Count == 0)
                {
                    Remove();
                    return;
                }
                SetVisible(true);
                if (helmetRoot) SyncOptic();
                UpdateDamage();
            }
            catch { Remove(); throw; }
        }
        void SetVisible(bool show)
        {
            if (!show && opticVisible) ReleaseOptic();
            foreach (var r in hidden)
                if (r && r.forceRenderingOff != show)
                    r.forceRenderingOff = show;
            foreach (var p in pieces)
                if (p && p.activeSelf != show)
                    p.SetActive(show);
        }
        void LateUpdate()
        {
            if(pendingPreview)PositionPreview();
            UpdateDamage();
            if (helmetRoot) SyncOptic();
            if (pieces.Count == 0) return;
            bool worn=preview==null && body && !Tailor.First(body);
            if (worn)
            {
                detail.Update(body,pieces,optic);
                if (gaze!=null)
                {
                    try { gaze.Tick(); }
                    catch(Exception e) {gaze=null;Debug.LogWarning("NOC / gaze paused: "+e.Message);}
                }
            }
            SetVisible(preview!=null || worn);
        }
        void OnEnable()
        {
            if (preview != null)
                SetVisible(true);
        }
        void OnDisable()
        {
            SetVisible(false);
        }
        void OnDestroy()
        {
            Remove();
        }
        public void Remove()
        {
            RestoreMarkers();
            SetVisible(false);
            ReleaseOptic();
            gaze=null;
            helmetRoot = null;
            hidden.Clear();
            wear.Clear();
            source = null;
            at = 0;
            foreach (var p in pieces)
                if (p)
                    Destroy(p);
            pieces.Clear();
            detail.Reset();
            body = null;
            skeletonSource=skinSource=null;
            pendingPreview=null;
            preview = null;
        }
    }
}
