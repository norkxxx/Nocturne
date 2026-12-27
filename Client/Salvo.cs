using System;
using System.Collections.Generic;
using System.Linq;
using EFT.CameraControl;
using BepInEx.Configuration;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.AssetsManager;
using EFT.Ballistics;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;
namespace Nocturne
{
    public partial class Plugin
    {
        Rack equipped;
        Weapon current;
        GameObject rack;
        Transform parentRoot;
        Handling delta;
        bool silenced;
        readonly List<TwistedModule> extensions=new List<TwistedModule>();
        float bipodFactor=1,burn=1,heatFactor=1,vent=1;
        static float Combine(float total,float factor)=>factor>0&&factor<100?Mathf.Clamp(total*factor,.04f,12):total;
        static void ModHeat(Weapon __instance,ref float __result){if(Mine(__instance))__result*=app.heatFactor;}
        static void ModVent(Weapon __instance,ref float __result){if(Mine(__instance))__result*=app.vent;}
        static void ModBurn(Weapon __instance,ref float __result){if(Mine(__instance))__result*=app.burn;}
        static void ScopeSensitivity(Player.FirearmController __instance,ref float __result){
            if(Active&&app.twisted.Value&&app.activeLens&&ReferenceEquals(local.HandsController,__instance))
                __result/=Mathf.Max(1,app.magnification);
        }
        readonly Dictionary<string,Cycle> cycles=new Dictionary<string,Cycle>();
        readonly List<Mesh> customMeshes=new List<Mesh>();
        readonly List<Material> customMaterials=new List<Material>();
        readonly Dictionary<int,Material> finish=new Dictionary<int,Material>();
        readonly int[] schedule=new int[Rack.Limit];
        readonly Port[] ports=new Port[Rack.Limit];
        Cycle cycle;
        sealed class Port{
            public Transform tip;
            public IWeapon source;
            public bool quiet;
            public Pulse pulse;
        }
        [ThreadStatic] static bool secondary;
        static readonly System.Reflection.MethodInfo native=AccessTools.Method(typeof(Player.FirearmController),"InitiateShot");
        bool reportedPort;
        static Item Virtual(string tpl){
            var f=Singleton<ItemFactory>.Instance;
            return f.CreateItem(f.NextId.ToString(),tpl,null);
        }
        static Vector3 U(System.Numerics.Vector3 v)=>new Vector3(v.X,v.Y,v.Z);
        static Quaternion U(System.Numerics.Quaternion q)=>new Quaternion(q.X,q.Y,q.Z,q.W);
        static bool Mine(Weapon w)=>Active&&app.twisted.Value&&app.equipped!=null&&ReferenceEquals(w,app.current)&&ReferenceEquals((local.HandsController as Player.FirearmController)?.Weapon,w);
        static void ModRecoil(Weapon __instance,ref float __result){if(Mine(__instance)){
            __result=app.delta.Recoil(__result);
            if(app.bipodFactor!=1&&local.IsInPronePose)__result=Mathf.Max(-.97f,(__result+1)*app.bipodFactor-1);
        }}
        static void ModErgo(Weapon __instance,ref float __result){if(Mine(__instance))__result=app.delta.Ergo(__result);}
        static void ModSpeed(Weapon __instance,ref float __result){if(Mine(__instance))__result=app.delta.Speed(__result);}
        static void ModSpread(Weapon __instance,ref float __result){if(Mine(__instance))__result=app.delta.Dispersion(__result);}
        static void ModSilence(Player.FirearmController __instance,ref bool __result){
            if(Active&&app.twisted.Value&&app.silenced&&ReferenceEquals(local.HandsController,__instance)&&Mine(__instance.Weapon))__result=true;
        }
        void ClearModel(){
            for(int i=extensions.Count-1;i>=0;i--)extensions[i].Notify(false);
            extensions.Clear();bipodFactor=burn=heatFactor=vent=1;
            if(rack){rack.SetActive(false);Object.Destroy(rack);}
            foreach(var m in customMeshes)if(m)Object.Destroy(m);
            foreach(var m in customMaterials)if(m)Object.Destroy(m);
            customMeshes.Clear();customMaterials.Clear();finish.Clear();
            ClearTools();Array.Clear(ports,0,ports.Length);
            rack=null;current=null;equipped=null;parentRoot=null;cycle=null;delta=default;silenced=false;reportedPort=false;
        }
        Material Tint(int tone){
            if(finish.TryGetValue(tone,out var m))return m;
            var s=Shader.Find("Standard")??Shader.Find("Unlit/Color")??Shader.Find("Sprites/Default");
            if(!s)return null;
            m=new Material(s){color=new Color32((byte)(tone>>16),(byte)(tone>>8),(byte)tone,255)};
            if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",.33f);
            customMaterials.Add(m);return finish[tone]=m;
        }
        void GeometryNode(Transform node,Solid s,int layer){
            var o=new GameObject("NOC / interface");o.layer=layer;o.transform.SetParent(node,false);
            var mesh=new Mesh{name="Twisted / support"};customMeshes.Add(mesh);
            var pts=new Vector3[s.ix.Count];var ids=new Dictionary<int,List<int>>();
            for(int i=0;i<pts.Length;i+=3){
                int key=s.color[i/3];if(!ids.TryGetValue(key,out var f))ids.Add(key,f=new List<int>());
                for(int j=0;j<3;j++){pts[i+j]=U(s.v[s.ix[i+j]]);f.Add(i+j);}
            }
            mesh.vertices=pts;mesh.subMeshCount=ids.Count;
            var mats=new Material[ids.Count];int k=0;
            foreach(var field in ids){mats[k]=Tint(field.Key);mesh.SetTriangles(field.Value,k++);}
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterials=mats;
        }
        void Model(){
            var fc=local?.HandsController as Player.FirearmController;
            if(!twisted.Value||!Active||local.HealthController?.IsAlive!=true||fc?.Weapon==null||!fc.WeaponRoot){
                if(current!=null)ClearModel();return;
            }
            if(ReferenceEquals(current,fc.Weapon)&&parentRoot==fc.WeaponRoot&&(rack||equipped==null||equipped.parts.Count==0)){
                if(rack)TickTools(fc);return;
            }
            ClearModel();current=fc.Weapon;parentRoot=fc.WeaponRoot;equipped=Load(current);
            if(equipped.Empty){equipped=null;return;}
            if(!cycles.TryGetValue(current.Id,out cycle))cycles[current.Id]=cycle=new Cycle();
            if(equipped.parts.Count==0)return;
            var port=fc.CurrentFireport;
            if(port==null){current=null;return;}
            var axis=-port.up;
            var up=Mathf.Abs(Vector3.Dot(axis,parentRoot.forward))<.8f?parentRoot.forward:parentRoot.right;
            float len=Mathf.Clamp(Vector3.Dot(port.position-parentRoot.position,axis),.14f,.94f);
            var rig=new Rig();
            if(!rig.Build(equipped,len,Shape)){Logger.LogWarning("Twisted / contact failed");equipped=new Rack{source=current.StringTemplateId};return;}
            rack=new GameObject("NOC / Twisted");var root=rack.transform;
            root.SetParent(parentRoot,false);root.rotation=Quaternion.LookRotation(axis,up);
            root.position=port.position-axis*len;
            int layer=parentRoot.gameObject.layer;
            GeometryNode(root,rig.nodes[0].shape,layer);
            for(int i=0;i<equipped.parts.Count;i++){
                var p=equipped.parts[i];var nodeData=rig.nodes[i+1];var e=catalog[p.tpl];
                var node=new GameObject("Twisted / "+e.name).transform;node.SetParent(root,false);
                node.localPosition=U(nodeData.point);node.localRotation=U(nodeData.turn);
                float size=nodeData.shape.L;
                // The load-bearing adapter stays visible even when the host prefab is unavailable.
                EFT.InventoryLogic.Mod instance=null;
                try{instance=Virtual(p.tpl) as EFT.InventoryLogic.Mod;}catch(Exception ex){Logger.LogDebug(ex.Message);}
                if(instance!=null&&TryMesh(p,instance,node,ref size,layer)){
                    var socket=new Solid();
                    socket.Tube(-.004f,.02f,.014f,Solid.Steel);socket.Tube(.004f,.009f,.015f,Solid.Brass);
                    socket.Tube(0,size,.005f,Solid.Dark);
                    foreach(var child in equipped.parts.Select((item,n)=>(item,n)).Where(a=>a.item.parent==i)){
                        var dest=U(nodeData.Local(rig.nodes[child.n+1].point));
                        var rod=new GameObject("NOC / joint").transform;rod.SetParent(node,false);
                        rod.localPosition=Vector3.forward*dest.z;var dir=dest-rod.localPosition;
                        if(dir.sqrMagnitude>.000001f){
                            rod.localRotation=Quaternion.LookRotation(dir);
                            var joint=new Solid();joint.Tube(0,dir.magnitude,.005f,Solid.Matte,8);GeometryNode(rod,joint,layer);
                        }
                    }
                    GeometryNode(node,socket,layer);
                }else GeometryNode(node,nodeData.shape,layer);
                var m=e.mod;
                if(instance!=null){
                    delta.Add(instance.Recoil,instance.Ergonomics,instance.Accuracy,instance.Velocity);
                    heatFactor=Combine(heatFactor,instance.HeatFactor);
                    vent=Combine(vent,instance.CoolFactor);
                    burn=Combine(burn,instance.DurabilityBurnModificator);
                }else delta.Add(m.Recoil,m.Ergonomics,m.Accuracy,m.Velocity);
                if(m is BipodTemplate support)bipodFactor=Combine(bipodFactor,support.BipodRecoilMultiplier);
                extensions.Add(new TwistedModule(current,instance,p,node,i));
                if(p.Emits){
                    var tip=new GameObject("Twisted / port "+i).transform;tip.SetParent(node,false);
                    tip.localPosition=Vector3.forward*size;
                    var line=ports[i]=new Port{tip=tip,source=current};
                    if(p.kind==7)try{
                        if(instance is Launcher launcher)line.source=launcher;
                    }catch(Exception err){Logger.LogWarning("Twisted / GL "+err.Message);}
                }
                if(p.kind==8){
                    int a=p.parent;while(a>=0&&!equipped.parts[a].Emits)a=equipped.parts[a].parent;
                    if(a>=0){
                        var t=ports[a];t.tip.SetParent(node,false);t.tip.localRotation=Quaternion.identity;
                        t.tip.localPosition=Vector3.forward*size;t.quiet|=m is SilencerTemplate;
                    }else silenced|=m is SilencerTemplate;
                }
                AddTool(e,p,node,size);
            }
            foreach(var ext in extensions)ext.Notify(true);
            try{fc.RecalculateErgonomic();}catch(Exception ex){Logger.LogDebug(ex.Message);}
            TickTools(fc);
        }
        // Render-only instances. No additional inventory items or extra physics bodies.
        bool TryMesh(Part p, Item part, Transform node, ref float length, int layer)
        {
            GameObject model = null;
            GameObject clone = null;
            try
            {
                var objects = Singleton<ObjectsFactory>.Instance;
                if (objects == null)
                    return false;
                model = objects.CreateItem(part, false);
                if (!model)
                    return false;
                var filters = model.GetComponentsInChildren<MeshFilter>(false);
                MeshFilter f = null;
                float longest = 0;
                foreach (var test in filters)
                {
                    if (!test.sharedMesh || !test.GetComponent<MeshRenderer>())
                        continue;
                    float m = test.sharedMesh.bounds.size.sqrMagnitude;
                    if (m > longest)
                    {
                        f = test;
                        longest = m;
                    }
                }
                if (!f)
                    return false;
                var bounds = f.sharedMesh.bounds;
                var size = bounds.size;
                Vector3 axis = size.y >= size.x && size.y >= size.z ? Vector3.down : size.x > size.z ? Vector3.right : Vector3.forward;
                var dimension = Mathf.Max(size.x, size.y, size.z);
                if (dimension < 1e-5f)
                    return false;
                clone = new GameObject("N / visual");
                clone.layer = layer;
                clone.transform.SetParent(node, false);
                var rot = Quaternion.FromToRotation(p.kind == 1 ? -axis : axis, Vector3.forward);
                clone.transform.localScale = Vector3.one * (length / dimension);
                clone.transform.localRotation = rot;
                clone.transform.localPosition = Vector3.forward * (length * .5f) - rot * bounds.center * (length / dimension);
                clone.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh;
                clone.AddComponent<MeshRenderer>().sharedMaterials = f.GetComponent<MeshRenderer>().sharedMaterials;
                return true;
            }
            catch (Exception e) { if (clone) Object.Destroy(clone); Logger.LogDebug(e.Message); return false; }
            finally { if (model) { try { AssetPoolObject.ReturnToPool(model, true); } catch (Exception e) { Logger.LogDebug(e.Message); Object.Destroy(model); } } }
        }
    }
}
