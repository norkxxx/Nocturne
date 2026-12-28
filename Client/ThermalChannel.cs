using System;
using System.Collections.Generic;
using EFT.InventoryLogic;
using UnityEngine;
using Palette = EFT.InventoryLogic.ThermalVisionComponent.SelectablePalette;
using HeatCamera = global::ThermalVision;

namespace Nocturne
{
    // EFT supplies the temperature buffer, materials, depth test and heat pass.
    // The only pixels we retone are the small WhiteHot lookup texture. Never
    // colourise the RGB scene or replace textures shared with other devices.
    internal sealed class ThermalChannel
    {
        HeatCamera effect;
        ThermalVisionUtilities previous, own;
        bool noisy, slow, blurred, glitch, pixel, previouslyEnabled;
        float aberration;
        Texture reference;
        Texture2D ramp;
        Color32[] samples, output;
        internal bool Reverse=true;
        bool appliedReverse;
        internal int Floor=38;
        int appliedFloor;
        internal float Level { get; private set; }=1;
        internal bool Active=>effect && effect.enabled && effect.On && ReferenceEquals(effect.ThermalVisionUtilities,own);

        static MaskDescription WideMask(MaskDescription m)=>new MaskDescription{
            MaskSize=5,Mask=m.ThermalMaskTexture?m.ThermalMaskTexture:m.Mask,
            ThermalMaskTexture=m.ThermalMaskTexture,AnvisMaskTexture=m.AnvisMaskTexture,
            BinocularMaskTexture=m.BinocularMaskTexture,GasMaskTexture=m.GasMaskTexture,
            OldMonocularMaskTexture=m.OldMonocularMaskTexture
        };

