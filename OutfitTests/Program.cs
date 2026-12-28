using UnityEngine;
using EFT;
using EFT.InventoryLogic;
using Nocturne;
int checks=0;
void Check(bool ok,string name){if(!ok)throw new Exception(name);checks++;}
string assets=Path.GetFullPath(args[0]);
string geo=Path.Combine(assets,"nocturne.geo");
var pixels=File.ReadAllBytes(Path.Combine(assets,"noc-albedo.tga"))[18..];
try{
    new Texture2D(4096,4096,TextureFormat.RGBA32,true,false).LoadRawTextureData(pixels);
    throw new Exception("expected short mip buffer");
}catch(UnityException e){Check(e.Message.Contains("not enough"),"legacy mip failure");}
Gallery.Load(geo);
Check(Gallery.Count==29 && Texture2D.uploads==17 && Debug.errors.Count==0,Gallery.Report);
var ramp=Gallery.Palette(0).textures["_DetailAlbedoMap"];
for(int lod=0;lod<4;lod++)
{
    var m=Gallery.Palette(lod);
    Check(m.textures["_DetailAlbedoMap"]==ramp && m.keywords.Contains("_DETAIL_MULX2") &&
        m.parameters["_UVSec"]==1f && m.parameters["_OcclusionStrength"]==.78f,"contact binding "+lod);
    Check(m.textures["_OcclusionMap"]==m.textures["_MetallicGlossMap"] &&
        m.textures["_OcclusionMap"].resolution==(4096>>lod) &&
        m.textures["_BumpMap"].resolution==m.mainTexture.resolution,"atlas pairing "+lod);
}
Console.WriteLine(Gallery.Report);
{
    var dummy=new GameObject("Detail");
    var actor=dummy.AddComponent<PlayerBody>();
    var model=Gallery.Add("jacket",dummy.transform,Vector3.zero,Quaternion.identity,Vector3.one,0);
    var testHelmet=Gallery.Add("helmet",dummy.transform,Vector3.zero,Quaternion.identity,Vector3.one,0);
    var part=model.GetComponent<MeshFilter>();
    var skinMaterial=model.GetComponent<MeshRenderer>();
    var visor=testHelmet.GetComponent<MeshRenderer>();
    var near=part.sharedMesh;
    var checkLOD=new GearDetail();
    var kit=new List<GameObject>{model,testHelmet};
    var historic=new Dictionary<int,Mesh>();
    void Distance(float metres,int level,GameObject attachment=null)
    {
        Plugin.distance2=metres*metres;
        Time.unscaledTime+=.12f;
        checkLOD.Update(null,kit,attachment);
        var mesh=part.sharedMesh;
        Check(mesh.uv2.Length==mesh.vertices.Length && mesh.uv2.All(p=>p.x>=0 && p.x<=1 && p.y==.5f),"contact "+metres);
        Check(mesh.uploaded && skinMaterial.sharedMaterial==Gallery.Palette(level),"distance/material "+metres);
        if(historic.TryGetValue(level,out var prior))Check(mesh==prior,"reused mesh");
        else { Check(!historic.ContainsValue(mesh),"distinct mesh"); historic.Add(level,mesh); }
        var glass=testHelmet.GetComponent<MeshFilter>().sharedMesh;
        Check(visor.sharedMaterials.Length==3 && visor.sharedMaterials[0]==Gallery.Palette(level),"visor material");
        Check(glass.subs.Count==3 && glass.subs.Values.Sum(x=>x.Count)==glass.triangles.Length,"visor partition");
        if(attachment)Check(attachment.GetComponent<MeshRenderer>().sharedMaterial==Gallery.Palette(level),"late optic");
    }
    Distance(0,0);Distance(24.99f,0);Distance(25,1);Distance(60,2);Distance(150,3);
    var lens=Gallery.Add("quad",dummy.transform,Vector3.zero,Quaternion.identity,Vector3.one,0);
    Distance(130,3,lens);Distance(129,2,lens);Distance(50,2,lens);Distance(49,1,lens);
    Distance(20,1,lens);Distance(19,0,lens);Distance(510,3,lens);Distance(1,0,lens);
    Check(part.sharedMesh==near && lens.GetComponent<MeshFilter>().sharedMesh==Gallery.Get("quad"),"full resolution restored");
    Distance(80,2);
    Plugin.scopeFactor=4;
    Distance(80,0);Distance(100,1);Distance(90,1);Distance(79,0);
    Plugin.scopeFactor=1;
    Distance(80,2);Distance(18,0);
    Plugin.ExtendedLod=true;
    Distance(29,0);Distance(30,1);Distance(78,2);Distance(180,3);
    Distance(156,3);Distance(155,2);Distance(66,2);Distance(65,1);Distance(24,1);Distance(23,0);
    Plugin.ExtendedLod=false;
    Check(GearDetail.Select(3,float.NaN)==0 && GearDetail.Select(2,float.PositiveInfinity)==0,"missing distance");
    var eyeRig=Child(dummy,"Head");
    var jointL=Child(eyeRig,"Eye.L").transform;
    var jointR=Child(eyeRig,"Eye.R").transform;
    visor.isVisible=true;
    var drive=new VisorDrive(testHelmet.transform,eyeRig.transform,actor);
    jointL.localRotation=Quaternion.AngleAxis(20,Vector3.up);
    Time.unscaledTime+=.1f;drive.Tick();
    Check(visor.offsets.Count==1 && visor.offsets[1].z>0,"independent left lens");
    jointR.localRotation=Quaternion.AngleAxis(35,Vector3.up);
    Time.unscaledTime+=.1f;drive.Tick();
    Check(visor.offsets[2].z<0 && visor.offsets[2].z>-.05f,"bounded right lens");
    Plugin.distance2=0;Time.unscaledTime=0;
}
foreach(string id in "helmet quad jacket chest rig pack waist hip sleeve pauldron cuff brace thigh tasset shin greave hard soft scuff impact boot glove proximal middle tip thumbbase thumbmid thumbtip plaincap".Split())
    Check(Gallery.Get(id).uploaded && Gallery.Get(id).bounds.size.magnitude>0,id);
