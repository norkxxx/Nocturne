using System;
using Comfort.Common;
using EFT;
using EFT.InputSystem;
using EFT.InventoryLogic;
using EFT.Settings;
using EFT.Settings.Control;
using UnityEngine;

namespace Nocturne
{
    // Match exact chords in the active EFT configuration without editing it.
    // Called on first use and modified N, never while scanning the scene.
    internal static class Q4Shortcut
    {
        internal static KeyCode Resolve(bool preferAlt)
        {
            bool ctrl=false,alt=false;
            void Check(InputSource source)
            {
                var keys=source?.keyCode;
                if(keys==null || keys.Count!=2 || !keys.Contains(KeyCode.N))return;
                ctrl|=keys.Contains(KeyCode.LeftControl);
                alt|=keys.Contains(KeyCode.LeftAlt);
            }
            void Group(KeyGroup group)
            {
                if(group?.variants==null)return;
                foreach(var input in group.variants)Check(input);
            }
            var control=Singleton<SettingsManager>.Instantiated?Singleton<SettingsManager>.Instance?.Control?.Settings:null;
            if(control!=null){
                var all=control.GetAllKeyBindings();
                if(all!=null)foreach(var group in all)Group(group);
                var reserved=ControlSettingsGroup.ReservedKeys;
                if(reserved!=null)foreach(var group in reserved)Group(group);
                var axes=control.UserAxisBindings?.Value;
                if(axes!=null)foreach(var axis in axes){
                    if(axis?.pairs==null)continue;
                    foreach(var pair in axis.pairs){Check(pair?.positive);Check(pair?.negative);}
                }
            }
            if(!ctrl && (!preferAlt || alt))return KeyCode.LeftControl;
            return !alt?KeyCode.LeftAlt:KeyCode.None;
        }
    }

    public partial class Plugin
    {
        Q4Unit modeUnit;
        bool nightRequested,preferAltLast;
        KeyCode modeModifier;
        int nKeyFrame=-1,nUpFrame=-2;
        bool nCaptured;

        void SelectShortcut()
        {
            preferAltLast=q4PreferAlt.Value;
            KeyCode before=modeModifier;
            try{modeModifier=Q4Shortcut.Resolve(preferAltLast);}
            catch(Exception e){
                modeModifier=preferAltLast?KeyCode.LeftAlt:KeyCode.LeftControl;
                Logger.LogWarning("NOCTURNE / Q4 key check unavailable "+e.Message);
            }
            if(before==modeModifier)return;
            if(modeModifier==KeyCode.None)Logger.LogInfo("NOCTURNE / Q4 shortcut busy (Ctrl+N, Alt+N)");
            else Logger.LogInfo("NOCTURNE / Q4 shortcut "+modeModifier+"+N");
        }
        void SelectDevice(Q4Unit unit)
        {
            if(ReferenceEquals(unit,modeUnit)){
                if(unit!=null && preferAltLast!=q4PreferAlt.Value)SelectShortcut();
                return;
            }
            modeUnit=unit;
            rawPress=nightRequested=nCaptured=false;
            rawUp=-1;
            nUpFrame=-2;
            if(unit!=null)SelectShortcut();
        }
        // A modified N can generate ToggleGoggles on press or on release,
        // or no EFT command at all. The owner hooks and LateUpdate converge
        // here. Never flip the physical switch to change the optical channel.
        bool ModeKey(Q4Unit unit)
        {
            SelectDevice(unit);
            if(unit==null)return false;
            int frame=Time.frameCount;
            if(Input.GetKeyDown(KeyCode.N) && nKeyFrame!=frame){
                nKeyFrame=frame;
                nCaptured=false;
                nUpFrame=-2;
                bool ctrl=Input.GetKey(KeyCode.LeftControl),alt=Input.GetKey(KeyCode.LeftAlt);
                if(ctrl==alt || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ||
                   Input.GetKey(KeyCode.RightControl) || Input.GetKey(KeyCode.RightAlt) ||
                   !ModeInputAllowed())return false;
                SelectShortcut();
                if(modeModifier!=(ctrl?KeyCode.LeftControl:KeyCode.LeftAlt))return false;
                nCaptured=true;
                if(unit.On)nightRequested=!nightRequested;
            }
            if(nCaptured && (Input.GetKeyUp(KeyCode.N) || (!Input.GetKey(KeyCode.N) && nKeyFrame!=frame))){
                nCaptured=false;
                nUpFrame=frame;
            }
            return nCaptured || nUpFrame==frame;
        }
        static bool RaidKey(Player player)
        {
            if(!Active || !player || player!=local || player.IsInventoryOpened ||
                player.HealthController?.IsAlive!=true)return false;
            try{return app.ModeKey(CurrentUnit(player,true));}
            catch(Exception e){app.Logger.LogWarning("NOCTURNE / Q4 key "+e);return false;}
        }
        static bool RaidCommand(EftGamePlayerOwner __instance,ECommand __0,ref InputNode.ETranslateResult __result)
        {
            if(__0!=ECommand.ToggleGoggles || !__instance || !RaidKey(__instance.Player))return true;
            __result=InputNode.ETranslateResult.Block;
            return false;
        }
        static bool RaidToggle(Player __instance)=>!RaidKey(__instance);
    }
}
