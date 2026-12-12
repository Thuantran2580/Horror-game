using System;
using System.Text;
using Blackwood.Core;
using Unity.MLAgents.Policies;
using Unity.MLAgents.Sensors;
using UnityEngine;

namespace Blackwood.AI.RL
{
    public partial class PeakeAgent : IPeakeNavigator
    {
        [SerializeField] private bool gameNavigation;

        private PeakePolicyInference inference;
        private RayPerceptionSensorComponent3D raySensor;
        private Vector3 observedPlayer;
        private Vector3 navigationTarget;
        private readonly Vector3[] projectedTargets = new Vector3[PeakeObservationEncoder.TotalDiscreteActions];
        private bool hasNavigationTarget;
        private HousekeeperState navigationState;
        private float nextDecisionAt;
        private float gameExposure;
        private bool gameImmune;
        private bool gameStunned;
        public string NavigationDebug => hasNavigationTarget && inference != null ? FormatNavigationDebug() : "—";

        public void BindGameNavigation(RLConfig rlConfig)
        {
            config = rlConfig;
            gameNavigation = true;
        }

        private void EnableGameNavigation()
        {
            raySensor = GetComponent<RayPerceptionSensorComponent3D>();
            CacheWaypointFloors();
            Array.Clear(waypointRecency, 0, waypointRecency.Length);
            hasLastSeen = false;
            hasRecentNoise = false;
            hasNavigationTarget = false;
            nextDecisionAt = 0f;
            LastActionChosen = -1;
            var model = GetComponent<BehaviorParameters>().Model;
            if (model != null) inference = new PeakePolicyInference(model);
        }

        private void DisableGameNavigation()
        {
            inference?.Dispose();
            inference = null;
            hasNavigationTarget = false;
        }

        public void Observe(float dt, bool seesPlayer, Vector3 playerPosition, float lightExposure,
            bool lightImmune, bool stunned)
        {
            if (config == null) return;
            seesBotNow = seesPlayer && !stunned;
            observedPlayer = playerPosition;
            gameExposure = lightExposure;
            gameImmune = lightImmune;
            gameStunned = stunned;
            TrackLastSeen(dt, playerPosition);
            if (hasRecentNoise && (timeSinceNoise += dt) >= config.noiseDecaySeconds) hasRecentNoise = false;
            UpdateWaypointRecency(dt);
        }

        public void Hear(Vector3 position, float radius)
        {
            hasRecentNoise = true;
            lastNoisePos = position;
            lastNoiseRadius = radius;
            timeSinceNoise = 0f;
        }

        public bool TryChooseDestination(HousekeeperState state, ProjectPeakeDestination project, out Vector3 destination)
        {
            destination = default;
            if (config == null || inference == null || raySensor == null) return false;
            if (state != navigationState)
            {
                navigationState = state;
                nextDecisionAt = 0f;
                hasNavigationTarget = false;
            }
            if (state != HousekeeperState.Patrol && state != HousekeeperState.Suspicious && state != HousekeeperState.Hunt)
                return false;

            if (Time.time >= nextDecisionAt)
            {
                nextDecisionAt = Time.time + Mathf.Max(0.1f, config.decisionInterval);
                EncodeObservations();
                ComputeMask();
                for (int i = 0; i < maskBuffer.Length; i++)
                    maskBuffer[i] = maskBuffer[i] && TryResolveGameAction(i, out var candidate) &&
                        project(candidate, out projectedTargets[i]);
                hasNavigationTarget = false;
                if (Array.IndexOf(maskBuffer, true) >= 0)
                {
                    LastActionChosen = inference.Decide(raySensor, obsBuffer, maskBuffer);
                    if (LastActionChosen >= 0 && LastActionChosen < maskBuffer.Length && maskBuffer[LastActionChosen])
                    {
                        navigationTarget = projectedTargets[LastActionChosen];
                        hasNavigationTarget = true;
                    }
                }
            }
            destination = navigationTarget;
            return hasNavigationTarget;
        }

        private bool TryResolveGameAction(int action, out Vector3 position)
        {
            position = default;
            switch (action)
            {
                case PeakeObservationEncoder.ActionChaseBot:
                    position = observedPlayer;
                    return seesBotNow;
                case PeakeObservationEncoder.ActionGoLastSeen:
                    position = lastSeenPos;
                    return hasLastSeen;
                case PeakeObservationEncoder.ActionGoNoise:
                    position = lastNoisePos;
                    return hasRecentNoise;
                default:
                    if (action < 0 || action >= config.waypoints.Length) return false;
                    position = config.waypoints[action].position;
                    return true;
            }
        }

        private string ActionName(int action) => action switch
        {
            PeakeObservationEncoder.ActionChaseBot => T.Get("debug.peake.chase"),
            PeakeObservationEncoder.ActionGoLastSeen => T.Get("debug.peake.last_seen"),
            PeakeObservationEncoder.ActionGoNoise => T.Get("debug.peake.noise"),
            _ => config.waypoints[action].name
        };

        private string FormatNavigationDebug()
        {
            var probabilities = inference.Probabilities;
            int first = -1, second = -1, third = -1;
            for (int i = 0; i < probabilities.Length; i++)
            {
                if (!maskBuffer[i]) continue;
                if (first < 0 || probabilities[i] > probabilities[first])
                    (first, second, third) = (i, first, second);
                else if (second < 0 || probabilities[i] > probabilities[second])
                    (second, third) = (i, second);
                else if (third < 0 || probabilities[i] > probabilities[third])
                    third = i;
            }

            var label = new StringBuilder(T.Format("debug.peake.action", ActionName(LastActionChosen), inference.LastMilliseconds));
            label.Append('\n').Append(T.Get("debug.peake.top_3"));
            foreach (int action in new[] { first, second, third })
                if (action >= 0) label.Append($"{ActionName(action)} {probabilities[action]:P0}  ");
            return label.ToString();
        }
    }
}