GameObject Child(GameObject parent,string name,Vector3 pos=default){
    var g=new GameObject(name);
    g.transform.SetParent(parent.transform,false);g.transform.localPosition=pos;
    return g;
}
string[] Parts(GameObject g)=>g.Tree<MeshFilter>().Where(x=>x.gameObject.activeInHierarchy).Select(x=>x.sharedMesh.name.Substring(6)).ToArray();
var ordinary=new Item{StringTemplateId="5c0558060db834001b735271"};
var display=new GameObject("inspection",typeof(MeshRenderer));
var native=display.GetComponent<MeshRenderer>();
Plugin.Preview(ordinary,display);
Check(!native.forceRenderingOff && !display.GetComponent<Shell>(),"unmodified stock item");
var chest=new Item{StringTemplateId=Kit.Id(2)};
Plugin.Preview(chest,display);Plugin.Preview(chest,display);
Check(native.forceRenderingOff && Parts(display).SequenceEqual(["chest","hip","plaincap","pauldron"]),"N-02 composite");
Plugin.Preview(ordinary,display);
Check(!native.forceRenderingOff && Parts(display).Length==0,"stock pool reuse");
var socket=Child(display,"mod_nvg").AddComponent<MeshRenderer>();
var head=new CompoundItem{StringTemplateId=Kit.Id(1),Slots=[new Slot{ID="mod_nvg"}]};
Plugin.Preview(head,display);
Check(!socket.forceRenderingOff && Parts(display).SequenceEqual(["helmet"]),"empty socket");
head.Slots[0].ContainedItem=new Item{StringTemplateId=Kit.Thermal};
var shell=display.GetComponent<Shell>();
Time.unscaledTime+=2;shell.Step();
Check(socket.forceRenderingOff && Parts(display).SequenceEqual(["helmet","quad"]),"live Q4");
head.Slots[0].ContainedItem=ordinary;
Time.unscaledTime+=2;shell.Step();
Check(!socket.forceRenderingOff && Parts(display).SequenceEqual(["helmet"]),"third party optic left intact");
shell.Remove();
foreach(int id in new[]{3,4,5,10,21}){
    var item=new Item{StringTemplateId=Kit.Id(id)};
    Plugin.Preview(item,display);Check(Parts(display).Single()==Shell.Label(item.StringTemplateId),"preview "+id);shell.Remove();
}
// A donor in a different coordinate system with the pivot nowhere near its root.
var studio=new GameObject("overlook");
var camera=Child(studio,"camera",new(13,2,-7)).AddComponent<Camera>();
var screen=studio.AddComponent<EFT.UI.WeaponModding.WeaponPreview>();
screen.Rotator=Child(studio,"rotator",new(13,2,-5)).transform;
screen.WeaponPreviewCamera=camera;
display.transform.SetParent(screen.Rotator,false);
display.transform.localRotation=Quaternion.Euler(84,203,12);
display.transform.localScale=Vector3.one*1.25f;
display.transform.localPosition=new(.31f,-1.37f,.35f);
head.Slots[0].ContainedItem=new Item{StringTemplateId=Kit.Thermal};
var suit=new CompoundItem{StringTemplateId=Kit.Id(2)};
foreach(bool ortho in new[]{true,false})
foreach(var subject in new Item[]{head,suit,new Item{StringTemplateId=Kit.Id(3)},new Item{StringTemplateId=Kit.Id(4)}}){
    camera.orthographic=ortho;
    Time.unscaledTime+=2;
    Plugin.Preview(subject,display,screen);
    var target=subject.StringTemplateId==Kit.Id(4)?screen.Rotator.gameObject:display;
    var pieces=target.Tree<MeshFilter>().Where(m=>m.gameObject.activeSelf).ToArray();
    var main=pieces[0].transform;
    Check(Vector3.Dot(main.rotation*Vector3.forward,-Vector3.forward)>.90f,"preview faces camera");
    float x0=1,y0=1,x1=-1,y1=-1;
    foreach(var item in pieces){
        var b0=item.sharedMesh.bounds;
        foreach(float x in new[]{-.5f,.5f})foreach(float y in new[]{-.5f,.5f})foreach(float z in new[]{-.5f,.5f}){
            var v=item.transform.TransformPoint(b0.center+Vector3.Scale(b0.size,new(x,y,z)))-camera.transform.position;
            float xx=v.x*camera.projectionMatrix.m00/(ortho?1:v.z);
            float yy=v.y*camera.projectionMatrix.m11/(ortho?1:v.z);
            x0=Math.Min(x0,xx);y0=Math.Min(y0,yy);x1=Math.Max(x1,xx);y1=Math.Max(y1,yy);
        }
    }
    Check(x0>-.78f && y0>-.78f && x1<.78f && y1<.78f,"no clipping "+subject.StringTemplateId);
    Check(Math.Abs(x0+x1)<.25f && Math.Abs(y0+y1)<.28f && y1-y0>.74f,"full frame "+y0+" "+y1);
    if(subject==suit || subject==head){
        var slot=new Slot{ID=subject==head?"mod_nvg":"Groin"};
        var pin=Plugin.Mark(slot,(CompoundItem)subject,socket.transform);
        Check(pin.parent==main && Plugin.Mark(slot,(CompoundItem)subject,socket.transform)==pin,"locator anchored once");
        Check(Plugin.Mark(slot,new CompoundItem{StringTemplateId=ordinary.StringTemplateId},socket.transform)==socket.transform,"native locator intact");
    }
    if(subject==suit){
        var synthetic=Child(display,"Soft_armor_left",new(1,-1,.3f));
        var marker=Plugin.Mark(new Slot{ID="Soft_armor_left"},new CompoundItem{StringTemplateId=Kit.Id(2)},synthetic.transform);
        Check((marker.position-synthetic.transform.position).magnitude<.0001f,"align cached donor marker");
        Check(marker!=synthetic.transform && marker.parent==main,"copied armor context");
        Check(Plugin.Mark(new Slot{ID="Groin"},suit,socket.transform).localPosition.y<-.4f,"apron marker");
    }
    var prior=main.localRotation;
    screen.Rotator.localRotation=Quaternion.Euler(14,79,0);shell.Step();
    Check(prior==main.localRotation,"drag retained");
    screen.Rotator.localRotation=Quaternion.identity;
    shell.Remove();
    PackStand.End(screen);
    Check(!native.forceRenderingOff && socket.transform.localPosition.magnitude==0,"restore pooled item, attachment and pin");
}
var empty=new GameObject("folded donor");
empty.layer=11;empty.SetActive(false);
camera.cullingMask=1<<26;
screen.WeaponPreviewCamera=null;
var pack=new Item{StringTemplateId=Kit.Id(4)};
Plugin.Preview(pack,empty,screen);
var stand=screen.GetComponent<PackStand>();
Check(!stand.Visible,"wait for real camera");
screen.WeaponPreviewCamera=camera;
stand.Sync();
Check(stand.Visible && Parts(screen.Rotator.gameObject).SequenceEqual(["pack"]),"missing or inactive backpack renderer");
var turntable=screen.Rotator.gameObject.Tree<MeshFilter>().Single(m=>m.gameObject.activeSelf);
Check(turntable.gameObject.layer==26 && turntable.transform.parent==screen.Rotator,"camera-only layer on pivot");
for(int i=0;i<8;i++)stand.Sync();
Check(Parts(screen.Rotator.gameObject).Length==1,"one preview after repeated callbacks");
Plugin.Preview(ordinary,display,screen);
Check(!stand.Visible && Parts(screen.Rotator.gameObject).Length==0,"preview pool reused");
Check(PackStand.Bind(screen,pack,null) && stand.Visible,"view before prefab");
Plugin.Preview(pack,display,screen);
Check(stand.Visible && native.forceRenderingOff && Parts(screen.Rotator.gameObject).Length==1,"late donor");
PackStand.End(screen);
Check(!native.forceRenderingOff && !stand.Visible,"pack hidden and defaults restored");
var card=new GameObject("compact").AddComponent<EFT.UI.ItemSpecificationPanel>();
card._cameraImage=Child(card.gameObject,"viewport").AddComponent<EFT.UI.CameraImage>();
Plugin.Compact(card,pack);
var panel=card.GetComponent<PackPanel>();
panel.RefreshPanel();
var thumb=card.GetComponentsInChildren<UnityEngine.UI.Image>(true).Single();
Check(thumb.sprite && thumb.enabled && !thumb.raycastTarget,"N-04 fallback until render");
card._weaponPreview=screen;
screen._originalObject=empty;
screen._currentItem=pack;
panel.RefreshPanel();
Check(stand.Visible && thumb.enabled,"compact asynchronous callback without Position");
var loaded=screen.Rotator.gameObject.Tree<MeshRenderer>().Single(r=>r.gameObject.activeSelf && !r.forceRenderingOff && r.gameObject.layer==26);
loaded.isVisible=true;panel.RefreshPanel();
Check(!thumb.enabled,"actual model replaces thumbnail");
loaded.isVisible=false;panel.RefreshPanel();
Check(thumb.enabled,"culled model recovery");
Plugin.Compact(card,ordinary);PackStand.End(screen);
Check(!thumb.enabled && !stand.Visible,"no thumbnail or pack on stock item");
var filters=new GameObject("hints").AddComponent<EFT.UI.WeaponModding.ModdingScreenSlotView>();
Plugin.Filter(filters,new CompoundItem{StringTemplateId=ordinary.StringTemplateId});
Check(filters.clears==0,"ordinary helmet hints unchanged");
Plugin.Filter(filters,head);Check(filters.clears==1 && head.Slots[0].ContainedItem.StringTemplateId==Kit.Thermal,"N-01 only, keep Q4");
camera.cullingMask=-1;
screen.WeaponPreviewCamera=null;
Plugin.Preview(suit,display,screen);
screen.WeaponPreviewCamera=camera;
shell.Step();
Check(Vector3.Dot(display.Tree<MeshFilter>().First().transform.rotation*Vector3.forward,-Vector3.forward)>.9f,"camera arrives after positioning");
shell.Remove();
var root=new GameObject("BEAR");
var b=root.AddComponent<PlayerBody>();
var rig=b.SkeletonRootJoint=root.AddComponent<Skeleton>();
void Bone(string name,float x,float y,float z=0){
    var t=Child(root,"Base Human "+name,new(x,y,z)).transform;rig.Bones.Add(t.name,t);
}
Bone("Pelvis",0,1);Bone("Spine3",0,1.42f);Bone("Head",0,1.65f);
foreach(int sign in new[]{-1,1}){
    string s=sign<0?"L ":"R ";
    Bone(s+"UpperArm1",.18f*sign,1.52f);Bone(s+"Forearm1",.22f*sign,1.22f);Bone(s+"Palm",.28f*sign,.95f);
    Bone(s+"Thigh1",.1f*sign,.96f);Bone(s+"Calf",.11f*sign,.52f);Bone(s+"Foot",.13f*sign,.11f);Bone(s+"Toe0",.13f*sign,.05f,.15f);
}
var skin=b.BodySkins[EBodyModelPart.Feet]=Child(root,"Feet").AddComponent<Skin>();
var trousers=skin.gameObject.AddComponent<SkinnedMeshRenderer>();skin.renderers=[trousers];
b.BodyCustomization[EBodyModelPart.Feet]=Kit.Id(83);
b.BodyCustomization[EBodyModelPart.Body]=Kit.Id(82);
var shirtSkin=b.BodySkins[EBodyModelPart.Body]=Child(root,"stock torso").AddComponent<Skin>();
var shirt=shirtSkin.gameObject.AddComponent<SkinnedMeshRenderer>();shirtSkin.renderers=[shirt];
var skull=b.BodySkins[EBodyModelPart.Head]=Child(root,"head skin",new(0,1.65f,0)).AddComponent<Skin>();
var cranial=skull.gameObject.AddComponent<SkinnedMeshRenderer>();skull.renderers=[cranial];
cranial.sharedMesh=new Mesh{vertices=[new(0,.177f,0),new(-.093f,.083f,0),new(.093f,.083f,0),
    new(0,.055f,-.102f),new(0,.04f,.122f),new(0,-.17f,-.19f)]};
