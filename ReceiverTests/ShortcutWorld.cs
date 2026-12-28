using System.Runtime.CompilerServices;
using EFT.InputSystem;
using UnityEngine;

namespace UnityEngine
{
    public enum KeyCode{None,N,LeftAlt,RightAlt,LeftControl,RightControl,LeftShift,RightShift,T}
    public static class Input
    {
        static HashSet<KeyCode> last=new(),now=new();
        public static void Keys(params KeyCode[] held){Time.frameCount++;last=now;now=new(held);}
        public static bool GetKey(KeyCode key)=>now.Contains(key);
        public static bool GetKeyDown(KeyCode key)=>GetKey(key)&&!last.Contains(key);
        public static bool GetKeyUp(KeyCode key)=>!GetKey(key)&&last.Contains(key);
    }
}
namespace EFT.InputSystem
{
    public class KeyGroup{public List<InputSource> variants=new();}
    public class InputSource{public List<KeyCode> keyCode=new();}
    public class AxisGroup{
        public List<AxisPair> pairs=new();
        public class AxisPair{public InputSource positive,negative;}
    }
}
namespace EFT.Settings
{
    public class SettingsManager
    {
        public class Wrapper{public Control.ControlSettingsGroup Settings=new();}
        public Wrapper Control=new();
    }
}
namespace EFT.Settings.Control
{
    public class ControlSettingsGroup
    {
        public static IReadOnlyList<KeyGroup> ReservedKeys;
        public KeyGroup[] keys=Array.Empty<KeyGroup>();
        public KeyGroup[] GetAllKeyBindings()=>keys;
        public class Axes{public List<AxisGroup> Value=new();}
        public Axes UserAxisBindings=new();
    }
}
namespace EFT
{
    public class ItemFactory{public Dictionary<string,object> ItemTemplates=new();}
    public class EftGamePlayerOwner:MonoBehaviour
    {
        public Player Player;
        [MethodImpl(MethodImplOptions.NoInlining)]
        public InputNode.ETranslateResult TranslateCommand(ECommand command)=>InputNode.ETranslateResult.Ignore;
    }
}
namespace EFT.InventoryLogic
{
    public class NightVisionTemplate
    {
        public float Intensity,NoiseIntensity,NoiseScale;
        public Color32 Color;
        public NightVisionComponent.EMask Mask;
    }
}
