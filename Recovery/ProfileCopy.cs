using Nocturne;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Nocturne.Recovery;
// Operates solely on an in-memory copy. Unsupported references are a reason to block export.
internal static class ProfileCopy
{
    static readonly HashSet<string> ItemTemplates=Enumerable.Range(1,8).Concat(Enumerable.Range(10,5))
        .Concat(Enumerable.Range(20,30)).Concat(Enumerable.Range(60,3)).Select(Kit.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
    static readonly HashSet<string> Suits=new[]{80,81}.Select(Kit.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
    static readonly JsonDocumentOptions Strict=new(){AllowDuplicateProperties=false,MaxDepth=160};
    static readonly JsonSerializerOptions Write=new(){MaxDepth=160};
    static string Value(JsonNode? n)=>n is JsonValue j&&j.TryGetValue<string>(out var text)?text:"";
    static bool IsId(string id)=>id.Length==24&&id.All(Uri.IsHexDigit);
    static JsonObject Parse(byte[] bytes){
        var input=bytes.AsSpan();
        if(input.StartsWith(Encoding.UTF8.Preamble))input=input[3..];
        var root=JsonNode.Parse(input,null,Strict) as JsonObject;
        if(root?["characters"]?["pmc"]?["Inventory"]?["items"] is not JsonArray)
            throw new InvalidDataException("Нет characters.pmc.Inventory.items. Требуется профиль SPT 4.1.x.");
        return root;
    }
    static void CheckUnknown(JsonNode? node,HashSet<string> removed){
        void Validate(string value){
            if(IsId(value)&&value.StartsWith("6e6f6331",StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Осталась ссылка на именную модель. Проверь каталог Models и связанные пресеты.");
            if(value.Contains(Kit.Prefix,StringComparison.OrdinalIgnoreCase)||removed.Contains(value))
                throw new InvalidDataException("Осталась ссылка на N.O.C. Проверь пресеты, почту, страховку и вещи в других контейнерах.");
        }
        if(node is JsonObject obj){
            foreach(var pair in obj){Validate(pair.Key);CheckUnknown(pair.Value,removed);}
        }else if(node is JsonArray array){foreach(var item in array)CheckUnknown(item,removed);}
        else if(node is JsonValue)Validate(Value(node));
    }
    static Dictionary<string,string> ReadModels(string install)
    {
        var map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        var dir=Path.Combine(install,"SPT_Runtime","user","mods","Nocturne","Models");
        if(!Directory.Exists(dir))return map;
        foreach(var file in Directory.GetFiles(dir,"*.json")){
            if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0||new FileInfo(file).Length>262144)
                throw new InvalidDataException("Некорректный файл модели.");
            using var json=JsonDocument.Parse(File.ReadAllBytes(file),Strict);
            var id=json.RootElement.GetProperty("Id").GetString()??"";
            var tpl=json.RootElement.GetProperty("Source").GetString()??"";
            if(!IsId(id)||!id.StartsWith("6e6f6331",StringComparison.OrdinalIgnoreCase)||
               id!=Path.GetFileNameWithoutExtension(file)||!IsId(tpl)||tpl.StartsWith("6e6f6331",StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Неверная связь именной модели с исходным предметом.");
            map.Add(id,tpl);
        }
        return map;
    }

    // Restore references in the export copy only. Never change live item identities
    // or merge inventory entries, even if several guns use one named template.
    static int RevertModels(JsonNode? node,IReadOnlyDictionary<string,string> map,string field="")
    {
        int n=0;
        if(node is JsonObject obj){
            foreach(var pair in obj.ToArray()){
                if(field=="Encyclopedia" && map.TryGetValue(pair.Key,out var key)){
                    obj.Remove(pair.Key);
                    if(!obj.ContainsKey(key))obj[key]=pair.Value;
                    n++;
                }else if(pair.Key=="_tpl" && map.TryGetValue(Value(pair.Value),out var tpl)){
                    obj[pair.Key]=tpl;n++;
                }else n+=RevertModels(pair.Value,map,pair.Key);
            }
        }else if(node is JsonArray a){
            for(int i=0;i<a.Count;i++){
                if(field=="WishList" && map.TryGetValue(Value(a[i]),out var tpl)){a[i]=tpl;n++;}
                else n+=RevertModels(a[i],map);
            }
        }
        return n;
    }

    internal static byte[] Prepare(byte[] original,out int count,IReadOnlyDictionary<string,string>? models=null)
    {
        var root=Parse(original);
        var removed=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int tags=models?.Count>0?RevertModels(root,models):0;
        foreach(var side in new[]{"pmc","scav"}){
            if(root["characters"]?[side] is not JsonObject c)continue;
            if(c["Customization"] is JsonObject look&&look.Any(p=>Value(p.Value).StartsWith(Kit.Prefix,StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("Выбери обычную куртку и брюки в игре, затем закрой игру и сервер.");
            if(c["Inventory"] is not JsonObject inventory||inventory["items"] is not JsonArray items)continue;
            var ids=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var own=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(var item in items){
                string id=Value(item?["_id"]);
                if(string.IsNullOrEmpty(id)||!ids.Add(id))throw new InvalidDataException("Пустой или повторный ID в инвентаре.");
                if(!ItemTemplates.Contains(Value(item?["_tpl"])))continue;
                if(!IsId(id)||!removed.Add(id))throw new InvalidDataException("Ошибка ID предмета N.O.C.");
                own.Add(id);
            }
            string stash=Value(inventory["stash"]),equipment=Value(inventory["equipment"]);
            foreach(var item in items){
                var id=Value(item?["_id"]);string parent=Value(item?["parentId"]);
                if(own.Contains(parent)&&!own.Contains(id))
                    throw new InvalidDataException("Внутри N.O.C. осталась чужая вещь. Переложи её в схрон.");
                if(own.Contains(id)&&!own.Contains(parent)&&
                    (parent!=stash||string.IsNullOrEmpty(stash)||!ids.Contains(stash)||parent==equipment))
                    throw new InvalidDataException("Переложи N.O.C. в основной схрон и верни штатные детали в стороннюю экипировку.");
            }
            // Disallow orphan cycles or replacement of any inventory root.
            if(own.Count>0){
                var links=items.Where(j=>own.Contains(Value(j?["_id"]))).ToDictionary(j=>Value(j?["_id"]),j=>Value(j?["parentId"]),StringComparer.OrdinalIgnoreCase);
                var done=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach(var id in own){
                    string head=id;var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    while(!done.Contains(head)&&links.TryGetValue(head,out var parent)){
                        if(!seen.Add(head))throw new InvalidDataException("Цикл вложенности.");
                        head=parent;
                    }
                    if(!done.Contains(head)&&head!=stash)throw new InvalidDataException("Неверная вложенность.");
                    done.UnionWith(seen);
                }
                for(int i=items.Count-1;i>=0;i--)if(own.Contains(Value(items[i]?["_id"])))items.RemoveAt(i);
            }
            if(inventory["fastPanel"] is JsonObject hot)
                foreach(var entry in hot.ToList())if(own.Contains(Value(entry.Value)))hot.Remove(entry.Key);
            if(c["Encyclopedia"] is JsonObject book)
                foreach(string key in book.Select(x=>x.Key).Where(ItemTemplates.Contains).ToList()){book.Remove(key);tags++;}
            if(c["WishList"] is JsonArray wish)
                for(int i=wish.Count-1;i>=0;i--)if(ItemTemplates.Contains(Value(wish[i]))){wish.RemoveAt(i);tags++;}
        }
        if(root["customisationUnlocks"] is JsonArray unlocks)
            for(int i=unlocks.Count-1;i>=0;i--){
                var u=unlocks[i];
                if(Suits.Contains(Value(u?["id"]))&&Value(u?["type"])=="suite"){unlocks.RemoveAt(i);tags++;}
            }
        if(root["traderPurchases"] is JsonObject ledger){
            foreach(var (trader,offset) in new[]{("5935c25fb3acc3127c3d8cd9",512),("6617beeaa9cfa777ca915b7c",768)}){
                if(ledger[trader] is not JsonObject table)continue;
                foreach(int n in Enumerable.Range(1,7).Concat(Enumerable.Range(10,5)).Concat(Enumerable.Range(20,30)))
                    if(table.Remove(Kit.Id(offset+n)))tags++;
            }
        }
        CheckUnknown(root,removed);
        count=removed.Count+tags;
        if(count==0)return original;
        byte[] result=JsonSerializer.SerializeToUtf8Bytes(root,Write);
        if(!JsonNode.DeepEquals(root,Parse(result)))throw new InvalidDataException("Ошибка контрольного чтения.");
        return result;
    }

    internal static string Run(string install,bool copy)
    {
        var models=ReadModels(install);
        var profiles=Path.Combine(install,"SPT_Runtime","user","profiles");
        if(!Directory.Exists(profiles))throw new DirectoryNotFoundException("Не найдена папка SPT_Runtime/user/profiles.");
        string dest=Path.Combine(install,"Nocturne-Recovery",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N")[..8]);
        string[] paths=Directory.GetFiles(profiles,"*.json",SearchOption.TopDirectoryOnly);
        if(paths.Length==0)throw new InvalidDataException("Файлы профилей не найдены.");
        var queue=new List<(string name,byte[] before,byte[] after)>();
        foreach(var file in paths){
            if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException("Пропуск символических ссылок не разрешён.");
            byte[] data=File.ReadAllBytes(file);
            byte[] clean=Prepare(data,out int n,models);
            if(n!=0){
                var twice=Prepare(clean,out int residual);
                if(residual!=0||!twice.AsSpan().SequenceEqual(clean))throw new InvalidDataException("Не пройдена повторная проверка.");
                queue.Add((Path.GetFileName(file),data,clean));
            }
        }
        if(!copy||queue.Count==0)return $"Проверено профилей {paths.Length}. С изменениями {queue.Count}. Файлы не записывались.";
        if(Directory.Exists(dest))throw new IOException("Каталог уже существует.");
        string staging=dest+".partial";
        Directory.CreateDirectory(Path.Combine(staging,"original"));Directory.CreateDirectory(Path.Combine(staging,"clean"));
        foreach(var entry in queue){
            string current=Path.Combine(profiles,entry.name);
            if(!File.ReadAllBytes(current).AsSpan().SequenceEqual(entry.before))throw new IOException("Профиль изменился во время проверки.");
            void Save(string sub,byte[] bytes){
                string path=Path.Combine(staging,sub,entry.name);
                using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(bytes);f.Flush(true);}
                if(!File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes))throw new IOException("Ошибка контрольного чтения копии.");
            }
            Save("original",entry.before);Save("clean",entry.after);
        }
        Directory.Move(staging,dest);
        return $"Проверено {paths.Length}. Создано пар копий {queue.Count}. Оригиналы на месте. Папка {dest}";
    }
}
