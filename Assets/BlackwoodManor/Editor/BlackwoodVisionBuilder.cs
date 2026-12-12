using System;
using Blackwood.AI;
using Blackwood.Core;
using Unity.InferenceEngine;
using UnityEditor;
using UnityEngine;

namespace Blackwood.EditorTools
{
    public static class BlackwoodVisionBuilder
    {
        private const string ConfigPath = "Assets/BlackwoodManor/Data/Configs/BW_VisionConfig.asset";
        private const string ModelDirectory = "Assets/BlackwoodManor/ML/";

        public static void FillText(TextTable table)
        {
            table.Set("vision.peake", "Bà Peake", "Mrs. Peake");
            table.Set("vision.wisp", "Linh hồn", "Spirit");
            table.Set("vision.pickup", "Vật phẩm", "Item");
            table.Set("vision.hiding_spot", "Chỗ trốn", "Hiding spot");
            table.Set("vision.door", "Cửa", "Door");
            table.Set("vision.label", "{0} {1}%", "{0} {1}%");
            table.Set("debug.vision.stats",
                "YOLO | {0} khung | {1:0.0} ms/lần | FPS bật {2:0.0} / tắt {3:0.0}",
                "YOLO | {0} boxes | {1:0.0} ms/run | FPS on {2:0.0} / off {3:0.0}");
        }

        public static YoloDetector Wire(GameObject systems)
        {
            var desktop = AssetDatabase.LoadAssetAtPath<ModelAsset>(ModelDirectory + "BW_YOLO.onnx");
            var android = AssetDatabase.LoadAssetAtPath<ModelAsset>(ModelDirectory + "BW_YOLO_320.onnx");
            if (desktop == null || android == null) throw new InvalidOperationException("Thiếu hai model ONNX của Ống kính AI.");

            var config = AssetDatabase.LoadAssetAtPath<VisionConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<VisionConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }
            config.desktopModel = desktop;
            config.androidModel = android;
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssetIfDirty(config);

            var detector = systems.GetComponent<YoloDetector>();
            if (detector == null) detector = systems.AddComponent<YoloDetector>();
            var serialized = new SerializedObject(detector);
            serialized.FindProperty("config").objectReferenceValue = config;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(detector);
            return detector;
        }
    }
}
