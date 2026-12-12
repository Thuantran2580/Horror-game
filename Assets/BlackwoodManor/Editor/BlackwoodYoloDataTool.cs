using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Blackwood.AI;
using Blackwood.Core;
using Blackwood.DebugTools;
using Blackwood.Interaction;
using Blackwood.Inventory;
using Blackwood.Items;
using Blackwood.Sequences;
using Blackwood.Story;
using Blackwood.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Blackwood.EditorTools
{
    /// <summary>Thu ảnh Play Mode trên slot 2, theo phòng và điều kiện ngày/đêm.</summary>
    public static class BlackwoodYoloDataTool
    {
        public const string OutputDir = "Temp/Blackwood/yolo_data";
        public const int DefaultTargetImages = 20000;

        private enum Phase { Idle, Loading, Settling, Capturing }
        private enum Shot { Peake, Wisp, Background, Room }

        private static readonly (PlayerCharacter Character, bool Night)[] Runs =
        {
            (PlayerCharacter.Evelyn, false),
            (PlayerCharacter.Evelyn, true),
            (PlayerCharacter.Alex, false),
            (PlayerCharacter.Alex, true)
        };

        private static readonly (string Name, Vector3 Ground)[] ExtraRooms =
        {
            ("hale", new Vector3(94.6f, 10.6f, -62.4f)),
            ("courtyard_south", new Vector3(84.5f, 10.12f, -46f)),
            ("courtyard_well", new Vector3(84.5f, 10.12f, -24f)),
            ("courtyard_north", new Vector3(82.5f, 10.12f, -12f)),
            ("porch", new Vector3(81f, 11f, 3f)),
            ("hale_basement_landing", new Vector3(81.45f, 0.91f, -75.85f)),
            ("hale_basement_collapse", new Vector3(93.3f, -2.94f, -95.28f)),
            ("hale_basement_morgue", new Vector3(93.14f, -2.94f, -106.48f))
        };

        private static readonly List<(Shot Kind, int Index)> shots = new List<(Shot, int)>();
        private static readonly int[] priorCounts = new int[Runs.Length];
        private static (string Name, Vector3 Ground)[] rooms;
        private static Transform[] anchors;
        private static (StoryChildWisp Actor, Transform Orb, Vector3[] Positions)[] wisps;
        private static System.Random random;
        private static Phase phase;
        private static int target, runIndex, shotIndex, retries, lastAttempt, capturesAtRequest, poseFrame;
        private static int walkedRooms, rejectedViews, groundFailures;
        private static double phaseStart;
        private static bool requested, oldAi, walking, walkedThisShot;
        private static float oldTimeScale;
        private static string output, runId, room;
        private static M0SliceController previousController;
        private static PlayerController player;
        private static CharacterController body;
        private static FlashlightItem flashlight;
        private static HousekeeperAI peake;
        private static NavMeshAgent peakeAgent;
        private static YoloDataCapture capture;
        private static readonly Collider[] groundOverlaps = new Collider[24];

        public static bool Running => phase != Phase.Idle;

        [MenuItem("Blackwood/ML/Capture YOLO Data")]
        public static void MenuCapture() => Debug.Log(Start());

        public static string Start(int targetImages = DefaultTargetImages, string outputDir = OutputDir, bool resume = false)
        {
            if (!EditorApplication.isPlaying || GameFlow.State != FlowState.Menu || Running)
                return "Cần Play Mode ở menu chính và chưa chạy lượt thu dữ liệu.";
            if (targetImages < 16)
                return "Cần tối thiểu 16 ảnh cho bốn lượt thu.";
            if (!File.Exists("Temp/Blackwood/prefs_backup.reg"))
                return "Cần xuất bản sao PlayerPrefs trước khi thu dữ liệu trên slot 2.";
            string meta = Path.Combine(outputDir, "meta.csv");
            if (File.Exists(meta) && !resume)
                return "Thư mục đã có dữ liệu, hãy chọn thư mục mới cho lượt thu.";

            output = outputDir;
            target = targetImages;
            Array.Clear(priorCounts, 0, priorCounts.Length);
            if (resume && File.Exists(meta))
            {
                var counts = File.ReadLines(meta).Skip(1)
                    .GroupBy(line => line.Split(',')[1]).ToDictionary(g => g.Key, g => g.Count());
                for (int i = 0; i < Runs.Length; i++)
                {
                    counts.TryGetValue(RunId(i), out priorCounts[i]);
                    if (priorCounts[i] > RunTarget(i))
                        return "Số ảnh đã chụp vượt mục tiêu mới. Dùng lại đúng mục tiêu của lần đầu.";
                }
            }
            runIndex = 0;
            while (runIndex < Runs.Length && priorCounts[runIndex] == RunTarget(runIndex)) runIndex++;
            if (runIndex == Runs.Length) return "Đã đủ số ảnh của bốn lượt.";
            oldAi = CheatSettings.AIEnabled;
            oldTimeScale = Time.timeScale;
            CheatSettings.AIEnabled = false;
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            SceneManager.sceneLoaded += OnSceneLoaded;
            BeginLoad();
            return $"[YOLO] Bắt đầu {targetImages} ảnh trên slot 2 vào {outputDir}.";
        }

        private static int RunTarget(int index) => target / Runs.Length + (index < target % Runs.Length ? 1 : 0);

        private static string RunId(int index)
        {
            var run = Runs[index];
            return $"{index + 1}_{run.Character}_{(run.Night ? "night2" : "day")}";
        }

        public static void Stop()
        {
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (capture != null)
            {
                capture.EndCapture();
                Object.Destroy(capture);
                capture = null;
            }
            CheatSettings.AIEnabled = oldAi;
            Time.timeScale = oldTimeScale;
            phase = Phase.Idle;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode) Stop();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (phase != Phase.Loading || scene.name != "BW_Main") return;
            peake = HousekeeperAI.Instance;
            if (peake == null || peake.gameObject.scene != scene) return;
            peakeAgent = peake.GetComponent<NavMeshAgent>();
            if (NavMesh.SamplePosition(new Vector3(81f, 11f, 3f), out var start, 3f, PeakeFilter()))
                peakeAgent.Warp(start.position);
            peake.enabled = false;
        }

        private static void BeginLoad()
        {
            var run = Runs[runIndex];
            previousController = M0SliceController.Instance;
            runId = RunId(runIndex);
            Time.timeScale = 1f;
            SaveSystem.CurrentSlot = 2;
            SaveSystem.PendingLoad = null;
            GameFlow.PendingCharacter = run.Character;
            GameFlow.VerticalSliceM0 = true;
            GameFlow.PendingStart = StartMode.M0Slice;
            ModalUI.Reset();
            phase = Phase.Loading;
            phaseStart = EditorApplication.timeSinceStartup;
            LoadingScreen.Load();
            Debug.Log($"[YOLO] PLAYTEST {runId} nạp slot 2.");
        }

        private static void Tick()
        {
            try
            {
                var controller = M0SliceController.Instance;
                switch (phase)
                {
                    case Phase.Loading:
                        if (GameFlow.IsPlaying && !LoadingScreen.IsLoading && controller != null &&
                            controller != previousController && controller.Active)
                            SetupRun(controller);
                        else if (EditorApplication.timeSinceStartup - phaseStart > 90)
                            throw new TimeoutException($"[YOLO] Hết thời gian nạp {runId}.");
                        break;
                    case Phase.Settling:
                        if (EditorApplication.timeSinceStartup - phaseStart >= 3)
                            StartCapturing(controller);
                        break;
                    case Phase.Capturing:
                        if (!GameFlow.IsPlaying || SaveSystem.CurrentSlot != 2 ||
                            controller.Loop.IsNight != Runs[runIndex].Night)
                            throw new InvalidOperationException($"[YOLO] Trạng thái ngày/đêm hoặc slot đã đổi ở {runId}.");
                        StepCapture();
                        break;
                }
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                Stop();
            }
        }

        private static void SetupRun(M0SliceController controller)
        {
            player = Object.FindFirstObjectByType<PlayerController>();
            body = player.GetComponent<CharacterController>();
            player.mouseSensitivity = 0f;
            // Giữ máy quay người chơi khi bot lấy mẫu ở Sảnh Tế.
            foreach (var ritual in Object.FindObjectsByType<RitualSequence>(FindObjectsSortMode.None))
                foreach (var trigger in ritual.GetComponents<Collider>())
                    if (trigger.isTrigger) trigger.enabled = false;
            flashlight = Object.FindFirstObjectByType<FlashlightItem>();
            peake = HousekeeperAI.Instance;
            peakeAgent = peake.GetComponent<NavMeshAgent>();

            // Đặt agent lên lưới trước khi mã ngày/đêm gọi SetSuspended.
            if (NavMesh.SamplePosition(new Vector3(81f, 11f, 3f), out var start, 3f, PeakeFilter()))
                peakeAgent.Warp(start.position);
            peake.enabled = false;

            if (Runs[runIndex].Night)
            {
                // Đêm 2 mở cả Ollie lẫn Toby qua luồng ngủ thông thường.
                while (controller.Loop.currentDay < 2)
                {
                    controller.SleepAndAdvance();
                    if (controller.Loop.IsNight) controller.SleepAndAdvance();
                }
                if (!controller.Loop.IsNight) controller.SleepAndAdvance();
            }
            phase = Phase.Settling;
            phaseStart = EditorApplication.timeSinceStartup;
        }

        private static void StartCapturing(M0SliceController controller)
        {
            if (controller.Loop.IsNight != Runs[runIndex].Night)
                throw new InvalidOperationException($"[YOLO] Pha ánh sáng sai ở {runId}.");

            Time.timeScale = 0.1f; // Duy trì cùng pha trong lúc lấy mẫu theo giờ thật.
            rooms = Object.FindObjectsByType<RoomMarker>(FindObjectsSortMode.None)
                .Select(marker => (Name: marker.name, Ground: marker.transform.position))
                .Concat(ExtraRooms).OrderBy(entry => entry.Name, StringComparer.Ordinal).ToArray();
            anchors = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                .Where(x => x is DoorInteractable || x is HidingSpot || x is Pickup ||
                            x is ReadableDocument || x is M0ClueInteractable || x is StoryClueInteractable)
                .OrderBy(x => x.name, StringComparer.Ordinal).Select(x => x.transform).Distinct().ToArray();
            wisps = Object.FindObjectsByType<StoryChildWisp>(FindObjectsSortMode.None)
                .Where(x => controller.Loop.IsChildAvailableTonight(x.ChildKey))
                .OrderBy(x => x.ChildKey, StringComparer.Ordinal)
                .Select(GetWispViews).Where(x => x.Orb != null).ToArray();

            int count = RunTarget(runIndex);
            random = new System.Random(20261203 + runIndex);
            BuildShots(count, Runs[runIndex].Night);
            shotIndex = priorCounts[runIndex];
            if (shotIndex != 0) random = new System.Random(20261203 + runIndex * 20000 + shotIndex);
            retries = walkedRooms = rejectedViews = groundFailures = 0;
            walking = requested = walkedThisShot = false;
            poseFrame = -1;
            capture = player.gameObject.AddComponent<YoloDataCapture>();
            capture.Configure(output);
            capture.BeginCapture();
            phase = Phase.Capturing;
            Debug.Log($"[YOLO] PLAYTEST {runId}: {count} ảnh, {rooms.Length} mốc phòng, {wisps.Length} đốm sáng có thể xuất hiện.");
        }

        private static (StoryChildWisp Actor, Transform Orb, Vector3[] Positions) GetWispViews(StoryChildWisp actor)
        {
            var serialized = new SerializedObject(actor);
            var orb = serialized.FindProperty("visualOrb").objectReferenceValue as Transform;
            var points = serialized.FindProperty("patrolPoints");
            var positions = new List<Vector3>();
            for (int i = 0; i < points.arraySize; i++)
            {
                if (points.GetArrayElementAtIndex(i).objectReferenceValue is Transform point)
                    positions.Add(point.position);
            }
            if (positions.Count == 0) positions.Add(actor.transform.position);
            return (actor, orb, positions.ToArray());
        }

        private static void BuildShots(int count, bool night)
        {
            shots.Clear();
            int wisp = night ? Mathf.RoundToInt(count * 0.35f) : 0;
            int peakeShots = Mathf.RoundToInt(count * (night ? 0.30f : 0.24f));
            int background = Mathf.RoundToInt(count * 0.095f);
            for (int i = 0; i < wisp; i++) shots.Add((Shot.Wisp, i));
            for (int i = 0; i < peakeShots; i++) shots.Add((Shot.Peake, i));
            for (int i = 0; i < background; i++) shots.Add((Shot.Background, i));
            int general = count - shots.Count;
            for (int i = 0; i < general; i++) shots.Add((Shot.Room, i));

            // Phân tán lớp theo thời gian, kể cả khi chỉ chụp một lượt kiểm tra ngắn.
            for (int i = shots.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (shots[i], shots[j]) = (shots[j], shots[i]);
            }
        }

        private static void StepCapture()
        {
            if (capture == null || !capture.IsCapturing)
                throw new InvalidOperationException($"[YOLO] Bộ thu dừng ở {runId}.");

            if (requested)
            {
                if (capture.CompletedAttempts == lastAttempt)
                {
                    if (EditorApplication.timeSinceStartup - phaseStart > 20)
                        throw new TimeoutException("[YOLO] Không nhận cuối khung hình. Hãy mở Game View.");
                    return;
                }

                requested = false;
                poseFrame = -1;
                if (capture.CapturedCount > capturesAtRequest)
                {
                    shotIndex++;
                    retries = 0;
                    walkedThisShot = false;
                    if (shotIndex % 250 == 0 || shotIndex == shots.Count) LogCounts();
                }
                else
                {
                    rejectedViews++;
                    if (++retries > 120)
                        throw new InvalidOperationException($"[YOLO] Không tìm được ảnh {shots[shotIndex].Kind} ở {runId}.");
                }
            }

            if (shotIndex == shots.Count)
            {
                capture.EndCapture();
                Object.Destroy(capture);
                capture = null;
                runIndex++;
                while (runIndex < Runs.Length && priorCounts[runIndex] == RunTarget(runIndex)) runIndex++;
                if (runIndex < Runs.Length) BeginLoad();
                else
                {
                    File.WriteAllText(Path.Combine(output, "capture_done.txt"), $"{target} ảnh; {DateTime.Now:O}");
                    Debug.Log($"[YOLO] PLAYTEST HOÀN TẤT images={target}.");
                    Stop();
                }
                return;
            }

            var shot = shots[shotIndex];
            if (poseFrame < 0)
            {
                if (!PrepareView(shot.Kind, shot.Index))
                {
                    groundFailures++;
                    if (++retries > 120)
                        throw new InvalidOperationException($"[YOLO] Không đặt được camera cho {shot.Kind} ở {runId}.");
                    return;
                }
                poseFrame = Time.frameCount;
                return;
            }

            if (walking)
            {
                if (BlackwoodAutoWalker.Running) return;
                if (BlackwoodAutoWalker.Success) walkedRooms++;
                else Debug.LogWarning("[YOLO] AutoWalker " + room + ": " + string.Join(" | ", BlackwoodAutoWalker.Log));
                walking = false;
                walkedThisShot = true;
                poseFrame = -1;
                return;
            }

            if (Time.frameCount <= poseFrame || !capture.CanRequestFrame) return;
            YoloDataCapture.YoloClass? required = shot.Kind switch
            {
                Shot.Peake => YoloDataCapture.YoloClass.Peake,
                Shot.Wisp => YoloDataCapture.YoloClass.Wisp,
                _ => null
            };
            lastAttempt = capture.CompletedAttempts;
            capturesAtRequest = capture.CapturedCount;
            phaseStart = EditorApplication.timeSinceStartup;
            requested = capture.RequestFrame(runId, room, required, shot.Kind == Shot.Background,
                shot.Kind == Shot.Room && shot.Index >= rooms.Length);
        }

        private static void LogCounts() => Debug.Log(
            $"[YOLO] PLAYTEST {runId} images={shotIndex} peake_new={capture.PeakeImageCount} " +
            $"wisp={capture.WispImageCount} bg={capture.BackgroundImageCount} walk_ok={walkedRooms} " +
            $"rejected={rejectedViews} unavailable_positions={groundFailures}.");

        private static bool PrepareView(Shot shot, int index)
        {
            Vector3 targetPoint;
            Vector3 ground;
            bool flashlightOn = (index + runIndex) % 2 == 0;
            if (shot == Shot.Peake)
            {
                var home = rooms[(index + retries) % rooms.Length].Ground;
                var probe = home + RandomOffset(6f);
                if (!NavMesh.SamplePosition(probe, out var hit, 3f, PeakeFilter()) ||
                    Mathf.Abs(hit.position.y - home.y) > 2f ||
                    !TryCameraGround(hit.position, hit.position + Vector3.up * 1.2f, 2f, 25f, out ground))
                    return false;

                SetPeakeVisible(true);
                if (!peakeAgent.Warp(hit.position)) return false;
                peake.transform.rotation = Quaternion.Euler(0f, Range(0, 360), 0f);
                targetPoint = hit.position + Vector3.up * 1.2f;
            }
            else if (shot == Shot.Wisp)
            {
                if (wisps.Length == 0) return false;
                var view = wisps[(index + retries / 24) % wisps.Length];
                SetPeakeVisible(false);
                var position = view.Positions[(index / wisps.Length + retries) % view.Positions.Length];
                var orbOffset = view.Orb.position - view.Actor.transform.position;
                targetPoint = position + orbOffset;
                if (!TryCameraGround(position, targetPoint, 1.05f, 3.15f, out ground)) return false;
                view.Actor.transform.position = position;
            }
            else
            {
                SetPeakeVisible(false);
                if (shot == Shot.Room && index < rooms.Length && retries == 0 && !walkedThisShot)
                {
                    var entry = rooms[index];
                    if (!TryGround(entry.Ground, out ground)) return false;

                    // Mỗi phòng có một đoạn đi bộ thật từ một điểm gần tới điểm đặt máy.
                    Vector3 start = ground;
                    for (int attempt = 0; attempt < 12; attempt++)
                    {
                        if (!TryGround(ground + RandomOffset(1.6f, 0.8f), out var near) ||
                            Physics.Linecast(near + Vector3.up, ground + Vector3.up, ~0, QueryTriggerInteraction.Ignore))
                            continue;
                        start = near;
                        break;
                    }

                    PlacePlayer(start, 0f, 0f);
                    room = entry.Name;
                    if ((start - ground).sqrMagnitude > 0.45f)
                    {
                        BlackwoodAutoWalker.Begin(new[] { ground }, new[] { true }, 12f);
                        walking = true;
                        return true;
                    }
                    targetPoint = ground + Vector3.forward * 3f + Vector3.up * 1.2f;
                }
                else if (shot == Shot.Background)
                {
                    var entry = rooms[(index + retries) % rooms.Length];
                    if (!TryGround(entry.Ground + RandomOffset(3f), out ground)) return false;
                    PlacePlayer(ground, Range(0, 360), Range(47, 68) * (index % 2 == 0 ? -1 : 1));
                    SetLight(flashlightOn);
                    room = ResolveRoom(ground);
                    return true;
                }
                else if (shot == Shot.Room && index < rooms.Length &&
                         Vector3.Distance(player.transform.position, rooms[index].Ground) < 4f)
                {
                    ground = player.transform.position;
                    targetPoint = ground + Vector3.forward * 3f + Vector3.up * 1.2f;
                }
                else
                {
                    var anchor = anchors[(index + retries) % anchors.Length];
                    var renderer = anchor.GetComponentInChildren<Renderer>();
                    targetPoint = renderer != null ? renderer.bounds.center : anchor.position;
                    if (!TryCameraGround(anchor.position, targetPoint, 1.5f, 8f, out ground, false)) return false;
                }
            }

            Vector3 eye = ground + Vector3.up * player.playerCamera.localPosition.y;
            Vector3 direction = targetPoint - eye;
            float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg;
            float jitter = shot == Shot.Room ? 60f : shot == Shot.Wisp ? 9f : 15f;
            yaw += Range(-jitter, jitter);
            float pitchJitter = shot == Shot.Wisp ? 8f : 20f;
            pitch = Mathf.Clamp(pitch + Range(-pitchJitter, pitchJitter), -65f, 65f);
            PlacePlayer(ground, yaw, pitch);
            SetLight(flashlightOn);
            room = ResolveRoom(ground);
            return true;
        }

        private static void SetLight(bool on)
        {
            BatteryPool.Instance?.SetValue(100f);
            flashlight?.SetLightStateImmediate(on);
        }

        private static void SetPeakeVisible(bool visible)
        {
            if (peake.gameObject.activeSelf != visible) peake.gameObject.SetActive(visible);
        }

        private static NavMeshQueryFilter PeakeFilter() => new NavMeshQueryFilter
        {
            agentTypeID = peakeAgent.agentTypeID,
            areaMask = peakeAgent.areaMask
        };

        private static void PlacePlayer(Vector3 ground, float yaw, float pitch)
        {
            body.enabled = false;
            player.transform.SetPositionAndRotation(ground, Quaternion.Euler(0f, yaw, 0f));
            player.SetPitch(pitch);
            body.enabled = true;
            Physics.SyncTransforms();
        }

        private static bool TryCameraGround(Vector3 origin, Vector3 lookAt, float min, float max,
            out Vector3 ground, bool requireClear = true)
        {
            float height = player.playerCamera.localPosition.y;
            for (int i = 0; i < 16; i++)
            {
                if (!TryGround(origin + RandomOffset(max, min), out ground)) continue;
                float distance = Vector3.Distance(ground, origin);
                if (distance < min || distance > max || Mathf.Abs(ground.y - origin.y) > 1.7f) continue;
                Vector3 eye = ground + Vector3.up * height;
                if (!requireClear ||
                    !Physics.Linecast(eye, Vector3.MoveTowards(lookAt, eye, 0.35f), ~0, QueryTriggerInteraction.Ignore))
                    return true;
            }
            ground = default;
            return false;
        }

        private static bool TryGround(Vector3 probe, out Vector3 ground)
        {
            if (NavMesh.SamplePosition(probe, out var hit, 0.85f, NavMesh.AllAreas))
                ground = hit.position;
            else if (Physics.Raycast(probe + Vector3.up * 0.7f, Vector3.down, out var floor, 2.6f,
                         ~0, QueryTriggerInteraction.Ignore) && floor.normal.y > 0.7f)
                ground = floor.point;
            else
            {
                ground = default;
                return false;
            }

            const float radius = 0.22f;
            int overlaps = Physics.OverlapCapsuleNonAlloc(ground + Vector3.up * (radius + 0.04f),
                ground + Vector3.up * 1.48f, radius, groundOverlaps, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < overlaps; i++)
                if (!groundOverlaps[i].transform.IsChildOf(player.transform)) return false;
            return true;
        }

        private static string ResolveRoom(Vector3 ground)
        {
            string name = "unmapped";
            float best = float.MaxValue;
            foreach (var candidate in rooms)
            {
                Vector3 offset = ground - candidate.Ground;
                offset.y *= 3.5f;
                float score = offset.sqrMagnitude;
                if (score >= best) continue;
                best = score;
                name = candidate.Name;
            }
            return name;
        }

        private static float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        private static Vector3 RandomOffset(float max, float min = 0f)
        {
            float angle = Range(0f, 2f * Mathf.PI);
            float distance = Range(min, max);
            return new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
        }
    }
}

