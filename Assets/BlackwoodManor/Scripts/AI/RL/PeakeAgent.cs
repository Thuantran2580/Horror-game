using System.Collections.Generic;
using Blackwood.Core;
using Unity.AI.Navigation;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;
using UnityEngine.AI;

namespace Blackwood.AI.RL
{
    /// <summary>
    /// Agent học tăng cường (PPO + LSTM) điều khiển phần CHỌN NƠI ĐI của Bà Peake trong BW_RLArena.
    /// Các trạng thái Stunned, Kill, Inspect giữ nguyên luật cũ (LightExposure + HousekeeperConfig).
    /// Heuristic() thực thi FSM cũ để kiểm tay và làm mốc so sánh.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public partial class PeakeAgent : Agent
    {
        [SerializeField] private RLConfig config;
        [SerializeField] private RunnerBot bot;
        [SerializeField] private float headHeight = 1.62f;

        public Vector3 HeadPosition => transform.position + Vector3.up * headHeight;
        public bool IsStunned => stunLeft > 0f;
        public bool LightImmune => exposure != null && exposure.Immune;
        public float LightExposure01 => exposure != null ? exposure.Value : 0f;
        public bool SeesBot => seesBotNow;
        public int LastActionChosen { get; private set; }
        public Vector3 CurrentDestination => navAgent != null && navAgent.hasPath ? navAgent.destination : transform.position;
        public float EpisodeElapsedSeconds => episodeElapsed;
        public int EpisodeCount { get; private set; }
        public int CatchCount { get; private set; }

        private NavMeshAgent navAgent;
        private HousekeeperConfig hkConfig;
        private LightExposure exposure;
        private RLDoor[] arenaDoors;

        private float[] obsBuffer = new float[PeakeObservationEncoder.TotalObservationSize];
        private bool[] maskBuffer = new bool[PeakeObservationEncoder.TotalDiscreteActions];
        private float[] waypointRecency = new float[PeakeObservationEncoder.MaxWaypoints];
        private int[] waypointFloors = new int[PeakeObservationEncoder.MaxWaypoints];

        private int curriculumStage;
        private bool groundFloorOnly;
        private float episodeElapsed;
        private float offNavMeshSeconds;
        private bool spawnFailed;
        private int lastSpawnWarningEpisode = -100;
        private float decisionTimer;
        private float nextDoorCheck;

        private bool seesBotNow;
        private bool hasLastSeen;
        private Vector3 lastSeenPos;
        private float timeSinceLastSeen;

        private bool hasRecentNoise;
        private Vector3 lastNoisePos;
        private float lastNoiseRadius;
        private float timeSinceNoise;
        private bool noiseRewardPending;

        private float stunLeft;
        private float blindAfterLeft;
        private float lightSlow = 1f;
        private bool blindedThisDecision;
        private bool reachedNewNoiseThisDecision;

        private int heuristicWpIdx;
        private readonly RaycastHit[] hitBuf = new RaycastHit[16];
        private readonly Collider[] doorBuf = new Collider[12];

        public void Bind(RLConfig rlConfig, RunnerBot runnerBot)
        {
            config = rlConfig;
            bot = runnerBot;
        }

        public override void Initialize()
        {
            navAgent = GetComponent<NavMeshAgent>();
            navAgent.angularSpeed = 300f;
            navAgent.acceleration = 9f;
            navAgent.stoppingDistance = 0.45f;
            navAgent.autoBraking = true;

            hkConfig = config != null && config.housekeeperConfig != null
                ? config.housekeeperConfig
                : ScriptableObject.CreateInstance<HousekeeperConfig>();

            exposure = new LightExposure(hkConfig.lightFillTime, hkConfig.lightDecayTime, hkConfig.lightImmuneTime);
            arenaDoors = FindObjectsByType<RLDoor>(FindObjectsSortMode.None);

            CacheWaypointFloors();
        }

        protected override void OnEnable()
        {
            if (gameNavigation) { EnableGameNavigation(); return; }
            base.OnEnable();
            GameEvents.NoiseEmitted += OnNoiseEmitted;
        }

        protected override void OnDisable()
        {
            if (gameNavigation) { DisableGameNavigation(); return; }
            GameEvents.NoiseEmitted -= OnNoiseEmitted;
            DisposeEvaluation();
            base.OnDisable();
        }

        public override void OnEpisodeBegin()
        {
            if (gameNavigation) return;
            EpisodeCount++;
            PrepareEvaluationEpisode();
            if (navAgent == null) navAgent = GetComponent<NavMeshAgent>();
            if (hkConfig == null)
            {
                hkConfig = config != null && config.housekeeperConfig != null
                    ? config.housekeeperConfig
                    : ScriptableObject.CreateInstance<HousekeeperConfig>();
            }
            if (exposure == null)
                exposure = new LightExposure(hkConfig.lightFillTime, hkConfig.lightDecayTime, hkConfig.lightImmuneTime);
            else
                exposure.Reset();

            CacheWaypointFloors();

            // Đọc tham số curriculum từ ML-Agents YAML (mặc định giai đoạn 1 = 1 để test đủ 2 tầng khi chạy Heuristic)
            var envParams = Academy.Instance.EnvironmentParameters;
            curriculumStage = Mathf.RoundToInt(envParams.GetWithDefault("curriculum_stage", 1f));
            float botSpeedScale = envParams.GetWithDefault("bot_speed_scale", curriculumStage <= 0 ? 0.65f : (curriculumStage >= 2 ? 1.1f : 1.0f));
            float flashlighterProb = envParams.GetWithDefault("flashlighter_prob", -1f);
            groundFloorOnly = curriculumStage <= 0;

            episodeElapsed = 0f;
            offNavMeshSeconds = 0f;
            decisionTimer = 0f;
            nextDoorCheck = 0f;
            seesBotNow = false;
            hasLastSeen = false;
            timeSinceLastSeen = config != null ? config.lastSeenDecaySeconds : 30f;
            hasRecentNoise = false;
            timeSinceNoise = config != null ? config.noiseDecaySeconds : 15f;
            noiseRewardPending = false;
            stunLeft = 0f;
            blindAfterLeft = 0f;
            lightSlow = 1f;
            blindedThisDecision = false;
            reachedNewNoiseThisDecision = false;
            heuristicWpIdx = 0;

            for (int i = 0; i < waypointRecency.Length; i++) waypointRecency[i] = 0f;
            if (arenaDoors != null)
            {
                for (int i = 0; i < arenaDoors.Length; i++)
                    if (arenaDoors[i] != null) arenaDoors[i].ResetDoor();
            }

            if (NavMesh.CalculateTriangulation().vertices.Length == 0)
            {
                var surf = FindFirstObjectByType<NavMeshSurface>();
                if (surf != null && surf.navMeshData != null) surf.AddData();
            }

            spawnFailed = !TrySpawnOnNavMesh(out var spawnPos);
            if (spawnFailed)
            {
                if (EpisodeCount - lastSpawnWarningEpisode >= 100)
                {
                    lastSpawnWarningEpisode = EpisodeCount;
                    Debug.LogWarning($"PeakeAgent: không tìm được điểm sinh trên NavMesh (tập {EpisodeCount}).");
                }
                // EndEpisode gọi lại OnEpisodeBegin đồng bộ, nên kết thúc ở tick vật lý kế tiếp.
                return;
            }

            navAgent.isStopped = false;
            navAgent.speed = hkConfig.patrolSpeed;
            transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            if (bot != null)
                bot.ResetForEpisode(curriculumStage, botSpeedScale, flashlighterProb, spawnPos, EvaluationPersonality, EvaluationBotSeed);
        }

        private void FixedUpdate()
        {
            if (gameNavigation || evaluationFinished) return;
            float dt = Time.fixedDeltaTime;
            episodeElapsed += dt;

            bool onNavMesh = navAgent != null && navAgent.isOnNavMesh;
            offNavMeshSeconds = onNavMesh ? 0f : offNavMeshSeconds + dt;
            float episodeLimit = config != null ? config.maxEpisodeSeconds : PeakeRewardConfig.Default.maxEpisodeSeconds;
            if (spawnFailed || ShouldEndOffNavMeshEpisode(onNavMesh, offNavMeshSeconds, episodeElapsed, episodeLimit))
            {
                if (evaluation != null)
                {
                    evaluationFinished = true;
                    EvaluationError = $"Peake is off NavMesh (trial {evaluationIndex + 1}).";
                }
                else EndEpisode();
                return;
            }
            if (config == null || !onNavMesh) return;

            // 1. Cập nhật bot người chơi
            if (bot != null) bot.TickBot(dt);

            // 2. Cảm nhận (tầm nhìn + đèn pin + độ mới điểm mốc + tiếng động)
            UpdatePerceptionAndLight(dt);

            // 3. Mở cửa chưa khóa phía trước (cùng logic TryOpenDoorAhead của HousekeeperAI)
            TryOpenDoorAhead(dt);

            // 4. Kiểm tra bắt được bot (Kill theo luật cũ) hoặc kết thúc tập
            bool peakeInForbidden = IsInHaleForbidden(transform.position, 0.25f);
            if (peakeInForbidden)
                RetreatToSafeWaypoint();

            bool caught = !peakeInForbidden && CheckCatchBot();
            var rewardCfg = config.ToRewardConfig();
            float botHaleTime = bot != null ? bot.TimeInHaleSafeZone : 0f;
            var endReason = PeakeReward.CheckEpisodeEnd(in rewardCfg, caught, episodeElapsed, botHaleTime);

            if (endReason != EpisodeEndReason.None)
            {
                if (caught) CatchCount++;
                RecordEvaluationEpisode(endReason);
                if (evaluationFinished) return;
                float finalDelta = PeakeReward.ComputeStepReward(in rewardCfg, caught, blindedThisDecision, reachedNewNoiseThisDecision);
                AddReward(finalDelta);
                blindedThisDecision = false;
                reachedNewNoiseThisDecision = false;
                EndEpisode();
                return;
            }

            // 5. Yêu cầu quyết định rời rạc mỗi 0.5 s game
            decisionTimer += dt;
            float interval = Mathf.Max(0.1f, config.decisionInterval);
            if (decisionTimer >= interval)
            {
                decisionTimer -= interval;
                if (evaluation == null) RequestDecision();
                else DecideEvaluationAction();
            }
        }

        public static bool ShouldEndOffNavMeshEpisode(
            bool onNavMesh, float offNavMeshSeconds, float elapsedSeconds, float episodeLimit)
        {
            return !onNavMesh && (offNavMeshSeconds > 2f || elapsedSeconds >= episodeLimit);
        }

        public override void CollectObservations(VectorSensor sensor)
        {
            EncodeObservations();
            for (int i = 0; i < PeakeObservationEncoder.TotalObservationSize; i++)
                sensor.AddObservation(obsBuffer[i]);
        }

        private void EncodeObservations()
        {
            var input = new PeakeObservationInput
            {
                arenaMin = config != null ? config.arenaBoundsMin : Vector3.zero,
                arenaMax = config != null ? config.arenaBoundsMax : Vector3.one * 100f,
                peakePos = transform.position,
                peakeForward = transform.forward,
                seesBot = seesBotNow,
                botPos = gameNavigation ? observedPlayer : bot != null ? bot.transform.position : transform.position,
                hasLastSeen = hasLastSeen,
                lastSeenPos = lastSeenPos,
                timeSinceLastSeen = timeSinceLastSeen,
                lastSeenDecaySeconds = config != null ? config.lastSeenDecaySeconds : 30f,
                hasRecentNoise = hasRecentNoise,
                lastNoisePos = lastNoisePos,
                lastNoiseRadius = lastNoiseRadius,
                maxNoiseRadius = config != null ? config.maxNoiseRadius : 15f,
                timeSinceNoise = timeSinceNoise,
                noiseDecaySeconds = config != null ? config.noiseDecaySeconds : 15f,
                lightExposure01 = gameNavigation ? gameExposure : LightExposure01,
                lightImmune = gameNavigation ? gameImmune : LightImmune,
                isStunned = gameNavigation ? gameStunned : IsStunned,
                waypointRecency = waypointRecency
            };

            PeakeObservationEncoder.Encode(in input, obsBuffer);
        }

        private void ComputeMask()
        {
            int wpCount = config != null && config.waypoints != null ? config.waypoints.Length : 0;
            PeakeObservationEncoder.ComputeActionMask(
                wpCount,
                waypointFloors,
                groundFloorOnly,
                hasLastSeen,
                hasRecentNoise,
                seesBotNow,
                maskBuffer);
        }

        public override void WriteDiscreteActionMask(IDiscreteActionMask actionMask)
        {
            ComputeMask();
            for (int i = 0; i < PeakeObservationEncoder.TotalDiscreteActions; i++)
            {
                if (!maskBuffer[i])
                    actionMask.SetActionEnabled(0, i, false);
            }
        }

        public override void OnActionReceived(ActionBuffers actions)
        {
            if (spawnFailed || config == null || navAgent == null || !navAgent.isOnNavMesh) return;

            var rewardCfg = config.ToRewardConfig();
            float stepReward = PeakeReward.ComputeStepReward(
                in rewardCfg,
                caughtBot: false,
                blindedThisStep: blindedThisDecision,
                reachedNewNoiseThisStep: reachedNewNoiseThisDecision);
            AddReward(stepReward);
            blindedThisDecision = false;
            reachedNewNoiseThisDecision = false;

            // Khi đang choáng vì đèn pin: giữ nguyên luật cũ (dừng di chuyển)
            if (stunLeft > 0f)
            {
                navAgent.isStopped = true;
                return;
            }

            ApplyArenaAction(actions.DiscreteActions[0]);
        }

        private void ApplyArenaAction(int act)
        {
            LastActionChosen = act;

            float huntSpeed = config.botRunSpeed * hkConfig.huntSpeedMultiplier * lightSlow;
            float suspSpeed = hkConfig.suspiciousSpeed * lightSlow;
            float patrolSpeed = hkConfig.patrolSpeed * lightSlow;

            // Luật cũ Inspect: nếu thấy bot chui vào chỗ trốn thì đi thẳng tới chỗ trốn đó để kiểm tra
            if (bot != null && bot.IsHiding && bot.SeenEnteringHide && bot.ActiveHidingSpotIndex >= 0
                && bot.ActiveHidingSpotIndex < config.hidingSpots.Length)
            {
                navAgent.isStopped = false;
                navAgent.speed = suspSpeed;
                SetSafeDestination(config.hidingSpots[bot.ActiveHidingSpotIndex].outPosition);
                return;
            }

            if (act == PeakeObservationEncoder.ActionChaseBot && seesBotNow && bot != null)
            {
                navAgent.isStopped = false;
                navAgent.speed = huntSpeed;
                SetSafeDestination(bot.transform.position);
            }
            else if (act == PeakeObservationEncoder.ActionGoLastSeen && hasLastSeen)
            {
                navAgent.isStopped = false;
                navAgent.speed = suspSpeed;
                SetSafeDestination(lastSeenPos);
            }
            else if (act == PeakeObservationEncoder.ActionGoNoise && hasRecentNoise)
            {
                navAgent.isStopped = false;
                navAgent.speed = suspSpeed;
                SetSafeDestination(lastNoisePos);
            }
            else if (act >= 0 && config.waypoints != null && act < config.waypoints.Length)
            {
                navAgent.isStopped = false;
                navAgent.speed = patrolSpeed;
                SetSafeDestination(config.waypoints[act].position);
            }
        }

        /// <summary>
        /// Heuristic = FSM cũ (đuổi khi thấy → tìm nơi thấy cuối → kiểm tra tiếng động → tuần tra tuần tự).
        /// Dùng để kiểm tay trong Unity Editor và làm mốc so sánh với PPO.
        /// </summary>
        public override void Heuristic(in ActionBuffers actionsOut)
        {
            var disc = actionsOut.DiscreteActions;
            if (seesBotNow && bot != null && (!IsInHaleForbidden(bot.transform.position, 0.1f) || !IsInHaleForbidden(transform.position, 0.8f)))
            {
                disc[0] = PeakeObservationEncoder.ActionChaseBot;
                return;
            }
            if (hasLastSeen && timeSinceLastSeen < 6f)
            {
                disc[0] = PeakeObservationEncoder.ActionGoLastSeen;
                return;
            }
            if (hasRecentNoise && timeSinceNoise < 8f)
            {
                disc[0] = PeakeObservationEncoder.ActionGoNoise;
                return;
            }

            int wpCount = config != null && config.waypoints != null ? config.waypoints.Length : 0;
            if (wpCount > 0)
            {
                int tries = 0;
                while (tries < wpCount)
                {
                    int candidate = heuristicWpIdx % wpCount;
                    bool ok = !groundFloorOnly || waypointFloors[candidate] == 0;
                    if (ok)
                    {
                        float d = Vector3.Distance(transform.position, config.waypoints[candidate].position);
                        if (d <= config.visitRadius)
                        {
                            heuristicWpIdx = (candidate + 1) % wpCount;
                            tries++;
                            continue;
                        }
                        disc[0] = candidate;
                        return;
                    }
                    heuristicWpIdx = (heuristicWpIdx + 1) % wpCount;
                    tries++;
                }
            }
            disc[0] = 0;
        }

        /// <summary>Kiểm tra tầm nhìn giống HousekeeperAI.CanSeePlayerNow().</summary>
        public bool CanSeeBotNow()
        {
            if (bot == null || bot.IsHiding || hkConfig == null) return false;
            Vector3 eye = HeadPosition;
            Vector3 target = bot.EyePosition;
            Vector3 to = target - eye;
            float dist = to.magnitude;
            float range = bot.IsShiningFlashlight ? hkConfig.sightRangeLit : hkConfig.sightRangeDark;
            if (blindAfterLeft > 0f) range = Mathf.Min(range, 2.5f);
            if (dist > range) return false;

            Vector3 fwd = transform.forward; fwd.y = 0f;
            Vector3 flat = to; flat.y = 0f;
            bool close = flat.magnitude <= 3f && Mathf.Abs(to.y) < 1.6f;
            if (!close && fwd.sqrMagnitude > 0.001f && Vector3.Angle(fwd, flat) > hkConfig.fieldOfView * 0.5f)
                return false;

            return HasLineOfSight(eye, target);
        }

        private void UpdatePerceptionAndLight(float dt)
        {
            if (blindAfterLeft > 0f) blindAfterLeft = Mathf.Max(0f, blindAfterLeft - dt);

            if (stunLeft > 0f)
            {
                stunLeft -= dt;
                navAgent.isStopped = true;
                if (stunLeft <= 0f)
                {
                    blindAfterLeft = hkConfig.lightBlindAfter;
                    navAgent.isStopped = false;
                }
            }

            // Đèn pin từ RunnerBot (Flashlighter) → LightExposure (cùng công thức HousekeeperAI)
            bool beingLit = stunLeft <= 0f && bot != null && bot.IsBeamHittingPeakeFace(HeadPosition, transform.forward);
            float targetSlow = exposure.SpeedFactor(beingLit, hkConfig.lightSlowMultiplier);
            lightSlow = Mathf.MoveTowards(lightSlow, targetSlow, dt * (targetSlow < lightSlow ? 2.5f : 0.9f));
            if (exposure.Tick(dt, beingLit))
            {
                stunLeft = hkConfig.lightStunTime;
                lightSlow = 1f;
                blindedThisDecision = true;
                evaluationBlinds++;
                navAgent.isStopped = true;
                navAgent.ResetPath();
            }

            // Tầm nhìn
            seesBotNow = stunLeft <= 0f && CanSeeBotNow();
            TrackLastSeen(dt, bot != null ? bot.transform.position : default);

            // Tiếng động
            if (hasRecentNoise)
            {
                timeSinceNoise += dt;
                if (noiseRewardPending && Vector3.Distance(transform.position, lastNoisePos) <= config.noiseVisitRadius)
                {
                    noiseRewardPending = false;
                    reachedNewNoiseThisDecision = true;
                }
                if (timeSinceNoise >= config.noiseDecaySeconds)
                {
                    hasRecentNoise = false;
                    noiseRewardPending = false;
                }
            }

            // Cập nhật vector độ mới đã ghé điểm mốc (0..1)
            UpdateWaypointRecency(dt);
        }

        private void TrackLastSeen(float dt, Vector3 target)
        {
            if (seesBotNow)
            {
                hasLastSeen = true;
                lastSeenPos = target;
                timeSinceLastSeen = 0f;
            }
            else if (hasLastSeen && (timeSinceLastSeen += dt) >= config.lastSeenDecaySeconds)
                hasLastSeen = false;
        }

        private void UpdateWaypointRecency(float dt)
        {
            if (config.waypoints != null)
            {
                float decayRate = 1f / Mathf.Max(1f, config.visitDecaySeconds);
                int count = Mathf.Min(config.waypoints.Length, PeakeObservationEncoder.MaxWaypoints);
                for (int i = 0; i < count; i++)
                {
                    if (Vector3.Distance(transform.position, config.waypoints[i].position) <= config.visitRadius)
                        waypointRecency[i] = 1f;
                    else if (waypointRecency[i] > 0f)
                        waypointRecency[i] = Mathf.Max(0f, waypointRecency[i] - decayRate * dt);
                }
            }
        }

        public bool CanCatchBotNow() => CheckCatchBot();

        private bool CheckCatchBot()
        {
            if (bot == null || stunLeft > 0f) return false;
            if (bot.InHaleSafeZone || IsInHaleForbidden(bot.transform.position, 0.05f)) return false;
            if (IsInHaleForbidden(transform.position, 0.25f)) return false;

            float killRange = config != null ? config.killRange : hkConfig.killRange;
            Vector3 dp = bot.transform.position - transform.position;
            float dist = Mathf.Abs(dp.y) < 1.6f ? new Vector2(dp.x, dp.z).magnitude : dp.magnitude;
            if (dist > killRange) return false;

            // Nếu bot đang trốn: chỉ bắt được khi bà thấy bot chui vào (Inspect)
            if (bot.IsHiding)
                return bot.SeenEnteringHide;

            return HasLineOfSight(HeadPosition, bot.EyePosition);
        }

        private void OnNoiseEmitted(Vector3 pos, float radius, NoiseType type)
        {
            if (config == null || stunLeft > 0f) return;
            if (config.IsInsideHaleSafeZone(pos) || IsInHaleForbidden(pos, 0.1f)) return;
            if (groundFloorOnly && pos.y > 14.5f) return;
            if (Vector3.Distance(pos, transform.position) > radius) return;

            // Chỉ tính là tiếng động mới nếu chưa có hoặc lệch > 2.5m so với tiếng động cũ
            bool isNewSpot = !hasRecentNoise || Vector3.Distance(pos, lastNoisePos) > 2.5f;
            hasRecentNoise = true;
            lastNoisePos = pos;
            lastNoiseRadius = radius;
            timeSinceNoise = 0f;
            if (isNewSpot) noiseRewardPending = true;
        }

        private void TryOpenDoorAhead(float dt)
        {
            nextDoorCheck -= dt;
            if (nextDoorCheck > 0f || navAgent.isStopped) return;
            nextDoorCheck = 0.15f;
            Vector3 dir = navAgent.desiredVelocity.sqrMagnitude > 0.04f ? navAgent.desiredVelocity.normalized : transform.forward;
            Vector3 probe = transform.position + Vector3.up * 1.05f + dir * 0.9f;
            int n = Physics.OverlapSphereNonAlloc(probe, 1.1f, doorBuf, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var d = doorBuf[i].GetComponentInParent<RLDoor>();
                if (d != null) d.TryOpen();
            }
        }

        private bool IsInHaleForbidden(Vector3 pos, float extraMargin = 0f)
        {
            if (config != null && config.IsInsideHaleSafeZone(pos)) return true;
            if (hkConfig != null && HousekeeperCourtyardRules.IsInHaleForbiddenZone(
                pos, hkConfig.haleSafeCenter, hkConfig.haleSafeSize, hkConfig.haleDoorPosition, hkConfig.haleDoorBufferRadius, extraMargin))
                return true;
            return false;
        }

        private void RetreatToSafeWaypoint()
        {
            if (config == null || config.waypoints == null || config.waypoints.Length == 0 || !navAgent.isOnNavMesh) return;
            int best = 0;
            float bestDist = float.MaxValue;
            for (int i = 0; i < config.waypoints.Length; i++)
            {
                if (IsInHaleForbidden(config.waypoints[i].position, 0.5f)) continue;
                float d = (config.waypoints[i].position - transform.position).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = i; }
            }
            if (NavMesh.SamplePosition(config.waypoints[best].position, out var hit, 2.5f, NavMesh.AllAreas))
                navAgent.SetDestination(hit.position);
        }

