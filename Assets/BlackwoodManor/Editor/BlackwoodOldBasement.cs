using System.Collections.Generic;
using Blackwood.Interaction;
using UnityEditor;
using UnityEngine;
using GB = Blackwood.EditorTools.BlackwoodGreyboxBuilder;

namespace Blackwood.EditorTools
{
    /// <summary>
    /// Lối xuống tầng hầm cũ của map gốc (Map/MapDuoiLongDat, dưới sân phía nam), dựng lại mỗi lần chạy converter.
    /// Trước đây phần này chỉ được sửa tay trong BW_Main (Antigravity, 2026-12-01) nên lệnh Convert sẽ xóa mất; số liệu dưới đây
    /// chép đúng trạng thái cuối đã kiểm thử đi bộ trọn vòng: Sân → cổng Nam → hiên Villa 2 → cầu thang B_1/B_2 → MainDoor →
    /// tầng 1 → tầng hầm → Morgue → 2 cầu thang lên tầng 2 → về Sân.
    /// Gọi sau BuildStairRamps, trước BakeNavMesh (dốc vô hình cần có trước khi bake) và trước vòng bỏ cờ Static cho cửa.
    /// </summary>
    public static class BlackwoodOldBasement
    {
        const string FG = "Assets/ThirdParty/Flooded_Grounds/";
        const string MatStruct2 = FG + "Content/Materials/BLD_Structures2.mat";
        const string MatVilla2 = FG + "Content/Materials/BLD_Villa2.mat";

        static Transform group;

