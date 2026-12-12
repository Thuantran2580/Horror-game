using System.Collections.Generic;
using Blackwood.Core;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Blackwood.AI.RL
{
    /// <summary>
    /// Bot người chơi giả lập trong BW_RLArena (NavMeshAgent, tốc độ đi/chạy giống PlayerController).
    /// Mỗi tập chọn ngẫu nhiên tính cách (Explorer / Hider / Sprinter / Flashlighter) và độ liều/tầm nghe,
    /// phát tiếng động qua GameEvents.RaiseNoise giống PlayerNoiseEmitter.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class RunnerBot : MonoBehaviour
    {
        [SerializeField] private RLConfig config;
        [SerializeField] private PeakeAgent peake;
        [SerializeField] private float eyeHeight = 1.55f;

        public RunnerPersonality Personality => policyParams.personality;
        public RunnerIntent CurrentIntent { get; private set; }
        public bool IsHiding { get; private set; }
        public bool SeenEnteringHide { get; private set; }
        public int ActiveHidingSpotIndex { get; private set; } = -1;
        public bool IsShiningFlashlight { get; private set; }
        public bool InHaleSafeZone => config != null && config.IsInsideHaleSafeZone(transform.position);
        public float TimeInHaleSafeZone { get; private set; }
        public Vector3 EyePosition => transform.position + Vector3.up * eyeHeight;
        public Vector3 CurrentDestination => agent != null && agent.hasPath ? agent.destination : transform.position;
        public bool IsRunning => lastDecision.wantsRun && !IsHiding && agent != null && agent.velocity.sqrMagnitude > 0.25f;

        private NavMeshAgent agent;
        private RunnerPolicyParams policyParams;
        private RunnerDecision lastDecision;
        private float speedScale = 1f;
        private bool groundFloorOnly;
        private int currentGoalWp = -1;
        private float hideLeft;
        private float hideCooldownLeft;
        private float nextDecisionTime;
        private float nextNoiseTime;
        private float nextDoorCheckTime;
        private bool loggedSeenEnteringHide;
        private System.Random episodeRandom;
        private float Roll() => episodeRandom == null ? Random.value : (float)episodeRandom.NextDouble();
        private int Pick(int count) => episodeRandom == null ? Random.Range(0, count) : episodeRandom.Next(count);
        private float Sample(Vector2 range) => episodeRandom == null ? Random.Range(range.x, range.y) : Mathf.Lerp(range.x, range.y, Roll());
        private readonly Collider[] doorBuf = new Collider[12];
        private readonly RaycastHit[] rayBuf = new RaycastHit[16];
        private readonly List<int> validWaypoints = new List<int>(40);

        public void Bind(RLConfig rlConfig, PeakeAgent agentRef)
        {
            config = rlConfig;
            peake = agentRef;
        }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.angularSpeed = 420f;
            agent.acceleration = 14f;
            agent.stoppingDistance = 0.5f;
            agent.autoBraking = true;
        }

        /// <summary>Khởi tạo lại bot cho đầu tập mới theo giai đoạn curriculum.</summary>
        public void ResetForEpisode(int curriculumStage, float botSpeedScale, float flashlighterProbOverride, Vector3 peakeSpawnPos,
            RunnerPersonality? personality = null, int? seed = null)
        {
            if (agent == null) agent = GetComponent<NavMeshAgent>();
            if (config == null || config.waypoints == null || config.waypoints.Length == 0) return;

            groundFloorOnly = curriculumStage <= 0;
            speedScale = Mathf.Clamp(botSpeedScale, 0.4f, 1.5f);

            episodeRandom = seed.HasValue ? new System.Random(seed.Value) : null;
            policyParams = new RunnerPolicyParams
            {
                personality = personality ?? RunnerPolicy.SamplePersonality(curriculumStage, Roll(), flashlighterProbOverride),
                boldness = Sample(config.botBoldnessRange),
                hearingRange = Sample(config.botHearingRange),
                flashlightRange = config.botFlashlightRange
            };

            RebuildValidWaypoints();
            IsHiding = false;
            SeenEnteringHide = false;
            loggedSeenEnteringHide = false;
            ActiveHidingSpotIndex = -1;
            IsShiningFlashlight = false;
            TimeInHaleSafeZone = 0f;
            hideLeft = 0f;
            hideCooldownLeft = 0f;
            nextDecisionTime = 0f;
            nextNoiseTime = 0f;
            nextDoorCheckTime = 0f;

            if (NavMesh.CalculateTriangulation().vertices.Length == 0)
            {
                var surf = FindFirstObjectByType<NavMeshSurface>();
                if (surf != null && surf.navMeshData != null) surf.AddData();
            }

            // Spawn tại một điểm mốc hợp lệ cách Bà Peake >= 10 m
            int spawnIdx = PickSpawnWaypointFarFrom(peakeSpawnPos, 10f);
            Vector3 spawnPos = config.waypoints[spawnIdx].position;
            if (NavMesh.SamplePosition(spawnPos, out var hit, 2.5f, NavMesh.AllAreas))
                spawnPos = hit.position;

            agent.enabled = true;
            agent.isStopped = false;
            agent.Warp(spawnPos);
            currentGoalWp = PickNextExploreWaypoint(spawnIdx);
            SetNavDestination(config.waypoints[currentGoalWp].position);
        }

        public void TickBot(float dt)
        {
            if (config == null || agent == null || !agent.isOnNavMesh) return;

            if (InHaleSafeZone) TimeInHaleSafeZone += dt;
            else TimeInHaleSafeZone = 0f;

            if (hideCooldownLeft > 0f) hideCooldownLeft = Mathf.Max(0f, hideCooldownLeft - dt);

            if (IsHiding)
            {
                hideLeft -= dt;
                float peakeDist = peake != null ? Vector3.Distance(transform.position, peake.transform.position) : 99f;
                if (hideLeft <= 0f && peakeDist > 5f)
                {
                    ExitHide();
                }
                else
                {
                    agent.isStopped = true;
                    IsShiningFlashlight = false;
                    return;
                }
            }

            nextDecisionTime -= dt;
            if (nextDecisionTime <= 0f)
            {
                nextDecisionTime = 0.25f;
                RunPolicyStep();
            }

            // Nếu đang rọi đèn: luôn xoay mặt về phía Bà Peake
            if (IsShiningFlashlight && peake != null)
            {
                Vector3 toP = peake.transform.position - transform.position;
                toP.y = 0f;
                if (toP.sqrMagnitude > 0.01f)
                {
                    transform.rotation = Quaternion.RotateTowards(
                        transform.rotation,
                        Quaternion.LookRotation(toP),
                        360f * dt);
                }
            }

            EmitNoiseTick(dt);
            TryOpenDoorAhead(dt);
        }

        private void RunPolicyStep()
        {
            float peakeDist = peake != null ? Vector3.Distance(transform.position, peake.transform.position) : 99f;
            bool seesPeake = peake != null && CanSeePeake(peakeDist);
            bool reachedGoal = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.6f;

            int nearHideIdx = FindNearestHidingSpot(out float nearHideDist);
            int nextWp = PickNextExploreWaypoint(currentGoalWp);
            int farWp = PickFarthestWaypointFromPeake();

            var obs = new RunnerObservation
            {
                distanceToPeake = peakeDist,
                seesPeake = seesPeake,
                peakeStunned = peake != null && peake.IsStunned,
                peakeLightImmune = peake != null && peake.LightImmune,
                isHiding = IsHiding,
                canHideNow = hideCooldownLeft <= 0f,
                hasHidingSpot = nearHideIdx >= 0,
                nearestHidingSpotIndex = nearHideIdx,
                nearestHidingSpotDistance = nearHideDist,
                inHaleSafeZone = InHaleSafeZone,
                hasReachedExploreGoal = reachedGoal,
                currentWaypointIndex = currentGoalWp,
                farthestWaypointIndex = farWp,
                nextExploreWaypointIndex = nextWp
            };

            lastDecision = RunnerPolicy.Decide(in policyParams, in obs);
            CurrentIntent = lastDecision.intent;
            IsShiningFlashlight = lastDecision.shiningFlashlight;

            float moveSpeed = (lastDecision.wantsRun ? config.botRunSpeed : config.botWalkSpeed) * speedScale;
            agent.speed = moveSpeed;

            switch (lastDecision.intent)
            {
                case RunnerIntent.Hide:
                    if (lastDecision.targetHidingSpotIndex >= 0 && lastDecision.targetHidingSpotIndex < config.hidingSpots.Length)
                    {
                        var spot = config.hidingSpots[lastDecision.targetHidingSpotIndex];
                        float distOut = Vector3.Distance(transform.position, spot.outPosition);
                        if (distOut <= 1.35f)
                        {
                            EnterHide(lastDecision.targetHidingSpotIndex);
                        }
                        else
                        {
                            agent.isStopped = false;
                            SetNavDestination(spot.outPosition);
                        }
                    }
                    break;

                case RunnerIntent.SprintToHale:
                    if (InHaleSafeZone)
                    {
                        agent.isStopped = true;
                    }
                    else
                    {
                        agent.isStopped = false;
                        SetNavDestination(config.haleEntryPoint);
                    }
                    break;

                case RunnerIntent.ShineFlashlight:
                    if (lastDecision.wantsRun && lastDecision.targetWaypointIndex >= 0)
                    {
                        agent.isStopped = false;
                        agent.speed = config.botWalkSpeed * speedScale * 0.85f;
                        SetNavDestination(config.waypoints[lastDecision.targetWaypointIndex].position);
                    }
                    else
                    {
                        agent.isStopped = true;
                    }
                    break;

                case RunnerIntent.Flee:
                    agent.isStopped = false;
                    if (lastDecision.targetWaypointIndex >= 0)
                    {
                        currentGoalWp = lastDecision.targetWaypointIndex;
                        SetNavDestination(config.waypoints[currentGoalWp].position);
                    }
                    break;

                case RunnerIntent.Explore:
                default:
                    agent.isStopped = false;
                    if (reachedGoal)
                    {
                        // Giả lập tiếng động khi tương tác đồ vật/manh mối trong phòng
                        if (Roll() < 0.35f)
                            GameEvents.RaiseNoise(transform.position, config.botInteractNoiseRadius, NoiseType.PropFall);
                    }
                    if (lastDecision.targetWaypointIndex >= 0 && lastDecision.targetWaypointIndex != currentGoalWp)
                    {
                        currentGoalWp = lastDecision.targetWaypointIndex;
                        SetNavDestination(config.waypoints[currentGoalWp].position);
                    }
                    else if (!agent.hasPath && currentGoalWp >= 0)
                    {
                        SetNavDestination(config.waypoints[currentGoalWp].position);
                    }
                    break;
            }
        }

        private void EnterHide(int spotIdx)
        {
            RecordHideEntry(spotIdx);
            if (SeenEnteringHide && !loggedSeenEnteringHide)
            {
                loggedSeenEnteringHide = true;
                Debug.Log($"Peake/SeenEnteringHide episode={peake.EpisodeCount}");
            }
            hideLeft = config.botHideDuration;
            IsShiningFlashlight = false;
            agent.isStopped = true;
            agent.ResetPath();
        }

        private void RecordHideEntry(int spotIdx)
        {
            SeenEnteringHide = peake != null && !peake.IsStunned && peake.CanSeeBotNow();
            IsHiding = true;
            ActiveHidingSpotIndex = spotIdx;
        }

        public void ExitHide()
        {
            if (!IsHiding) return;
            IsHiding = false;
            SeenEnteringHide = false;
            ActiveHidingSpotIndex = -1;
            hideCooldownLeft = config.botHideCooldown;
            if (agent != null && agent.isOnNavMesh)
                agent.isStopped = false;
        }

        /// <summary>Kiểm tra tia đèn pin của bot có đang rọi trúng mặt Bà Peake không (cùng logic BeamOnFace của HousekeeperAI).</summary>
        public bool IsBeamHittingPeakeFace(Vector3 peakeFacePos, Vector3 peakeForward)
        {
            if (!IsShiningFlashlight || IsHiding || config == null) return false;
            Vector3 origin = EyePosition;
            Vector3 to = peakeFacePos - origin;
            float dist = to.magnitude;
            if (dist > config.botFlashlightRange || dist < 0.1f) return false;

            float allow = config.botFlashlightHalfAngle + Mathf.Atan2(0.22f, Mathf.Max(0.3f, dist)) * Mathf.Rad2Deg;
            if (Vector3.Angle(transform.forward, to) > allow) return false;

            Vector3 flat = -to; flat.y = 0f;
            Vector3 pFwd = peakeForward; pFwd.y = 0f;
            if (pFwd.sqrMagnitude > 0.001f && Vector3.Angle(pFwd, flat) > 95f) return false;

            return HasLineOfSight(origin, peakeFacePos);
        }

        private bool CanSeePeake(float dist)
        {
            if (peake == null || dist > 18f) return false;
            return HasLineOfSight(EyePosition, peake.HeadPosition);
        }

        private bool HasLineOfSight(Vector3 from, Vector3 to)
        {
            Vector3 dir = to - from;
            float len = dir.magnitude;
            if (len < 0.05f) return true;
            int n = Physics.RaycastNonAlloc(from, dir / len, rayBuf, len, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var tr = rayBuf[i].collider.transform;
                if (tr.IsChildOf(transform) || (peake != null && tr.IsChildOf(peake.transform))) continue;
                return false;
            }
            return true;
        }

        private void EmitNoiseTick(float dt)
        {
            nextNoiseTime -= dt;
            if (nextNoiseTime > 0f || IsHiding) return;
            if (agent.velocity.sqrMagnitude < 0.25f) return;
            nextNoiseTime = config.botNoiseInterval;
            bool running = lastDecision.wantsRun;
            float rad = running ? config.botRunNoiseRadius : config.botWalkNoiseRadius;
            GameEvents.RaiseNoise(transform.position, rad, running ? NoiseType.Run : NoiseType.Footstep);
        }

        private void TryOpenDoorAhead(float dt)
        {
            nextDoorCheckTime -= dt;
            if (nextDoorCheckTime > 0f || agent.isStopped) return;
            nextDoorCheckTime = 0.15f;
            Vector3 dir = agent.desiredVelocity.sqrMagnitude > 0.04f ? agent.desiredVelocity.normalized : transform.forward;
            Vector3 probe = transform.position + Vector3.up * 1.0f + dir * 0.9f;
            int n = Physics.OverlapSphereNonAlloc(probe, 1.1f, doorBuf, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var d = doorBuf[i].GetComponentInParent<RLDoor>();
                if (d != null && d.TryOpen())
                    GameEvents.RaiseNoise(d.transform.position, config.botInteractNoiseRadius, NoiseType.Other);
            }
        }

        private void RebuildValidWaypoints()
        {
            validWaypoints.Clear();
            if (config == null || config.waypoints == null) return;
            for (int i = 0; i < config.waypoints.Length; i++)
            {
                if (groundFloorOnly && config.waypoints[i].floor > 0) continue;
                validWaypoints.Add(i);
            }
            if (validWaypoints.Count == 0 && config.waypoints.Length > 0)
                validWaypoints.Add(0);
        }

        private int PickSpawnWaypointFarFrom(Vector3 avoidPos, float minDist)
        {
            var far = new List<int>();
            for (int i = 0; i < validWaypoints.Count; i++)
            {
                int idx = validWaypoints[i];
                if (Vector3.Distance(config.waypoints[idx].position, avoidPos) >= minDist)
                    far.Add(idx);
            }
            if (far.Count > 0) return far[Pick(far.Count)];
            return PickFarthestWaypointFrom(avoidPos);
        }

        private int PickNextExploreWaypoint(int excludeIdx)
        {
            if (validWaypoints.Count == 0) return 0;
            if (validWaypoints.Count == 1) return validWaypoints[0];
            for (int attempt = 0; attempt < 8; attempt++)
            {
                int pick = validWaypoints[Pick(validWaypoints.Count)];
                if (pick != excludeIdx) return pick;
            }
            return validWaypoints[(validWaypoints.IndexOf(excludeIdx) + 1) % validWaypoints.Count];
        }

        private int PickFarthestWaypointFromPeake()
        {
            Vector3 refPos = peake != null ? peake.transform.position : transform.position;
            return PickFarthestWaypointFrom(refPos);
        }

        private int PickFarthestWaypointFrom(Vector3 pos)
        {
            int best = validWaypoints.Count > 0 ? validWaypoints[0] : 0;
            float bestDist = -1f;
            for (int i = 0; i < validWaypoints.Count; i++)
            {
                int idx = validWaypoints[i];
                float d = (config.waypoints[idx].position - pos).sqrMagnitude;
                if (d > bestDist) { bestDist = d; best = idx; }
            }
            return best;
        }

        private int FindNearestHidingSpot(out float bestDist)
        {
            bestDist = float.MaxValue;
            if (config == null || config.hidingSpots == null || config.hidingSpots.Length == 0) return -1;
            int best = -1;
            for (int i = 0; i < config.hidingSpots.Length; i++)
            {
                if (groundFloorOnly && config.hidingSpots[i].floor > 0) continue;
                float d = Vector3.Distance(transform.position, config.hidingSpots[i].outPosition);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = i;
                }
            }
            return best;
        }

        private void SetNavDestination(Vector3 target)
        {
            if (NavMesh.SamplePosition(target, out var hit, 2.5f, NavMesh.AllAreas))
                agent.SetDestination(hit.position);
        }
    }
}
