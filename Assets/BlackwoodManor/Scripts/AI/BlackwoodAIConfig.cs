using UnityEngine;

namespace Blackwood.AI
{
    public sealed class BlackwoodAIConfig : ScriptableObject
    {
        [Header("Ollama")]
        public string url = "http://127.0.0.1:11434";
        public string model = "qwen2.5:1.5b";
        [Range(1, 30)] public int timeoutSeconds = 8;
        [Range(16, 160)] public int maxTokens = 80;
        [Range(0f, 1f)] public float temperature = 0.4f;

        [Header("Đạo diễn")]
        [Range(0f, 0.15f)] public float patrolSpeedRange = 0.15f;
        [Range(0f, 0.5f)] public float patrolRestRange = 0.25f;
        [Range(0f, 1f)] public float nearbyVisitChance = 0.45f;

        [Header("Co-op")]
        [Min(0.01f)] public float coopSpeed = 1.15f;
        [Min(0.01f)] public float coopHearing = 1.3f;
        [Min(0.01f)] public float coopSight = 1.1f;
        [Min(0.01f)] public float coopRest = 0.7f;
        [Min(0.01f)] public float coopBlind = 0.8f;
        [Min(0f)] public float isolationDistance = 12f;
    }
}