var hat=Child(root,"gear").AddComponent<MeshRenderer>();
Child(hat.gameObject,"mod_nvg",new(0,1.853f,.165f));
b.Equipment.slots[EquipmentSlot.Headwear]=new Slot{ContainedItem=head};
b.views[head]=new View{Model=hat.gameObject};
var armor=Child(root,"Armor").AddComponent<MeshRenderer>();
b.Equipment.slots[EquipmentSlot.ArmorVest]=new Slot{ContainedItem=chest};
b.views[chest]=new View{Model=armor.gameObject};
Plugin.FitBody(b);
var tailor=b.GetComponent<Tailor>();
tailor.Step();
var parts=Parts(root);
Transform Part(string key)=>root.Tree<MeshFilter>().Single(x=>x.gameObject.activeInHierarchy && x.sharedMesh==Gallery.Get(key)).transform;
Check(shirt.forceRenderingOff && !cranial.forceRenderingOff,"chosen top covers only this torso");
var helmet=Part("helmet");
Check(helmet.parent==rig.Bones["Base Human Head"] && Math.Abs(helmet.position.y-1.691f)<.001f,"helmet independent from high NV mount");
Check(helmet.TransformPoint(new(0,.128f,0)).y>1.827f && helmet.TransformPoint(new(0,-.103f,0)).y<1.575f,"chin and crown");
Check(helmet.TransformPoint(new(0,0,-.118f)).z<-.114f,"back of head clearance");
Check(Part("quad").parent==helmet,"Q4 follows custom shell");
var plate=Part("hip");
Check(plate.parent==rig.Bones["Base Human Pelvis"] && Math.Abs(plate.position.y-.982f)<.002f,"pelvis attachment");
Check(plate.TransformPoint(new(0,-.177f,0)).y<.8f,"groin panel below belt");
Check(Part("waist").position.y-plate.position.y<.03f,"waist registration");
var pad=Part("pauldron");
Check(pad.parent==rig.Bones["Base Human R UpperArm1"] && pad.localScale.x>1.08f,"deltoid scale");
var shoulder=pad.parent;var armAtRest=pad.position;
shoulder.localRotation=Quaternion.Euler(-85,0,0);
Check((pad.position-armAtRest).magnitude>.12f && Math.Abs(plate.position.y-.982f)<.002f,"raised gun rotates pad, belt stays put");
shoulder.localRotation=Quaternion.identity;
Check(trousers.forceRenderingOff && armor.forceRenderingOff,"worn, no colliders, no view or player bones");
foreach(var label in new[]{"thigh","shin","boot","brace","tasset","greave","sleeve","cuff"})
    Check(parts.Count(x=>x==label)==2,label);
