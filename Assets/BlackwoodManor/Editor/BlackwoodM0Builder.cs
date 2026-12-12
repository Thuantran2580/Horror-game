using System.Collections.Generic;
using Blackwood.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Blackwood.EditorTools
{
    /// <summary>
    /// Dựng cụm vật thể Mốc M0 (Bể nước Nhà Bếp, Ollie đốm sáng, manh mối tầng trệt, Giường & Lịch Nhà Hale,
    /// lộ trình Bà Peake tầng trệt) vào scene đang mở. Chạy lại an toàn (idempotent).
    /// </summary>
    public static class BlackwoodM0Builder
    {
        public const string RootName = "BW_M0_Controller";
        public const string MatDir = "Assets/BlackwoodManor/Materials/M0";
        public const string TexDir = "Assets/BlackwoodManor/Textures/M0";
        public const string DefaultCampaignBAssetPath = "Assets/BlackwoodManor/Data/Configs/BW_StoryCampaign_B.asset";
        public const string WoodenBoatAssetPath = "Assets/BlackwoodManor/Prefabs/Models/Props/BW_WoodenBoat.fbx";
        public const string ClayMarbleAssetPath = "Assets/BlackwoodManor/Prefabs/Models/Props/BW_ClayMarble.fbx";
        public const string ChalkMapAssetPath = "Assets/BlackwoodManor/Prefabs/Models/Props/BW_ChalkMap.fbx";

        [MenuItem("Blackwood/Build/0b. M0 Vertical Slice Scene Setup")]
        public static void BuildMenu()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("BlackwoodM0Builder: Không sửa scene khi đang Play Mode!");
                return;
            }
            BuildInActiveScene(saveScene: true);
        }

        public static void BuildInActiveScene(bool saveScene)
        {
            if (EditorApplication.isPlaying) return;

            var old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);

            var root = new GameObject(RootName);
            var props = new GameObject("BW_M0_Props");
            props.transform.SetParent(root.transform, false);

            BlackwoodDataBuilder.EnsureFolder(MatDir);
            var mats = BuildMaterials();

            var ctrl = root.AddComponent<M0SliceController>();
            var spec = AssetDatabase.LoadAssetAtPath<StorySpecAsset>(BlackwoodStoryImporter.DefaultSpecAssetPath);
            if (spec == null) spec = BlackwoodStoryImporter.ImportFromJson();
            var campaignB = AssetDatabase.LoadAssetAtPath<StoryCampaignConfig>(DefaultCampaignBAssetPath);

            var wps = BuildGroundPeakeWaypoints(root.transform);
            BuildKitchenAndGroundClues(props.transform, mats);
            BuildOllieWisp(props.transform, mats);
            BuildTobySection(props.transform, mats);
            var haleSpawn = BuildHaleHouseSafeZone(props.transform, mats);

            // Ghi SerializedProperty trực tiếp để Unity giữ tham chiếu trong scene YAML
            var so = new SerializedObject(ctrl);
            so.FindProperty("storySpec").objectReferenceValue = spec;
            so.FindProperty("campaignConfig").objectReferenceValue = campaignB;
            so.FindProperty("haleSpawnPoint").objectReferenceValue = haleSpawn;
            so.FindProperty("houseRootObjects").objectReferenceValue = props.transform;
            var wpProp = so.FindProperty("groundPeakeWaypoints");
            wpProp.arraySize = wps.Length;
            for (int i = 0; i < wps.Length; i++)
                wpProp.GetArrayElementAtIndex(i).objectReferenceValue = wps[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            WireA1(ctrl);
            ClearStaticFlagsRecursively(root);
            WirePlanBEndingAudio();
            Physics.SyncTransforms();

            if (saveScene)
            {
                var sc = EditorSceneManager.GetActiveScene();
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc);
            }
            Debug.Log($"BlackwoodM0Builder: Dựng xong {RootName} ({wps.Length} waypoints tầng trệt).");
        }

        public const string AIConfigAssetPath = "Assets/BlackwoodManor/Data/Configs/BW_AIConfig.asset";

        public static void WireA1(M0SliceController ctrl)
        {
            if (EditorApplication.isPlaying) return;
            var settings = AssetDatabase.LoadAssetAtPath<Blackwood.AI.BlackwoodAIConfig>(AIConfigAssetPath);
            if (settings == null) throw new System.InvalidOperationException("Thiếu BW_AIConfig.");
            var serialized = new SerializedObject(ctrl);
            serialized.FindProperty("aiConfig").objectReferenceValue = settings;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (!ctrl.TryGetComponent<ChildConversationUI>(out _)) ctrl.gameObject.AddComponent<ChildConversationUI>();
            if (!ctrl.TryGetComponent<Blackwood.AI.HorrorDirectorDebugUI>(out _))
                ctrl.gameObject.AddComponent<Blackwood.AI.HorrorDirectorDebugUI>();
            EditorUtility.SetDirty(ctrl);
        }

        private static Transform[] BuildGroundPeakeWaypoints(Transform parent)
        {
            var wpRoot = new GameObject("M0_PeakeWaypoints");
            wpRoot.transform.SetParent(parent, false);
            var groundCandidates = new (string name, Vector3 pos)[]
            {
                ("WP_Foyer", new Vector3(80.7f, 11.08f, 11.5f)),
                ("WP_Dining", new Vector3(75.5f, 11.08f, 13.8f)),
                ("WP_KitchenDoor", new Vector3(77.0f, 11.08f, 21.5f)),
                ("WP_BackHall", new Vector3(88.0f, 11.08f, 22.0f)),
                ("WP_HallEast", new Vector3(93.0f, 11.08f, 14.0f)),
                ("WP_Study", new Vector3(104.0f, 11.08f, 12.5f)),
            };
            int walkArea = NavMesh.GetAreaFromName("Walkable");
            int walkMask = walkArea >= 0 ? 1 << walkArea : NavMesh.AllAreas;
            var list = new List<Transform>();
            foreach (var c in groundCandidates)
            {
                var go = new GameObject(c.name);
                go.transform.SetParent(wpRoot.transform, false);
                go.transform.position = NavMesh.SamplePosition(c.pos, out var hit, 2.5f, walkMask) ? hit.position : c.pos;
                list.Add(go.transform);
            }

            // MAP: 4 điểm tuần ngoài sân giữa dinh thự và Nhà Hale (ban đêm Bà Peake ra sân ~20-30% thời gian)
            var courtyardCandidates = new (string name, Vector3 pos)[]
            {
                ("WP_Courtyard_Porch", new Vector3(81.0f, 10.4f, 3.0f)),
                ("WP_Courtyard_NorthGate", new Vector3(82.5f, 10.1f, -12.0f)),
                ("WP_Courtyard_Well", new Vector3(84.5f, 10.1f, -24.0f)),
                ("WP_Courtyard_SouthGate", new Vector3(84.5f, 10.1f, -46.0f)),
            };
            foreach (var c in courtyardCandidates)
            {
                if (NavMesh.SamplePosition(c.pos, out var hit, 2.5f, walkMask))
                {
                    var go = new GameObject(c.name);
                    go.transform.SetParent(wpRoot.transform, false);
                    go.transform.position = hit.position;
                    list.Add(go.transform);
                }
            }

            // R6: Thêm 2 waypoint tầng 2 (trước Phòng Trẻ Em và trước đồng hồ lớn) nếu nằm trên NavMesh <= 0.5m
            int f2Area = NavMesh.GetAreaFromName("Floor2");
            int f2Mask = f2Area >= 0 ? (1 << f2Area) : walkMask;
            var f2Candidates = new (string name, Vector3 pos)[]
            {
                ("WP_F2_ChildrensHall", new Vector3(79.35f, 18.08f, 25.30f)),
                ("WP_F2_GrandfatherClock", new Vector3(80.70f, 18.08f, 21.50f)),
            };
            foreach (var c in f2Candidates)
            {
                if (NavMesh.SamplePosition(c.pos, out var hit, 0.5f, f2Mask))
                {
                    var go = new GameObject(c.name);
                    go.transform.SetParent(wpRoot.transform, false);
                    go.transform.position = hit.position;
                    list.Add(go.transform);
                }
                else
                {
                    Debug.LogWarning($"BlackwoodM0Builder: Bỏ waypoint tầng 2 {c.name} tại {c.pos:F2} (không nằm trên NavMesh <= 0.5m).");
                }
            }

            return list.ToArray();
        }

        private static void BuildKitchenAndGroundClues(Transform parent, M0Mats m)
        {
            // 1. Bể nước Nhà Bếp tại (74.4, floorY, 21.0)
            float tankFloorY = SampleFloorY(74.4f, 12.6f, 21.0f, 11.00f);
            var tank = new GameObject("M0_KitchenCistern");
            tank.transform.SetParent(parent, false);
            tank.transform.position = new Vector3(74.4f, tankFloorY, 21.0f);

            MakeBox("Cistern_Base", tank.transform, new Vector3(0f, 0.04f, 0f), new Vector3(1.25f, 0.08f, 1.05f), m.stone, true);
            MakeBox("Cistern_WallN", tank.transform, new Vector3(0f, 0.34f, 0.48f), new Vector3(1.25f, 0.62f, 0.09f), m.stone, true);
            MakeBox("Cistern_WallS", tank.transform, new Vector3(0f, 0.34f, -0.48f), new Vector3(1.25f, 0.62f, 0.09f), m.stone, true);
            MakeBox("Cistern_WallW", tank.transform, new Vector3(-0.58f, 0.34f, 0f), new Vector3(0.09f, 0.62f, 0.88f), m.stone, true);
            MakeBox("Cistern_WallE", tank.transform, new Vector3(0.58f, 0.34f, 0f), new Vector3(0.09f, 0.62f, 0.88f), m.stone, true);

            var water = MakeBox("Cistern_Water", tank.transform, new Vector3(0f, 0.11f, 0f), new Vector3(1.06f, 0.03f, 0.86f), m.water, false);
            var boat = BuildWoodenBoat(tank.transform, new Vector3(0f, 0.082f, 0.04f), m.wood, m.paper);

            // Tương tác vết cào mặt trong nắp bể (chỉ đọc ban đêm)
            var scratchGo = MakeBox("M0_TankScratches", tank.transform, new Vector3(0f, 0.66f, -0.44f), new Vector3(0.45f, 0.06f, 0.12f), m.woodDark, true);
            scratchGo.AddComponent<M0ClueInteractable>().Configure(M0NoteKind.TankScratchesNight, false);

            var tankCollider = tank.AddComponent<BoxCollider>();
            tankCollider.center = new Vector3(0f, 0.35f, 0f);
            tankCollider.size = new Vector3(1.30f, 0.72f, 1.10f);
            tank.AddComponent<M0WaterTankInteractable>().Configure(water.transform, boat.transform, scratchGo);

            // 2. Nhật ký Bà Peake trang 18/12 — đặt lên bàn Nhà Bếp
            float diaryY = SampleFloorY(70.35f, 13.5f, 19.65f, 12.20f);
            var diary = MakeBox("M0_PeakeDiary_1812", parent, new Vector3(70.35f, diaryY + 0.02f, 19.65f), new Vector3(0.28f, 0.04f, 0.36f), m.paper, true);
            diary.AddComponent<M0ClueInteractable>().Configure(M0NoteKind.PeakeDiary1812, false);

            // 3. Va li của Ollie — Tiền Sảnh (túi đất mộ mẹ 3D thật + manh mối ★, tránh decal máu sàn)
            float foyerY = SampleFloorY(84.6f, 12.5f, 10.2f, 11.00f);
            var suitcase = new GameObject("M0_OllieSuitcase");
            suitcase.transform.SetParent(parent, false);
            suitcase.transform.position = new Vector3(84.6f, foyerY, 10.2f);
            MakeBox("Suitcase_Body", suitcase.transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.62f, 0.36f, 0.42f), m.leather, false);
            MakeBox("Suitcase_Strap", suitcase.transform, new Vector3(0f, 0.365f, 0f), new Vector3(0.14f, 0.02f, 0.44f), m.woodDark, false);
            TryPlacePrefab(
                "Assets/BlackwoodManor/Prefabs/V11Props/BW_V11_LeatherPouch.prefab",
                "M0_GraveSoilPouch",
                suitcase.transform,
                new Vector3(0.14f, 0.36f, 0.02f),
                Quaternion.Euler(0f, -28f, 0f),
                Vector3.one,
                stripChildColliders: true);
            var suitCol = suitcase.AddComponent<BoxCollider>();
            suitCol.center = new Vector3(0f, 0.24f, 0f);
            suitCol.size = new Vector3(0.66f, 0.50f, 0.46f);
            suitcase.AddComponent<M0ClueInteractable>().Configure(M0NoteKind.OllieSuitcaseSoil, false);

            // 4. Bức vẽ của Ollie — Phòng Ăn
            float diningY = SampleFloorY(73.8f, 12.5f, 14.5f, 11.00f);
            var drawing = MakeBox("M0_OllieDrawing", parent, new Vector3(73.8f, diningY + 0.015f, 14.5f), new Vector3(0.38f, 0.02f, 0.28f), m.paper, true);
            drawing.AddComponent<M0ClueInteractable>().Configure(M0NoteKind.OllieWishDrawing, hideOnPick: true);

            // 5. Sổ nhận nuôi Thánh Agnes — Phòng Làm Việc gần két sắt
            float studyY = SampleFloorY(101.6f, 13.0f, 11.2f, 11.00f);
            var ledger = MakeBox("M0_StAgnesLedger", parent, new Vector3(101.6f, studyY + 0.025f, 11.2f), new Vector3(0.32f, 0.05f, 0.40f), m.leather, true);
            ledger.AddComponent<M0ClueInteractable>().Configure(M0NoteKind.AdoptLedgerSafe, false);
        }

        private static GameObject BuildWoodenBoat(Transform parent, Vector3 localPos, Material woodMat, Material sailMat)
        {
            var inst = TryPlacePrefab(
                WoodenBoatAssetPath,
                "M0_WoodenBoat",
                parent,
                localPos,
                Quaternion.Euler(0f, 25f, 0f),
                Vector3.one,
                stripChildColliders: true);
            if (inst != null)
            {
                // Căn đáy thuyền vừa chạm đáy bể (Cistern_Base top = local y 0.08, chừa 2 mm tránh trùng mặt)
                var rs = inst.GetComponentsInChildren<Renderer>(true);
                if (rs.Length > 0)
                {
                    Bounds b = rs[0].bounds;
                    for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                    float targetWorldBottomY = parent.TransformPoint(localPos).y;
                    float dy = targetWorldBottomY - b.min.y;
                    if (Mathf.Abs(dy) > 1e-4f)
                        inst.transform.position += new Vector3(0f, dy, 0f);
                }
                return inst;
            }

            var boat = new GameObject("M0_WoodenBoat");
            boat.transform.SetParent(parent, false);
            boat.transform.localPosition = localPos;
            boat.transform.localRotation = Quaternion.Euler(0f, 25f, 0f);
            MakeBox("Hull", boat.transform, Vector3.zero, new Vector3(0.42f, 0.11f, 0.20f), woodMat, false);
            MakeBox("Mast", boat.transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.03f, 0.28f, 0.03f), woodMat, false);
            MakeBox("Sail", boat.transform, new Vector3(0.08f, 0.20f, 0f), new Vector3(0.18f, 0.18f, 0.02f), sailMat, false);
            return boat;
        }

        /// <summary>Công cụ hẹp thay riêng M0_WoodenBoat bằng BW_WoodenBoat trong scene đang mở (không dựng lại toàn bộ M0).</summary>
        public static string UpgradeWoodenBoatInActiveScene(bool saveScene = true)
        {
            if (EditorApplication.isPlaying) return "Đang Play Mode — dừng Play trước khi sửa scene.";
            var tank = GameObject.Find("M0_KitchenCistern");
            if (tank == null) return "Không tìm thấy M0_KitchenCistern trong scene đang mở.";

            float tankBaseTopWorldY = tank.transform.position.y + 0.08f;
            var baseT = tank.transform.Find("Cistern_Base");
            if (baseT != null)
            {
                var br = baseT.GetComponent<Renderer>();
                if (br != null) tankBaseTopWorldY = br.bounds.max.y;
            }

            var oldBoat = tank.transform.Find("M0_WoodenBoat");
            if (oldBoat != null) Object.DestroyImmediate(oldBoat.gameObject);

            float localBottomY = (tankBaseTopWorldY - tank.transform.position.y) + 0.002f;
            var newBoat = BuildWoodenBoat(tank.transform, new Vector3(0f, localBottomY, 0.04f), null, null);
            ClearStaticFlagsRecursively(newBoat);

            var tankInteract = tank.GetComponent<M0WaterTankInteractable>();
            if (tankInteract != null)
            {
                var so = new SerializedObject(tankInteract);
                var prop = so.FindProperty("boatVisual");
                if (prop != null) prop.objectReferenceValue = newBoat.transform;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(tankInteract);
            }

            Physics.SyncTransforms();
            if (saveScene)
            {
                var sc = EditorSceneManager.GetActiveScene();
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc);
            }

            var rs = newBoat.GetComponentsInChildren<Renderer>(true);
            Bounds bb = rs.Length > 0 ? rs[0].bounds : new Bounds();
            for (int i = 1; i < rs.Length; i++) bb.Encapsulate(rs[i].bounds);
            float gapCm = (bb.min.y - tankBaseTopWorldY) * 100f;
            float lenM = Mathf.Max(bb.size.x, bb.size.z);
            return $"OK BW_WoodenBoat: baseTopY={tankBaseTopWorldY:F4}, boatMinY={bb.min.y:F4}, gap={gapCm:F2}cm, size={bb.size:F4}, len={lenM:F4}m";
        }

        private static void BuildOllieWisp(Transform parent, M0Mats m)
        {
            float baseY = SampleFloorY(74.0f, 12.5f, 19.2f, 11.00f);
            var wispGo = new GameObject("M0_OllieWisp");
            wispGo.transform.SetParent(parent, false);
            wispGo.transform.position = new Vector3(74.0f, baseY, 19.2f);

            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "WispOrb";
            orb.transform.SetParent(wispGo.transform, false);
            orb.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            orb.transform.localScale = Vector3.one * 0.16f;
            Object.DestroyImmediate(orb.GetComponent<Collider>());
            orb.GetComponent<Renderer>().sharedMaterial = m.wispCyan;

            var puddle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            puddle.name = "WaterPuddle";
            puddle.transform.SetParent(wispGo.transform, false);
            puddle.transform.localPosition = new Vector3(0f, 0.008f, 0f);
            puddle.transform.localScale = new Vector3(0.56f, 0.004f, 0.56f);
            Object.DestroyImmediate(puddle.GetComponent<Collider>());
            puddle.GetComponent<Renderer>().sharedMaterial = m.water;

            var ps = orb.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 0.9f;
            main.startSpeed = 0.25f;
            main.startSize = 0.045f;
            main.startColor = new Color(0.20f, 0.85f, 1.0f, 0.75f);
            main.maxParticles = 24;
            var em = ps.emission; em.rateOverTime = 16f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.18f;
            var psr = orb.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                psr.renderMode = ParticleSystemRenderMode.Mesh;
                psr.mesh = orb.GetComponent<MeshFilter>().sharedMesh;
                psr.sharedMaterial = m.wispCyan;
            }

            var lGo = new GameObject("WispLight");
            lGo.transform.SetParent(wispGo.transform, false);
            lGo.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            var l = lGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.25f, 0.78f, 1.0f);
            l.intensity = 1.6f;
            l.range = 4.2f;
            l.shadows = LightShadows.None;

            var ptRoot = new GameObject("M0_OlliePatrol");
            ptRoot.transform.SetParent(parent, false);
            var pts = new[]
            {
                MakeAnchor(ptRoot.transform, "WispPt_Tank", new Vector3(74.0f, baseY, 19.3f)),
                MakeAnchor(ptRoot.transform, "WispPt_Table", new Vector3(72.2f, baseY, 19.2f)),
                MakeAnchor(ptRoot.transform, "WispPt_Dining", new Vector3(74.8f, baseY, 15.8f)),
            };

            var col = wispGo.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1.05f, 0f);
            col.radius = 0.65f;

            wispGo.AddComponent<M0OllieWisp>().Configure(orb.transform, puddle.transform, l, pts);
        }

        /// <summary>Công cụ hẹp chỉ cập nhật M0_PeakeWaypoints lên BW_Main đang mở (gồm điểm tuần ngoài sân MAP).</summary>
        public static string ApplyCourtyardWaypointsInActiveScene(bool saveScene = true)
        {
            if (EditorApplication.isPlaying) return "Đang Play Mode — dừng Play trước khi sửa scene.";
            var root = GameObject.Find(RootName);
            if (root == null) return "Không tìm thấy " + RootName + " trong scene đang mở.";
            var ctrl = root.GetComponent<M0SliceController>();
            if (ctrl == null) return "Không thấy M0SliceController trên " + RootName;

            var oldWps = root.transform.Find("M0_PeakeWaypoints");
            if (oldWps != null) Object.DestroyImmediate(oldWps.gameObject);
            var wps = BuildGroundPeakeWaypoints(root.transform);

            var so = new SerializedObject(ctrl);
            var wpProp = so.FindProperty("groundPeakeWaypoints");
            wpProp.arraySize = wps.Length;
            for (int i = 0; i < wps.Length; i++)
                wpProp.GetArrayElementAtIndex(i).objectReferenceValue = wps[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ctrl);
            ClearStaticFlagsRecursively(root.transform.Find("M0_PeakeWaypoints").gameObject);
            Physics.SyncTransforms();

            if (saveScene)
            {
                var sc = EditorSceneManager.GetActiveScene();
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc);
            }
            return $"OK ApplyCourtyardWaypoints: count={wps.Length}";
        }

        /// <summary>Công cụ hẹp chỉ áp phần Toby + 2 waypoint tầng 2 của Bà Peake lên BW_Main đang mở (không dựng lại toàn bộ M0).</summary>
        public static string ApplyTobyInActiveScene(bool saveScene = true)
        {
            if (EditorApplication.isPlaying) return "Đang Play Mode — dừng Play trước khi sửa scene.";
            var root = GameObject.Find(RootName);
            if (root == null) return "Không tìm thấy " + RootName + " trong scene đang mở.";
            var ctrl = root.GetComponent<M0SliceController>();
            if (ctrl == null) return "Không thấy M0SliceController trên " + RootName;
            var props = root.transform.Find("BW_M0_Props");
            if (props == null) return "Không thấy BW_M0_Props trong " + RootName;

            BlackwoodDataBuilder.EnsureFolder(MatDir);
            BlackwoodDataBuilder.EnsureFolder(TexDir);
            var mats = BuildMaterials();

            // 1. Cập nhật M0_PeakeWaypoints (6 tầng trệt + 2 tầng 2 kiểm NavMesh <= 0.5m)
            var oldWps = root.transform.Find("M0_PeakeWaypoints");
            if (oldWps != null) Object.DestroyImmediate(oldWps.gameObject);
            var wps = BuildGroundPeakeWaypoints(root.transform);

            var so = new SerializedObject(ctrl);
            var wpProp = so.FindProperty("groundPeakeWaypoints");
            wpProp.arraySize = wps.Length;
            for (int i = 0; i < wps.Length; i++)
                wpProp.GetArrayElementAtIndex(i).objectReferenceValue = wps[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ctrl);

            // 2. Dựng lại riêng cụm M0_TobyRoot (không đụng Ollie/Nhà Hale)
            var oldToby = props.Find("M0_TobyRoot");
            if (oldToby != null) Object.DestroyImmediate(oldToby.gameObject);
            var tobyRoot = BuildTobySection(props, mats);

            ClearStaticFlagsRecursively(tobyRoot);
            ClearStaticFlagsRecursively(root.transform.Find("M0_PeakeWaypoints").gameObject);
            Physics.SyncTransforms();

            if (saveScene)
            {
                var sc = EditorSceneManager.GetActiveScene();
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc);
            }

            var sb = new System.Text.StringBuilder();
            sb.Append($"OK R6 Toby applied: waypoints={wps.Length}");
            foreach (var w in wps) sb.Append($" [{w.name}:{w.position:F2}]");
            sb.Append($", tobyChildren={tobyRoot.transform.childCount}");
            return sb.ToString();
        }

        private static GameObject BuildTobySection(Transform parent, M0Mats m)
        {
            var tobyRoot = new GameObject("M0_TobyRoot");
            tobyRoot.transform.SetParent(parent, false);

            // 1. Đốm sáng vàng đất sát sàn của Toby ở đoạn hầm sập (ngay trước V11_TunnelCollapse & V11_SkeletonHand)
            float tunnelFloorY = SampleFloorY(93.30f, -1.5f, -95.28f, -2.94f);
            var wispGo = new GameObject("M0_TobyWisp");
            wispGo.transform.SetParent(tobyRoot.transform, false);
            wispGo.transform.position = new Vector3(93.30f, tunnelFloorY, -95.28f);

            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "WispOrb";
            orb.transform.SetParent(wispGo.transform, false);
            orb.transform.localPosition = new Vector3(0f, 0.28f, 0f);
            orb.transform.localScale = Vector3.one * 0.17f;
            Object.DestroyImmediate(orb.GetComponent<Collider>());
            orb.GetComponent<Renderer>().sharedMaterial = m.wispOchre;

            var ps = orb.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 1.0f;
            main.startSpeed = 0.22f;
            main.startSize = 0.042f;
            main.startColor = new Color(0.92f, 0.72f, 0.30f, 0.80f);
            main.maxParticles = 24;
            var em = ps.emission; em.rateOverTime = 16f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.16f;
            var psr = orb.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                psr.renderMode = ParticleSystemRenderMode.Mesh;
                psr.mesh = orb.GetComponent<MeshFilter>().sharedMesh;
                psr.sharedMaterial = m.wispOchre;
            }

            var lGo = new GameObject("WispLight");
            lGo.transform.SetParent(wispGo.transform, false);
            lGo.transform.localPosition = new Vector3(0f, 0.30f, 0f);
            var l = lGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.95f, 0.72f, 0.28f);
            l.intensity = 2.0f;
            l.range = 4.6f;
            l.shadows = LightShadows.None;

            var wispCol = wispGo.AddComponent<SphereCollider>();
            wispCol.isTrigger = true;
            wispCol.center = new Vector3(0f, 0.35f, 0f);
            wispCol.radius = 0.78f;

            var scratchClip = LoadFirstAudioClip(
                "Assets/BlackwoodManor/Audio/EL/sfx_scratch_loop.wav",
                "Assets/BlackwoodManor/Audio/sfx_scratch_loop.wav");
            var musicBoxClip = LoadFirstAudioClip(
                "Assets/BlackwoodManor/Audio/EL/mus_menu_musicbox_loop.wav",
                "Assets/BlackwoodManor/Audio/mus_menu_musicbox_loop.wav");

            var tobyWisp = wispGo.AddComponent<StoryChildWisp>();
            tobyWisp.ConfigureWisp(
                key: "toby",
                orb: orb.transform,
                puddle: null,
                l: l,
                pts: new Transform[0],
                baseHeight: 0.28f,
                baseScale: 0.17f,
                calmScale: 0.27f,
                hideNearPeake: false,
                wishAtWisp: false,
                baseCol: new Color(0.86f, 0.62f, 0.20f),
                baseEm: new Color(1.65f, 1.08f, 0.28f),
                calmCol: new Color(1.00f, 0.86f, 0.48f),
                calmEm: new Color(2.40f, 1.85f, 0.72f),
                lightCalm: new Color(1.00f, 0.86f, 0.50f),
                relStart: new Color(0.95f, 0.74f, 0.30f),
                ambClip: scratchClip,
                calmClip: musicBoxClip);

            // 2. Di vật: Viên bi đất nung (BW_ClayMarble) đặt trong lòng bàn tay V11_SkeletonHand
            var handGo = GameObject.Find("V11_SkeletonHand");
            Vector3 marblePos = new Vector3(93.300f, -2.888f, -94.985f);
            if (handGo != null)
            {
                var hrs = handGo.GetComponentsInChildren<Renderer>(true);
                if (hrs.Length > 0)
                {
                    Bounds hb = hrs[0].bounds;
                    for (int i = 1; i < hrs.Length; i++) hb.Encapsulate(hrs[i].bounds);
                    marblePos = new Vector3(hb.center.x, hb.max.y - 0.012f, hb.center.z - 0.005f);
                }
            }
            var marbleGo = new GameObject("M0_TobyClayMarble");
            marbleGo.transform.SetParent(tobyRoot.transform, false);
            marbleGo.transform.position = marblePos;
            var marbleVis = TryPlacePrefab(
                ClayMarbleAssetPath,
                "BW_ClayMarble_Visual",
                marbleGo.transform,
                Vector3.zero,
                Quaternion.Euler(12f, 35f, 0f),
                Vector3.one * 2.1f,
                stripChildColliders: true);
            var marbleCol = marbleGo.AddComponent<SphereCollider>();
            marbleCol.isTrigger = true;
            marbleCol.center = new Vector3(0f, 0.02f, 0f);
            marbleCol.radius = 0.26f;
            marbleGo.AddComponent<StoryClueInteractable>().Configure(
                key: "toby",
                kind: StoryPickupKind.Relic,
                clueIdx: -1,
                id: "toby_relic_marble",
                learnsName: false,
                onlyAtNight: false,
                hideOnPick: true,
                visual: marbleVis != null ? marbleVis : marbleGo,
                promptTextKey: "story.prompt.toby_marble",
                toastTextKey: "story.toast.toby_got_marble",
                showPopup: true);

            // 3. Vật nguyện vọng: Bản đồ phấn (BW_ChalkMap) gắn sát mặt tấm ván V11_TunnelBoards
            var boardsGo = GameObject.Find("V11_TunnelBoards");
            Vector3 mapPos = new Vector3(92.84f, -2.56f, -97.08f);
            Quaternion mapRot = Quaternion.LookRotation(new Vector3(-0.21f, 0.05f, -0.98f).normalized, Vector3.up) * Quaternion.Euler(90f, 0f, 0f);
            if (boardsGo != null)
            {
                // Raycast vào mặt Nam tấm ván (hướng người chơi đi vào từ hành lang) để đặt bản đồ khít bề mặt, ngay ngắn không nghiêng lệch
                if (Physics.Raycast(new Vector3(92.82f, -2.56f, -98.4f), Vector3.forward, out var hit, 3.0f, ~0, QueryTriggerInteraction.Ignore))
                {
                    mapPos = hit.point + hit.normal * 0.008f;
                    // Mặt phấn của BW_ChalkMap là +Y; +Z hướng thẳng lên trên theo mặt tấm ván -> thẳng thớm, ngang tầm mắt
                    Vector3 upOnBoard = Vector3.ProjectOnPlane(Vector3.up, hit.normal).normalized;
                    mapRot = Quaternion.LookRotation(upOnBoard, hit.normal);
                }
            }
            var mapGo = new GameObject("M0_TobyChalkMap");
            mapGo.transform.SetParent(tobyRoot.transform, false);
            mapGo.transform.SetPositionAndRotation(mapPos, mapRot);
            var mapVis = TryPlacePrefab(
                ChalkMapAssetPath,
                "BW_ChalkMap_Visual",
                mapGo.transform,
                Vector3.zero,
                Quaternion.identity,
                Vector3.one * 1.15f,
                stripChildColliders: true);
            var mapCol = mapGo.AddComponent<BoxCollider>();
            mapCol.isTrigger = true;
            mapCol.center = new Vector3(0f, 0.02f, 0f);
            mapCol.size = new Vector3(0.42f, 0.16f, 0.34f);
            mapGo.AddComponent<StoryClueInteractable>().Configure(
                key: "toby",
                kind: StoryPickupKind.WishItem,
                clueIdx: -1,
                id: "toby_wish_chalkmap",
                learnsName: false,
                onlyAtNight: false,
                hideOnPick: true,
                visual: mapVis != null ? mapVis : mapGo,
                promptTextKey: "story.prompt.toby_chalkmap",
                toastTextKey: "story.toast.toby_got_chalkmap",
                showPopup: true);

            // 4. Vật gọi hồn: Hộp nhạc gỗ (V11_MusicBox — Phòng Trẻ Em tầng 2)
            var musicBoxSceneObj = GameObject.Find("V11_MusicBox");
            Vector3 mbPos = musicBoxSceneObj != null ? musicBoxSceneObj.transform.position : new Vector3(68.20f, 18.70f, 20.60f);
            var mbGo = new GameObject("M0_TobyMusicBox");
            mbGo.transform.SetParent(tobyRoot.transform, false);
            mbGo.transform.position = mbPos;
            var mbCol = mbGo.AddComponent<BoxCollider>();
            mbCol.isTrigger = true;
            mbCol.center = new Vector3(0f, 0.12f, 0f);
            mbCol.size = new Vector3(0.42f, 0.36f, 0.42f);
            mbGo.AddComponent<StoryClueInteractable>().Configure(
                key: "toby",
                kind: StoryPickupKind.Counter,
                clueIdx: -1,
                id: "toby_counter_musicbox",
                learnsName: false,
                onlyAtNight: false,
                hideOnPick: true,
                visual: musicBoxSceneObj,
                promptTextKey: "story.prompt.toby_musicbox",
                toastTextKey: "story.toast.toby_got_musicbox",
                showPopup: true);

            // 5. Bốn manh mối của Toby theo Child_toby.asset
            // 5a. Manh mối 0 (★, mở tên thật): Nhật ký Bà Peake trang 21/12 — hầm Nhà Hale (chiếu nghỉ Villa2_BasementLanding)
            float landingY = SampleFloorY(81.45f, 2.2f, -75.85f, 0.91f);
            var diary2112 = new GameObject("M0_TobyDiary_2112");
            diary2112.transform.SetParent(tobyRoot.transform, false);
            diary2112.transform.position = new Vector3(81.45f, landingY, -75.85f);
            MakeBox("Crate", diary2112.transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.46f, 0.36f, 0.42f), m.woodDark, true);
            MakeBox("DiaryPage", diary2112.transform, new Vector3(0f, 0.38f, 0f), new Vector3(0.28f, 0.03f, 0.34f), m.paper, false);
            var d21Col = diary2112.AddComponent<BoxCollider>();
            d21Col.isTrigger = true;
            d21Col.center = new Vector3(0f, 0.36f, 0f);
            d21Col.size = new Vector3(0.54f, 0.50f, 0.50f);
            diary2112.AddComponent<StoryClueInteractable>().Configure(
                key: "toby",
                kind: StoryPickupKind.Clue,
                clueIdx: 0,
                id: "toby_clue_0",
                learnsName: true,
                onlyAtNight: false,
                hideOnPick: false,
                visual: null,
                promptTextKey: "story.prompt.toby_diary");

            // 5b. Manh mối 1: Cái xẻng gỗ đồ chơi gãy (V11_ToyShovel — đoạn hầm sập)
            var shovelObj = GameObject.Find("V11_ToyShovel");
            Vector3 shovelPos = shovelObj != null ? shovelObj.transform.position : new Vector3(92.95f, -2.934f, -95.88f);
            var shovelClue = new GameObject("M0_TobyShovelClue");
            shovelClue.transform.SetParent(tobyRoot.transform, false);
            shovelClue.transform.position = shovelPos;
            var shCol = shovelClue.AddComponent<BoxCollider>();
            shCol.isTrigger = true;
            shCol.center = new Vector3(0f, 0.10f, 0f);
            shCol.size = new Vector3(0.42f, 0.28f, 0.42f);
            shovelClue.AddComponent<StoryClueInteractable>().Configure(
                key: "toby",
                kind: StoryPickupKind.Clue,
                clueIdx: 1,
                id: "toby_clue_1",
                learnsName: false,
                onlyAtNight: false,
                hideOnPick: false,
                visual: null,
                promptTextKey: "story.prompt.toby_shovel");

            // 5c. Manh mối 2 (★, mở tên thật): Bản nhạc ru trại Thánh Agnes — Phòng Tám Người (MorgueTable)
            var morgueTable = GameObject.Find("MorgueTable");
            Vector3 lullabyPos = new Vector3(93.10f, -2.085f, -106.45f);
            if (morgueTable != null)
            {
                var mrs = morgueTable.GetComponentsInChildren<Renderer>(true);
                if (mrs.Length > 0)
                {
                    Bounds mb = mrs[0].bounds;
                    for (int i = 1; i < mrs.Length; i++) mb.Encapsulate(mrs[i].bounds);
                    lullabyPos = new Vector3(mb.center.x - 0.15f, mb.max.y + 0.012f, mb.center.z + 0.05f);
                }
            }
            var lullabyGo = MakeBox("M0_TobyLullabySheet", tobyRoot.transform, Vector3.zero, new Vector3(0.28f, 0.02f, 0.36f), m.paper, true);
            lullabyGo.transform.position = lullabyPos;
            lullabyGo.transform.rotation = Quaternion.Euler(0f, 16f, 0f);
            var lulCol = lullabyGo.GetComponent<BoxCollider>();
            if (lulCol != null) { lulCol.isTrigger = true; lulCol.size = new Vector3(1.5f, 8f, 1.5f); }
            lullabyGo.AddComponent<StoryClueInteractable>().Configure(
                key: "toby",
                kind: StoryPickupKind.Clue,
                clueIdx: 2,
                id: "toby_clue_2",
                learnsName: true,
                onlyAtNight: false,
                hideOnPick: false,
                visual: null,
                promptTextKey: "story.prompt.toby_lullaby");

            // 5d. Manh mối 3 (chỉ ban đêm): Hình vẽ bằng phấn trên vách Đông đoạn hầm sập
            Vector3 chalkWallPos = new Vector3(94.90f, -1.72f, -96.15f);
            Quaternion chalkWallRot = Quaternion.Euler(0f, 90f, 0f);
            if (Physics.Raycast(new Vector3(93.4f, -1.72f, -96.15f), Vector3.right, out var wallHit, 3.0f, ~0, QueryTriggerInteraction.Ignore))
            {
                chalkWallPos = wallHit.point + wallHit.normal * 0.012f;
                // Quad mặc định mặt trước là -Z, nên LookRotation(-normal) đưa mặt trước hướng về phía hành lang
                chalkWallRot = Quaternion.LookRotation(-wallHit.normal, Vector3.up);
            }
            var chalkWallGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            chalkWallGo.name = "M0_TobyChalkWall";
            chalkWallGo.transform.SetParent(tobyRoot.transform, false);
            chalkWallGo.transform.SetPositionAndRotation(chalkWallPos, chalkWallRot);
            chalkWallGo.transform.localScale = new Vector3(0.95f, 0.56f, 1f);
            var cwR = chalkWallGo.GetComponent<Renderer>();
            if (cwR != null) cwR.sharedMaterial = m.chalkWall;
            Object.DestroyImmediate(chalkWallGo.GetComponent<Collider>());
            var cwCol = chalkWallGo.AddComponent<BoxCollider>();
            cwCol.isTrigger = true;
            cwCol.size = new Vector3(1.1f, 1.2f, 0.35f);
            chalkWallGo.AddComponent<StoryClueInteractable>().Configure(
                key: "toby",
                kind: StoryPickupKind.Clue,
                clueIdx: 3,
                id: "toby_clue_3",
                learnsName: false,
                onlyAtNight: true,
                hideOnPick: false,
                visual: null,
                promptTextKey: "story.prompt.toby_chalk_wall");

            // 6. Điểm trả nguyện vọng của Toby: Đồng hồ lớn tầng 2 (V11_GrandfatherClock)
            var clockObj = GameObject.Find("V11_GrandfatherClock");
            Vector3 clockPos = clockObj != null ? clockObj.transform.position : new Vector3(79.30f, 18.00f, 21.50f);
            Quaternion clockRot = clockObj != null ? clockObj.transform.rotation : Quaternion.Euler(0f, 90f, 0f);
            var clockWishGo = new GameObject("M0_TobyClockWish");
            clockWishGo.transform.SetParent(tobyRoot.transform, false);
            clockWishGo.transform.SetPositionAndRotation(clockPos, clockRot);

            // Bản đồ phấn đặt tựa gọn trước mặt đồng hồ (ẩn cho tới khi Toby giải thoát)
            var placedMap = TryPlacePrefab(
                ChalkMapAssetPath,
                "PlacedChalkMap",
                clockWishGo.transform,
                new Vector3(0f, 0.98f, 0.25f),
                Quaternion.Euler(82f, 0f, 0f),
                Vector3.one * 0.95f,
                stripChildColliders: true);
            if (placedMap != null) placedMap.SetActive(false);

            // Hiệu ứng giải thoát >= 2s tại đồng hồ lớn tầng 2
            var relOrb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            relOrb.name = "ClockReleaseOrb";
            relOrb.transform.SetParent(clockWishGo.transform, false);
            relOrb.transform.localPosition = new Vector3(0f, 1.22f, 0.36f);
            relOrb.transform.localScale = Vector3.one * 0.18f;
            Object.DestroyImmediate(relOrb.GetComponent<Collider>());
            relOrb.GetComponent<Renderer>().sharedMaterial = m.wispOchre;
            var relPs = relOrb.AddComponent<ParticleSystem>();
            var rMain = relPs.main;
            rMain.startLifetime = 1.2f;
            rMain.startSpeed = 0.8f;
            rMain.startSize = 0.055f;
            rMain.startColor = new Color(0.98f, 0.84f, 0.42f, 0.9f);
            rMain.maxParticles = 64;
            var rEm = relPs.emission; rEm.rateOverTime = 0f;
            var rSh = relPs.shape; rSh.shapeType = ParticleSystemShapeType.Sphere; rSh.radius = 0.18f;
            var rPsr = relOrb.GetComponent<ParticleSystemRenderer>();
            if (rPsr != null)
            {
                rPsr.renderMode = ParticleSystemRenderMode.Mesh;
                rPsr.mesh = relOrb.GetComponent<MeshFilter>().sharedMesh;
                rPsr.sharedMaterial = m.wispOchre;
            }
            relOrb.SetActive(false);

            var relLightGo = new GameObject("ClockReleaseLight");
            relLightGo.transform.SetParent(clockWishGo.transform, false);
            relLightGo.transform.localPosition = new Vector3(0f, 1.22f, 0.36f);
            var relLight = relLightGo.AddComponent<Light>();
            relLight.type = LightType.Point;
            relLight.color = new Color(0.98f, 0.78f, 0.34f);
            relLight.intensity = 3.0f;
            relLight.range = 6.0f;
            relLight.shadows = LightShadows.None;
            relLight.enabled = false;

            var cwTargetCol = clockWishGo.AddComponent<BoxCollider>();
            cwTargetCol.isTrigger = true;
            cwTargetCol.center = new Vector3(0f, 1.10f, 0.18f);
            cwTargetCol.size = new Vector3(0.85f, 2.20f, 0.85f);

            clockWishGo.AddComponent<StoryWishTargetInteractable>().Configure(
                key: "toby",
                placedVisual: placedMap,
                orb: relOrb.transform,
                lightComp: relLight,
                startCol: new Color(0.92f, 0.70f, 0.24f),
                baseLocalPos: new Vector3(0f, 1.22f, 0.36f));

            return tobyRoot;
        }

        private static AudioClip LoadFirstAudioClip(params string[] paths)
        {
            foreach (var p in paths)
            {
                var c = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                if (c != null) return c;
            }
            return null;
        }

        private static Transform BuildHaleHouseSafeZone(Transform parent, M0Mats m)
        {
            // Phòng phía Đông của Nhà Hale (Pref_Villa2_C), sàn y=10.50
            float floorY = SampleFloorY(96.5f, 13.0f, -61.5f, 10.50f);
            var bed = new GameObject("M0_HaleSleepBed");
            bed.transform.SetParent(parent, false);
            bed.transform.position = new Vector3(96.5f, floorY, -61.5f);

            var bedVisual = TryPlacePrefab(
                "Assets/ThirdParty/Flooded_Grounds/Prefabs/Props/Prop_Bed_A.prefab",
                "BedVisual",
                bed.transform,
                Vector3.zero,
                Quaternion.identity,
                Vector3.one,
                stripChildColliders: true);
            if (bedVisual != null)
            {
                // Co về chiều dài giường thực ~2.08m, căn giữa XZ và đặt chân giường sát sàn y=0
                var rs = bedVisual.GetComponentsInChildren<Renderer>(true);
                if (rs.Length > 0)
                {
                    Bounds b = rs[0].bounds;
                    for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                    float maxXZ = Mathf.Max(b.size.x, b.size.z);
                    float s = maxXZ > 1e-4f ? 2.08f / maxXZ : 0.56f;
                    bedVisual.transform.localScale = Vector3.one * s;

                    b = rs[0].bounds;
                    for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                    Vector3 targetWorldCenter = bed.transform.position;
                    bedVisual.transform.position += new Vector3(
                        targetWorldCenter.x - b.center.x,
                        targetWorldCenter.y - b.min.y,
                        targetWorldCenter.z - b.center.z);
                }
            }
            else
            {
                MakeBox("Frame", bed.transform, new Vector3(0f, 0.18f, 0f), new Vector3(1.20f, 0.36f, 2.08f), m.woodDark, true);
                MakeBox("Headboard", bed.transform, new Vector3(0f, 0.56f, 0.98f), new Vector3(1.22f, 0.76f, 0.10f), m.woodDark, true);
                MakeBox("Mattress", bed.transform, new Vector3(0f, 0.42f, -0.02f), new Vector3(1.10f, 0.16f, 1.94f), m.paper, false);
                MakeBox("Blanket", bed.transform, new Vector3(0f, 0.48f, -0.35f), new Vector3(1.12f, 0.08f, 1.24f), m.blanket, false);
                MakeBox("Pillow", bed.transform, new Vector3(0f, 0.54f, 0.72f), new Vector3(0.70f, 0.10f, 0.34f), m.paper, false);
            }

            var bedCol = bed.AddComponent<BoxCollider>();
            bedCol.center = new Vector3(0f, 0.55f, 0f);
            bedCol.size = new Vector3(1.32f, 1.10f, 2.12f);
            bed.AddComponent<M0SleepBedInteractable>();

            // Bàn gỗ + Cuốn Lịch 5 ô + Đèn bão 3D thật ở bên cạnh giường
            float deskFloorY = SampleFloorY(94.6f, 13.0f, -60.2f, 10.50f);
            var desk = new GameObject("M0_HaleDeskCalendar");
            desk.transform.SetParent(parent, false);
            desk.transform.position = new Vector3(94.6f, deskFloorY, -60.2f);
            MakeBox("TableTop", desk.transform, new Vector3(0f, 0.74f, 0f), new Vector3(1.10f, 0.06f, 0.65f), m.wood, true);
            MakeBox("Leg1", desk.transform, new Vector3(-0.48f, 0.36f, -0.26f), new Vector3(0.08f, 0.72f, 0.08f), m.woodDark, true);
            MakeBox("Leg2", desk.transform, new Vector3(0.48f, 0.36f, -0.26f), new Vector3(0.08f, 0.72f, 0.08f), m.woodDark, true);
            MakeBox("Leg3", desk.transform, new Vector3(-0.48f, 0.36f, 0.26f), new Vector3(0.08f, 0.72f, 0.08f), m.woodDark, true);
            MakeBox("Leg4", desk.transform, new Vector3(0.48f, 0.36f, 0.26f), new Vector3(0.08f, 0.72f, 0.08f), m.woodDark, true);

            var calObj = MakeBox("CalendarSheet", desk.transform, new Vector3(-0.10f, 0.785f, 0f), new Vector3(0.42f, 0.02f, 0.30f), m.paper, true);
            calObj.AddComponent<M0CalendarInteractable>();

            TryPlacePrefab(
                "Assets/BlackwoodManor/Prefabs/V11Props/BW_V11_Lantern.prefab",
                "M0_HaleLantern",
                desk.transform,
                new Vector3(0.35f, 0.77f, 0.02f),
                Quaternion.Euler(0f, -35f, 0f),
                Vector3.one,
                stripChildColliders: true);

            // Đèn lồng ấm an toàn trong Nhà Hale (không đổ bóng để tiết kiệm Shadow Budget)
            var safeL = new GameObject("M0_HaleWarmLight");
            safeL.transform.SetParent(desk.transform, false);
            safeL.transform.localPosition = new Vector3(0.35f, 1.15f, 0.02f);
            var l = safeL.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1.0f, 0.80f, 0.55f);
            l.intensity = 1.6f;
            l.range = 8.5f;
            l.shadows = LightShadows.None;

            // Điểm spawn riêng của bản B cạnh giường Nhà Hale (không dời SpawnPoint gốc ở sân trước)
            float spawnFloorY = SampleFloorY(94.6f, 13.0f, -62.4f, 10.50f);
            var spawnGo = new GameObject("M0_HaleSpawnPoint");
            spawnGo.transform.SetParent(parent, false);
            spawnGo.transform.SetPositionAndRotation(new Vector3(94.6f, spawnFloorY + 0.10f, -62.4f), Quaternion.Euler(0f, 65f, 0f));
            return spawnGo.transform;
        }

        private static GameObject TryPlacePrefab(
            string assetPath,
            string instanceName,
            Transform parent,
            Vector3 localPos,
            Quaternion localRot,
            Vector3 localScale,
            bool stripChildColliders)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (asset == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            if (inst == null) inst = Object.Instantiate(asset);
            inst.name = instanceName;
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = localRot;
            inst.transform.localScale = localScale;
            if (stripChildColliders)
            {
                foreach (var c in inst.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
            }
            return inst;
        }

        private static Transform MakeAnchor(Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            return go.transform;
        }

        private static GameObject MakeBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool withCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (!withCollider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        private static float SampleFloorY(float x, float topY, float z, float fallbackY)
        {
            if (Physics.Raycast(new Vector3(x, topY, z), Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point.y;
            return fallbackY;
        }

        private static void ClearStaticFlagsRecursively(GameObject root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                t.gameObject.isStatic = false;
            }
        }

        private static void WirePlanBEndingAudio()
        {
            var ec = Object.FindFirstObjectByType<Blackwood.Sequences.EndingCutscenes>(FindObjectsInactive.Include);
            if (ec == null) return;
            var freedClip = BlackwoodAudioSynth.Load("mus_menu_musicbox_loop");
            var lostCry = BlackwoodAudioSynth.Load("sfx_radio_cry_loop");
            var lostDrone = BlackwoodAudioSynth.Load("mus_dread_drone_loop");
            var so = new SerializedObject(ec);
            so.FindProperty("planBFreedClip").objectReferenceValue = freedClip;
            so.FindProperty("planBLostCryClip").objectReferenceValue = lostCry;
            so.FindProperty("planBLostDroneClip").objectReferenceValue = lostDrone;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ec);
        }

        private class M0Mats
        {
            public Material stone, water, wood, woodDark, paper, leather, blanket, wispCyan, wispOchre, chalkWall;
        }

        private static M0Mats BuildMaterials()
        {
            return new M0Mats
            {
                stone = MakeMat("M_BW_M0_Stone", new Color(0.28f, 0.28f, 0.30f), 0.25f),
                water = MakeTransparentMat("M_BW_M0_Water", new Color(0.08f, 0.34f, 0.45f, 0.56f), 0.92f),
                wood = MakeMat("M_BW_M0_Wood", new Color(0.45f, 0.29f, 0.16f), 0.30f),
                woodDark = MakeMat("M_BW_M0_WoodDark", new Color(0.22f, 0.14f, 0.08f), 0.35f),
                paper = MakeMat("M_BW_M0_Paper", new Color(0.84f, 0.80f, 0.70f), 0.15f),
                leather = MakeMat("M_BW_M0_Leather", new Color(0.32f, 0.18f, 0.10f), 0.40f),
                blanket = MakeMat("M_BW_M0_Blanket", new Color(0.18f, 0.24f, 0.28f), 0.10f),
                wispCyan = MakeEmissiveMat("M_BW_M0_OllieWisp", new Color(0.05f, 0.55f, 1.0f), new Color(0.04f, 0.72f, 1.75f)),
                wispOchre = MakeEmissiveMat("M_BW_M0_TobyWisp", new Color(0.86f, 0.62f, 0.20f), new Color(1.65f, 1.08f, 0.28f)),
                chalkWall = BuildChalkWallMaterial(),
            };
        }

        private static Material BuildChalkWallMaterial()
        {
            BlackwoodDataBuilder.EnsureFolder(TexDir);
            string texPath = $"{TexDir}/T_BW_M0_TobyChalkWall.png";
            const int w = 512, h = 256;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var bg = new Color32(24, 22, 20, 235);
            var px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = bg;

            void Dot(int cx, int cy, int r, byte a = 240)
            {
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (dx * dx + dy * dy > r * r) continue;
                        int x = cx + dx, y = cy + dy;
                        if (x < 0 || x >= w || y < 0 || y >= h) continue;
                        px[y * w + x] = new Color32(236, 230, 214, a);
                    }
            }
            void Line(int x0, int y0, int x1, int y1, int r = 3)
            {
                int steps = Mathf.Max(1, Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)));
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    Dot(Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)), Mathf.RoundToInt(Mathf.Lerp(y0, y1, t)), r);
                }
            }
            void Circle(int cx, int cy, int rad, int r = 2)
            {
                for (int a = 0; a < 360; a += 6)
                {
                    float radA = a * Mathf.Deg2Rad;
                    Dot(cx + Mathf.RoundToInt(Mathf.Cos(radA) * rad), cy + Mathf.RoundToInt(Mathf.Sin(radA) * rad), r);
                }
            }

            // Hai cậu bé nắm tay nhau (Toby bên trái nhỏ hơn, Henry bên phải cao hơn) bước về phía mặt trời
            Circle(145, 165, 16); Line(145, 148, 145, 92); Line(145, 134, 118, 114); Line(145, 134, 185, 122); Line(145, 92, 128, 52); Line(145, 92, 162, 52);
            Circle(225, 180, 18); Line(225, 162, 225, 96); Line(225, 144, 185, 122); Line(225, 144, 255, 130); Line(225, 96, 206, 52); Line(225, 96, 244, 52);
            // Vầng sáng / lối ra bên phải
            Circle(395, 175, 24, 3);
            Line(348, 175, 362, 175, 2); Line(428, 175, 444, 175, 2); Line(395, 206, 395, 222, 2); Line(395, 130, 395, 144, 2);
            Line(360, 208, 372, 196, 2); Line(418, 196, 430, 208, 2);
            // Dấu "+" giữa hai em
            Line(180, 205, 192, 205, 2); Line(186, 199, 186, 211, 2);

            tex.SetPixels32(px);
            tex.Apply();
            BlackwoodDataBuilder.WriteBytesIfChanged(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
            var imported = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

            var mat = MakeMat("M_BW_M0_TobyChalkWall", new Color(0.86f, 0.84f, 0.78f), 0.08f);
            if (imported != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", imported);
            BlackwoodMaterialUtil.Emissive(mat, new Color(0.24f, 0.22f, 0.18f));
            if (imported != null && mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", imported);
            BlackwoodMaterialUtil.Validate(mat);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        private static Material MakeMat(string fileName, Color col, float smoothness)
        {
            string path = $"{MatDir}/{fileName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.color = col;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        private static Material MakeTransparentMat(string fileName, Color col, float smoothness)
        {
            var mat = MakeMat(fileName, col, smoothness);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            BlackwoodMaterialUtil.Validate(mat);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        private static Material MakeEmissiveMat(string fileName, Color col, Color emission)
        {
            var mat = MakeMat(fileName, col, 0.85f);
            BlackwoodMaterialUtil.Emissive(mat, emission);
            BlackwoodMaterialUtil.Validate(mat);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }
    }
}
