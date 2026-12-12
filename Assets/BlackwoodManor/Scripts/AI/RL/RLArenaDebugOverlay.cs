using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace Blackwood.AI.RL
{
    /// <summary>
    /// Lớp vẽ sơ đồ debug từ trên xuống cho camera quan sát BW_RLArena (chỉ chạy khi KHÔNG phải batchmode/headless).
    /// Giúp giữ scene hoàn toàn không có renderer/đèn/UI sao chép từ BW_Main mà vẫn quan sát rõ NavMesh,
    /// điểm mốc, chỗ trốn, vùng Nhà Hale, Bà Peake và Bot khi xem trong Editor hoặc chụp ảnh kiểm tra.
    /// </summary>
    [ExecuteAlways]
    public class RLArenaDebugOverlay : MonoBehaviour
    {
        [SerializeField] private RLConfig config;
        [SerializeField] private PeakeAgent peake;
        [SerializeField] private RunnerBot bot;

        private Mesh navMeshVis;
        private Material lineMat;
        private Material fillMat;
        private Mesh sphereMesh;
        private Mesh cubeMesh;
        private int cachedTriCount = -1;

        public void Bind(RLConfig rlConfig, PeakeAgent agentRef, RunnerBot botRef)
        {
            config = rlConfig;
            peake = agentRef;
            bot = botRef;
        }

        private void OnEnable()
        {
            if (Application.isBatchMode) return;
            RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
            RebuildVisuals();
        }

        private void OnDisable()
        {
            RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;
            CleanupVisuals();
        }

        private void RebuildVisuals()
        {
            if (Application.isBatchMode) return;
            var shader = Shader.Find("Hidden/Internal-Colored") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (shader != null)
            {
                lineMat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                lineMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                lineMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                lineMat.SetInt("_Cull", (int)CullMode.Off);
                lineMat.SetInt("_ZWrite", 0);
                lineMat.SetInt("_ZTest", (int)CompareFunction.Always);

                fillMat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                fillMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                fillMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                fillMat.SetInt("_Cull", (int)CullMode.Off);
                fillMat.SetInt("_ZWrite", 0);
            }

            var tri = NavMesh.CalculateTriangulation();
            cachedTriCount = tri.indices.Length;
            if (tri.vertices.Length > 0 && tri.indices.Length > 0)
            {
                navMeshVis = new Mesh { name = "RL_NavMeshDebug", hideFlags = HideFlags.HideAndDontSave };
                navMeshVis.indexFormat = tri.vertices.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                navMeshVis.vertices = tri.vertices;
                navMeshVis.triangles = tri.indices;
                var cols = new Color[tri.vertices.Length];
                for (int i = 0; i < cols.Length; i++)
                {
                    bool f2 = tri.vertices[i].y > 14.5f;
                    cols[i] = f2
                        ? new Color(0.28f, 0.42f, 0.68f, 0.50f)
                        : new Color(0.18f, 0.48f, 0.44f, 0.50f);
                }
                navMeshVis.colors = cols;
                navMeshVis.RecalculateNormals();
            }
        }

        private void CleanupVisuals()
        {
            if (navMeshVis != null) DestroyImmediate(navMeshVis);
            if (lineMat != null) DestroyImmediate(lineMat);
            if (fillMat != null) DestroyImmediate(fillMat);
            navMeshVis = null;
            lineMat = null;
            fillMat = null;
            sphereMesh = null;
            cubeMesh = null;
        }

        private void OnEndCameraRendering(ScriptableRenderContext context, Camera cam)
        {
            if (Application.isBatchMode || config == null || lineMat == null) return;
            if (cam.cameraType != CameraType.Game && cam.cameraType != CameraType.SceneView) return;

            if (navMeshVis == null) RebuildVisuals();

            GL.PushMatrix();
            GL.LoadProjectionMatrix(cam.projectionMatrix);
            GL.modelview = cam.worldToCameraMatrix;

            // 1. Vẽ bề mặt NavMesh (xanh ngọc = tầng trệt/sân, xanh lam = tầng 2)
            if (navMeshVis != null && fillMat != null)
            {
                fillMat.SetPass(0);
                Graphics.DrawMeshNow(navMeshVis, Matrix4x4.identity);
            }

            lineMat.SetPass(0);

            // 2. Vẽ khung collider tĩnh của tường/sàn (đơn giản bằng đường viền AABB gần mặt sàn)
            var cols = FindObjectsByType<BoxCollider>(FindObjectsSortMode.None);
            GL.Begin(GL.LINES);
            GL.Color(new Color(0.75f, 0.78f, 0.85f, 0.25f));
            for (int i = 0; i < cols.Length; i++)
            {
                var c = cols[i];
                if (c == null || c.isTrigger || !c.enabled) continue;
                var b = c.bounds;
                if (b.size.y < 1.2f || b.size.x > 40f || b.size.z > 40f) continue;
                DrawRectXZ(b.center, b.size.x, b.size.z, b.min.y + 0.2f);
            }
            GL.End();

            // 3. Vẽ vùng an toàn Nhà Hale (xanh lá sáng)
            var hb = config.HaleSafeBounds;
            GL.Begin(GL.LINES);
            GL.Color(new Color(0.20f, 0.95f, 0.40f, 0.95f));
            DrawRectXZ(hb.center, hb.size.x, hb.size.z, 11.2f);
            DrawRectXZ(hb.center, hb.size.x - 0.8f, hb.size.z - 0.8f, 11.2f);
            DrawCircleXZ(config.haleEntryPoint + Vector3.up * 0.5f, 1.4f, 16);
            GL.End();

            // 4. Vẽ điểm mốc (xanh cyan = tầng trệt, cam = tầng 2)
            if (config.waypoints != null)
            {
                GL.Begin(GL.LINES);
                for (int i = 0; i < config.waypoints.Length; i++)
                {
                    var wp = config.waypoints[i];
                    GL.Color(wp.floor == 0
                        ? new Color(0.15f, 0.90f, 1.00f, 0.95f)
                        : new Color(1.00f, 0.62f, 0.15f, 0.95f));
                    Vector3 p = wp.position + Vector3.up * 0.4f;
                    DrawCircleXZ(p, 0.75f, 12);
                    DrawCrossXZ(p, 0.45f);
                }
                GL.End();
            }

            // 5. Vẽ chỗ trốn (hình vuông vàng chanh)
            if (config.hidingSpots != null)
            {
                GL.Begin(GL.LINES);
                GL.Color(new Color(1.00f, 0.92f, 0.15f, 1.00f));
                for (int i = 0; i < config.hidingSpots.Length; i++)
                {
                    var h = config.hidingSpots[i];
                    DrawRectXZ(h.position, 1.5f, 1.5f, h.position.y + 0.5f);
                    GL.Vertex(h.position + Vector3.up * 0.5f);
                    GL.Vertex(h.outPosition + Vector3.up * 0.5f);
                }
                GL.End();
            }

            // 6. Vẽ cửa RLDoor (đỏ nếu khóa, xanh lam nhạt nếu mở được)
            var doors = FindObjectsByType<RLDoor>(FindObjectsSortMode.None);
            GL.Begin(GL.LINES);
            for (int i = 0; i < doors.Length; i++)
            {
                var d = doors[i];
                if (d == null) continue;
                GL.Color(d.IsLocked ? new Color(1f, 0.25f, 0.25f, 0.85f) : new Color(0.55f, 0.80f, 1f, 0.85f));
                DrawCrossXZ(d.transform.position + Vector3.up * 0.6f, 0.65f);
            }
            GL.End();

            // 7. Vẽ Bà Peake (đỏ rực + nón tầm nhìn + đường đích) và Bot (xanh lá rực + đường đích)
            if (peake != null)
            {
                Vector3 p = peake.transform.position + Vector3.up * 0.8f;
                GL.Begin(GL.LINES);
                GL.Color(peake.IsStunned ? Color.magenta : new Color(1.0f, 0.18f, 0.18f, 1.0f));
                DrawCircleXZ(p, 1.35f, 20);
                DrawCircleXZ(p, 0.70f, 16);
                // Nón tầm nhìn
                Vector3 fwd = peake.transform.forward; fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                fwd.Normalize();
                Vector3 left = Quaternion.Euler(0f, -55f, 0f) * fwd;
                Vector3 right = Quaternion.Euler(0f, 55f, 0f) * fwd;
                GL.Color(new Color(1.0f, 0.35f, 0.20f, 0.65f));
                GL.Vertex(p); GL.Vertex(p + left * 8f);
                GL.Vertex(p); GL.Vertex(p + right * 8f);
                GL.Vertex(p + left * 8f); GL.Vertex(p + right * 8f);
                // Đường tới đích hiện tại
                GL.Color(new Color(1.0f, 0.55f, 0.20f, 0.90f));
                GL.Vertex(p);
                GL.Vertex(peake.CurrentDestination + Vector3.up * 0.8f);
                GL.End();
            }

            if (bot != null)
            {
                Vector3 b = bot.transform.position + Vector3.up * 0.8f;
                GL.Begin(GL.LINES);
                GL.Color(bot.IsHiding ? Color.yellow : new Color(0.25f, 1.0f, 0.45f, 1.0f));
                DrawCircleXZ(b, 1.25f, 20);
                DrawCircleXZ(b, 0.55f, 14);
                GL.Color(new Color(0.45f, 1.0f, 0.65f, 0.85f));
                GL.Vertex(b);
                GL.Vertex(bot.CurrentDestination + Vector3.up * 0.8f);
                if (bot.IsShiningFlashlight)
                {
                    GL.Color(new Color(1.0f, 1.0f, 0.75f, 0.95f));
                    GL.Vertex(b);
                    GL.Vertex(b + bot.transform.forward * 8.5f);
                }
                GL.End();
            }

            GL.PopMatrix();
        }

        private static void DrawRectXZ(Vector3 center, float sx, float sz, float y)
        {
            float hx = sx * 0.5f, hz = sz * 0.5f;
            Vector3 p0 = new Vector3(center.x - hx, y, center.z - hz);
            Vector3 p1 = new Vector3(center.x + hx, y, center.z - hz);
            Vector3 p2 = new Vector3(center.x + hx, y, center.z + hz);
            Vector3 p3 = new Vector3(center.x - hx, y, center.z + hz);
            GL.Vertex(p0); GL.Vertex(p1);
            GL.Vertex(p1); GL.Vertex(p2);
            GL.Vertex(p2); GL.Vertex(p3);
            GL.Vertex(p3); GL.Vertex(p0);
        }

        private static void DrawCircleXZ(Vector3 center, float radius, int segs)
        {
            float step = Mathf.PI * 2f / segs;
            for (int i = 0; i < segs; i++)
            {
                float a0 = i * step, a1 = (i + 1) * step;
                GL.Vertex(center + new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius));
                GL.Vertex(center + new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius));
            }
        }

        private static void DrawCrossXZ(Vector3 center, float half)
        {
            GL.Vertex(center + new Vector3(-half, 0f, 0f));
            GL.Vertex(center + new Vector3(half, 0f, 0f));
            GL.Vertex(center + new Vector3(0f, 0f, -half));
            GL.Vertex(center + new Vector3(0f, 0f, half));
        }
    }
}
