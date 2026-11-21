#if UNITY_EDITOR
using System;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class CandidateSceneBuilder264 {
        public static void Run(){
            const string root="Assets/HeartOfTheRain/Verification/Review264/";
            var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
            var floor=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L004_FloorCandidate_R1.json");
            var violet=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L007_VioletCandidate_R1.json");
            if(!ui||!floor||!violet)throw new InvalidOperationException("Candidate inputs missing");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var host=new GameObject("Android candidate gameplay device test").AddComponent<CandidateDeviceHarness264>();
            host.uiAssets=ui;host.floorCandidate=floor;host.violetCandidate=violet;
            string scenePath=root+"CandidateDevice264.unity";
            if(!EditorSceneManager.SaveScene(scene,scenePath))throw new InvalidOperationException("Could not save candidate scene");
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scenePath,true)};
            var target=NamedBuildTarget.Android;
            string defines=PlayerSettings.GetScriptingDefineSymbols(target);
            if(!Array.Exists(defines.Split(';'),x=>x=="HOTR_INTERNAL_LEVEL_PREVIEW264"))
                PlayerSettings.SetScriptingDefineSymbols(target,defines+";HOTR_INTERNAL_LEVEL_PREVIEW264");
            Debug.Log("HOTR264 candidate scene prepared in isolated project; no release source changed");
            EditorApplication.Exit(0);
        }
    }
}
#endif
