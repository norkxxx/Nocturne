using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Threading.Tasks;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;

namespace Nocturne
{
    public partial class Plugin
    {
        static bool fittedHashFound;
        static bool IconHashCall(CodeInstruction ins)=>
            (ins.opcode==OpCodes.Callvirt || ins.opcode==OpCodes.Call) &&
            ins.operand is MethodInfo m && m.Name=="GetHashSum" && m.ReturnType==typeof(int) &&
            !m.IsStatic && m.GetParameters().Length==0 && typeof(Item).IsAssignableFrom(m.DeclaringType);

        // Only change the lookup key inside ItemIconCreator. GetHashSum is also
        // used by inventory and preset matching and must stay untouched elsewhere.
        static IEnumerable<CodeInstruction> FitCacheLookup(IEnumerable<CodeInstruction> code)
        {
            var key=AccessTools.Method(typeof(Plugin),nameof(FitIconKey));
            foreach(var ins in code){
                yield return ins;
                if(!IconHashCall(ins))continue;
                fittedHashFound=true;
                yield return new CodeInstruction(OpCodes.Ldarg_1);
                yield return new CodeInstruction(OpCodes.Call,key);
            }
        }

        // If a game build outsources the hash calculation, use its own async
        // renderer and memory cache without writing over a standard disk sprite.
        static MethodInfo fillSprite;
        static FieldInfo memoryIndex;
        static bool FitMemoryIcon(ItemIconCreator __instance,Item __0,IntVec2 __1,bool __2,ref ItemIcon __result)
        {
            if(!Ready || !(__0 is Weapon gun))return true;
            try{
                var fit=app.ReadIconFit(gun);
                if(fit==null || !(memoryIndex.GetValue(__instance) is Dictionary<int,ItemIcon> cache))return true;
                // GetItemIcon takes an IN pixel size. Keep EFT's scale factor, including
                // scaled previews. Never pass the number of grid cells to the renderer.
                var size=__1;
                if(size.X<32 || size.Y<32)
                    size=EFT.UI.DragAndDrop.ItemViewFactory.GetCellPixelSize(gun.CalculateCellSize());
                if(size.X<1 || size.Y<1)return true;
                int key=unchecked((fit.CacheKey(gun.GetHashSum())*397 ^ size.X)*397 ^ size.Y);
                if(!cache.TryGetValue(key,out var icon) || (__2 && icon.Sprite)){
                    var fresh=new ItemIcon(key);
                    var work=fillSprite.Invoke(__instance,new object[]{fresh,gun,size,false,false}) as Task;
                    if(work==null || work.IsCanceled || work.IsFaulted)return true;
                    cache[key]=icon=fresh;
                    _=CheckFitJob(work,cache,key,fresh);
                }
                __result=icon;return false;
            }catch(Exception e){app.Logger.LogWarning("Twisted / icon fallback "+e.Message);return true;}
        }
        static async Task CheckFitJob(Task work,Dictionary<int,ItemIcon> cache,int key,ItemIcon row)
        {
            try{await work;}
            catch(Exception e){if(app!=null)app.Logger.LogWarning("Twisted / icon job "+e.Message);}
            if(!row.Sprite && cache.TryGetValue(key,out var live) && ReferenceEquals(live,row))cache.Remove(key);
        }
        void InitFitIcons()
        {
            try{
                var get=AccessTools.Method(typeof(ItemIconCreator),"GetItemIcon");
                Hook(typeof(ItemIconCreator),"RenderModel",nameof(WrapFitIcon));
                fittedHashFound=false;
                try{
                    patches.Patch(get,transpiler:new HarmonyMethod(typeof(Plugin),nameof(FitCacheLookup)));
                }catch(Exception e){
                    fittedHashFound=false;
                    Logger.LogWarning("Twisted / icon key "+e.Message);
                }
                if(!fittedHashFound){
                    fillSprite=AccessTools.Method(typeof(ItemIconCreator),"FillIconWithNewSpriteAsync");
                    memoryIndex=AccessTools.Field(typeof(ItemIconCreator),"_memoryCacheIndex");
                    if(fillSprite==null || memoryIndex==null)throw new MissingMethodException("ItemIconCreator / memory");
                    patches.Patch(get,prefix:new HarmonyMethod(typeof(Plugin),nameof(FitMemoryIcon)));
                    Logger.LogInfo("Twisted / using in-memory inventory thumbnails");
                }
            }catch(Exception e){
                brokenHooks.Add("Twisted / inventory icons");
                Logger.LogWarning("Twisted / inventory icon cache "+e.Message);
            }
        }
    }
}
