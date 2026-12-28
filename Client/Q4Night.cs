using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using UnityEngine;
using NightCamera=BSG.CameraEffects.NightVision;

namespace Nocturne
{
    // Use the active camera's night vision pass. The item stays a mounted
    // thermal device throughout, so inventory and raised/lowered state survive.
    internal sealed class Q4Night
    {
        const string Quad="5c0558060db834001b735271";
        NightCamera effect;
        bool previouslyEnabled, infrared;
        Color sensorTint;
        float intensity,noise,scale,maskSize,baseline;
        Color tint;
        Texture mask;
        internal bool Active=>effect && effect.On && effect.enabled;
        internal float Level {get;private set;}=1;
        internal void Enable(NightCamera camera,bool assist=false)
        {
            if(effect!=camera || infrared!=assist){
                infrared=assist;
                Restore(true);
                effect=camera;
                previouslyEnabled=camera.enabled;
                intensity=camera.Intensity;noise=camera.NoiseIntensity;scale=camera.NoiseScale;
                maskSize=camera.MaskSize;mask=camera.Mask;tint=camera.Color;
                var factory=Singleton<ItemFactory>.Instantiated?Singleton<ItemFactory>.Instance:null;
                NightVisionTemplate profile=null;
                if(factory?.ItemTemplates!=null && factory.ItemTemplates.TryGetValue(Quad,out var item))
                    profile=item as NightVisionTemplate;
                baseline=profile!=null && profile.Intensity>0?profile.Intensity:2.5f;
                if(!camera.enabled)camera.enabled=true;
                camera.Color=sensorTint=assist ? Color.white : profile!=null && profile.Color.g!=0?(Color)profile.Color:new Color(.37f,1f,.54f,1f);
                camera.Intensity=baseline*(assist?Q4Signal.IrBase:1f);
                camera.NoiseIntensity=profile==null?0:Mathf.Clamp(profile.NoiseIntensity,0,.03f);
                if(profile!=null && profile.NoiseScale>0)camera.NoiseScale=profile.NoiseScale;
                camera.MaskSize=5;
                camera.SetMask(profile?.Mask??NightVisionComponent.EMask.Anvis);
                camera.ApplySettings();
            }
            if(!camera.enabled)camera.enabled=true;
            if(camera.InProcessSwitching)camera.FastForwardSwitch();
            if(!camera.On){
                camera.Switch(true);
                if(camera.InProcessSwitching)camera.FastForwardSwitch();
                camera.ApplySettings();
            }
        }
        internal void Gain(float value)
        {
            if(!Active)return;
            float next=baseline*value;
            // Other camera observers can restore the stock green tint on a mode switch.
            if(effect.Color==sensorTint && Mathf.Abs(next-effect.Intensity)<.001f){Level=value;return;}
            effect.Color=sensorTint;
            Level=value;
            effect.Intensity=next;
            effect.ApplySettings();
        }
        internal void Restore(bool stop)
        {
            var old=effect;
            effect=null;
            Level=1;
            if(!old){mask=null;return;}
            try{
                if(stop){
                    if(old.InProcessSwitching)old.FastForwardSwitch();
                    if(old.On)old.Switch(false);
                    if(old.InProcessSwitching)old.FastForwardSwitch();
                }
            }finally{
                old.Color=tint;old.Intensity=intensity;
                old.NoiseIntensity=noise;old.NoiseScale=scale;
                old.Mask=mask;old.MaskSize=maskSize;mask=null;
                old.ApplySettings();
                if(stop && !previouslyEnabled)old.enabled=false;
            }
        }
    }
}
