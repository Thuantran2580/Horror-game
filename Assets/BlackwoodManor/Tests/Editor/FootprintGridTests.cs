using System.Collections.Generic;
using Blackwood.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace Blackwood.Tests
{
    /// <summary>Lưới chiếm chỗ dùng để xếp cây bụi/đá ngoài rừng không chồng lên nhau.</summary>
    public class FootprintGridTests
    {
        [Test]
        public void KeyRoundTripsNegativeCoordinates()
        {
            foreach (var (x, z) in new[] { (0, 0), (-3, 7), (12, -40), (-200, -1) })
            {
                long k = FootprintGrid.Key(x, z);
                Assert.AreEqual(x, FootprintGrid.KeyX(k));
                Assert.AreEqual(z, FootprintGrid.KeyZ(k));
            }
        }

        [Test]
        public void SquareFromTwoTrianglesCoversItsArea()
        {
            var g = new FootprintGrid(0.5f);
            var v = new List<Vector3> { new Vector3(0, 0, 0), new Vector3(2, 0, 0), new Vector3(2, 0, 2), new Vector3(0, 0, 2) };
            var cells = g.RasterTriangles(v, new[] { 0, 1, 2, 0, 2, 3 });
            Assert.AreEqual(16, cells.Count, "2×2 m ở ô 0,5 m = 16 ô");
        }

        [Test]
        public void OverlapFractionCountsSharedCells()
        {
            var g = new FootprintGrid(0.5f);
            var a = g.RasterCircle(Vector2.zero, 2f);
            g.Add(a);
            Assert.AreEqual(1f, g.OverlapFraction(a), 1e-4f);
            Assert.AreEqual(0f, g.OverlapFraction(g.RasterCircle(new Vector2(10f, 0f), 2f)), 1e-4f);
            float half = g.OverlapFraction(g.RasterCircle(new Vector2(2f, 0f), 2f));
            Assert.That(half, Is.InRange(0.2f, 0.6f), "hai đường tròn lệch nhau một bán kính chồng một phần");
            g.Remove(a);
            Assert.AreEqual(0, g.Count);
        }

        [Test]
        public void PairOverlapUsesSmallerObject()
        {
            var g = new FootprintGrid(0.5f);
            g.Add(g.RasterCircle(Vector2.zero, 0.5f));                 // tảng đá nhỏ
            var bush = g.RasterCircle(new Vector2(1.5f, 0f), 2f);      // bụi lớn đè lên đá
            Assert.Less(g.OverlapFraction(bush), 0.15f, "chỉ vài % diện tích bụi");
            Assert.Greater(g.MaxPairOverlap(bush), 0.9f, "nhưng gần như phủ kín tảng đá");
            Assert.AreEqual(0f, g.MaxPairOverlap(g.RasterCircle(new Vector2(6f, 0f), 2f)), 1e-4f);
        }

        [Test]
        public void ShiftMovesFootprintOutOfOverlap()
        {
            var g = new FootprintGrid(0.5f);
            var a = g.RasterCircle(Vector2.zero, 1.5f);
            g.Add(a);
            var moved = FootprintGrid.Shift(a, 8, 0); // 4 m
            Assert.AreEqual(a.Count, moved.Count);
            Assert.AreEqual(0f, g.OverlapFraction(moved), 1e-4f);
        }

        [Test]
        public void SpreadPointsAreFarApart()
        {
            var g = new FootprintGrid(0.5f);
            var v = new List<Vector3> { new Vector3(0, 0, 0), new Vector3(10, 0, 0), new Vector3(10, 0, 1), new Vector3(0, 0, 1) };
            var cells = g.RasterTriangles(v, new[] { 0, 1, 2, 0, 2, 3 });
            var pts = g.SpreadPoints(cells, 3);
            Assert.AreEqual(3, pts.Count);
            for (int i = 0; i < pts.Count; i++)
                for (int j = i + 1; j < pts.Count; j++)
                    Assert.Greater(Vector2.Distance(pts[i], pts[j]), 3f, "điểm trải dọc dải 10 m");
        }
    }
}
