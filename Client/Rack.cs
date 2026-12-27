using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
namespace Nocturne
{
    // Keep the 0.5.0 field names. Missing optional fields in Unity JSON read back as zero/null.
    [Serializable]
    public sealed class Rack
    {
        public const int Limit=48, Ports=48, Magazine=5, Launcher=7;
        public const string M33="67dc255ee3028a8b120efc48", AK="67d4178bffb910d21f04720a",
            Vss="578395e82459774a0e553c7b", Drum="5bed625c0db834001c062946";
        public const string GP="62e7e7bbe6da9612f743f1e0", Vog="5656eb674bdc2d35148b457c";
        public string source="", round="";
        public bool sequence;
        public List<Part> parts=new List<Part>();
        public int CountOf(int k) => parts.FindAll(p=>p.kind==k).Count;
        public int FeedIndex => parts.FindIndex(p=>p.kind==Magazine);
        public bool Empty => round=="" && parts.Count==0;
        public bool Valid()
        {
            if(parts==null || parts.Count>Limit || !Key(source) || round==null || round!="" && !Key(round))return false;
            int barrels=0;
            for(int i=0;i<parts.Count;i++){
                var p=parts[i];
                if(p==null || !Key(p.tpl) || p.parent>=i || p.parent< -1 || p.kind<0 || p.kind>11 || p.kind==4 ||
                   !(p.slide>=0 && p.slide<=1 && Math.Abs(p.roll)<=180 && Math.Abs(p.pitch)<=180 && Math.Abs(p.yaw)<=180 && Math.Abs(p.spin)<=180))return false;
                if(p.Emits && ++barrels>Ports)return false;
                if(!string.IsNullOrEmpty(p.ammo) && (!p.CanLoad || !Key(p.ammo)))return false;
            }
            return true;
        }
        public static bool Key(string k)
        {
            if(k==null || k.Length!=24)return false;
            foreach(char c in k)if(!Uri.IsHexDigit(c))return false;
            return true;
        }
        public Rack Copy(){
            var r=new Rack{source=source,round=round,sequence=sequence};
            foreach(var p in parts)r.parts.Add(p.Copy());
            return r;
        }
        public bool Contains(int ancestor,int index){
            if(index>=parts.Count || ancestor<0)return false;
            for(int n=index;n>=0;n=parts[n].parent)if(n==ancestor)return true;
            return false;
        }
        public bool Move(ref int index,int parent,float slide,float roll){
            if(index<0 || index>=parts.Count || parent< -1 || parent>=parts.Count || Contains(index,parent) ||
               !(slide>=0 && slide<=1 && Math.Abs(roll)<=180)) return false;
            var target=parts[index];
            if(parent>=index){
                // Moving a branch past a later parent keeps all children attached, including siblings.
                var old=parts; var order=new List<int>();
                for(int pass=0;pass<2;pass++)for(int i=0;i<old.Count;i++)if(Contains(index,i)==(pass==1))order.Add(i);
                parts=order.ConvertAll(i=>old[i]);
                foreach(var p in parts)p.parent=order.IndexOf(p.parent);
                parent=order.IndexOf(parent);index=parts.IndexOf(target);
            }
            target.parent=parent;target.slide=slide;target.roll=roll;
            return true;
        }
        public int Cut(int index){
            if(index<0 || index>=parts.Count)return -1;
            var keep=new List<int>();
            for(int i=0;i<parts.Count;i++)if(!Contains(index,i))keep.Add(i);
            int next=keep.IndexOf(parts[index].parent);
            var prior=parts;parts=keep.ConvertAll(i=>prior[i]);
            foreach(var p in parts)p.parent=keep.IndexOf(p.parent);
            return next>=0?next:parts.Count-1;
        }
        public int Duplicate(int index){
            if(index<0 || index>=parts.Count)return -1;
            var copy=Copy();int start=parts.Count;
            var map=new int[start];
            for(int i=index;i<start;i++)if(Contains(index,i)){
                Part p=parts[i].Copy();map[i]=copy.parts.Count;
                if(i==index)p.roll=Part.Wrap(p.roll+40);else p.parent=map[p.parent];
                copy.parts.Add(p);
            }
            if(!copy.Valid())return -1;
            parts=copy.parts;return start;
        }
        public static Rack Ten(string source){
            var r=new Rack{source=source,round=M33};
            for(int i=0;i<9;i++)r.parts.Add(new Part{tpl=AK,slide=.91f,roll=-160+40*i});
            return r;
        }
        public static Rack Six(string source){
            var r=new Rack{source=source};
            for(int i=0;i<6;i++)r.parts.Add(new Part{tpl=GP,kind=Launcher,ammo=Vog,slide=.71f,roll=-150+i*60,spin=Part.Wrap(30+i*60)});
            return r;
        }
        public static Rack Cross(string source){
            var r=new Rack{source=source,round=M33};
            for(int i=0;i<4;i++)r.parts.Add(new Part{tpl=AK,slide=.78f,roll=Part.Wrap(90*i),pitch=i==0?22:i==2?-22:0,yaw=i==1?22:i==3?-22:0});
            r.parts.Add(new Part{kind=1,tpl=Vss,slide=.018f,roll=180});
            r.parts.Add(new Part{kind=5,tpl=Drum,slide=.418f,roll=180});
            return r;
        }
    }
    [Serializable]
    public sealed class Part
    {
        public string tpl,ammo;
        public bool muted;
        public bool Emits=>kind==0 || kind==Rack.Launcher;
        public bool CanLoad=>Emits||kind==Rack.Magazine;
        public int kind,parent=-1;
        public float slide=.65f,roll,pitch,yaw,spin;
        public Part Copy()=>(Part)MemberwiseClone();
        public static float Wrap(float v)=>v>180?v-360:v< -180?v+360:v;
    }
    public sealed class BenchHistory
    {
        readonly List<Rack> back=new List<Rack>(),forward=new List<Rack>();
        public bool Undoable=>back.Count>0;
        public bool Redoable=>forward.Count>0;
        public void Store(Rack current){
            if(back.Count==48)back.RemoveAt(0);
            back.Add(current.Copy());forward.Clear();
        }
        public Rack Step(Rack current,bool redo){
            var from=redo?forward:back;var to=redo?back:forward;
            if(from.Count==0)return current;
            int last=from.Count-1;Rack next=from[last];from.RemoveAt(last);to.Add(current.Copy());return next;
        }
    }
    public static class Blueprints
    {
        const string Prefix="NOC6-";
        public const int Limit=32768;
        public static string Pack(string json){
            byte[] data=Encoding.UTF8.GetBytes(json);
            if(data.Length==0 || data.Length>Limit)throw new FormatException("Size");
            return Prefix+Convert.ToBase64String(data);
        }
        public static string Unpack(string s){
            if(string.IsNullOrEmpty(s)||s.Length>45000)throw new FormatException("Size");
            s=s.Trim();
            if(s.StartsWith(Prefix,StringComparison.Ordinal))s=new UTF8Encoding(false,true).GetString(Convert.FromBase64String(s.Substring(Prefix.Length))).Trim();
            if(Encoding.UTF8.GetByteCount(s)>Limit || !s.StartsWith("{",StringComparison.Ordinal) || !s.EndsWith("}",StringComparison.Ordinal))throw new FormatException("Format");
            int depth=0;
            foreach(char c in s){
                if(c=='{'||c=='[')depth++;
                if(c=='}'||c==']')depth--;
                if(depth<0||depth>4)throw new FormatException("Depth");
            }
            if(depth!=0)throw new FormatException("JSON");
            return s;
        }
        public static void Write(string dest,string json){
            Unpack(json);
            Directory.CreateDirectory(Path.GetDirectoryName(dest));
            string tmp=dest+".tmp";
            try{
                File.WriteAllText(tmp,json,new UTF8Encoding(false));
                if(File.Exists(dest))File.Replace(tmp,dest,null);else File.Move(tmp,dest);
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
    }
    // Per weapon and physical feed. A reload is a different magazine or an increase of the remaining stock.
    public sealed class FeedState
    {
        string native,adapter; int prior=-1;
        public int Used{get;private set;}
        public bool Consume(string mag,string tpl,int capacity,int remaining){
            if(string.IsNullOrEmpty(tpl))return true;
            if(native!=mag||adapter!=tpl||remaining>prior){Used=0;native=mag;adapter=tpl;}
            prior=remaining;
            if(Used>=capacity)return false;
            Used++;return true;
        }
    }
}
