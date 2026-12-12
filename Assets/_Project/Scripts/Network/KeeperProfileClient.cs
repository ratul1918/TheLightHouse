using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace TheLightHouse
{
    internal static class KeeperProfileClient
    {
        internal static IEnumerator Exchange(AuthClient auth, KeeperProfile draft, Action<KeeperProfile> done)
        {
            var token=auth ? auth.Token : null;
            var config=Resources.Load<NetworkConfig>("NetworkConfig");
            if (string.IsNullOrEmpty(token) || !config) { done(null); yield break; }
            using var request = new UnityWebRequest(config.BaseUrl+"/profile",draft==null?"GET":"PUT");
            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout=6;
            request.SetRequestHeader("Authorization","Bearer "+token);
            if (draft!=null)
            {
                request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(draft)));
                request.SetRequestHeader("Content-Type","application/json");
            }
            UnityWebRequestAsyncOperation op=null;
            try { op=request.SendWebRequest(); } catch (InvalidOperationException) { }
            if (op!=null) yield return op;
            KeeperProfile result=null;
            if (auth && token==auth.Token && request.result==UnityWebRequest.Result.Success)
            {
                try { result=JsonUtility.FromJson<KeeperProfile>(request.downloadHandler.text); }
                catch (ArgumentException) { }
            }
            if (request.responseCode==401 && auth) auth.Invalidate(token);
            done(result);
        }
    }
}
