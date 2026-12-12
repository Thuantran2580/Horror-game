using System.Collections;
using System.Collections.Generic;
using Blackwood.Inventory;
using Blackwood.AI.RL;
using Blackwood.UI;
using Blackwood.Story;
using Blackwood.Core;
using Blackwood.DebugTools;
using Blackwood.Interaction;
using Blackwood.Items;
using Blackwood.Net;
using UnityEngine;
using UnityEngine.AI;

namespace Blackwood.AI
{
    /// <summary>
    /// "Chấp Pháp Quản Gia" — AI săn đuổi tầng 2 (PROMPT 5.8). Viết mới, mượn ý tưởng LOS + jumpscare của GhostAI.
    /// Quyết định trạng thái nằm ở <see cref="HousekeeperBrain"/> (test được); class này lo cảm nhận, di chuyển, âm thanh, hình ảnh.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public partial class HousekeeperAI : MonoBehaviour, ISaveParticipant
    {
        public static HousekeeperAI Instance { get; private set; }

        [SerializeField] private HousekeeperConfig config;
        [Tooltip("Điểm tuần tra theo thứ tự (hành lang vòng + ghé phòng)")]
        [SerializeField] private Transform[] waypoints = new Transform[0];
        [Tooltip("Điểm nhìn/đầu (dùng cho LOS và jumpscare)")]
        [SerializeField] private Transform head;
        [SerializeField] private Animator animator;
        [Tooltip("Gốc hình ảnh để nghiêng/run khi choáng")]
        [SerializeField] private Transform visualRoot;

        [Header("Âm thanh")]
        [SerializeField] private AudioSource keysSource;
        [SerializeField] private AudioSource voiceSource;
        [SerializeField] private AudioClip keysLoop;
        [SerializeField] private AudioClip mumbleLoop;
        [SerializeField] private AudioClip lullabyClip;
        [SerializeField] private AudioClip screamClip;
        [SerializeField] private AudioClip whisperRunClip;
        [SerializeField] private AudioSource huntMusic;
        [SerializeField] private AudioClip breathLoop;
        [SerializeField] private AudioSource breathSource;
        [Tooltip("Tiếng rít khi bị đèn pin rọi vào mặt (loop)")]
        [SerializeField] private AudioClip burnHissLoop;
        [Tooltip("Tiếng thét khi bị chói mắt đến choáng")]
        [SerializeField] private AudioClip blindShriekClip;

        public HousekeeperState State => RemoteView ? netPeake.State : brain != null ? brain.State : HousekeeperState.Patrol;
        public bool Weakened => brain != null && brain.Weakened;
        public HousekeeperBrain Brain => brain;

        // ---- Chống lại bằng đèn pin (đọc bởi HUD / hình ảnh / hậu kỳ)
        /// <summary>Thanh chói mắt 0..1.</summary>
        public float LightExposure01 => RemoteView ? netPeake.Exposure : exposure != null ? exposure.Value : 0f;
        /// <summary>Đang nhờn đèn (rọi vô dụng).</summary>
        public bool LightImmune => RemoteView ? netPeake.Immune : exposure != null && exposure.Immune;
        /// <summary>Tia đèn pin đang trúng mặt bà trong tầm làm chói.</summary>
        public bool BeingLit { get => RemoteView ? netPeake.BeingLit : beingLit; private set => beingLit = value; }
        /// <summary>Đang choáng vì chói mắt (khác choáng do flash / lược).</summary>
        public bool BlindedStun => RemoteView ? netPeake.Blinded : brain != null && brain.State == HousekeeperState.Stunned && brain.Stun == StunCause.Light;
        /// <summary>Vị trí nguồn sáng (để giơ tay che mặt đúng hướng).</summary>
        public Vector3 LightSourcePos => (RemoteView ? netPeake.Lamp : CoopLamp)?.BeamPosition
            ?? (beamOrigin != null ? beamOrigin.position : PlayerEyePos);
        /// <summary>Bà đang nhìn thấy người chơi (để quay đầu theo).</summary>
        public bool SeesPlayer => RemoteView ? netPeake.Target != null : perception.seesPlayer;
        public Vector3 PlayerEyePos => (RemoteView ? netPeake.Target : CoopTarget)?.EyePosition
            ?? (playerCam != null ? playerCam.position : transform.position + transform.forward * 2f + Vector3.up * 1.6f);
        /// <summary>Tốc độ phát animation để bước chân khớp tốc độ di chuyển.</summary>
        public float LocomotionPlayback { get; private set; } = 1f;
        public Vector3 Velocity => agent != null ? agent.velocity : Vector3.zero;
        public float CourtyardPatrolTime => courtyardScheduler.CourtyardTime;
        public float IndoorPatrolTime => courtyardScheduler.IndoorTime;
        public float CourtyardPatrolRatio => courtyardScheduler.CourtyardTimeRatio;

        private NavMeshAgent agent;
        private HousekeeperBrain brain;
        private PlayerController player;
        private Transform playerCam;
        private FlashlightItem flashlight;
        private int floor2Mask;
        private int wpIndex;
        private float waitUntil;
        private Vector3 investigatePos;
        private bool hasInvestigate;
        private float nextDetect;
        private Perception perception;
        private bool pendingNoise;
        private Vector3 lastSeenPos;
        private float nextLullaby;
        private bool hesitateSaid;
        private bool killing;
        private Coroutine killCoroutine;
        private bool breathStarted;
        private float lookAroundT;
        private LightExposure exposure;
        private Transform beamOrigin;      // đèn Spot của đèn pin (chỉ đọc hướng, không sửa)
        private float lightSlow = 1f;
        private float blindUntil;
        private AudioSource hissSource;
        private float staggerLeft;
        private static bool lightHintShown;
        private NetPlayerProxy lightHintTarget;
        private readonly RaycastHit[] hitBuf = new RaycastHit[16];
        private float nextDoorCheck;
        private readonly CourtyardPatrolScheduler courtyardScheduler = new CourtyardPatrolScheduler();
        private float haleRetreatUntil;

        private bool suspended;
        private NetPeake netPeake;
        private bool beingLit;
        private PeakeAgent peakePolicy;
        private IPeakeNavigator peakeNavigator;
        private ProjectPeakeDestination projectPolicyDestination;
        private bool ownsPolicyPath;
        private bool investigationStarted;
        private NavMeshPath policyPath;
        public bool UsesPeakePolicy => peakePolicy != null && peakePolicy.enabled && !RemoteView;
        public string PeakePolicyDebug => peakePolicy != null ? peakePolicy.NavigationDebug : "—";
        private bool CoopServer => netPeake != null && netPeake.IsSpawned && netPeake.IsServer;
        private bool RemoteView => netPeake != null && netPeake.IsSpawned && !netPeake.IsServer;
        public NetPlayerProxy CoopTarget { get; private set; }
        public NetPlayerProxy CoopLamp { get; private set; }
        private Vector3 TargetPosition => CoopTarget != null ? CoopTarget.transform.position : player.transform.position;

        public void SetWaypoints(Transform[] w)
        {
            waypoints = w;
            RebuildPatrolScheduler();
        }

        /// <summary>Cấu hình lại vùng NavMesh & lộ trình tuần tra cho bản thử M0 (không ảnh hưởng lượt chơi gốc).</summary>
        public void ConfigurePatrolDomain(int navAreaMask, Transform[] newWaypoints)
        {
            if (RemoteView) return;
            floor2Mask = navAreaMask;
            if (agent != null) agent.areaMask = navAreaMask;
            if (newWaypoints != null && newWaypoints.Length > 0)
            {
                waypoints = newWaypoints;
                RebuildPatrolScheduler();
                wpIndex = courtyardScheduler.PickInitialIndex(CanUseCourtyardPatrol());
                if (agent != null && agent.isOnNavMesh && !suspended) GoToWaypoint(wpIndex);
            }
        }

        /// <summary>Tạm nghỉ (ban ngày ở M0: không săn đuổi và giữ nguyên vị trí ẩn).</summary>
        public void SetSuspended(bool value)
        {
            if (RemoteView) return;
            suspended = value;
            if (value && killCoroutine != null)
            {
                StopCoroutine(killCoroutine);
                killCoroutine = null;
                killing = false;
            }
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh && value)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }
            if (brain != null && value) brain.ResetToPatrol();
        }

        /// <summary>Cảnh nền menu: đứng bất động sau cửa sổ tầng 2 nhìn ra sân.</summary>
        public void PoseAt(Vector3 pos, float yaw)
        {
            if (RemoteView) return;
            if (agent == null) agent = GetComponent<NavMeshAgent>();
            agent.Warp(pos);
            transform.rotation = Quaternion.Euler(0, yaw, 0);
        }

        private void Awake()
        {
            Instance = this;
            agent = GetComponent<NavMeshAgent>();
            netPeake = GetComponent<NetPeake>();
            peakePolicy = GetComponent<PeakeAgent>();
            if (peakePolicy != null) policyPath = new NavMeshPath();
            projectPolicyDestination = TryProjectPolicyDestination;
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void OnEnable()
        {
            GameEvents.NoiseEmitted += OnNoise;
            GameEvents.FlagSet += OnFlag;
            DeathScreenManager.OnPlayerRespawned += OnRespawned;
        }

        private void OnDisable()
        {
            SetPolicyEnabled(false);
            GameEvents.NoiseEmitted -= OnNoise;
            GameEvents.FlagSet -= OnFlag;
            DeathScreenManager.OnPlayerRespawned -= OnRespawned;
        }

        private void Start()
        {
            if (config == null) config = ScriptableObject.CreateInstance<HousekeeperConfig>();
            if (waypoints == null || waypoints.Length == 0)
            {
                // Dự phòng: tự lấy các con của "HK_Waypoints"
                var wr = GameObject.Find("HK_Waypoints");
                if (wr != null) { waypoints = new Transform[wr.transform.childCount]; for (int i = 0; i < waypoints.Length; i++) waypoints[i] = wr.transform.GetChild(i); }
            }
            brain = HousekeeperBrain.FromConfig(config, GetInstanceID());
            brain.Changed += OnStateChanged;
            RebuildExposure();
            player = FindFirstObjectByType<PlayerController>();
            if (player != null) playerCam = player.playerCamera;
            int area = NavMesh.GetAreaFromName("Floor2");
            floor2Mask = area >= 0 ? 1 << area : NavMesh.AllAreas;
            agent.areaMask = floor2Mask;
            agent.speed = config.patrolSpeed;
            agent.angularSpeed = 300f;
            agent.acceleration = 9f;
            agent.stoppingDistance = 0.4f;
            agent.autoBraking = true;
            // Tự xoay người mượt (SmoothTurn) thay vì để agent bẻ góc tức thời
            agent.updateRotation = false;
            if (GameManager.Instance != null && GameManager.Instance.Has(StoryFlag.Relic_Tho)) brain.SetWeakened(true);
            SetupAudio();
            nextLullaby = Time.time + Random.Range(config.lullabyInterval.x, config.lullabyInterval.y);
            RebuildPatrolScheduler();
            GoToWaypoint(courtyardScheduler.PickInitialIndex(CanUseCourtyardPatrol()));
        }

        private void SetupAudio()
        {
            if (Net.ServerBootstrap.IsRequested) return;

            foreach (var s in new[] { keysSource, voiceSource })
            {
                if (s == null) continue;
                s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Logarithmic;
                s.minDistance = config.audioMinDistance; s.maxDistance = config.audioMaxDistance; s.dopplerLevel = 0f;
            }
            if (keysSource != null && keysLoop != null) { keysSource.clip = keysLoop; keysSource.loop = true; keysSource.Play(); }
            if (voiceSource != null && mumbleLoop != null) { voiceSource.clip = mumbleLoop; voiceSource.loop = true; voiceSource.volume = 0.55f; voiceSource.Play(); }
            if (huntMusic != null) { huntMusic.loop = true; huntMusic.volume = 0f; huntMusic.spatialBlend = 0f; if (huntMusic.clip != null) huntMusic.Play(); }
            if (breathSource != null && breathLoop != null)
            {
                breathSource.clip = breathLoop; breathSource.loop = true; breathSource.spatialBlend = 1f;
                breathSource.rolloffMode = AudioRolloffMode.Logarithmic; breathSource.minDistance = 1.2f; breathSource.maxDistance = 14f; breathSource.Play();
            }
            if (burnHissLoop != null && voiceSource != null)
            {
                foreach (var a in voiceSource.GetComponents<AudioSource>()) if (a != voiceSource) { hissSource = a; break; }
                if (hissSource == null) hissSource = voiceSource.gameObject.AddComponent<AudioSource>();
                hissSource.clip = burnHissLoop; hissSource.loop = true; hissSource.playOnAwake = false; hissSource.volume = 0f;
                hissSource.spatialBlend = 1f; hissSource.rolloffMode = AudioRolloffMode.Logarithmic;
                hissSource.minDistance = 1.5f; hissSource.maxDistance = 18f; hissSource.dopplerLevel = 0f;
            }
        }

        // =====================================================================
        private void Update()
        {
            if (RemoteView || M0SliceController.IsNetworkReplica)
            {
                SetPolicyEnabled(false);
                return;
            }
            if (brain == null || (!CoopServer && player == null) || !agent.isOnNavMesh) return;
            SetPolicyEnabled(BlackwoodSettings.PeakeMachineLearning && GameFlow.IsPlaying && !suspended && CheatSettings.AIEnabled);
            if (!CheatSettings.AIEnabled || !GameFlow.IsPlaying || suspended)
            {
                agent.isStopped = true; UpdateAnim();
                if (huntMusic != null) huntMusic.volume = 0f;
                if (hissSource != null) hissSource.volume = 0f;
                BeingLit = false;
                return;
            }
            if (killing) return;

            if (Time.time >= nextDetect)
            {
                nextDetect = Time.time + config.detectInterval;
                Sense();
            }
            var p = perception;
            p.heardNoise = pendingNoise;
            p.arrivedAtTarget = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.25f;
            pendingNoise = false;
            if (IsInHaleForbidden(transform.position, 0.35f)
                || (brain.State == HousekeeperState.Hunt && (CoopTarget != null || !CoopServer) && IsInHaleForbidden(TargetPosition, 0.1f) && IsInHaleForbidden(transform.position, 0.85f)))
            {
                RetreatFromHaleBoundary();
                p = perception;
                p.seesPlayer = false;
                p.heardNoise = false;
            }
            UpdateLightExposure();
            TickDirector(p);
            brain.Tick(Time.deltaTime, p);
            if (p.seesPlayer && (CoopTarget != null || !CoopServer) && !IsInHaleForbidden(TargetPosition, 0.1f)) lastSeenPos = TargetPosition;
            peakeNavigator?.Observe(Time.deltaTime, p.seesPlayer && (CoopTarget != null || !CoopServer),
                p.seesPlayer && (CoopTarget != null || !CoopServer) ? TargetPosition : default,
                LightExposure01, LightImmune, brain.State == HousekeeperState.Stunned);
            Act();
            TryOpenDoorAhead();
            SmoothTurn();
            UpdateAudio();
            UpdateAnim();
        }

        private void TryOpenDoorAhead()
        {
            if (agent == null || !agent.isOnNavMesh || agent.isStopped || !agent.hasPath || Time.time < nextDoorCheck) return;
            nextDoorCheck = Time.time + 0.12f;

            // Dò đến góc kế tiếp của đường đi. Tường hoặc vật cản gần hơn che cửa phía sau.
            Vector3 segment = agent.steeringTarget - transform.position;
            float distance = Mathf.Min(segment.magnitude, 1.8f);
            if (distance <= agent.stoppingDistance) return;

            Vector3 origin = transform.position + Vector3.up * 1.05f;
            if (Physics.Raycast(origin, segment.normalized, out var hit, distance, ~0, QueryTriggerInteraction.Ignore))
                hit.collider.GetComponentInParent<DoorInteractable>()?.OpenByAI(transform.position);
        }

        private void Sense()
        {
            if (CoopServer)
            {
                SenseNetworkPlayers();
                return;
            }
            var hide = HidingSpot.Current;
            bool playerInHale = player != null && IsInHaleForbidden(player.transform.position, 0.1f);
            bool blockSightForRetreat = playerInHale && (Time.time < haleRetreatUntil || IsInHaleForbidden(transform.position, 0.85f));
            perception.playerHidden = hide != null;
            perception.sawPlayerHide = hide != null && hide.SeenEntering;
            perception.seesPlayer = hide == null && !blockSightForRetreat && CanSeePlayerNow();
            perception.flashlightOnFace = hide == null && !blockSightForRetreat && FlashlightOnFace();
            perception.playerReachable = !playerInHale && IsReachable(hide != null ? hide.OutPoint.position : player.transform.position);
            var dp = player.transform.position - transform.position;
            perception.distanceToPlayer = Mathf.Abs(dp.y) < 1.6f ? new Vector2(dp.x, dp.z).magnitude : dp.magnitude;
            if (perception.flashlightOnFace && !playerInHale) SetInvestigate(player.transform.position);
        }

        private void SenseNetworkPlayers()
        {
            // Giữ mục tiêu cũ trong thời gian mất dấu nếu chưa có người nào khác trong tầm nhìn.
            NetPlayerProxy nearestVisible = null;
            float best = float.PositiveInfinity, bestNoise = 0f;
            var bestReason = HorrorDirector.TargetReason.Nearest;
            var settings = DirectorConfig;
            foreach (var proxy in NetPlayerProxy.ActiveProxies)
            {
                if (!CanHunt(proxy)) continue;
                float distance = (proxy.transform.position - transform.position).sqrMagnitude;
                float noise = settings != null ? proxy.RecentNoise : 0f;
                var reason = settings != null
                    ? HorrorDirector.Reason(PartnerDistance(proxy), settings.isolationDistance, noise)
                    : HorrorDirector.TargetReason.Nearest;
                if (HorrorDirector.Prefer(reason, noise, distance, bestReason, bestNoise, best) &&
                    CanSeeEye(proxy.EyePosition, proxy.IsFlashlightLit))
                {
                    best = distance;
                    bestReason = reason;
                    bestNoise = noise;
                    nearestVisible = proxy;
                }
            }
            if (nearestVisible != null) targetReason = bestReason;
            CoopTarget = nearestVisible != null ? nearestVisible : CanHunt(CoopTarget) ? CoopTarget : null;
            perception = new Perception { distanceToPlayer = float.PositiveInfinity, seesPlayer = nearestVisible != null };
            if (CoopTarget != null)
            {
                perception.playerReachable = true;
                var delta = TargetPosition - transform.position;
                if (Mathf.Abs(delta.y) < 1.6f) delta.y = 0f;
                perception.distanceToPlayer = delta.magnitude;
            }

            foreach (var proxy in NetPlayerProxy.ActiveProxies)
            {
                if (proxy.IsDown || proxy.IsHidingFromPeake || !proxy.IsFlashlightLit || head == null) continue;
                Vector3 to = head.position - proxy.BeamPosition;
                if (to.sqrMagnitude > config.flashlightFaceRange * config.flashlightFaceRange ||
                    Vector3.Angle(proxy.BeamDirection, to) > config.flashlightConeHalfAngle ||
                    !HasLineOfSight(head.position, proxy.BeamPosition)) continue;
                perception.flashlightOnFace = true;
                SetInvestigate(proxy.transform.position);
                break;
            }
        }

        private bool CanHunt(NetPlayerProxy proxy) => proxy != null && proxy.IsSpawned && !proxy.IsDown &&
            !proxy.IsHidingFromPeake && !IsInHaleForbidden(proxy.transform.position, 0.1f) && IsReachable(proxy.transform.position);

        private void SetPolicyEnabled(bool value)
        {
            if (peakePolicy == null || peakePolicy.enabled == value) return;
            peakePolicy.enabled = value;
            peakeNavigator = value ? peakePolicy : null;
            if (!value && !RemoteView && !M0SliceController.IsNetworkReplica)
                RestoreFsmDestination();
        }

        private bool IsPolicyPositionAllowed(Vector3 position) =>
            !IsInHaleForbidden(position, 0.35f) &&
            (!HousekeeperCourtyardRules.IsInCourtyard(position) || CanUseCourtyardPatrol());

        private bool TryProjectPolicyDestination(Vector3 position, out Vector3 target)
        {
            target = default;
            if (!IsPolicyPositionAllowed(position)) return false;

            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask & floor2Mask };
            if (!NavMesh.SamplePosition(position, out var hit, 2.5f, filter) ||
                (brain.State == HousekeeperState.Patrol && (hit.position - transform.position).sqrMagnitude < 2.25f) ||
                !TryCalculatePolicyPath(hit.position))
                return false;

            target = hit.position;
            return true;
        }

        private bool TryCalculatePolicyPath(Vector3 target)
        {
            if (!IsPolicyPositionAllowed(target) || !agent.CalculatePath(target, policyPath) ||
                policyPath.status != NavMeshPathStatus.PathComplete)
                return false;

            foreach (var point in policyPath.corners)
                if (IsInHaleForbidden(point, 0.35f)) return false;
            return true;
        }

        private bool ApplyPolicyDestination()
        {
            if (peakeNavigator == null || Time.time < haleRetreatUntil ||
                !peakeNavigator.TryChooseDestination(brain.State, projectPolicyDestination, out var target))
                return false;

            if (ownsPolicyPath && (agent.destination - target).sqrMagnitude < 0.0001f &&
                !agent.isPathStale && agent.pathStatus == NavMeshPathStatus.PathComplete &&
                (agent.hasPath || (agent.nextPosition - target).sqrMagnitude <= agent.stoppingDistance * agent.stoppingDistance))
                return true;

            // Giao đúng đường vừa kiểm tra tới đích đã chiếu.
            if (!TryCalculatePolicyPath(target)) return false;
            if (!agent.SetPath(policyPath))
            {
                RestoreFsmDestination(pathDiscarded: true);
                return false;
            }
            ownsPolicyPath = true;
            return true;
        }

        private bool ReleasePolicyPath()
        {
            if (!ownsPolicyPath) return false;
            ownsPolicyPath = false;
            if (agent.isOnNavMesh) agent.ResetPath();
            return true;
        }

        private void RestoreFsmDestination(bool pathDiscarded = false)
        {
            if (!ReleasePolicyPath() && !pathDiscarded) return;
            if (brain.State == HousekeeperState.Patrol)
            {
                waitUntil = -1f;
                GoToNearestSafeWaypoint();
            }
            else if (brain.State == HousekeeperState.Suspicious && investigationStarted)
                hasInvestigate = true;
        }

        private void Act()
        {
            switch (brain.State)
            {
                case HousekeeperState.Patrol:
                    agent.isStopped = false; agent.speed = config.patrolSpeed * PatrolSpeedFactor;
                    bool onCourtyardWp = IsCourtyardWaypoint(wpIndex);
                    courtyardScheduler.RecordTime(HousekeeperCourtyardRules.IsInCourtyard(transform.position), Time.deltaTime);
                    if (ApplyPolicyDestination()) break;
                    RestoreFsmDestination();
                    if (onCourtyardWp && !CanUseCourtyardPatrol())
                    {
                        waitUntil = -1f;
                        GoToWaypoint(courtyardScheduler.PickInitialIndex(false));
                        break;
                    }
                    if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.2f)
                    {
                        if (waitUntil < 0f) waitUntil = Random.Range(config.patrolWait.x, config.patrolWait.y);
                        else if ((waitUntil = Mathf.Max(0f, waitUntil - Time.deltaTime / Mathf.Max(0.05f, PatrolRestFactor))) <= 0f)
                        {
                            waitUntil = -1f;
                            int nextWp = courtyardScheduler.NextIndex(wpIndex, CanUseCourtyardPatrol(), config.courtyardPatrolRatio);
                            GoToWaypoint(PreferNearbyWaypoint(nextWp));
                        }
                    }
                    break;

                case HousekeeperState.Suspicious:
                    agent.isStopped = false; agent.speed = config.suspiciousSpeed * lightSlow;
                    bool usingPolicy = ApplyPolicyDestination();
                    if (!usingPolicy) RestoreFsmDestination();
                    if (hasInvestigate)
                    {
                        investigationStarted = true;
                        if (!usingPolicy) { SetDest(investigatePos); lookAroundT = 0f; }
                        hasInvestigate = false;
                    }
                    if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.2f)
                    {
                        lookAroundT += Time.deltaTime;
                        transform.rotation *= Quaternion.Euler(0, Mathf.Sin(lookAroundT * 1.6f) * 90f * Time.deltaTime, 0);
                    }
                    break;

                case HousekeeperState.Hunt:
                    if (CoopServer && CoopTarget == null) break;
                    if (CoopServer && CoopTarget != lightHintTarget && CoopTarget.IsFlashlightLit)
                    {
                        lightHintTarget = CoopTarget;
                        CoopTarget.SuggestLightRepel();
                    }
                    float run = player != null ? player.runSpeed : 6.5f;
                    agent.speed = run * (brain.Weakened ? config.weakenedHuntMultiplier : config.huntSpeedMultiplier) * Difficulty.HuntSpeed * CoopFactors.Speed * lightSlow;
                    if (brain.Hesitating)
                    {
                        agent.isStopped = true;
                        FaceTowards(TargetPosition, 6f);
                        if (!hesitateSaid) { hesitateSaid = true; Say(whisperRunClip, "sub.hk_run"); }
                    }
                    else
                    {
                        agent.isStopped = false;
                        if (!ApplyPolicyDestination())
                        {
                            RestoreFsmDestination();
                            SetDest(TargetPosition);
                        }
                    }
                    break;

                case HousekeeperState.Inspect:
                    peakeNavigator?.TryChooseDestination(brain.State, projectPolicyDestination, out _);
                    var spot = HidingSpot.Current;
                    agent.isStopped = false; agent.speed = config.suspiciousSpeed;
                    if (spot != null)
                    {
                        SetDest(spot.OutPoint.position);
                        bool arrived = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f;
                        if (arrived)
                        {
                            FaceTowards(spot.transform.position, 4f);
                            if (!breathStarted && BreathHold.Instance != null)
                            {
                                breathStarted = true;
                                BreathHold.Instance.Begin(config.breathHoldDuration, () => brain.OnBreathFailed());
                            }
                        }
                    }
                    break;

                case HousekeeperState.Stunned:
                    peakeNavigator?.TryChooseDestination(brain.State, projectPolicyDestination, out _);
                    agent.isStopped = true;
                    if (brain.Stun == StunCause.Light)
                    {
                        // Chói mắt: loạng choạng lùi lại nửa giây đầu rồi đứng ôm mặt (tư thế do HousekeeperCreep/BodyIK lo)
                        if (staggerLeft > 0f && agent.isOnNavMesh)
                        {
                            staggerLeft -= Time.deltaTime;
                            agent.Move(-transform.forward * (1.5f * Mathf.Clamp01(staggerLeft / 0.6f)) * Time.deltaTime);
                        }
                    }
                    else if (visualRoot != null)
                        visualRoot.localRotation = Quaternion.Euler(18f + Mathf.Sin(Time.time * 31f) * 3f, Mathf.Sin(Time.time * 23f) * 4f, 0);
                    break;

                case HousekeeperState.Kill:
                    peakeNavigator?.TryChooseDestination(brain.State, projectPolicyDestination, out _);
                    if (CoopServer)
                    {
                        if (CanHunt(CoopTarget) && CanSeeEye(CoopTarget.EyePosition, CoopTarget.IsFlashlightLit))
                        {
                            var delta = TargetPosition - transform.position;
                            if (Mathf.Abs(delta.y) < 1.6f) delta.y = 0f;
                            if (delta.sqrMagnitude <= config.killRange * config.killRange) CoopTarget.TryCatch();
                        }
                        CoopTarget = null;
                        perception = default;
                        nextDetect = 0f;
                        brain.ResetToPatrol();
                        break;
                    }
                    if (!killing && !suspended
                        && (M0SliceController.Instance == null || !M0SliceController.Instance.IsCampaignEnded)
                        && (Narrative.EndingDirector.Instance == null || !Narrative.EndingDirector.Instance.Running))
                        killCoroutine = StartCoroutine(KillRoutine());
                    break;
            }
        }

        private void OnStateChanged(HousekeeperState from, HousekeeperState to)
        {
            ReleasePolicyPath();
            investigationStarted = false;
            if (from == HousekeeperState.Stunned && visualRoot != null) visualRoot.localRotation = Quaternion.identity;
            if (from == HousekeeperState.Inspect && BreathHold.Instance != null && BreathHold.Instance.Active && to != HousekeeperState.Kill) BreathHold.Instance.End();
            breathStarted = false;
            hesitateSaid = false;
            waitUntil = -1f;
            switch (to)
            {
                case HousekeeperState.Patrol: GoToNearestSafeWaypoint(); break;
                case HousekeeperState.Suspicious:
                    if (!hasInvestigate) SetInvestigate(from == HousekeeperState.Hunt ? lastSeenPos : transform.position);
                    break;
                case HousekeeperState.Stunned:
                    if (brain.Stun == StunCause.Light)
                    {
                        staggerLeft = 0.6f;
                        var shriek = blindShriekClip != null ? blindShriekClip : screamClip;
                        if (!Net.ServerBootstrap.IsRequested && voiceSource != null && shriek != null) voiceSource.PlayOneShot(shriek, 1f);
                    }
                    else if (!Net.ServerBootstrap.IsRequested && voiceSource != null && screamClip != null) voiceSource.PlayOneShot(screamClip, 1f);
                    break;
                case HousekeeperState.Hunt:
                    // Gợi ý (tối đa 2 lần): có thể rọi đèn pin vào mặt bà để tự vệ
                    lightHintTarget = null;
                    if (!CoopServer && player != null && !lightHintShown && FlashlightOn())
                    {
                        lightHintShown = true;
                        ShowLightRepelHint();
                    }
                    break;
            }
            if (from == HousekeeperState.Stunned && wasLightStun) blindUntil = Time.time + config.lightBlindAfter * CoopFactors.Blind;
            wasLightStun = to == HousekeeperState.Stunned && brain.Stun == StunCause.Light;
        }

        internal static void ShowLightRepelHint()
        {
            if (Net.ServerBootstrap.IsRequested) return;
            int count = PlayerPrefs.GetInt("kh_hint_light", 0);
            if (count >= 2) return;
            PlayerPrefs.SetInt("kh_hint_light", count + 1);
            BlackwoodHUD.Toast(T.Get("hint.light_repel"));
        }

        private bool wasLightStun;

        // =====================================================================
        // Chống lại bằng đèn pin: rọi thẳng vào mặt → chậm dần → chói mắt choáng → nhờn đèn một lúc
        private int exposureDifficulty = -1;

        /// <summary>Tạo lại thanh chói theo độ khó hiện tại (đổi độ khó giữa chừng có hiệu lực ngay).</summary>
        private void RebuildExposure()
        {
            exposureDifficulty = Difficulty.Level;
            exposure = new LightExposure(config.lightFillTime * Difficulty.LightFillTime, config.lightDecayTime,
                                         config.lightImmuneTime * Difficulty.LightImmuneTime);
        }

        private void UpdateLightExposure()
        {
            if (exposureDifficulty != Difficulty.Level && !exposure.Immune && exposure.Value <= 0f) RebuildExposure();
            var st = brain.State;
            bool can = st != HousekeeperState.Stunned && st != HousekeeperState.Kill;
            CoopLamp = null;
            if (CoopServer && can)
            {
                foreach (var proxy in NetPlayerProxy.ActiveProxies)
                {
                    if (proxy.IsDown || proxy.IsHidingFromPeake || !proxy.IsFlashlightLit) continue;
                    if (!BeamOnFace(proxy.BeamPosition, proxy.BeamDirection, config.lightStunRange, config.lightStunHalfAngle)) continue;
                    CoopLamp = proxy;
                    if (!exposure.Immune) proxy.DrainBeamBattery(config.lightBatteryDrainPerSecond * Time.deltaTime);
                }
            }
            BeingLit = CoopServer ? CoopLamp != null : can && HidingSpot.Current == null && BeamOnFace(config.lightStunRange, config.lightStunHalfAngle);
            bool burning = BeingLit && !exposure.Immune;
            if (burning && !CoopServer && BatteryPool.Instance != null) BatteryPool.Instance.Drain(CellType.D, config.lightBatteryDrainPerSecond * Time.deltaTime);
            float target = exposure.SpeedFactor(BeingLit, config.lightSlowMultiplier);
            lightSlow = Mathf.MoveTowards(lightSlow, target, Time.deltaTime * (target < lightSlow ? 2.5f : 0.9f));
            if (exposure.Tick(Time.deltaTime, BeingLit))
            {
                brain.OnBlinded(CoopFactors.Blind);
                lightSlow = 1f;
                Blackwood.Horror.HorrorPostFX.Instance?.Flash(0.22f);
                AchievementService.Unlock("first_blind");
            }
            if (hissSource != null)
            {
                float hv = burning ? Mathf.Lerp(0.35f, 1f, exposure.Value) * AudioMix.Sfx : 0f;
                hissSource.volume = Mathf.MoveTowards(hissSource.volume, hv, Time.deltaTime * 3f);
                hissSource.pitch = 0.9f + exposure.Value * 0.35f;
                if (hissSource.volume > 0.01f && !hissSource.isPlaying) hissSource.Play();
                else if (hissSource.volume <= 0.01f && hissSource.isPlaying) hissSource.Stop();
            }
        }

        /// <summary>Tia đèn pin (hướng thật của bóng đèn, không phải hướng camera) có trúng mặt bà không.</summary>
        private bool BeamOnFace(float range, float halfAngle)
        {
            if (!FlashlightOn() || head == null) return false;
            if (beamOrigin == null)
            {
                var l = flashlight.GetComponentInChildren<Light>(true);
                beamOrigin = l != null ? l.transform : playerCam;
            }
            return beamOrigin != null && BeamOnFace(beamOrigin.position, beamOrigin.forward, range, halfAngle);
        }

        private bool BeamOnFace(Vector3 origin, Vector3 direction, float range, float halfAngle)
        {
            if (head == null) return false;
            var face = head.position;
            var to = face - origin;
            float dist = to.magnitude;
            if (dist > range) return false;
            // Ở gần, mặt chiếm góc lớn hơn → nới góc nhắm để không quá khó
            float allow = halfAngle + Mathf.Atan2(0.22f, Mathf.Max(0.3f, dist)) * Mathf.Rad2Deg;
            if (Vector3.Angle(direction, to) > allow) return false;
            // Phải rọi từ phía trước mặt (bà quay lưng thì không chói)
            var flat = -to; flat.y = 0;
            var fwd = transform.forward; fwd.y = 0;
            if (Vector3.Angle(fwd, flat) > 95f) return false;
            return HasLineOfSight(face, origin);
        }

        /// <summary>Xoay người mượt theo hướng di chuyển (thay cho xoay tức thời của NavMeshAgent).</summary>
        private void SmoothTurn()
        {
            if (agent.isStopped) return;
            var v = agent.desiredVelocity; v.y = 0;
            if (v.sqrMagnitude < 0.04f) return;
            bool fast = brain.State == HousekeeperState.Hunt;
            float maxDeg = (fast ? config.turnSpeed.y : config.turnSpeed.x) * Time.deltaTime;
            var want = Quaternion.LookRotation(v);
            // Giảm tốc khi phải quay gắt (người thật không trượt ngang khi đổi hướng)
            float ang = Quaternion.Angle(transform.rotation, want);
            if (ang > 70f) agent.velocity = Vector3.Lerp(agent.velocity, Vector3.zero, Time.deltaTime * 4f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, maxDeg);
        }

        // =====================================================================
        // Cảm nhận
        /// <summary>Bà có nhìn thấy Vy lúc này không (FOV, tầm nhìn theo đèn pin, LOS).</summary>
        public bool CanSeePlayerNow()
        {
            return player != null && playerCam != null && CanSeeEye(playerCam.position, FlashlightOn());
        }

        private bool CanSeeEye(Vector3 position, bool lit)
        {
            if (config == null || head == null) return false;
            var eye = head.position;
            var to = position - eye;
            float dist = to.magnitude;
            float range = (lit ? config.sightRangeLit : config.sightRangeDark) * Difficulty.SightRange * CoopFactors.Sight;
            if (Time.time < blindUntil) range = Mathf.Min(range, 2.5f); // còn lóa mắt sau khi bị rọi choáng
            if (dist > range) return false;
            var fwd = transform.forward; fwd.y = 0;
            var flat = to; flat.y = 0;
            // Cận kề (≤ 3 m, cùng tầng): cảm nhận được dù không nằm trong góc nhìn
            bool close = flat.magnitude <= 3f && Mathf.Abs(to.y) < 1.6f;
            if (!close && Vector3.Angle(fwd, flat) > config.fieldOfView * 0.5f) return false;
            return HasLineOfSight(eye, position);
        }

        private bool FlashlightOn()
        {
            if (flashlight == null && player != null) flashlight = player.GetComponentInChildren<FlashlightItem>(true);
            return flashlight != null && flashlight.IsOn && flashlight.IsEquipped;
        }

        private bool FlashlightOnFace()
        {
            if (!FlashlightOn() || head == null) return false;
            var to = head.position - playerCam.position;
            if (to.magnitude > config.flashlightFaceRange) return false;
            if (Vector3.Angle(playerCam.forward, to) > config.flashlightConeHalfAngle) return false;
            return HasLineOfSight(head.position, playerCam.position);
        }

        private bool HasLineOfSight(Vector3 from, Vector3 to)
        {
            var dir = to - from;
            int n = Physics.RaycastNonAlloc(from, dir.normalized, hitBuf, dir.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var t = hitBuf[i].collider.transform;
                if (t.IsChildOf(transform) || (player != null && t.IsChildOf(player.transform))) continue;
                return false;
            }
            return true;
        }

        private bool IsReachable(Vector3 pos)
        {
            if (!NavMesh.SamplePosition(pos, out var hit, 1.2f, floor2Mask)) return false;
            return Mathf.Abs(hit.position.y - pos.y) < 1.4f;
        }

        private void OnNoise(Vector3 pos, float radius, NoiseType type)
        {
            if (brain == null || killing) return;
            if (IsInHaleForbidden(pos, 0.25f)) return;
            if (Vector3.Distance(pos, transform.position) > radius * CoopFactors.Hearing) return;
            if (!IsReachable(pos) && type != NoiseType.Altar) return;
            pendingNoise = true;
            if (brain.State != HousekeeperState.Stunned) peakeNavigator?.Hear(pos, radius);
            SetInvestigate(pos);
        }

        private void OnFlag(StoryFlag f)
        {
            if (f == StoryFlag.Relic_Tho && brain != null) brain.OnCombTaken();
        }

        /// <summary>Gọi từ máy ảnh flash (Phase 3) khi chụp trúng mặt bà.</summary>
        public void OnFlashed() => brain?.OnFlashed();

        private void SetInvestigate(Vector3 p)
        {
            if (IsInHaleForbidden(p, 0.25f)) return;
            if (NavMesh.SamplePosition(p, out var h, 3f, floor2Mask) && !IsInHaleForbidden(h.position, 0.2f))
            {
                investigatePos = h.position;
                hasInvestigate = true;
            }
        }

        // =====================================================================
        // Tuần ngoài sân & vùng cấm Nhà Hale
        private void RebuildPatrolScheduler()
        {
            if (waypoints == null || waypoints.Length == 0) { courtyardScheduler.Configure(null); return; }
            var names = new string[waypoints.Length];
            for (int i = 0; i < waypoints.Length; i++) names[i] = waypoints[i] != null ? waypoints[i].name : "";
            courtyardScheduler.Configure(names);
        }

        private bool CanUseCourtyardPatrol()
        {
            if (config == null || !config.enableCourtyardPatrol || courtyardScheduler.CourtyardCount == 0) return false;
            if (GameFlow.VerticalSliceM0 && Blackwood.Story.M0SliceController.Instance != null && Blackwood.Story.M0SliceController.Instance.Loop != null)
                return Blackwood.Story.M0SliceController.Instance.Loop.IsNight;
            return true;
        }

        private bool IsCourtyardWaypoint(int i) =>
            waypoints != null && i >= 0 && i < waypoints.Length && waypoints[i] != null
            && HousekeeperCourtyardRules.IsCourtyardWaypointName(waypoints[i].name);

        private bool IsInHaleForbidden(Vector3 pos, float extraMargin = 0f) =>
            config != null && HousekeeperCourtyardRules.IsInHaleForbiddenZone(
                pos, config.haleSafeCenter, config.haleSafeSize, config.haleDoorPosition, config.haleDoorBufferRadius, extraMargin);

        private void RetreatFromHaleBoundary()
        {
            haleRetreatUntil = Time.time + 4.5f;
            hasInvestigate = false;
            pendingNoise = false;
            waitUntil = -1f;
            if (brain != null && brain.State != HousekeeperState.Patrol)
                brain.ResetToPatrol();
            GoToNearestSafeWaypoint();
        }

        // =====================================================================
        // Di chuyển
        private void GoToWaypoint(int i)
        {
            if (waypoints == null || waypoints.Length == 0) return;
            wpIndex = (i % waypoints.Length + waypoints.Length) % waypoints.Length;
            SetDest(waypoints[wpIndex].position);
        }

        private void GoToNearestWaypoint()
        {
            if (waypoints == null || waypoints.Length == 0) return;
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < waypoints.Length; i++)
            {
                float d = (waypoints[i].position - transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = i; }
            }
            GoToWaypoint(best);
        }

        private void GoToNearestSafeWaypoint()
        {
            if (waypoints == null || waypoints.Length == 0) return;
            int best = -1; float bd = float.MaxValue;
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] == null || IsInHaleForbidden(waypoints[i].position, 0.5f)) continue;
                if (!CanUseCourtyardPatrol() && IsCourtyardWaypoint(i)) continue;
                float d = (waypoints[i].position - transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = i; }
            }
            GoToWaypoint(best >= 0 ? best : courtyardScheduler.PickInitialIndex(false));
        }

        private void SetDest(Vector3 p)
        {
            if (!agent.isOnNavMesh) return;
            if (IsInHaleForbidden(p, 0.2f))
            {
                if (IsInHaleForbidden(transform.position, 0.75f)) { RetreatFromHaleBoundary(); return; }
                Vector3 away = transform.position - config.haleDoorPosition;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
                p = config.haleDoorPosition + away.normalized * (config.haleDoorBufferRadius + 0.9f);
                if (IsInHaleForbidden(p, 0.1f)) { RetreatFromHaleBoundary(); return; }
            }
            if (NavMesh.SamplePosition(p, out var h, 2.5f, floor2Mask) && !IsInHaleForbidden(h.position, 0.1f) &&
                agent.SetDestination(h.position))
                ownsPolicyPath = false;
        }

        private void FaceTowards(Vector3 target, float speed)
        {
            var d = target - transform.position; d.y = 0;
            if (d.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), speed * Time.deltaTime);
        }

        // =====================================================================
        // Giết → jumpscare → màn hình chết (DeathScreenManager có sẵn)
        private bool ShouldAbortKill()
        {
            if (!suspended && GameFlow.IsPlaying
                && (M0SliceController.Instance == null || !M0SliceController.Instance.IsCampaignEnded)
                && (Narrative.EndingDirector.Instance == null || !Narrative.EndingDirector.Instance.Running))
                return false;
            killing = false;
            killCoroutine = null;
            if (player != null && GameFlow.IsPlaying) player.SetControlEnabled(true);
            return true;
        }

        private IEnumerator KillRoutine()
        {
            if (ShouldAbortKill()) yield break;
            killing = true;
            agent.isStopped = true;
            var spot = HidingSpot.Current;
            if (spot != null) spot.Exit();
            player.SetControlEnabled(false);
            var cam = playerCam;
            var start = cam.rotation;
            float t = 0f;
            if (!Net.ServerBootstrap.IsRequested && voiceSource != null && screamClip != null) voiceSource.PlayOneShot(screamClip, 1f);
            while (t < 0.3f)
            {
                if (ShouldAbortKill()) yield break;
                t += Time.deltaTime;
                var look = Quaternion.LookRotation((head.position - cam.position).normalized);
                cam.rotation = Quaternion.Slerp(start, look, t / 0.3f);
                FaceTowards(player.transform.position, 14f);
                yield return null;
            }
            if (ShouldAbortKill()) yield break;
            // Mặt bà áp sát ống kính rồi giữ nguyên trong suốt màn jumpscare
            var camStart = cam.position;
            var closePos = head.position + transform.forward * 0.32f + Vector3.up * 0.02f;
            GameEvents.RaisePlayerCaught();
            t = 0f;
            while (t < 0.18f)
            {
                if (ShouldAbortKill()) yield break;
                t += Time.deltaTime;
                cam.position = Vector3.Lerp(camStart, closePos, t / 0.18f);
                cam.rotation = Quaternion.LookRotation((head.position - cam.position).normalized);
                yield return null;
            }
            yield return new WaitForSeconds(0.25f);
            if (ShouldAbortKill()) yield break;
            killCoroutine = null;
            if (DeathScreenManager.Instance != null) DeathScreenManager.Instance.TriggerJumpscareSequence();
        }

        private void OnRespawned()
        {
            if (CoopServer || RemoteView) return;
            killing = false;
            if (brain == null) return;
            // Về tuần tra ở điểm xa chỗ hồi sinh nhất (SpawnPoint do CheckpointManager dời theo checkpoint)
            if (waypoints != null && waypoints.Length > 0 && player != null)
            {
                var sp = GameObject.Find("SpawnPoint");
                var refPos = sp != null ? sp.transform.position : player.transform.position;
                int far = 0; float fd = -1f;
                for (int i = 0; i < waypoints.Length; i++)
                {
                    float d = Vector3.Distance(waypoints[i].position, refPos);
                    if (d > fd) { fd = d; far = i; }
                }
                agent.Warp(waypoints[far].position);
                wpIndex = far;
            }
            brain.ResetToPatrol();
            exposure?.Reset(); lightSlow = 1f; blindUntil = 0f; BeingLit = false;
            if (GameManager.Instance != null) GameManager.Instance.Sanity = Mathf.Max(GameManager.Instance.Sanity, 50f);
        }

        // =====================================================================
        private void UpdateAudio()
        {
            if (Net.ServerBootstrap.IsRequested) return;

            if (keysSource != null) keysSource.volume = Mathf.Lerp(keysSource.volume, (agent.velocity.magnitude > 0.2f ? 1f : 0.25f) * AudioMix.Sfx, 4f * Time.deltaTime);
            if (voiceSource != null) voiceSource.volume = 0.55f * AudioMix.Voice;
            if (breathSource != null) breathSource.volume = (brain.State == HousekeeperState.Hunt ? 1f : 0.7f) * AudioMix.Sfx;
            if (huntMusic != null) huntMusic.volume = Mathf.MoveTowards(huntMusic.volume, (brain.State == HousekeeperState.Hunt ? 0.9f : 0f) * AudioMix.Music, Time.deltaTime * (brain.State == HousekeeperState.Hunt ? 2f : 0.5f));
            if (brain.State == HousekeeperState.Patrol && Time.time >= nextLullaby)
            {
                nextLullaby = Time.time + Random.Range(config.lullabyInterval.x, config.lullabyInterval.y);
                if (!Net.ServerBootstrap.IsRequested && lullabyClip != null && voiceSource != null) voiceSource.PlayOneShot(lullabyClip, 0.8f);
                if (player != null && Vector3.Distance(player.transform.position, transform.position) < 14f)
                    BlackwoodHUD.Subtitle(T.Get("sub.hk_lullaby"), 5f);
            }
        }

        private void UpdateAnim()
        {
            if (animator == null) return;
            // Khớp bước chân với tốc độ thật: dưới tốc độ clip đi → phát chậm clip đi (không trộn với đứng yên gây trượt chân);
            // trên tốc độ clip chạy → phát nhanh clip chạy.
            float v = agent.velocity.magnitude;
            float param = v, play = 1f;
            float walkV = Mathf.Max(0.3f, config.walkClipSpeed), runV = Mathf.Max(walkV + 0.5f, config.runClipSpeed);
            if (v > 0.35f && v < walkV) { param = walkV; play = Mathf.Clamp(v / walkV, 0.55f, 1f); }
            else if (v > runV) { param = runV; play = Mathf.Clamp(v / runV, 1f, 1.4f); }
            animator.SetFloat("Speed", param, 0.16f, Time.deltaTime);
            LocomotionPlayback = Mathf.Lerp(LocomotionPlayback, play, Time.deltaTime * 6f);
        }

        private void Say(AudioClip clip, string subtitleKey)
        {
            if (!Net.ServerBootstrap.IsRequested && clip != null && voiceSource != null) voiceSource.PlayOneShot(clip, 1f);
            if (!string.IsNullOrEmpty(subtitleKey)) BlackwoodHUD.Subtitle(T.Get(subtitleKey), 2.2f);
        }

        // Lưu: chỉ cần cờ chế độ yếu (suy ra từ Relic_Tho)
        public void Capture(SaveData data) { }
        public void Restore(SaveData data)
        {
            if (brain != null && GameManager.Instance != null) brain.SetWeakened(GameManager.Instance.Has(StoryFlag.Relic_Tho));
        }

        private void OnDrawGizmosSelected()
        {
            if (config == null) return;
            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.5f);
            var eye = head != null ? head.position : transform.position + Vector3.up * 1.6f;
            var l = Quaternion.Euler(0, -config.fieldOfView / 2f, 0) * transform.forward;
            var r = Quaternion.Euler(0, config.fieldOfView / 2f, 0) * transform.forward;
            Gizmos.DrawRay(eye, l * config.sightRangeDark); Gizmos.DrawRay(eye, r * config.sightRangeDark);
            Gizmos.color = new Color(1f, 1f, 0.2f, 0.4f);
            if (waypoints != null) for (int i = 0; i < waypoints.Length; i++) if (waypoints[i] != null) { Gizmos.DrawSphere(waypoints[i].position, 0.2f); if (i > 0 && waypoints[i - 1] != null) Gizmos.DrawLine(waypoints[i - 1].position, waypoints[i].position); }
            if (hasInvestigate) { Gizmos.color = Color.magenta; Gizmos.DrawWireSphere(investigatePos, 0.4f); }
        }
    }
}
