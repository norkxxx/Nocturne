using System.Runtime.CompilerServices;
using EFT;
using EFT.InventoryLogic;
using EFT.InputSystem;
using UnityEngine;
using Palette=EFT.InventoryLogic.ThermalVisionComponent.SelectablePalette;

public class RampTexPalletteConnector{public Palette SelectablePalette;public Texture Texture;}
public class MaskDescription{
    public float MaskSize=.68f;
    public Texture Mask,ThermalMaskTexture,AnvisMaskTexture,BinocularMaskTexture,GasMaskTexture,OldMonocularMaskTexture;
}
public class ValuesCoefs{public float MainTexColorCoef,MinimumTemperatureValue,RampShift;}
public class ThermalVisionUtilities{
    public Palette CurrentRampPalette=Palette.BlackHot;
    public ValuesCoefs ValuesCoefs=new();
    public MaskDescription MaskDescription=new();
    public object NoiseParameters;
    public float DepthFade;
    public List<RampTexPalletteConnector> RampTexPalletteConnectors=new();
}
public class ThermalVision:MonoBehaviour{
    public bool On,InProcessSwitching;
    public bool IsNoisy=true,IsFpsStuck=true,IsMotionBlurred=true,IsGlitch=true,IsPixelated=true;
    public float ChromaticAberrationThermalShift=.3f;
    public ThermalVisionUtilities ThermalVisionUtilities=new();
    public int switches,updates;
    public ThermalVision(){
        var t=new Texture2D(256,2,TextureFormat.RGBA32,false,true);
        t.SetPixels32(Enumerable.Range(0,512).Select(x=>new Color32((byte)x,(byte)x,(byte)x,255)).ToArray());
        ThermalVisionUtilities.RampTexPalletteConnectors.Add(new(){Texture=t,SelectablePalette=Palette.WhiteHot});
    }
    public void Switch(bool on){On=on;switches++;}
    public void FastForwardSwitch()=>InProcessSwitching=false;
    public void SetMask(NightVisionComponent.EMask mask){}
    public void SetMaterialProperties()=>updates++;
}
namespace Comfort.Common{static class Singleton<T>{public static T Instance;public static bool Instantiated=>Instance!=null;}}
namespace EFT.InputSystem{
    public enum ECommand{ToggleGoggles,Other}
    public class InputNode{public enum ETranslateResult{Ignore,Block,BlockAll}}
}
namespace EFT.InventoryLogic{
    public enum EquipmentSlot{Headwear}
    public class ThermalVisionTemplate{public float MainTexColorCoef=.02f,MinimumTemperatureValue=.15f,RampShift=.04f,DepthFade=.00015f;}
    public class Item{public string StringTemplateId;public object Template;public List<object> Components=new();}
    public class CompoundItem:Item{public Slot[] Slots;}
    public class Slot{public string ID;public Item ContainedItem;}
    public class Inventory {public Equipment Equipment=new();}
    public class Equipment{public Slot Head=new();public Slot GetSlot(EquipmentSlot slot)=>Head;}
    public class TogglableComponent{public bool On;public void ForceToggle(bool target)=>On=target;}
    public class NightVisionComponent{public Item Item;public TogglableComponent Togglable=new();public enum EMask{Thermal,Anvis,Binocular}}
    public class ThermalVisionComponent{
        public enum SelectablePalette{Fusion,Rainbow,WhiteHot,BlackHot}
        public TogglableComponent Togglable=new();public Item Item;
    }
}
namespace EFT{
    public enum EPointOfView{FirstPerson,ThirdPerson,FreeCamera}
    public class Observer{public ThermalVisionComponent Component;}
    public class HideoutPlayer:Player{

        public int nativeToggles;
        [MethodImpl(MethodImplOptions.NoInlining)]public void ToggleNightVision()=>nativeToggles++;
    }
    public class HideoutPlayerOwner:MonoBehaviour{
        public bool FirstPersonMode=true;
        public HideoutPlayer HideoutPlayer;
        [MethodImpl(MethodImplOptions.NoInlining)]public void Init(){}
        [MethodImpl(MethodImplOptions.NoInlining)]public InputNode.ETranslateResult TranslateCommand(ECommand command)=>InputNode.ETranslateResult.Ignore;
    }
}
public class HideoutGameWorld:GameWorld{}
