using System.Text;
using System.Text.Json;
using Nocturne;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables;
using Path=System.IO.Path;

internal static class ModelAudit
{
    internal static void Run(Action<bool,string> check){
        var dir=Path.Combine(Path.GetTempPath(),"Nocturne-Models-"+Guid.NewGuid().ToString("N"));
        MongoId pmc=new(),body=new(),tube=new(),stock=new(),mag=new(),round=new(),category=new();
        TemplateItem Template(MongoId tpl,string? slot=null)=>new(){Id=tpl,Parent=category,Properties=new(){
            WeapClass=tpl==body?"assaultRifle":null,Slots=slot==null?[]:[new Slot{Name=slot}]}};
        var source=Template(body);
        source.Properties!.Slots=[new Slot{Name="mod_magazine"},new Slot{Name="mod_stock"}];
        var db=new TemplateTable{Character=default!,CustomisationStorage=default!,Prestige=default!,Quests=default!,RepeatableQuests=default!,Customization=default!,Dialogue=default!,Profiles=default!,Prices=new(),DefaultEquipmentPresets=default!,Achievements=default!,CustomAchievements=default!,LocationServices=default!,Items=new(){[body]=source,[stock]=Template(stock),[tube]=Template(tube,"mod_stock"),[mag]=Template(mag),[round]=Template(round)},
            Handbook=new(){Categories=[],Items=[new HandbookItem{Id=body,ParentId=category,Price=25000}]}};
        MongoId spare=new(),foreign=new(),special=new(),rifle=new(),fixedMag=new();
        Slot SlotOf(string name,params MongoId[] ids)=>new(){Name=name,Properties=new(){Filters=[new SlotFilter{Filter=ids.ToHashSet()}]}};
        TemplateItem Box(MongoId id,params MongoId[] ammo)=>new(){Id=id,Parent=BaseClasses.MAGAZINE,Properties=new(){
            Slots=[],Cartridges=[SlotOf("cartridges",ammo)]}};
        foreach(var ammo in new[]{round,special,rifle})
            db.Items[ammo]=new(){Id=ammo,Parent=BaseClasses.AMMO,Properties=new(){Caliber=ammo==rifle?"Caliber556":"Caliber50"}};
        db.Items[mag]=Box(mag,round);
        db.Items[spare]=Box(spare,special);
        db.Items[foreign]=Box(foreign,rifle);
        db.Items[fixedMag]=Box(fixedMag,round);
        db.Items[fixedMag].Properties!.IsMagazineForStationaryWeapon=true;
        var donor=source.Properties!;
        donor.AmmoCaliber="Caliber556";donor.DefAmmo=rifle;
        donor.Slots=[SlotOf("mod_magazine",foreign),new Slot{Name="mod_stock"}];
        donor.Chambers=[SlotOf("patron_in_weapon",rifle)];
        Item Make(MongoId tpl,Item? parent=null,string? slot=null)=>new(){Id=new MongoId(),Template=tpl,ParentId=parent?.Id.ToString(),SlotId=slot};
        var w=Make(body);var duplicate=Make(body);var adapter=Make(tube,w,"mod_stock");
        var cqr=Make(stock,adapter,"mod_stock");var box=Make(mag,w,"mod_magazine");
        List<Item> inv=[w,cqr,box,adapter,Make(round,box,"cartridges"),duplicate];
        string Enc(string s)=>Convert.ToBase64String(Encoding.UTF8.GetBytes(s));
        var layout=$"mod_magazine:{mag}\nmod_stock:{tube}\nmod_stock:{tube}/mod_stock:{stock}";
        string Send(ModelRequest req)=>ModelBook.Queue(req,pmc.ToString(),inv,db,dir);
        var req=new ModelRequest(w.Id.ToString(),Enc("Гром-50"),Enc(layout));
        try{
            check(Send(req with{Gun=new MongoId().ToString()})==ModelBook.Error,"not owned");
            check(Send(req with{Gun=cqr.Id.ToString()})==ModelBook.Error,"not a gun");
            check(Send(req with{Encoded=Enc("<size=99>")})==ModelBook.Error,"unsafe name");
            check(Send(req with{Layout=Enc("changed")})==ModelBook.Changed,"different layout");
            var result=Send(req);
            var id=JsonDocument.Parse(result).RootElement.GetProperty("id").GetString()!;
            check(result==Send(req)&&Directory.GetFiles(dir).Length==1,"idempotent registration");
            check(w.Template==body&&duplicate.Template==body,"no live swap");
            var model=ModelBook.Read(Directory.GetFiles(dir).Single());
            var feed=model.Feed!;
            check(feed.Caliber=="Caliber50" && feed.Magazine==mag.ToString() && feed.DefaultAmmo==round.ToString(),"feed persisted in JSON");
            check(feed.Magazines.ToHashSet().SetEquals([mag.ToString(),spare.ToString()])&&
                feed.Rounds.ToHashSet().SetEquals([round.ToString(),special.ToString()]),"accept mod spare, exclude wrong caliber and stationary");
            var file=Directory.GetFiles(dir).Single();
            File.WriteAllText(file,JsonSerializer.Serialize(model with{Feed=null}));
            var migrated=ModelBook.LoadWithFeed(file,db);
            check(migrated.Feed?.Wire()==feed.Wire() && ModelBook.Read(file).Feed?.Wire()==feed.Wire(),"legacy migration from empty magazine");
            var extension=new MongoId();
            db.Items[extension]=Box(extension,round);
            check(ModelBook.LoadWithFeed(file,db).Feed!.Magazines.Contains(extension.ToString()),"new magazine mod discovered on next load");
            db.Items.Remove(extension);
            db.Items[mag]=Box(mag,round,rifle);
            check(ModelFeed.Resolve(model with{Feed=null},db,w,inv)?.Caliber=="Caliber50","loaded round beats multi-caliber donor");
            check(ModelFeed.Resolve(model,db)?.Caliber=="Caliber50","remove magazine and reload saved caliber");
            db.Items[mag]=Box(mag,round);
            ModelBook.LoadWithFeed(file,db);
            check(model.Name=="Гром-50"&&model.Id==id&&model.Parts.Length==3,"localized name and layout");
            check(Send(req with{Gun=duplicate.Id.ToString(),Layout=""})==ModelBook.Taken,"unique labels");
            var preset=ModelBook.Standard(model);var def=ModelBook.Definition(model,db);
            check(preset.Id!=preset.Parent&&preset.Parent==preset.Items[0].Id&&preset.Items.Count==4&&preset.Encyclopedia==id&&preset.Items[0].Template==id,"real preset");
            check(preset.Items.Single(x=>x.Template==stock).ParentId==preset.Items.Single(x=>x.Template==tube).Id.ToString(),"nested slots");
            check(def.AddToWeaponShelf==true,"hideout weapon rack");
            check(def.AddToHandbook&&def.HandbookParentId==category.ToString()&&def.HandbookPriceRoubles==25000,"same category and price");
            check(def.Locales["ru"].Name==model.Name&&def.Locales["en"].ShortName==model.Name,"full and short localization");
            check(!ModelBook.Bind(model,pmc.ToString(),inv,db),"never assign missing template");
            db.Items[id]=source with{Id=id};
            ModelOfferAudit.Run(check,model,db,w,inv);
            check(!ModelBook.Bind(model,new MongoId().ToString(),inv,db),"foreign profile");
            check(!ModelBook.Bind(model,pmc.ToString(),inv.Where(x=>x!=box).ToList(),db),"changed before restart");
            check(ModelBook.Bind(model,pmc.ToString(),inv,db)&&w.Template==id&&duplicate.Template==body,"only named gun changes");
            check(!ModelBook.Bind(model,pmc.ToString(),inv,db),"only once");
            check(Send(req with{Encoded=Enc("Rook 2")})==result&&ModelBook.Read(Directory.GetFiles(dir).Single()).Name=="Rook 2","stable ID on rename");
        }finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
    }
}
