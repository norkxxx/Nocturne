"""Numerical smoke test. Compiles the real selection, orientation and scale code with synthetic colliders.
Requires .NET 10 SDK. No dependencies on game binaries. Does not emulate animation, posing or Unity rendering.
"""
from pathlib import Path
import tempfile,subprocess
root=Path(__file__).resolve().parents[1]
c=(root/'Client/Fit.cs').read_text(encoding="utf-8")
part=c[c.index('        internal static int Limb('):c.rindex('}')] # exclude namespace
model=r"""
using System;
record struct Vector3(float x, float y, float z)
{
    internal static Vector3 right=new(1,0,0), up=new(0,1,0), forward=new(0,0,1);
    internal float magnitude=>MathF.Sqrt(sqrMagnitude);
    internal Vector3 normalized=>this*(1/magnitude);
    internal float sqrMagnitude => Dot(this,this);
    internal static float Dot(Vector3 a,Vector3 b) => a.x*b.x+a.y*b.y+a.z*b.z;
    internal static Vector3 ProjectOnPlane(Vector3 a,Vector3 b) => a-b*Dot(a,b);
    public static Vector3 operator*(Vector3 a,float k)=>new(a.x*k,a.y*k,a.z*k);
    public static Vector3 operator-(Vector3 a)=>a*(-1);
    public static Vector3 operator+(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
    public static Vector3 operator-(Vector3 a,Vector3 b)=>a+(-b);
}
record struct Quaternion(Vector3 Face,Vector3 Up)
{
    internal static Quaternion LookRotation(Vector3 f, Vector3 u)=>new(f*(1/MathF.Sqrt(f.sqrMagnitude)),u);
    internal static Quaternion FromToRotation(Vector3 a,Vector3 b)=>throw new Exception("degenerate face");
    public static Vector3 operator*(Quaternion q, Vector3 v)=>v; // Identity body frame
}
static class Mathf
{
    internal const float Deg2Rad=MathF.PI/180;
    internal static float Sin(float v)=>MathF.Sin(v);
    internal static float Cos(float v)=>MathF.Cos(v);
    internal static float Clamp(float v,float a,float b)=>Math.Clamp(v,a,b);
    internal static float Max(float a,float b)=>MathF.Max(a,b);
}
record Transform(Vector3 position)
{
    public static implicit operator bool(Transform t)=>t!=null;
    internal Vector3 TransformPoint(Vector3 v)=>v+position;
    internal Vector3 InverseTransformPoint(Vector3 v)=>v-position;
    internal Vector3 TransformVector(Vector3 v)=>v;
    internal Vector3 InverseTransformDirection(Vector3 v)=>v;
}
record CapsuleCollider(int direction, float radius, float height, Transform transform)
{
    internal Vector3 center=new();
    public static bool operator!(CapsuleCollider v)=>v==null;
}
record Bone(string BodyPartColliderType,object Collider) {public static bool operator!(Bone b)=>b==null;}
record Bones(Bone[] BodyPartColliders);
record PlayerBody(Bones PlayerBones);
record GameObject(string key,Quaternion rotation,Vector3 scale);
static class Gallery
{
    internal static GameObject Add(string key,Transform parent,Vector3 pos,Quaternion rot,Vector3 scale,int layer)
       =>new(key,rot,scale);
}
record Pose(Vector3 Center,Quaternion Rotation=default,Quaternion HipRotation=default);
class JointMap {internal Transform Get(string key)=>null;}
static class Fit
{
    internal static GameObject FromCapsule(int zone,CapsuleCollider c,Vector3 joint,Quaternion rotation,bool gear,int layer){
        string key=(Left(zone)?"Left":"Right")+(zone<8?"UpperArm":zone<10?"Forearm":zone<12?"Thigh":"Calf");
        var actor=new PlayerBody(new Bones(new[]{new Bone(key,c)}));
        return Piece(actor,new JointMap(),new Pose(joint,rotation,rotation),zone,gear,layer);
    }
"""
tests=r"""
class Program
{
    static int checks;
    static void Check(bool valid,string label)
    {
        if(!valid)throw new Exception(label);
        checks++;
    }
    static void Main()
    {
        string[] names={"UpperArm","Forearm","Thigh","Calf"};
        string[] guard={"pauldron","brace","tasset","greave"};
        string[] cloth={"sleeve","cuff","thigh","shin"};
        int[] zones={5,8,10,12};
        float[] radii={.066f,.053f,.089f,.063f};
        float[] heights={.32f,.29f,.44f,.41f};
        var axes=new[]{Vector3.right,Vector3.up,Vector3.forward};
        for(int side=0;side<2;side++)
        for(int i=0;i<4;i++)
        {
            string hand=side==0?"Left":"Right";
            int zone=Fit.Limb(hand+names[i]);
            Check(zone==zones[i]+side,"wrong bone "+hand+names[i]);
            for(int d=0;d<3;d++)
            foreach(float sign in new[]{-1f,1f})
            foreach(bool gear in new[]{false,true})
            {
                var joint=axes[d]*sign;
                var c=new CapsuleCollider(d,radii[i],heights[i],new(new()));
                var part=Fit.FromCapsule(zone,c,joint,default,gear,7);
                Check(part.key==(gear?(side==0 && i==0?"plaincap":guard[i]):cloth[i]),"wrong mesh");
                Check(part.rotation.Up==joint,"upside down");
                Check(Math.Abs(Vector3.Dot(joint,part.rotation.Face))<.0001f,"non-orthogonal");
                float width=i==0?(gear?1.115f:1.04f):(gear?1.035f:1f);
                Check(part.scale==new Vector3(side==0?-width:width,i==0&&gear?1.035f:1,width),"metric scaling");
                if(d==1)Check(side==0?part.rotation.Face.x<0:part.rotation.Face.x>0,"side");
            }
            if(i%2==1)
            {
                // Both wrist and foot can be higher than the elbow or knee. The torso is above.
                var child=new CapsuleCollider(1,radii[i],heights[i],new(new(0,.15f,0)));
                var parent=new CapsuleCollider(2,radii[i-1],heights[i-1],new(new(0,0,-.18f)));
                var wrong=new CapsuleCollider(2,radii[i-1],heights[i-1],new(new(0,.6f,-.2f)));
                var body=new PlayerBody(new Bones(new[]{new Bone((side==0?"Right":"Left")+names[i-1],wrong),new Bone(hand+names[i-1],parent)}));
                var end=Fit.Proximal(body,zone,child,Vector3.up);
                Check(end.z>-.18f && end.y==0,"bad proximal joint");
                var part=Fit.FromCapsule(zone,child,end,default,true,7);
                Check(part.rotation.Up==-Vector3.up,"bent limb flipped");
            }
        }
        Check(Fit.Limb("Head")==-1,"unrelated colliders");
        Check(Fit.FromCapsule(5,null,default,default,true,0)==null,"null capsule");
        Check(Fit.FromCapsule(5,new CapsuleCollider(1,0,.4f,null),default,default,true,0)==null,"invalid capsule");
        for (int mask=0;mask<16;mask++)
        {
            bool first=(mask&8)!=0,top=(mask&1)!=0,lower=(mask&2)!=0,armor=(mask&4)!=0;
            int worn=Nocturne.JointNames.Outfit(first,top,lower,armor);
            Check(((worn&1)!=0)==top,"glove follows top");
            Check(((worn&2)!=0)==(!first && lower),"boots hidden in first person");
            Check(((worn&4)!=0)==(first && armor),"independent first-person arm guards");
        }
        foreach(string side in new[]{"L","R"})
        {
            string key=side.ToLowerInvariant();
            string full=side=="L"?"Left":"Right";
            foreach (var tag in new[]{("Palm","palm"),("Forearm1","elbow"),("Calf","calf"),("Toe0","toe"),("Foot","foot")})
                Check(Nocturne.JointNames.Key("Human"+side+tag.Item1)==key+tag.Item2,tag.Item1);
            for (int f=0;f<5;f++)
            for (int j=1;j<=3;j++)
            {
                string digit=Nocturne.JointNames.Fingers[f], expected=key+digit+j;
                string[] aliases={"Human"+side+digit+j,"root/Human"+side+"Palm_"+digit+"_"+j,
                    "Rig:mixamorig"+full+"Hand"+digit+j,
                    "Bip01 "+side+" Finger"+f+(j==1?"":(j-1).ToString()),
                    side+(digit=="little"?"Pinky":digit)+"Finger"+j};
                foreach (string alias in aliases) Check(Nocturne.JointNames.Key(alias)==expected,alias+" != "+expected);
            }
        }
        foreach (var bad in new [] {null,"","Weapon","HumanLHandgun","HumanRForearmTwist2","l_middle9","Finger00","RightEye"})
            Check(Nocturne.JointNames.Key(bad)=="","unexpected joint "+bad);
        Check(Nocturne.JointNames.FirstJoint(true,false)==0,"zero-based");
        Check(Nocturne.JointNames.FirstJoint(false,true)==1,"one-based");
        Check(Nocturne.JointNames.FirstJoint(true,true)==1,"ignore metacarpal");
        Console.WriteLine(checks+" numerical fit checks passed. Synthetic capsules and identity player frame, no Unity runtime.");
    }
}
"""
with tempfile.TemporaryDirectory() as work:
    d=Path(work)
    (d/'Fit.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType></PropertyGroup></Project>')
    (d/"JointNames.cs").write_bytes((root/"Client/JointNames.cs").read_bytes())
    (d/'Program.cs').write_text(model+part+tests,encoding="utf-8")
    subprocess.run(['dotnet','run','--project',str(d/'Fit.csproj'),'-c','Release'],check=True,cwd=d)
