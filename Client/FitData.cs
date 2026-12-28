using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Nocturne
{
    // Offsets are millimetres in the attachment frame, never screen pixels.
    internal readonly struct FitOffset
    {
        internal readonly float X,Y,Z;
        internal FitOffset(float x,float y,float z){ X=x; Y=y; Z=z; }
        internal bool Zero => Math.Abs(X)+Math.Abs(Y)+Math.Abs(Z)<.00001f;
        internal bool Valid => Math.Abs(X)<=300 && Math.Abs(Y)<=300 && Math.Abs(Z)<=300;
        internal FitOffset Move(float x,float y,float z)
        {
            var next=new FitOffset(X+x,Y+y,Z+z);
            return next.Valid ? next : this;
        }
    }

    internal sealed class FitMotion
    {
        double start, last;
        internal int Direction {get; private set;}
        internal float Begin(int direction,double time,bool fine)
        {
            Direction=direction;
            start=time; last=time;
            return fine ? .1f : .5f;
        }
        internal void End()=>Direction=0;
        internal float Tick(double now,bool down,bool fine)
        {
            if(!down || now<last) End();
            if(Direction==0)return 0;
            double delta=Math.Min(.05,now-Math.Max(last,start+.18));
            last=now;
            if(delta<=0)return 0;
            // Continuous ramp after the tap delay. Cap the time step after a long frame.
            double age=Math.Max(0,now-start-.18);
            return (float)(delta*(fine ? 5 : 15+55*Math.Min(1,age/.8)));
        }
    }

    internal sealed class FitData
    {
        readonly string file;
        readonly bool keepZero;
        readonly Dictionary<string,FitOffset> values = new Dictionary<string,FitOffset>(StringComparer.Ordinal);
        internal FitData Models;
        // Never persist an alias as an item path. Scope it to the full parent chain
        // and exact slot (including numbered variants), ignoring only the mag tpl.
        readonly Dictionary<string,string> magazines=new Dictionary<string,string>(StringComparer.Ordinal);
        internal static string MagazineKey(string key)
        {
            if(string.IsNullOrEmpty(key)||key[0]!='P')return null;
            int start=key.LastIndexOf('/')+1, end=key.IndexOf(':',start);
            const string socket="mod_magazine";
            if(end-start<socket.Length || string.Compare(key,start,socket,0,socket.Length,StringComparison.OrdinalIgnoreCase)!=0)return null;
            int suffix=start+socket.Length;
            if(end>suffix){
                if(key[suffix]!='_' || end==suffix+1)return null;
                for(int i=suffix+1;i<end;i++)if(key[i]<'0'||key[i]>'9')return null;
            }
            return key.Substring(0,end+1);
        }
        void IndexMagazines()
        {
            magazines.Clear();
            foreach(string k in values.Keys){
                var socket=MagazineKey(k);
                if(socket!=null && (!magazines.TryGetValue(socket,out var first)||values[first].Zero))magazines[socket]=k;
            }
        }
        FitOffset Inherited(string key)
        {
            var alias=MagazineKey(key);
            if(Models!=null){
                if(alias!=null && Models.magazines.TryGetValue(Relative(alias),out var primary)){
                    // Tuning the original mag on one purchased copy also adjusts
                    // spares on that copy. An exact override always wins.
                    string own=key.Substring(2,key.IndexOf('/',2)-2);
                    return values.TryGetValue(For(own,primary),out var local)?local:Models.values[primary];
                }
                var relative=Relative(key);
                if(relative!=null && Models.values.TryGetValue(relative,out var model))return model;
            }
            return alias!=null && magazines.TryGetValue(alias,out var k)?values[k]:default;
        }
        internal int Count => values.Count+(Models?.Count??0);
        static string Relative(string key)
        {
            int end=key.IndexOf('/',2);
            return end<0?null:key.Remove(2,end-1);
        }
        internal bool Exact(string key,out FitOffset result){
            result=default;
            return key!=null && values.TryGetValue(key,out result);
        }
        internal FitOffset Get(string key)
        {
            if(key==null)return default;
            if(values.TryGetValue(key,out var v))return v;
            return Inherited(key);
        }
        internal static bool Model(string tpl)=>tpl!=null && tpl.Length==24 && tpl.StartsWith("6e6f6331",StringComparison.Ordinal);
        internal void SaveModel(string model,string source,Dictionary<string,FitOffset> rows)
        {
            if(!keepZero||!Model(model)||string.IsNullOrEmpty(source))throw new ArgumentException("Model key");
            var snapshot=new Dictionary<string,FitOffset>();
            foreach(var pair in rows){
                if(!pair.Key.StartsWith("P/"+source+"/",StringComparison.Ordinal) &&
                   !pair.Key.StartsWith("W/"+source+"/",StringComparison.Ordinal))throw new InvalidDataException("Model source");
                if(!pair.Value.Zero)snapshot.Add(pair.Key.Replace("/"+source+"/","/"+model+"/"),pair.Value);
            }
            Commit(snapshot,model);
        }
        internal Dictionary<string,FitOffset> IconRows(string owner,string template)
        {
            var rows=ReadPreset(owner);
            if(Models!=null && Model(template)){
                // The same owned ID may have just moved from its factory template.
                // Keep its old adjustments on disk but out of this icon's hash.
                foreach(string key in new List<string>(rows.Keys))
                    if(!Belongs(key,template))rows.Remove(key);
                foreach(var pair in Models.values)
                    if(Belongs(pair.Key,template) && !rows.ContainsKey(pair.Key))rows.Add(pair.Key,pair.Value);
            }
            foreach(string k in new List<string>(rows.Keys)){
                string alias=MagazineKey(k);
                if(alias!=null && !rows.ContainsKey(alias))rows.Add(alias,Get(For(owner,alias)));
            }
            return rows;
        }
        internal static string Segment(string slot,string tpl) => Uri.EscapeDataString(slot)+":"+Uri.EscapeDataString(tpl);
        internal static string Part(string weapon,string path) => "P/"+Uri.EscapeDataString(weapon)+"/"+path;
        internal static string Whole(string weapon, List<string> contacts)
        {
            contacts.Sort(StringComparer.Ordinal);
            return "W/"+Uri.EscapeDataString(weapon)+"/"+string.Join("|",contacts);
        }
        static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
        const string Header="# NOCTURNE fit v1 (mm)";
        static bool Key(string k)=>!string.IsNullOrEmpty(k) && k.Length<=8192 &&
            (k.StartsWith("P/",StringComparison.Ordinal)||k.StartsWith("W/",StringComparison.Ordinal)) &&
            !k.Contains("\t")&&!k.Contains("\n")&&!k.Contains("\r");
        internal FitData(string path,bool keepZero=false)
        {
            file=path;this.keepZero=keepZero;
            if(!File.Exists(path))return;
            int n=0;
            foreach(string line in File.ReadLines(path)){
                if(++n==1 && line!=Header)throw new InvalidDataException("Unknown alignment format.");
                if(line.StartsWith("#",StringComparison.Ordinal)||line.Length==0)continue;
                var c=line.Split('\t');
                if(c.Length!=4||!Key(c[0])||!float.TryParse(c[1],NumberStyles.Float,Inv,out var x)
                    ||!float.TryParse(c[2],NumberStyles.Float,Inv,out var y)||!float.TryParse(c[3],NumberStyles.Float,Inv,out var z))
                    throw new InvalidDataException("Invalid alignment line "+n);
                var v=new FitOffset(x,y,z);
                if(!v.Valid)throw new InvalidDataException("Invalid alignment value "+n);
                values[c[0]]=v;
            }
            IndexMagazines();
        }
        internal void Save(string key,FitOffset value,string other,FitOffset second)
        {
            if(!Key(key)||!value.Valid||!Key(other)||!second.Valid||key==other)throw new ArgumentException("Invalid alignment");
            Commit(new Dictionary<string,FitOffset>{{key,value},{other,second}});
        }
        internal static string For(string owner,string key)=>key.Insert(2,owner+"/");
        static bool Belongs(string key,string id)=>key.IndexOf("/"+id+"/",StringComparison.Ordinal)==1;
        internal Dictionary<string,FitOffset> ReadPreset(string id)
        {
            var result=new Dictionary<string,FitOffset>(StringComparer.Ordinal);
            foreach(var pair in values)
                if(Belongs(pair.Key,id))result.Add(pair.Key.Remove(2,id.Length+1),pair.Value);
            return result;
        }
        internal void SavePreset(string id,Dictionary<string,FitOffset> snapshot)
        {
            if(!keepZero || string.IsNullOrEmpty(id) || id.Contains("/"))throw new ArgumentException("Invalid preset ID");
            var rows=new Dictionary<string,FitOffset>();
            foreach(var pair in snapshot)rows.Add(For(id,pair.Key),pair.Value);
            Commit(rows,id);
        }
        internal void Commit(Dictionary<string,FitOffset> rows,string replacePreset=null)
        {
            var next=new SortedDictionary<string,FitOffset>(values,StringComparer.Ordinal);
            if(replacePreset!=null)
                foreach(var k in values.Keys)if(Belongs(k,replacePreset))next.Remove(k);
            foreach(var kv in rows){
                if(!Key(kv.Key)||!kv.Value.Valid)throw new ArgumentException("Invalid alignment");
                var alias=MagazineKey(kv.Key);
                bool other=alias!=null && magazines.TryGetValue(alias,out var first) && first!=kv.Key && !values[first].Zero;
                if(!keepZero && kv.Value.Zero && !other && (Models==null || Models.Get(Relative(kv.Key)).Zero))next.Remove(kv.Key);else next[kv.Key]=kv.Value;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                using(var writer=new StreamWriter(temp,false,new UTF8Encoding(false))){
                    writer.WriteLine(Header);
                    foreach(var kv in next)writer.WriteLine(kv.Key+"\t"+kv.Value.X.ToString("R",Inv)+"\t"+
                        kv.Value.Y.ToString("R",Inv)+"\t"+kv.Value.Z.ToString("R",Inv));
                }
                if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
                values.Clear();
                foreach(var entry in next)values.Add(entry.Key,entry.Value);
                IndexMagazines();
            } finally {if(File.Exists(temp))File.Delete(temp);}
        }
    }
}
