using System.Collections.Generic;
using Blackwood.AI.RL;
using Unity.InferenceEngine;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Policies;
using Unity.MLAgents.Sensors;
using UnityEditor;
using UnityEngine;

namespace Blackwood.EditorTools
{
    public static class BlackwoodPeakePolicySetup
    {
        public const string ModelPath = "Assets/BlackwoodManor/ML/BW_PeakePolicy.onnx";

        public static PeakeAgent Attach(GameObject peake)
        {
            var model = AssetDatabase.LoadAssetAtPath<ModelAsset>(ModelPath);
            var config = AssetDatabase.LoadAssetAtPath<RLConfig>("Assets/BlackwoodManor/Data/Configs/BW_RLConfig.asset");
            if (model == null || config == null)
                throw new System.InvalidOperationException("Thiếu model hoặc cấu hình RL của Bà Peake.");

            var behavior = peake.GetComponent<BehaviorParameters>() ?? peake.AddComponent<BehaviorParameters>();
            behavior.BehaviorName = "PeakeAgent";
            behavior.BrainParameters.VectorObservationSize = PeakeObservationEncoder.TotalObservationSize;
            behavior.BrainParameters.NumStackedVectorObservations = 1;
            behavior.BrainParameters.ActionSpec = ActionSpec.MakeDiscrete(PeakeObservationEncoder.TotalDiscreteActions);
            behavior.Model = model;
            behavior.BehaviorType = BehaviorType.InferenceOnly;

            var rays = peake.GetComponent<RayPerceptionSensorComponent3D>() ?? peake.AddComponent<RayPerceptionSensorComponent3D>();
            rays.SensorName = "PeakeWallsRay";
            rays.RaysPerDirection = 6;
            rays.MaxRayDegrees = 120f;
            rays.SphereCastRadius = 0.25f;
            rays.RayLength = 12f;
            rays.StartVerticalOffset = 1.1f;
            rays.EndVerticalOffset = 1.1f;
            rays.DetectableTags = new List<string>();

            var agent = peake.GetComponent<PeakeAgent>() ?? peake.AddComponent<PeakeAgent>();
            agent.enabled = false;
            agent.BindGameNavigation(config);
            EditorUtility.SetDirty(behavior);
            EditorUtility.SetDirty(rays);
            EditorUtility.SetDirty(agent);
            return agent;
        }
    }
}
