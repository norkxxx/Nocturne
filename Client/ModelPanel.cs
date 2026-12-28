using System;
using EFT.UI;
using UnityEngine;
using UnityEngine.UI;
using static Nocturne.FitPanel;

namespace Nocturne
{
    internal sealed class ModelPanel : IDisposable
    {
        readonly RectTransform root,form;
        readonly Text status;
        readonly InputField input;
        readonly Button save;
        readonly Font font;
        internal ModelPanel(EditBuildScreen screen,bool ru,Action<string> submit,string current)
        {
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var parent=(RectTransform)screen.transform;
            root=Make(parent,"model name",42,299,170,31);
            root.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
            Face(root,new Color(.19f,.21f,.21f,.97f),Toggle);
            Caption(root,ru?"Имя модели":"Model name",3,1,164,29,14,TextAnchor.MiddleCenter);
            form=Make(root,"register model",0,35,348,171);
            Fill(form,new Color(.044f,.054f,.062f,.99f));
            Caption(form,ru?"НАЗВАНИЕ ОРУЖИЯ":"WEAPON NAME",12,5,275,23,13,TextAnchor.MiddleLeft);
            var exit=Make(form,"close",312,4,30,24);
            Face(exit,new Color(.21f,.23f,.23f),Toggle);
            Caption(exit,"×",0,0,30,24,18,TextAnchor.MiddleCenter);
            var field=Make(form,"label",12,34,324,33);
            var bg=Fill(field,new Color(.15f,.18f,.19f));
            var text=Caption(field,"",7,0,309,33,15,TextAnchor.MiddleLeft);
            var hint=Caption(field,ru?"До 36 символов":"Up to 36 characters",7,0,309,33,14,TextAnchor.MiddleLeft);
            hint.color=new Color(.64f,.68f,.70f);
            input=field.gameObject.AddComponent<InputField>();
            input.targetGraphic=bg;input.textComponent=text;input.placeholder=hint;
            input.characterLimit=36;input.lineType=InputField.LineType.SingleLine;
            if(!string.IsNullOrEmpty(current))input.text=current;
            input.navigation=new Navigation{mode=Navigation.Mode.None};
            Caption(form,ru?"Имя действует для всех копий модели.\nСборка сразу появится на барахолке.":
                "The name applies to every copy.\nThe full build appears on the flea market immediately.",
                12,69,326,37,12,TextAnchor.MiddleLeft);
            var ok=Make(form,"register",12,109,324,28);
            save=Face(ok,new Color(.42f,.37f,.24f),()=>submit(input.text)).GetComponent<Button>();
            Caption(ok,ru?"Записать в базу SPT":"Register in SPT",0,0,324,28,14,TextAnchor.MiddleCenter);
            status=Caption(form,"",12,138,326,29,12,TextAnchor.MiddleLeft);
            status.resizeTextForBestFit=true;status.resizeTextMinSize=10;status.resizeTextMaxSize=12;
            status.color=new Color(.95f,.8f,.55f);
            form.gameObject.SetActive(false);
        }
        Text Caption(RectTransform owner,string value,float x,float y,float w,float h,int px,TextAnchor alignment)
        {
            var label=Make(owner,"caption",x,y,w,h).gameObject.AddComponent<Text>();
            label.raycastTarget=false;label.font=font;label.fontSize=px;label.alignment=alignment;
            label.supportRichText=false;label.color=new Color(.94f,.94f,.9f);label.text=value;
            return label;
        }
        void Toggle()
        {
            if(!form)return;
            if(form.gameObject.activeSelf){input.DeactivateInputField();form.gameObject.SetActive(false);}
            else{root.SetAsLastSibling();form.gameObject.SetActive(true);input.ActivateInputField();}
        }
        internal void Status(string message,bool busy)
        {
            if(!root || !form)return;
            if(status.text!=(message??""))status.text=message??"";
            input.readOnly=busy;
            if(save.interactable==busy)save.interactable=!busy;
        }
        public void Dispose()
        {
            if(root){root.gameObject.SetActive(false);UnityEngine.Object.Destroy(root.gameObject);}
        }
    }
}
