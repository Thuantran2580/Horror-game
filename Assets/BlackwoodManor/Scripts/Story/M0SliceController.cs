using System;
using System.Collections.Generic;
using System.IO;
using Blackwood.AI;
using Blackwood.Core;
using Blackwood.DebugTools;
using Blackwood.Interaction;
using Blackwood.Net;
using Blackwood.UI;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Blackwood.Story
{
    /// <summary>
    /// Điều phối vòng Ngày/Đêm + Bà Peake + các em đang bật + Giường Nhà Hale + Cuốn Lịch + Telemetry.
    /// Hỗ trợ StoryCampaignConfig (bản B 2 ngày hoặc mặc định 5 ngày từ storySpec).
    /// Tự tắt hoàn toàn nếu <see cref="GameFlow.VerticalSliceM0"/> = false để không ảnh hưởng lượt chơi/test gốc.
    /// </summary>
    public class M0SliceController : MonoBehaviour, ISaveParticipant
    {
        public static M0SliceController Instance { get; private set; }

        [SerializeField] private StorySpecAsset storySpec;
        [SerializeField] private Blackwood.AI.BlackwoodAIConfig aiConfig;
        public Blackwood.AI.BlackwoodAIConfig AIConfig => aiConfig;
        [SerializeField] private StoryCampaignConfig campaignConfig;
        [SerializeField] private Transform haleSpawnPoint;
        [SerializeField] private Transform[] groundPeakeWaypoints = new Transform[0];
        [SerializeField] private Transform houseRootObjects;

        private const float HaleSpawnPitch = 18f;
        private static readonly Vector3 DefaultHaleSpawnPos = new Vector3(94.60f, 10.60f, -62.40f);
        private static readonly Vector3 DefaultHaleSpawnEuler = new Vector3(0f, 65f, 0f);

        public bool Active { get; private set; }
        public StoryLoopState Loop { get; private set; }
        public int NetworkRevision { get; private set; }
        public void MarkNetworkChange() => NetworkRevision++;
        internal static bool IsNetworkReplica => Unity.Netcode.NetworkManager.Singleton is { IsListening: true, IsServer: false };
        private static bool IsDedicated => Unity.Netcode.NetworkManager.Singleton is { IsListening: true, IsServer: true, IsClient: false };
        public StoryCampaignConfig CampaignConfig => campaignConfig;
        public bool IsCampaignEnded => Loop != null && (Loop.campaignLost || Loop.curseBroken);
        public bool IsDayCardVisible => dayCardRoot != null && dayCardRoot.activeSelf;
        public bool IsEndCardVisible => (endCardRoot != null && endCardRoot.activeSelf) || (Narrative.EndingDirector.Instance != null && Narrative.EndingDirector.Instance.Running);

        public bool HasGraveSoil
        {
            get => Loop != null && Loop.HasCounter("ollie");
            set
            {
                if (IsNetworkReplica || Loop == null) return;
                if (value) Loop.AddCounter("ollie");
                else Loop.RemoveCounter("ollie");
            }
        }

        private StorySpecAsset EffectiveSpec => storySpec != null ? storySpec : (campaignConfig != null ? campaignConfig.storySpec : null);
        public StoryChildAsset GetChildDef(string childKey) => EffectiveSpec != null ? EffectiveSpec.GetChild(childKey) : null;
        public StoryChildAsset OllieDef => GetChildDef("ollie");

        private Light daySun;
        private Color origAmbient;
        private Color origFogColor;
        private float origFogDensity;
        private bool lightingCaptured;
        private bool prevMonstersCanHunt;
        private Vector3 peakeDaySafePos = new Vector3(90.70f, 18.08f, 25.50f);
        private Vector3 peakeNightSpawnPos = new Vector3(93.00f, 11.08f, 14.00f);

        private class ChildHudRow
        {
            public string key;
            public Color accent;
            public TextMeshProUGUI nameText;
            public Image[] stageDots;
            public Image counterIcon;
            public TextMeshProUGUI statusText;
        }

        private const float HudPanelWidth = 488f;
        private RectTransform hudRoot;
        private Image hudAccent;
        private TextMeshProUGUI hudDayText;
        private TextMeshProUGUI hudClockText;
        private Image hudCounterIcon;
        private TextMeshProUGUI hudCounterText;
        private Image hudProgressFill;
        private RectTransform hudRowsContainer;
        private GameObject hudCalendarFooter;
        private TextMeshProUGUI hudCalendarHintText;
        private readonly List<ChildHudRow> hudChildRows = new List<ChildHudRow>();
        private int builtChildCount = -1;

        private GameObject activeModal;
        private object modalOwner;
        private float nextTelemetryWrite;

        private const float DayCardDuration = 2.5f;
        private GameObject dayCardRoot;
        private CanvasGroup dayCardGroup;
        private float dayCardElapsed;

        private bool campaignEndFired;
        private bool receivedNetworkStory;
        private float releaseBeforeEndingUntil;
        private StoryChildWisp[] networkWisps;
        private StoryWishTargetInteractable[] networkWishTargets;
        private GameObject endCardRoot;
        private object endCardModalOwner;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            DeathScreenManager.OnPlayerDied -= OnPlayerDied;
            ModalUI.CloseAllRequested -= CloseModal;
            HideDayCard();
            HideTemporaryEndCard();
            if (modalOwner != null) BlackwoodHUD.PopOverlayHide(modalOwner);
            RestoreAtmosphere();
        }

        private void Start()
        {
            // Vào sảnh có thể kích hoạt component ngay trước lần Start đầu tiên.
            if (Active && Loop != null) return;
            Active = GameFlow.VerticalSliceM0;
            if (!Active)
            {
                if (houseRootObjects != null) houseRootObjects.gameObject.SetActive(false);
                else gameObject.SetActive(false);
                return;
            }

            if (houseRootObjects != null) houseRootObjects.gameObject.SetActive(true);
            Loop = campaignConfig != null
                ? StoryLoopState.Create(EffectiveSpec, campaignConfig, "Thường")
                : StoryLoopState.Create(EffectiveSpec, "Thường");

            EnsureRuntimeSystems();
            UnlockStaircaseDoorForCampaignB();
            ApplyDayNightState(force: true);
            SyncAllCluesFromLoop();
            PlacePlayerAtHaleSpawn();

            RefreshHud();
            WriteTelemetryFile();
        }

        /// <summary>Khởi tạo idempotent các hệ thống runtime M0 (bầu trời ban ngày, HUD, sự kiện chết) — gọi an toàn từ cả Start và Restore.</summary>
        public void EnsureRuntimeSystems()
        {
            if (!IsDedicated)
            {
                CaptureAtmosphere();
                EnsureDaySun();
                EnsureHud();
            }
            DeathScreenManager.OnPlayerDied -= OnPlayerDied;
            DeathScreenManager.OnPlayerDied += OnPlayerDied;
            ModalUI.CloseAllRequested -= CloseModal;
            ModalUI.CloseAllRequested += CloseModal;
        }

        /// <summary>Trả về tọa độ + hướng đứng cạnh giường Nhà Hale cho bản B (không dời SpawnPoint gốc).</summary>
        public bool TryGetHaleRespawnPose(out Vector3 pos, out Quaternion rot, out float pitch)
        {
            pitch = HaleSpawnPitch;
            if (haleSpawnPoint != null)
            {
                pos = haleSpawnPoint.position;
                rot = Quaternion.Euler(0f, haleSpawnPoint.eulerAngles.y, 0f);
                return true;
            }
            var bed = FindFirstObjectByType<M0SleepBedInteractable>(FindObjectsInactive.Include);
            if (bed != null)
            {
                Vector3 b = bed.transform.position;
                pos = new Vector3(b.x - 1.90f, b.y + 0.10f, b.z - 0.90f);
                Vector3 toBed = b - pos;
                toBed.y = 0f;
                rot = toBed.sqrMagnitude > 0.001f ? Quaternion.LookRotation(toBed.normalized) : Quaternion.Euler(DefaultHaleSpawnEuler);
                return true;
            }
            pos = DefaultHaleSpawnPos;
            rot = Quaternion.Euler(DefaultHaleSpawnEuler);
            return true;
        }

        /// <summary>Đưa người chơi vào Nhà Hale cạnh giường cho lượt chơi bản B.</summary>
        public bool PlacePlayerAtHaleSpawn()
        {
            if (IsDedicated) return false;
            var pc = FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            if (pc == null) return false;
            if (!TryGetHaleRespawnPose(out var pos, out var rot, out var pitch)) return false;

            var cc = pc.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            pc.transform.SetPositionAndRotation(pos, rot);
            pc.SetPitch(pitch);
            if (cc != null) cc.enabled = true;
            Physics.SyncTransforms();
            return true;
        }

        /// <summary>Kích hoạt bản B (2 ngày) khi vào phòng co-op mà không cần nạp lại scene; đặt Host/Client đứng đối diện trong Nhà Hale.</summary>
        public void ActivateForCoop(bool isHost)
        {
            GameFlow.VerticalSliceM0 = true;
            Active = true;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (houseRootObjects != null) houseRootObjects.gameObject.SetActive(true);

            if (Loop == null)
            {
                Loop = campaignConfig != null
                    ? StoryLoopState.Create(EffectiveSpec, campaignConfig, "Thường")
                    : StoryLoopState.Create(EffectiveSpec, "Thường");
            }

            EnsureRuntimeSystems();
            UnlockStaircaseDoorForCampaignB();
            ApplyDayNightState(force: true);
            SyncAllCluesFromLoop();

            var pc = IsDedicated ? null : FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            if (pc != null && TryGetHaleRespawnPose(out var basePos, out _, out _))
            {
                Net.CoopRules.ComputeCoopSpawnPose(basePos, isHost, out var pos, out var rot, out var pitch);
                var cc = pc.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                pc.transform.SetPositionAndRotation(pos, rot);
                pc.SetPitch(pitch);
                if (cc != null) cc.enabled = true;
                Physics.SyncTransforms();
            }

            RefreshHud();
            WriteTelemetryFile();
        }

        [Serializable]
        private class WispSnapshot
        {
            public string child;
            public Vector3 position;
            public bool visible;
            public bool releasing;
        }

        [Serializable]
        private class StorySnapshot
        {
            public StoryLoopState loop;
            public int revision;
            public float serverTime;
            public bool showEnding;
            public WispSnapshot[] wisps;
            public string[] releasingAtTargets;
        }

        private void CacheNetworkStoryObjects()
        {
            if (networkWisps == null)
                networkWisps = FindObjectsByType<StoryChildWisp>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (networkWishTargets == null)
                networkWishTargets = FindObjectsByType<StoryWishTargetInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        public string CaptureNetworkSnapshot()
        {
            if (!Active || Loop == null || IsNetworkReplica) return null;
            CacheNetworkStoryObjects();
            var wisps = new WispSnapshot[networkWisps.Length];
            for (int i = 0; i < wisps.Length; i++)
            {
                var w = networkWisps[i];
                wisps[i] = new WispSnapshot { child = w.ChildKey, position = w.transform.position,
                    visible = w.IsVisualVisible, releasing = w.IsReleasing };
            }
            var releasing = new List<string>();
            foreach (var target in networkWishTargets)
                if (target.IsReleasing) releasing.Add(target.ChildKey);
            return JsonUtility.ToJson(new StorySnapshot { loop = Loop, revision = NetworkRevision, serverTime = Time.time,
                showEnding = campaignEndFired, wisps = wisps, releasingAtTargets = releasing.ToArray() });
        }

        public bool ApplyNetworkSnapshot(string json)
        {
            if (!IsNetworkReplica || !Active || string.IsNullOrEmpty(json)) return false;
            var snapshot = JsonUtility.FromJson<StorySnapshot>(json);
            if (snapshot?.loop == null || snapshot.wisps == null || snapshot.releasingAtTargets == null) return false;

            int previousDay = Loop?.currentDay ?? snapshot.loop.currentDay;
            bool newDay = receivedNetworkStory && snapshot.loop.currentDay > previousDay;
            bool periodChanged = !receivedNetworkStory || Loop.period != snapshot.loop.period;
            bool worldChanged = !receivedNetworkStory || NetworkRevision != snapshot.revision;
            Loop = snapshot.loop;
            Loop.Bind(EffectiveSpec, campaignConfig, Loop.isNightmare ? "Ác Mộng" : "Thường");
            Loop.RebaseCalmTimers(Time.time, snapshot.serverTime);
            receivedNetworkStory = true;
            NetworkRevision = snapshot.revision;
            CacheNetworkStoryObjects();
            foreach (var w in networkWisps)
            {
                var pose = Array.Find(snapshot.wisps, s => s.child == w.ChildKey);
                if (pose != null) w.ApplyNetworkPose(pose.position, pose.visible, pose.releasing);
            }
            foreach (var target in networkWishTargets)
                target.ApplyNetworkRelease(Array.IndexOf(snapshot.releasingAtTargets, target.ChildKey) >= 0);
            if (periodChanged) ApplyDayNightState(force: true);
            if (worldChanged) SyncAllCluesFromLoop();
            if (newDay && !IsCampaignEnded)
            {
                ShowDayTransitionCard(Loop.currentDay, Loop.TotalDays);
                if (activeModal != null && activeModal.name == "M0_CalendarModal") OpenCalendarModal();
            }
            RefreshHud();
            if (snapshot.showEnding) CheckAndHandleCampaignEnd();
            return true;
        }

        /// <summary>Mở khóa cửa cầu thang lên tầng 2 trong riêng bản B (không sửa scene YAML gốc của chiến dịch cũ).</summary>
        private void UnlockStaircaseDoorForCampaignB()
        {
            if (!Active) return;
            var doors = FindObjectsByType<DoorInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < doors.Length; i++)
            {
                if (doors[i] != null && doors[i].DoorId == "Door_95_13_22" && doors[i].IsLocked)
                    doors[i].Unlock();
            }
        }

        /// <summary>Đồng bộ lại trạng thái đã nhặt (collectedIds), đốm sáng và điểm trả nguyện vọng trong scene.</summary>
        public void SyncAllCluesFromLoop()
        {
            if (Loop == null) return;
            var clues = FindObjectsByType<M0ClueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < clues.Length; i++)
                if (clues[i] != null)
                    clues[i].SyncFromLoop();
            var storyClues = FindObjectsByType<StoryClueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < storyClues.Length; i++)
                if (storyClues[i] != null)
                    storyClues[i].SyncFromLoop();
            var wisps = FindObjectsByType<StoryChildWisp>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < wisps.Length; i++)
                if (wisps[i] != null)
                    wisps[i].SyncFromLoop();
            var wishTargets = FindObjectsByType<StoryWishTargetInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < wishTargets.Length; i++)
                if (wishTargets[i] != null)
                    wishTargets[i].SyncFromLoop();
            if (Unity.Netcode.NetworkManager.Singleton is { IsListening: true })
                foreach (var pickup in FindObjectsByType<Pickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    pickup.SyncFromCoop();
        }

        private void Update()
        {
            if (!Active || !GameFlow.IsPlaying || Loop == null) return;

            UpdateDayCard();

            if (IsNetworkReplica)
            {
                HandleCalendarShortcut();
                return;
            }

            if (IsCampaignEnded)
            {
                CheckAndHandleCampaignEnd();
                RefreshHud();
                return;
            }

            bool beforeNight = Loop.IsNight;
            DayPeriod beforePeriod = Loop.period;
            int beforeDay = Loop.currentDay;
            bool dawnReached = Loop.Tick(Time.deltaTime);
            if (beforePeriod != Loop.period || dawnReached)
            {
                MarkNetworkChange();
                ApplyDayNightState(force: beforeNight != Loop.IsNight);
                SyncAllCluesFromLoop();
                if (dawnReached)
                {
                    if (Loop.campaignLost || Loop.curseBroken)
                    {
                        CheckAndHandleCampaignEnd();
                    }
                    else
                    {
                        if (Loop.currentDay > beforeDay)
                            ShowDayTransitionCard(Loop.currentDay, Loop.TotalDays);
                        BlackwoodHUD.Toast(T.Format("story.toast.dawn_recharged", Loop.currentDay, Loop.counterUsesRemaining, Loop.MaxCounterUsesPerNight));
                    }
                    WriteTelemetryFile();
                }
            }

            RefreshHud();

            if (Time.unscaledTime >= nextTelemetryWrite)
            {
                nextTelemetryWrite = Time.unscaledTime + 5f;
                WriteTelemetryFile();
            }

            HandleCalendarShortcut();
        }

        private void HandleCalendarShortcut()
        {
            if (!IsDedicated && !IsCampaignEnded && !ModalUI.IsAnyOpen && Loop.CalendarUnlocked
                && (Keyboard.current?.lKey.wasPressedThisFrame == true || Mobile.MobileControls.Pressed(Mobile.MobileControls.Action.Calendar)))
                OpenCalendarModal();
        }

        public bool CompleteOllieM0Wish() => CompleteChildWish("ollie");

        public bool CompleteChildWish(string childKey)
        {
            if (IsNetworkReplica || Loop == null || string.IsNullOrEmpty(childKey) || IsCampaignEnded) return false;
            if (!Loop.TryCompleteWish(childKey))
            {
                var prog = Loop.GetChildProgress(childKey);
                if (prog != null && prog.stage >= ChildStage.CamOn && prog.hasWishItem)
                {
                    prog.wishDelivered = true;
                    prog.stage = Loop.RequireNextChildForWish ? ChildStage.XinNguyenVong : ChildStage.SanSangSieuThoat;
                    if (!Loop.RequireNextChildForWish) Loop.EvaluateCurseBroken();
                }
            }
            MarkNetworkChange();
            WriteTelemetryFile();
            if (Loop.curseBroken)
            {
                if (Unity.Netcode.NetworkManager.Singleton is { IsListening: true, IsServer: true })
                    releaseBeforeEndingUntil = Time.unscaledTime + StoryChildWisp.ReleaseDurationSeconds;
                CheckAndHandleCampaignEnd();
            }
            return Loop.IsChildFreed(childKey);
        }

        public void SleepAndAdvance()
        {
            if (IsNetworkReplica || !Active || Loop == null || IsCampaignEnded) return;
            bool wasNight = Loop.IsNight;
            int beforeDay = Loop.currentDay;
            Loop.SleepAtBed();
            MarkNetworkChange();
            ApplyDayNightState(force: true);
            SyncAllCluesFromLoop();
            GameManager.Instance?.SaveNow(showToast: false);
            WriteTelemetryFile();
            RefreshHud();

            if (Loop.campaignLost || Loop.curseBroken)
            {
                CheckAndHandleCampaignEnd();
                return;
            }

            if (!wasNight)
                BlackwoodHUD.Toast(Loc.Pick($"Đêm Ngày {Loop.currentDay} bắt đầu — Bà Peake đang tuần tra tầng trệt!", $"Night Day {Loop.currentDay} begins — Mrs. Peake patrols ground floor!"));
            else
            {
                if (Loop.currentDay > beforeDay)
                    ShowDayTransitionCard(Loop.currentDay, Loop.TotalDays);
                if (Loop.CalendarUnlocked)
                    BlackwoodHUD.Toast(T.Format("story.toast.calendar_unlocked", Loop.currentDay, Loop.TotalDays));
            }
        }

        private void OnPlayerDied()
        {
            if (Unity.Netcode.NetworkManager.Singleton is { IsListening: true }) return;
            ApplyCatchPenalty();
        }

        public void ApplyCoopCatchPenalty()
        {
            if (Unity.Netcode.NetworkManager.Singleton is { IsListening: true, IsServer: true })
                ApplyCatchPenalty();
        }

        private void ApplyCatchPenalty()
        {
            if (!Active || Loop == null || IsCampaignEnded) return;
            bool beforeNight = Loop.IsNight;
            int beforeDay = Loop.currentDay;
            Loop.OnPlayerCaught("peake");
            MarkNetworkChange();
            if (beforeNight != Loop.IsNight || beforeDay != Loop.currentDay)
            {
                ApplyDayNightState(force: true);
                SyncAllCluesFromLoop();
                if (!Loop.campaignLost && !Loop.curseBroken && Loop.currentDay > beforeDay && !Loop.IsNight)
                    ShowDayTransitionCard(Loop.currentDay, Loop.TotalDays);
            }
            if (Loop.campaignLost || Loop.curseBroken)
                CheckAndHandleCampaignEnd();
            WriteTelemetryFile();
            RefreshHud();
        }

        public void RecordStuckExternal()
        {
            if (IsNetworkReplica || !Active || Loop == null) return;
            Loop.RecordStuckEvent();
            WriteTelemetryFile();
        }

        private void ApplyDayNightState(bool force)
        {
            if (Loop == null) return;
            bool monstersActive = Loop.MonstersCanHunt;
            if (!IsNetworkReplica && (force || monstersActive != prevMonstersCanHunt))
            {
                prevMonstersCanHunt = monstersActive;
                var hk = HousekeeperAI.Instance;
                if (hk != null)
                {
                    if (monstersActive)
                    {
                        int walkableArea = NavMesh.GetAreaFromName("Walkable");
                        int floor2Area = NavMesh.GetAreaFromName("Floor2");
                        int mask = 0;
                        if (walkableArea >= 0) mask |= 1 << walkableArea;
                        if (floor2Area >= 0) mask |= 1 << floor2Area;
                        if (mask == 0) mask = NavMesh.AllAreas;
                        hk.ConfigurePatrolDomain(mask, groundPeakeWaypoints);
                        hk.PoseAt(peakeNightSpawnPos, 180f);
                        hk.SetSuspended(false);
                    }
                    else
                    {
                        hk.SetSuspended(true);
                        hk.PoseAt(peakeDaySafePos, 180f);
                    }
                }
            }

            if (IsDedicated) return;
            if (daySun != null)
            {
                daySun.enabled = !Loop.IsNight;
                if (Loop.period == DayPeriod.Sang)
                {
                    daySun.color = new Color(0.76f, 0.80f, 0.86f);
                    daySun.intensity = 1.05f;
                }
                else if (Loop.period == DayPeriod.HoangHon)
                {
                    daySun.color = new Color(0.88f, 0.56f, 0.36f);
                    daySun.intensity = 0.72f;
                }
            }

            if (Loop.period == DayPeriod.Sang)
            {
                RenderSettings.ambientLight = new Color(0.28f, 0.30f, 0.34f);
                RenderSettings.fogColor = new Color(0.32f, 0.35f, 0.39f);
                RenderSettings.fogDensity = 0.0085f;
            }
            else if (Loop.period == DayPeriod.HoangHon)
            {
                RenderSettings.ambientLight = new Color(0.16f, 0.12f, 0.10f);
                RenderSettings.fogColor = new Color(0.20f, 0.14f, 0.12f);
                RenderSettings.fogDensity = 0.012f;
            }
            else
            {
                RenderSettings.ambientLight = origAmbient;
                RenderSettings.fogColor = origFogColor;
                RenderSettings.fogDensity = origFogDensity;
            }
        }

        private void CaptureAtmosphere()
        {
            if (lightingCaptured) return;
            lightingCaptured = true;
            origAmbient = RenderSettings.ambientLight;
            origFogColor = RenderSettings.fogColor;
            origFogDensity = RenderSettings.fogDensity;
        }

        private void RestoreAtmosphere()
        {
            if (!lightingCaptured) return;
            RenderSettings.ambientLight = origAmbient;
            RenderSettings.fogColor = origFogColor;
            RenderSettings.fogDensity = origFogDensity;
        }

        private void EnsureDaySun()
        {
            if (daySun != null) return;
            var existing = transform.Find("BW_M0_Daylight");
            if (existing != null)
                daySun = existing.GetComponent<Light>();
            if (daySun != null) return;

            var go = new GameObject("BW_M0_Daylight");
            go.transform.SetParent(transform, false);
            go.transform.rotation = Quaternion.Euler(46f, -35f, 0f);
            daySun = go.AddComponent<Light>();
            daySun.type = LightType.Directional;
            daySun.shadows = LightShadows.None;
            daySun.intensity = 1.05f;
        }

        private void EnsureHud()
        {
            var hud = BlackwoodHUD.Instance;
            if (hud == null) return;
            if (hudRoot != null)
            {
                hudRoot.gameObject.SetActive(true);
                return;
            }

            var existing = hud.Root.Find("M0_Hud");
            if (existing != null) Destroy(existing.gameObject);

            // Khối HUD bản B góc trên phải dùng bộ panel bo góc mờ thống nhất UIKit
            hudRoot = UIKit.Card(hud.Root, "M0_Hud", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f - HudPanelWidth, -184f), new Vector2(-24f, -24f), UIKit.Panel, UIKit.Border, UIKit.Gold);
            var accT = hudRoot.Find("Accent");
            hudAccent = accT != null ? accT.GetComponent<Image>() : null;

            // Dòng 1: "NGÀY 1/2 · Sáng" (trái) + khung giờ (giữa-phải) + lượt vật gọi hồn chung [túi] 3/3 (phải)
            hudDayText = UIKit.Label(hudRoot, "", 20f, UIKit.Ink, TextAlignmentOptions.MidlineLeft, false, true);
            hudDayText.name = "DayPeriod";
            hudDayText.rectTransform.anchorMin = new Vector2(0f, 1f);
            hudDayText.rectTransform.anchorMax = new Vector2(1f, 1f);
            hudDayText.rectTransform.offsetMin = new Vector2(20f, -44f);
            hudDayText.rectTransform.offsetMax = new Vector2(-216f, -12f);

            hudClockText = UIKit.Label(hudRoot, "", 18f, UIKit.Dim, TextAlignmentOptions.MidlineRight, false, false);
            hudClockText.name = "ClockRange";
            hudClockText.rectTransform.anchorMin = new Vector2(0f, 1f);
            hudClockText.rectTransform.anchorMax = new Vector2(1f, 1f);
            hudClockText.rectTransform.offsetMin = new Vector2(240f, -44f);
            hudClockText.rectTransform.offsetMax = new Vector2(-94f, -12f);

            var hdrIconRt = UIFactory.Rect("SharedCounterIcon", hudRoot, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-84f, -39f), new Vector2(-62f, -17f));
            hudCounterIcon = hdrIconRt.gameObject.AddComponent<Image>();
            hudCounterIcon.sprite = UIKit.CounterIconSprite;
            hudCounterIcon.preserveAspect = true;
            hudCounterIcon.raycastTarget = false;

            hudCounterText = UIKit.Label(hudRoot, "", 18f, UIKit.Ink, TextAlignmentOptions.MidlineRight, false, true);
            hudCounterText.name = "SharedCounterUses";
            hudCounterText.rectTransform.anchorMin = new Vector2(1f, 1f);
            hudCounterText.rectTransform.anchorMax = new Vector2(1f, 1f);
            hudCounterText.rectTransform.offsetMin = new Vector2(-60f, -44f);
            hudCounterText.rectTransform.offsetMax = new Vector2(-18f, -12f);

            // Thanh tiến trình khung giờ bằng Image bo góc
            var barHost = UIFactory.Rect("ProgressBarHost", hudRoot, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -58f), new Vector2(-18f, -51f));
            UIKit.ProgressBar(barHost, "PeriodProgress", new Color(1f, 1f, 1f, 0.14f), UIKit.Gold, out hudProgressFill);

            UIKit.Divider(hudRoot, "HeaderDivider", UIKit.Border, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -70f), new Vector2(-18f, -68f));

            // Vùng danh sách mỗi em đang bật (1 hàng/em)
            hudRowsContainer = UIFactory.Rect("ChildrenRows", hudRoot, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -160f), new Vector2(-18f, -76f));
            builtChildCount = -1;

            // Dòng gợi ý mở cuốn lịch (chỉ hiện từ sáng Ngày 2 khi CalendarUnlocked)
            var calRt = UIFactory.Rect("CalendarFooter", hudRoot, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(20f, 10f), new Vector2(-18f, 38f));
            UIKit.Divider(calRt, "CalDiv", UIKit.Border, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 2f), new Vector2(0f, 4f));
            hudCalendarHintText = UIKit.Label(calRt, "", 18f, UIKit.Gold, TextAlignmentOptions.MidlineLeft, false, true);
            hudCalendarHintText.rectTransform.offsetMin = new Vector2(0f, 0f);
            hudCalendarHintText.rectTransform.offsetMax = new Vector2(0f, -2f);
            hudCalendarFooter = calRt.gameObject;
            hudCalendarFooter.SetActive(false);
        }

        private void RebuildChildHudRows()
        {
            if (hudRowsContainer == null || Loop == null) return;
            for (int i = hudRowsContainer.childCount - 1; i >= 0; i--)
                Destroy(hudRowsContainer.GetChild(i).gameObject);
            hudChildRows.Clear();

            var spec = EffectiveSpec;
            int count = Loop.children != null ? Loop.children.Count : 0;
            const float rowH = 34f;
            const float rowGap = 6f;

            for (int i = 0; i < count; i++)
            {
                var prog = Loop.children[i];
                if (prog == null) continue;
                var def = spec != null ? spec.GetChild(prog.key) : null;
                string label = def != null && !string.IsNullOrEmpty(def.shortName) ? def.shortName : prog.key;
                Color accent = UIKit.ChildAccent(prog.key);

                float topY = -i * (rowH + rowGap);
                var rowRt = UIFactory.Rect("Child_" + prog.key, hudRowsContainer, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, topY - rowH), new Vector2(0f, topY));

                // Vạch màu đặc trưng của từng em
                var pillRt = UIFactory.Rect("Accent", rowRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, -9f), new Vector2(4f, 9f));
                var pillImg = pillRt.gameObject.AddComponent<Image>();
                pillImg.sprite = UIKit.RoundedRectSprite;
                pillImg.type = Image.Type.Sliced;
                pillImg.color = accent;
                pillImg.raycastTarget = false;

                // Tên em (>= 18px)
                var nameLbl = UIKit.Label(rowRt, label, 19f, UIKit.Ink, TextAlignmentOptions.MidlineLeft, false, true);
                nameLbl.rectTransform.anchorMin = new Vector2(0f, 0f);
                nameLbl.rectTransform.anchorMax = new Vector2(0f, 1f);
                nameLbl.rectTransform.offsetMin = new Vector2(14f, 0f);
                nameLbl.rectTransform.offsetMax = new Vector2(116f, 0f);

                // 5 chấm giai đoạn bằng Image (sáng/tối)
                var dots = new Image[5];
                const float dotSize = 15f;
                const float dotStep = 23f;
                const float dotsStartX = 122f;
                for (int d = 0; d < 5; d++)
                {
                    var dRt = UIFactory.Rect("Dot" + (d + 1), rowRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                        new Vector2(dotsStartX + d * dotStep, -dotSize * 0.5f),
                        new Vector2(dotsStartX + d * dotStep + dotSize, dotSize * 0.5f));
                    var img = dRt.gameObject.AddComponent<Image>();
                    img.sprite = UIKit.CircleRingSprite;
                    img.raycastTarget = false;
                    dots[d] = img;
                }

                // Biểu tượng đã có vật gọi hồn (chỉ hiện biểu tượng túi khi em đã có vật gọi hồn, không lặp số lượt chung)
                var iconRt = UIFactory.Rect("CounterOwnedIcon", rowRt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, -11f), new Vector2(-2f, 11f));
                var iconImg = iconRt.gameObject.AddComponent<Image>();
                iconImg.sprite = UIKit.CounterIconSprite;
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                iconImg.gameObject.SetActive(false);

                // Nhãn trạng thái đã giải thoát (khi em đạt GĐ 5)
                var stLbl = UIKit.Label(rowRt, "", 18f, UIKit.Gold, TextAlignmentOptions.MidlineRight, false, true);
                stLbl.name = "FreedStatus";
                stLbl.rectTransform.anchorMin = new Vector2(1f, 0f);
                stLbl.rectTransform.anchorMax = new Vector2(1f, 1f);
                stLbl.rectTransform.offsetMin = new Vector2(-168f, 0f);
                stLbl.rectTransform.offsetMax = new Vector2(0f, 0f);
                stLbl.gameObject.SetActive(false);

                hudChildRows.Add(new ChildHudRow
                {
                    key = prog.key,
                    accent = accent,
                    nameText = nameLbl,
                    stageDots = dots,
                    counterIcon = iconImg,
                    statusText = stLbl,
                });
            }

            builtChildCount = count;
            UpdateHudHeight();
        }

        private void UpdateHudHeight()
        {
            if (hudRoot == null || Loop == null) return;
            int count = hudChildRows.Count;
            float rowsH = count > 0 ? count * 40f - 6f : 0f;
            bool showCal = Loop.CalendarUnlocked;
            if (hudCalendarFooter != null) hudCalendarFooter.SetActive(showCal);
            if (hudRowsContainer != null)
                hudRowsContainer.offsetMin = new Vector2(20f, -76f - rowsH);

            float totalH = 76f + rowsH + 14f + (showCal ? 34f : 0f);
            hudRoot.offsetMin = new Vector2(-24f - HudPanelWidth, -24f - totalH);
            hudRoot.offsetMax = new Vector2(-24f, -24f);
        }

        public void RefreshHud()
        {
            if (hudRoot == null || hudDayText == null || Loop == null) return;
            if (builtChildCount != (Loop.children != null ? Loop.children.Count : 0))
                RebuildChildHudRows();

            var spec = EffectiveSpec;
            string pName = GetPeriodLabel(Loop.period);
            string clock = spec != null && (int)Loop.period < spec.dayTimeline.Count
                ? spec.dayTimeline[(int)Loop.period].clockRange
                : "";

            int displayDay = Mathf.Clamp(Loop.currentDay, 1, Mathf.Max(1, Loop.TotalDays));
            string dayFmt = T.Table != null && T.Table.Has("story.hud.day_short")
                ? T.Format("story.hud.day_short", displayDay, Loop.TotalDays, pName)
                : T.Format("story.hud.day_header", displayDay, Loop.TotalDays, pName, clock);
            hudDayText.text = dayFmt;
            if (hudClockText != null) hudClockText.text = clock;

            Color periodAccent = Loop.IsNight ? UIKit.BloodBright : UIKit.Gold;
            if (hudAccent != null) hudAccent.color = Loop.IsNight ? UIKit.Blood : UIKit.Gold;
            if (hudProgressFill != null)
            {
                hudProgressFill.color = periodAccent;
                float fill = Mathf.Clamp(Loop.PeriodProgress01, 0.03f, 1f);
                hudProgressFill.rectTransform.anchorMax = new Vector2(fill, 1f);
            }

            int remaining = Loop.counterUsesRemaining;
            int maxCounter = Loop.MaxCounterUsesPerNight;
            string usesStr = $"{remaining}/{maxCounter}";
            if (hudCounterIcon != null)
                hudCounterIcon.color = remaining <= 0 ? UIKit.BloodBright : UIKit.Gold;
            if (hudCounterText != null)
            {
                hudCounterText.text = usesStr;
                hudCounterText.color = remaining <= 0 ? UIKit.BloodBright : UIKit.Ink;
            }
            Color dimDot = new Color(0.84f, 0.80f, 0.75f, 0.34f);

            for (int i = 0; i < hudChildRows.Count; i++)
            {
                var row = hudChildRows[i];
                var prog = Loop.GetChildProgress(row.key);
                int stage = prog != null ? (int)prog.stage : 1;
                bool freed = prog != null && prog.IsFreed;

                for (int d = 0; d < row.stageDots.Length; d++)
                {
                    bool lit = d < stage;
                    row.stageDots[d].sprite = lit ? UIKit.CircleSprite : UIKit.CircleRingSprite;
                    row.stageDots[d].color = lit ? (freed ? UIKit.Gold : row.accent) : dimDot;
                }

                bool hasOwned = Loop.HasCounter(row.key);
                if (row.nameText != null)
                    row.nameText.color = freed ? UIKit.Gold : UIKit.Ink;

                if (freed && row.statusText != null)
                {
                    if (row.counterIcon != null) row.counterIcon.gameObject.SetActive(false);
                    row.statusText.gameObject.SetActive(true);
                    row.statusText.text = T.Table != null && T.Table.Has("story.hud.child_freed")
                        ? T.Get("story.hud.child_freed")
                        : Loc.Pick("Đã giải thoát", "Freed");
                    row.statusText.color = UIKit.Gold;
                }
                else
                {
                    if (row.statusText != null) row.statusText.gameObject.SetActive(false);
                    if (row.counterIcon != null)
                    {
                        row.counterIcon.gameObject.SetActive(hasOwned);
                        row.counterIcon.color = remaining <= 0 ? UIKit.BloodBright : UIKit.Gold;
                    }
                }
            }

            if (hudCalendarHintText != null)
                hudCalendarHintText.text = Mobile.MobileControls.Enabled ? T.Get("mobile.calendar_hint")
                    : T.Table != null && T.Table.Has("story.hud.calendar_hint") ? T.Get("story.hud.calendar_hint") : "[L]";

            if (hudCalendarFooter != null && hudCalendarFooter.activeSelf != Loop.CalendarUnlocked)
                UpdateHudHeight();
        }

        private string GetPeriodLabel(DayPeriod p)
        {
            string key = "story.hud.period." + (int)p;
            if (T.Table != null && T.Table.Has(key))
                return T.Get(key);
            var spec = EffectiveSpec;
            if (spec != null && (int)p < spec.dayTimeline.Count)
                return spec.dayTimeline[(int)p].period;
            return p.ToString();
        }

        public void ShowNotePopup(string title, string body)
        {
            if (NetPlayerProxy.ForwardNote(title, body)) return;
            CloseModal();
            modalOwner = new object();
            ModalUI.Open(modalOwner);
            BlackwoodHUD.PushOverlayHide(modalOwner);

            var bg = UIFactory.Panel("M0_NoteModal", UIKit.TopLayer, UIKit.Backdrop, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            activeModal = bg.gameObject;

            var sheet = UIKit.PaperSheet(bg.transform, "NoteSheet", new Vector2(0.22f, 0.20f), new Vector2(0.78f, 0.80f), Vector2.zero, Vector2.zero);
            UIFactory.Panel("TopRibbon", sheet, UIKit.CrayonRed, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -5f), Vector2.zero).raycastTarget = false;

            var tLbl = UIKit.Label(sheet, title, 30f, UIKit.PaperInk, TextAlignmentOptions.TopLeft, true, true);
            tLbl.rectTransform.offsetMin = new Vector2(44f, -96f);
            tLbl.rectTransform.offsetMax = new Vector2(-44f, -28f);

            UIKit.Divider(sheet, "Rule", UIKit.PaperBorder, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(44f, -104f), new Vector2(-44f, -102f));

            var bLbl = UIKit.Label(sheet, body, 22f, UIKit.PaperInk, TextAlignmentOptions.TopLeft, true, false);
            bLbl.rectTransform.offsetMin = new Vector2(44f, 100f);
            bLbl.rectTransform.offsetMax = new Vector2(-44f, -120f);
            bLbl.lineSpacing = 8f;

            var btnHost = UIFactory.Rect("CloseHost", sheet, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-110f, 28f), new Vector2(110f, 80f));
            string closeLabel = T.Table != null && T.Table.Has("story.ui.close") ? T.Get("story.ui.close") : Loc.Pick("Đóng", "Close");
            UIKit.ActionButton(btnHost, closeLabel, CloseModal, primary: false, width: 220f, height: 52f);
        }

        public void OpenCalendarModal()
        {
            var spec = EffectiveSpec;
            if (spec == null || Loop == null) return;
            CloseModal();
            modalOwner = new object();
            ModalUI.Open(modalOwner);
            // Ẩn toàn bộ HUD, thẻ phím điều khiển và thanh đồ phía sau khi mở cuốn lịch
            BlackwoodHUD.PushOverlayHide(modalOwner);

            var bg = UIFactory.Panel("M0_CalendarModal", UIKit.TopLayer, UIKit.Backdrop, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            activeModal = bg.gameObject;

            var sheet = UIKit.PaperSheet(bg.transform, "CalendarSheet", new Vector2(0.14f, 0.11f), new Vector2(0.86f, 0.89f), Vector2.zero, Vector2.zero);
            // Đường viền bút sáp đỏ mảnh trên mép tờ giấy
            UIFactory.Panel("CrayonTop", sheet, UIKit.CrayonRed, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(18f, -10f), new Vector2(-18f, -5f)).raycastTarget = false;

            var cal = spec.calendar;
            int boxCount = Mathf.Max(1, Loop.TotalDays);
            bool matchesFullSpec = boxCount == spec.days;

            var head = UIKit.Label(sheet, T.Get("story.calendar.title"), 34f, UIKit.PaperInk, TextAlignmentOptions.Top, true, true);
            head.rectTransform.anchorMin = new Vector2(0f, 1f);
            head.rectTransform.anchorMax = new Vector2(1f, 1f);
            head.rectTransform.offsetMin = new Vector2(36f, -76f);
            head.rectTransform.offsetMax = new Vector2(-36f, -24f);
            head.characterSpacing = 4f;

            string noteBody = matchesFullSpec && !string.IsNullOrEmpty(cal.text)
                ? cal.text
                : T.Format("story.calendar.note_fmt", boxCount);
            var note = UIKit.Label(sheet, $"\"{noteBody}\"", 21f, UIKit.CrayonRed, TextAlignmentOptions.Top, true, false);
            note.fontStyle = FontStyles.Italic;
            note.rectTransform.anchorMin = new Vector2(0f, 1f);
            note.rectTransform.anchorMax = new Vector2(1f, 1f);
            note.rectTransform.offsetMin = new Vector2(48f, -122f);
            note.rectTransform.offsetMax = new Vector2(-48f, -78f);

            UIKit.Divider(sheet, "HeaderRule", UIKit.PaperBorder, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(44f, -134f), new Vector2(-44f, -132f));

            var activeKeys = campaignConfig != null ? campaignConfig.GetEffectiveActiveChildKeys() : null;
            int marked = Loop.CalendarBoxesMarked;
            const float padX = 0.045f;
            float gap = boxCount <= 2 ? 0.032f : 0.016f;
            float totalW = 1f - padX * 2f - gap * Mathf.Max(0, boxCount - 1);
            float cellW = totalW / boxCount;
            string lastBoxText = matchesFullSpec && !string.IsNullOrEmpty(cal.lastBox)
                ? cal.lastBox
                : T.Get("story.calendar.last_box");

            float nameSize = boxCount <= 3 ? 34f : 26f;
            float xSize = boxCount <= 3 ? 196f : 124f;

            for (int i = 0; i < boxCount; i++)
            {
                string key = ResolveCalendarChildKey(i, activeKeys, cal);
                var child = !string.IsNullOrEmpty(key) ? spec.GetChild(key) : null;
                float x0 = padX + i * (cellW + gap);
                bool crossed = i < marked;
                bool isLastNight = i == boxCount - 1;
                bool isToday = i + 1 == Loop.currentDay;
                Color crayonTint = UIKit.ChildAccent(key);

                Color cardBg = crossed ? UIKit.PaperCardPast : UIKit.PaperCard;
                Color cardBorder = isLastNight ? UIKit.BorderBlood : UIKit.PaperBorder;
                var cell = UIKit.Card(sheet, "Box" + (i + 1), new Vector2(x0, 0.16f), new Vector2(x0 + cellW, 0.80f), Vector2.zero, Vector2.zero, cardBg, cardBorder);

                // Dải màu sáp phía trên mỗi ô ngày
                UIFactory.Panel("CrayonBar", cell, crayonTint, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(8f, -10f), new Vector2(-8f, -4f)).raycastTarget = false;

                // Nhãn NGÀY {i+1}
                string dayNumText = T.Table != null && T.Table.Has("story.calendar.day_num")
                    ? T.Format("story.calendar.day_num", i + 1)
                    : $"NGÀY {i + 1}";
                var dayNum = UIKit.Label(cell, dayNumText, 19f, UIKit.PaperMuted, TextAlignmentOptions.Top, true, true);
                dayNum.rectTransform.anchorMin = new Vector2(0f, 1f);
                dayNum.rectTransform.anchorMax = new Vector2(1f, 1f);
                dayNum.rectTransform.offsetMin = new Vector2(14f, -52f);
                dayNum.rectTransform.offsetMax = new Vector2(-14f, -22f);
                dayNum.characterSpacing = 5f;

                // Tên em nhỏ (Noto Serif đậm)
                string childLabel = child != null ? child.shortName : key;
                var childTitle = UIKit.Label(cell, childLabel, nameSize, UIKit.PaperInk, TextAlignmentOptions.Top, true, true);
                childTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
                childTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
                childTitle.rectTransform.offsetMin = new Vector2(14f, -102f);
                childTitle.rectTransform.offsetMax = new Vector2(-14f, -54f);

                UIKit.Divider(cell, "CellRule", UIKit.PaperBorder, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -110f), new Vector2(-24f, -108f));

                // Dấu X bút sáp đỏ vẽ bằng Image cho các ngày đã qua
                if (crossed)
                {
                    var xRt = UIFactory.Rect("CrayonX", cell, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                        new Vector2(-xSize * 0.5f, -xSize * 0.5f - 14f),
                        new Vector2(xSize * 0.5f, xSize * 0.5f - 14f));
                    var xImg = xRt.gameObject.AddComponent<Image>();
                    xImg.sprite = UIKit.CrayonXSprite;
                    xImg.preserveAspect = true;
                    xImg.color = isLastNight ? new Color(UIKit.CrayonRed.r, UIKit.CrayonRed.g, UIKit.CrayonRed.b, 0.55f) : UIKit.CrayonRed;
                    xImg.raycastTarget = false;
                }

                // Khối cảnh báo ở ô đêm cuối
                if (isLastNight)
                {
                    var warnCard = UIKit.Card(cell, "LastNightWarning", new Vector2(0f, 0.27f), new Vector2(1f, 0.59f), new Vector2(24f, 0f), new Vector2(-24f, 0f), UIKit.CrayonWarningBg, UIKit.BorderBlood);
                    string badgeTxt = T.Table != null && T.Table.Has("story.calendar.last_badge") ? T.Get("story.calendar.last_badge") : "ĐÊM CUỐI";
                    var badge = UIKit.Label(warnCard, badgeTxt, 18f, UIKit.CrayonRed, TextAlignmentOptions.Top, true, true);
                    badge.rectTransform.anchorMin = new Vector2(0f, 1f);
                    badge.rectTransform.anchorMax = new Vector2(1f, 1f);
                    badge.rectTransform.offsetMin = new Vector2(14f, -44f);
                    badge.rectTransform.offsetMax = new Vector2(-14f, -18f);
                    badge.characterSpacing = 4f;

                    var warnLbl = UIKit.Label(warnCard, lastBoxText, boxCount <= 3 ? 21f : 18f, UIKit.PaperInk, TextAlignmentOptions.Center, true, true);
                    warnLbl.rectTransform.offsetMin = new Vector2(18f, 16f);
                    warnLbl.rectTransform.offsetMax = new Vector2(-18f, -42f);
                    warnLbl.lineSpacing = 4f;
                }

                // Chân ô: hành/đốm sáng + trạng thái (Đã qua / Hôm nay)
                string elemInfo = child != null ? $"{child.element} · {child.wisp}" : "";
                string statusTag = "";
                Color statusCol = UIKit.PaperMuted;
                if (crossed && T.Table != null && T.Table.Has("story.calendar.day_passed"))
                {
                    statusTag = T.Get("story.calendar.day_passed");
                    statusCol = UIKit.CrayonRed;
                }
                else if (isToday && T.Table != null && T.Table.Has("story.calendar.day_current"))
                {
                    statusTag = T.Get("story.calendar.day_current");
                    statusCol = UIKit.PaperInk;
                }

                var elemLbl = UIKit.Label(cell, elemInfo, 19f, UIKit.PaperMuted, TextAlignmentOptions.Bottom, true, false);
                elemLbl.rectTransform.anchorMin = new Vector2(0f, 0f);
                elemLbl.rectTransform.anchorMax = new Vector2(1f, 0f);
                elemLbl.rectTransform.offsetMin = new Vector2(14f, 44f);
                elemLbl.rectTransform.offsetMax = new Vector2(-14f, 80f);

                if (!string.IsNullOrEmpty(statusTag))
                {
                    var stLbl = UIKit.Label(cell, statusTag, 18f, statusCol, TextAlignmentOptions.Bottom, true, true);
                    stLbl.rectTransform.anchorMin = new Vector2(0f, 0f);
                    stLbl.rectTransform.anchorMax = new Vector2(1f, 0f);
                    stLbl.rectTransform.offsetMin = new Vector2(14f, 14f);
                    stLbl.rectTransform.offsetMax = new Vector2(-14f, 44f);
                }
            }

            // Nút đóng cùng phong cách UIKit
            var btnHost = UIFactory.Rect("CloseHost", sheet, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-115f, 26f), new Vector2(115f, 78f));
            string closeText = T.Table != null && T.Table.Has("story.ui.close") ? T.Get("story.ui.close") : Loc.Pick("Đóng", "Close");
            UIKit.ActionButton(btnHost, closeText, CloseModal, primary: false, width: 230f, height: 52f);
        }

        private static string ResolveCalendarChildKey(int dayIndex, List<string> activeKeys, StoryCalendarDef cal)
        {
            if (activeKeys != null && dayIndex < activeKeys.Count)
                return activeKeys[dayIndex];
            if (cal != null && cal.drawnBy != null && dayIndex < cal.drawnBy.Count)
                return cal.drawnBy[dayIndex];
            return "";
        }

        public void CloseModal()
        {
            if (activeModal != null) { Destroy(activeModal); activeModal = null; }
            if (modalOwner != null)
            {
                BlackwoodHUD.PopOverlayHide(modalOwner);
                ModalUI.Close(modalOwner);
                modalOwner = null;
            }
        }

        /// <summary>Thẻ chuyển ngày toàn màn mờ dần ~2.5s (không chặn input).</summary>
        public void ShowDayTransitionCard(int day, int totalDays)
        {
            if (IsDedicated) return;
            HideDayCard();
            int clampedDay = Mathf.Clamp(day, 1, Mathf.Max(1, totalDays));
            var root = UIFactory.Panel("M0_DayTransitionCard", UIKit.TopLayer, new Color(0.015f, 0.012f, 0.014f, 0.80f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            root.raycastTarget = false;
            dayCardRoot = root.gameObject;
            dayCardGroup = dayCardRoot.AddComponent<CanvasGroup>();
            dayCardGroup.alpha = 0f;
            dayCardGroup.interactable = false;
            dayCardGroup.blocksRaycasts = false;
            dayCardElapsed = 0f;

            var card = UIKit.Card(root.transform, "DayCardInner",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-410f, -118f), new Vector2(410f, 118f),
                UIKit.Panel, UIKit.Border, UIKit.Gold);

            string titleText = T.Table != null && T.Table.Has("story.daycard.title")
                ? T.Format("story.daycard.title", clampedDay, totalDays)
                : Loc.Pick($"NGÀY {clampedDay} / {totalDays}", $"DAY {clampedDay} / {totalDays}");

            var titleLbl = UIKit.Label(card, titleText, 54f, UIKit.Gold, TextAlignmentOptions.Center, true, true);
            titleLbl.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            titleLbl.rectTransform.anchorMax = new Vector2(1f, 1f);
            titleLbl.rectTransform.offsetMin = new Vector2(36f, 6f);
            titleLbl.rectTransform.offsetMax = new Vector2(-36f, -18f);
            titleLbl.characterSpacing = 6f;

            UIKit.Divider(card, "CardRule", UIKit.Border, new Vector2(0.14f, 0.5f), new Vector2(0.86f, 0.5f), new Vector2(0f, -1f), new Vector2(0f, 1f));

            string hintText = T.Table != null && T.Table.Has("story.daycard.hint")
                ? T.Get("story.daycard.hint")
                : Loc.Pick("Nhấn [L] xem cuốn lịch · Điều tra manh mối ban ngày trước khi đêm xuống.", "Press [L] to view the calendar · Investigate daytime clues before nightfall.");

            var hintLbl = UIKit.Label(card, hintText, 22f, UIKit.Ink, TextAlignmentOptions.Center, false, false);
            hintLbl.rectTransform.anchorMin = new Vector2(0f, 0f);
            hintLbl.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            hintLbl.rectTransform.offsetMin = new Vector2(40f, 20f);
            hintLbl.rectTransform.offsetMax = new Vector2(-40f, -12f);
        }

        private void UpdateDayCard()
        {
            if (dayCardRoot == null || dayCardGroup == null) return;
            dayCardElapsed += Time.deltaTime;
            const float fadeIn = 0.35f;
            const float fadeOutStart = 1.90f;
            if (dayCardElapsed >= DayCardDuration)
            {
                HideDayCard();
                return;
            }
            if (dayCardElapsed < fadeIn)
                dayCardGroup.alpha = Mathf.Clamp01(dayCardElapsed / fadeIn);
            else if (dayCardElapsed > fadeOutStart)
                dayCardGroup.alpha = Mathf.Clamp01(1f - (dayCardElapsed - fadeOutStart) / (DayCardDuration - fadeOutStart));
            else
                dayCardGroup.alpha = 1f;
        }

        public void HideDayCard()
        {
            if (dayCardRoot != null)
            {
                Destroy(dayCardRoot);
                dayCardRoot = null;
                dayCardGroup = null;
            }
            dayCardElapsed = 0f;
        }

        /// <summary>Dừng gameplay, khóa tương tác, ẩn/dừng Bà Peake, hiện toast + thẻ tạm và phát StoryEvents.CampaignEnded đúng một lần.</summary>
        public void CheckAndHandleCampaignEnd()
        {
            if (!Active || Loop == null || campaignEndFired) return;
            if (!Loop.campaignLost && !Loop.curseBroken) return;
            if (Time.unscaledTime < releaseBeforeEndingUntil) return;

            campaignEndFired = true;
            MarkNetworkChange();
            bool won = Loop.curseBroken && !Loop.campaignLost;

            CloseModal();
            HideDayCard();
            ApplyDayNightState(force: true);
            SyncAllCluesFromLoop();

            var hk = HousekeeperAI.Instance;
            if (hk != null && !IsNetworkReplica)
            {
                hk.SetSuspended(true);
                hk.PoseAt(peakeDaySafePos, 180f);
            }

            if (IsDedicated) return;
            if (endCardModalOwner == null)
            {
                endCardModalOwner = new object();
                ModalUI.Open(endCardModalOwner);
            }

            string toastMsg = won
                ? (T.Table != null && T.Table.Has("story.toast.campaign_won")
                    ? T.Get("story.toast.campaign_won")
                    : Loc.Pick("Lời nguyền đã hóa giải — mọi linh hồn đã được giải thoát!", "Curse broken — all souls have been freed!"))
                : T.Format("story.toast.campaign_lost", Loop.TotalDays);
            BlackwoodHUD.Toast(toastMsg);

            ShowTemporaryEndCard(won);
            RefreshHud();
            WriteTelemetryFile();
            StoryEvents.RaiseCampaignEnded(won);
        }

        private void ShowTemporaryEndCard(bool won)
        {
            if (endCardRoot != null) Destroy(endCardRoot);

            var accent = won ? UIKit.Gold : UIKit.BloodBright;
            var border = won ? UIKit.Border : UIKit.BorderBlood;
            var card = UIKit.Card(UIKit.TopLayer, "M0_TempEndCard",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-430f, -128f), new Vector2(430f, 128f),
                UIKit.Panel, border, accent);
            endCardRoot = card.gameObject;

            string titleKey = won ? "story.endcard.won_title" : "story.endcard.lost_title";
            string bodyKey = won ? "story.endcard.won_body" : "story.endcard.lost_body";
            string title = T.Table != null && T.Table.Has(titleKey)
                ? T.Get(titleKey)
                : (won ? Loc.Pick("LỜI NGUYỀN ĐÃ PHÁ", "CURSE BROKEN") : Loc.Pick("BÌNH MINH KHÔNG ĐẾN", "DAWN NEVER CAME"));
            string body = T.Table != null && T.Table.Has(bodyKey)
                ? T.Format(bodyKey, Loop.TotalDays)
                : (won
                    ? Loc.Pick("Mọi linh hồn trẻ thơ đã sẵn sàng siêu thoát.", "All young spirits are ready to pass on.")
                    : Loc.Pick($"Hết {Loop.TotalDays} đêm — vẫn còn linh hồn mắc kẹt trong dinh thự.", $"After {Loop.TotalDays} nights — spirits remain trapped in the manor."));

            var titleLbl = UIKit.Label(card, title, 42f, accent, TextAlignmentOptions.Center, true, true);
            titleLbl.rectTransform.anchorMin = new Vector2(0f, 0.52f);
            titleLbl.rectTransform.anchorMax = new Vector2(1f, 1f);
            titleLbl.rectTransform.offsetMin = new Vector2(36f, 4f);
            titleLbl.rectTransform.offsetMax = new Vector2(-36f, -18f);
            titleLbl.characterSpacing = 4f;

            UIKit.Divider(card, "EndRule", border, new Vector2(0.12f, 0.50f), new Vector2(0.88f, 0.50f), new Vector2(0f, -1f), new Vector2(0f, 1f));

            var bodyLbl = UIKit.Label(card, body, 22f, UIKit.Ink, TextAlignmentOptions.Center, false, false);
            bodyLbl.rectTransform.anchorMin = new Vector2(0f, 0f);
            bodyLbl.rectTransform.anchorMax = new Vector2(1f, 0.48f);
            bodyLbl.rectTransform.offsetMin = new Vector2(36f, 20f);
            bodyLbl.rectTransform.offsetMax = new Vector2(-36f, -10f);
        }

        public void HideTemporaryEndCard()
        {
            if (endCardRoot != null)
            {
                Destroy(endCardRoot);
                endCardRoot = null;
            }
            if (endCardModalOwner != null)
            {
                ModalUI.Close(endCardModalOwner);
                endCardModalOwner = null;
            }
        }

        public void WriteTelemetryFile()
        {
            if (Loop == null) return;
            try
            {
                Directory.CreateDirectory("Temp/Blackwood");
                var sb = new System.Text.StringBuilder();
                sb.AppendLine($"=== M0 VERTICAL SLICE TELEMETRY ({DateTime.Now:yyyy-MM-dd HH:mm:ss}) ===");
                var o = Loop.GetChildProgress("ollie");
                var tb = Loop.GetChildProgress("toby");
                sb.AppendLine($"Day={Loop.currentDay}/{Loop.TotalDays} Period={Loop.period} OllieStage={(o != null ? (int)o.stage : 0)} TobyStage={(tb != null ? (int)tb.stage : 0)} Uses={Loop.counterUsesRemaining}/{Loop.MaxCounterUsesPerNight}");
                foreach (var e in Loop.telemetry)
                    sb.AppendLine($"  Day {e.day}: nightSec={e.nightElapsedSeconds:F1} deathsPeake={e.deathsPeake} deathsDemon={e.deathsDemon} stuckCount={e.stuckCount}");
                File.WriteAllText("Temp/Blackwood/m0_telemetry.log", sb.ToString());
            }
            catch (IOException) { }
        }

        public void Capture(SaveData data)
        {
            if (!Active || Loop == null || data == null) return;
            data.m0StateJson = Loop.ToJson();
            data.hasStoryClock = true;
            data.storyClockSeconds = Time.time;
        }

        public void Restore(SaveData data)
        {
            if (IsNetworkReplica || data == null || string.IsNullOrEmpty(data.m0StateJson)) return;
            var restored = StoryLoopState.FromJson(data.m0StateJson, campaignConfig);
            if (restored == null) return;
            var spec = EffectiveSpec;
            string difficulty = restored.isNightmare ? "Ác Mộng" : "Thường";
            restored.Bind(spec, campaignConfig, difficulty);
            restored.RebaseCalmTimers(Time.time, data.hasStoryClock ? data.storyClockSeconds : (float?)null);

            Active = true;
            GameFlow.VerticalSliceM0 = true;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (houseRootObjects != null) houseRootObjects.gameObject.SetActive(true);
            Loop = restored;

            EnsureRuntimeSystems();
            UnlockStaircaseDoorForCampaignB();
            HideDayCard();
            HideTemporaryEndCard();
            campaignEndFired = false;
            ApplyDayNightState(force: true);
            SyncAllCluesFromLoop();
            PlacePlayerAtHaleSpawn();
            RefreshHud();
            if (IsCampaignEnded)
                CheckAndHandleCampaignEnd();
        }
    }
}