foreach(var label in new[]{"jacket","chest","hip","pauldron","plaincap","waist"})
    Check(parts.Count(x=>x==label)==1,label);
Time.unscaledTime+=2;tailor.Step();
Check(Parts(root).Length==parts.Length,"repeated refresh");
// An NPC with an undersized capsule, a bent arm and a newly assigned jacket.
b.PlayerBones=root.AddComponent<Bones>();
var c=Child(root,"tiny capsule").AddComponent<CapsuleCollider>();c.height=.18f;c.radius=.035f;
var capsule=c.gameObject.AddComponent<Part>();capsule.BodyPartColliderType="RightUpperArm";capsule.Collider=c;
b.PlayerBones.BodyPartColliders=[capsule];
var oldPlate=plate;
var npcSkin=b.BodySkins[EBodyModelPart.Body]=Child(root,"other torso").AddComponent<Skin>();
var npc=npcSkin.gameObject.AddComponent<MeshRenderer>();npcSkin.renderers=[npc];
rig.Bones["Base Human R Forearm1"].localPosition=new(.2f,1.425f,.271f);
Plugin.FitBody(b);tailor.Step();
Check(!shirt.forceRenderingOff && npc.forceRenderingOff && !oldPlate.gameObject,"pooled torso refreshed");
Check(Part("pauldron").parent==shoulder && Part("pauldron").position.z>.095f,"render joint wins over short hit capsule");
Check(Part("hip").position==plate.position,"belt location independent of arm pose");
Check(Parts(root).Length==parts.Length,"one set after skin rebind");
b.BodyCustomization.Clear();Time.unscaledTime+=2;tailor.Step();
Check(!npc.forceRenderingOff && !trousers.forceRenderingOff && !Parts(root).Contains("boot"),"stock clothing restored");
Plugin.Confirmed=b;Plugin.FitBody(b);Time.unscaledTime+=2;tailor.Step();
Check(npc.forceRenderingOff && trousers.forceRenderingOff && Parts(root).Contains("jacket") && Parts(root).Contains("boot"),"confirmed squad overrides pooled defaults");
Check(Part("hip").parent==plate.parent || Part("hip").position==plate.position,"squad armor uses pelvis fit");
Plugin.Confirmed=null;Time.unscaledTime+=2;tailor.Step();
Check(!npc.forceRenderingOff && !trousers.forceRenderingOff && !Parts(root).Contains("jacket"),"release squad body on reuse");
b.PointOfView=new PlayerBody.ViewPoint{Value=EPointOfView.FirstPerson};
armor.GetComponent<Shell>().Step();hat.GetComponent<Shell>().Step();
Check(!armor.forceRenderingOff && Parts(root).Length==0,"no third-person shell in camera");
Check(Debug.errors.Count==0,string.Join(", ",Debug.errors));
Gallery.Clear();
Check(!ramp,"contact ramp released");
var tmp=Directory.CreateTempSubdirectory("noc-models-").FullName;
try{
    File.Copy(geo,Path.Combine(tmp,"nocturne.geo"));
    Gallery.Load(Path.Combine(tmp,"nocturne.geo"));
    Check(Gallery.Count==29 && Gallery.Get("chest") && Debug.errors.Count==3,"missing maps retain custom meshes");
}finally{Gallery.Clear();Directory.Delete(tmp,true);}
Console.WriteLine($"{checks} outfit checks passed. Actual NOCTURNE geometry and textures, simulated Unity and EFT objects.");
