using System.Text;
using System.Text.Json.Nodes;
namespace Nocturne.Recovery;
internal static class Verify{
    static int checks;
    static void Check(bool ok){if(!ok)throw new InvalidDataException("Profile test "+checks);checks++;}
    public static void Run(){
        string stash=new('a',24),pack=new('b',24),part=new('c',24),other=new('d',24),money=new('e',24);
        JsonObject Item(string id,string tpl,string parent)=>new(){["_id"]=id,["_tpl"]=tpl,["parentId"]=parent};
        var tree=new JsonArray(Item(stash,money,""),Item(pack,Kit.Id(2),stash),Item(part,Kit.Id(20),pack),Item(other,money,stash));
        var pmc=new JsonObject{
            ["Inventory"]=new JsonObject{["stash"]=stash,["items"]=tree,["fastPanel"]=new JsonObject{["2"]=pack,["5"]=other}},
            ["Encyclopedia"]=new JsonObject{[Kit.Id(2)]=true,[money]=true},
            ["Customization"]=new JsonObject{["Body"]=money},
            ["skills"]=new JsonObject{["test"]=132.58}
        };
        var root=new JsonObject{
            ["characters"]=new JsonObject{["pmc"]=pmc},
            ["customisationUnlocks"]=new JsonArray(new JsonObject{["id"]=Kit.Id(81),["type"]="suite"},new JsonObject{["id"]=money,["type"]="suite"}),
            ["traderPurchases"]=new JsonObject{["5935c25fb3acc3127c3d8cd9"]=new JsonObject{[Kit.Id(514)]=new JsonObject(),[money]=new JsonObject()}},
            ["mods"]=new JsonObject{["external"]=new JsonArray(44,55,"Пример")}
        };
        byte[] Bytes(JsonNode j)=>Encoding.UTF8.GetBytes(j.ToJsonString());
        var input=Bytes(root);
        var clean=ProfileCopy.Prepare(input,out int n);
        Check(n==5);Check(input.SequenceEqual(Bytes(root)));
        var result=JsonNode.Parse(clean)!;
        Check(result["characters"]!["pmc"]!["Inventory"]!["items"]!.AsArray().Count==2);
        Check(result["customisationUnlocks"]!.AsArray().Count==1);
        Check(JsonNode.DeepEquals(root["mods"],result["mods"]));
        Check(JsonNode.DeepEquals(pmc["skills"],result["characters"]!["pmc"]!["skills"]));
        Check(!Encoding.UTF8.GetString(clean).Contains(Kit.Prefix));
        Check(ProfileCopy.Prepare(clean,out var zero).SequenceEqual(clean)&&zero==0);
        void Refuse(Action<JsonObject> change){
            var obj=root.DeepClone().AsObject();change(obj);
            var data=Bytes(obj);bool refused=false;
            try{ProfileCopy.Prepare(data,out _);}catch(InvalidDataException){refused=true;}
            Check(refused&&data.SequenceEqual(Bytes(obj)));
        }
        JsonArray Slots(JsonObject r)=>r["characters"]!["pmc"]!["Inventory"]!["items"]!.AsArray();
        Refuse(r=>Slots(r)[3]!["parentId"]=pack);
        Refuse(r=>Slots(r)[1]!["parentId"]=other);
        Refuse(r=>Slots(r)[1]!["parentId"]=part);
        Refuse(r=>Slots(r)[2]!["_id"]=pack);
        Refuse(r=>r["additional"]=new JsonArray(Kit.Id(555)));
        Refuse(r=>r["characters"]!["pmc"]!["Customization"]!["Body"]=Kit.Id(82));
        Refuse(r=>r["insured"]=new JsonObject{["itemId"]=part});
        Refuse(r=>r["characters"]!["pmc"]!["Inventory"]!["items"]=null);
        bool failed=false;
        try{ProfileCopy.Prepare(Encoding.UTF8.GetBytes("{\"characters\":{},\"characters\":{}}"),out _);}catch(System.Text.Json.JsonException){failed=true;}
        Check(failed);
        string variant="6e6f6331abcdef0123456789";
        var sample=root.DeepClone().AsObject();
        Slots(sample)[3]!["_tpl"]=variant;
        sample["characters"]!["pmc"]!["Encyclopedia"]![variant]=true;
        var reverted=ProfileCopy.Prepare(Bytes(sample),out int restored,new Dictionary<string,string>{{variant,money}});
        Check(restored>0&&Slots(JsonNode.Parse(reverted)!.AsObject())[1]!["_tpl"]!.GetValue<string>()==money);
        Check(Slots(sample)[3]!["_tpl"]!.GetValue<string>()==variant);
        Refuse(r=>Slots(r)[3]!["_tpl"]=variant);
        foreach(var field in new[]{"_id","parentId","otherMod"}){
            var invalid=sample.DeepClone().AsObject();
            invalid[field]=variant;
            failed=false;
            try{ProfileCopy.Prepare(Bytes(invalid),out _,new Dictionary<string,string>{{variant,money}});}
            catch(InvalidDataException){failed=true;}
            Check(failed);
        }
        var dir=Directory.CreateTempSubdirectory("noc-copy-test");
        try{
            var path=Path.Combine(dir.FullName,"SPT_Runtime","user","profiles");
            Directory.CreateDirectory(path);string file=Path.Combine(path,"pmc.json");
            File.WriteAllBytes(file,input);
            ProfileCopy.Run(dir.FullName,false);
            Check(!Directory.Exists(Path.Combine(dir.FullName,"Nocturne-Recovery")));
            ProfileCopy.Run(dir.FullName,true);
            Check(input.SequenceEqual(File.ReadAllBytes(file)));
            var target=Directory.GetDirectories(Path.Combine(dir.FullName,"Nocturne-Recovery")).Single();
            Check(input.SequenceEqual(File.ReadAllBytes(Path.Combine(target,"original","pmc.json"))));
            Check(clean.SequenceEqual(File.ReadAllBytes(Path.Combine(target,"clean","pmc.json"))));
            File.WriteAllText(Path.Combine(path,"broken.json"),"{}");
            bool blocked=false;
            try{ProfileCopy.Run(dir.FullName,true);}catch(InvalidDataException){blocked=true;}
            Check(blocked&&Directory.GetDirectories(Path.Combine(dir.FullName,"Nocturne-Recovery")).Length==1);
        }finally{dir.Delete(true);}
        Console.WriteLine(checks+" offline profile checks passed. Test copies only.");
    }
}