        public static string Build(Transform root)
        {
            var map = GameObject.Find("Map");
            var villa2 = GameObject.Find("Map/Pref_Villa2_C");
            var duoi = GameObject.Find("Map/MapDuoiLongDat");
            if (map == null || villa2 == null || duoi == null)
                return $"Old basement: bỏ qua (Map={map != null} Villa2={villa2 != null} MapDuoiLongDat={duoi != null})";

            // Trong map gốc MapDuoiLongDat là một prefab instance riêng: Unity cấm đổi cha bên trong (bọc bản lề cửa, gắn kính vào cánh).
            // Tách hẳn nó ra (chỉ riêng gốc này, không đụng Map) — giống bản sao thường đã kiểm thử trong BW_Main.
            if (PrefabUtility.GetOutermostPrefabInstanceRoot(duoi) == duoi)
                PrefabUtility.UnpackPrefabInstance(duoi, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            var old = root.Find("BW_SouthBasementAccess");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            group = new GameObject("BW_SouthBasementAccess").transform;
            group.SetParent(root, false);

            int removed = SouthGate(map.transform);
            removed += Villa2(villa2.transform);
            Ramps();
            MoveLake();
            int doors = WireVilla2Doors() + WireAsylumDoors(duoi.transform);
            int lights = Lights(duoi.transform);
            return $"Old basement access: {group.childCount} vật dựng, gỡ {removed} vật chắn, nối {doors} cánh cửa, {lights} đèn tầng hầm";
        }

        // ---------------------------------------------------------------- helpers
        static Quaternion Q(float x, float y, float z, float w) => new Quaternion(x, y, z, w);

        /// <summary>Khối hộp: mat = null → dốc vô hình (chỉ collider); collider = false → chỉ để nhìn.</summary>
        static GameObject Box(string name, Vector3 pos, Quaternion rot, Vector3 scale, string mat, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(group, false);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = scale;
            if (mat == null) Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
            else go.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(mat);
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.isStatic = true;
            return go;
        }

        static GameObject Prefab(string name, string path, Vector3 pos, Quaternion rot, Vector3 scale, bool colliders, bool isStatic = true)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (pf == null) { Debug.LogWarning("[OldBasement] thiếu prefab " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, group);
            go.name = name;
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = scale;
            if (!colliders) foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            go.isStatic = isStatic;
            return go;
        }

        static void CollidersOff(Transform t)
        {
            if (t == null) return;
            foreach (var c in t.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        }

        static void EnsureUnpacked(Transform t)
        {
            if (t == null) return;
            var pRoot = PrefabUtility.GetOutermostPrefabInstanceRoot(t.gameObject);
            if (pRoot != null)
                PrefabUtility.UnpackPrefabInstance(pRoot, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        }

        // ---------------------------------------------------------------- cổng Nam (hàng rào z = -35)
        static int SouthGate(Transform map)
        {
            // Mở hàng rào giữa hai cột x = 80 và 86.5 (đoạn Mid_C ở x≈79.75)
            var cut = new List<GameObject>();
            foreach (Transform ch in map)
                if (ch.name.Contains("Struct_Fence1_Mid_C") && Mathf.Abs(ch.position.x - 79.75f) < 0.8f && Mathf.Abs(ch.position.z + 35.01f) < 0.8f)
                    cut.Add(ch.gameObject);
            foreach (var g in cut) Object.DestroyImmediate(g);

            // Hai cánh cổng sắt mở hé (không collider: lối giữa x 81–85.2 thông)
            const string gate = FG + "Prefabs/Buildings/Structures1/Struct_Fence1_Gate_A_Door_DM.prefab";
            Prefab("SouthGate_LeafL", gate, new Vector3(80.6f, 10.69f, -35.15f), Q(0, 0.7372773f, 0, -0.6755902f), Vector3.one, false, false);
            Prefab("SouthGate_LeafR", gate, new Vector3(85.9f, 10.69f, -35.15f), Q(0, 0.7372773f, 0, 0.6755902f), Vector3.one, false, false);
            // Bậc đá hai bên lề đường (chỉ hình; dốc vô hình lo va chạm vì lề cao 0.69 m > stepOffset 0.3)
            Box("SouthGate_StepN1", new Vector3(83.25f, 10.12f, -32.35f), Quaternion.identity, new Vector3(5.4f, 0.24f, 0.9f), MatStruct2, false);
            Box("SouthGate_StepN2", new Vector3(83.25f, 10.35f, -32.75f), Quaternion.identity, new Vector3(5.4f, 0.48f, 0.7f), MatStruct2, false);
            Box("SouthGate_StepS1", new Vector3(83.25f, 10.12f, -39.65f), Quaternion.identity, new Vector3(5.4f, 0.24f, 0.9f), MatStruct2, false);
            Box("SouthGate_StepS2", new Vector3(83.25f, 10.35f, -39.25f), Quaternion.identity, new Vector3(5.4f, 0.48f, 0.7f), MatStruct2, false);
            Box("SouthGate_RampN", new Vector3(83.25f, 10.2822113f, -32.5309448f), Q(0, 0.973903358f, 0.226963028f, 0), new Vector3(5.6f, 0.14f, 1.81080222f), null);
            Box("SouthGate_RampS", new Vector3(83.25f, 10.2822113f, -39.4690552f), Q(-0.226963028f, 0, 0, 0.973903358f), new Vector3(5.6f, 0.14f, 1.81080222f), null);
            return cut.Count;
        }

        // ---------------------------------------------------------------- Villa 2 (hiên trước + lỗ cầu thang xuống hầm)
        static int Villa2(Transform v2)
        {
            EnsureUnpacked(v2);
            int removed = 0;
            // Lan can chắn lối vào hiên + vách chắn đầu cầu thang + tấm sàn 8x8 che kín lỗ cầu thang
            foreach (var n in new[] { "Villa2_Deco_Handrail1_Mid_A (50)", "Villa2_Deco_Handrail1_Mid_A (51)", "Villa2_Wall_Mid_E_1", "Villa2_Floor_Mid_A_4x (2)" })
            {
                var t = v2.Find(n);
                if (t != null) { Object.DestroyImmediate(t.gameObject); removed++; }
            }
            const string floor = FG + "Prefabs/Buildings/Villa2/Villa2_Floor_Mid_A.prefab";
            var tileRot = Q(0, -0.714382231f, 0, 0.6997557f);
            Prefab("Villa2_PorticoFloor_Villa2_Floor_Mid_A (4)", floor, new Vector3(85.69491f, 10.4850941f, -55.0574646f), tileRot, Vector3.one, true);
            Prefab("Villa2_PorticoFloor_Villa2_Floor_Mid_A (6)", floor, new Vector3(89.69405f, 10.4850941f, -54.97473f), tileRot, Vector3.one, true);
            Prefab("Villa2_PorticoStairs", FG + "Prefabs/Buildings/Villa1/Villa1_Base_Stairs_A.prefab",
                   new Vector3(89.5179f, 9.98f, -51.1492348f), Quaternion.identity, new Vector3(1.1f, 0.56f, 0.9f), false);
            Box("Villa2_PorticoRamp", new Vector3(89.5f, 10.167f, -50.292778f), Q(0, 0.993730068f, 0.11180561f, 0), new Vector3(4.8f, 0.16f, 2.45512819f), null);
            // 3 tấm 4x4 thay tấm 8x8, chừa góc tây nam (x 70–74, z -83.5..-79.5) làm lỗ cầu thang B_1
            Prefab("Villa2_StairPatchTile_0", floor, new Vector3(74.11f, 10.49f, -83.46f), tileRot, Vector3.one, true);
            Prefab("Villa2_StairPatchTile_1", floor, new Vector3(70.03f, 10.49f, -79.38f), tileRot, Vector3.one, true);
            Prefab("Villa2_StairPatchTile_2", floor, new Vector3(74.03f, 10.49f, -79.38f), tileRot, Vector3.one, true);
            Prefab("Villa2_StairGuardRail", FG + "Prefabs/Buildings/Villa2/Villa2_Deco_Handrail1_Mid_A.prefab",
                   new Vector3(74.1f, 10.49f, -79.44999f), Q(0, 0.7071068f, 0, -0.7071068f), Vector3.one, true);

            // Cầu thang B_2: thu ngắn để chân thang chạm chiếu nghỉ trước khung cửa HallDownstair (đầu 2 m không vướng trần cửa)
            var b2 = v2.Find("Villa2_IntStairs_B_2");
            if (b2 != null)
            {
                b2.localPosition = new Vector3(-23.44591f, -5.56028557f, 29.7206783f);
                b2.localScale = new Vector3(0.89f, 0.827f, 0.81f);
            }
            // Bậc gốc của B_1/B_2 có gờ 0.4 m (> stepOffset 0.3): tắt va chạm bậc, đi bằng dốc vô hình
            CollidersOff(b2);
            CollidersOff(v2.Find("Villa2_IntStairs_B_1"));
            return removed;
        }

        // ---------------------------------------------------------------- dốc vô hình, chiếu nghỉ, trần tiền sảnh hầm
        static void Ramps()
        {
            Box("Villa2_Ramp_B1", new Vector3(72.2f, 8.048489f, -83.03341f), Q(0.246237874f, 0, 0, 0.969209433f), new Vector3(3.2f, 0.14f, 10.0144119f), null);
            Box("Villa2_Ramp_B2", new Vector3(77.3267059f, 3.27173424f, -76.88f), Q(0.204714954f, 0.6768248f, -0.204714954f, 0.676824868f), new Vector3(2.64f, 0.14f, 8.732922f), null);
            Box("Villa2_BasementLanding", new Vector3(81.27817f, 0.76f, -76.88f), Quaternion.identity, new Vector3(1.72366333f, 0.3f, 2.8f), MatStruct2);
            Box("Villa2_BasementVestibuleCeiling", new Vector3(81.24f, 4.64f, -76.85f), Quaternion.identity, new Vector3(2.88f, 0.3f, 4.4f), MatVilla2);
            // Bịt kín khoảng hở phía trên trần tiền sảnh (y 4.78..10.50) để không nhìn xuyên sang phòng Surgery/HallUpstair,
            // và bịt khe đỉnh/hai bên khung cửa MainDoor (y 3.75..4.61, z -79.09..-78.01 & -75.92..-74.64).
            const string matWoodDark = "Assets/BlackwoodManor/Materials/M0/M_BW_M0_WoodDark.mat";
            Box("Villa2_StairwellEastBulkhead", new Vector3(80.05f, 7.64f, -76.85f), Quaternion.identity, new Vector3(0.30f, 5.72f, 4.40f), matWoodDark);
            Box("Villa2_MainDoorHeaderSeal", new Vector3(82.45f, 4.18f, -76.85f), Quaternion.identity, new Vector3(0.30f, 0.86f, 4.40f), matWoodDark);
            Box("Villa2_MainDoorJambS", new Vector3(82.45f, 2.35f, -78.55f), Quaternion.identity, new Vector3(0.30f, 3.20f, 1.08f), matWoodDark);
            Box("Villa2_MainDoorJambN", new Vector3(82.45f, 2.35f, -75.28f), Quaternion.identity, new Vector3(0.30f, 3.20f, 1.28f), matWoodDark);
            // Cầu thang của tòa Asylum (MapDuoiLongDat): xuống Basement + hai cầu thang chính lên 2ndFloor
            Box("Asylum_StairRamp_Basement", new Vector3(86.03411f, -1.07612824f, -94.1f), Q(0.17800273f, -0.6843355f, 0.17800273f, 0.6843355f), new Vector3(2.7f, 0.14f, 8.151419f), null);
            Box("Asylum_StairRamp_MainR", new Vector3(100f, 2.74848032f, -87.0333939f), Q(0.246116415f, 0, 0, 0.9692403f), new Vector3(2.6f, 0.14f, 7.964923f), null);
            Box("Asylum_StairRamp_MainL", new Vector3(100.25f, 2.74848032f, -67.4666061f), Q(0, 0.9692403f, -0.246116415f, 0), new Vector3(2.6f, 0.14f, 7.964923f), null);
        }

        // Hồ South_Spooky_Lake cắt ngang cầu thang Villa 2 và tầng hầm: dời hẳn về phía nam (z ≤ -112)
        static void MoveLake()
        {
            var lake = GameObject.Find("Map/_OuterEnvironment_ForestAndWater/Surrounding_Lakes_And_Rivers/South_Spooky_Lake");
            if (lake == null) return;
            lake.transform.position = new Vector3(85.75f, 9.4f, -138f);
            lake.transform.localScale = new Vector3(35f, 1f, 5.2f);
        }

        // ---------------------------------------------------------------- cửa
        static AudioClip open, close, locked;

        static DoorInteractable Wire(GameObject go, string id)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
            var di = go.GetComponent<DoorInteractable>();
            if (di == null) di = go.AddComponent<DoorInteractable>();
            di.Configure(id, false, "", "prompt.locked", "");
            di.SetClips(open, close, locked);
            return di;
        }

        static void Link(DoorInteractable a, DoorInteractable b)
        {
            if (a == null || b == null) return;
            a.SetLinked(b); b.SetLinked(a);
        }

        static string Id(string prefix, Vector3 c, bool withY) =>
            withY ? $"{prefix}{Mathf.RoundToInt(c.x)}_{Mathf.RoundToInt(c.y)}_{Mathf.RoundToInt(c.z)}" : $"{prefix}{Mathf.RoundToInt(c.x)}_{Mathf.RoundToInt(c.z)}";

        /// <summary>Cánh cửa có pivot không ở bản lề: bọc trong một bản lề mới (trục Z = pháp tuyến ô cửa).</summary>
        static DoorInteractable Hinge(Transform leaf, Vector3 hingePos, Vector3 normal, string id)
        {
            EnsureUnpacked(leaf);
            var hinge = new GameObject(leaf.name + "_Hinge").transform;
            hinge.SetParent(leaf.parent, false);
            hinge.SetPositionAndRotation(hingePos, Quaternion.LookRotation(normal.normalized, Vector3.up));
            leaf.SetParent(hinge, true);
            return Wire(hinge.gameObject, id);
        }

        static int WireVilla2Doors()
        {
            open = GB.FindClip("wood_creak_01"); close = GB.FindClip("wood_creak_02"); locked = GB.FindClip("wood_creak_03");
            Transform doorRoot = null;
            foreach (var g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (g.name == "Door") doorRoot = g.transform;
            if (doorRoot == null) return 0;
            foreach (var dup in new[] { "Villa1_Door_B_3 (1)", "Villa1_Door_B_4 (1)" })
            {
                var t = doorRoot.Find(dup);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }
            var wired = new Dictionary<string, DoorInteractable>();
            foreach (var n in new[] { "Villa1_Door_B (1)", "Villa1_Door_B_2", "Villa1_Door_B_3", "Villa1_Door_B_4" })
            {
                var t = doorRoot.Find(n);
                if (t == null) continue;
                var r = t.GetComponentInChildren<Renderer>();
                wired[n] = Wire(t.gameObject, Id("Door_V2_", r != null ? r.bounds.center : t.position, false));
            }
            if (wired.TryGetValue("Villa1_Door_B (1)", out var a) && wired.TryGetValue("Villa1_Door_B_2", out var b)) Link(a, b); // cửa chính đôi
            return wired.Count;
        }

        static int WireAsylumDoors(Transform duoi)
        {
            EnsureUnpacked(duoi);
            int n = 0;
            var morgueDup = duoi.Find("Basement/Morgue/DoorD_V1 (1)/DoorD_Right (1)");
            if (morgueDup != null) Object.DestroyImmediate(morgueDup.gameObject);

            var main = duoi.Find("1stFloor/HallDownstair/MainDoor");
            if (main != null)
            {
                var b = main.GetComponent<Renderer>().bounds;
                Hinge(main, new Vector3(b.center.x, main.position.y, b.min.z + 0.04f), Vector3.right, "Door_Asylum_Main");
                n++;
            }
            var singles = new List<Transform>(); var d1 = new List<Transform>(); var d2 = new List<Transform>();
            foreach (var t in duoi.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("Door_V")) singles.Add(t);
                else if (t.name.StartsWith("DoorD_V1")) d1.Add(t);
                else if (t.name.StartsWith("DoorD_V2")) d2.Add(t);
            }
            // Cửa đơn Door_V*: con "Door" đã có pivot ở mép bản lề
            foreach (var p in singles)
            {
                var leaf = p.Find("Door");
                if (leaf == null) continue;
                Wire(leaf.gameObject, Id("Door_Asy_", leaf.GetComponent<Renderer>().bounds.center, true));
                n++;
            }
            // Cửa đôi DoorD_V1: hai cánh đã có pivot ở bản lề
            foreach (var p in d1)
            {
                var l = p.Find("DoorD_Left"); var r = p.Find("DoorD_Right");
                DoorInteractable dl = null, dr = null;
                if (l != null) { dl = Wire(l.gameObject, Id("Door_AsyD1L_", l.GetComponent<Renderer>().bounds.center, false)); n++; }
                if (r != null) { dr = Wire(r.gameObject, Id("Door_AsyD1R_", r.GetComponent<Renderer>().bounds.center, false)); n++; }
                Link(dl, dr);
            }
            // Cửa đôi DoorD_V2 (pivot ở giữa cánh): gắn kính vào cánh gần nhất rồi bọc bản lề ở mép ngoài mỗi cánh
            foreach (var p in d2)
            {
                var l = p.Find("DoorD_V2_Left"); var r = p.Find("DoorD_V2_Right");
                if (l == null || r == null) continue;
                var bl = l.GetComponent<Renderer>().bounds; var br = r.GetComponent<Renderer>().bounds;
                var w1 = p.Find("DoorD_V2_Window"); var w2 = p.Find("DoorD_V2_Window2");
                if (w1 != null && w2 != null)
                {
                    var c1 = w1.GetComponent<Renderer>().bounds.center;
                    bool w1Left = Vector3.Distance(c1, bl.center) <= Vector3.Distance(c1, br.center);
                    w1.SetParent(w1Left ? l : r, true); w2.SetParent(w1Left ? r : l, true);
                }
                var mid = (bl.center + br.center) * 0.5f;
                var axL = bl.center - mid; axL.y = 0; axL.Normalize();
                var axR = br.center - mid; axR.y = 0; axR.Normalize();
                var normal = Vector3.Cross(Vector3.up, axL).normalized;
                var dl = Hinge(l, new Vector3(bl.center.x, l.position.y, bl.center.z) + axL * 0.47f, normal, Id("Door_AsyD2L_", bl.center, false));
                var dr = Hinge(r, new Vector3(br.center.x, r.position.y, br.center.z) + axR * 0.47f, normal, Id("Door_AsyD2R_", br.center, false));
                Link(dl, dr);
                n += 2;
            }
            return n;
        }

        // ---------------------------------------------------------------- đèn tầng hầm (không bóng đổ → không tốn ShadowBudget)
        static int Lights(Transform duoi)
        {
            int n = 0;
            var all = duoi.Find("PointLights_All");
            if (all != null)
                foreach (var name in new[] { "Point light (10)", "Point light (9)", "Point light (44)", "Point light (31)", "Point light (36)" })
                {
                    var t = all.Find(name);
                    var l = t != null ? t.GetComponent<Light>() : null;
                    if (l == null) continue;
                    t.gameObject.SetActive(true);
                    l.enabled = true; l.intensity = 0.85f; l.range = 10f; l.color = new Color(0.88f, 0.78f, 0.58f); l.shadows = LightShadows.None;
                    n++;
                }
            var bulb = new GameObject("BW_Morgue_DimBulb");
            bulb.transform.SetParent(group, false);
            bulb.transform.position = new Vector3(92f, -0.35f, -104.5f);
            var bl = bulb.AddComponent<Light>();
            bl.type = LightType.Point; bl.intensity = 0.75f; bl.range = 9f; bl.color = new Color(0.70f, 0.82f, 0.85f); bl.shadows = LightShadows.None;
            return n + 1;
        }
    }
}
