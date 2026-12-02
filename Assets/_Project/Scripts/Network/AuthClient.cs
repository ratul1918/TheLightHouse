using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace TheLightHouse
{
    public sealed class AuthClient : MonoBehaviour
    {
        public enum SignInResult { Success, Rejected, Unavailable, Duplicate }
        [SerializeField, Min(1)] int timeoutSeconds = 10;
        [Serializable] sealed class Credentials { public string username; public string password; }
        [Serializable] sealed class AccountResponse { public string username; }
        [Serializable] sealed class TokenResponse { public string token; }
        public event Action<string> TokenAccepted;
        public string Token { get; private set; }
        public string Username { get; private set; }
        public bool AccountVerified { get; private set; }
        int generation;
        public void Authenticate(NetworkConfig config, Action<string> completed) => StartCoroutine(AuthenticateRoutine(config, completed));
        public void SignIn(NetworkConfig config, string username, string password, bool register, Action<SignInResult> completed)
        {
            int requestGeneration = ++generation;
            string path = register ? "/auth/register" : "/auth/login";
            StartCoroutine(Send(config.BaseUrl + path, username, password, (token, result) =>
            {
                if (requestGeneration != generation) return;
                if (result == SignInResult.Success) SetToken(config, username, token);
                completed?.Invoke(result);
            }));
        }

        internal void Invalidate(string token)
        {
            if (Token == token) ClearSession();
        }

        public void SignOut()
        {
            string token = Token;
            ClearSession();
            var config = Resources.Load<NetworkConfig>("NetworkConfig");
            if (config && !string.IsNullOrEmpty(token)) StartCoroutine(Logout(config, token));
        }

        IEnumerator Logout(NetworkConfig config, string token)
        {
            using var request = UnityWebRequest.Post(config.BaseUrl + "/auth/logout", string.Empty, "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + token);
            request.timeout = timeoutSeconds;
            UnityWebRequestAsyncOperation operation = null;
            try { operation = request.SendWebRequest(); } catch (InvalidOperationException) { }
            if (operation != null) yield return operation;
        }

        void ClearSession()
        {
            generation++;
            Token = null;
            AccountVerified = false;
            Username = null;
            PlayerPrefs.DeleteKey("lighthouse.username");
            TokenAccepted?.Invoke(null);
        }

        IEnumerator AuthenticateRoutine(NetworkConfig config, Action<string> completed)
        {
            int requestGeneration = ++generation;
            string user = Environment.GetEnvironmentVariable("LIGHTHOUSE_DEMO_USER");
            string password = Environment.GetEnvironmentVariable("LIGHTHOUSE_DEMO_PASSWORD");
            if (string.IsNullOrWhiteSpace(user) || string.IsNullOrEmpty(password))
            {
                completed?.Invoke(null);
                yield break;
            }

            yield return Send(config.BaseUrl + "/auth/register", user, password, null);
            string token = null;
            yield return Send(config.BaseUrl + "/auth/login", user, password, (value, _) => token = value);
            if (requestGeneration != generation) yield break;
            if (token != null) SetToken(config, user, token);
            completed?.Invoke(token);
        }
        void SetToken(NetworkConfig config, string username, string token)
        {
            Token = token;
            Username = username;
            PlayerPrefs.SetString("lighthouse.username", username);
            AccountVerified = false;
            TokenAccepted?.Invoke(token);
            StartCoroutine(VerifyAccount(config, token));
        }

        IEnumerator VerifyAccount(NetworkConfig config, string token)
        {
            using var request = UnityWebRequest.Get(config.BaseUrl + "/auth/me");
            request.SetRequestHeader("Authorization", "Bearer " + token);
            request.timeout = timeoutSeconds;
            UnityWebRequestAsyncOperation operation = null;
            try { operation = request.SendWebRequest(); } catch (InvalidOperationException) { }
            if (operation == null) yield break;
            yield return operation;
            if (Token != token) yield break;
            if (request.responseCode == 401) Invalidate(token);
            else if (request.result == UnityWebRequest.Result.Success)
                AccountVerified = JsonUtility.FromJson<AccountResponse>(request.downloadHandler.text)?.username == Username;
        }

        IEnumerator Send(string url, string username, string password, Action<string, SignInResult> completed)
        {
            string body = JsonUtility.ToJson(new Credentials { username = username, password = password });
            using var request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)),
                downloadHandler = new DownloadHandlerBuffer()
            };
            request.timeout = timeoutSeconds;
            request.SetRequestHeader("Content-Type", "application/json");
            UnityWebRequestAsyncOperation requestOperation = null;
            try { requestOperation = request.SendWebRequest(); }
            catch (InvalidOperationException) { }
            if (requestOperation == null)
            {
                completed?.Invoke(null, SignInResult.Unavailable);
                yield break;
            }
            yield return requestOperation;
            string token = null;
            if (request.result == UnityWebRequest.Result.Success)
            {
                try { token = JsonUtility.FromJson<TokenResponse>(request.downloadHandler.text)?.token; }
                catch (ArgumentException) { }
            }
            var result = !string.IsNullOrEmpty(token) ? SignInResult.Success :
                request.responseCode == 409 ? SignInResult.Duplicate :
                request.responseCode is >= 400 and < 500 ? SignInResult.Rejected : SignInResult.Unavailable;
            completed?.Invoke(token, result);
        }
    }
}
