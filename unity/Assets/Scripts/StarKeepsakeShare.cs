using System;
using System.IO;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#else
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
#endif
using UnityEngine;

namespace Echoes
{
    internal sealed class StarKeepsakeShare : IDisposable
    {
        public string LocalPath { get; }
        public Texture2D Qr { get; private set; }

#if UNITY_WEBGL && !UNITY_EDITOR
        private readonly byte[] png;
        public bool Publishing => false;
        [DllImport("__Internal")] private static extern void EchoesDownloadKeepsake(byte[] image, int size);
#else
        private const string ShareBase = "https://echoes-keepsakes-1209.tanbowl.chatgpt.site/p/";
        private const string UploadKey = "ECHOES_KEEPSAKE_UPLOAD_TOKEN";
        private static readonly HttpClient Client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) {
            Timeout = TimeSpan.FromSeconds(12)
        };
        private readonly string url;
        private Task<bool> publication;
        public bool Publishing => publication != null;
#endif

        public StarKeepsakeShare(byte[] png)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            this.png = png;
#else
            try
            {
                string folder = Path.Combine(Application.persistentDataPath, "Star Sea keepsakes");
                Directory.CreateDirectory(folder);
                LocalPath = Path.Combine(folder, "Echoes-of-Light-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".png");
                File.WriteAllBytes(LocalPath, png);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                LocalPath = null;
                Debug.LogWarning("Could not write the Star Sea keepsake: " + e.Message);
            }

            string key = Environment.GetEnvironmentVariable(UploadKey);
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            if (string.IsNullOrEmpty(key)) key = Environment.GetEnvironmentVariable(UploadKey, EnvironmentVariableTarget.User);
#endif
            if (string.IsNullOrWhiteSpace(key)) return;
            url = ShareBase + Guid.NewGuid().ToString("N");
            publication = PublishAsync(url, png, key);
#endif
        }

        public void Update()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            if (publication == null || !publication.IsCompleted) return;
            bool ready = publication.Status == TaskStatus.RanToCompletion && publication.Result;
            if (publication.IsFaulted)
                Debug.LogWarning("Star Sea keepsake upload failed: " + publication.Exception.GetBaseException().GetType().Name);
            publication = null;
            if (ready) Qr = StarKeepsakeQr.Texture(url);
#endif
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        private static async Task<bool> PublishAsync(string url, byte[] png, string key)
        {
            const int attempts = 3;
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                try
                {
                    using var request = new HttpRequestMessage(HttpMethod.Put, url) { Content = new ByteArrayContent(png) };
                    request.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
                    request.Headers.Add("X-Echoes-Upload-Key", key);
                    using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);
                    if (response.StatusCode == HttpStatusCode.NoContent) return true;
                    int code = (int)response.StatusCode;
                    if (code != 408 && code != 429 && code < 500) return false;
                }
                catch (HttpRequestException) { }
                catch (OperationCanceledException) { }
                if (attempt + 1 < attempts) await Task.Delay(650 * (attempt + 1)).ConfigureAwait(false);
            }
            return false;
        }
#endif

        public void Open()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            EchoesDownloadKeepsake(png, png.Length);
#else
            if (LocalPath != null) Application.OpenURL(new Uri(Path.GetDirectoryName(LocalPath)).AbsoluteUri);
#endif
        }

        public void Dispose()
        {
            if (Qr != null) UnityEngine.Object.Destroy(Qr);
        }
    }
}
