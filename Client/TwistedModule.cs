using System;
using EFT.InventoryLogic;
using UnityEngine;
namespace Nocturne
{
    // Optional adapter API for BepInEx plugins with bespoke behaviour.
    // These are runtime objects. Never write them to a profile or the host's inventory slots.
    public sealed class TwistedModule
    {
        public Weapon Weapon {get;}
        public Mod Instance {get;}
        public string TemplateId {get;}
        public Transform Anchor {get;}
        public int Index {get;}
        public int Parent {get;}
        public static event Action<TwistedModule> Mounted, Removing;
        internal TwistedModule(Weapon w,Mod m,Part part,Transform tr,int index){
            Weapon=w;Instance=m;TemplateId=part.tpl;Anchor=tr;Index=index;Parent=part.parent;
        }
        internal void Notify(bool adding){
            var callback=adding?Mounted:Removing;
            if(callback==null)return;
            foreach(Action<TwistedModule> handler in callback.GetInvocationList()){
                try{handler(this);}catch(Exception e){Debug.LogWarning("NOCTURNE / module "+TemplateId+": "+e.Message);}
            }
        }
    }
}
