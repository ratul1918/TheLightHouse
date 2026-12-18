using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace TheLightHouse
{
    [Serializable] public sealed class CloudSavePayload
    {
        public string act;
        public string checkpoint;
        public string itemsJson;
        public string pagesJson;
        public string flagsJson;
        public string optionsJson;
        public int version;
        public string updatedAt;
        public int slotIndex;
        [NonSerialized] internal int localVersion;
        [NonSerialized] internal GameSaveData localData;
    }

    public sealed class CloudSaveClient : MonoBehaviour
    {
        [SerializeField, Min(.1f)] float timeoutSeconds = 10f;
        NetworkConfig config;
        AuthClient auth;
        internal string SessionToken => auth ? auth.Token : null;

        public void Configure(NetworkConfig value, AuthClient client) { config = value; auth = client; }
        internal string Username => auth ? auth.Username : null;
        [Serializable] sealed class Conflict { public CloudSavePayload serverCopy; }
        public void GetSave(Action<CloudSavePayload, string> completed) => GetSave(1, completed);
        public void GetSave(int slot, Action<CloudSavePayload, string> completed) =>
            StartCoroutine(Request("/save?slot=" + slot, UnityWebRequest.kHttpVerbGET, null, completed));
        public void PutSave(CloudSavePayload payload, Action<CloudSavePayload, string> completed) =>
            StartCoroutine(Request("/save?slot=" + Mathf.Clamp(payload.slotIndex, 1, 3), UnityWebRequest.kHttpVerbPUT, JsonUtility.ToJson(payload), completed));
        public void StartRun(Action<string> completed, bool ranked=false) => StartCoroutine(RunRequest("/runs/start" +
            (ranked ? "?edition=2.2&difficulty="+KeeperProfile.Current.difficulty+"&assisted="+(CoastClient.Current?.Assisted==true?"true":"false") : ""), null, value => completed?.Invoke(value)));
        public void EndRun(string id, string outcome, int deaths, int duration) {
            if (string.IsNullOrEmpty(id)) return;
            StartCoroutine(RunRequest("/runs/" + id + "/end", JsonUtility.ToJson(new RunEnd { outcome=outcome, deaths=deaths, durationSeconds=duration }), null));
        }
        public void GetRunHistory(int page, Action<string> completed) => StartCoroutine(History(page, completed));

        IEnumerator History(int page, Action<string> completed)
        {
            string token = SessionToken;
            if (!config || string.IsNullOrEmpty(token)) { completed?.Invoke(null); yield break; }
            using var request = UnityWebRequest.Get(config.BaseUrl + "/runs?page=" + Mathf.Max(0, page));
            request.timeout = Mathf.CeilToInt(timeoutSeconds);
            request.SetRequestHeader("Authorization", "Bearer " + token);
            UnityWebRequestAsyncOperation operation = null;
            try { operation = request.SendWebRequest(); } catch (InvalidOperationException) { }
            if (operation == null) { completed?.Invoke(null); yield break; }
            yield return operation;
            if (SessionToken != token) yield break;
            if (request.responseCode == 401) auth.Invalidate(token);
            completed?.Invoke(request.result == UnityWebRequest.Result.Success ? request.downloadHandler.text : null);
        }

        [Serializable] sealed class RunEnd { public string outcome; public int deaths; public int durationSeconds; }
        [Serializable] sealed class RunResult { public string id; }
        IEnumerator RunRequest(string path, string body, Action<string> completed)
        {
            string token = SessionToken;
            if (config == null || string.IsNullOrEmpty(token)) yield break;
            using var request = new UnityWebRequest(config.BaseUrl + path, UnityWebRequest.kHttpVerbPOST);
            request.downloadHandler = new DownloadHandlerBuffer();
            if (body != null) request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
            request.timeout = Mathf.CeilToInt(timeoutSeconds); request.SetRequestHeader("Authorization", "Bearer " + token);
            if (body != null) request.SetRequestHeader("Content-Type", "application/json");
            UnityWebRequestAsyncOperation operation = null;
            try { operation = request.SendWebRequest(); } catch (InvalidOperationException) { }
            if (operation == null) yield break;
            yield return operation;
            if (token != SessionToken) yield break;
            if (request.responseCode == 401) auth.Invalidate(token);
            if (request.result != UnityWebRequest.Result.Success || completed == null) yield break;
            string id = null;
            try { id = JsonUtility.FromJson<RunResult>(request.downloadHandler.text)?.id; }
            catch (ArgumentException) { }
            if (Guid.TryParse(id, out _)) completed(id);
        }
        IEnumerator Request(string path, string method, string body, Action<CloudSavePayload, string> completed)
        {
            string token = SessionToken;
            if (config == null || string.IsNullOrEmpty(token)) { completed?.Invoke(null, "offline"); yield break; }
            using var request = new UnityWebRequest(config.BaseUrl + path, method);
            if (body != null) request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = Mathf.CeilToInt(timeoutSeconds);
            request.SetRequestHeader("Authorization", "Bearer " + token);
            if (body != null) request.SetRequestHeader("Content-Type", "application/json");
            UnityWebRequestAsyncOperation operation = null;
            try { operation = request.SendWebRequest(); } catch (InvalidOperationException) { }
            if (operation == null) { completed?.Invoke(null, "unavailable"); yield break; }
            yield return operation;
            if (token != SessionToken) { completed?.Invoke(null, "session_changed"); yield break; }
            if (request.result == UnityWebRequest.Result.Success || request.responseCode == 409)
            {
                bool conflict = request.responseCode == 409;
                CloudSavePayload copy = null;
                try
                {
                    string reply = request.downloadHandler.text;
                    copy = conflict ? JsonUtility.FromJson<Conflict>(reply)?.serverCopy :
                        JsonUtility.FromJson<CloudSavePayload>(reply);
                }
                catch (ArgumentException) { }
                if (copy != null && (copy.version <= 0 || string.IsNullOrWhiteSpace(copy.checkpoint) ||
                    string.IsNullOrWhiteSpace(copy.act) || string.IsNullOrWhiteSpace(copy.flagsJson) ||
                    string.IsNullOrWhiteSpace(copy.pagesJson) || string.IsNullOrWhiteSpace(copy.itemsJson) ||
                    string.IsNullOrWhiteSpace(copy.optionsJson))) copy = null;
                completed?.Invoke(copy, conflict ? "conflict" : copy == null ? "invalid" : null);
            }
            else
            {
                if (request.responseCode == 401) auth.Invalidate(token);
                completed?.Invoke(null, request.responseCode switch
                {
                    401 => "unauthorized", 404 => "not_found", 400 => "invalid",
                    413 => "invalid", _ => "unavailable"
                });
            }
        }
    }
}
