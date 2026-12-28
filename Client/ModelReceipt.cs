using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Nocturne
{
    // Fixed ASCII envelope. No server text, user name, or inventory data is evaluated as JSON.
    internal sealed class ModelReceipt
    {
        internal readonly string Id,Source,Build,Root;
        internal readonly bool Deferred,ProfilePending;
        internal readonly string Feed;
        internal readonly List<(string key,string template,string parent,string slot)> Parts
            =new List<(string,string,string,string)>();
        internal ModelReceipt(string reply,string expected)
        {
            string Field(string key,bool id=true){
                var token="\""+key+"\":\"";
                int start=reply.IndexOf(token,StringComparison.Ordinal);
                if(start<0)throw new FormatException("Missing "+key);
                start+=token.Length;
                int end=reply.IndexOf('"',start);
                if(end<start || end-start>262144)throw new FormatException("Invalid "+key);
                var value=reply.Substring(start,end-start);
                if(id && !Rack.Key(value))throw new FormatException("Invalid "+key);
                return value;
            }
            Feed=reply.Contains("\"feed\":\"")?Field("feed",false):"";
            string state=Field("result",false);
            ProfilePending=state=="model-pending";
            Deferred=state=="model-deferred";
            Id=Field("id");Source=Field("source");Build=Field("preset");Root=Field("root");
            var ids=new HashSet<string>{Id,Source,Build,Root};
            if((!ProfilePending && !Deferred && state!="model-live") || !FitData.Model(Id) || ids.Count!=4 ||
                (Source!=expected && Id!=expected))throw new FormatException("Unexpected model");
            var packed=Field("tree",false).Replace('-','+').Replace('_','/');
            var tree=Encoding.UTF8.GetString(Convert.FromBase64String(packed));
            if(tree.Length==0)return;
            foreach(string line in tree.Split('\n')){
                var p=line.Split('|');
                if(Parts.Count>=256 || p.Length!=4 || !Rack.Key(p[0]) || !ids.Add(p[0]) ||
                   !Rack.Key(p[1]) || p[3].Length==0 ||
                   !int.TryParse(p[2],NumberStyles.Integer,CultureInfo.InvariantCulture,out var ix) ||
                   ix< -1 || ix>=Parts.Count)throw new FormatException("Bad model part");
                Parts.Add((p[0],p[1],ix<0?Root:Parts[ix].key,Uri.UnescapeDataString(p[3])));
            }
        }
    }
}
