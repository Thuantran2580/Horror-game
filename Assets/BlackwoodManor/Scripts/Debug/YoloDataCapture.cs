#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Blackwood.AI;
using Blackwood.Core;
using Blackwood.Interaction;
using Blackwood.Inventory;
using Blackwood.Story;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Blackwood.DebugTools
{
    /// <summary>
    /// Bộ thu dữ liệu YOLO tự động gắn nhãn khi Play: chụp 640x360 JPG ở cuối khung hình,
    /// chiếu bounds 3D của 5 lớp (peake, wisp, pickup, hiding_spot, door) kèm kiểm che khuất 9 điểm.
    /// Chỉ bật khi được gọi từ công cụ Editor; không có trong bản build thường.
    /// </summary>
    public class YoloDataCapture : MonoBehaviour
    {
        public const int OutWidth = 640;
        public const int OutHeight = 360;

        public enum YoloClass
        {
            Peake = 0,
            Wisp = 1,
            Pickup = 2,
            HidingSpot = 3,
            Door = 4
        }

        private struct TargetEntry
        {
            public YoloClass ClassId;
            public Transform Root;
            public Renderer[] Renderers;
        }

        public string OutputDir { get; private set; }
        public int CapturedCount { get; private set; }
        public int PeakeImageCount { get; private set; }
        public int WispImageCount { get; private set; }
        public int BackgroundImageCount { get; private set; }
        public bool IsCapturing { get; private set; }

        private float intervalSeconds = 0.5f;
        private int jpgQuality = 90;
        private float maxDistance = 45f;
        private string currentRunId = "run0";
        private string currentRoom = "unknown";
        private Camera targetCam;
        private readonly List<TargetEntry> cachedTargets = new List<TargetEntry>();
        private double nextCaptureAt;
        private bool captureInFlight;
        private StreamWriter metaWriter;
        private Texture2D resizeTex;
        private RenderTexture resizeRt;
        private int frameSeq;
        private Mesh bakedGarment;
        private string sessionId;
        private Transform playerRoot;
        private readonly RaycastHit[] rayHits = new RaycastHit[24];
        private Renderer[] playerParts;
        private readonly List<Rect> viewObstacles = new List<Rect>();

        public int CompletedAttempts { get; private set; }
        public bool CanRequestFrame => IsCapturing && !captureInFlight &&
            Time.realtimeSinceStartupAsDouble >= nextCaptureAt;

        public void Configure(string outputDir, float interval = 0.5f, int quality = 90, float maxDist = 45f)
        {
            OutputDir = outputDir;
            intervalSeconds = Mathf.Max(0.5f, interval);
            jpgQuality = Mathf.Clamp(quality, 50, 100);
            maxDistance = maxDist;
        }

        public void SetContext(string runId, string room)
        {
            if (!string.IsNullOrEmpty(runId)) currentRunId = runId;
            if (!string.IsNullOrEmpty(room)) currentRoom = room;
        }

        public void BeginCapture()
        {
            if (IsCapturing) return;
            if (string.IsNullOrEmpty(OutputDir))
                OutputDir = Path.Combine("Temp", "Blackwood", "yolo_data");
            Directory.CreateDirectory(OutputDir);
            Directory.CreateDirectory(Path.Combine(OutputDir, "images"));
            Directory.CreateDirectory(Path.Combine(OutputDir, "labels"));

            string metaPath = Path.Combine(OutputDir, "meta.csv");
            bool append = File.Exists(metaPath) && new FileInfo(metaPath).Length > 0;
            metaWriter = new StreamWriter(metaPath, append, new UTF8Encoding(false));
            if (!append)
                metaWriter.WriteLine("filename,run_id,is_night,character,flashlight_on,room,label_count,peake_count,wisp_count");

            RefreshTargets();
            resizeTex = new Texture2D(OutWidth, OutHeight, TextureFormat.RGB24, false);
            resizeRt = new RenderTexture(OutWidth, OutHeight, 0, RenderTextureFormat.ARGB32);
            bakedGarment = new Mesh();
            playerRoot = transform;
            playerParts = GetComponentsInChildren<Renderer>(true);
            sessionId = Guid.NewGuid().ToString("N").Substring(0, 12);
            nextCaptureAt = Time.realtimeSinceStartupAsDouble;
            IsCapturing = true;
        }

        public void EndCapture()
        {
            IsCapturing = false;
            StopAllCoroutines();
            captureInFlight = false;
            if (metaWriter != null)
            {
                metaWriter.Flush();
                metaWriter.Close();
                metaWriter = null;
            }
            if (resizeTex != null) { Destroy(resizeTex); resizeTex = null; }
            if (resizeRt != null) { resizeRt.Release(); Destroy(resizeRt); resizeRt = null; }
            if (bakedGarment != null) { Destroy(bakedGarment); bakedGarment = null; }
        }

        private void OnDestroy()
        {
            EndCapture();
        }

        public void RefreshTargets()
        {
            cachedTargets.Clear();

            foreach (var hk in FindObjectsByType<HousekeeperAI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                AddTarget(YoloClass.Peake, hk.transform);

            foreach (var w in FindObjectsByType<StoryChildWisp>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                // Chỉ gắn nhãn quả cầu, loại đĩa nước và vùng sáng nền khỏi hộp.
                var orb = new SerializedObject(w).FindProperty("visualOrb").objectReferenceValue as Transform;
                AddTarget(YoloClass.Wisp, orb);
            }

            foreach (var p in FindObjectsByType<Pickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                AddTarget(YoloClass.Pickup, p.transform);

            foreach (var d in FindObjectsByType<ReadableDocument>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                AddTarget(YoloClass.Pickup, d.transform);

            foreach (var c in FindObjectsByType<M0ClueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                AddTarget(YoloClass.Pickup, c.transform);

            foreach (var c in FindObjectsByType<StoryClueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                AddTarget(YoloClass.Pickup, c.transform);

            foreach (var h in FindObjectsByType<HidingSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                AddTarget(YoloClass.HidingSpot, h.transform);

            foreach (var door in FindObjectsByType<DoorInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                AddTarget(YoloClass.Door, door.transform);
        }

        private void AddTarget(YoloClass cls, Transform root)
        {
            if (root == null) return;
            foreach (var source in cachedTargets)
                if (source.ClassId == cls && source.Root == root) return;
            var allR = root.GetComponentsInChildren<Renderer>(true);
            var validR = new List<Renderer>();
            foreach (var r in allR)
            {
                if (r is ParticleSystemRenderer) continue;
                validR.Add(r);
            }
            if (validR.Count == 0) return;
            cachedTargets.Add(new TargetEntry
            {
                ClassId = cls,
                Root = root,
                Renderers = validR.ToArray()
            });
        }

        public bool RequestFrame(string runId, string room, YoloClass? requiredClass = null,
            bool backgroundOnly = false, bool requireObjects = false)
        {
            if (!CanRequestFrame) return false;
            SetContext(runId, room);
            StartCoroutine(CaptureAtEndOfFrame(requiredClass, backgroundOnly, requireObjects));
            return true;
        }

        private Camera ResolveCamera()
        {
            if (targetCam != null && targetCam.isActiveAndEnabled) return targetCam;
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null && pc.playerCamera != null)
            {
                targetCam = pc.playerCamera.GetComponent<Camera>();
                if (targetCam != null && targetCam.isActiveAndEnabled) return targetCam;
            }
            return null;
        }

        private IEnumerator CaptureAtEndOfFrame(YoloClass? requiredClass, bool backgroundOnly, bool requireObjects)
        {
            captureInFlight = true;
            yield return new WaitForEndOfFrame();
            try
            {
                if (IsCapturing && GameFlow.IsPlaying)
                    CaptureFrame(requiredClass, backgroundOnly, requireObjects);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                IsCapturing = false;
            }
            finally
            {
                CompletedAttempts++;
                captureInFlight = false;
            }
        }

        private void CaptureFrame(YoloClass? requiredClass, bool backgroundOnly, bool requireObjects)
        {
            var cam = ResolveCamera();
            if (cam == null) return;

            // Tính nhãn ngay tại thời điểm cuối khung hình khớp với ảnh chụp
            var lines = new List<string>();
            int peakeCount = 0;
            int wispCount = 0;
            ComputeLabels(cam, lines, ref peakeCount, ref wispCount);
            if (backgroundOnly && lines.Count != 0 || requireObjects && lines.Count == 0 ||
                requiredClass == YoloClass.Peake && peakeCount == 0 ||
                requiredClass == YoloClass.Wisp && wispCount == 0) return;

            Texture2D fullTex = ScreenCapture.CaptureScreenshotAsTexture();
            if (fullTex == null) return;
            nextCaptureAt = Time.realtimeSinceStartupAsDouble + intervalSeconds;

            RenderTexture prevActive = RenderTexture.active;
            try
            {
                Graphics.Blit(fullTex, resizeRt);
                RenderTexture.active = resizeRt;
                resizeTex.ReadPixels(new Rect(0, 0, OutWidth, OutHeight), 0, 0, false);
                resizeTex.Apply(false);
            }
            finally
            {
                RenderTexture.active = prevActive;
                Destroy(fullTex);
            }

            byte[] jpg = resizeTex.EncodeToJPG(jpgQuality);
            frameSeq++;
            string stem = $"bw_{sessionId}_{frameSeq:000000}";
            string imgRel = $"images/{stem}.jpg";
            string lblRel = $"labels/{stem}.txt";
            File.WriteAllBytes(Path.Combine(OutputDir, imgRel), jpg);
            File.WriteAllLines(Path.Combine(OutputDir, lblRel), lines);

            bool isNight = M0SliceController.Instance != null && M0SliceController.Instance.Loop != null && M0SliceController.Instance.Loop.IsNight;
            string character = GameManager.Instance != null ? GameManager.Instance.Character.ToString() : "Unknown";
            bool flashOn = FindFirstObjectByType<FlashlightItem>()?.IsOn ?? false;

            metaWriter?.WriteLine($"{stem}.jpg,{SanitizeCsv(currentRunId)},{(isNight ? 1 : 0)},{character},{(flashOn ? 1 : 0)},{SanitizeCsv(currentRoom)},{lines.Count},{peakeCount},{wispCount}");
            if (frameSeq % 25 == 0) metaWriter?.Flush();

            CapturedCount++;
            if (peakeCount > 0) PeakeImageCount++;
            if (wispCount > 0) WispImageCount++;
            if (lines.Count == 0) BackgroundImageCount++;

        }

        private static string SanitizeCsv(string s)
        {
            if (string.IsNullOrEmpty(s)) return "unknown";
            return s.Replace(',', '_').Replace('\n', '_').Replace('\r', '_');
        }

        private void ComputeLabels(Camera cam, List<string> outLines, ref int peakeCount, ref int wispCount)
        {
            Vector3 camPos = cam.transform.position;
            Vector3 camFwd = cam.transform.forward;
            CollectViewObstacles(cam);

            for (int i = 0; i < cachedTargets.Count; i++)
            {
                var t = cachedTargets[i];
                if (t.Root == null || !t.Root.gameObject.activeInHierarchy) continue;

                if (!TryGetWorldBounds(t, cam, out Bounds b, out Rect peakeScreen)) continue;
                Vector3 toCenter = b.center - camPos;
                float dist = toCenter.magnitude;
                if (dist > maxDistance || dist < 0.2f) continue;
                if (Vector3.Dot(camFwd, toCenter.normalized) < 0.1f && dist > 2.5f) continue;

                if (!TryProjectBounds(cam, b, out float minX, out float minY, out float maxX, out float maxY))
                    continue;
                if (t.ClassId == YoloClass.Peake && peakeScreen.width > 0 && peakeScreen.height > 0)
                {
                    minX = Mathf.Max(minX, peakeScreen.xMin);
                    minY = Mathf.Max(minY, peakeScreen.yMin);
                    maxX = Mathf.Min(maxX, peakeScreen.xMax);
                    maxY = Mathf.Min(maxY, peakeScreen.yMax);
                }

                float pxW = (maxX - minX) * OutWidth;
                float pxH = (maxY - minY) * OutHeight;
                if (pxW < 8f || pxH < 8f) continue;

                var screen = Rect.MinMaxRect(minX, minY, maxX, maxY);
                bool clipped = minX <= 0f || minY <= 0f || maxX >= 1f || maxY >= 1f;
                if (!PassesOcclusionCheck(cam, t.Root, b) &&
                    !(clipped && t.ClassId == YoloClass.Door && VisibleClippedDoor(cam, t.Root, b, screen)))
                    continue;

                float cx = Mathf.Clamp01((minX + maxX) * 0.5f);
                float cy = Mathf.Clamp01((minY + maxY) * 0.5f);
                float w = Mathf.Clamp01(maxX - minX);
                float h = Mathf.Clamp01(maxY - minY);

                outLines.Add(string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} {1:F6} {2:F6} {3:F6} {4:F6}",
                    (int)t.ClassId, cx, cy, w, h));

                if (t.ClassId == YoloClass.Peake) peakeCount++;
                else if (t.ClassId == YoloClass.Wisp) wispCount++;
            }
        }

        private bool TryGetWorldBounds(TargetEntry t, Camera cam, out Bounds bounds, out Rect peakeScreen)
        {
            bounds = default;
            peakeScreen = default;
            bool has = false;
            if (t.Renderers != null)
            {
                for (int i = 0; i < t.Renderers.Length; i++)
                {
                    var r = t.Renderers[i];
                    if (!IsRendered(r, cam)) continue;
                    Bounds visualBounds = r.bounds;
                    if (t.ClassId == YoloClass.Peake)
                    {
                        // Bó phần áo, tóc và tay theo tư thế ở khung hiện tại.
                        Bounds localBounds = GetPosedLocalBounds(r);
                        visualBounds = new Bounds(r.transform.TransformPoint(localBounds.center), Vector3.zero);
                        for (int iCorner = 0; iCorner < 8; iCorner++)
                            visualBounds.Encapsulate(r.transform.TransformPoint(Corner(localBounds, iCorner)));
                        if (TryProjectBounds(cam, localBounds, out float x0, out float y0,
                                out float x1, out float y1, r.transform))
                        {
                            if (peakeScreen.width > 0)
                                peakeScreen = Rect.MinMaxRect(Mathf.Min(peakeScreen.xMin, x0),
                                    Mathf.Min(peakeScreen.yMin, y0), Mathf.Max(peakeScreen.xMax, x1),
                                    Mathf.Max(peakeScreen.yMax, y1));
                            else peakeScreen = Rect.MinMaxRect(x0, y0, x1, y1);
                        }
                    }
                    if (!has) { bounds = visualBounds; has = true; }
                    else bounds.Encapsulate(visualBounds);
                }
            }
            return has && bounds.size.sqrMagnitude > 1e-6f;
        }

        private static bool IsRendered(Renderer renderer, Camera cam) =>
            renderer != null && renderer.enabled && !renderer.forceRenderingOff &&
            renderer.shadowCastingMode != ShadowCastingMode.ShadowsOnly && renderer.gameObject.activeInHierarchy &&
            (cam.cullingMask & (1 << renderer.gameObject.layer)) != 0;

        private Bounds GetPosedLocalBounds(Renderer renderer)
        {
            if (!(renderer is SkinnedMeshRenderer skinned)) return renderer.localBounds;
            skinned.BakeMesh(bakedGarment);
            return bakedGarment.bounds;
        }

        private void CollectViewObstacles(Camera cam)
        {
            viewObstacles.Clear();
            foreach (var part in playerParts)
            {
                if (!IsRendered(part, cam) || part.bounds.SqrDistance(cam.transform.position) > 1f)
                    continue;
                var bounds = GetPosedLocalBounds(part);
                if (cam.WorldToViewportPoint(part.transform.TransformPoint(bounds.center)).z <= cam.nearClipPlane)
                    continue;
                if (!TryProjectBounds(cam, bounds, out float x0, out float y0,
                        out float x1, out float y1, part.transform)) continue;
                // Dùng phần trong của hộp tay hoặc vật đang cầm làm mặt nạ che khung.
                float dx = (x1 - x0) * 0.15f;
                float dy = (y1 - y0) * 0.15f;
                viewObstacles.Add(Rect.MinMaxRect(x0 + dx, y0 + dy, x1 - dx, y1 - dy));
            }
        }

        private static Vector3 Corner(Bounds b, int i) => b.center + Vector3.Scale(b.extents,
            new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));

        private static bool TryProjectBounds(Camera cam, Bounds b, out float minX, out float minY,
            out float maxX, out float maxY, Transform space = null)
        {
            minX = 1f; minY = 1f; maxX = 0f; maxY = 0f;
            float near = cam.nearClipPlane + 0.0001f;
            int inFront = 0;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = Corner(b, i);
                Vector3 vp = cam.WorldToViewportPoint(space == null ? corner : space.TransformPoint(corner));
                if (vp.z < near) continue;
                inFront++;
                ExtendViewport(vp, ref minX, ref minY, ref maxX, ref maxY);
            }

            if (inFront == 0) return false;
            if (inFront < 8)
            {
                // Chiếu thêm giao điểm của cạnh hộp với mặt phẳng gần.
                // Cánh cửa ở sát mép có thể hiện rõ dù tâm hộp nằm sau camera.
                var eye = cam.transform.position;
                var forward = cam.transform.forward;
                for (int i = 0; i < 8; i++)
                {
                    var from = Corner(b, i);
                    if (space != null) from = space.TransformPoint(from);
                    float z0 = Vector3.Dot(from - eye, forward);
                    for (int bit = 1; bit < 8; bit <<= 1)
                    {
                        if ((i & bit) != 0) continue;
                        var to = Corner(b, i | bit);
                        if (space != null) to = space.TransformPoint(to);
                        float z1 = Vector3.Dot(to - eye, forward);
                        if ((z0 < near) == (z1 < near)) continue;
                        var cut = Vector3.LerpUnclamped(from, to, (near - z0) / (z1 - z0));
                        ExtendViewport(cam.WorldToViewportPoint(cut), ref minX, ref minY, ref maxX, ref maxY);
                    }
                }
            }
            minX = Mathf.Clamp01(minX);
            minY = Mathf.Clamp01(minY);
            maxX = Mathf.Clamp01(maxX);
            maxY = Mathf.Clamp01(maxY);
            return maxX > minX && maxY > minY;
        }

        private static void ExtendViewport(Vector3 viewport, ref float minX, ref float minY,
            ref float maxX, ref float maxY)
        {
            float y = 1f - viewport.y; // YOLO gốc trên-trái
            minX = Mathf.Min(minX, viewport.x);
            minY = Mathf.Min(minY, y);
            maxX = Mathf.Max(maxX, viewport.x);
            maxY = Mathf.Max(maxY, y);
        }

        private bool VisibleClippedDoor(Camera cam, Transform targetRoot, Bounds bounds, Rect screen)
        {
            int visible = 0;
            for (int y = 1; y <= 3; y++)
            for (int x = 1; x <= 3; x++)
            {
                var pixel = new Vector2(screen.xMin + screen.width * x / 4f, screen.yMin + screen.height * y / 4f);
                if (IsViewObstructed(pixel)) continue;
                Ray ray = cam.ViewportPointToRay(new Vector3(pixel.x, 1f - pixel.y, 0f));
                if (!bounds.IntersectRay(ray, out float entry)) continue;
                Transform first = NearestWorldHit(ray.origin, ray.direction, entry + bounds.size.magnitude + 0.05f);
                if (first == null || first != targetRoot && !first.IsChildOf(targetRoot)) continue;
                if (++visible >= 3) return true;
            }
            return false;
        }

        private bool PassesOcclusionCheck(Camera cam, Transform targetRoot, Bounds b)
        {
            Vector3 c = b.center;
            Vector3 e = b.extents * 0.7f; // 8 điểm bên trong hộp + tâm
            int visible = 0;

            if (IsPointVisible(cam, c, targetRoot)) visible++;

            for (int ix = -1; ix <= 1; ix += 2)
            for (int iy = -1; iy <= 1; iy += 2)
            for (int iz = -1; iz <= 1; iz += 2)
            {
                Vector3 pt = new Vector3(c.x + ix * e.x, c.y + iy * e.y, c.z + iz * e.z);
                if (IsPointVisible(cam, pt, targetRoot))
                {
                    visible++;
                    if (visible >= 3) return true;
                }
            }
            return visible >= 3;
        }

        private bool IsPointVisible(Camera cam, Vector3 pt, Transform targetRoot)
        {
            Vector3 viewport = cam.WorldToViewportPoint(pt);
            if (viewport.z <= cam.nearClipPlane || viewport.x < 0 || viewport.x > 1 ||
                viewport.y < 0 || viewport.y > 1) return false;
            if (viewport.z > 1f && IsViewObstructed(new Vector2(viewport.x, 1f - viewport.y))) return false;
            Vector3 dir = pt - cam.transform.position;
            float dist = dir.magnitude;
            Transform first = NearestWorldHit(cam.transform.position, dir / dist, dist);
            return first == null || first == targetRoot || first.IsChildOf(targetRoot);
        }

        private bool IsViewObstructed(Vector2 pixel)
        {
            foreach (var obstruction in viewObstacles)
                if (obstruction.Contains(pixel)) return true;
            return false;
        }

        private Transform NearestWorldHit(Vector3 origin, Vector3 direction, float dist)
        {
            int n = Physics.RaycastNonAlloc(origin, direction, rayHits, dist, ~0, QueryTriggerInteraction.Ignore);
            float best = dist;
            Transform first = null;
            for (int i = 0; i < n; i++)
            {
                var hit = rayHits[i];
                if (hit.distance >= best || hit.transform.IsChildOf(playerRoot)) continue;
                best = hit.distance;
                first = hit.transform;
            }
            return first;
        }
    }
}
#endif
