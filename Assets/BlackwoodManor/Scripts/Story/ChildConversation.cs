using System;
using System.Collections;
using System.Diagnostics;
using System.Text;
using Blackwood.AI;
using Blackwood.Core;
using UnityEngine;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Blackwood.Story
{
    public static class ChildConversation
    {
        public static long LastLatencyMs { get; private set; } = -1;
        public static bool LastWasFallback { get; private set; }
        private static readonly HttpClient http = new HttpClient(new HttpClientHandler
        {
            AllowAutoRedirect = false,
            UseProxy = false
        });
        private static bool soloPending;
        private static bool ollamaFallbackLogged;

        internal static bool OllamaDisabled =>
            Environment.GetEnvironmentVariable("BW_OLLAMA_ENABLED") == "0";

        internal static void LogOllamaFallbackOnce(string reason)
        {
            if (ollamaFallbackLogged) return;
            ollamaFallbackLogged = true;
            UnityEngine.Debug.Log($"[BW_AI] Ollama {reason}; using scripted dialogue.");
        }
        private static float soloReadyAt;

        [Serializable] private class Options { public int num_predict; public float temperature; }
        [Serializable] private class Request { public string model, system, prompt; public bool stream; public Options options; }
        [Serializable] private class Reply { public string response; }

        public static bool CanAsk(StoryChildWisp wisp)
        {
            var ctrl = M0SliceController.Instance;
            return wisp != null && ctrl?.AIConfig != null && wisp.CanInteract() &&
                ctrl.Loop.GetChildProgress(wisp.ChildKey)?.stage >= ChildStage.NhanRa;
        }

        public static void AskSolo(StoryChildWisp wisp, string question)
        {
            if (soloPending || Time.unscaledTime < soloReadyAt || !CanAsk(wisp)) return;
            var ctrl = M0SliceController.Instance;
            var loop = ctrl.Loop;
            int day = loop.currentDay;
            soloPending = true;
            ctrl.StartCoroutine(Answer(ctrl, wisp.ChildKey, question, Loc.IsEnglish, (answer, elapsed, fallback) =>
            {
                soloPending = false;
                soloReadyAt = Time.unscaledTime + 1f;
                if (ctrl != null && ctrl.Loop == loop && loop.currentDay == day && loop.IsNight &&
                    GameFlow.IsPlaying && !ctrl.IsCampaignEnded && !loop.IsChildFreed(wisp.ChildKey))
                    Present(answer, elapsed, fallback);
            }));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            soloPending = false;
            soloReadyAt = 0f;
            LastLatencyMs = -1;
            LastWasFallback = false;
            ollamaFallbackLogged = false;
        }

        public static IEnumerator Answer(M0SliceController ctrl, string key, string question, bool english,
            Action<string, long, bool> complete)
        {
            var def = ctrl.GetChildDef(key);
            var progress = ctrl.Loop.GetChildProgress(key);
            var config = ctrl.AIConfig;
            string answer = "";
            var timer = Stopwatch.StartNew();
            if (def != null && progress != null && TryUrl(config, out string url))
            {
                var payload = new Request
                {
                    model = Environment.GetEnvironmentVariable("BW_OLLAMA_MODEL"),
                    system = ChildConversationPrompt.Build(def, progress, english),
                    prompt = question,
                    options = new Options { num_predict = Mathf.Clamp(config.maxTokens, 16, 160),
                        temperature = Mathf.Clamp01(config.temperature) }
                };
                if (string.IsNullOrWhiteSpace(payload.model)) payload.model = config.model;
                using (var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(
                    Mathf.Clamp(config.timeoutSeconds, 1, 30))))
                {
                    var pending = Generate(url, JsonUtility.ToJson(payload), deadline.Token);
                    while (!pending.IsCompleted) yield return null;
                    if (pending.Status != TaskStatus.RanToCompletion || string.IsNullOrEmpty(pending.Result))
                        LogOllamaFallbackOnce("unavailable");
                    if (pending.Status == TaskStatus.RanToCompletion && !string.IsNullOrEmpty(pending.Result))
                    {
                        try { answer = ChildConversationPrompt.CleanAnswer(JsonUtility.FromJson<Reply>(pending.Result)?.response); }
                        catch (ArgumentException) { }
                    }
                }
            }
            bool fallback = string.IsNullOrEmpty(answer) ||
                ChildConversationPrompt.ContainsSolution(answer, def, progress);
            if (fallback) answer = Fallback(def, progress, english);
            LastLatencyMs = timer.ElapsedMilliseconds;
            LastWasFallback = fallback;
            complete(answer, LastLatencyMs, fallback);
        }

        private static async Task<string> Generate(string url, string body, CancellationToken cancel)
        {
            try
            {
                using (var content = new StringContent(body, Encoding.UTF8, "application/json"))
                using (var reply = await http.PostAsync(url, content, cancel).ConfigureAwait(false))
                    return reply.IsSuccessStatusCode
                        ? await reply.Content.ReadAsStringAsync().ConfigureAwait(false) : null;
            }
            catch (HttpRequestException) { return null; }
            catch (OperationCanceledException) { return null; }
        }

        private static bool TryUrl(BlackwoodAIConfig config, out string url)
        {
            url = "";
            if (config == null || OllamaDisabled) return false;
            string endpoint = Environment.GetEnvironmentVariable("BW_OLLAMA_URL");
            if (string.IsNullOrWhiteSpace(endpoint)) endpoint = config.url;
            if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttp ||
                !string.IsNullOrEmpty(uri.UserInfo) || !(uri.IsLoopback || uri.Host == "ollama")) return false;
            url = uri.GetLeftPart(UriPartial.Authority) + "/api/generate";
            return true;
        }

        private static string Fallback(StoryChildAsset def, ChildProgressEntry progress, bool english)
        {
            if (def == null || def.lines.Count == 0) return english ? "I'm scared..." : "Em sợ lắm...";
            int stage = progress?.stage >= ChildStage.CamOn ? 2 : 1;
            if (!english) return def.lines[Mathf.Min(stage, def.lines.Count - 1)];
            // Lời thoại dự phòng tiếng Anh tương ứng với câu nhận tên / nhận di vật.
            return stage == 1 ? $"{def.shortName}: You know my name? Hide, she's coming!" :
                $"{def.shortName}: You brought it back... Thank you.";
        }

        public static void Present(string answer, long elapsed, bool fallback)
        {
            LastLatencyMs = elapsed;
            LastWasFallback = fallback;
            var hud = BlackwoodHUD.Instance;
            if (hud == null) return;
            string visible = hud.FilterSubtitleGlyphs(answer);
            if (!string.IsNullOrWhiteSpace(visible)) BlackwoodHUD.Subtitle(visible, 6f);
        }
    }
}
