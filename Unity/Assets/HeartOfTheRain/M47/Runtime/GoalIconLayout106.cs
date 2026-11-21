using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.M47 {
    // Approved PNG alpha bounds (>24/255), normalized to the source canvas.
    // Full-rect sprite meshes include transparent padding. Static measurements
    // avoid texture readbacks, readable imports and per-frame allocations.
    public static class GoalIconLayout106 {
        public const float GoalTop=62,GoalHeight=89,CounterPeakScale=1.16f,CounterOutline=1.85f;
        const float ArtworkTop=1,ItemInset=2,CounterHeight=30,MaxArtworkSize=74;

        public static Rect Artwork(float itemWidth){
            float size=Mathf.Clamp(itemWidth-2*ItemInset,1,MaxArtworkSize);
            return new Rect((itemWidth-size)*.5f,ArtworkTop,size,size);
        }

        static float CounterCenterY=>GoalHeight-(CounterHeight*.5f+CounterOutline)*CounterPeakScale;

        public static Rect Counter(float itemWidth,Rect artwork,Vector2 visibleArtwork){
            // Anchor to the visible sprite corner and keep the pulse inside this goal.
            float right=Mathf.Min(artwork.center.x+visibleArtwork.x*.5f+artwork.width*.17f,
                itemWidth-ItemInset-CounterOutline*CounterPeakScale);
            float width=Mathf.Max(1,Mathf.Min(artwork.width*.9f,(right-ItemInset)/CounterPeakScale-CounterOutline));
            float bottom=artwork.center.y+visibleArtwork.y*.5f;
            float centerY=Mathf.Min(bottom+3,CounterCenterY);
            return new Rect(right-width,centerY-CounterHeight*.5f,width,CounterHeight);
        }
        static Rect Pixels(float left,float top,float right,float bottom,float width,float height)=>new Rect(left/width,top/height,(right-left)/width,(bottom-top)/height);
        public static Rect VisibleBounds(string id){
            switch(id){
                case "crate_1":return Pixels(109,123,1146,1134,1254,1254);
                case "egg_1":return Pixels(235,160,998,1120,1254,1254);
                case "moss_1":return Pixels(47,38,372,369,420,415);
                case "stone_1":return Pixels(55,66,346,361,418,418);
                case "pail_Full":return Pixels(106,78,530,570,627,627);
                case "case_1":return Pixels(33,6,386,321,418,418);
                case "gate_1":return Pixels(74,68,434,421,512,512);
                case "crystalIcon":return Pixels(36,3,449,780,484,780);
                case "waterSpirit":return Pixels(194,35,1059,1215,1254,1254);
                case "rainlight":return Pixels(390,245,861,969,1254,1254);
                case "coin_1":return Pixels(19,9,1221,1242,1254,1254);
                case "violet_1":return Pixels(0,2,64,63,64,64);
                case "emeraldIcon":return Pixels(215,52,1039,1201,1254,1254);
                case "laser_3":return Pixels(111,20,774,1755,887,1774);
                case "guardian_3":return Pixels(75,36,812,1743,887,1774);
                case "Focus_Cell":return Pixels(2,2,126,126,128,128);
                default:return new Rect(0,0,1,1);
            }
        }
        public static Vector2 Fit(Image image,string id,float slotSize)=>Fit(image,id,new Rect(0,0,slotSize,slotSize));
        public static Vector2 Fit(Image image,string id,Rect artwork){
            if(!image||!image.sprite)return artwork.size;
            var bounds=VisibleBounds(id);var source=image.sprite.rect;
            float scale=Mathf.Max(1,artwork.width-2)/Mathf.Max(source.width*bounds.width,source.height*bounds.height);
            float width=source.width*scale,height=source.height*scale;
            var rect=image.rectTransform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);
            rect.sizeDelta=new Vector2(width,height);
            rect.anchoredPosition=new Vector2(artwork.center.x-width*bounds.center.x,height*bounds.center.y-artwork.center.y);
            image.preserveAspect=true;image.raycastTarget=false;
            return new Vector2(width*bounds.width,height*bounds.height);
        }
        public static int CounterFontSize(float artworkWidth)=>Mathf.Clamp(Mathf.RoundToInt(artworkWidth*.55f),22,39);
        public static void ApplyCounterOutline(Text count,float outlineWidth){
            count.horizontalOverflow=HorizontalWrapMode.Overflow;
            var outline=count.gameObject.AddComponent<Outline>();
            outline.effectColor=new Color32(14,34,53,255);
            outline.effectDistance=new Vector2(outlineWidth,-outlineWidth);
        }
        public static void PlaceCounter(Text count,Rect bounds){
            count.alignment=TextAnchor.MiddleRight;
            var rect=count.rectTransform;
            rect.pivot=new Vector2(1,.5f);
            rect.sizeDelta=bounds.size;
            rect.anchoredPosition=new Vector2(bounds.xMax,-bounds.center.y);
        }
        public static void FitCount(Text count){
            var settings=count.GetGenerationSettings(Vector2.zero);
            settings.resizeTextForBestFit=false;
            float available=count.rectTransform.rect.width*count.pixelsPerUnit;
            int size=count.fontSize;
            while(size>1){
                settings.fontSize=size;
                if(count.cachedTextGeneratorForLayout.GetPreferredWidth(count.text,settings)<=available)break;
                size--;
            }
            count.resizeTextMaxSize=size;
            count.resizeTextMinSize=Mathf.Min(7,size);
        }
    }
}
