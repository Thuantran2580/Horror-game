using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Blackwood.Core;
using Blackwood.DebugTools;
using Blackwood.Interaction;
using Blackwood.Inventory;
using Blackwood.Story;
using Blackwood.UI;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blackwood.Net
{
    /// <summary>
    /// Điều phối phiên co-op 2 người trên BW_NetworkManager (NetworkManager + UnityTransport, cổng 7777,
    /// ConnectionApproval tối đa 2 người). Không can thiệp vào chế độ một người khi chưa bật mạng.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class CoopSessionManager : MonoBehaviour
    {
        private const string MenuScenePath = "Assets/BlackwoodManor/Scenes/BW_Main.unity";
        public static CoopSessionManager Instance { get; private set; }

        /// <summary>Thông báo toast giữ qua lần nạp lại scene để hiển thị ngay khi về menu chính.</summary>
        public static string PendingMenuToast { get; private set; }

        public static string ConsumePendingMenuToast()
        {
            string msg = PendingMenuToast;
            PendingMenuToast = null;
            return msg;
        }

        [SerializeField] private ushort defaultPort = CoopRules.DefaultPort;
        [SerializeField] private int maxPlayers = CoopRules.MaxPlayers;

        private NetworkManager nm;
        private UnityTransport transport;
        private bool callbacksHooked;
        private bool localInitiatedDisconnect;
        private bool transportFailed;
        private bool returningToMenu;
        private GameObject menuRecovery;
        private TMP_Text menuRecoveryDetail;
        private TMP_Text menuRecoveryRetryLabel;
        private bool twoPlayersLogged;
        private bool freedBothLogged;
        private bool endingPresented;
        private int sentRevision = -1;
        private bool storySendRequested;
        private float nextStorySend;
        private float nextStoryBurst;
        private int storyPackets;
        private int storyBytes;
        private float nextStoryStats;
        private Coroutine connectTimeoutRoutine;
        private Coroutine cliAutomationRoutine;

        public bool IsListening => nm != null && nm.IsListening;
        public bool IsHost => nm != null && nm.IsHost;
        public bool IsClientOnly => nm != null && nm.IsClient && !nm.IsHost;
        public bool IsInCoopGame { get; private set; }
        public string CurrentStatus { get; private set; } = string.Empty;

        public event Action<string> StatusChanged;
        public event Action<bool> MatchEntered;
        public event Action<string> LobbyError;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Application.runInBackground = true;
            nm = GetComponent<NetworkManager>();
            transport = GetComponent<UnityTransport>();
            if (nm != null && nm.NetworkConfig != null)
            {
                nm.NetworkConfig.ConnectionApproval = true;
                nm.NetworkConfig.EnableSceneManagement = true;
            }
            SceneManager.sceneLoaded += OnSceneLoaded;
            if (ServerBootstrap.IsRequested)
                ServerBootstrap.PrepareScene();
        }

        private void Start()
        {
            HookCallbacks();
            if (ServerBootstrap.IsRequested)
                ServerBootstrap.Start(nm, transport);
            else
                TryStartCliAutomation();
        }

        private void OnDestroy()
        {
            Loc.Changed -= RefreshMenuRecoveryText;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            UnhookCallbacks();
            if (Instance == this) Instance = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            Loc.Changed -= RefreshMenuRecoveryText;
            if (menuRecovery != null) Destroy(menuRecovery);
            menuRecovery = null;
            menuRecoveryDetail = null;
            menuRecoveryRetryLabel = null;
            IsInCoopGame = false;
            returningToMenu = false;
            localInitiatedDisconnect = false;
            transportFailed = false;
            twoPlayersLogged = false;
            endingPresented = false;
            freedBothLogged = false;
            sentRevision = -1;
            storySendRequested = false;
            nextStorySend = nextStoryBurst = 0f;
            storyPackets = storyBytes = 0;
            nextStoryStats = 0f;
            if (connectTimeoutRoutine != null) { StopCoroutine(connectTimeoutRoutine); connectTimeoutRoutine = null; }
            if (nm != null && nm.IsListening)
                nm.Shutdown();
        }

        private void HookCallbacks()
        {
            if (callbacksHooked || nm == null) return;
            callbacksHooked = true;
            nm.ConnectionApprovalCallback = HandleConnectionApproval;
            nm.OnClientConnectedCallback += HandleClientConnected;
            nm.OnClientDisconnectCallback += HandleClientDisconnected;
            nm.OnTransportFailure += HandleTransportFailure;
        }

        private void UnhookCallbacks()
        {
            if (!callbacksHooked || nm == null) return;
            callbacksHooked = false;
            nm.ConnectionApprovalCallback = null;
            nm.OnClientConnectedCallback -= HandleClientConnected;
            nm.OnClientDisconnectCallback -= HandleClientDisconnected;
            nm.OnTransportFailure -= HandleTransportFailure;
        }

        private void SetStatus(string message)
        {
            CurrentStatus = message ?? string.Empty;
            StatusChanged?.Invoke(CurrentStatus);
        }

        /// <summary>Mở phòng Host (Evelyn) trên cổng UDP 7777, tối đa 2 người.</summary>
        public bool StartHost()
        {
            if (nm == null || transport == null)
            {
                SetStatus(T.Get("net.error_no_manager"));
                return false;
            }
            if (nm.IsListening) nm.Shutdown();

            HookCallbacks();
            localInitiatedDisconnect = false;
            transportFailed = false;
            returningToMenu = false;
            twoPlayersLogged = false;
            IsInCoopGame = false;

            nm.NetworkConfig.ConnectionApproval = true;
            nm.NetworkConfig.EnableSceneManagement = true;
            transport.SetConnectionData(CoopRules.DefaultAddress, defaultPort, "0.0.0.0");

            if (!nm.StartHost())
            {
                string err = T.Get("net.error_host_failed");
                SetStatus(err);
                LobbyError?.Invoke(err);
                return false;
            }

            SetStatus(T.Format("net.status_hosting", defaultPort));
            Debug.Log($"[BW_Net] Host started on UDP {defaultPort} (max {maxPlayers}).");
            return true;
        }

        /// <summary>Tham gia phòng (Alex) tại địa chỉ IP nhập vào, mặc định 127.0.0.1:7777.</summary>
        public bool StartClient(string rawIp)
        {
            if (nm == null || transport == null)
            {
                SetStatus(T.Get("net.error_no_manager"));
                return false;
            }
            if (!CoopRules.NormalizeEndpoint(rawIp, defaultPort, out string ip, out ushort port, out string errKey))
            {
                string err = T.Get(errKey);
                SetStatus(err);
                LobbyError?.Invoke(err);
                return false;
            }

            if (nm.IsListening) nm.Shutdown();

            HookCallbacks();
            localInitiatedDisconnect = false;
            transportFailed = false;
            returningToMenu = false;
            twoPlayersLogged = false;
            IsInCoopGame = false;

            nm.NetworkConfig.EnableSceneManagement = true;
            transport.SetConnectionData(ip, port);

            if (!nm.StartClient())
            {
                string err = T.Get("net.error_join_failed");
                SetStatus(err);
                LobbyError?.Invoke(err);
                return false;
            }

            SetStatus(T.Format("net.status_connecting", ip, port));
            Debug.Log($"[BW_Net] Client connecting to {ip}:{port}...");

            if (connectTimeoutRoutine != null) StopCoroutine(connectTimeoutRoutine);
            connectTimeoutRoutine = StartCoroutine(ConnectTimeoutRoutine(12f));
            return true;
        }

        /// <summary>Huỷ chờ trong sảnh hoặc rời phòng đang chơi để về menu chính với toast.</summary>
        public void CancelOrLeave(bool returnToMenuIfInGame = true)
        {
            localInitiatedDisconnect = true;
            if (connectTimeoutRoutine != null) { StopCoroutine(connectTimeoutRoutine); connectTimeoutRoutine = null; }

            bool wasInGame = IsInCoopGame;
            if (wasInGame && returnToMenuIfInGame)
            {
                ReturnToMenuWithToast(T.Get("net.toast.left"));
            }
            else
            {
                IsInCoopGame = false;
                if (nm != null && nm.IsListening) nm.Shutdown();
                SetStatus(T.Get("net.status_idle"));
            }
        }

        private void HandleConnectionApproval(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            int currentCount = nm != null ? nm.ConnectedClientsIds.Count : 0;
            bool ok = CoopRules.ValidateApproval(currentCount, maxPlayers, out string reason);
            // Giữ phòng cho phiên hiện tại đến khi người cuối rời đi.
            if (nm.IsServer && !nm.IsClient && (IsInCoopGame || returningToMenu))
            {
                ok = false;
                reason = CoopRules.DisconnectReasonFull;
            }
            response.Approved = ok;
            response.CreatePlayerObject = ok;
            response.Reason = reason;
            response.Pending = false;
            Debug.Log($"[BW_Net] Approval client={request.ClientNetworkId} current={currentCount} approved={ok} reason='{reason}'");
        }

        private void HandleClientConnected(ulong clientId)
        {
            if (nm == null) return;
            Debug.Log($"[BW_Net] OnClientConnected clientId={clientId} isHost={nm.IsHost}");

            if (!nm.IsServer && clientId == nm.LocalClientId)
            {
                if (connectTimeoutRoutine != null) { StopCoroutine(connectTimeoutRoutine); connectTimeoutRoutine = null; }
                SetStatus(T.Get("net.status_connected"));
            }
        }

        public static void NotifyProxySpawned(NetPlayerProxy proxy)
        {
            if (Instance == null || proxy == null) return;
            if (NetPlayerProxy.ActiveProxies.Count >= 2)
                Instance.LogTwoPlayersConnectedOnce(Instance.IsHost ? "Host" : "Client");
        }

        private void LogTwoPlayersConnectedOnce(string role)
        {
            if (twoPlayersLogged) return;
            twoPlayersLogged = true;
            Debug.Log($"NET TWO PLAYERS CONNECTED ({role}, proxies={NetPlayerProxy.ActiveProxies.Count})");
        }

        internal bool EnterCoopMatch(bool isHost)
        {
            if (IsInCoopGame) return true;
            if (!IsListening || returningToMenu) return false;
            bool dedicated = nm.IsServer && !nm.IsClient;
            var story = M0SliceController.Instance;
            var menu = dedicated ? null : FindFirstObjectByType<MainMenuController>(FindObjectsInactive.Include);
            if (story == null || (!dedicated && menu == null))
            {
                if (dedicated) ServerBootstrap.Fail("Missing story controller.");
                else ReturnToMenuWithToast(T.Get("net.toast.transport_error"));
                return false;
            }

            IsInCoopGame = true;
            SaveSystem.CurrentSlot = CoopRules.CoopSaveSlot;
            SaveSystem.PendingLoad = null;
            PlayerCharacter ch = isHost ? PlayerCharacter.Evelyn : PlayerCharacter.Alex;

            if (dedicated)
            {
                if (!story.Active) story.ActivateForCoop(true);
                GameFlow.Set(FlowState.Playing);
            }
            else menu.EnterCoopGame(ch, isHost);

            MatchEntered?.Invoke(isHost);
            return true;
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            if (nm == null) return;
            if (nm.IsServer && !nm.IsClient)
            {
                Debug.Log($"[BW_Net] Peer client {clientId} disconnected.");
                if (IsInCoopGame && !returningToMenu &&
                    (M0SliceController.Instance?.IsCampaignEnded != true || nm.ConnectedClientsIds.Count == 0))
                {
                    returningToMenu = true;
                    StartCoroutine(RestartDedicatedMatch());
                }
                return;
            }
            // Mỗi máy xem hết danh sách người làm dù máy kia đã về menu.
            if (endingPresented) return;
            if (connectTimeoutRoutine != null) { StopCoroutine(connectTimeoutRoutine); connectTimeoutRoutine = null; }

            if (nm.IsHost)
            {
                // Host tự tắt hoặc khách rời phòng
                if (clientId == nm.LocalClientId)
                {
                    if (IsInCoopGame && !returningToMenu)
                    {
                        string key = CoopRules.MapDisconnectReasonToTextKey(nm.DisconnectReason, localInitiatedDisconnect, transportFailed);
                        ReturnToMenuWithToast(T.Get(key));
                    }
                }
                else
                {
                    Debug.Log($"[BW_Net] Peer client {clientId} disconnected.");
                    if (IsInCoopGame && !returningToMenu)
                    {
                        // Theo kế hoạch N1 mục 5: mất kết nối / rời phòng -> về menu chính + toast lý do, không treo
                        ReturnToMenuWithToast(T.Get("net.toast.peer_left"));
                    }
                    else
                    {
                        SetStatus(T.Get("net.toast.peer_left"));
                    }
                }
                return;
            }

            // Phía Client bị ngắt kết nối hoặc từ chối
            string reasonKey = CoopRules.MapDisconnectReasonToTextKey(nm.DisconnectReason, localInitiatedDisconnect, transportFailed);
            string msg = T.Get(reasonKey);
            Debug.Log($"[BW_Net] Client disconnected (reason='{nm.DisconnectReason}', key={reasonKey})");

            if (IsInCoopGame)
            {
                ReturnToMenuWithToast(msg);
            }
            else
            {
                if (nm.IsListening) nm.Shutdown();
                SetStatus(msg);
                LobbyError?.Invoke(msg);
            }
        }

        private IEnumerator RestartDedicatedMatch()
        {
            var scene = SceneManager.GetActiveScene();
            GameFlow.Set(FlowState.Boot);
            // Đợi NGO xử lý xong callback rời phòng trước khi đóng phiên.
            yield return null;
            if (nm == null) { ServerBootstrap.Fail("Missing NetworkManager on restart."); yield break; }
            nm.Shutdown();
            float deadline = Time.realtimeSinceStartup + 10f;
            while (nm != null && (nm.IsListening || nm.ShutdownInProgress))
            {
                if (Time.realtimeSinceStartup >= deadline)
                {
                    ServerBootstrap.Fail("Network shutdown timed out.");
                    yield break;
                }
                yield return null;
            }

            SceneManager.MoveGameObjectToScene(gameObject, scene);
            SceneManager.LoadScene(scene.buildIndex);
        }

        public void BeginEndingPresentation()
        {
            endingPresented = true;
            NetStorySync.LocalPlayer?.ClearDeathNotice();
        }

        private void LateUpdate()
        {
            if (returningToMenu || menuRecovery != null) return;
            if (!IsInCoopGame && IsListening && nm.IsServer &&
                NetPlayerProxy.ActiveProxies.Count == CoopRules.MaxPlayers &&
                nm.ConnectedClientsIds.Count == CoopRules.MaxPlayers)
            {
                // Trên máy chủ riêng, người vào đầu tiên nhận vai Evelyn.
                ulong first = nm.IsHost ? nm.LocalClientId : nm.ConnectedClientsIds[0];
                SetStatus(T.Get("net.status_connected"));
                if (!EnterCoopMatch(true)) return;
                foreach (var proxy in NetPlayerProxy.ActiveProxies)
                {
                    if (proxy == null || !proxy.IsSpawned) continue;
                    proxy.PlaysEvelyn = proxy.OwnerClientId == first;
                    if (!proxy.IsOwner) proxy.EnterMatchRpc(proxy.PlaysEvelyn);
                }
            }
            SendStoryIfNeeded(false);
        }

        internal void SendStoryIfNeeded(bool force)
        {
            if (!IsInCoopGame || !IsListening || !nm.IsServer) return;
            var story = M0SliceController.Instance;
            if (story == null || !story.Active || story.Loop == null) return;
            if (force)
            {
                storySendRequested = true;
                return;
            }
            foreach (var proxy in NetPlayerProxy.ActiveProxies)
                if (proxy != null && proxy.IsSpawned) proxy.CheckRespawnArrival();

            float now = Time.unscaledTime;
            if (now < nextStoryBurst ||
                (!storySendRequested && sentRevision == story.NetworkRevision && now < nextStorySend)) return;
            if (nextStoryStats == 0f) nextStoryStats = now + 10f;
            if (now >= nextStoryStats)
            {
                if (Debug.isDebugBuild || ServerBootstrap.IsRequested)
                    Debug.Log($"[BW_Net] Story snapshots packets={storyPackets}, utf8Bytes={storyBytes}");
                nextStoryStats = now + 10f;
                storyPackets = storyBytes = 0;
            }
            string json = story.CaptureNetworkSnapshot();
            if (string.IsNullOrEmpty(json)) return;
            sentRevision = story.NetworkRevision;
            storySendRequested = false;
            nextStorySend = now + 1f;
            nextStoryBurst = now + 0.1f;
            int payloadBytes = System.Text.Encoding.UTF8.GetByteCount(json);
            int seen = 0;
            foreach (var proxy in NetPlayerProxy.ActiveProxies)
            {
                if (proxy == null || !proxy.IsSpawned) continue;
                if (!proxy.IsOwner)
                {
                    proxy.ReceiveStoryRpc(json);
                    storyPackets++;
                    storyBytes += payloadBytes;
                }
                if (proxy.OwnerSawRelease) seen++;
            }
            if (!freedBothLogged && seen == CoopRules.MaxPlayers && story.Loop.IsChildFreed("ollie"))
            {
                freedBothLogged = true;
                Debug.Log($"NET OLLIE FREED BOTH (owners={seen}, day={story.Loop.currentDay})");
            }
        }

        private void HandleTransportFailure()
        {
            if (ServerBootstrap.IsRequested)
            {
                ServerBootstrap.Fail("Mất kết nối Unity Transport trên máy chủ.");
                return;
            }
            transportFailed = true;
            Debug.LogWarning("[BW_Net] Transport failure detected.");
            string msg = T.Get("net.toast.transport_error");
            if (IsInCoopGame) ReturnToMenuWithToast(msg);
            else
            {
                if (nm != null && nm.IsListening) nm.Shutdown();
                SetStatus(msg);
                LobbyError?.Invoke(msg);
            }
        }

        private IEnumerator ConnectTimeoutRoutine(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            connectTimeoutRoutine = null;
            if (nm != null && nm.IsListening && !IsInCoopGame && !nm.IsHost)
            {
                Debug.LogWarning("[BW_Net] Connection timed out.");
                nm.Shutdown();
                string msg = T.Get("net.toast.timeout");
                SetStatus(msg);
                LobbyError?.Invoke(msg);
            }
        }

        /// <summary>Đưa người chơi về menu chính sạch sẽ, không treo, hiện toast lý do trên menu.</summary>
        public void ReturnToMenuWithToast(string toastMessage)
        {
            if (returningToMenu || menuRecovery != null) return;
            returningToMenu = true;

            var pause = FindFirstObjectByType<PauseMenu>();
            if (SettingsMenuUI.Instance != null && SettingsMenuUI.Instance.IsOpen)
                SettingsMenuUI.Instance.Close();
            if (pause != null && pause.IsOpen) pause.Resume();
            GameFlow.Set(FlowState.Boot);
            IsInCoopGame = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            ModalUI.CloseAll();
            NetStorySync.LocalPlayer?.ClearDeathNotice();
            if (connectTimeoutRoutine != null) { StopCoroutine(connectTimeoutRoutine); connectTimeoutRoutine = null; }
            if (nm != null && nm.IsListening && !nm.ShutdownInProgress) nm.Shutdown();

            GameFlow.VerticalSliceM0 = false;
            GameFlow.PendingStart = StartMode.None;
            SaveSystem.PendingLoad = null;
            PendingMenuToast = string.IsNullOrEmpty(toastMessage) ? T.Get("net.toast.disconnected") : toastMessage;

            LoadingScreen.Load(onFailure: RetryMenuLoad);
        }

        private void RetryMenuLoad()
        {
            LoadingScreen.Load(MenuScenePath, onFailure: ShowMenuRecovery);
        }

        private void ShowMenuRecovery()
        {
            returningToMenu = false;
            if (menuRecovery == null)
            {
                var canvas = UIFactory.Canvas("BW_CoopMenuRecovery", 190);
                canvas.transform.SetParent(transform, false);
                menuRecovery = canvas.gameObject;
                var background = UIFactory.Panel("Background", canvas.transform, UIKit.Panel,
                    Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var message = UIKit.Label(background.transform, PendingMenuToast, 36f, UIKit.Ink, TextAlignmentOptions.Center);
                message.rectTransform.anchorMin = new Vector2(0.12f, 0.51f);
                message.rectTransform.anchorMax = new Vector2(0.88f, 0.63f);
                menuRecoveryDetail = UIKit.Label(background.transform, "",
                    27f, UIKit.Dim, TextAlignmentOptions.Center);
                menuRecoveryDetail.rectTransform.anchorMin = new Vector2(0.12f, 0.44f);
                menuRecoveryDetail.rectTransform.anchorMax = new Vector2(0.88f, 0.51f);
                var retry = UIKit.ActionButton(background.transform, "", RetryFromRecovery, primary: true,
                    width: 280f, height: 64f, goName: "RetryMenuButton");
                menuRecoveryRetryLabel = retry.GetComponentInChildren<TMP_Text>();
                var rect = (RectTransform)retry.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.36f);
                rect.anchoredPosition = Vector2.zero;
                Loc.Changed += RefreshMenuRecoveryText;
            }
            RefreshMenuRecoveryText();
            menuRecovery.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void RefreshMenuRecoveryText()
        {
            if (menuRecoveryDetail != null) menuRecoveryDetail.text = T.Get("net.menu_load_failed");
            if (menuRecoveryRetryLabel != null) menuRecoveryRetryLabel.text = T.Get("net.menu_retry");
        }

        private void RetryFromRecovery()
        {
            if (returningToMenu || menuRecovery == null) return;
            returningToMenu = true;
            menuRecovery.SetActive(false);
            RetryMenuLoad();
        }

        // ------------------------------------------------------------------ Tuỳ chọn dòng lệnh cho kiểm thử 2 tiến trình trên 1 máy
        private void TryStartCliAutomation()
        {
            string[] args = Environment.GetCommandLineArgs();
            bool autoHost = false;
            string autoJoinIp = null;
            bool turnFlashlightOn = false;
            float quitAfter = -1f;
            string coopCmdsPath = null;

            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-bw-autohost") autoHost = true;
                else if (args[i] == "-bw-autojoin" && i + 1 < args.Length) autoJoinIp = args[++i];
                else if (args[i] == "-bw-flashlight-on") turnFlashlightOn = true;
                else if (args[i] == "-bw-quit-after" && i + 1 < args.Length && float.TryParse(args[++i], out float sec)) quitAfter = sec;
                else if (args[i] == "-bw-coop-cmds" && i + 1 < args.Length) coopCmdsPath = args[++i];
            }

            if (!autoHost && string.IsNullOrEmpty(autoJoinIp))
            {
                // Hỗ trợ Multiplayer Play Mode (Virtual Player nằm trong Library/VP/...): đọc file cấu hình tạm nếu đang chạy test tự động
                string normPath = Application.dataPath.Replace('\\', '/');
                if (normPath.Contains("/Library/VP/"))
                {
                    string rolePath = FindMppmRoleFile(normPath);
                    if (!string.IsNullOrEmpty(rolePath) && File.Exists(rolePath))
                    {
                        foreach (var raw in File.ReadAllLines(rolePath))
                        {
                            string line = raw.Trim();
                            if (line == "AUTO_HOST") autoHost = true;
                            else if (line.StartsWith("AUTO_JOIN=")) autoJoinIp = line.Substring("AUTO_JOIN=".Length).Trim();
                            else if (line == "FLASHLIGHT_ON") turnFlashlightOn = true;
                            else if (line.StartsWith("QUIT_AFTER=") && float.TryParse(line.Substring("QUIT_AFTER=".Length).Trim(), out float qs)) quitAfter = qs;
                        }
                    }
                }
            }

            if (!autoHost && string.IsNullOrEmpty(autoJoinIp)) return;
            if (cliAutomationRoutine != null) StopCoroutine(cliAutomationRoutine);
            cliAutomationRoutine = StartCoroutine(CliAutomationCoroutine(autoHost, autoJoinIp, turnFlashlightOn, quitAfter, coopCmdsPath));
        }

        private static string FindMppmRoleFile(string dataPath)
        {
            try
            {
                var dir = new DirectoryInfo(dataPath);
                for (int i = 0; i < 6 && dir != null; i++)
                {
                    string cand = Path.Combine(dir.FullName, "Temp", "Blackwood", "n1", "mppm_role.txt");
                    if (File.Exists(cand)) return cand;
                    dir = dir.Parent;
                }
            }
            catch { }
            return null;
        }

        private IEnumerator CliAutomationCoroutine(bool autoHost, string autoJoinIp, bool turnFlashlightOn, float quitAfter, string coopCmdsPath)
        {
            // Bỏ qua màn cảnh báo/độ sáng cho tiến trình phụ kiểm thử
            GameFlow.BootShown = true;
            BlackwoodSettings.BrightnessCalibrated = true;

            float wait = 0f;
            while (GameFlow.State != FlowState.Menu && wait < 10f)
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.4f);

            if (autoHost) StartHost();
            else if (!string.IsNullOrEmpty(autoJoinIp)) StartClient(autoJoinIp);

            // Chờ vào trận co-op
            float joinWait = 0f;
            while (!IsInCoopGame && joinWait < 45f)
            {
                joinWait += Time.unscaledDeltaTime;
                yield return null;
            }

            if (IsInCoopGame)
            {
                yield return new WaitForSecondsRealtime(0.6f);
                var pc = FindFirstObjectByType<PlayerController>();
                if (pc != null)
                {
                    pc.mouseSensitivity = 0f;
                    pc.UnlockCursor();
                }

                if (turnFlashlightOn)
                {
                    var hb = HotbarInventory.Instance;
                    if (hb != null) hb.SelectSlot(0);
                    yield return null;
                    var fl = FindFirstObjectByType<FlashlightItem>(FindObjectsInactive.Include);
                    if (fl != null) fl.SetLightStateImmediate(true);
                }

                if (!string.IsNullOrEmpty(coopCmdsPath))
                {
                    yield return RunCoopCmdLoop(coopCmdsPath);
                }
            }

            if (quitAfter > 0f)
            {
                yield return new WaitForSecondsRealtime(quitAfter);
                if (nm != null && nm.IsListening) nm.Shutdown();
                yield return new WaitForSecondsRealtime(0.3f);
#if !UNITY_EDITOR
                Application.Quit();
#endif
            }
        }

        private IEnumerator RunCoopCmdLoop(string cmdPath)
        {
            string donePath = cmdPath + ".done";
            int processed = 0;
            while (IsInCoopGame)
            {
                if (File.Exists(cmdPath))
                {
                    string[] lines = File.ReadAllLines(cmdPath);
                    while (processed < lines.Length)
                    {
                        string raw = lines[processed].Trim();
                        processed++;
                        if (string.IsNullOrEmpty(raw) || raw.StartsWith("#")) continue;
                        if (raw == "QUIT")
                        {
                            File.AppendAllText(donePath, $"OK {processed} QUIT\n");
                            if (nm != null && nm.IsListening) nm.Shutdown();
                            yield return new WaitForSecondsRealtime(0.2f);
#if !UNITY_EDITOR
                            Application.Quit();
#endif
                            yield break;
                        }
                        if (raw.StartsWith("WALK "))
                        {
                            var pts = new List<Vector3>();
                            var str = new List<bool>();
                            foreach (var seg in raw.Substring(5).Split(';'))
                            {
                                var p = seg.Trim().Split('|');
                                var c = p[0].Split(',');
                                if (c.Length >= 3)
                                {
                                    pts.Add(new Vector3(
                                        float.Parse(c[0], CultureInfo.InvariantCulture),
                                        float.Parse(c[1], CultureInfo.InvariantCulture),
                                        float.Parse(c[2], CultureInfo.InvariantCulture)));
                                    str.Add(p.Length > 1 && p[1] == "s");
                                }
                            }
                            BlackwoodAutoWalker.Begin(pts.ToArray(), str.ToArray(), 4.8f);
                            var pcWalk = FindFirstObjectByType<PlayerController>();
                            float nextDoorAt = 0f;
                            var doorCooldown = new Dictionary<DoorInteractable, float>();
                            while (BlackwoodAutoWalker.Running)
                            {
                                if (pcWalk != null && Time.unscaledTime >= nextDoorAt)
                                {
                                    nextDoorAt = Time.unscaledTime + 0.35f;
                                    foreach (var d in FindObjectsByType<DoorInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                                    {
                                        if (d == null || d.IsLocked || d.IsOpen) continue;
                                        if (doorCooldown.TryGetValue(d, out float until) && Time.unscaledTime < until) continue;
                                        if (Vector3.Distance(d.transform.position, pcWalk.transform.position) < 2.45f)
                                        {
                                            doorCooldown[d] = Time.unscaledTime + 1.5f;
                                            NetPlayerProxy.TryRequestInteraction(d);
                                            break;
                                        }
                                    }
                                }
                                yield return null;
                            }
                            string walkDetail = string.Join(" ; ", BlackwoodAutoWalker.Log);
                            Debug.Log($"[BW_Cmd] WALK success={BlackwoodAutoWalker.Success} | {walkDetail}");
                            File.AppendAllText(donePath, $"OK {processed} WALK success={BlackwoodAutoWalker.Success} | {walkDetail}\n");
                        }
                        else if (raw.StartsWith("LOOK "))
                        {
                            var c = raw.Substring(5).Split(',');
                            var pcLook = FindFirstObjectByType<PlayerController>();
                            if (pcLook != null && c.Length >= 3)
                            {
                                var targetPos = new Vector3(
                                    float.Parse(c[0], CultureInfo.InvariantCulture),
                                    float.Parse(c[1], CultureInfo.InvariantCulture),
                                    float.Parse(c[2], CultureInfo.InvariantCulture));
                                Vector3 eye = pcLook.playerCamera != null ? pcLook.playerCamera.position : pcLook.transform.position + Vector3.up * 1.6f;
                                Vector3 d = targetPos - eye;
                                float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                                float flat = Mathf.Max(0.01f, new Vector2(d.x, d.z).magnitude);
                                float pitch = -Mathf.Atan2(d.y, flat) * Mathf.Rad2Deg;
                                pcLook.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                                pcLook.SetPitch(Mathf.Clamp(pitch, -75f, 75f));
                            }
                            File.AppendAllText(donePath, $"OK {processed} LOOK\n");
                        }
                        else if (raw.StartsWith("INTERACT "))
                        {
                            string key = raw.Substring(9).Trim();
                            IInteractable target = null;
                            if (key == "Bed") target = FindFirstObjectByType<M0SleepBedInteractable>();
                            else if (key == "Ollie") target = FindFirstObjectByType<M0OllieWisp>();
                            else if (key == "Tank") target = FindFirstObjectByType<M0WaterTankInteractable>();
                            else
                            {
                                foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                                    if (mb is IInteractable it && mb.name == key) { target = it; break; }
                            }
                            if (target != null) NetPlayerProxy.TryRequestInteraction(target);
                            File.AppendAllText(donePath, $"OK {processed} INTERACT {key} found={target != null}\n");
                        }
                        else if (raw == "RESPAWN")
                        {
                            DeathScreenManager.Instance?.OnRespawnButtonClicked();
                            File.AppendAllText(donePath, $"OK {processed} RESPAWN\n");
                        }
                        else if (raw.StartsWith("SCREENSHOT "))
                        {
                            string shot = raw.Substring(11).Trim();
                            string dir = Path.GetDirectoryName(shot);
                            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                            ScreenCapture.CaptureScreenshot(shot);
                            yield return new WaitForSecondsRealtime(0.4f);
                            File.AppendAllText(donePath, $"OK {processed} SCREENSHOT {shot}\n");
                        }
                    }
                }
                yield return new WaitForSecondsRealtime(0.1f);
            }
        }
    }
}
