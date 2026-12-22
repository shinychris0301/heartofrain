using System;
using HeartOfTheRain.M46;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.M47 {
    // Live lock state, separate from the safe painting and from reward settlement.
    public sealed class SafeLockHUD416:IDisposable {
        readonly RectTransform parent,root;readonly Image rim,face,icon;readonly Text count;readonly Texture2D texture;readonly Sprite rounded,heart,leaf,sun,drop,volt;
        bool jewelCaseLayout;
        public int PhaseColor{get;private set;}=-1;public int Remaining{get;private set;}=-1;
        public bool Visible=>root.gameObject.activeSelf;
        public RectTransform Bounds=>root;
        static readonly Color Ink=new Color32(21,48,64,255),Cream=new Color32(255,250,226,255);
        public SafeLockHUD416(RectTransform parent,GameplayUIAssets assets){
            this.parent=parent;texture=new Texture2D(64,64,TextureFormat.RGBA32,false){name="Safe lock rounded geometry",hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear};var pixels=new Color32[4096];for(int y=0;y<64;y++)for(int x=0;x<64;x++){float dx=Mathf.Max(0,25-Mathf.Min(x+.5f,63.5f-x)),dy=Mathf.Max(0,25-Mathf.Min(y+.5f,63.5f-y));pixels[y*64+x]=new Color(1,1,1,Mathf.Clamp01(25.5f-Mathf.Sqrt(dx*dx+dy*dy)));}texture.SetPixels32(pixels);texture.Apply(false,true);rounded=Sprite.Create(texture,new Rect(0,0,64,64),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(26,26,26,26));
            root=Node("Safe centered active color lock",parent,Vector2.zero,new Vector2(112,68));root.anchorMin=root.anchorMax=new Vector2(0,1);rim=Image(root,rounded,Ink);rim.type=UnityEngine.UI.Image.Type.Sliced;
            face=Image(Node("Lock face",root,Vector2.zero,new Vector2(106,62)),rounded,Cream);face.type=UnityEngine.UI.Image.Type.Sliced;face.pixelsPerUnitMultiplier=25f/22f;
            heart=assets.Get("tile2");leaf=assets.Get("tile1");sun=assets.Get("tile4");drop=assets.Get("tile5");
            volt=assets.Get(GameplayHUD.GoalSprite("volt"));
            icon=Image(Node("Required tile",root,new Vector2(-29,0),new Vector2(42,46)),heart,Color.white);icon.preserveAspect=true;
            count=Node("Remaining tiles",root,new Vector2(23,0),new Vector2(55,60)).gameObject.AddComponent<Text>();count.font=assets.bold;count.fontSize=30;count.fontStyle=FontStyle.Bold;count.alignment=TextAnchor.MiddleCenter;count.color=Ink;count.raycastTarget=false;count.horizontalOverflow=HorizontalWrapMode.Overflow;root.gameObject.SetActive(false);
        }
        static RectTransform Node(string name,Transform parent,Vector2 position,Vector2 size){var go=new GameObject(name,typeof(RectTransform));var rect=(RectTransform)go.transform;rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=position;rect.sizeDelta=size;return rect;}
        static Image Image(RectTransform node,Sprite sprite,Color color){var image=node.gameObject.AddComponent<Image>();image.sprite=sprite;image.color=color;image.raycastTarget=false;return image;}
        public void Show(Piece safe,Vector2 screen,bool blocking,float cellSize=0){bool visible=safe!=null&&!blocking;if(root.gameObject.activeSelf!=visible)root.gameObject.SetActive(visible);if(safe==null){PhaseColor=Remaining=-1;return;}Vector2 local;RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,screen,null,out local);root.localPosition=new Vector3(local.x,local.y,0);
            bool jewelCase=safe.family==ChapterSevenArtwork.Case;
            if(jewelCaseLayout!=jewelCase){
                jewelCaseLayout=jewelCase;
                rim.enabled=face.enabled=icon.enabled=!jewelCase;
                count.color=jewelCase?Cream:Ink;
                count.rectTransform.anchoredPosition=jewelCase?Vector2.zero:new Vector2(23,0);
                if(!jewelCase)count.rectTransform.localScale=Vector3.one;
            }
            if(jewelCase)count.rectTransform.localScale=Vector3.one*(.36f*cellSize/count.fontSize);
            if(PhaseColor!=safe.color)switch(safe.color){
                case BoardModel.VoltColor: icon.sprite=volt; rim.color=new Color32(152,64,126,255); break;
                case 4: icon.sprite=sun; rim.color=new Color32(186,123,23,255); break;
                case 5: icon.sprite=drop; rim.color=new Color32(20,112,169,255); break;
                case 1: icon.sprite=leaf; rim.color=new Color32(47,129,65,255); break;
                default: icon.sprite=heart; rim.color=new Color32(187,52,70,255); break;
            }
            if(Remaining!=safe.hp)count.text=safe.hp.ToString();
            PhaseColor=safe.color;Remaining=safe.hp;
        }
        public void SetBlocked(bool blocking)=>root.gameObject.SetActive(!blocking&&Remaining>0&&(PhaseColor>0||jewelCaseLayout));
        static void Destroy(UnityEngine.Object value){if(!value)return;if(Application.isPlaying)UnityEngine.Object.Destroy(value);else UnityEngine.Object.DestroyImmediate(value);}
        public void Dispose(){Destroy(root.gameObject);Destroy(rounded);Destroy(texture);}
    }
}
