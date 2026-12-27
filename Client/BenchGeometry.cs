using System;
using System.Collections.Generic;
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;
namespace Nocturne
{
    // Geometry is shared by the software viewport, game adapters, icon and offline tests.
    public sealed class Solid
    {
        public readonly List<V> v=new List<V>();
        public readonly List<int> ix=new List<int>(),color=new List<int>();
        public float L;
        public const int Dark=0x32383e,Steel=0x667078,Edge=0xa2adb1,Brass=0xf5ae46,Matte=0x4b5357,Wood=0x935736;
        public void Face(int a,int b,int c,int tint){ix.Add(a);ix.Add(b);ix.Add(c);color.Add(tint);}
        public void Tube(float z,float end,float radius,int tint,int n=14,float y=0,float x=0,float tip=0){
            int k=v.Count;
            for(int i=0;i<n;i++){
                double a=i*(Math.PI*2/n);var d=new V((float)Math.Sin(a),(float)Math.Cos(a),0);
                v.Add(new V(x,y,z)+d*radius);v.Add(new V(x,y,end)+d*(tip>0?tip:radius));
            }
            for(int i=0;i<n;i++){
                int a=k+2*i,b=k+2*((i+1)%n);
                Face(a,a+1,b,tint);Face(b,a+1,b+1,tint);
                if(i>0&&i<n-1){Face(k,a,b,tint);Face(k+1,b+1,a+1,tint);}
            }
        }
        // Chamfered prism in the local forward direction.
        public void Box(float z,float end,float w,float h,float y,int tint,float slope=0,float x=0){
            int n=v.Count;
            float a=w*.5f,b=h*.5f,c=Math.Min(a,b)*.28f;
            for(int i=0;i<8;i++){
                float xx=i==0||i==3||i==4||i==7?a-c:a;
                float yy=i==0||i==3||i==4||i==7?b:b-c;
                var p=new V(x+(i<4?xx:-xx),y+(i<2||i>5?yy:-yy),z);
                v.Add(p);v.Add(new V(p.X,p.Y+slope,end));
            }
            for(int i=0;i<8;i++){
                int a0=n+i*2,b0=n+(i+1)%8*2;
                Face(a0,a0+1,b0,tint);Face(b0,a0+1,b0+1,tint);
                if(i>0&&i<7){Face(n,a0,b0,tint);Face(n+1,b0+1,a0+1,tint);}
            }
        }
        public static Solid Body(float l,bool proxy,bool drum=false){
            var b=new Solid{L=l};
            if(proxy){
                b.Box(-.15f,l*.42f,.057f,.10f,-.015f,Matte);
                b.Box(-.125f,l*.54f,.056f,.048f,.025f,Steel);
                b.Box(-.11f,l*.56f,.052f,.015f,.051f,Dark);
                for(float a=-.1f;a<l*.55f;a+=.017f)b.Box(a,a+.01f,.054f,.009f,.061f,Steel);
                for(int h=-1;h<=1;h+=2){
                    for(int i=0;i<5;i++)b.Box(-.10f+i*.054f,-.089f+i*.054f,.006f,.012f,-.026f,Edge,0,.03f*h);
                    b.Box(-.07f,.07f,.012f,.02f,.017f,Dark,0,h*.029f);
                    b.Box(-.058f,.024f,.013f,.009f,.019f,Steel,0,h*.03f);
                }
                b.Box(-.31f,-.142f,.034f,.038f,-.01f,Steel);
                b.Box(-.356f,-.202f,.05f,.06f,-.025f,Matte,.017f);
                b.Box(-.37f,-.34f,.05f,.118f,-.044f,Dark);
                b.Box(-.18f,-.115f,.04f,.05f,-.137f,Dark,.087f);
                b.Box(-.126f,-.018f,.012f,.012f,-.104f,Steel);
                b.Box(-.027f,-.015f,.012f,.048f,-.083f,Steel);
                b.Box(.009f,.091f,.042f,.132f,-.111f,Dark,-.01f);
                for(int j=0;j<4;j++)b.Box(.018f+j*.018f,.025f+j*.018f,.044f,.105f,-.116f,Matte);
            }else{
                b.Tube(0,l,.011f,Steel);
                b.Box(.001f,l*.56f,.065f,.069f,0,Dark);
                b.Tube(l*.46f,l*.845f,.033f,Matte,16);
                for(int j=0;j<10;j++)b.Tube(l*(.52f+.03f*j),l*(.54f+.03f*j),.035f,Steel,16);
                if(drum){b.Tube(l*.665f,l*.75f,.068f,Dark,24);b.Tube(l*.675f,l*.687f,.069f,Brass,24);b.Tube(l*.73f,l*.742f,.069f,Steel,24);}
                b.Tube(.841f*l,.962f*l,.043f,Dark,24);
                for(float f=.851f;f<.955f;f+=.077f)b.Tube(f*l,(f+.018f)*l,.044f,Brass,24);
                b.Tube(.963f*l,l,.016f,Steel);
            }
            return b;
        }
        public static Solid Make(int kind,float l,int cap,bool wood){
            var m=new Solid{L=l};float r=kind==7?.024f:.012f;
            m.Tube(-.004f,.02f,.016f,Steel);
            m.Tube(.006f,.012f,.0166f,Brass);
            m.Tube(0,l,.0065f,Dark,8);
            switch(kind){
            case 0:case 7:case 8:
                m.Tube(.01f,.97f*l,r,Steel,16,0,0,r*.81f);
                m.Tube(.02f,.26f*l,r*1.17f,Dark,16);
                m.Tube(l*.77f,l,r*1.07f,Matte,16);
                for(int j=0;j<4;j++)m.Tube((.8f+.05f*j)*l,(.82f+.05f*j)*l,r*1.12f,Steel,16);
                m.Tube(l-.001f,l+.0001f,r*.74f,0x151719);
                if(kind==7){
                    m.Box(0,l*.57f,.039f,.05f,-.01f,Dark);
                    m.Box(.015f,.065f,.03f,.055f,-.036f,Matte,.009f);
                    m.Box(.03f,.137f,.016f,.01f,.027f,Steel);
                    for(int j=0;j<5;j++)m.Tube((.29f+j*.052f)*l,(.314f+j*.052f)*l,r*1.26f,Matte);
                }
                break;
            case 1:
                int col=wood?Wood:Matte;
                m.Box(0,l*.96f,.034f,.036f,0,col);
                m.Box(l*.05f,l*.26f,.034f,.041f,-.011f,col,-.068f);
                m.Box(l*.22f,l*.95f,.023f,.019f,-.082f,col,.01f);
                m.Box(l*.65f,l*.975f,.047f,.045f,-.034f,col,.002f);
                m.Box(l*.9f,l,.048f,.119f,-.035f,Dark);
                m.Box(l*.32f,l*.88f,.043f,.018f,.018f,wood?0xbb7749:Steel);
                break;
            case 2:case 3:
                m.Box(0,l,.033f,.046f,0,Dark);
                for(int j=1;j<8;j++)m.Box(l*j/9,l*(j+.45f)/9,.036f,.048f,0,Matte);
                m.Box(l*.91f,l,.041f,.055f,0,Steel);
                break;
            case 5:
                m.Box(0,l*.48f,.033f,.066f,0,Steel);
                if(cap>=60){
                    m.Tube(l*.25f,l,.064f,Dark,24);
                    m.Tube(.92f*l,l,.066f,Steel,24);
                    m.Tube(.994f*l,l+.003f,.051f,Matte,24);
                    m.Tube(l,l+.005f,.016f,Dark);
                }else{
                    m.Box(l*.40f,l,.037f,.068f,0,Matte,.019f);
                    for(int i=0;i<5;i++)m.Box(l*.4f,l*.94f,.039f,.006f,-.025f+i*.012f,Dark,.017f);
                    m.Box(l*.94f,l,.044f,.074f,.019f,Dark);
                }
                break;
            case 9:
                m.Box(0,.66f*l,.037f,.03f,.013f,Dark);
                m.Tube(0,.86f*l,.019f,Matte,16,.036f);
                m.Tube(.66f*l,l,.021f,Dark,18,.036f,0,.029f);
                m.Tube(l,l+.001f,.022f,0x51858d,16,.036f);
                break;
            default:
                m.Box(0,l,.046f,.041f,0,Matte);
                for(int j=0;j<6;j++)m.Box(l*(.05f+.15f*j),l*(.12f+.15f*j),.048f,.024f,0,Dark);
                break;
            }
            return m;
        }
        public bool Hit(V from,V dir,out V point){
            float near=float.PositiveInfinity;point=default;
            for(int i=0;i<ix.Count;i+=3){
                V a=v[ix[i]],e=v[ix[i+1]]-a,f=v[ix[i+2]]-a,p=V.Cross(dir,f);
                float d=V.Dot(e,p);if(Math.Abs(d)<1e-10f)continue;
                V disp=from-a;float u=V.Dot(disp,p)/d;if(u< -1e-5f||u>1.00001f)continue;
                V q=V.Cross(disp,e);float w=V.Dot(dir,q)/d;
                if(w< -1e-5f||u+w>1.00001f)continue;
                float dist=V.Dot(f,q)/d;
                if(dist>=0&&dist<near)near=dist;
            }
            if(float.IsInfinity(near))return false;
            point=from+dir*near;return true;
        }
    }
    public sealed class Piece
    {
        public Solid shape;
        public V point;
        public Q turn=Q.Identity;
        public V At(V v)=>point+V.Transform(v,turn);
        public V Local(V v)=>V.Transform(v-point,Q.Inverse(turn));
        public V Direction=>V.Transform(V.UnitZ,turn);
        public V Tip=>point+Direction*shape.L;
    }
    public sealed class Rig
    {
        public const float Rad=(float)Math.PI/180;
        public readonly List<Piece> nodes=new List<Piece>(); // receiver 0 then attachment index + 1
        public Piece body;
        public int fault=-1;
        public bool Build(Rack plan, float length, Func<Part,Solid> mesh){
            nodes.Clear();fault=-1;
            if(!plan.Valid())return false;
            body=new Piece{shape=Solid.Body(length,true)};
            nodes.Add(new Piece{shape=Solid.Body(length,false,plan.CountOf(7)>0)});
            for(int i=0;i<plan.parts.Count;i++){
                var p=plan.parts[i];var host=nodes[p.parent+1];var s=mesh(p);
                var around=Q.CreateFromAxisAngle(V.UnitZ,p.roll*Rad);
                V normal=V.Transform(V.UnitY,around);
                float t=Math.Max(.0003f,Math.Min(host.shape.L-.0003f,p.slide*host.shape.L));
                if(s==null||!host.shape.Hit(normal*.6f+V.UnitZ*t,-normal,out var mount)){fault=i;return false;}
                Q basis=p.kind==1?Q.CreateFromAxisAngle(V.UnitY,(float)Math.PI):
                    (p.kind==2||p.kind==3||p.kind==5)?around*Q.CreateFromAxisAngle(V.UnitX,-90*Rad):Q.Identity;
                var angle=Q.CreateFromYawPitchRoll(p.yaw*Rad,p.pitch*Rad,p.spin*Rad);
                nodes.Add(new Piece{point=host.At(mount),shape=s,turn=Q.Normalize(host.turn*basis*angle)});
            }
            return true;
        }
        public bool Snap(Rack r,ref int index,int target,V surface){
            if(target< -1||target+1>=nodes.Count||index<0||index>=r.parts.Count||r.Contains(index,target))return false;
            var host=nodes[target+1];var u=host.Local(surface);float f=u.Z/host.shape.L;
            if(f<-.001f||f>1.001f ||u.X*u.X+u.Y*u.Y<1e-9f)return false;
            f=Math.Max(0,Math.Min(1,f));
            float roll=Math.Max(-180,Math.Min(180,(float)Math.Atan2(-u.X,u.Y)/Rad));
            var n=V.Transform(V.UnitY,Q.CreateFromAxisAngle(V.UnitZ,roll*Rad));
            float z=Math.Max(.0003f,Math.Min(host.shape.L-.0003f,f*host.shape.L));
            if(!host.shape.Hit(n*.6f+V.UnitZ*z,-n,out var check)||V.Distance(check,u)>.004f)return false;
            return r.Move(ref index,target,f,roll);
        }
    }
}
