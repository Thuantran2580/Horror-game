using System;
using Unity.InferenceEngine;
using Unity.MLAgents.Sensors;

namespace Blackwood.AI.RL
{
    internal sealed class PeakePolicyInference : IDisposable
    {
        private const int RayCount = 13;
        private const int MemorySize = 128;
        private readonly float[] rays = new float[RayCount * 2];
        private readonly float[] mask = new float[PeakeObservationEncoder.TotalDiscreteActions];
        private readonly Worker worker;
        private float[] memory = new float[MemorySize];

        public float[] Probabilities { get; private set; }
        public double LastMilliseconds { get; private set; }

        public PeakePolicyInference(ModelAsset asset)
        {
            worker = new Worker(ModelLoader.Load(asset), BackendType.CPU);
        }

        public int Decide(RayPerceptionSensorComponent3D sensor, float[] observations, bool[] allowed)
        {
            var perception = RayPerceptionSensor.Perceive(sensor.GetRayPerceptionInput(), sensor.UseBatchedRaycasts);
            for (int i = 0; i < perception.RayOutputs.Length; i++)
                perception.RayOutputs[i].ToFloatArray(0, i, rays);
            for (int i = 0; i < mask.Length; i++)
                mask[i] = allowed[i] ? 1f : 0f;

            var watch = System.Diagnostics.Stopwatch.StartNew();
            using var rayTensor = new Tensor<float>(new TensorShape(1, rays.Length), rays);
            using var vectorTensor = new Tensor<float>(new TensorShape(1, observations.Length), observations);
            using var maskTensor = new Tensor<float>(new TensorShape(1, mask.Length), mask);
            using var memoryTensor = new Tensor<float>(new TensorShape(1, 1, MemorySize), memory);
            worker.SetInput("obs_0", rayTensor);
            worker.SetInput("obs_1", vectorTensor);
            worker.SetInput("action_masks", maskTensor);
            worker.SetInput("recurrent_in", memoryTensor);
            worker.Schedule();
            Probabilities = ((Tensor<float>)worker.PeekOutput("action_probabilities")).DownloadToArray();
            memory = ((Tensor<float>)worker.PeekOutput("recurrent_out")).DownloadToArray();
            LastMilliseconds = watch.Elapsed.TotalMilliseconds;

            int best = -1;
            for (int i = 0; i < mask.Length; i++)
                if (allowed[i] && (best < 0 || Probabilities[i] > Probabilities[best])) best = i;
            return best;
        }

        public void Reset()
        {
            Array.Clear(memory, 0, memory.Length);
            Probabilities = null;
            LastMilliseconds = 0;
        }

        public void Dispose() => worker.Dispose();
    }
}
