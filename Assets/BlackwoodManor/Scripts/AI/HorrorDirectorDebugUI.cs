using Blackwood.Core;
using Blackwood.Net;
using Blackwood.Story;
using UnityEngine;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine.InputSystem;
#endif

namespace Blackwood.AI
{
    public sealed class HorrorDirectorDebugUI : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private bool show;
        private YoloDetector vision;

        private void Start() => vision = FindFirstObjectByType<YoloDetector>();

        private void Update()
        {
            if (!ServerBootstrap.IsRequested && GameFlow.IsPlaying &&
                !ModalUI.IsAnyOpen && Keyboard.current?.f3Key.wasPressedThisFrame == true) show = !show;
        }

        private void OnGUI()
        {
            if (!show || !GameFlow.IsPlaying || ServerBootstrap.IsRequested) return;
            var peake = HousekeeperAI.Instance;
            if (peake == null) return;
            var last = ChildConversation.LastLatencyMs;
            string latency = last < 0 ? "-" : $"{last} ms ({(ChildConversation.LastWasFallback ? "fallback" : "Ollama")})";

            GUILayout.BeginArea(new Rect(20, 155, 660, 255), GUI.skin.box);
            GUILayout.Label($"Peake / FSM: {peake.State}");
            if (M0SliceController.IsNetworkReplica) GUILayout.Label("Director runs on server");
            else
            {
                var coop = peake.CoopFactors;
                GUILayout.Label($"Tension: {peake.Tension:0.00}");
                GUILayout.Label($"Patrol speed: {peake.PatrolSpeedFactor:0.00}   Rest: {peake.PatrolRestFactor:0.00}");
                GUILayout.Label($"Nearby visit: {peake.NearbyVisitChance:P0}   Target: {peake.TargetReason}");
                GUILayout.Label($"Co-op speed: {coop.Speed:0.00}   Hearing: {coop.Hearing:0.00}   Sight: {coop.Sight:0.00}");
                GUILayout.Label($"Co-op rest: {coop.Rest:0.00}   Blind: {coop.Blind:0.00}");
            }
            GUILayout.Label($"Last LLM response: {latency}");
            if (M0SliceController.IsNetworkReplica) GUILayout.Label(T.Get("debug.peake.server"));
            else
            {
                GUILayout.Label(T.Format("debug.peake.mode", T.Get(peake.UsesPeakePolicy ? "ui.peake_ml" : "ui.peake_classic")));
                if (peake.UsesPeakePolicy) GUILayout.Label(peake.PeakePolicyDebug);
            }
            if (vision != null)
                GUILayout.Label(T.Format("debug.vision.stats", vision.Detections.Count,
                    vision.LastMilliseconds, vision.OnFps, vision.OffFps));
            GUILayout.EndArea();
        }
#endif
    }
}
