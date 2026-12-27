using System;
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;
namespace Nocturne
{
    // One orthographic depth buffer for rendering and picking. No camera, world collider or raycast in Unity.
    public sealed class BenchView
    {
        public readonly int width,height;
        public readonly byte[] pixels;
        readonly float[] depth;readonly int[] ids;
        V right,up,front,center;
        public float scale;
        V[] temp=Array.Empty<V>();
        public BenchView(int w,int h){
            width=w;height=h;pixels=new byte[w*h*4];depth=new float[w*h];ids=new int[w*h];
        }
        public V Project(V world){
            V d=world-center;
            return new V(width*.5f+scale*V.Dot(d,right),height*.5f-scale*V.Dot(d,up),V.Dot(d,front));
        }
        public bool Pick(int x,int y,out int host,out V point){
            point=default;host=-2;
            if(x<0||y<0||x>=width||y>=height)return false;
            int k=y*width+x;host=ids[k];
            if(host< -1)return false;
            point=center+right*((x+.5f-width*.5f)/scale)+up*((height*.5f-y-.5f)/scale)+front*depth[k];
            return true;
        }
        public void Draw(Rig rig,float yaw,float pitch,float zoom,int current,bool icon=false,int ignored=-1,Rack plan=null,bool freeze=false){
            var rot=Q.CreateFromYawPitchRoll(yaw*Rig.Rad,pitch*Rig.Rad,0);
            right=V.Transform(V.UnitZ,rot);up=V.Transform(V.UnitY,rot);front=V.Cross(right,up);
            bool Show(int i)=>ignored<0||!plan.Contains(ignored,i);
            if(!freeze){
                V min=new V(1000),max=new V(-1000);
                void Fit(Piece p){
                    foreach(var a in p.shape.v){
                        V v=p.At(a),d=new V(V.Dot(v,right),V.Dot(v,up),V.Dot(v,front));
                        min=V.Min(min,d);max=V.Max(max,d);
                    }
                }
                Fit(rig.body);foreach(var p in rig.nodes)Fit(p);
                var mid=(min+max)*.5f;center=right*mid.X+up*mid.Y+front*mid.Z;
                scale=Math.Min(width/(max.X-min.X),height/(max.Y-min.Y))*zoom*(icon?.93f:.82f);
            }
            for(int y=0;y<height;y++)for(int x=0;x<width;x++){
                int k=y*width+x;depth[k]=float.NegativeInfinity;ids[k]=-2;
                int a=((x-width/2)%36==0||(y-height/2)%36==0)?6:0;
                int shade=21+a+(height-y)*7/height;
                if(icon)Put(k,0,0,0,0);else Put(k,shade-6,shade,shade+4,255);
            }
            Paint(rig.body,-2,false);
            for(int i=0;i<rig.nodes.Count;i++)if(Show(i-1))Paint(rig.nodes[i],i-1,current==i-1&&current>=0);
            if(current>=0&&ignored<0&&!icon)for(int y=1;y<height-1;y++)for(int x=1;x<width-1;x++){
                int k=y*width+x;
                if(ids[k]==current&&(ids[k-1]!=current||ids[k+1]!=current||ids[k-width]!=current||ids[k+width]!=current))
                    Put(k,255,192,87,255);
            }
        }
        void Put(int k,int r,int g,int b,int a){
            int i=((height-1-k/width)*width+k%width)*4;
            pixels[i]=(byte)r;pixels[i+1]=(byte)g;pixels[i+2]=(byte)b;pixels[i+3]=(byte)a;
        }
        void Paint(Piece node,int id,bool selected){
            var m=node.shape;
            if(temp.Length<m.v.Count)temp=new V[m.v.Count];
            for(int i=0;i<m.v.Count;i++)temp[i]=Project(node.At(m.v[i]));
            for(int j=0;j<m.ix.Count;j+=3){
                int ia=m.ix[j],ib=m.ix[j+1],ic=m.ix[j+2];
                V a=temp[ia],b=temp[ib],c=temp[ic];
                V ab=b-a,ac=c-a;
                float det=ab.X*ac.Y-ab.Y*ac.X;
                if(Math.Abs(det)<.001f)continue;
                int x0=Math.Max(0,(int)Math.Min(a.X,Math.Min(b.X,c.X))),x1=Math.Min(width-1,(int)Math.Max(a.X,Math.Max(b.X,c.X)));
                int y0=Math.Max(0,(int)Math.Min(a.Y,Math.Min(b.Y,c.Y))),y1=Math.Min(height-1,(int)Math.Max(a.Y,Math.Max(b.Y,c.Y)));
                if(x0>x1||y0>y1)continue;
                var n=V.Normalize(V.Cross(new V(ab.X/scale,-ab.Y/scale,ab.Z),new V(ac.X/scale,-ac.Y/scale,ac.Z)));
                if(n.Z<0)n=-n;
                float light=.48f+.75f*Math.Max(0,n.Y*.72f-.32f*n.X+n.Z*.57f)+.28f*(1-n.Z);
                float shine=61*(float)Math.Pow(Math.Max(0,n.Z*.83f+n.Y*.54f),20);
                int rgb=m.color[j/3];int C(int shift,int add)=>Math.Min(255,(int)(((rgb>>shift)&255)*light+shine)+(selected?add:0));
                int R=C(16,87),G=C(8,38),B=C(0,0);
                float inv=1/det;
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                    float dx=x+.5f-a.X,dy=y+.5f-a.Y;
                    float u=(dx*ac.Y-dy*ac.X)*inv,v=(dy*ab.X-dx*ab.Y)*inv;
                    if(u<0||v<0||u+v>1)continue;
                    float z=a.Z+u*ab.Z+v*ac.Z;int k=y*width+x;
                    if(z<=depth[k])continue;
                    depth[k]=z;ids[k]=id;Put(k,R,G,B,255);
                }
            }
        }
    }
}
