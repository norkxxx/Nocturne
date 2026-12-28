using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Nocturne
{
    // PointerUp goes to the pressed control even after the pointer leaves it.
    public sealed class FitPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        internal Action<int> Down;
        internal Action Up;
        internal int Direction;
        public void OnPointerDown(PointerEventData e)
        {
            if(e.button!=PointerEventData.InputButton.Left)return;
            Down?.Invoke(Direction);e.Use();
        }
        public void OnPointerUp(PointerEventData e)
        {
            if(e.button!=PointerEventData.InputButton.Left)return;
            Up?.Invoke();e.Use();
        }
    }

    internal sealed class FitPanel : IDisposable
    {
        readonly RectTransform owner,root,handle,pad;
        readonly Vector3[] corners=new Vector3[4];
        readonly Font font;
        readonly Text title,saveText;
        readonly Image item,weapon;
        readonly bool ru;
        readonly Color active=new Color(.53f,.47f,.31f,1);
        static readonly Color muted=new Color(.16f,.19f,.20f,1);
        internal bool Valid=>root && owner;
        internal bool Expanded=>pad && pad.gameObject.activeSelf;
        internal bool Visible=>root && root.gameObject.activeSelf;
        internal RectTransform Anchor;
        internal FitPanel(RectTransform parent,bool russian,Action<int> act,Action<int> down,Action up)
        {
            owner=parent;ru=russian;
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            root=Make(owner,"Twisted fit",0,0,28,28);
            root.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
            root.pivot=new Vector2(0,1);
            handle=Make(root,"open",0,0,28,28);
            Face(handle,active,()=>act(1));
            // Four-way move mark, drawn without relying on a symbol font.
            for(int i=0;i<4;i++)Chevron(handle,14,14,i,5,7);
            pad=Make(root,"directions",0,0,150,192);
            Fill(pad,new Color(.037f,.047f,.05f,.97f));
            title=Label(pad,"",6,2,111,24,13,TextAnchor.MiddleLeft);
            Button(pad,"×",120,2,27,24,()=>act(2));
            item=Button(pad,ru?"Деталь":"Part",5,29,69,24,()=>act(3));
            weapon=Button(pad,ru?"Оружие":"Weapon",76,29,69,24,()=>act(4));
            for(int i=0;i<4;i++){
                var a=Make(pad,"move",59+(i==1?35:i==3?-35:0),92+(i==0?-34:i==2?34:0),32,31);
                var b=a.gameObject.AddComponent<Button>();
                b.navigation=new Navigation{mode=Navigation.Mode.None};
                b.targetGraphic=Fill(a,muted);
                Chevron(a,16,15.5f,i,10,1);
                var handler=a.gameObject.AddComponent<FitPress>();
                handler.Down=down;handler.Up=up;handler.Direction=i+1;
            }
            Button(pad,"0",59,92,32,31,()=>act(5));
            var done=Button(pad,"",5,162,140,25,()=>act(6));
            done.color=new Color(.26f,.34f,.29f,1);
            saveText=Label((RectTransform)done.transform,ru?"Сохранить":"Save",0,0,140,25,14);
            Close();
        }
        internal static RectTransform Make(RectTransform parent,string name,float x,float y,float w,float h)
        {
            var g=new GameObject("NOC "+name,typeof(RectTransform));g.layer=parent.gameObject.layer;
            var t=(RectTransform)g.transform;t.SetParent(parent,false);
            t.anchorMin=t.anchorMax=new Vector2(0,1);
            t.sizeDelta=new Vector2(w,h);t.anchoredPosition=new Vector2(x+w*.5f,-y-h*.5f);
            return t;
        }
        internal static Image Fill(RectTransform t,Color c)
        {
            var image=t.gameObject.AddComponent<Image>();image.color=c;return image;
        }
        internal static Image Face(RectTransform t,Color color,Action action)
        {
            var image=Fill(t,color);
            var b=t.gameObject.AddComponent<Button>();b.targetGraphic=image;
            b.navigation=new Navigation{mode=Navigation.Mode.None};
            b.onClick.AddListener(()=>action());
            return image;
        }
        Image Button(RectTransform p,string label,float x,float y,float w,float h,Action action)
        {
            var t=Make(p,label,x,y,w,h);
            var image=Face(t,muted,action);
            if(label.Length>0)Label(t,label,0,0,w,h,label=="×"?19:13);
            return image;
        }
        static void Chevron(RectTransform t,float cx,float cy,int direction,float len,float outward)
        {
            for(int side=-1;side<=1;side+=2){
                float a=direction*90;
                var mid=Quaternion.Euler(0,0,-a)*new Vector3(side*len*.33f,outward,0);
                var bar=Make(t,"edge",cx+mid.x-len*.5f,cy-mid.y-1,len,2);
                bar.localRotation=Quaternion.Euler(0,0,-a-side*45);
                Fill(bar,new Color(.94f,.94f,.87f,1)).raycastTarget=false;
            }
        }
        Text Label(RectTransform parent,string s,float x,float y,float w,float h,int px,TextAnchor align=TextAnchor.MiddleCenter)
        {
            var t=Make(parent,"text",x,y,w,h);
            var l=t.gameObject.AddComponent<Text>();
            l.font=font;l.fontSize=px;l.raycastTarget=false;l.alignment=align;
            l.horizontalOverflow=HorizontalWrapMode.Wrap;l.verticalOverflow=VerticalWrapMode.Truncate;
            l.supportRichText=false;l.color=new Color(.92f,.91f,.86f,1);l.text=s;
            return l;
        }
        internal void Offer(RectTransform anchor)
        {
            if(Expanded)return;
            Anchor=anchor;pad.gameObject.SetActive(false);handle.gameObject.SetActive(true);
            root.gameObject.SetActive(true);root.SetAsLastSibling();Follow();
        }
        internal void Expand(string name,bool all)
        {
            title.text=name.Length>14?name.Substring(0,13)+"…":name;
            handle.gameObject.SetActive(false);pad.gameObject.SetActive(true);
            root.SetAsLastSibling();Mode(all);Follow();
        }
        internal void Mode(bool all)
        {
            item.color=all?muted:active;weapon.color=all?active:muted;
            saveText.text=ru?"Сохранить":"Save";
        }
        internal void Error(){saveText.text=ru?"Ошибка записи":"Save failed";}
        internal bool Follow()
        {
            if(!Valid || !Anchor || !Anchor.gameObject.activeInHierarchy)return false;
            Anchor.GetWorldCorners(corners);
            var a=owner.InverseTransformPoint(corners[0]);
            var b=owner.InverseTransformPoint(corners[2]);
            float w=Expanded?150:28,h=Expanded?192:28;
            var area=owner.rect;
            float x=b.x-area.xMin+3;
            if(x+w>area.width-5)x=a.x-area.xMin-w-3;
            float y=area.yMax-(a.y+b.y)*.5f-h*.5f;
            root.sizeDelta=new Vector2(w,h);
            root.anchoredPosition=new Vector2(Mathf.Clamp(x,5,area.width-w-5),
                -Mathf.Clamp(y,5,area.height-h-42));
            return true;
        }
        internal void Close()
        {
            Anchor=null;
            if(pad)pad.gameObject.SetActive(false);
            if(root)root.gameObject.SetActive(false);
        }
        public void Dispose()
        {
            Close();
            if(root)UnityEngine.Object.Destroy(root.gameObject);
        }
    }
}
