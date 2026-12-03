using System;
using System.Collections.Generic;
using System.Globalization;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.Branding.Fonts;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeartOfTheRain.App.Profile
{
    internal sealed class DailyGiftLaunchView
    {
        const float OpenTime = .78f;
        static readonly string[] Starting = {"DG_Rocket","DG_Bomb","DG_Orb","GoldenSeeker"};
        static readonly string[] Tools = {"DG_Hammer","boosterAxe","boosterRam","boosterAtlas"};
        static readonly Color Cream = new Color32(255,244,215,255);
        readonly DailyGiftDesignAssets design;
        readonly PreLevelAssets assets;
        readonly Button tap, close;
        readonly RectTransform root, composition;
        readonly TextMeshProUGUI title, prompt, closeText;
        readonly CanvasGroup prizes;
        readonly DailyGiftChestGraphic chest;
        readonly DailyGiftGlow glow;
        readonly Image[] stars = new Image[8];
        readonly List<(TMP_Text label,int amount)> quantities = new List<(TMP_Text,int)>();
        float elapsed, titleHeight = 166;
        bool waiting, failed, revealing;
        public bool CanTap => tap.interactable;
        public bool Revealed { get; private set; }
        public bool CanDismiss => Revealed || failed;

        public DailyGiftLaunchView(RectTransform canvas,DailyGiftDesignAssets design,PreLevelAssets assets,
            Action onTap,Action onClose)
        {
            this.design=design;
            this.assets=assets;
            root=Node("Launch Daily Gift",canvas);
            Stretch(root);
            tap=CreateButton("Tap Daily Gift",root,"tap",onTap);
            Stretch((RectTransform)tap.transform);
            composition=Node("Centered gift",root);
            title=Label("Gift title",composition,31);
            OptionFFontRoles.ApplyPageHeader(title,assets.home.fontRoles);
            Fit(title.rectTransform,0,titleHeight,306,54);
            glow=Node("Opening light",composition).gameObject.AddComponent<DailyGiftGlow>();
            glow.raycastTarget=false;
            Fit(glow.rectTransform,0,45,282,260);
            chest=Node("Gift chest",composition).gameObject.AddComponent<DailyGiftChestGraphic>();
            chest.Bind(design.chest);
            Fit(chest.rectTransform,0,0,260,260);
            for(int i=0;i<stars.Length;i++)
            {
                var glint=Icon("Gift glint "+i,composition,design.star);
                stars[i]=glint;
                Fit(glint.rectTransform,0,0,16,16);
            }
            prizes=Node("Gift rewards",composition).gameObject.AddComponent<CanvasGroup>();
            prizes.alpha=0;
            prizes.blocksRaycasts=false;
            prompt=Label("Gift prompt",composition,22);
            Fit(prompt.rectTransform,0,-153,300,58);
            close=CreateButton("Close Daily Gift",composition,"close",onClose);
            Fit((RectTransform)close.transform,0,-205,144,44);
            closeText=Label("Close label",close.transform,17);
            Stretch(closeText.rectTransform);
            close.gameObject.SetActive(false);
            Sample(false);
            UpdateLabels();
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(tap.gameObject);
        }

        public void Layout(Rect area,float scale)
        {
            composition.anchoredPosition=(area.center-new Vector2(Screen.width,Screen.height)*.5f)/scale;
            float height=quantities.Count>5 ? 616 : 472;
            float fit=Mathf.Min(1,area.width/(324*scale),area.height/(height*scale));
            composition.localScale=Vector3.one*fit;
        }

        public void SetStatus(bool pending,bool error)
        {
            waiting=pending;
            failed=error;
            SetInput(!waiting && !revealing);
            UpdateLabels();
        }

        public void Reveal(RewardGrant grant,bool reducedMotion)
        {
            AddPrize("DG_Coin",grant.coins);
            AddPrize("RewardStar_R2",grant.stars);
            for(int i=0;i<4;i++) AddPrize(Starting[i],grant.starting[i]);
            for(int i=0;i<4;i++) AddPrize(Tools[i],grant.tools[i]);
            int columns=Mathf.Min(quantities.Count,5);
            float spacing=columns==1 ? 80 : Mathf.Min(94,276f/columns);
            int rows=columns==0 ? 0 : (quantities.Count+columns-1)/columns;
            for(int i=0;i<quantities.Count;i++)
            {
                int row=i/columns;
                int rowCount=Mathf.Min(columns,quantities.Count-row*columns);
                var slot=(RectTransform)quantities[i].label.transform.parent;
                Fit(slot,(i%columns-(rowCount-1)*.5f)*spacing,70*row,spacing,70);
            }
            titleHeight=223+70*Mathf.Max(0,rows-1);
            waiting=failed=false;
            revealing=true;
            elapsed=0;
            SetInput(false);
            if(reducedMotion)Tick(0,true);
            else{
                Sample(false);
                UpdateLabels();
            }
        }

        public void Tick(float delta,bool reducedMotion)
        {
            if (!revealing) return;
            elapsed=reducedMotion ? OpenTime : Mathf.Min(OpenTime,elapsed+delta);
            Sample(reducedMotion);
            if (elapsed<OpenTime) return;
            revealing=false;
            Revealed=true;
            SetInput(true);
            UpdateLabels();
        }

        void Sample(bool reducedMotion)
        {
            float angle=Mathf.SmoothStep(0,1,(elapsed-.10f)/.46f);
            chest.Sample(angle);
            float reveal=Mathf.SmoothStep(0,1,(elapsed-.27f)/.47f);
            title.rectTransform.anchoredPosition=Vector2.up*Mathf.Lerp(166,titleHeight,reveal);
            prizes.alpha=reveal;
            ((RectTransform)prizes.transform).anchoredPosition=Vector2.up*Mathf.Lerp(37,148,reveal);
            float pulse=Mathf.Sin(Mathf.PI*Mathf.Clamp01((elapsed-.19f)/.59f));
            glow.color=new Color(1,.74f,.25f,reducedMotion?0:pulse*.55f);
            for(int i=0;i<stars.Length;i++)
            {
                float t=Mathf.Clamp01((elapsed-.24f-i%3*.028f)/.46f);
                float direction=(25+i*18)*Mathf.Deg2Rad;
                stars[i].rectTransform.anchoredPosition=new Vector2(Mathf.Cos(direction),Mathf.Sin(direction))*(34+91*t)+Vector2.up*38;
                stars[i].rectTransform.localScale=Vector3.one*Mathf.Lerp(.48f,1.20f,t);
                stars[i].color=new Color(1,.91f,.64f,reducedMotion?0:Mathf.Sin(t*Mathf.PI)*(1-t*.54f));
            }
        }

        public void UpdateLabels()
        {
            title.text=DailyGiftDesignText.T(Revealed?"giftCollected":"title");
            prompt.text=Revealed?DailyGiftDesignText.T("tapContinue"):
                revealing?string.Empty:waiting?DailyGiftDesignText.T("claiming"):
                failed?DailyGiftDesignText.T("tapRetry"):DailyGiftDesignText.T("tapClaim");
            tap.GetComponent<HomeControlLabel>().label=prompt.text;
            closeText.text=DailyGiftDesignText.T("close");
            close.GetComponent<HomeControlLabel>().label=closeText.text;
            var culture=CultureInfo.GetCultureInfo(GameLocale.Codes[GameLocale.Current]);
            foreach(var prize in quantities) prize.label.text="×"+prize.amount.ToString("N0",culture);
        }

        void SetInput(bool enabled)
        {
            tap.interactable=enabled;
            tap.targetGraphic.raycastTarget=enabled;
            close.gameObject.SetActive(failed);
        }

        void AddPrize(string id,int amount)
        {
            if (amount<=0) return;
            var slot=Node(id+" reward",prizes.transform);
            var item=Icon("Gift reward "+id,slot,design.Find(id)??assets.Find(id));
            Fit(item.rectTransform,0,20,56,56);
            var quantity=Label("Gift quantity "+id,slot,22);
            Fit(quantity.rectTransform,0,-24,86,33);
            quantities.Add((quantity,amount));
        }

        public void Close()
        {
            if (EventSystem.current&&EventSystem.current.currentSelectedGameObject&&
                EventSystem.current.currentSelectedGameObject.transform.IsChildOf(root))
                EventSystem.current.SetSelectedGameObject(null);
            root.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(root.gameObject);
        }

        TextMeshProUGUI Label(string name,Transform parent,int size)
        {
            var label=Node(name,parent).gameObject.AddComponent<TextMeshProUGUI>();
            var roles=assets.home.fontRoles;
            if(roles) label.font=name=="Gift title"?roles.majorHeadingTmp:roles.primaryActionTmp;
            label.raycastTarget=false;
            label.fontSizeMax=label.fontSize=size;
            label.fontSizeMin=12;
            label.enableAutoSizing=true;
            label.alignment=TextAlignmentOptions.Center;
            label.overflowMode=TextOverflowModes.Ellipsis;
            label.richText=false;
            label.color=Cream;
            return label;
        }

        static Button CreateButton(string name,Transform parent,string action,Action clicked)
        {
            var hit=Node(name,parent).gameObject.AddComponent<Image>();
            hit.color=Color.clear;
            var button=hit.gameObject.AddComponent<Button>();
            button.targetGraphic=hit;
            button.transition=Selectable.Transition.None;
            button.onClick.AddListener(()=>clicked());
            hit.gameObject.AddComponent<HomeControlLabel>().action=action;
            return button;
        }

        static Image Icon(string name,Transform parent,Sprite sprite)
        {
            var icon=Node(name,parent).gameObject.AddComponent<Image>();
            icon.sprite=sprite;
            icon.preserveAspect=true;
            icon.raycastTarget=false;
            return icon;
        }

        static RectTransform Node(string name,Transform parent)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false);
            rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;
            return rect;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin=Vector2.zero;
            rect.anchorMax=Vector2.one;
            rect.offsetMin=rect.offsetMax=Vector2.zero;
        }

        static void Fit(RectTransform rect,float x,float y,float width,float height)
        {
            rect.anchoredPosition=new Vector2(x,y);
            rect.sizeDelta=new Vector2(width,height);
        }
    }
}
