"""Numerical binding tests on mock skeletons. Executes Client/Articulation.cs against a tiny transform harness.
The harness checks axes and bone assignments. It does not model Unity's renderer, animation clips or EFT assets.
"""
from pathlib import Path
import tempfile,subprocess
root=Path(__file__).resolve().parents[1]
src=r'''
using System;
using System.Collections.Generic;
using EFT;
using UnityEngine;
using Vec=System.Numerics.Vector3;
using Quat=System.Numerics.Quaternion;
namespace UnityEngine {
 public class Object {public static implicit operator bool(Object x)=>x is not null;}
 public record struct Vector3(float x,float y,float z) {
  public Vec v=>new(x,y,z);
  public static Vector3 From(Vec v)=>new(v.X,v.Y,v.Z);
  public static Vector3 right=>From(Vec.UnitX);
  public static Vector3 up=>From(Vec.UnitY);
  public static Vector3 forward=>From(Vec.UnitZ);
  public static Vector3 zero=>default;
  public float magnitude=>v.Length();
  public float sqrMagnitude=>v.LengthSquared();
  public Vector3 normalized=>magnitude<.000001f?zero:From(Vec.Normalize(v));
  public static Vector3 Cross(Vector3 a,Vector3 b)=>From(Vec.Cross(a.v,b.v));
  public static Vector3 ProjectOnPlane(Vector3 a,Vector3 b)=>From(a.v-Vec.Dot(a.v,b.normalized.v)*b.normalized.v);
  public static Vector3 operator*(Vector3 a,float f)=>From(a.v*f);
  public static Vector3 operator+(Vector3 a,Vector3 b)=>From(a.v+b.v);
  public static Vector3 operator-(Vector3 a,Vector3 b)=>From(a.v-b.v);
 }
 public record struct Quaternion(Quat q) {
  public static Quaternion identity=>new(Quat.Identity);
  public static Quaternion AngleAxis(float d,Vector3 axis)=>new(Quat.CreateFromAxisAngle(axis.normalized.v,d*MathF.PI/180f));
  public static Quaternion Inverse(Quaternion a)=>new(Quat.Inverse(a.q));
  public static Quaternion operator*(Quaternion a,Quaternion b)=>new(a.q*b.q);
  public static Vector3 operator*(Quaternion a,Vector3 b)=>Vector3.From(Vec.Transform(b.v,a.q));
  public static Quaternion LookRotation(Vector3 f,Vector3 u) {
   f=f.normalized;
   var r=Vector3.Cross(u,f).normalized;u=Vector3.Cross(f,r);
   if(u.magnitude<.99f)throw new Exception("degenerate frame");
   return new(Quat.CreateFromRotationMatrix(new System.Numerics.Matrix4x4(r.x,r.y,r.z,0,u.x,u.y,u.z,0,f.x,f.y,f.z,0,0,0,0,1)));
  }
 }
 public record struct Matrix4x4(Quaternion rot,Vector3 scale) {
  public static Matrix4x4 TRS(Vector3 v,Quaternion r,Vector3 s)=>new(r,s);
 }
 public static class Mathf {
  public static float Clamp(float f,float a,float b)=>Math.Clamp(f,a,b);
  public static float Abs(float x)=>Math.Abs(x);
 }
 public class GameObject:Object {
  public int layer=17;public Transform transform;
  public T GetComponent<T>() where T:new()=>new T();
 }
 public class Transform:Object {
  public Transform parent;public Vector3 position;
  public Quaternion rotation=Quaternion.identity;
  public Vector3 up=>rotation*Vector3.up;
  public Vector3 forward=>rotation*Vector3.forward;
  public GameObject gameObject=new();
  public string name;
  public T[] GetComponentsInChildren<T>(bool active)=>Array.Empty<T>();
  public void SetPositionAndRotation(Vector3 v,Quaternion q){position=v;rotation=q;}
  public Vector3 InverseTransformPoint(Vector3 v)=>Quaternion.Inverse(rotation)*(v-position);
 }
 public class Renderer:Object {public string name="original";public bool enabled=true;public GameObject gameObject=new();}
 public class SkinnedMeshRenderer:Renderer {public Transform[] bones=Array.Empty<Transform>();}
 public class MeshRenderer:Renderer {public Rendering.ShadowCastingMode shadowCastingMode;}
 namespace Rendering {public enum ShadowCastingMode {Off}}
}
namespace EFT {
 public enum EBodyModelPart {Body,Hands,Feet}
 public class Skin:UnityEngine.Object {public Renderer[] GetRenderers()=>new[]{new SkinnedMeshRenderer()};}
 public class Rig:UnityEngine.Object {public Transform transform=new();public GameObject gameObject=new();public Dictionary<string,Transform> Bones=new();}
 public class Bones:UnityEngine.Object {public Transform[] Forearms;public Transform LeftPalm,RightPalm;}
 public class PlayerBody {
  public Transform transform=new();
  public GameObject gameObject=new();
  public Transform MeshTransform;
  public Rig SkeletonHands=new(),SkeletonRootJoint=new();
  public Bones PlayerBones=new();
  public Dictionary<EBodyModelPart,Skin> BodySkins=new(){[EBodyModelPart.Hands]=new(),[EBodyModelPart.Body]=new(),[EBodyModelPart.Feet]=new()};
 }
}
namespace Nocturne {
 static class Gallery {
  public static Transform[] bones;
  public static Matrix4x4[] poses;
  public static int missing;
  public static GameObject Hand(Transform palm,Transform[] joints,Matrix4x4[] bind,int layer,bool first,int mask){
   if(layer!=17)throw new Exception("hand layer");
   bones=joints;poses=bind;missing=mask;
   return new GameObject{transform=new Transform{name="glove",parent=palm}};
  }
  public static GameObject Add(string id,Transform parent,Vector3 v,Quaternion q,Vector3 scale,int layer){
   if(layer!=17)throw new Exception("layer");
   return new GameObject{transform=new Transform{name=id,parent=parent,position=v,rotation=q}};
  }
 }
 public sealed partial class Tailor {
  PlayerBody body=new();
  bool incomplete;
  List<string> parts=new();
  void Add(GameObject go)=>parts.Add(go.transform.name);
  static int checks;
  static void Assert(bool ok,string detail){checks++;if(!ok)throw new Exception(detail);}
  void Run(bool left,bool first,int mode,int offset,bool tip,bool partial,int rot) {
   int sign=left?-1:1;
   string side="Human"+(left?"L":"R");
   var rig=first?body.SkeletonHands:body.SkeletonRootJoint;
   Quaternion q=Quaternion.AngleAxis(rot,new Vector3(1,2,-1));
   Vector3 origin=new(.5f,.2f,-1.7f);
   Transform Bone(string name,Vector3 p){
    var t=new Transform{name=side+name,position=origin+q*p,rotation=q};
    rig.Bones.Add(t.name,t);return t;
   }
   var palm=Bone("Palm",Vector3.zero);
   var elbow=Bone("Forearm1",new(0,.29f,0));palm.parent=elbow;
   for(int f=0;f<5;f++){
    for(int j=0;j<(tip?4:3);j++){
     if(partial && f==3 && j==1)continue;
     var t=Bone(JointNames.Fingers[f]+(j+offset),new((f-2.5f)*sign*.0226f,-.087f-.026f*j,-.002f*j*j)); t.parent=palm;
    }
   }
   var map=new JointMap(body,first?EBodyModelPart.Hands:EBodyModelPart.Body);
   AttachHand(map,left,first,mode);
   Assert(parts.Contains("glove")==((mode&1)!=0),"hand");
   Assert(parts.Contains("brace")==((mode&4)!=0&&first),"bracer");
   Assert(parts.Contains("cuff")==((mode&1)!=0&&first),"sleeve");
   Assert(incomplete==(partial&&(mode&1)!=0),"missing digit detection");
   if((mode&1)!=0){
    Assert(Gallery.missing==(partial?8:0),"partial finger mask");
    Assert(Gallery.bones.Length==16 && Gallery.bones[0]==palm,"bone count");
    Assert((Gallery.poses[0].rot*Vector3.forward-Vector3.forward).magnitude<.001f,"left/right dorsal side");
    for(int i=1;i<16;++i){
     int f=(i-1)/3,j=(i-1)%3;
     var t=Gallery.bones[i];
     Assert(partial && f==3 ? t==palm : t.name==side+JointNames.Fingers[f]+(j+offset),"joint order "+i);
     var bind=Gallery.poses[i];Assert(bind.scale.y>.6f&&bind.scale.y<1.46f,"length");
     if((!partial||f!=3)&&j<2) {
      var direction=(t.position-Gallery.bones[i+1].position).normalized;
      Assert((t.rotation*bind.rot*Vector3.up-direction).magnitude<.001f,"segment axis");
     }
    }
   }
   if(first){
    var mount=arms[0];var visible=mount.shell??mount.sleeve;
    Assert((visible.position-(origin+q*Vector3.up*(.29f*.497f))).magnitude<.001f,"brace centre");
    Assert((visible.forward-q*Vector3.forward).magnitude<.001f,"brace dorsal");
    palm.position+=q*Vector3.forward*.09f;
    mount.Place();
    Assert((visible.up-(elbow.position-palm.position).normalized).magnitude<.001f,"moving wrist");
   }
   else {
    Bone("Foot",Vector3.zero);Bone("Toe0",new(0,-.045f,.148f));Bone("Calf",new(0,.4f,0));
    Boot(new JointMap(body,EBodyModelPart.Feet),left,q);
    Assert(parts.Contains("boot"),"ankle");
   }
  }
  public static void Main(){
   int cases=0;
   foreach(bool left in new[]{true,false})
   foreach(bool first in new[]{true,false})
   foreach(int mode in first?new[]{1,4,5}:new[]{1})
   foreach(bool tip in new[]{true,false})
   foreach(int offset in tip?new[]{1}:new[]{0,1})
   foreach(bool partial in new[]{true,false})
   foreach(int rot in new[]{0,65,112,180,270}){
    new Tailor().Run(left,first,mode,offset,tip,partial,rot);cases++;
   }
   Console.WriteLine($"{checks} joint checks in {cases} synthetic skeleton scenarios. Includes left/right, both cameras, moving wrist, partial skeletons and ankle binding.");
  }
 }
}
'''
with tempfile.TemporaryDirectory() as work:
    d=Path(work)
    (d/'Hands.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType></PropertyGroup></Project>')
    (d/'Program.cs').write_text(src,encoding="utf-8")
    for f in ('Articulation.cs','JointNames.cs','JointMap.cs','Boot.cs'):
        (d/f).write_bytes((root/'Client'/f).read_bytes())
    subprocess.run(['dotnet','run','--project',str(d/'Hands.csproj'),'-c','Release'],check=True,cwd=d)
