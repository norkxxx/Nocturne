using System;
using System.Collections.Generic;
namespace Nocturne
{
    // One callback per virtual port. The base shot and its consumption belong to EFT.
    public sealed class Cycle
    {
        public readonly FeedState feed=new FeedState();
        public int next;
        public string Main{get;private set;}
        public bool Available(Rack rack, Func<string,int> capacity, string native, int left){
            Main=rack.round;
            int count=0;string tag=null;
            foreach(var p in rack.parts)if(p.kind==5){count+=Math.Min(10000,Math.Max(0,capacity(p.tpl)));tag+=p.tpl;}
            if(tag==null)return true;
            if(!feed.Consume(native,tag,count,left))return false;
            int remaining=feed.Used;
            foreach(var p in rack.parts)if(p.kind==5){
                remaining-=Math.Min(10000,Math.Max(0,capacity(p.tpl)));
                if(remaining<=0){if(!string.IsNullOrEmpty(p.ammo))Main=p.ammo;break;}
            }
            return true;
        }
        public int Plan(Rack r,int[] ports){
            int count=0;
            for(int i=0;i<r.parts.Count;i++)if(r.parts[i].Emits&&!r.parts[i].muted)ports[count++]=i;
            if(count==0||!r.sequence)return count;
            ports[0]=ports[next%count];next=(next+1)%count;return 1;
        }
        public static string Load(Part p,string main) => string.IsNullOrEmpty(p.ammo)?(p.kind==Rack.Launcher?null:main):p.ammo;
    }
    public struct Handling
    {
        public float recoil,ergonomics,accuracy,velocity;
        public void Add(float r,float e,float a,float v){
            recoil+=r;ergonomics+=e;accuracy+=a;velocity+=v;
        }
        static float Clip(float n,float lo,float hi)=>float.IsNaN(n)?lo:Math.Min(hi,Math.Max(lo,n));
        public float Recoil(float current)=>Clip(current+recoil*.01f,-.97f,4);
        public float Ergo(float current)=>Clip(current+ergonomics,0,100);
        public float Dispersion(float current)=>Clip(current-accuracy*.01f,-.95f,4);
        public float Speed(float current)=>Clip(current+velocity*.01f,-.9f,3);
    }
}
