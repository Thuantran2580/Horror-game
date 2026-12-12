using System.Collections.Generic;
using System.Linq;
using Blackwood.AI;
using Blackwood.Core;
using Blackwood.Net;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Blackwood.EditorTools
{
    /// <summary>
    /// Công cụ dựng hạ tầng mạng Co-op N1 trên scene đang mở (BW_Main):
    /// 1) Ghi bổ sung các khóa chữ co-op (vi+en) vào BW_TextTable.asset.
    /// 2) Dựng prefab mạng Assets/BlackwoodManor/Prefabs/Net/BW_NetPlayerProxy.prefab (tái dùng thân Evelyn/Alex + PlayerAnim, không sửa asset gốc).
    /// 3) Tạo danh sách prefab mạng BW_NetworkPrefabs.asset và đặt BW_NetworkManager (NetworkManager + UnityTransport cổng 7777 + CoopSessionManager) vào BW_Main.
    /// Chạy lại an toàn (idempotent).
    /// </summary>
    public static class BlackwoodNetBuilder
    {
        public const string ManagerName = "BW_NetworkManager";
        public const string ProxyDir = "Assets/BlackwoodManor/Prefabs/Net";
        public const string ProxyPrefabPath = ProxyDir + "/BW_NetPlayerProxy.prefab";
        public const string NetPrefabsListPath = "Assets/BlackwoodManor/Data/Configs/BW_NetworkPrefabs.asset";
        public const string TextTablePath = "Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset";
        public const string NetMatDir = "Assets/BlackwoodManor/Materials/Net";
        public const string LensMatPath = NetMatDir + "/M_BW_ProxyFlashlightLens.mat";

        private static readonly HashSet<string> EvelynOnlyPartNames = new HashSet<string>
        {
            "shirt_t", "pant", "chest", "boot_left", "boot_right", "head_01", "hair",
            "eye_left", "eye_right", "eyelashes_left", "eyelashes_right", "teeth_up", "teeth_down", "tongue"
        };

        private static readonly HashSet<string> AlexOnlyPartNames = new HashSet<string>
        {
            "PL_Alex_Body", "PL_Alex_Head", "PL_Glove_L", "PL_Glove_R"
        };

        [MenuItem("Blackwood/Build/Net Setup")]
        public static void BuildMenu()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("BlackwoodNetBuilder: Không sửa scene/prefab khi đang Play Mode!");
                return;
            }
            string report = BuildInActiveScene(saveScene: true);
            Debug.Log(report);
        }

        public static string BuildInActiveScene(bool saveScene)
        {
            if (EditorApplication.isPlaying)
                return "BlackwoodNetBuilder: ERROR đang ở Play Mode.";

            int keysAdded = UpdateTextTable();
            var proxyPrefab = BuildNetPlayerProxyPrefab();
            if (proxyPrefab == null)
                return "BlackwoodNetBuilder: ERROR không tạo được BW_NetPlayerProxy.prefab.";

            var prefabsList = BuildNetworkPrefabsList(proxyPrefab);
            SetupNetworkManagerInScene(proxyPrefab, prefabsList);
            WirePeake();

            AssetDatabase.SaveAssets();
            if (saveScene)
            {
                var sc = EditorSceneManager.GetActiveScene();
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc);
            }

            return $"BlackwoodNetBuilder: OK | TextKeys={keysAdded} | Proxy={ProxyPrefabPath} | Manager={ManagerName} (UDP {CoopRules.DefaultPort}, max {CoopRules.MaxPlayers}).";
        }

        private static int UpdateTextTable()
        {
            var table = AssetDatabase.LoadAssetAtPath<TextTable>(TextTablePath);
            if (table == null)
            {
                Debug.LogWarning("BlackwoodNetBuilder: Không tìm thấy " + TextTablePath);
                return 0;
            }

            var pairs = new (string key, string vi, string en)[]
            {
                ("ui.coop", "Chơi cùng bạn", "Play With Friend"),
                ("net.lobby_title", "CHƠI CÙNG BẠN", "CO-OP LOBBY"),
                ("net.lobby_roles", "Chủ phòng: Evelyn  |  Người vào: Alex  |  Bản B (2 ngày)", "Host: Evelyn  |  Client: Alex  |  Plan B (2 days)"),
                ("net.ip_label", "Địa chỉ IP máy chủ", "Host IP Address"),
                ("net.host_btn", "Tạo phòng (Host)", "Create Room (Host)"),
                ("net.join_btn", "Vào phòng", "Join Room"),
                ("net.cancel_btn", "Huỷ", "Cancel"),
                ("net.status_idle", "Chọn Tạo phòng hoặc nhập IP để Vào phòng.", "Choose Create Room or enter an IP to Join."),
                ("net.status_hosting", "Đang mở phòng (UDP {0})... Chờ người chơi thứ 2.", "Hosting room (UDP {0})... Waiting for player 2."),
                ("net.status_connecting", "Đang kết nối tới {0}:{1}...", "Connecting to {0}:{1}..."),
                ("net.status_connected", "Đã kết nối! Đang vào dinh thự Blackwood...", "Connected! Entering Blackwood Manor..."),
                ("net.error_invalid_ip", "Địa chỉ IP không hợp lệ (vd: 127.0.0.1).", "Invalid IP address (e.g. 127.0.0.1)."),
                ("net.error_no_manager", "Thiếu BW_NetworkManager trong scene.", "Missing BW_NetworkManager in scene."),
                ("net.error_host_failed", "Không thể mở phòng trên cổng 7777.", "Failed to host room on port 7777."),
                ("net.error_join_failed", "Không thể khởi tạo kết nối khách.", "Failed to start client connection."),
                ("net.toast.left", "Bạn đã rời phòng co-op.", "You left the co-op room."),
                ("net.toast.disconnected", "Mất kết nối tới phòng co-op.", "Disconnected from co-op room."),
                ("net.toast.peer_left", "Người chơi kia đã rời phòng.", "The other player left the room."),
                ("net.toast.room_full", "Phòng đã đủ 2 người chơi.", "Room is full (max 2 players)."),
                ("net.toast.timeout", "Hết thời gian kết nối tới máy chủ.", "Connection to host timed out."),
                ("net.toast.transport_error", "Lỗi đường truyền mạng, đã trở về menu.", "Network transport error, returned to menu.")
            };

            foreach (var p in pairs)
                table.Set(p.key, p.vi, p.en);

            EditorUtility.SetDirty(table);
            return pairs.Length;
        }

        // Dùng riêng cho N2 trên BW_Main đang mở, không dựng lại proxy hay NetworkManager.
        public static void WirePeake()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/BlackwoodManor/Scenes/BW_Main.unity")
                throw new System.InvalidOperationException("N2 yêu cầu BW_Main trong Edit Mode.");
            var hk = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<HousekeeperAI>(true)).Single();
            var nm = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<NetworkManager>(true)).Single();
            var go = hk.gameObject;
            if (!go.TryGetComponent<NetworkObject>(out _)) go.AddComponent<NetworkObject>();
            if (!go.TryGetComponent<NetworkTransform>(out var nt)) nt = go.AddComponent<NetworkTransform>();
            nt.AuthorityMode = NetworkTransform.AuthorityModes.Server;
            nt.SyncScaleX = nt.SyncScaleY = nt.SyncScaleZ = false;
            if (!go.TryGetComponent<NetworkAnimator>(out var na)) na = go.AddComponent<NetworkAnimator>();
            var animator = new SerializedObject(hk).FindProperty("animator").objectReferenceValue as Animator;
            if (animator == null || animator.runtimeAnimatorController == null)
                throw new System.InvalidOperationException("Bà Peake thiếu Animator hoặc bộ điều khiển.");
            // OnValidate của NGO dựng bảng tham số phải đồng bộ, gồm tốc độ đi/chạy.
            var serializedAnimator = new SerializedObject(na);
            serializedAnimator.FindProperty("m_Animator").objectReferenceValue = animator;
            serializedAnimator.ApplyModifiedPropertiesWithoutUndo();
            if (!go.TryGetComponent<NetPeake>(out _)) go.AddComponent<NetPeake>();
            nm.NetworkConfig.EnableSceneManagement = true;
            foreach (var component in new Component[] { nm, nt, na })
                EditorUtility.SetDirty(component);
            EditorSceneManager.MarkSceneDirty(scene);
            UpdateN2Text();
        }

        public static void UpdateN2Text()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("N2 yêu cầu Edit Mode.");
            var table = AssetDatabase.LoadAssetAtPath<TextTable>(TextTablePath);
            table.Set("net.sleep.waiting", "Đang chờ người kia…", "Waiting for the other player…");
            EditorUtility.SetDirty(table);
            AssetDatabase.SaveAssetIfDirty(table);
        }

        private static Material BuildLensMaterial()
        {
            BlackwoodDataBuilder.EnsureFolder(NetMatDir);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(LensMatPath);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, LensMatPath);
            }
            else
            {
                mat.shader = shader;
            }
            mat.SetColor("_BaseColor", new Color(1f, 0.98f, 0.90f, 1f));
            mat.SetFloat("_Smoothness", 0.9f);
            BlackwoodMaterialUtil.Emissive(mat, new Color(2.5f, 2.35f, 1.9f));
            BlackwoodMaterialUtil.Validate(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject BuildNetPlayerProxyPrefab()
        {
            var player = GameObject.Find("Player");
            if (player == null)
            {
                Debug.LogError("BlackwoodNetBuilder: Không tìm thấy GameObject 'Player' trong scene để tái dùng thân nhân vật.");
                return null;
            }

            Transform srcGirl = null;
            for (int i = 0; i < player.transform.childCount; i++)
            {
                var ch = player.transform.GetChild(i);
                if (ch.name == "civilian_girl") { srcGirl = ch; break; }
            }
            if (srcGirl == null)
            {
                Debug.LogError("BlackwoodNetBuilder: Không tìm thấy con 'civilian_girl' trên Player.");
                return null;
            }

            BlackwoodDataBuilder.EnsureFolder(ProxyDir);
            var lensMat = BuildLensMaterial();

            var root = new GameObject("BW_NetPlayerProxy");
            try
            {
                var netObj = root.AddComponent<NetworkObject>();
                var netTransform = root.AddComponent<NetworkTransform>();
                ConfigureOwnerNetworkTransform(netTransform);

                // Nhân bản mô hình thân nhân vật sẵn có (gồm Evelyn + Alex 3D body + Animator PlayerAnim)
                var visual = Object.Instantiate(srcGirl.gameObject, root.transform);
                visual.name = "Visual";
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one;

                StripNonVisualComponents(visual);

                // Bật hiển thị đầy đủ đầu/tóc/thân cho góc nhìn người chơi kia (không ShadowsOnly)
                var allSmrs = visual.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                var evelynOnly = new List<Renderer>();
                var alexOnly = new List<Renderer>();
                var bodyRs = new List<Renderer>();
                var bodySlots = new List<int>();
                var skinRs = new List<Renderer>();
                var skinSlots = new List<int>();

                foreach (var smr in allSmrs)
                {
                    smr.shadowCastingMode = ShadowCastingMode.On;
                    smr.updateWhenOffscreen = true;
                    smr.enabled = true;

                    if (EvelynOnlyPartNames.Contains(smr.name)) evelynOnly.Add(smr);
                    if (AlexOnlyPartNames.Contains(smr.name)) alexOnly.Add(smr);

                    var mats = smr.sharedMaterials;
                    for (int m = 0; m < mats.Length; m++)
                    {
                        if (mats[m] == null) continue;
                        string mn = mats[m].name;
                        if (mn == "body" || (mn.StartsWith("M_PL_") && mn.EndsWith("_Body")))
                        {
                            bodyRs.Add(smr);
                            bodySlots.Add(m);
                        }
                        else if (mn == "body_skin" || (mn.StartsWith("M_PL_") && mn.EndsWith("_Skin")))
                        {
                            skinRs.Add(smr);
                            skinSlots.Add(m);
                        }
                    }
                }

                var anim = visual.GetComponent<Animator>();
                if (anim != null)
                {
                    anim.applyRootMotion = false;
                    anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                }

                // Cụm đèn Spot riêng phản ánh đèn pin của người kia (không dùng chung hay sửa FlashlightItem)
                var mount = new GameObject("FlashlightMount");
                mount.transform.SetParent(visual.transform, false);
                mount.transform.localPosition = new Vector3(0.20f, 1.38f, 0.28f);
                mount.transform.localRotation = Quaternion.identity;

                var spotGo = new GameObject("ProxySpotLight");
                spotGo.transform.SetParent(mount.transform, false);
                spotGo.transform.localPosition = Vector3.zero;
                spotGo.transform.localRotation = Quaternion.identity;
                var spot = spotGo.AddComponent<Light>();
                spot.type = LightType.Spot;
                spot.color = new Color(1.0f, 0.976f, 0.902f);
                spot.intensity = 28f;
                spot.range = 36f;
                spot.spotAngle = 58f;
                spot.innerSpotAngle = 26f;
                spot.shadows = LightShadows.None;
                spot.enabled = false;

                // Thấu kính phát sáng nhỏ để nhìn trực diện thấy ngay đèn pin đối phương đang bật
                var lensGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                lensGo.name = "FlashlightLens";
                Object.DestroyImmediate(lensGo.GetComponent<Collider>());
                lensGo.transform.SetParent(mount.transform, false);
                lensGo.transform.localPosition = new Vector3(0f, 0f, 0.04f);
                lensGo.transform.localScale = Vector3.one * 0.09f;
                var lensRend = lensGo.GetComponent<MeshRenderer>();
                lensRend.sharedMaterial = lensMat;
                lensRend.shadowCastingMode = ShadowCastingMode.Off;
                lensRend.enabled = false;

                var proxy = root.AddComponent<NetPlayerProxy>();
                var so = new SerializedObject(proxy);
                so.FindProperty("visualRoot").objectReferenceValue = visual;
                so.FindProperty("proxyAnimator").objectReferenceValue = anim;
                so.FindProperty("flashlightMount").objectReferenceValue = mount.transform;
                so.FindProperty("proxySpotLight").objectReferenceValue = spot;
                so.FindProperty("flashlightLensRenderer").objectReferenceValue = lensRend;

                SetObjectArray(so.FindProperty("evelynOnlyRenderers"), evelynOnly);
                SetObjectArray(so.FindProperty("alexOnlyRenderers"), alexOnly);
                SetObjectArray(so.FindProperty("bodyMaterialRenderers"), bodyRs);
                SetIntArray(so.FindProperty("bodyMaterialSlots"), bodySlots);
                SetObjectArray(so.FindProperty("skinMaterialRenderers"), skinRs);
                SetIntArray(so.FindProperty("skinMaterialSlots"), skinSlots);

                so.FindProperty("evelynBodyMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/BlackwoodManor/Materials/Player/M_PL_Evelyn_Body.mat");
                so.FindProperty("alexBodyMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/BlackwoodManor/Materials/Player/M_PL_Alex_Body.mat");
                so.FindProperty("evelynSkinMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/BlackwoodManor/Materials/Player/M_PL_Evelyn_Skin.mat");
                so.FindProperty("alexSkinMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/BlackwoodManor/Materials/Player/M_PL_Alex_Skin.mat");
                so.ApplyModifiedPropertiesWithoutUndo();

                // Tránh warning khi lưu prefab NetworkObject
                EditorUtility.SetDirty(netObj);

                var prefab = PrefabUtility.SaveAsPrefabAsset(root, ProxyPrefabPath);
                AssetDatabase.ImportAsset(ProxyPrefabPath, ImportAssetOptions.ForceUpdate);
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void ConfigureOwnerNetworkTransform(NetworkTransform nt)
        {
            nt.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
            nt.SyncPositionX = true;
            nt.SyncPositionY = true;
            nt.SyncPositionZ = true;
            nt.SyncRotAngleX = false;
            nt.SyncRotAngleY = true;
            nt.SyncRotAngleZ = false;
            nt.SyncScaleX = false;
            nt.SyncScaleY = false;
            nt.SyncScaleZ = false;
            nt.Interpolate = true;
            nt.PositionThreshold = 0.01f;
            nt.RotAngleThreshold = 0.5f;
        }

        private static void StripNonVisualComponents(GameObject visual)
        {
            // Gỡ toàn bộ RigBuilder / IK / Audio / Light / Collider / Camera thừa khỏi bản sao hiển thị
            var allComps = visual.GetComponentsInChildren<Component>(true);
            for (int i = allComps.Length - 1; i >= 0; i--)
            {
                var c = allComps[i];
                if (c == null) continue;
                if (c is Transform || c is SkinnedMeshRenderer || c is MeshFilter || c is MeshRenderer || c is Animator)
                    continue;
                Object.DestroyImmediate(c);
            }

            // Gỡ các node phụ không phải xương/mesh như rig/held-item gắn từ Player nếu có
            var toRemove = new List<GameObject>();
            foreach (var t in visual.GetComponentsInChildren<Transform>(true))
            {
                if (t == visual.transform) continue;
                if (t.name.Contains("Rig") || t.name.Contains("Flashlight") || t.name.Contains("HeldItem") || t.name.Contains("Camera"))
                    toRemove.Add(t.gameObject);
            }
            foreach (var go in toRemove)
                if (go != null) Object.DestroyImmediate(go);
        }

        private static NetworkPrefabsList BuildNetworkPrefabsList(GameObject proxyPrefab)
        {
            var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(NetPrefabsListPath);
            if (list == null)
            {
                list = ScriptableObject.CreateInstance<NetworkPrefabsList>();
                AssetDatabase.CreateAsset(list, NetPrefabsListPath);
            }

            bool exists = list.PrefabList.Any(p => p != null && p.Prefab == proxyPrefab);
            if (!exists)
                list.Add(new NetworkPrefab { Prefab = proxyPrefab });

            EditorUtility.SetDirty(list);
            return list;
        }

        private static void SetupNetworkManagerInScene(GameObject proxyPrefab, NetworkPrefabsList prefabsList)
        {
            var existing = GameObject.Find(ManagerName);
            if (existing != null) Object.DestroyImmediate(existing);

            var go = new GameObject(ManagerName);
            var nm = go.AddComponent<NetworkManager>();
            var utp = go.AddComponent<UnityTransport>();
            var session = go.AddComponent<CoopSessionManager>();

            utp.SetConnectionData(CoopRules.DefaultAddress, CoopRules.DefaultPort, "0.0.0.0");

            if (nm.NetworkConfig == null)
                nm.NetworkConfig = new NetworkConfig();
            nm.NetworkConfig.NetworkTransport = utp;
            nm.NetworkConfig.PlayerPrefab = proxyPrefab;
            nm.NetworkConfig.ConnectionApproval = true;
            nm.NetworkConfig.EnableSceneManagement = true;

            // Đồng bộ qua SerializedObject để Unity YAML lưu chắc chắn
            var so = new SerializedObject(nm);
            var cfg = so.FindProperty("NetworkConfig");
            if (cfg != null)
            {
                var trProp = cfg.FindPropertyRelative("NetworkTransport");
                if (trProp != null) trProp.objectReferenceValue = utp;
                var ppProp = cfg.FindPropertyRelative("PlayerPrefab");
                if (ppProp != null) ppProp.objectReferenceValue = proxyPrefab;
                var caProp = cfg.FindPropertyRelative("ConnectionApproval");
                if (caProp != null) caProp.boolValue = true;
                var smProp = cfg.FindPropertyRelative("EnableSceneManagement");
                if (smProp != null) smProp.boolValue = true;

                var prefabsProp = cfg.FindPropertyRelative("Prefabs");
                var listsProp = prefabsProp != null ? prefabsProp.FindPropertyRelative("NetworkPrefabsLists") : null;
                if (listsProp != null)
                {
                    listsProp.arraySize = 1;
                    listsProp.GetArrayElementAtIndex(0).objectReferenceValue = prefabsList;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            var sso = new SerializedObject(session);
            sso.FindProperty("defaultPort").intValue = CoopRules.DefaultPort;
            sso.FindProperty("maxPlayers").intValue = CoopRules.MaxPlayers;
            sso.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(go);
            EditorUtility.SetDirty(nm);
            EditorUtility.SetDirty(utp);
            EditorUtility.SetDirty(session);
        }

        private static void SetObjectArray(SerializedProperty prop, List<Renderer> list)
        {
            if (prop == null) return;
            prop.arraySize = list.Count;
            for (int i = 0; i < list.Count; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
        }

        private static void SetIntArray(SerializedProperty prop, List<int> list)
        {
            if (prop == null) return;
            prop.arraySize = list.Count;
            for (int i = 0; i < list.Count; i++)
                prop.GetArrayElementAtIndex(i).intValue = list[i];
        }
    }
}