        private void SetSafeDestination(Vector3 target)
        {
            // Bà Peake không được bước vào vùng cấm Nhà Hale + bán kính 3 m quanh cửa Nhà Hale
            if (IsInHaleForbidden(target, 0.1f))
            {
                if (IsInHaleForbidden(transform.position, 0.7f)) { RetreatToSafeWaypoint(); return; }
                if (hkConfig != null)
                {
                    Vector3 away = transform.position - hkConfig.haleDoorPosition;
                    away.y = 0f;
                    if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
                    target = hkConfig.haleDoorPosition + away.normalized * (hkConfig.haleDoorBufferRadius + 0.9f);
                    if (IsInHaleForbidden(target, 0.1f)) { RetreatToSafeWaypoint(); return; }
                }
                else return;
            }
            if (NavMesh.SamplePosition(target, out var hit, 2.5f, NavMesh.AllAreas))
            {
                if (!IsInHaleForbidden(hit.position, 0.1f))
                    navAgent.SetDestination(hit.position);
            }
        }

        private bool HasLineOfSight(Vector3 from, Vector3 to)
        {
            Vector3 dir = to - from;
            float len = dir.magnitude;
            if (len < 0.05f) return true;
            int n = Physics.RaycastNonAlloc(from, dir / len, hitBuf, len, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var tr = hitBuf[i].collider.transform;
                if (tr.IsChildOf(transform) || (bot != null && tr.IsChildOf(bot.transform))) continue;
                return false;
            }
            return true;
        }

