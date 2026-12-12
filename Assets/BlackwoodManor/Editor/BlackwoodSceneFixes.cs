using Blackwood.Lighting;
using UnityEditor;
using UnityEngine;

namespace Blackwood.EditorTools
{
    /// <summary>
    /// Các sửa lỗi vặt trên vật thể của map gốc MapKinhDi, dựng lại mỗi lần chạy converter (trước đây chỉ sửa tay trong BW_Main,
    /// Antigravity 2026-12-01, nên lệnh Convert sẽ làm mất). Gọi gần cuối converter, sau mọi builder và trước khi bake probe.
    /// </summary>
    public static class BlackwoodSceneFixes
    {
        const string BulbMatPath = "Assets/BlackwoodManor/Materials/M_BW_LampBulb.mat";
        static readonly Color BulbEmission = new Color(1.5f, 0.95f, 0.35f);

        public static string Apply()
        {
            int deathScreens = RemoveDeadDeathScreen();
            int boards = FixMirroredBillboards();
            int lamps = FixStreetLamps();
            int missing = RemoveMissingScripts();
            return $"Scene fixes: DeathScreen thừa {deathScreens}, biển bị lật {boards}, đèn đường {lamps}, component mất script {missing}";
        }

        // Canvas của map gốc có sẵn một DeathScreen cũ không còn ai dùng (màn chết do DeathScreenManager dựng)
        static int RemoveDeadDeathScreen()
        {
            var cv = GameObject.Find("Canvas");
            var ds = cv != null ? cv.transform.Find("DeathScreen") : null;
            if (ds == null) return 0;
            Object.DestroyImmediate(ds.gameObject);
            return 1;
        }

        // Biển quảng cáo cạnh đường bị đặt scale âm trong map gốc → chữ ngược gương, mặt sau bị lộn trong ra ngoài
        static int FixMirroredBillboards()
        {
            int n = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith("Struct_Billboard", System.StringComparison.OrdinalIgnoreCase)) continue;
                var s = t.localScale;
                if (s.x >= 0 && s.y >= 0 && s.z >= 0) continue;
                t.localScale = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                n++;
            }
            return n;
        }

        // Đèn đường Prop_Lamp_*: PeriodicFlickerLight từng làm sáng rực cả thân cột (lưới đèn chỉ có 1 vật liệu).
        // Thay bằng một bóng đèn nhỏ phát sáng riêng, chập chờn theo đèn.
        static int FixStreetLamps()
        {
            var mat = BulbMaterial();
            int n = 0;
            foreach (var f in Object.FindObjectsByType<PeriodicFlickerLight>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var lamp = f.transform.parent;
                if (lamp == null || !lamp.name.StartsWith("Prop_Lamp_")) continue;
                foreach (var r in lamp.GetComponentsInChildren<Renderer>(true)) r.SetPropertyBlock(null);
                var old = f.transform.Find("BW_Bulb");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bulb.name = "BW_Bulb";
                Object.DestroyImmediate(bulb.GetComponent<Collider>());
                bulb.transform.SetParent(f.transform, false);
                bulb.transform.localPosition = Vector3.zero;
                bulb.transform.localScale = new Vector3(0.065f, 0.085f, 0.065f);
                var mr = bulb.GetComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var so = new SerializedObject(f);
                so.FindProperty("emissiveRenderer").objectReferenceValue = mr;
                so.FindProperty("baseEmissionColor").colorValue = BulbEmission;
                so.ApplyModifiedPropertiesWithoutUndo();
                var light = f.GetComponent<Light>();
                if (light != null) light.intensity = 1.6f;
                n++;
            }
            return n;
        }

        static Material BulbMaterial()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(BulbMatPath);
            if (m == null)
            {
                BlackwoodDataBuilder.EnsureFolder("Assets/BlackwoodManor/Materials");
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, BulbMatPath);
            }
            m.SetColor("_BaseColor", new Color(1f, 0.92f, 0.72f));
            m.SetFloat("_Smoothness", 0.2f);
            // Unity 6 tự tắt _EMISSION nếu cờ GI là EmissiveIsBlack (bản sửa tay trước đây bị đúng lỗi này → bóng không sáng)
            BlackwoodMaterialUtil.Emissive(m, BulbEmission);
            BlackwoodMaterialUtil.Validate(m);
            AssetDatabase.SaveAssetIfDirty(m);
            return m;
        }

        // Component trỏ tới script đã xóa (vd. ArmIKAnimatorBridge trên Player/civilian_girl) gây cảnh báo và có thể làm
        // Unity tự biên dịch lại giữa lúc Play. Dọn cả bản ghi component rỗng còn sót trong m_Component.
        static int RemoveMissingScripts()
        {
            int n = 0;
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0)
                        n += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                }
            var girl = GameObject.Find("Player/civilian_girl");
            if (girl != null)
            {
                var so = new SerializedObject(girl);
                var arr = so.FindProperty("m_Component");
                for (int i = arr.arraySize - 1; i >= 0; i--)
                    if (arr.GetArrayElementAtIndex(i).FindPropertyRelative("component").objectReferenceValue == null)
                    { arr.DeleteArrayElementAtIndex(i); n++; }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return n;
        }
    }
}
