using System.Collections.Generic;
using UnityEngine;

namespace Blackwood.EditorTools
{
    /// <summary>
    /// Lưới chiếm chỗ nhìn từ trên xuống (mặt phẳng XZ) để xếp cây bụi/đá không chồng lên nhau.
    /// Thuần C#, không phụ thuộc scene → test được.
    /// </summary>
    public sealed class FootprintGrid
    {
        public readonly float Cell;
        // ô → vật chiếm đầu tiên; vật → số ô (để so độ chồng theo vật nhỏ hơn trong cặp)
        readonly Dictionary<long, int> occupied = new Dictionary<long, int>();
        readonly Dictionary<int, int> sizes = new Dictionary<int, int>();
        int nextId;

        public FootprintGrid(float cell) { Cell = cell; }

        public int Count => occupied.Count;

        public static long Key(int x, int z) => ((long)x << 32) | (uint)z;
        public static int KeyX(long k) => (int)(k >> 32);
        public static int KeyZ(long k) => (int)(uint)(k & 0xFFFFFFFFL);

        /// <summary>Các ô có tâm nằm trong hình chiếu của tam giác (đỉnh đã ở tọa độ thế giới).</summary>
        public HashSet<long> RasterTriangles(IList<Vector3> verts, IList<int> tris)
        {
            var cells = new HashSet<long>();
            for (int k = 0; k + 2 < tris.Count; k += 3)
            {
                Vector2 a = XZ(verts[tris[k]]), b = XZ(verts[tris[k + 1]]), c = XZ(verts[tris[k + 2]]);
                int x0 = Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) / Cell), x1 = Mathf.FloorToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) / Cell);
                int z0 = Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)) / Cell), z1 = Mathf.FloorToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y)) / Cell);
                for (int x = x0; x <= x1; x++)
                    for (int z = z0; z <= z1; z++)
                        if (Inside(new Vector2((x + 0.5f) * Cell, (z + 0.5f) * Cell), a, b, c)) cells.Add(Key(x, z));
            }
            return cells;
        }

        /// <summary>Các ô có tâm nằm trong hình tròn (tâm XZ, bán kính mét).</summary>
        public HashSet<long> RasterCircle(Vector2 center, float radius)
        {
            var cells = new HashSet<long>();
            int x0 = Mathf.FloorToInt((center.x - radius) / Cell), x1 = Mathf.FloorToInt((center.x + radius) / Cell);
            int z0 = Mathf.FloorToInt((center.y - radius) / Cell), z1 = Mathf.FloorToInt((center.y + radius) / Cell);
            float r2 = radius * radius;
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                {
                    var p = new Vector2((x + 0.5f) * Cell, (z + 0.5f) * Cell);
                    if ((p - center).sqrMagnitude <= r2) cells.Add(Key(x, z));
                }
            if (cells.Count == 0) cells.Add(Key(Mathf.FloorToInt(center.x / Cell), Mathf.FloorToInt(center.y / Cell)));
            return cells;
        }

        /// <summary>Dời cả bộ ô đi (dx, dz) ô.</summary>
        public static HashSet<long> Shift(HashSet<long> cells, int dx, int dz)
        {
            var r = new HashSet<long>();
            foreach (var k in cells) r.Add(Key(KeyX(k) + dx, KeyZ(k) + dz));
            return r;
        }

        /// <summary>Tỉ lệ ô của vật này đã bị vật khác chiếm (0..1).</summary>
        public float OverlapFraction(HashSet<long> cells)
        {
            if (cells == null || cells.Count == 0) return 0f;
            int hit = 0;
            foreach (var k in cells) if (occupied.ContainsKey(k)) hit++;
            return (float)hit / cells.Count;
        }

        /// <summary>
        /// Độ chồng lớn nhất với từng vật đã đặt, tính theo vật nhỏ hơn trong cặp (0..1).
        /// Bụi lớn đè hết một tảng đá nhỏ = 100%, dù chỉ chiếm vài % diện tích bụi.
        /// </summary>
        public float MaxPairOverlap(HashSet<long> cells)
        {
            if (cells == null || cells.Count == 0) return 0f;
            var shared = new Dictionary<int, int>();
            foreach (var k in cells)
                if (occupied.TryGetValue(k, out int id)) { shared.TryGetValue(id, out int n); shared[id] = n + 1; }
            float worst = 0f;
            foreach (var kv in shared)
                worst = Mathf.Max(worst, (float)kv.Value / Mathf.Min(cells.Count, Mathf.Max(1, sizes[kv.Key])));
            return worst;
        }

        /// <summary>Đặt một vật vào lưới; trả id của vật.</summary>
        public int Add(HashSet<long> cells)
        {
            int id = nextId++;
            sizes[id] = cells.Count;
            foreach (var k in cells) if (!occupied.ContainsKey(k)) occupied[k] = id;
            return id;
        }

        public void Remove(HashSet<long> cells) { foreach (var k in cells) occupied.Remove(k); }

        public Vector2 CellCenter(long k) => new Vector2((KeyX(k) + 0.5f) * Cell, (KeyZ(k) + 0.5f) * Cell);

        /// <summary>Chọn n ô trải đều nhất trong bộ ô (farthest-point sampling, ô đầu gần trọng tâm).</summary>
        public List<Vector2> SpreadPoints(HashSet<long> cells, int n)
        {
            var pts = new List<Vector2>(cells.Count);
            var centroid = Vector2.zero;
            foreach (var k in cells) { var p = CellCenter(k); pts.Add(p); centroid += p; }
            var picked = new List<Vector2>();
            if (pts.Count == 0 || n <= 0) return picked;
            centroid /= pts.Count;
            var minD = new float[pts.Count];
            int first = 0; float best = float.MaxValue;
            for (int i = 0; i < pts.Count; i++) { float d = (pts[i] - centroid).sqrMagnitude; if (d < best) { best = d; first = i; } }
            picked.Add(pts[first]);
            for (int i = 0; i < pts.Count; i++) minD[i] = (pts[i] - pts[first]).sqrMagnitude;
            while (picked.Count < n)
            {
                int far = -1; float fd = 0f;
                for (int i = 0; i < pts.Count; i++) if (minD[i] > fd) { fd = minD[i]; far = i; }
                if (far < 0) break;
                picked.Add(pts[far]);
                for (int i = 0; i < pts.Count; i++) minD[i] = Mathf.Min(minD[i], (pts[i] - pts[far]).sqrMagnitude);
            }
            return picked;
        }

        static Vector2 XZ(Vector3 v) => new Vector2(v.x, v.z);

        static bool Inside(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }
    }
}
