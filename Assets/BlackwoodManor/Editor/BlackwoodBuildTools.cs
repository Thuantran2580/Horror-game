using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Blackwood.EditorTools
{
    /// <summary>
    /// Công cụ build game và RL Arena từ menu hoặc dòng lệnh (-executeMethod).
    /// </summary>
    public static class BlackwoodBuildTools
    {
        public const string ArenaScenePath = "Assets/BlackwoodManor/Scenes/BW_RLArena.unity";
        public const string RLArenaWinDir = "Builds/RLArena";
        public const string RLArenaWinExe = "BW_RLArena.exe";
        public const string RLArenaLinuxDir = "Builds/RLArenaLinux";
        public const string RLArenaLinuxExe = "BW_RLArena.x86_64";

        [MenuItem("Blackwood/Build/Linux Server")]
        public static void BuildLinuxServer()
        {
            const string playerSettingsPath = "ProjectSettings/ProjectSettings.asset";
            const string connectSettingsPath = "ProjectSettings/UnityConnectSettings.asset";
            byte[] playerSettingsOnDisk = File.ReadAllBytes(playerSettingsPath);
            byte[] connectSettingsOnDisk = File.ReadAllBytes(connectSettingsPath);
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath(playerSettingsPath)[0]);
            var submitAnalytics = settings.FindProperty("submitAnalytics");
            bool previousSubmitAnalytics = submitAnalytics.boolValue;
            var connectSettings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath(connectSettingsPath)[0]);
            var connectEnabled = connectSettings.FindProperty("m_Enabled");
            bool previousConnectEnabled = connectEnabled.boolValue;
            bool initializeAnalytics = UnityEditor.Analytics.AnalyticsSettings.initializeOnStartup;
            try
            {
                // Analytics truy vấn motion vectors khi khởi động, trong khi server đã bỏ shader dựng hình.
                submitAnalytics.boolValue = false;
                settings.ApplyModifiedPropertiesWithoutUndo();
                UnityEditor.Analytics.AnalyticsSettings.initializeOnStartup = false;
                BuildGame(BuildTarget.StandaloneLinux64, StandaloneBuildSubtarget.Server,
                    "Builds/Server/BlackwoodServer.x86_64");
            }
            finally
            {
                UnityEditor.Analytics.AnalyticsSettings.initializeOnStartup = initializeAnalytics;
                // Unity cũng có thể tắt cờ Connect khi tuần tự hóa cấu hình server.
                connectSettings.Update();
                connectEnabled.boolValue = previousConnectEnabled;
                connectSettings.ApplyModifiedPropertiesWithoutUndo();
                settings.Update();
                submitAnalytics.boolValue = previousSubmitAnalytics;
                settings.ApplyModifiedPropertiesWithoutUndo();
                // BuildPipeline ghi ProjectSettings khi build. Khôi phục cả nội dung trên đĩa.
                if (!File.ReadAllBytes(connectSettingsPath).SequenceEqual(connectSettingsOnDisk))
                    File.WriteAllBytes(connectSettingsPath, connectSettingsOnDisk);
                if (!File.ReadAllBytes(playerSettingsPath).SequenceEqual(playerSettingsOnDisk))
                    File.WriteAllBytes(playerSettingsPath, playerSettingsOnDisk);
            }
        }

        [MenuItem("Blackwood/Build/Windows")]
        public static void BuildWindows() =>
            BuildGame(BuildTarget.StandaloneWindows64, StandaloneBuildSubtarget.Player,
                "Builds/Windows/Blackwood.exe");

        [MenuItem("Blackwood/Build/Android")]
        public static void BuildAndroid()
        {
            const string path = "Builds/Android/Blackwood.apk";
            bool previousBundle = EditorUserBuildSettings.buildAppBundle;
            try
            {
                EditorUserBuildSettings.buildAppBundle = false;
                BuildGame(BuildTarget.Android, 0, path);
                Debug.Log($"ANDROID BUILD OK | {new FileInfo(path).Length} bytes | {path}");
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = previousBundle;
            }
        }

        private static void BuildGame(BuildTarget target, StandaloneBuildSubtarget subtarget, string path)
            => BuildGame(target, (int)subtarget, path);

        private static void BuildGame(BuildTarget target, int subtarget, string path)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Dừng Play Mode trước khi build.");

            var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length == 0)
                throw new InvalidOperationException("Build Settings chưa bật scene nào.");
            var group = BuildPipeline.GetBuildTargetGroup(target);
            if (!BuildPipeline.IsBuildTargetSupported(group, target))
                throw new InvalidOperationException($"Unity Editor chưa hỗ trợ build {target}.");

            string directory = Path.GetDirectoryName(path);
            Directory.CreateDirectory(directory);
            var summary = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                target = target,
                targetGroup = group,
                subtarget = subtarget,
                locationPathName = path,
                options = BuildOptions.CompressWithLz4HC
            }).summary;

            string status = $"[BlackwoodBuildTools] {summary.result} | {summary.totalSize} bytes | " +
                $"{summary.totalTime.TotalSeconds:0.0} s | errors={summary.totalErrors} warnings={summary.totalWarnings} -> {path}";
            File.WriteAllText(Path.Combine(directory, "build_report.txt"), status);
            if (summary.result != BuildResult.Succeeded || summary.totalErrors != 0)
                throw new InvalidOperationException(status);
            Debug.Log(status);
        }

        [MenuItem("Blackwood/ML/Build RL Arena (Windows)")]
        public static void BuildRLArenaMenu() => Debug.Log(BuildRLArena());

        [MenuItem("Blackwood/ML/Build RL Arena (Linux Headless)")]
        public static void BuildRLArenaLinuxMenu() => Debug.Log(BuildRLArenaLinux());

        /// <summary>
        /// Build môi trường RL Arena cho Windows (chạy với --no-graphics từ mlagents-learn).
        /// Gọi được bằng -executeMethod Blackwood.EditorTools.BlackwoodBuildTools.BuildRLArena
        /// </summary>
        public static string BuildRLArena()
        {
            if (EditorApplication.isPlaying)
                return "[BlackwoodBuildTools] LỖI: Không thể build khi đang Play Mode.";

            if (!File.Exists(ArenaScenePath))
                return $"[BlackwoodBuildTools] LỖI: Thiếu cảnh {ArenaScenePath}. Hãy chạy Blackwood/ML/Build RL Arena trước.";

            Directory.CreateDirectory(RLArenaWinDir);
            string outPath = Path.Combine(RLArenaWinDir, RLArenaWinExe);

            var prevTarget = EditorUserBuildSettings.activeBuildTarget;
            var prevSubtarget = EditorUserBuildSettings.standaloneBuildSubtarget;
            var prevRunInBg = PlayerSettings.runInBackground;

            try
            {
                PlayerSettings.runInBackground = true;
                var opts = new BuildPlayerOptions
                {
                    scenes = new[] { ArenaScenePath },
                    locationPathName = outPath,
                    target = BuildTarget.StandaloneWindows64,
                    targetGroup = BuildTargetGroup.Standalone,
                    subtarget = (int)StandaloneBuildSubtarget.Player,
                    options = BuildOptions.None
                };

                BuildReport report = BuildPipeline.BuildPlayer(opts);
                var s = report.summary;
                string msg = $"[BlackwoodBuildTools] BuildRLArena: {s.result} | {s.totalSize / (1024f * 1024f):0.0} MB | {s.totalTime.TotalSeconds:0.0} s | errors={s.totalErrors} warnings={s.totalWarnings} -> {outPath}";
                File.WriteAllText(Path.Combine(RLArenaWinDir, "build_report.txt"), msg);
                return msg;
            }
            finally
            {
                PlayerSettings.runInBackground = prevRunInBg;
                EditorUserBuildSettings.standaloneBuildSubtarget = prevSubtarget;
                if (EditorUserBuildSettings.activeBuildTarget != prevTarget)
                    EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, prevTarget);
            }
        }

        /// <summary>
        /// Build môi trường RL Arena Linux 64-bit Dedicated Server / headless để đóng gói chạy trên Kaggle CPU.
        /// Gọi được bằng -executeMethod Blackwood.EditorTools.BlackwoodBuildTools.BuildRLArenaLinux
        /// </summary>
        public static string BuildRLArenaLinux()
        {
            if (EditorApplication.isPlaying)
                return "[BlackwoodBuildTools] LỖI: Không thể build khi đang Play Mode.";

            if (!File.Exists(ArenaScenePath))
                return $"[BlackwoodBuildTools] LỖI: Thiếu cảnh {ArenaScenePath}.";

            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneLinux64))
                return "[BlackwoodBuildTools] LỖI: Unity Editor chưa nhận module Linux Standalone/Dedicated Server Build Support.";

            Directory.CreateDirectory(RLArenaLinuxDir);
            string outPath = Path.Combine(RLArenaLinuxDir, RLArenaLinuxExe);

            var prevTarget = EditorUserBuildSettings.activeBuildTarget;
            var prevSubtarget = EditorUserBuildSettings.standaloneBuildSubtarget;
            var prevRunInBg = PlayerSettings.runInBackground;

            try
            {
                PlayerSettings.runInBackground = true;
                // Dùng Server subtarget để bản build Linux nhẹ, chạy headless ổn định trên Kaggle không cần X11/GPU
                var opts = new BuildPlayerOptions
                {
                    scenes = new[] { ArenaScenePath },
                    locationPathName = outPath,
                    target = BuildTarget.StandaloneLinux64,
                    targetGroup = BuildTargetGroup.Standalone,
                    subtarget = (int)StandaloneBuildSubtarget.Server,
                    options = BuildOptions.None
                };

                BuildReport report = BuildPipeline.BuildPlayer(opts);
                var s = report.summary;
                string msg = $"[BlackwoodBuildTools] BuildRLArenaLinux: {s.result} | {s.totalSize / (1024f * 1024f):0.0} MB | {s.totalTime.TotalSeconds:0.0} s | errors={s.totalErrors} warnings={s.totalWarnings} -> {outPath}";
                File.WriteAllText(Path.Combine(RLArenaLinuxDir, "build_report.txt"), msg);
                return msg;
            }
            finally
            {
                PlayerSettings.runInBackground = prevRunInBg;
                EditorUserBuildSettings.standaloneBuildSubtarget = prevSubtarget;
                if (EditorUserBuildSettings.activeBuildTarget != prevTarget)
                    EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, prevTarget);
            }
        }
    }
}