        private void CacheWaypointFloors()
        {
            if (config == null || config.waypoints == null) return;
            int count = Mathf.Min(config.waypoints.Length, PeakeObservationEncoder.MaxWaypoints);
            for (int i = 0; i < count; i++)
                waypointFloors[i] = config.waypoints[i].floor;
        }

        private Vector3 PickPeakeSpawnPosition()
        {
            if (config == null || config.waypoints == null || config.waypoints.Length == 0)
                return new Vector3(86.7f, 11.1f, 17.5f);

            int tries = 0;
            while (tries < 20)
            {
                int idx = Random.Range(0, config.waypoints.Length);
                if (!groundFloorOnly || config.waypoints[idx].floor == 0)
                    return config.waypoints[idx].position;
                tries++;
            }
            return config.waypoints[0].position;
        }

        private bool TrySpawnOnNavMesh(out Vector3 spawnPos)
        {
            var initial = PickPeakeSpawnPosition();
            if (TryPlaceOnNavMesh(initial, out spawnPos)) return true;
            if (config == null || config.waypoints == null) return false;

            var alternatives = new List<Vector3>();
            foreach (var waypoint in config.waypoints)
            {
                if ((!groundFloorOnly || waypoint.floor == 0) && waypoint.position != initial
                    && !alternatives.Contains(waypoint.position))
                    alternatives.Add(waypoint.position);
            }

            for (int attempt = 0; attempt < 5 && alternatives.Count > 0; attempt++)
            {
                int index = Random.Range(0, alternatives.Count);
                var position = alternatives[index];
                alternatives.RemoveAt(index);
                if (TryPlaceOnNavMesh(position, out spawnPos)) return true;
            }
            return false;
        }

        private bool TryPlaceOnNavMesh(Vector3 candidate, out Vector3 spawnPos)
        {
            var filter = new NavMeshQueryFilter { agentTypeID = navAgent.agentTypeID, areaMask = navAgent.areaMask };
            spawnPos = default;
            if (!NavMesh.SamplePosition(candidate, out var hit, 2.5f, filter)) return false;

            spawnPos = hit.position;
            if (navAgent.isOnNavMesh)
                return navAgent.Warp(spawnPos);

            navAgent.enabled = false;
            transform.position = spawnPos;
            navAgent.enabled = true;
            return navAgent.isOnNavMesh;
        }
    }
}
