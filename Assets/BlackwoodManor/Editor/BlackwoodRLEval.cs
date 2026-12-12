using System;
using System.IO;
using System.Linq;
using Blackwood.AI.RL;
using Unity.InferenceEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Blackwood.EditorTools
{
    [InitializeOnLoad]
    public static class BlackwoodRLEval
    {
        private const string Active = "Blackwood.RL2.Evaluation";
        private const string MainScene = "Assets/BlackwoodManor/Scenes/BW_Main.unity";
        private const string Output = "Tools/ML/rl/out/eval.json";
        private static PeakeAgent peake;
        private static int nextProgress;

        [Serializable]
        private sealed class Results
        {
            public int episodesPerPolicy = PeakeAgent.EvaluationEpisodesPerPolicy;
            public PeakeAgent.EvaluationEpisode[] episodes;
            public Metrics[] summary;
        }

        [Serializable]
        private sealed class Metrics
        {
            public string policy;
            public string personality;
            public int episodes;
            public int catches;
            public float catchRate;
            public float meanCatchSeconds;
            public int blinds;
        }

        static BlackwoodRLEval()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("Blackwood/ML/Evaluate Peake (200 paired episodes)")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorSceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Dừng Play Mode và lưu cảnh đang sửa trước khi đánh giá.");
            if (AssetDatabase.LoadAssetAtPath<ModelAsset>(BlackwoodPeakePolicySetup.ModelPath) == null)
                throw new InvalidOperationException("Thiếu chính sách Peake đã import.");

            EditorSceneManager.OpenScene(BlackwoodBuildTools.ArenaScenePath);
            SessionState.SetBool(Active, true);
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Active, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                try
                {
                    Application.runInBackground = true;
                    QualitySettings.vSyncCount = 0;
                    Application.targetFrameRate = -1;
                    Time.timeScale = 60f;
                    foreach (var camera in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                        camera.enabled = false;
                    foreach (var overlay in UnityEngine.Object.FindObjectsByType<RLArenaDebugOverlay>(FindObjectsSortMode.None))
                        overlay.enabled = false;

                    peake = UnityEngine.Object.FindFirstObjectByType<PeakeAgent>();
                    peake.StartEvaluation(AssetDatabase.LoadAssetAtPath<ModelAsset>(BlackwoodPeakePolicySetup.ModelPath));
                    nextProgress = 50;
                    EditorApplication.update += Poll;
                }
                catch (Exception error) { Abort(error); }
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.update -= Poll;
                SessionState.EraseBool(Active);
                EditorSceneManager.OpenScene(MainScene);
            }
        }

        private static void Poll()
        {
            try
            {
                if (peake.Evaluation.Count >= nextProgress)
                {
                    Debug.Log($"RL EVAL progress={peake.Evaluation.Count}/600");
                    nextProgress += 50;
                }
                if (!peake.EvaluationFinished) return;
                if (peake.EvaluationError != null) throw new InvalidOperationException(peake.EvaluationError);

                var episodes = peake.Evaluation.ToArray();
                var summary = episodes.GroupBy(e => (e.policy, e.personality))
                    .Select(g => Summarize(g.Key.policy, g.Key.personality, g.ToArray()))
                    .Concat(episodes.GroupBy(e => e.policy)
                        .Select(g => Summarize(g.Key, "all", g.ToArray()))).ToArray();
                File.WriteAllText(Output, JsonUtility.ToJson(new Results { episodes = episodes, summary = summary }, true));
                float Rate(string policy) => summary.Single(m => m.policy == policy && m.personality == "all").catchRate;
                Debug.Log($"RL EVAL fsm_catch={Rate("fsm"):P1} rl_catch={Rate("rl"):P1} random_catch={Rate("random"):P1}");
                EditorApplication.update -= Poll;
                EditorApplication.isPlaying = false;
            }
            catch (Exception error) { Abort(error); }
        }

        private static Metrics Summarize(string policy, string personality, PeakeAgent.EvaluationEpisode[] episodes)
        {
            var caught = episodes.Where(e => e.caught).ToArray();
            return new Metrics
            {
                policy = policy,
                personality = personality,
                episodes = episodes.Length,
                catches = caught.Length,
                catchRate = (float)caught.Length / episodes.Length,
                meanCatchSeconds = caught.Length == 0 ? -1f : caught.Average(e => e.seconds),
                blinds = episodes.Sum(e => e.blinds)
            };
        }

        private static void Abort(Exception error)
        {
            Debug.LogError($"RL EVAL failed: {error}");
            EditorApplication.update -= Poll;
            EditorApplication.isPlaying = false;
        }
    }
}
