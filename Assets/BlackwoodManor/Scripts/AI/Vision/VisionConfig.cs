using Unity.InferenceEngine;
using UnityEngine;

namespace Blackwood.AI
{
    public sealed class VisionConfig : ScriptableObject
    {
        public ModelAsset desktopModel;
        public ModelAsset androidModel;
        [Range(0.01f, 1f)] public float confidence = 0.25f;
        [Range(0.01f, 1f)] public float nmsIou = 0.45f;
        [Range(0.01f, 1f)] public float distantPeakeHeight = 0.2f;
    }
}
