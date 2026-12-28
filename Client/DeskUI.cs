using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nocturne
{
    public partial class Plugin
    {
        readonly Dictionary<int,GUIStyle> panelFonts=new Dictionary<int,GUIStyle>();
        readonly DeskCanvas panel=new DeskCanvas();
        bool needsPanel=true;
        int hoverPanel=-1;
        Region? sliding;
        void InvalidatePanel(){needsPanel=true;}
        void ClearPanel(){
            sliding=null;hoverPanel=-1;panel.Release();InvalidatePanel();
        }
        GUIStyle PanelFont(Stroke o)
        {
            int k=o.size*10+o.align+(o.bold?5:0);
            if(!panelFonts.TryGetValue(k,out var style)){
                style=new GUIStyle(GUI.skin.label){
                    wordWrap=false,richText=false,fontSize=o.size,clipping=TextClipping.Clip,
                    fontStyle=o.bold?FontStyle.Bold:FontStyle.Normal,padding=new RectOffset(0,0,0,0),
                    alignment=o.align==1?TextAnchor.MiddleCenter:o.align==2?TextAnchor.MiddleRight:TextAnchor.MiddleLeft
                };
                panelFonts[k]=style;
            }
            return style;
        }
        void PanelAction(ActionId action){
            switch(action){
                case ActionId.GiveKit:GiveKit();break;
                case ActionId.VerifyClothes:VerifyClothes();break;
                case ActionId.Report:ExportReport();break;
                case ActionId.Close:HideDesk();break;
                case ActionId.Tab:case ActionId.Flip:SwitchPage();break;
                case ActionId.Apply:ApplyDesk();break;
                case ActionId.Previous:PickWeapon(-1);break;
                case ActionId.Next:PickWeapon(1);break;
                case ActionId.Edit:EditFromPanel();break;
                case ActionId.Experiment:EditFromPanel(true);break;
                case ActionId.Catalog:
                    ru=desk.Ru;Index();ReportCatalog();desk.Feedback=note;break;
                case ActionId.Reset:ResetSweep();break;
                case ActionId.Alert:Listen(1);break;
                case ActionId.Sweep:Listen(2);break;
                case ActionId.Stop:Listen(0);break;
            }
        }
        void RenderDesk()
        {
            var matrix=GUI.matrix;var tint=GUI.color;var content=GUI.contentColor;int z=GUI.depth;
            try {
                var e=Event.current;
                if(e.type==EventType.Layout||e.type==EventType.Used)return;
                float scale=Mathf.Max(.1f,Mathf.Min(Screen.width*.95f/DeskCanvas.Width,Screen.height*.94f/DeskCanvas.Height,1.75f));
                float left=Mathf.Round((Screen.width-DeskCanvas.Width*scale)/2);
                float top=Mathf.Round((Screen.height-DeskCanvas.Height*scale)/2);
                float x=(e.mousePosition.x-left)/scale,y=(e.mousePosition.y-top)/scale;
                if(needsPanel){panel.Build(desk,hoverPanel);needsPanel=false;}
                int over=panel.At(x,y);
                if(e.type==EventType.MouseDown&&e.button==0){
                    sliding=null;
                    e.Use();
                    if(over>=0){
                        var zone=panel.Hits[over];
                        if(zone.action==ActionId.Slide)sliding=zone;
                        var action=zone.Press(desk,x);
                        try {PanelAction(action);}
                        catch(Exception ex){
                            if(desk!=null)desk.Feedback=desk.L("Не удалось выполнить действие. Смотри журнал BepInEx.|Action failed. Check BepInEx log.");
                            Logger.LogError(ex);
                        }
                    } else {desk.Confirm=false;}
                    InvalidatePanel();return;
                }
                if(e.type==EventType.MouseDrag&&sliding.HasValue){
                    sliding.Value.Drag(desk,x);InvalidatePanel();
                }
                if(e.rawType==EventType.MouseUp)sliding=null;
                if(e.isMouse||e.isKey||e.type==EventType.ScrollWheel){e.Use();return;}
                if(e.type!=EventType.Repaint)return;
                if(hoverPanel!=over){hoverPanel=over;panel.Build(desk,over);}
                GUI.depth=-30000;GUI.contentColor=Color.white;
                GUI.color=new Color(0,0,0,.62f);
                GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
                GUI.matrix=Matrix4x4.TRS(new Vector3(left,top,0),Quaternion.identity,Vector3.one*scale);
                foreach(var op in panel.Draw){
                    Rect r=new Rect(op.x,op.y,op.w,op.h);
                    int c=op.color;
                    Color color=new Color((c>>16)/255f,((c>>8)&255)/255f,(c&255)/255f);
                    if(op.text==null){GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);}
                    else{
                        GUI.color=Color.white;
                        var style=PanelFont(op);
                        style.normal.textColor=style.hover.textColor=style.active.textColor=color;
                        GUI.Label(r,op.text,style);
                    }
                }
            }catch(Exception ex){HideDesk();Logger.LogError(ex);}
            finally{GUI.matrix=matrix;GUI.color=tint;GUI.contentColor=content;GUI.depth=z;}
        }
    }
}
