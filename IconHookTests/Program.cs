using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;

namespace EFT.UI.DragAndDrop {
    public static class ItemViewFactory {
        public static IntVec2 GetCellPixelSize(IntVec2 cells)=>new IntVec2{X=cells.X*63-3,Y=cells.Y*63-3};
    }
}
namespace EFT {
    public struct IntVec2 { public int X,Y; }
    public sealed class ItemIcon(int key) { public int Key=key;public bool Sprite; }
    public class FakeCreator {
        public Dictionary<int,ItemIcon> _memoryCacheIndex=new();
        public int Captures,Pixels;
        public Task FillIconWithNewSpriteAsync(ItemIcon icon,Item item,IntVec2 size,bool save,bool zero) {
            Pixels=size.X;
            if(save || zero || !((size.X==312 && size.Y==186)||(size.X==624 && size.Y==372)))throw new InvalidOperationException("Bad render request");
            icon.Sprite=true;Captures++;return Task.CompletedTask;
        }
    }
    public sealed class ItemIconCreator:FakeCreator {
        [MethodImpl(MethodImplOptions.NoInlining)]
        public ItemIcon GetItemIcon(Item item,in IntVec2 size,bool force) {

#if MEMORY
            int key=123;
#else
            int key=item.GetHashSum();
#endif
            if(force||!_memoryCacheIndex.TryGetValue(key,out var icon)){
                icon=new ItemIcon(key){Sprite=true};
                _memoryCacheIndex[key]=icon;Captures++;
            }
            return icon;
        }
    }
}
namespace EFT.InventoryLogic {
    public class Item { public virtual int GetHashSum()=>123; }
    public sealed class Weapon:Item {
        public int Move;
        public IntVec2 CalculateCellSize()=>new IntVec2{X=5,Y=3};
    }
}
namespace Nocturne {
    public partial class Plugin {
        readonly Harmony patches=new Harmony("Nocturne.test.icon");
        static readonly Plugin app=new Plugin();
        static bool Ready=true;
        readonly List<string> brokenHooks=new();
        class Log {
            public void LogWarning(string message)=>throw new Exception(message);
            public void LogInfo(string message)=>Console.WriteLine(message);
        }
        readonly Log Logger=new Log();
        void Hook(Type t,string name,string prefix){}
        static void WrapFitIcon(){}
        sealed record Fit(int Move) { public int CacheKey(int original)=>original+Move; }
        Fit ReadIconFit(Item i)=>i is Weapon w && w.Move!=0 ? new Fit(w.Move):null;
        static int FitIconKey(int original,Item item)=>Ready?app.ReadIconFit(item)?.CacheKey(original)??original:original;
        static void Main(){
            app.InitFitIcons();
            var creator=new ItemIconCreator();
            var a=new Weapon{Move=42};
            var b=new Weapon();
            ItemIcon Get(Weapon w,bool force=false) {
                var size=new IntVec2{X=312,Y=186};
                var icon=creator.GetItemIcon(w,in size,force);
                if(size.X!=312 || size.Y!=186 || !icon.Sprite)throw new Exception("size or sprite");
                return icon;
            }
            var plain=Get(b);
            var custom=Get(a);
            if(plain.Key!=123||custom.Key==123||Get(a)!=custom||Get(b)!=plain||creator.Captures!=2)throw new Exception("shared icon");
            if(Get(a,true)==custom || a.GetHashSum()!=123)throw new Exception("refresh or leaked hash");
            a.Move=21;
            if(Get(a).Key==custom.Key||Get(b)!=plain||creator.Captures!=4)throw new Exception("adjustment");
#if MEMORY
            var big=new IntVec2{X=624,Y=372};
            if(creator.GetItemIcon(a,in big,false).Key==Get(a).Key||creator.Pixels!=624)throw new Exception("scaled");
            var cells=a.CalculateCellSize();
            creator.GetItemIcon(a,in cells,true);
            if(creator.Pixels!=312 || cells.X!=5)throw new Exception("cell fallback");
#endif
            Ready=false;
            if(Get(a)!=plain)throw new Exception("disabled");
#if MEMORY
            if(fittedHashFound)throw new Exception("expected memory mode");
#else
            if(!fittedHashFound)throw new Exception("expected direct mode");
#endif
            Console.WriteLine("Harmony thumbnail hook passed. Simulated ItemIconCreator, both weapon IDs, forced refresh, saved change and global switch.");
        }
    }
}
