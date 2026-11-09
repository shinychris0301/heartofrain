using System;
using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;
using HeartOfTheRain.App.RuStore;

namespace HeartOfTheRain.App.OnlineIdentity {
    // The VK SDK returns only a short-lived code. The game sends it once to
    // its authenticated backend; the PKCE verifier and account mutation never
    // enter an Android callback or an animation/UI handler.
    public static class VkNativeAuthorization209 {
        [Serializable] sealed class NativeResult { public string status,code,deviceId; }
        [Serializable] sealed class CodeBody { public string flowId,state,code,deviceId; }
        static bool ValidProof(string value)=>!string.IsNullOrEmpty(value)&&Regex.IsMatch(value,@"^[A-Za-z0-9_-]{43}$");
        public static bool ValidIntent(string flow,string state,string challenge)=>IdentityProtocol82.Id(flow)&&ValidProof(state)&&ValidProof(challenge);

        public static IEnumerator Run(string origin,Func<string> access,string flow,string state,string challenge,Action<bool,string> done){
            if(done==null)yield break;
            if(!ValidIntent(flow,state,challenge)||!RuStoreBackendClient.IsAllowedOrigin(origin,false)){
                done(false,"VkNativeIntentInvalid");yield break;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidJavaClass bridge=null;AndroidJavaClass unity=null;AndroidJavaObject activity=null;
            try{
                bridge=new AndroidJavaClass("com.heartoftherain.identity.VkNativeBridge209");
                unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                activity=unity.GetStatic<AndroidJavaObject>("currentActivity");
                if(activity==null||!bridge.CallStatic<bool>("begin",activity,state,challenge)){
                    done(false,"VkNativeUnavailable");yield break;
                }
            }catch(Exception){done(false,"VkNativeUnavailable");yield break;}
            string result=null;float started=Time.realtimeSinceStartup;
            try{
                while(result==null&&Time.realtimeSinceStartup-started<590f){
                    try{result=bridge.CallStatic<string>("takeResult");}
                    catch(Exception){result="{\"status\":\"failed\"}";}
                    if(result==null)yield return null;
                }
            }finally{activity?.Dispose();unity?.Dispose();bridge?.Dispose();}
            if(result==null){done(false,"VkNativeTimedOut");yield break;}
            NativeResult native;
            try{native=JsonUtility.FromJson<NativeResult>(result);}catch(Exception){native=null;}
            result=null;
            if(native==null||native.status!="code"||string.IsNullOrEmpty(native.code)||native.code.Length>4096
                ||string.IsNullOrEmpty(native.deviceId)||native.deviceId.Length>512){done(false,"VkNativeAuthorizationEnded");yield break;}
            string token=null;
            try{token=access();}catch(Exception){}
            if(!IdentityProtocol82.Secret(token)){done(false,"VkNativeSessionChanged");yield break;}
            var body=new CodeBody{flowId=flow,state=state,code=native.code,deviceId=native.deviceId};
            UnityWebRequest request=null;
            try{
                request=new UnityWebRequest(new Uri(new Uri(origin),"/v1/identity/vk/native/code").ToString(),"POST");
                request.redirectLimit=0;request.timeout=20;
                request.uploadHandler=new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));
                request.downloadHandler=new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type","application/json");
                request.SetRequestHeader("Accept","application/json");
                request.SetRequestHeader("Authorization","Bearer "+token);
                body.code=null;native.code=null;token=null;
                yield return request.SendWebRequest();
                bool ok=request.result==UnityWebRequest.Result.Success&&request.responseCode==200;
                done(ok,ok?null:"VkNativeExchangeFailed");
            }finally{request?.Dispose();}
#else
            done(false,"VkNativeAndroidRequired");
#endif
        }
    }
}
