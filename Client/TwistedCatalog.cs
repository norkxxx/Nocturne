using System;
using System.IO;
using System.Text;
using System.Linq;
using EFT.InventoryLogic;
namespace Nocturne
{
    public partial class Plugin
    {
        static string Device(Entry e){
            var t=e.mod;
            if(e.kind==4)return e.grenade?"Grenade":"Ammo";
            if(e.kind==7)return "Launcher";
            if(e.kind==0)return "Barrel";
            if(e.kind==5)return "Feed";
            if(t is BipodTemplate)return "Prone recoil";
            if(t is ThermalVisionTemplate)return "Thermal";
            if(t is NightVisionTemplate)return "NV";
            if(t is SightModTemplate)return "Sight";
            if(t is LightLaserTemplate)return "Laser";
            if(t is TacticalComboTemplate)return "Light + laser";
            if(t is FlashlightTemplate)return "Light";
            if(t is SilencerTemplate)return "Suppression";
            if(t is MuzzleModTemplate)return "Muzzle";
            if(t is MountTemplate)return "Mount";
            if(t.Accuracy==0&&t.Ergonomics==0&&t.Recoil==0&&t.Velocity==0)return "Adapter";
            return "Modifiers";
        }
        void ReportCatalog(){
            try{
                var dir=Path.Combine(Folder,"Twisted");Directory.CreateDirectory(dir);
                string target=Path.Combine(dir,"Catalog.tsv");
                string Cell(string name){
                    var v=(name??"").Replace('\t',' ').Replace('\n',' ').Replace('\r',' ').Trim();
                    return v.Length>0&&"=@+-".Contains(v[0])?"'"+v:v;
                }
                var table=new StringBuilder("Template\tCategory\tClass\tHandler\tCapacity\tErgo\tRecoil\tAccuracy\tVelocity\tName\r\n");
                foreach(var e in library){
                    var m=e.mod;
                    table.AppendLine(string.Join("\t",e.tpl,BenchEn[e.kind],Cell(m?.GetType().Name??"AmmoTemplate"),Device(e),
                    e.capacity,m?.Ergonomics??0,m?.Recoil??0,m?.Accuracy??0,m?.Velocity??0,Cell(e.name)));
                }
                File.WriteAllText(target,table.ToString(),new UTF8Encoding(true));
                note=Text("Выгружено  ","Exported  ")+library.Count+"    /    BepInEx/config/Nocturne/Twisted/Catalog.tsv";
            }catch(Exception e){note=e.Message;}
        }
    }
}
