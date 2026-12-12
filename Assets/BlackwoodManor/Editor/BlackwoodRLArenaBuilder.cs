using System;
using System.Collections.Generic;
using System.IO;
using Blackwood.AI;
using Blackwood.AI.RL;
using Blackwood.Core;
using Blackwood.Interaction;
using Blackwood.Items;
using Unity.AI.Navigation;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Policies;
using Unity.MLAgents.Sensors;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Blackwood.EditorTools
{
    /// <summary>
    /// Dựng cảnh huấn luyện headless BW_RLArena.unity từ BW_Main.unity mà KHÔNG sửa BW_Main.
    /// Chỉ sao chép collider tĩnh, NavMesh (bake lại trong arena với Physics.SyncTransforms() trước BuildNavMesh()),
    /// vị trí chỗ trốn (HidingSpot), cửa (RLDoor), vùng an toàn Nhà Hale, bỏ mọi renderer/đèn/âm thanh/hạt/hậu kỳ/UI.
    /// </summary>
    public static class BlackwoodRLArenaBuilder
    {
        public const string MainScenePath = "Assets/BlackwoodManor/Scenes/BW_Main.unity";
        public const string ArenaScenePath = "Assets/BlackwoodManor/Scenes/BW_RLArena.unity";
        public const string NavMeshAssetPath = "Assets/BlackwoodManor/Data/Configs/BW_RLArena_NavMesh.asset";
        public const string ConfigAssetPath = "Assets/BlackwoodManor/Data/Configs/BW_RLConfig.asset";
        public const string HousekeeperConfigPath = "Assets/BlackwoodManor/Data/Configs/BW_HousekeeperConfig.asset";

        // Vùng lấy collider tĩnh: vùng chơi thu gọn bản B (dinh thự + đoạn sân nối + Nhà Hale)
        private static readonly Bounds ExtractionBounds = new Bounds(
            new Vector3(88f, 15f, -32f),
            new Vector3(52f, 26f, 126f));

        private struct ColliderSnap
        {
            public string name;
            public Vector3 position;
            public Quaternion rotation;
            public Vector3 lossyScale;
            public int layer;
            public int kind; // 0=Box, 1=Sphere, 2=Capsule, 3=Mesh, 4=Terrain
            public Vector3 center;
            public Vector3 size;
            public float radius;
            public float height;
            public int direction;
            public Mesh sharedMesh;
            public bool convex;
            public TerrainData terrainData;
        }

        private struct DoorSnap
        {
            public string name;
            public Vector3 position;
            public Quaternion rotation;
            public Vector3 lossyScale;
            public bool locked;
            public List<ColliderSnap> colliders;
        }

        private struct CandidateWaypoint
        {
            public string name;
            public Vector3 position;
            public int floor;
            public bool nearHide;
            public int priority;
        }

        [MenuItem("Blackwood/ML/Build RL Arena")]
        public static void BuildMenu()
        {
            string summary = BuildArena(reopenMainScene: false);
            Debug.Log(summary);
        }

        public static string BuildArena(bool reopenMainScene = false)
        {
            if (EditorApplication.isPlaying)
                return "[RLArenaBuilder] LỖI: Không dựng cảnh khi đang Play Mode.";

            if (!File.Exists(MainScenePath))
                return $"[RLArenaBuilder] LỖI: Không tìm thấy {MainScenePath}.";

            // 1. Đọc dữ liệu từ BW_Main mà KHÔNG sửa/lưu BW_Main
            Scene activeBefore = SceneManager.GetActiveScene();
            bool mainWasOpen = activeBefore.path == MainScenePath;
            Scene mainScene = mainWasOpen
                ? activeBefore
                : EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Additive);

            var colliders = new List<ColliderSnap>(1024);
            var doors = new List<DoorSnap>(32);
            var hidingSpots = new List<RLHidingSpotEntry>(8);
            var candidates = new List<CandidateWaypoint>(96);

            Bounds haleBounds = new Bounds(new Vector3(92f, 11.5f, -64f), new Vector3(24f, 8f, 20f));
            Vector3 haleEntry = new Vector3(94.6f, 10.6f, -62.4f);

            ExtractFromMainScene(mainScene, colliders, doors, hidingSpots, candidates, ref haleBounds, ref haleEntry);

            if (!mainWasOpen)
                EditorSceneManager.CloseScene(mainScene, true);

            // 2. Tạo cảnh mới độc lập (Single) để NavMesh chỉ bake từ collider của BW_RLArena
            Scene arenaScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 2a. Dựng lại các collider tĩnh (KHÔNG có renderer, đèn, âm thanh, hạt, hậu kỳ, UI)
            var colRoot = new GameObject("RL_StaticColliders");
            for (int i = 0; i < colliders.Count; i++)
                CreateColliderObject(colliders[i], colRoot.transform);

            // 2b. Dựng lại các cửa RLDoor
            var doorRoot = new GameObject("RL_Doors");
            for (int i = 0; i < doors.Count; i++)
                CreateDoorObject(doors[i], doorRoot.transform);

            // 2c. Vùng an toàn Nhà Hale (chỉ đánh dấu, không có renderer)
            var haleGo = new GameObject("RL_HaleSafeZone");
            haleGo.transform.position = haleBounds.center;

            // 2d. Chỗ trốn (chỉ đánh dấu vị trí, không có renderer)
            var hideRoot = new GameObject("RL_HidingSpots");
            for (int i = 0; i < hidingSpots.Count; i++)
            {
                var hGo = new GameObject(hidingSpots[i].name);
                hGo.transform.SetParent(hideRoot.transform, false);
                hGo.transform.position = hidingSpots[i].position;
            }

            // 2e. Bake NavMesh trong BW_RLArena: BẮT BUỘC Physics.SyncTransforms() trước BuildNavMesh()
            int floor2Area = NavMesh.GetAreaFromName("Floor2");
            if (floor2Area < 0) floor2Area = 3;

            var navGo = new GameObject("RL_NavMesh");
            navGo.transform.position = new Vector3(88f, 15.75f, -32f);
            var surf = navGo.AddComponent<NavMeshSurface>();
            surf.collectObjects = CollectObjects.Volume;
            surf.center = Vector3.zero;
            surf.size = new Vector3(50f, 14.5f, 124f);
            surf.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surf.layerMask = ~(1 << 5);

            int notWalkable = NavMesh.GetAreaFromName("Not Walkable");
            if (notWalkable < 0) notWalkable = 1;
            var blockSpecs = new (string n, Vector3 c, Vector3 s)[]
            {
                ("NavBlock_YardW", new Vector3(66.5f, 13f, -23.75f), new Vector3(7f, 10f, 61.5f)),
                ("NavBlock_YardE", new Vector3(104.5f, 13f, -23.75f), new Vector3(16f, 10f, 61.5f)),
                ("NavBlock_NorthBack", new Vector3(88f, 15f, 29.2f), new Vector3(50f, 14f, 3f)),
                ("NavBlock_HaleRoof", new Vector3(88f, 19f, -72f), new Vector3(50f, 8f, 46f)),
                ("NavBlock_MansionW", new Vector3(64.5f, 15f, 18f), new Vector3(3.5f, 14f, 24f)),
                ("NavBlock_MansionE", new Vector3(112.0f, 15f, 18f), new Vector3(2.5f, 14f, 24f)),
            };
            for (int i = 0; i < blockSpecs.Length; i++)
            {
                var b = new GameObject(blockSpecs[i].n).AddComponent<NavMeshModifierVolume>();
                b.transform.SetParent(navGo.transform, false);
                b.transform.position = blockSpecs[i].c;
                b.size = blockSpecs[i].s;
                b.area = notWalkable;
            }

            var f2Vol = new GameObject("NavArea_Floor2").AddComponent<NavMeshModifierVolume>();
            f2Vol.transform.SetParent(navGo.transform, false);
            f2Vol.transform.position = new Vector3(88.7f, 20.5f, 17.5f);
            f2Vol.size = new Vector3(48.5f, 11f, 20.5f);
            f2Vol.area = floor2Area;

            Physics.SyncTransforms();
            surf.BuildNavMesh();

            EnsureFolder("Assets/BlackwoodManor/Data/Configs");

            if (AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshAssetPath) != null)
                AssetDatabase.DeleteAsset(NavMeshAssetPath);
            AssetDatabase.CreateAsset(surf.navMeshData, NavMeshAssetPath);
            surf.navMeshData = AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshAssetPath);

            var tri = NavMesh.CalculateTriangulation();

            // 3. Sinh 25-40 điểm mốc (mục tiêu 32 điểm mốc) phủ tầng trệt + tầng 2, kiểm tra thông suốt trên NavMesh
            Vector3 foyerAnchor = new Vector3(86.7f, 11.1f, 17.5f);
            if (NavMesh.SamplePosition(foyerAnchor, out var foyerHit, 3f, NavMesh.AllAreas))
                foyerAnchor = foyerHit.position;

            var finalWaypoints = SelectWaypointsOnNavMesh(candidates, foyerAnchor, targetCount: PeakeObservationEncoder.MaxWaypoints);

            // Chỉnh haleEntry khớp NavMesh và kiểm tra đường đi từ Sảnh Chính tới Nhà Hale
            if (NavMesh.SamplePosition(haleEntry, out var haleHit, 3.5f, NavMesh.AllAreas))
                haleEntry = haleHit.position;
            var halePath = new NavMeshPath();
            bool haleReachable = NavMesh.CalculatePath(foyerAnchor, haleEntry, NavMesh.AllAreas, halePath)
                && halePath.status == NavMeshPathStatus.PathComplete;

            // Cũng snap hidingSpots outPosition lên NavMesh
            for (int i = 0; i < hidingSpots.Count; i++)
            {
                var h = hidingSpots[i];
                if (NavMesh.SamplePosition(h.outPosition, out var hHit, 2.5f, NavMesh.AllAreas))
                    h.outPosition = hHit.position;
                hidingSpots[i] = h;
            }

            // 4. Lưu RLConfig vào Assets/BlackwoodManor/Data/Configs/BW_RLConfig.asset
            RLConfig rlConfig = AssetDatabase.LoadAssetAtPath<RLConfig>(ConfigAssetPath);
            if (rlConfig == null)
            {
                rlConfig = ScriptableObject.CreateInstance<RLConfig>();
                AssetDatabase.CreateAsset(rlConfig, ConfigAssetPath);
            }
            rlConfig.housekeeperConfig = AssetDatabase.LoadAssetAtPath<HousekeeperConfig>(HousekeeperConfigPath);
            rlConfig.waypoints = finalWaypoints.ToArray();
            rlConfig.hidingSpots = hidingSpots.ToArray();
            rlConfig.haleSafeCenter = haleBounds.center;
            rlConfig.haleSafeSize = haleBounds.size;
            rlConfig.haleEntryPoint = haleEntry;
            rlConfig.arenaBoundsMin = new Vector3(63f, 8f, -94f);
            rlConfig.arenaBoundsMax = new Vector3(113f, 24f, 30f);
            EditorUtility.SetDirty(rlConfig);
            AssetDatabase.SaveAssets();

            // 5. Tạo điểm mốc hiển thị (empty Transform để debug hierarchy)
            var wpRoot = new GameObject("RL_Waypoints");
            for (int i = 0; i < finalWaypoints.Count; i++)
            {
                var go = new GameObject($"WP_{i:00}_F{finalWaypoints[i].floor + 1}_{finalWaypoints[i].name}");
                go.transform.SetParent(wpRoot.transform, false);
                go.transform.position = finalWaypoints[i].position;
            }

            // 6. Dựng RL_PeakeAgent và RL_RunnerBot
            var peakeGo = new GameObject("RL_PeakeAgent");
            peakeGo.transform.position = finalWaypoints.Count > 0 ? finalWaypoints[0].position : foyerAnchor;
            var peakeNav = peakeGo.AddComponent<NavMeshAgent>();
            peakeNav.radius = 0.35f;
            peakeNav.height = 1.8f;
            peakeNav.speed = 1.3f;
            peakeNav.angularSpeed = 300f;
            peakeNav.acceleration = 9f;
            peakeNav.stoppingDistance = 0.45f;

            var bp = peakeGo.AddComponent<BehaviorParameters>();
            bp.BehaviorName = "PeakeAgent";
            bp.BrainParameters.VectorObservationSize = PeakeObservationEncoder.TotalObservationSize;
            bp.BrainParameters.NumStackedVectorObservations = 1;
            bp.BrainParameters.ActionSpec = ActionSpec.MakeDiscrete(PeakeObservationEncoder.TotalDiscreteActions);
            bp.BehaviorType = BehaviorType.Default;

            var raySensor = peakeGo.AddComponent<RayPerceptionSensorComponent3D>();
            raySensor.SensorName = "PeakeWallsRay";
            raySensor.RaysPerDirection = 6; // 13 tia (tương đương ~12 tia)
            raySensor.MaxRayDegrees = 120f;
            raySensor.SphereCastRadius = 0.25f;
            raySensor.RayLength = 12f;
            raySensor.StartVerticalOffset = 1.1f;
            raySensor.EndVerticalOffset = 1.1f;
            raySensor.DetectableTags = new List<string>();

            var peakeAgent = peakeGo.AddComponent<PeakeAgent>();
            // Tắt NavMeshAgent khi lưu scene để tránh cảnh báo trước lúc NavMeshSurface.OnEnable() nạp NavMeshData; OnEpisodeBegin() sẽ bật lại.
            peakeNav.enabled = false;

            var botGo = new GameObject("RL_RunnerBot");
            botGo.transform.position = finalWaypoints.Count > 1 ? finalWaypoints[finalWaypoints.Count - 1].position : foyerAnchor + Vector3.right * 6f;
            var botNav = botGo.AddComponent<NavMeshAgent>();
            botNav.radius = 0.35f;
            botNav.height = 1.75f;
            botNav.speed = 3.5f;
            botNav.angularSpeed = 420f;
            botNav.acceleration = 14f;
            botNav.stoppingDistance = 0.5f;
            var botCol = botGo.AddComponent<CapsuleCollider>();
            botCol.center = new Vector3(0f, 0.9f, 0f);
            botCol.radius = 0.32f;
            botCol.height = 1.75f;
            botCol.isTrigger = true;
            var runnerBot = botGo.AddComponent<RunnerBot>();
            botNav.enabled = false;

            peakeAgent.Bind(rlConfig, runnerBot);
            runnerBot.Bind(rlConfig, peakeAgent);
            EditorUtility.SetDirty(peakeAgent);
            EditorUtility.SetDirty(runnerBot);

            // 7. Camera duy nhất nhìn từ trên xuống để xem khi debug (không đèn, không hậu kỳ, không AudioListener)
            var camGo = new GameObject("RL_DebugCamera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(88f, 68f, -22f);
            camGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 62f;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 120f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.08f, 0.11f, 1f);
            var overlay = camGo.AddComponent<RLArenaDebugOverlay>();
            overlay.Bind(rlConfig, peakeAgent, runnerBot);

            // Lưu BW_RLArena.unity
            EditorSceneManager.MarkSceneDirty(arenaScene);
            EditorSceneManager.SaveScene(arenaScene, ArenaScenePath);
            AssetDatabase.SaveAssets();

            int f1Count = 0, f2Count = 0;
            foreach (var w in finalWaypoints) { if (w.floor == 0) f1Count++; else f2Count++; }

            string report = $"[RLArenaBuilder] Đã dựng {ArenaScenePath}: staticColliders={colliders.Count}, doors={doors.Count}, " +
                            $"hidingSpots={hidingSpots.Count}, waypoints={finalWaypoints.Count} (F1={f1Count}, F2={f2Count}), " +
                            $"navTris={tri.areas.Length}, haleReachable={haleReachable}, renderers=0, lights=0, audio=0";

            if (reopenMainScene)
                EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

            return report;
        }

        private static void ExtractFromMainScene(
            Scene mainScene,
            List<ColliderSnap> colliders,
            List<DoorSnap> doors,
            List<RLHidingSpotEntry> hidingSpots,
            List<CandidateWaypoint> candidates,
            ref Bounds haleBounds,
            ref Vector3 haleEntry)
        {
            var doorColliderSet = new HashSet<Collider>();
            var roots = mainScene.GetRootGameObjects();

            // 1. Trích cửa trước để loại collider cửa khỏi nhóm collider tĩnh
            foreach (var root in roots)
            {
                foreach (var d in root.GetComponentsInChildren<DoorInteractable>(false))
                {
                    if (!d.gameObject.activeInHierarchy) continue;
                    Vector3 p = d.transform.position;
                    if (!ExtractionBounds.Contains(p)) continue;

                    var dCols = new List<ColliderSnap>();
                    foreach (var c in d.GetComponentsInChildren<Collider>(false))
                    {
                        doorColliderSet.Add(c);
                        if (!c.enabled || c.isTrigger) continue;
                        if (TrySnapCollider(c, out var snap)) dCols.Add(snap);
                    }

                    // Cửa hậu mặt Bắc (z >= 26.8), cửa hông Đông Nhà Hale và cổng khóa sân ngoài ranh giới đều khóa trong arena
                    bool arenaLocked = p.z >= 26.8f
                        || d.DoorId == "Door_V2_104_-75"
                        || d.DoorId == "Boundary_LockedGate_E";
                    doors.Add(new DoorSnap
                    {
                        name = d.name,
                        position = p,
                        rotation = d.transform.rotation,
                        lossyScale = d.transform.lossyScale,
                        locked = arenaLocked,
                        colliders = dCols
                    });

                    // Cửa trong dinh thự (y > 9, z > 5, z < 26.8) là ứng viên điểm mốc
                    if (p.y > 9f && p.z > 5f && p.z < 26.8f)
                    {
                        candidates.Add(new CandidateWaypoint
                        {
                            name = d.name,
                            position = p + Vector3.up * 0.2f,
                            floor = p.y > 14.5f ? 1 : 0,
                            nearHide = false,
                            priority = 2
                        });
                    }
                }
            }

            // 2. Trích chỗ trốn HidingSpot
            foreach (var root in roots)
            {
                foreach (var h in root.GetComponentsInChildren<HidingSpot>(false))
                {
                    if (!h.gameObject.activeInHierarchy) continue;
                    Vector3 pos = h.transform.position;
                    Vector3 outPos = h.OutPoint != null ? h.OutPoint.position : pos + h.transform.forward * 1.2f;
                    int fl = pos.y > 14.5f ? 1 : 0;
                    hidingSpots.Add(new RLHidingSpotEntry
                    {
                        name = h.name,
                        position = pos,
                        outPosition = outPos,
                        floor = fl
                    });
                    candidates.Add(new CandidateWaypoint
                    {
                        name = "Hide_" + h.name,
                        position = outPos,
                        floor = fl,
                        nearHide = true,
                        priority = 1
                    });
                }
            }

            // 3. Trích vùng Nhà Hale + điểm spawn Nhà Hale
            foreach (var root in roots)
            {
                var haleObj = FindDeepChild(root.transform, "Pref_Villa2_C");
                if (haleObj != null)
                {
                    var hCols = haleObj.GetComponentsInChildren<Collider>(false);
                    if (hCols.Length > 0)
                    {
                        Bounds b = hCols[0].bounds;
                        for (int i = 1; i < hCols.Length; i++) b.Encapsulate(hCols[i].bounds);
                        // Khớp vùng an toàn Nhà Hale (tầng sinh hoạt y 9..16, tránh vượt quá cửa chính z = -59)
                        haleBounds = new Bounds(
                            new Vector3(b.center.x, 12.2f, -75.0f),
                            new Vector3(Mathf.Min(b.size.x, 46f), 6.5f, 32.0f));
                    }
                }
                var haleSpawn = FindDeepChild(root.transform, "M0_HaleSpawnPoint");
                if (haleSpawn != null)
                    haleEntry = haleSpawn.position;
            }

            // 4. Trích điểm mốc ưu tiên từ RoomMarker, M0_PeakeWaypoints, HK_Waypoints và cầu thang
            foreach (var root in roots)
            {
                foreach (var rm in root.GetComponentsInChildren<RoomMarker>(false))
                {
                    Vector3 p = rm.transform.position;
                    if (p.y < 9f) continue; // bỏ tầng hầm sâu
                    candidates.Add(new CandidateWaypoint
                    {
                        name = rm.name,
                        position = p,
                        floor = p.y > 14.5f ? 1 : 0,
                        nearHide = false,
                        priority = 0
                    });
                }

                var m0Wp = FindDeepChild(root.transform, "M0_PeakeWaypoints");
                if (m0Wp != null)
                {
                    for (int i = 0; i < m0Wp.childCount; i++)
                    {
                        var c = m0Wp.GetChild(i);
                        candidates.Add(new CandidateWaypoint
                        {
                            name = c.name,
                            position = c.position,
                            floor = c.position.y > 14.5f ? 1 : 0,
                            nearHide = false,
                            priority = c.name.StartsWith("WP_Courtyard") ? -1 : 0
                        });
                    }
                }

                var hkWp = FindDeepChild(root.transform, "HK_Waypoints");
                if (hkWp != null)
                {
                    for (int i = 0; i < hkWp.childCount; i++)
                    {
                        var c = hkWp.GetChild(i);
                        candidates.Add(new CandidateWaypoint
                        {
                            name = c.name,
                            position = c.position,
                            floor = c.position.y > 14.5f ? 1 : 0,
                            nearHide = false,
                            priority = 1
                        });
                    }
                }
            }

            // Bổ sung vài điểm mốc tầng trệt + chiếu nghỉ cầu thang để phủ đủ 14-16 điểm tầng trệt
            var extraGround = new (string name, Vector3 pos)[]
            {
                ("GF_MainEntry", new Vector3(80.7f, 11.1f, 8.8f)),
                ("GF_LivingW", new Vector3(71.5f, 11.1f, 10.5f)),
                ("GF_LivingMid", new Vector3(74.5f, 11.1f, 11.5f)),
                ("GF_KitchenDeep", new Vector3(71.5f, 11.1f, 22.0f)),
                ("GF_KitchenN", new Vector3(74.5f, 11.1f, 24.5f)),
                ("GF_HallCenter", new Vector3(86.5f, 11.1f, 15.0f)),
                ("GF_HallNorth", new Vector3(86.5f, 11.1f, 24.5f)),
                ("GF_StudyW", new Vector3(99.5f, 11.1f, 11.5f)),
                ("GF_StudyE", new Vector3(107.5f, 11.1f, 12.0f)),
                ("GF_StairFoot", new Vector3(99.5f, 11.1f, 21.5f)),
                ("GF_StairEast", new Vector3(106.5f, 11.1f, 21.5f)),
                ("GF_Porch", new Vector3(81.0f, 10.6f, 4.0f)),
                ("WP_Courtyard_NorthGate", new Vector3(82.5f, 10.1f, -12.0f)),
                ("WP_Courtyard_Well", new Vector3(84.5f, 10.1f, -24.0f)),
                ("WP_Courtyard_SouthGate", new Vector3(84.5f, 10.1f, -46.0f)),
            };
            foreach (var eg in extraGround)
            {
                candidates.Add(new CandidateWaypoint
                {
                    name = eg.name,
                    position = eg.pos,
                    floor = 0,
                    nearHide = false,
                    priority = 1
                });
            }

            // 5. Trích toàn bộ collider tĩnh hợp lệ trong vùng ExtractionBounds
            foreach (var root in roots)
            {
                if (IsExcludedRoot(root.name)) continue;

                foreach (var col in root.GetComponentsInChildren<Collider>(false))
                {
                    if (!col.enabled || col.isTrigger || !col.gameObject.activeInHierarchy) continue;
                    if (doorColliderSet.Contains(col)) continue;
                    if (ShouldSkipCollider(col)) continue;
                    if (!ExtractionBounds.Intersects(col.bounds)) continue;

                    if (TrySnapCollider(col, out var snap))
                        colliders.Add(snap);
                }
            }
        }

        private static bool IsExcludedRoot(string rootName)
        {
            return rootName == "Player"
                || rootName == "BW_M0_Controller"
                || rootName == "FootstepZones"
                || rootName == "BW_GameSystems"
                || rootName == "BW_NetworkManager"
                || rootName == "Canvas"
                || rootName == "EventSystem"
                || rootName == "DeathScreenManager";
        }

        private static bool ShouldSkipCollider(Collider col)
        {
            if (col.GetComponentInParent<PlayerController>() != null) return true;
            if (col.GetComponentInParent<HousekeeperAI>() != null) return true;
            if (col.GetComponentInParent<HidingSpot>() != null) return true;
            if (col.GetComponentInParent<Pickup>() != null) return true;
            var rb = col.GetComponentInParent<Rigidbody>();
            if (rb != null && !rb.isKinematic) return true;

            Transform t = col.transform;
            while (t != null)
            {
                if (t.name == "MapDuoiLongDat")
                    return true;
                t = t.parent;
            }
            return false;
        }

        private static bool TrySnapCollider(Collider col, out ColliderSnap snap)
        {
            snap = new ColliderSnap
            {
                name = col.gameObject.name,
                position = col.transform.position,
                rotation = col.transform.rotation,
                lossyScale = col.transform.lossyScale,
                layer = col.gameObject.layer
            };

            if (col is BoxCollider bc)
            {
                snap.kind = 0;
                snap.center = bc.center;
                snap.size = bc.size;
                return true;
            }
            if (col is SphereCollider sc)
            {
                snap.kind = 1;
                snap.center = sc.center;
                snap.radius = sc.radius;
                return true;
            }
            if (col is CapsuleCollider cc)
            {
                snap.kind = 2;
                snap.center = cc.center;
                snap.radius = cc.radius;
                snap.height = cc.height;
                snap.direction = cc.direction;
                return true;
            }
            if (col is MeshCollider mc && mc.sharedMesh != null)
            {
                snap.kind = 3;
                snap.sharedMesh = mc.sharedMesh;
                snap.convex = mc.convex;
                return true;
            }
            if (col is TerrainCollider tc && tc.terrainData != null)
            {
                snap.kind = 4;
                snap.terrainData = tc.terrainData;
                return true;
            }
            return false;
        }

        private static GameObject CreateColliderObject(ColliderSnap s, Transform parent)
        {
            var go = new GameObject(s.name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(s.position, s.rotation);
            go.transform.localScale = s.lossyScale;
            go.layer = s.layer;
            go.isStatic = true;

            switch (s.kind)
            {
                case 0:
                    var bc = go.AddComponent<BoxCollider>();
                    bc.center = s.center;
                    bc.size = s.size;
                    break;
                case 1:
                    var sc = go.AddComponent<SphereCollider>();
                    sc.center = s.center;
                    sc.radius = s.radius;
                    break;
                case 2:
                    var cc = go.AddComponent<CapsuleCollider>();
                    cc.center = s.center;
                    cc.radius = s.radius;
                    cc.height = s.height;
                    cc.direction = s.direction;
                    break;
                case 3:
                    var mc = go.AddComponent<MeshCollider>();
                    mc.sharedMesh = s.sharedMesh;
                    mc.convex = s.convex;
                    break;
                case 4:
                    var tc = go.AddComponent<TerrainCollider>();
                    tc.terrainData = s.terrainData;
                    break;
            }
            return go;
        }

        private static void CreateDoorObject(DoorSnap d, Transform parent)
        {
            var go = new GameObject(d.name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(d.position, d.rotation);

            var rlDoor = go.AddComponent<RLDoor>();
            rlDoor.Configure(d.locked);

            if (!d.locked)
            {
                var mod = go.AddComponent<NavMeshModifier>();
                mod.ignoreFromBuild = true;
            }

            if (d.colliders != null)
            {
                for (int i = 0; i < d.colliders.Count; i++)
                {
                    var child = CreateColliderObject(d.colliders[i], go.transform);
                    child.isStatic = false;
                    // Đặt lại transform tuyệt đối khớp gốc vì cha đã có position/rotation
                    child.transform.SetPositionAndRotation(d.colliders[i].position, d.colliders[i].rotation);
                }
            }
        }

        private static List<RLWaypointEntry> SelectWaypointsOnNavMesh(
            List<CandidateWaypoint> candidates,
            Vector3 foyerAnchor,
            int targetCount)
        {
            candidates.Sort((a, b) => a.priority.CompareTo(b.priority));

            var selected = new List<RLWaypointEntry>(targetCount);
            var path = new NavMeshPath();

            // Lần 1: khoảng cách tối thiểu 3.2m để rải đều cả hai tầng
            float[] minDists = { 3.2f, 2.2f, 1.4f };
            int targetF1 = 14;
            int targetF2 = targetCount - targetF1; // 18

            int countF1 = 0, countF2 = 0;

            foreach (float minD in minDists)
            {
                foreach (var c in candidates)
                {
                    if (selected.Count >= targetCount) break;
                    if (c.floor == 0 && countF1 >= targetF1 && minD > 2.0f) continue;
                    if (c.floor == 1 && countF2 >= targetF2 && minD > 2.0f) continue;

                    if (!NavMesh.SamplePosition(c.position, out var hit, 2.2f, NavMesh.AllAreas))
                        continue;

                    Vector3 pos = hit.position;
                    int actualFloor = pos.y > 14.5f ? 1 : 0;
                    if (actualFloor != c.floor) continue;

                    // Không đặt điểm mốc trong Nhà Hale (giữ các điểm mốc ngoài sân z >= -49)
                    if (pos.z < -49f) continue;

                    // Kiểm tra đi tới được từ Sảnh Chính
                    if (!NavMesh.CalculatePath(foyerAnchor, pos, NavMesh.AllAreas, path)
                        || path.status != NavMeshPathStatus.PathComplete)
                        continue;

                    bool tooClose = false;
                    for (int i = 0; i < selected.Count; i++)
                    {
                        if (selected[i].floor == actualFloor && Vector3.Distance(selected[i].position, pos) < minD)
                        {
                            tooClose = true;
                            break;
                        }
                    }
                    if (tooClose) continue;

                    selected.Add(new RLWaypointEntry
                    {
                        name = c.name,
                        position = pos,
                        floor = actualFloor,
                        nearHidingSpot = c.nearHide
                    });
                    if (actualFloor == 0) countF1++; else countF2++;
                }
            }

            // Đưa điểm tầng trệt lên đầu danh sách để dễ nhìn & nhất quán
            selected.Sort((a, b) => a.floor != b.floor ? a.floor.CompareTo(b.floor) : string.CompareOrdinal(a.name, b.name));
            return selected;
        }

        private static Transform FindDeepChild(Transform root, string targetName)
        {
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindDeepChild(root.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }

        private static void EnsureFolder(string assetDir)
        {
            string[] parts = assetDir.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
