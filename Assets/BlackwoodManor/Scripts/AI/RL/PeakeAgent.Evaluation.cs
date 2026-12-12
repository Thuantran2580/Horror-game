using System;
using System.Collections.Generic;
using Unity.InferenceEngine;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;

namespace Blackwood.AI.RL
{
    public partial class PeakeAgent
    {
        public const int EvaluationEpisodesPerPolicy = 200;

        [Serializable]
        public struct EvaluationEpisode
        {
            public string policy;
            public string personality;
            public int seed;
            public bool caught;
            public float seconds;
            public int blinds;
            public string outcome;
        }

        private List<EvaluationEpisode> evaluation;
        private int evaluationIndex;
        private int evaluationBlinds;
        private bool evaluationFinished;
        private static readonly string[] EvaluationPolicies = { "fsm", "rl", "random" };
        private readonly int[] evaluationAction = new int[1];
        private System.Random randomPolicy;
        public bool EvaluationFinished => evaluationFinished;
        public string EvaluationError { get; private set; }
        public IReadOnlyList<EvaluationEpisode> Evaluation => evaluation;

        private int EvaluationCase => evaluationIndex % EvaluationEpisodesPerPolicy;
        private int EvaluationPolicy => evaluationIndex / EvaluationEpisodesPerPolicy;
        private RunnerPersonality? EvaluationPersonality => evaluation == null ? null : (RunnerPersonality)(EvaluationCase / 50);
        private int? EvaluationBotSeed => evaluation == null ? null : 42100 + EvaluationCase;

        public void StartEvaluation(ModelAsset model)
        {
            if (gameNavigation || evaluation != null) throw new InvalidOperationException("Đánh giá chỉ chạy trong arena.");
            raySensor = GetComponent<RayPerceptionSensorComponent3D>();
            inference = new PeakePolicyInference(model);
            evaluation = new List<EvaluationEpisode>(EvaluationEpisodesPerPolicy * EvaluationPolicies.Length);
            EndEpisode();
        }

        private void PrepareEvaluationEpisode()
        {
            if (evaluation == null) return;
            evaluationBlinds = 0;
            UnityEngine.Random.InitState(92100 + EvaluationCase);
            randomPolicy = new System.Random(142100 + EvaluationCase);
            inference.Reset();
        }

        private void DecideEvaluationAction()
        {
            if (IsStunned) return;
            int action;
            if (EvaluationPolicy == 0)
            {
                Heuristic(new ActionBuffers(ActionSegment<float>.Empty, new ActionSegment<int>(evaluationAction)));
                action = evaluationAction[0];
            }
            else if (EvaluationPolicy == 1)
            {
                EncodeObservations();
                ComputeMask();
                action = inference.Decide(raySensor, obsBuffer, maskBuffer);
            }
            else action = randomPolicy.Next(config.waypoints.Length);

            if (action >= 0) ApplyArenaAction(action);
        }

        private void RecordEvaluationEpisode(EpisodeEndReason outcome)
        {
            if (evaluation == null) return;
            var episode = new EvaluationEpisode
            {
                policy = EvaluationPolicies[EvaluationPolicy],
                personality = EvaluationPersonality.Value.ToString(),
                seed = EvaluationBotSeed.Value,
                caught = outcome == EpisodeEndReason.Caught,
                seconds = episodeElapsed,
                blinds = evaluationBlinds,
                outcome = outcome.ToString()
            };
            evaluation.Add(episode);
            evaluationIndex++;
            evaluationFinished = evaluationIndex == EvaluationEpisodesPerPolicy * EvaluationPolicies.Length;
        }

        private void DisposeEvaluation()
        {
            if (evaluation == null) return;
            inference?.Dispose();
            inference = null;
        }
    }
}
