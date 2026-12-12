using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Blackwood.EditorTools
{
    /// <summary>
    /// Dọn cây bụi + đá ngoài rừng của map gốc (nhóm Dense_Outer_Horror_Forest rải ngẫu nhiên, chồng chéo):
    /// - Toàn bộ hàng rào cắt tỉa (DecoBush) → bụi rậm tự nhiên (TreeCreator_Bush_A, ~15% cây non) trải theo dải cũ;
    ///   bụi trong sân có collider để vẫn chắn đường như hàng rào.
    /// - Cây lớn chiếm chỗ theo thân/cành thấp thật (cây TreeCreator mọc nghiêng) → bụi/đá không xuyên thân cây.
    /// - Đá: đặt sát đất (chìm 15% chiều cao), gỡ chồng với bụi/thân cây/đá khác, gom đá lẻ thành cụm 2–3 tảng.
    /// Chạy trong converter sau TrimPlayArea; hoặc menu cho scene đang mở (chỉ chạy một lần mỗi scene).
    /// </summary>
    public static class BlackwoodVegetationTidy
    {
        const string Nature = "Assets/ThirdParty/Flooded_Grounds/Prefabs/Nature/";
        const string RootName = "BW_Vegetation";
        const float CellSize = 0.5f;
        const float MaxOverlap = 0.10f;    // tối đa 10% hình chiếu được đè lên vật khác
        const float TreeBand = 4.5f;       // cây lớn chiếm chỗ theo phần thân/cành thấp hơn 4,5 m tính từ gốc
        const float RockSink = 0.15f;      // đá chìm 15% chiều cao
        const float LoneRockRadius = 6f;   // đá không có đá nào trong 6 m là đá lẻ
        // Sân người chơi đi được (khớp Bound_* trong BlackwoodVillaConverter.BuildExteriorBlockers)
        static readonly Rect Yard = Rect.MinMaxRect(42f, -26f, 124f, 50f);

        [MenuItem("Blackwood/Build/2c. Tidy Outer Vegetation (open scene)")]
        static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Đang Play: dừng Play trước khi dọn cây."); return; }
            Debug.Log(Run(null));
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }

        [MenuItem("Blackwood/Test/Vegetation Overlap Report")]
        static void MeasureMenu() => Debug.Log(Measure());

        // ------------------------------------------------------------------ dữ liệu
        static FootprintGrid grid;
        static HashSet<Collider> vegColliders;
        static System.Random rng;
        static GameObject bushPrefab, youngTreePrefab;
        static GameObject[] smallRockPrefabs;
        static Transform undergrowth, rockGroup;
        static int rockStaticFlags;

        public static string Run(Transform parent)
        {
            if (GameObject.Find(RootName) != null) return "Vegetation: đã dọn trước đó (" + RootName + " có sẵn) – bỏ qua.";
            bushPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Nature + "Trees/TreeCreator_Bush_A.prefab");
            youngTreePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Nature + "Trees/TreeCreator_Small_A.prefab");
            smallRockPrefabs = new[] { "CobbleRock_C", "CobbleRock_D", "CobbleRock_F" }
                .Select(n => AssetDatabase.LoadAssetAtPath<GameObject>(Nature + "Rocks/" + n + ".prefab")).ToArray();
            if (bushPrefab == null || youngTreePrefab == null || smallRockPrefabs.Any(p => p == null))
                return "Vegetation: thiếu prefab Flooded_Grounds – bỏ qua.";

            if (parent == null) { var conv = GameObject.Find("BW_Conversion"); parent = conv != null ? conv.transform : null; }
            var root = new GameObject(RootName).transform; root.SetParent(parent, false);
            undergrowth = new GameObject("Undergrowth").transform; undergrowth.SetParent(root, false);
            rockGroup = new GameObject("RockClusters").transform; rockGroup.SetParent(root, false);

            grid = new FootprintGrid(CellSize);
            rng = new System.Random(1977);
            Physics.SyncTransforms();

            var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var hedges = all.Where(IsHedge).ToList();
            var rocks = all.Where(IsRock).ToList();
            var bushes = all.Where(IsBush).ToList();
            var trees = all.Where(IsTree).ToList();
            vegColliders = new HashSet<Collider>();
            foreach (var t in hedges.Concat(rocks).Concat(bushes).Concat(trees))
                foreach (var c in t.GetComponentsInChildren<Collider>(true)) vegColliders.Add(c);
            rockStaticFlags = rocks.Count > 0 ? (int)GameObjectUtility.GetStaticEditorFlags(rocks[0].gameObject) : 0;

            // 1) Cây lớn: cố định, chiếm chỗ theo đúng thân + cành thấp (cây TreeCreator mọc nghiêng, gốc không trùng chỗ thân cắt ngang tầm bụi)
            foreach (var t in trees) grid.Add(TreeCells(t));

            // 2) Toàn bộ hàng rào cắt tỉa → thay bằng bụi rậm (không hợp với rừng hoang lẫn sân bỏ hoang)
            int replacedHedges = 0, bushesSpawned = 0, youngTrees = 0;
            var toReplace = new List<HashSet<long>>();
            foreach (var h in hedges.OrderBy(h => DistanceToYard(Center(h))))
            {
                toReplace.Add(MeshCells(h));
                RemoveObject(h.gameObject);
                replacedHedges++;
            }
            Physics.SyncTransforms();

            // 3) Bụi rậm có sẵn: dời ≤ 2 m cho khỏi chồng, không được thì bỏ
            int bushesRemoved = 0;
            foreach (var b in bushes)
            {
                var cells = grid.RasterCircle(XZ(b.position), 1.6f * b.lossyScale.x);
                var off = FindFreeOffset(cells, 4, null);
                if (off == null) { RemoveObject(b.gameObject); bushesRemoved++; continue; }
                b.position += new Vector3(off.Value.x * CellSize, 0f, off.Value.y * CellSize);
                grid.Add(FootprintGrid.Shift(cells, off.Value.x, off.Value.y));
            }

            // 4) Đá: tảng to trước
            int rocksSettled = 0, rocksMoved = 0, rocksRemoved = 0;
            var keptRocks = new List<Transform>();
            foreach (var r in rocks.OrderByDescending(r => MeshCells(r).Count))
            {
                if (Settle(r)) rocksSettled++;
                var cells = MeshCells(r);
                var off = FindFreeOffset(cells, 4, null);
                if (off == null) { RemoveObject(r.gameObject); rocksRemoved++; continue; }
                if (off.Value != Vector2Int.zero)
                {
                    r.position += new Vector3(off.Value.x * CellSize, 0f, off.Value.y * CellSize);
                    Settle(r); cells = MeshCells(r); rocksMoved++;
                }
                grid.Add(cells);
                keptRocks.Add(r);
            }

            // 5) Thay hàng rào trong rừng bằng bụi rậm trải theo dải hàng rào cũ
            foreach (var cells in toReplace)
            {
                int n = Mathf.Clamp(Mathf.RoundToInt(cells.Count * CellSize * CellSize / 22f), 2, 5);
                foreach (var p in grid.SpreadPoints(cells, n))
                {
                    int k = SpawnUndergrowth(p);
                    if (k > 0) bushesSpawned++;
                    if (k == 2) youngTrees++;
                }
            }

            // 6) Đá lẻ ngoài sân → cụm 2–3 tảng
            int companions = 0;
            foreach (var r in keptRocks.ToList())
            {
                if (r == null || Yard.Contains(XZ(r.position))) continue;
                if (keptRocks.Any(o => o != null && o != r && Vector3.Distance(o.position, r.position) < LoneRockRadius)) continue;
                int want = 1 + rng.Next(2);
                for (int i = 0; i < want; i++)
                {
                    var c = SpawnCompanion(r);
                    if (c != null) { keptRocks.Add(c); companions++; }
                }
            }

            Physics.SyncTransforms();
            return $"Vegetation: thay {replacedHedges} hàng rào bằng {bushesSpawned} bụi/cây non ({youngTrees} cây non); " +
                   $"bỏ {bushesRemoved} bụi cũ bị đè; đá: chỉnh độ cao {rocksSettled}, dời {rocksMoved}, bỏ {rocksRemoved}, thêm {companions} tảng gom cụm.";
        }

        // ------------------------------------------------------------------ gỡ chồng
        /// <summary>Tìm độ dời (theo ô) để hình chiếu chồng ≤ 10%: thử tại chỗ rồi 8 hướng xa dần tới maxCells×0,5 m.</summary>
        static Vector2Int? FindFreeOffset(HashSet<long> cells, int maxCells, System.Func<HashSet<long>, bool> extra)
        {
            if (Ok(cells, extra)) return Vector2Int.zero;
            var dirs = new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
                               new Vector2Int(1, 1), new Vector2Int(-1, 1), new Vector2Int(1, -1), new Vector2Int(-1, -1) };
            for (int d = 2; d <= maxCells; d += 2)
                foreach (var dir in dirs)
                {
                    var shifted = FootprintGrid.Shift(cells, dir.x * d, dir.y * d);
                    if (Ok(shifted, extra)) return dir * d;
                }
            return null;
        }

        static bool Ok(HashSet<long> cells, System.Func<HashSet<long>, bool> extra) =>
            grid.MaxPairOverlap(cells) <= MaxOverlap && (extra == null || extra(cells));

        // ------------------------------------------------------------------ bụi rậm + đá
        /// <summary>0 = không đặt được, 1 = bụi, 2 = cây non.</summary>
        static int SpawnUndergrowth(Vector2 p)
        {
            bool young = rng.NextDouble() < 0.15;
            float scale = young ? Range(0.8f, 1.1f) : Range(0.9f, 1.45f);
            float radius = young ? 0.7f * scale : 1.6f * scale;
            float yaw = Range(0f, 360f);
            for (int attempt = 0; attempt < 5; attempt++)
            {
                var q = p + Random2(attempt * 0.7f);
                if (!Probe(q, out float y, out float spread, out bool water) || water || spread > 0.5f) continue;
                var cells = grid.RasterCircle(q, radius);
                if (grid.MaxPairOverlap(cells) > MaxOverlap) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(young ? youngTreePrefab : bushPrefab, undergrowth.gameObject.scene);
                go.transform.SetParent(undergrowth, true);
                go.transform.SetPositionAndRotation(new Vector3(q.x, y - 0.05f, q.y), Quaternion.Euler(0f, yaw, 0f));
                go.transform.localScale = Vector3.one * scale;
                if (young)
                {
                    // Cây non: kiểm lại theo đúng thân/cành thấp như cây lớn
                    cells = TreeCells(go.transform);
                    if (grid.MaxPairOverlap(cells) > MaxOverlap) { Object.DestroyImmediate(go); continue; }
                }
                if (Yard.Contains(q))
                {
                    // Trong sân người chơi đi được: bụi/cây phải chắn như hàng rào cũ (NavMesh cũng né)
                    var col = go.AddComponent<CapsuleCollider>();
                    col.radius = young ? 0.35f : 1.1f; col.height = young ? 6f : 2.6f; col.center = new Vector3(0f, col.height * 0.5f, 0f);
                }
                grid.Add(cells);
                return young ? 2 : 1;
            }
            return 0;
        }

        static Transform SpawnCompanion(Transform anchor)
        {
            var prefab = smallRockPrefabs[rng.Next(smallRockPrefabs.Length)];
            float scale = Range(0.6f, 1.0f);
            var b = Bounds(anchor);
            float baseDist = Mathf.Max(b.extents.x, b.extents.z);
            for (int attempt = 0; attempt < 6; attempt++)
            {
                float ang = Range(0f, Mathf.PI * 2f), dist = baseDist + Range(0.6f, 1.6f);
                var q = XZ(anchor.position) + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist;
                if (!Probe(q, out float y, out float spread, out bool water) || water || spread > 0.5f) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, rockGroup.gameObject.scene);
                go.transform.SetParent(rockGroup, true);
                go.transform.SetPositionAndRotation(new Vector3(q.x, y, q.y), Quaternion.Euler(Range(-8f, 8f), Range(0f, 360f), Range(-8f, 8f)));
                go.transform.localScale = Vector3.one * scale;
                GameObjectUtility.SetStaticEditorFlags(go, (StaticEditorFlags)rockStaticFlags);
                Settle(go.transform);
                var cells = MeshCells(go.transform);
                if (grid.MaxPairOverlap(cells) > MaxOverlap) { Object.DestroyImmediate(go); continue; }
                grid.Add(cells);
                return go.transform;
            }
            return null;
        }

        /// <summary>Đặt đá sát đất: đáy thấp hơn mặt đất thấp nhất dưới hình chiếu 15% chiều cao. Trả true nếu có dời.</summary>
        static bool Settle(Transform r)
        {
            var b = Bounds(r);
            float ground = float.MaxValue;
            foreach (var p in new[] { new Vector2(b.center.x, b.center.z), new Vector2(b.min.x, b.min.z), new Vector2(b.max.x, b.min.z), new Vector2(b.min.x, b.max.z), new Vector2(b.max.x, b.max.z) })
            {
                if (!Probe(p, out float y, out float spread, out bool water) || water || spread > 0.5f) return false; // đá trên bậc/thềm/nước: để nguyên
                ground = Mathf.Min(ground, y);
            }
            float dy = ground - RockSink * b.size.y - b.min.y;
            if (Mathf.Abs(dy) < 0.05f) return false;
            r.position += Vector3.up * dy;
            Physics.SyncTransforms();
            return true;
        }

        // ------------------------------------------------------------------ dò mặt đất
        /// <summary>Bắn tia từ trên xuống, bỏ qua cây/đá/biên vô hình. y = mặt cao nhất; spread = cao nhất − thấp nhất (lớn = có vật đè).</summary>
        static bool Probe(Vector2 p, out float y, out float spread, out bool water)
        {
            y = 0f; spread = 0f; water = false;
            var ys = new List<float>();
            foreach (var h in Physics.RaycastAll(new Vector3(p.x, 300f, p.y), Vector3.down, 600f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (vegColliders.Contains(h.collider)) continue;
                string n = h.collider.name;
                if (n.StartsWith("Bound_") || n.StartsWith("Block_")) continue;
                string ln = n.ToLowerInvariant();
                if (ln.Contains("river") || ln.Contains("lake") || ln.Contains("water") || ln.Contains("pond")) { water = true; continue; }
                ys.Add(h.point.y);
            }
            if (ys.Count == 0) return false;
            float hi = ys.Max(), lo = hi;
            // Chỉ xét các mặt trong 3 m dưới mặt cao nhất: trần/sàn tầng hầm cũ (MapDuoiLongDat) nằm sâu hơn, không tính là "vật đè"
            foreach (var v in ys) if (v >= hi - 3f) lo = Mathf.Min(lo, v);
            y = hi; spread = hi - lo;
            return true;
        }

        // ------------------------------------------------------------------ phân loại
        static bool IsHedge(Transform t)
        {
            if (!t.name.StartsWith("DecoBush_")) return false;
            var mf = t.GetComponent<MeshFilter>();
            return mf != null && mf.sharedMesh != null && mf.sharedMesh.name.StartsWith("DecoBush");
        }

        static bool IsRock(Transform t) => t.name.StartsWith("CobbleRock_") && t.GetComponent<LODGroup>() != null;
        static bool IsBush(Transform t) => t.name.StartsWith("TreeCreator_Bush") && t.GetComponent<MeshRenderer>() != null;

        static bool IsTree(Transform t)
        {
            if (IsBush(t)) return false;
            if (t.GetComponent<Tree>() != null) return true;
            return t.GetComponent<LODGroup>() != null && t.name.ToLowerInvariant().Contains("tree");
        }

        // ------------------------------------------------------------------ hình học
        /// <summary>Hình chiếu của các tam giác thân/cành nằm trong dải 0..TreeBand m tính từ gốc cây.</summary>
        static HashSet<long> TreeCells(Transform t)
        {
            var cells = new HashSet<long>();
            float y0 = t.position.y - 0.5f, y1 = t.position.y + TreeBand;
            foreach (var mf in t.GetComponentsInChildren<MeshFilter>())
            {
                var m = mf.sharedMesh; if (m == null) continue;
                var M = mf.transform.localToWorldMatrix;
                var v = m.vertices; for (int i = 0; i < v.Length; i++) v[i] = M.MultiplyPoint3x4(v[i]);
                var tris = m.triangles; var band = new List<int>();
                for (int k = 0; k + 2 < tris.Length; k += 3)
                {
                    float lo = Mathf.Min(v[tris[k]].y, Mathf.Min(v[tris[k + 1]].y, v[tris[k + 2]].y));
                    float hi = Mathf.Max(v[tris[k]].y, Mathf.Max(v[tris[k + 1]].y, v[tris[k + 2]].y));
                    if (hi >= y0 && lo <= y1) { band.Add(tris[k]); band.Add(tris[k + 1]); band.Add(tris[k + 2]); }
                }
                cells.UnionWith(grid.RasterTriangles(v, band));
            }
            if (cells.Count == 0) cells = grid.RasterCircle(XZ(t.position), 0.6f * t.lossyScale.x);
            return cells;
        }

        static HashSet<long> MeshCells(Transform t)
        {
            var filters = t.GetComponentsInChildren<MeshFilter>();
            var lod0 = filters.Where(f => f.sharedMesh != null && f.name.Contains("LOD0")).ToArray();
            var use = lod0.Length > 0 ? lod0 : filters.Where(f => f.sharedMesh != null && !f.name.Contains("LOD")).ToArray();
            if (use.Length == 0) use = filters.Where(f => f.sharedMesh != null).Take(1).ToArray();
            var cells = new HashSet<long>();
            foreach (var mf in use)
            {
                var m = mf.sharedMesh; var M = mf.transform.localToWorldMatrix;
                var v = m.vertices; for (int i = 0; i < v.Length; i++) v[i] = M.MultiplyPoint3x4(v[i]);
                cells.UnionWith(grid.RasterTriangles(v, m.triangles));
            }
            return cells;
        }

        static Bounds Bounds(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static Vector3 Center(Transform t) => Bounds(t).center;
        static Vector2 XZ(Vector3 v) => new Vector2(v.x, v.z);

        static float DistanceToYard(Vector3 p)
        {
            float dx = Mathf.Max(Yard.xMin - p.x, 0f, p.x - Yard.xMax);
            float dz = Mathf.Max(Yard.yMin - p.z, 0f, p.z - Yard.yMax);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        static float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        static Vector2 Random2(float r) { float a = Range(0f, Mathf.PI * 2f); return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * (float)rng.NextDouble(); }

        static void RemoveObject(GameObject g)
        {
            // Phần con bên trong prefab instance không xóa được → ẩn
            if (PrefabUtility.IsPartOfPrefabInstance(g) && !PrefabUtility.IsOutermostPrefabInstanceRoot(g)) g.SetActive(false);
            else Object.DestroyImmediate(g);
        }

        // ------------------------------------------------------------------ đo kiểm
        /// <summary>Số cặp vật (hàng rào/đá/bụi) chồng nhau &gt; 10% hình chiếu + đá lơ lửng/lún.</summary>
        public static string Measure()
        {
            grid = new FootprintGrid(CellSize);
            vegColliders = new HashSet<Collider>();
            Physics.SyncTransforms();
            var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var items = all.Where(t => IsHedge(t) || IsRock(t) || IsBush(t) || IsTree(t)).ToList();
            foreach (var t in items)
                foreach (var c in t.GetComponentsInChildren<Collider>(true)) vegColliders.Add(c);
            var cells = items.Select(t => IsBush(t) ? grid.RasterCircle(XZ(t.position), 1.6f * t.lossyScale.x) : IsTree(t) ? TreeCells(t) : MeshCells(t)).ToList();
            var isTree = items.Select(IsTree).ToArray();
            var owner = new Dictionary<long, List<int>>();
            for (int i = 0; i < cells.Count; i++)
                foreach (var k in cells[i]) { if (!owner.TryGetValue(k, out var l)) owner[k] = l = new List<int>(); l.Add(i); }
            var pair = new Dictionary<long, int>();
            foreach (var l in owner.Values)
                for (int a = 0; a < l.Count; a++) for (int b = a + 1; b < l.Count; b++) { long pk = ((long)l[a] << 20) | (long)l[b]; pair.TryGetValue(pk, out int n); pair[pk] = n + 1; }
            int bad = 0;
            foreach (var kv in pair)
            {
                int a = (int)(kv.Key >> 20), b = (int)(kv.Key & 0xFFFFF);
                if (isTree[a] && isTree[b]) continue; // cây lớn mọc sát nhau là chuyện của map gốc
                if ((float)kv.Value / Mathf.Min(cells[a].Count, cells[b].Count) > MaxOverlap) bad++;
            }
            int floating = 0, sunk = 0;
            foreach (var r in items.Where(IsRock))
            {
                var bb = Bounds(r);
                if (!Probe(XZ(bb.center), out float y, out float spread, out bool water) || water || spread > 0.5f) continue;
                if (bb.min.y - y > 0.3f) floating++;
                else if (y - bb.min.y > bb.size.y * 0.6f) sunk++;
            }
            return $"Vegetation report: {items.Count(IsHedge)} hàng rào, {items.Count(IsRock)} đá, {items.Count(IsBush)} bụi, {isTree.Count(x => x)} cây; cặp chồng >10% (trừ cây–cây): {bad}; đá lơ lửng: {floating}, lún sâu: {sunk}";
        }
    }
}
