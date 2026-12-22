#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.OnlineIdentity;
using HeartOfTheRain.App.OnlineSocial;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.App.ServerGameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string LocalProfileRun="HOTR_PROFILE_SOURCE_REVIEW";
        [InitializeOnLoadMethod]
        static void ResumeLocalProfileTest()
        {
            if(SessionState.GetBool(CaptureKey,false)&&Environment.GetEnvironmentVariable(LocalProfileRun)=="1")
                capture=LocalAndSocialProfileScreens();
        }

        public static void CheckLocalProfileProgress()
        {
            Environment.SetEnvironmentVariable(LocalProfileRun,"1");
            capture=LocalAndSocialProfileScreens();
            CaptureOpenings();
        }

        static IEnumerator LocalAndSocialProfileScreens()
        {
            string key="HOTR.Verification.LocalProfile."+Guid.NewGuid().ToString("N");
            try
            {
                var test=RunProfileAuthorityCases(key);
                while(test.MoveNext())yield return test.Current;
            }
            finally
            {
                if(PlayerPrefs.HasKey(key)){PlayerPrefs.DeleteKey(key);PlayerPrefs.Save();}
            }
        }

        static IEnumerator RunProfileAuthorityCases(string key)
        {
            bool baseline=Environment.GetEnvironmentVariable("HOTR_PROFILE_421_BASELINE")=="1";
            GameLocale.Select(0);
            var assets=ChapterThreeAssets();
            var saved=PlayerProfile.New(assets.initialStock);
            saved.completed=150;saved.currentLevel=151;saved.stars=178;
            var repository=new FileProfileRepository(Path.Combine(ScreenshotFolder,"IsolatedCampaign"),()=>saved);
            var adapter=typeof(ProfileStore).Assembly.GetType("HeartOfTheRain.App.Profile.PlayerAppearancePreferences",true);
            ProfileStore ReadAppearance()=>new ProfileStore((IAppearancePreferences)Activator.CreateInstance(adapter,new object[]{key}));
            var root=new GameObject("Local profile fixture");root.SetActive(false);
            var home=root.AddComponent<HomePage>();
            SetRewardField(home,"assets",assets.home);SetRewardField(home,"usePreviewState",false);
            var profile=root.AddComponent<ProfilePage>();
            profile.VerificationStore=ReadAppearance();
            var host=root.AddComponent<PlayerProfileHost>();
            host.VerificationRepository=repository;
            root.SetActive(true);home.Build();host.Initialize(home,assets);
            host.enabled=false;
            var gateway=root.AddComponent<ServerGameSession>();gateway.enabled=false;
            SetRewardField(host,"<LocalEconomyMode>k__BackingField",true);
            SetRewardField(host,"<ServerSession>k__BackingField",gateway);
            while(!profile.IsPrepared)yield return null;
            home.SetPresentation(true,true);
            home.Request("profile");
            Require(profile.IsVisible && host.Ready && home.State.currentLevel==151,"The real ready saved Home did not open Profile");
            Button Button(string name)=>profile.GetComponentsInChildren<Button>().Single(b=>b.name==name);
            string Label(string name)=>profile.GetComponentsInChildren<Text>().Single(t=>t.name==name).text;
            string[] Values()=>Enumerable.Range(0,4).Select(n=>Label("Stat value "+n)).ToArray();
            var expected=new[]{"151","4","0 / 50","178"};
            Button("Tab 3").onClick.Invoke();
            yield return null;
            var shot=CapturePlate("ProfileStats.png");
            while(shot.MoveNext())yield return shot.Current;
            if(baseline)
            {
                Require(Label("Player name")=="—"&&Label("Level value")=="—"&&Values().All(v=>v=="—"),"421 regression did not reproduce");
                Debug.Log("LOCAL_PROFILE_421_REGRESSION_REPRODUCED");
                yield break;
            }
            Require(Label("Player name")=="Rainkeeper"&&Label("Level value")=="151"&&Values().SequenceEqual(expected),"Local header or saved stats incorrect");
            Require(Label("Selection status")==""&&typeof(ProfilePage).GetField("onlineGateway",RewardFields).GetValue(profile)==null,"Local Profile attempted to show online records");

            Button("Edit name").onClick.Invoke();
            var input=profile.GetComponentInChildren<InputField>();
            Require(input.interactable&&Button("Save").IsInteractable()&&input.text=="Rainkeeper","Local rename is not editable");
            input.text="  ";Button("Save").onClick.Invoke();
            Require(profile.IsRenaming&&Label("Name error")==ProfileText.T("name-empty"),"A blank local name bypassed validation");
            input.text="  Rowan  ";Button("Save").onClick.Invoke();
            Require(!profile.IsRenaming&&Label("Player name")=="Rowan"&&ReadAppearance().Snapshot.displayName=="Rowan","Renamed appearance did not persist");
            profile.Hide();home.Request("profile");yield return null;
            Require(Label("Player name")=="Rowan"&&Values().SequenceEqual(expected),"Reopening Profile lost the name or progress");
            shot=CapturePlate("RenamedProfile.png");while(shot.MoveNext())yield return shot.Current;

            Button("Edit name").onClick.Invoke();
            input=profile.GetComponentInChildren<InputField>();input.text="Discard this";
            SetRewardField(host,"<LocalEconomyMode>k__BackingField",false);
            Button("Save").onClick.Invoke();yield return null;
            Require(!profile.IsRenaming && ReadAppearance().Snapshot.displayName=="Rowan","A source change submitted the earlier local name");
            Require(Label("Player name")=="—"&&Label("Level value")=="—"&&Values().All(v=>v=="—"),"A pure server profile exposed local fallback data");
            Require(Label("Selection status")==OnlineProfileText83.T("Unavailable"),"Missing unavailable remote records status");
            Button("Edit name").onClick.Invoke();
            Require(!Button("Save").IsInteractable(),"Offline server mode allowed an unconfirmed public rename");
            Button("Cancel").onClick.Invoke();

            // Confirmed social data is injected only after the unavailable path exercises the real request gate.
            const string id="11111111111111111111111111111111";
            var access=new SocialAccess82(id,IdentityProtocol82.NewSecret());
            var client=new SocialBackendClient82("http://127.0.0.1:18585",()=>access,_=>throw new InvalidOperationException("Unexpected network dispatch"),null,true,true);
            var social=new ServerProfileController83(client);
            SetRewardField(social,"profile",new SocialProfile82{playerId=id,displayName="Public Rowan"});
            SetRewardField(social,"records",new SocialRecords82{completedLevels=7,attempts=new SocialAttemptCounts82{Won=9}});
            SetRewardField(profile,"onlineProfile",social);
            SetRewardField(host,"<LocalEconomyMode>k__BackingField",true);
            yield return null;
            Require(Label("Player name")=="Public Rowan"&&Values().SequenceEqual(expected),"Direct-wallet progress and social name were mixed");
            Require(Label("Selection status")==string.Format(OnlineProfileText83.T("Records"),7,9),"Remote records did not use the social snapshot");
            Require(ReadAppearance().Snapshot.displayName=="Rowan"&&repository.Read().stars==178,"Social display changed local data");
            shot=CapturePlate("ConnectedRecords.png");while(shot.MoveNext())yield return shot.Current;
            SetRewardField(profile,"onlineProfile",null);social.Dispose();
            yield return null;
            Require(Label("Player name")=="Rowan"&&Values().SequenceEqual(expected)&&Label("Selection status")=="","Local display did not recover after the social session closed");
            Button("Edit name").onClick.Invoke();
            Require(Button("Save").IsInteractable()&&profile.GetComponentInChildren<InputField>().interactable,"Local rename remained disabled after an offline server account");
            Button("Cancel").onClick.Invoke();
            File.WriteAllText(Path.Combine(ScreenshotFolder,"Checks.txt"),"PASS: local header, four saved stats, invalid and valid rename, reopened preferences, authority change, offline server, confirmed social records and local restoration. Three real Unity Game View captures.");
            Debug.Log("LOCAL_PROFILE_AUTHORITY_CHECKS_PASSED");
        }
    }
}
#endif