        // Read a downsampled copy once per native palette, including non-readable
        // game textures. Preserve its orientation, dynamic range and alpha.
        void PrepareRamp(Texture source)
        {
            if(ramp && ReferenceEquals(reference,source))return;
            int w=source && source.height>source.width?2:256,h=w==2?256:2;
            if(ramp)UnityEngine.Object.Destroy(ramp);
            ramp=new Texture2D(w,h,TextureFormat.RGBA32,false,true){
                name="NOCTURNE / Q4 WhiteHot",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
            };
            samples=null;
            if(source){
                var old=RenderTexture.active;
                RenderTexture rt=null;
                try{
                    rt=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
                    Graphics.Blit(source,rt);
                    RenderTexture.active=rt;
                    ramp.ReadPixels(new Rect(0,0,w,h),0,0,false);
                    samples=ramp.GetPixels32();
                }catch(Exception e){Debug.LogWarning("NOCTURNE / Q4 using linear thermal palette: "+e.Message);}
                finally{
                    RenderTexture.active=old;
                    if(rt)RenderTexture.ReleaseTemporary(rt);
                }
            }
            if(samples==null || samples.Length!=w*h){
                samples=new Color32[w*h];
                for(int i=0;i<samples.Length;i++){
                    byte gray=(byte)(w==2?i/2:i%256);
                    samples[i]=new Color32(gray,gray,gray,255);
                }
            }
            output=new Color32[samples.Length];
            reference=source;
        }
        void Retone(float level)
        {
            // In the 4.1.7 hideout the stock ramp renders the cold background
            // near white. Invert native luminance before the gain curve and
            // give highlights headroom in linear RGB. Leave alpha unchanged.
            appliedReverse=Reverse;
            appliedFloor=Floor;
            for(int i=0;i<samples.Length;i++){
                var c=samples[i];
                float x=(.2126f*c.r+.7152f*c.g+.0722f*c.b)/255f;
                if(Reverse)x=1f-x;
                // Keep a visible cold reference even when EFT compresses the
                // entire room into the last few LUT entries. A soft toe lifts
                // low contrast surfaces without sending highlights to white.
                x=Mathf.Clamp(x,0f,1f);
                // Preserve the very first cold steps while restoring a
                // steeper, darker midrange in bright interiors.
                float lifted=.76f*x*x+.24f*((float)Math.Sqrt(x+.0025f)-.05f)/.9512492f;
                float tone=lifted*level/(1f+(level-1f)*lifted);
                byte y=(byte)Mathf.Clamp(Mathf.RoundToInt(Floor+(220-Floor)*tone),Floor,220);
                output[i]=new Color32(y,y,y,c.a);
            }
            ramp.SetPixels32(output);
            ramp.Apply(false,false);
            Level=level;
        }
        internal bool Bind(HeatCamera heat,ThermalVisionTemplate template)
        {
            if(!heat || heat.ThermalVisionUtilities==null)return false;
            if(effect==heat && ReferenceEquals(heat.ThermalVisionUtilities,own)){
                if(!heat.enabled){heat.enabled=true;if(heat.On)heat.SetMaterialProperties();}
                return true;
            }
            Restore(false);
            var original=heat.ThermalVisionUtilities;
            if(original.MaskDescription==null || original.ValuesCoefs==null)return false;
            var connectors=new List<RampTexPalletteConnector>();
            Texture white=null;
            var custom=new RampTexPalletteConnector{SelectablePalette=Palette.WhiteHot};
            bool assigned=false;
            if(original.RampTexPalletteConnectors!=null)
                foreach(var c in original.RampTexPalletteConnectors){
                    if(c!=null && c.SelectablePalette==Palette.WhiteHot){
                        white=c.Texture;
                        connectors.Add(custom);
                        assigned=true;
                    }else connectors.Add(c);
                }
            PrepareRamp(white);
            Retone(1);
            custom.Texture=ramp;
            if(!assigned)connectors.Add(custom);
            var values=original.ValuesCoefs;
            own=new ThermalVisionUtilities{
                CurrentRampPalette=Palette.WhiteHot,
                ValuesCoefs=new ValuesCoefs{
                    MainTexColorCoef=template?.MainTexColorCoef??values.MainTexColorCoef,
                    MinimumTemperatureValue=template?.MinimumTemperatureValue??values.MinimumTemperatureValue,
                    RampShift=template?.RampShift??values.RampShift
                },
                DepthFade=template?.DepthFade??original.DepthFade,MaskDescription=WideMask(original.MaskDescription),
                NoiseParameters=original.NoiseParameters,RampTexPalletteConnectors=connectors
            };
            effect=heat;
            previous=original;
            noisy=heat.IsNoisy;slow=heat.IsFpsStuck;blurred=heat.IsMotionBlurred;
            glitch=heat.IsGlitch;pixel=heat.IsPixelated;aberration=heat.ChromaticAberrationThermalShift;
            previouslyEnabled=heat.enabled;
            heat.ThermalVisionUtilities=own;
            if(!previouslyEnabled)heat.enabled=true;
            heat.IsNoisy=heat.IsFpsStuck=heat.IsMotionBlurred=heat.IsGlitch=heat.IsPixelated=false;
            heat.ChromaticAberrationThermalShift=0;
            heat.SetMask(NightVisionComponent.EMask.Thermal);
            if(heat.On)heat.SetMaterialProperties();
            return true;
        }
        internal void Gain(float value)
        {
            if(!Active)return;
            if(appliedReverse!=Reverse || appliedFloor!=Floor || Mathf.Abs(value-Level)>.005f || (value==1 && Level!=1))Retone(value);
        }
        internal void Restore(bool stop)
        {
            var old=effect;
            effect=null;
            if(old && ReferenceEquals(old.ThermalVisionUtilities,own)){
                try{
                    if(stop){
                        if(old.InProcessSwitching)old.FastForwardSwitch();
                        if(old.On)old.Switch(false);
                        if(old.InProcessSwitching)old.FastForwardSwitch();
                    }
                }finally{
                    old.ThermalVisionUtilities=previous;
                    old.IsNoisy=noisy;old.IsFpsStuck=slow;old.IsMotionBlurred=blurred;
                    old.IsGlitch=glitch;old.IsPixelated=pixel;
                    old.ChromaticAberrationThermalShift=aberration;
                    if(stop && !previouslyEnabled)old.enabled=false;
                    if(old.On)old.SetMaterialProperties();
                }
            }
            previous=own=null;
            Level=1;
        }
        internal void Dispose()
        {
            Restore(true);
            if(ramp)UnityEngine.Object.Destroy(ramp);
            ramp=null;reference=null;samples=output=null;
        }
    }
}
