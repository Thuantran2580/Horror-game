using System;
using System.Collections.Generic;
using Blackwood.Characters;
using Blackwood.Core;
using Blackwood.Inventory;
using Blackwood.Items;
using Blackwood.Net;
using Unity.InferenceEngine;
using UnityEngine;
using UnityEngine.Rendering;

namespace Blackwood.AI
{
    [DisallowMultipleComponent]
    public sealed class YoloDetector : MonoBehaviour
    {
        private const double CaptureInterval = 0.25;
        private const float Padding = 114f / 255f;

        [SerializeField] private VisionConfig config;

        private readonly List<YoloPostprocess.Detection> candidates = new();
        private readonly List<YoloPostprocess.Detection> detections = new();
        private Camera source;
        private RenderTexture smallFrame;
        private Worker worker;
        private Tensor<float> input;
        private Tensor<float> output;
        private float[] pixels;
        private YoloPostprocess.Letterbox letterbox;
        private YoloOverlay overlay;
        private double nextCapture, scheduledAt;
        private bool waitingForFrame, attached, active, failed, playerDied;
        private int session;
        private int scheduledSession;

        public bool IsActive => active;
        public IReadOnlyList<YoloPostprocess.Detection> Detections => detections;
        public int Samples { get; private set; }
        public double TotalMilliseconds { get; private set; }
        public double LastMilliseconds { get; private set; }
        public float OnFps { get; private set; }
        public float OffFps { get; private set; }

        private void Awake()
        {
            DeathScreenManager.OnPlayerDied += OnPlayerDied;
            DeathScreenManager.OnPlayerRespawned += OnPlayerRespawned;
        }

        private void OnPlayerDied() => playerDied = true;
        private void OnPlayerRespawned() => playerDied = false;

        private void LateUpdate()
        {
            if (ServerBootstrap.IsRequested || config == null) return;

            var cameraItem = HotbarInventory.Instance?.CurrentHeldItem as NightVisionItem;
            bool playing = GameFlow.IsPlaying && !playerDied && !ModalUI.IsAnyOpen && Time.timeScale > 0f;
            bool useLens = playing && cameraItem != null && cameraItem.IsEquipped && !failed && HasPower(cameraItem);
            if (useLens != active)
            {
                active = useLens;
                session++;
                detections.Clear();
                if (!active) Detach();
            }

            if (playing) UpdateFps();
            if (output != null && output.IsReadbackRequestDone()) CompleteInference();
            if (!active)
            {
                overlay?.Show(false);
                return;
            }

            if (source == null)
            {
                var player = FindFirstObjectByType<PlayerController>();
                if (player != null && player.playerCamera != null)
                    source = player.playerCamera.GetComponent<Camera>();
            }

            if (source == null || !source.isActiveAndEnabled)
            {
                Detach();
                detections.Clear();
                overlay?.Show(false);
                return;
            }

            if (!attached)
            {
                CameraCaptureBridge.AddCaptureAction(source, CaptureFrame);
                attached = true;
            }

            overlay ??= new YoloOverlay(transform);
            overlay.Show(true);
            overlay.Draw(detections, config.distantPeakeHeight);
        }

        private static bool HasPower(NightVisionItem cameraItem)
        {
            var pool = BatteryPool.Instance;
            var tools = GameManager.Instance?.Tools;
            if (pool == null || tools == null || !BatteryPool.CellFor(ItemType.NightVision, out var cell)) return false;
            if (pool.IsEmptyCell(cell)) return false;
            // Chế độ nhìn đêm đã tiêu pin ở NightVisionItem.
            if (!cameraItem.IsOn)
            {
                pool.Drain(cell, tools.nightVisionDrainPerSecond * Time.deltaTime);
                if (pool.IsEmptyCell(cell)) BatteryReload.AnnounceDead(cell);
            }
            return !pool.IsEmptyCell(cell);
        }

        private void UpdateFps()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;
            float current = active ? OnFps : OffFps;
            float smoothed = current == 0f ? 1f / dt : Mathf.Lerp(current, 1f / dt, 1f - Mathf.Exp(-dt));
            if (active) OnFps = smoothed;
            else OffFps = smoothed;
        }

        private void CaptureFrame(RenderTargetIdentifier color, CommandBuffer commands)
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (!active || !GameFlow.IsPlaying || waitingForFrame || output != null || now < nextCapture) return;

