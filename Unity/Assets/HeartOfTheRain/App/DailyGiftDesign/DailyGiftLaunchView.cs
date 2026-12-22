using System;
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
        static readonly Color Cream = new Color32(255,244,215,255);
        readonly PreLevelAssets assets;
        readonly Button tap, close;
        readonly RectTransform root, composition;
        readonly TextMeshProUGUI title, prompt, closeText;
        readonly RewardChestReveal rewards;
        readonly bool showChestBeforeClaim;
        float elapsed;
        bool waiting, failed, revealing;
        public bool CanTap => tap.interactable;
        public bool Revealed { get; private set; }
        public bool CanDismiss => Revealed || failed;

        public DailyGiftLaunchView(RectTransform canvas,DailyGiftDesignAssets design,PreLevelAssets assets,
            Action onTap,Action onClose,bool showChestBeforeClaim)
        {
            this.assets=assets;
            this.showChestBeforeClaim=showChestBeforeClaim;
            root=Node("Launch Daily Gift",canvas);
            Stretch(root);
            tap=CreateButton("Tap Daily Gift",root,"tap",onTap);
            Stretch((RectTransform)tap.transform);
            composition=Node("Centered gift",root);
            title=Label("Gift title",composition,31);
            OptionFFontRoles.ApplyPageHeader(title,assets.home.fontRoles);
            Fit(title.rectTransform,0,166,306,54);
            var revealArea=Node("Gift animation area",composition);
            Fit(revealArea,0,0,306,306);
            rewards=new RewardChestReveal(revealArea,design,assets.home.boldFont);
            rewards.Layout(306);
            if(showChestBeforeClaim)rewards.Show(RewardChestReveal.ChestReadyTime);
            prompt=Label("Gift prompt",composition,22);
            Fit(prompt.rectTransform,0,-153,300,58);
            close=CreateButton("Close Daily Gift",composition,"close",onClose);
            Fit((RectTransform)close.transform,0,-205,144,44);
            closeText=Label("Close label",close.transform,17);
            Stretch(closeText.rectTransform);
            close.gameObject.SetActive(false);
            UpdateLabels();
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(tap.gameObject);
        }

        public void Layout(Rect area,float scale)
        {
            composition.anchoredPosition=(area.center-new Vector2(Screen.width,Screen.height)*.5f)/scale;
            float fit=Mathf.Min(1,area.width/(324*scale),area.height/(472*scale));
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
            rewards.SetRewards(grant,assets);
            elapsed=showChestBeforeClaim ? RewardChestReveal.ChestReadyTime : 0;
            rewards.Show(elapsed);
            waiting=failed=false;
            revealing=true;
            SetInput(false);
            if(reducedMotion)Tick(0,true);
            else UpdateLabels();
        }

        public void Tick(float delta,bool reducedMotion)
        {
            if (!revealing) return;
            elapsed=reducedMotion ? RewardChestReveal.Duration : Mathf.Min(RewardChestReveal.Duration,elapsed+delta);
            rewards.Sample(elapsed);
            if (elapsed<RewardChestReveal.Duration) return;
            revealing=false;
            Revealed=true;
            SetInput(true);
            UpdateLabels();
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
        }

        void SetInput(bool enabled)
        {
            tap.interactable=enabled;
            tap.targetGraphic.raycastTarget=enabled;
            close.gameObject.SetActive(failed);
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