            nextCapture = now + CaptureInterval;
            int size = Application.platform == RuntimePlatform.Android ? 320 : 640;
            letterbox = new YoloPostprocess.Letterbox(size, source.pixelWidth, source.pixelHeight);
            if (smallFrame == null || smallFrame.width != letterbox.Width || smallFrame.height != letterbox.Height)
            {
                ReleaseFrame();
                // Mô hình được huấn luyện trên ảnh JPEG sRGB.
                smallFrame = new RenderTexture(letterbox.Width, letterbox.Height, 0,
                    RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "BW_YoloFrame" };
                smallFrame.Create();
            }

            waitingForFrame = true;
            int captureSession = session;
            commands.Blit(color, smallFrame);
            commands.RequestAsyncReadback(smallFrame, 0, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB,
                request => ReadFrame(request, captureSession));
        }

        private void ReadFrame(AsyncGPUReadbackRequest request, int captureSession)
        {
            waitingForFrame = false;
            if (this == null || !active || !GameFlow.IsPlaying || captureSession != session) return;
            if (request.hasError)
            {
                Fail("Không đọc được ảnh từ camera.");
                return;
            }

            var rgba = request.GetData<Color32>();
            int side = letterbox.Side;
            int area = side * side;
            pixels ??= new float[3 * area];
            Array.Fill(pixels, Padding);
            for (int y = 0; y < letterbox.Height; y++)
            {
                int src = (letterbox.Height - 1 - y) * letterbox.Width;
                int dst = (y + letterbox.Top) * side + letterbox.Left;
                for (int x = 0; x < letterbox.Width; x++)
                {
                    Color32 color = rgba[src + x];
                    pixels[dst + x] = color.r / 255f;
                    pixels[dst + x + area] = color.g / 255f;
                    pixels[dst + x + 2 * area] = color.b / 255f;
                }
            }

            try
            {
                if (worker == null)
                {
                    bool android = Application.platform == RuntimePlatform.Android;
                    var model = android ? config.androidModel : config.desktopModel;
                    worker = new Worker(ModelLoader.Load(model), android ? BackendType.CPU : BackendType.GPUCompute);
                }

                input = new Tensor<float>(new TensorShape(1, 3, side, side), pixels);
                scheduledSession = captureSession;
                scheduledAt = Time.realtimeSinceStartupAsDouble;
                worker.Schedule(input);
                output = worker.PeekOutput() as Tensor<float>;
                if (output == null || output.shape.rank != 3 || output.shape[0] != 1 ||
                    output.shape[1] != 4 + YoloPostprocess.ClassCount)
                    throw new InvalidOperationException("Tensor YOLO phải có kích thước [1, 9, N].");

                output.ReadbackRequest();
            }
            catch (Exception exception)
            {
                Fail(exception.Message);
            }
        }

        private void CompleteInference()
        {
            using var completed = output.ReadbackAndClone();
            output = null;
            input.Dispose();
            input = null;
            if (!active || scheduledSession != session) return;

            LastMilliseconds = (Time.realtimeSinceStartupAsDouble - scheduledAt) * 1000d;
            Samples++;
            TotalMilliseconds += LastMilliseconds;
            YoloPostprocess.Decode(completed.DownloadToArray(), completed.shape[2], letterbox,
                config.confidence, config.nmsIou, candidates, detections);
        }

        private void Fail(string message)
        {
            failed = true;
            active = false;
            detections.Clear();
            overlay?.Show(false);
            Detach();
            Debug.LogError($"YOLO: {message}", this);
            DisposeInference();
        }

        private void Detach()
        {
            if (attached && source != null) CameraCaptureBridge.RemoveCaptureAction(source, CaptureFrame);
            attached = false;
        }

        private void ReleaseFrame()
        {
            if (smallFrame == null) return;
            smallFrame.Release();
            Destroy(smallFrame);
            smallFrame = null;
        }

        private void DisposeInference()
        {
            output = null;
            worker?.Dispose();
            worker = null;
            input?.Dispose();
            input = null;
        }

        private void OnDisable()
        {
            Detach();
            active = false;
            session++;
            detections.Clear();
            overlay?.Show(false);
        }

        private void OnDestroy()
        {
            DeathScreenManager.OnPlayerDied -= OnPlayerDied;
            DeathScreenManager.OnPlayerRespawned -= OnPlayerRespawned;
            DisposeInference();
            ReleaseFrame();
        }
    }
}
