using Blackwood.Core;
using Blackwood.Interaction;
using UnityEngine;

namespace Blackwood.Story
{
    /// <summary>
    /// Điểm trả vật nguyện vọng tách khỏi đốm sáng (vd. Đồng hồ lớn tầng 2 nhận Bản đồ phấn của Toby).
    /// Khi hoàn thành nguyện vọng, phát hiệu ứng giải thoát >= 2 giây ngay tại điểm trả và đồng bộ ẩn đốm sáng của em.
    /// </summary>
    public class StoryWishTargetInteractable : MonoBehaviour, IInteractable
    {
        public const float ReleaseDurationSeconds = StoryChildWisp.ReleaseDurationSeconds;

        [SerializeField] private string childKey = "toby";
        [SerializeField] private GameObject placedWishVisual;
        [SerializeField] private Transform releaseOrb;
        [SerializeField] private Light releaseLight;
        [SerializeField] private Color releaseStartColor = new Color(0.88f, 0.68f, 0.24f);
        [SerializeField] private Color releaseEndColor = new Color(1.0f, 0.96f, 0.80f);
        [SerializeField] private Vector3 releaseBaseLocalPos = new Vector3(0.32f, 1.18f, 0f);
        [SerializeField] private string promptDeliverKey = "story.prompt.toby_clock_deliver";
        [SerializeField] private string promptNeedWishKey = "story.prompt.toby_clock_need_map";
        [SerializeField] private string promptNeedRelicKey = "story.prompt.toby_clock_need_calm";
        [SerializeField] private string toastFreedKey = "story.toast.toby_freed";
        [SerializeField] private string subFreedKey = "story.sub.toby_freed";
        [SerializeField] private string toastNotReadyKey = "story.toast.wish_not_ready";

        private bool releasing;
        private bool networkWasReleasing;
        private float releaseElapsed;
        private Renderer orbRenderer;
        private ParticleSystem orbParticles;
        private MaterialPropertyBlock orbMpb;
        private bool cached;

        public string ChildKey => childKey;
        public bool IsReleasing => releasing;
        public float ReleaseProgress01 => releasing ? Mathf.Clamp01(releaseElapsed / ReleaseDurationSeconds) : 0f;
        public bool IsReleaseVisualVisible => (releaseOrb != null && releaseOrb.gameObject.activeSelf) || (releaseLight != null && releaseLight.enabled);
        public bool IsPlacedVisualVisible => placedWishVisual != null && placedWishVisual.activeSelf;

        public void ApplyNetworkRelease(bool active)
        {
            if (active && !networkWasReleasing) StartReleaseEffect();
            networkWasReleasing = active;
        }

        public void Configure(
            string key,
            GameObject placedVisual,
            Transform orb,
            Light lightComp,
            Color startCol,
            Vector3 baseLocalPos)
        {
            childKey = key;
            placedWishVisual = placedVisual;
            releaseOrb = orb;
            releaseLight = lightComp;
            releaseStartColor = startCol;
            releaseBaseLocalPos = baseLocalPos;
        }

        private void Awake() => Cache();

        private void Start()
        {
            Cache();
            SyncFromLoop();
        }

        private void Cache()
        {
            if (cached) return;
            cached = true;
            if (releaseOrb != null)
            {
                orbRenderer = releaseOrb.GetComponent<Renderer>();
                orbParticles = releaseOrb.GetComponent<ParticleSystem>();
            }
            orbMpb = new MaterialPropertyBlock();
        }

        public void SyncFromLoop()
        {
            Cache();
            var ctrl = M0SliceController.Instance;
            bool freed = ctrl != null && ctrl.Active && ctrl.Loop != null && ctrl.Loop.IsChildFreed(childKey);
            if (placedWishVisual != null)
                placedWishVisual.SetActive(freed);
            if (!releasing)
                HideReleaseEffect();
        }

        private void HideReleaseEffect()
        {
            releasing = false;
            if (orbParticles != null)
                orbParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (releaseOrb != null) releaseOrb.gameObject.SetActive(false);
            if (releaseLight != null) releaseLight.enabled = false;
        }

        private void StartReleaseEffect()
        {
            Cache();
            releasing = true;
            releaseElapsed = 0f;
            if (releaseOrb != null)
            {
                releaseOrb.gameObject.SetActive(true);
                releaseOrb.localPosition = releaseBaseLocalPos;
            }
            if (releaseLight != null)
            {
                releaseLight.enabled = true;
                releaseLight.transform.localPosition = releaseBaseLocalPos;
            }
            if (orbParticles != null)
            {
                var main = orbParticles.main;
                main.startSpeed = 1.05f;
                main.startLifetime = 1.35f;
                main.startSize = 0.06f;
                main.startColor = Color.Lerp(releaseStartColor, releaseEndColor, 0.45f);
                main.maxParticles = 64;
                var em = orbParticles.emission;
                em.rateOverTime = 40f;
                if (!orbParticles.isPlaying) orbParticles.Play();
                orbParticles.Emit(28);
            }
        }

        private void Update()
        {
            if (!GameFlow.IsPlaying) return;
            if (!releasing) return;

            var ctrl = M0SliceController.Instance;
            if (ctrl == null || !ctrl.Active || ctrl.Loop == null)
            {
                HideReleaseEffect();
                return;
            }

            releaseElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(releaseElapsed / ReleaseDurationSeconds);
            float smooth = t * t * (3f - 2f * t);

            float rise = Mathf.Lerp(0f, 1.55f, smooth);
            float swirl = (1f - t) * 0.12f;
            Vector3 localPos = releaseBaseLocalPos + new Vector3(
                Mathf.Sin(t * 9.5f) * swirl,
                rise,
                Mathf.Cos(t * 9.5f) * swirl);

            float scale = t < 0.35f
                ? Mathf.Lerp(0.18f, 0.34f, t / 0.35f)
                : Mathf.Lerp(0.34f, 0.015f, (t - 0.35f) / 0.65f);

            Color curCol = Color.Lerp(releaseStartColor, releaseEndColor, Mathf.Clamp01(t * 1.25f));
            float fadeOut = t < 0.45f ? 1f : Mathf.Clamp01(1f - (t - 0.45f) / 0.55f);
            float emissionBoost = t < 0.35f
                ? Mathf.Lerp(2.4f, 5.2f, t / 0.35f)
                : Mathf.Lerp(5.2f, 0f, (t - 0.35f) / 0.65f);

            if (releaseOrb != null)
            {
                releaseOrb.gameObject.SetActive(true);
                releaseOrb.localPosition = localPos;
                releaseOrb.localScale = Vector3.one * scale;
                if (orbRenderer != null)
                {
                    orbRenderer.GetPropertyBlock(orbMpb);
                    orbMpb.SetColor("_BaseColor", curCol * Mathf.Lerp(0.3f, 1f, fadeOut));
                    orbMpb.SetColor("_EmissionColor", curCol * emissionBoost);
                    orbRenderer.SetPropertyBlock(orbMpb);
                }
            }

            if (releaseLight != null)
            {
                releaseLight.enabled = true;
                releaseLight.transform.localPosition = localPos;
                releaseLight.color = curCol;
                releaseLight.intensity = t < 0.30f
                    ? Mathf.Lerp(3.0f, 6.5f, t / 0.30f)
                    : Mathf.Lerp(6.5f, 0f, (t - 0.30f) / 0.70f);
                releaseLight.range = Mathf.Lerp(4.5f, 7.5f, Mathf.Sin(t * Mathf.PI));
            }

            if (orbParticles != null && t > 0.68f)
            {
                var em = orbParticles.emission;
                em.rateOverTime = 0f;
            }

            if (releaseElapsed >= ReleaseDurationSeconds)
                HideReleaseEffect();
        }

        private static string GetTextOrFallback(string key, string viFallback, string enFallback)
        {
            if (!string.IsNullOrEmpty(key) && T.Table != null && T.Table.Has(key))
                return T.Get(key);
            return Loc.Pick(viFallback, enFallback);
        }

        public string Prompt
        {
            get
            {
                if (!GameFlow.IsPlaying) return "";
                var ctrl = M0SliceController.Instance;
                var prog = ctrl?.Loop?.GetChildProgress(childKey);
                if (prog == null || prog.IsFreed || releasing) return "";

                if (prog.stage >= ChildStage.CamOn)
                {
                    return prog.hasWishItem
                        ? GetTextOrFallback(promptDeliverKey, "[E] Đặt Bản đồ phấn vào đồng hồ lớn cho Toby", "[E] Place Chalk Map in the Grandfather Clock for Toby")
                        : GetTextOrFallback(promptNeedWishKey, "Tìm Bản đồ phấn trên tấm ván ở đoạn hầm sập", "Find Toby's Chalk Map on the tunnel boards");
                }
                if (prog.hasWishItem)
                    return GetTextOrFallback(promptNeedRelicKey, "Trấn an Toby và trao Viên bi dưới hầm trước", "Calm Toby and give the Clay Marble in the tunnel first");
                return "";
            }
        }

        public bool CanInteract()
        {
            if (!GameFlow.IsPlaying || releasing) return false;
            var ctrl = M0SliceController.Instance;
            if (ctrl == null || !ctrl.Active || ctrl.Loop == null || ctrl.IsCampaignEnded) return false;
            var prog = ctrl.Loop.GetChildProgress(childKey);
            if (prog == null || prog.IsFreed) return false;
            return prog.stage >= ChildStage.CamOn || prog.hasWishItem;
        }

        public void Interact()
        {
            if (M0SliceController.IsNetworkReplica || !GameFlow.IsPlaying || releasing) return;
            var ctrl = M0SliceController.Instance;
            if (ctrl == null || !ctrl.Active || ctrl.Loop == null || ctrl.IsCampaignEnded) return;
            var prog = ctrl.Loop.GetChildProgress(childKey);
            if (prog == null || prog.IsFreed) return;

            if (prog.stage < ChildStage.CamOn)
            {
                BlackwoodHUD.Toast(GetTextOrFallback(promptNeedRelicKey,
                    "Hãy trấn an Toby bằng Hộp nhạc và trao Viên bi dưới hầm trước.",
                    "Calm Toby with the Music Box and offer the Clay Marble in the tunnel first."));
                return;
            }

            if (!prog.hasWishItem)
            {
                BlackwoodHUD.Toast(GetTextOrFallback(promptNeedWishKey,
                    "Hãy nhặt Bản đồ phấn trên tấm ván ở đoạn hầm sập.",
                    "Collect the Chalk Map on the tunnel boards first."));
                return;
            }

            var def = ctrl.GetChildDef(childKey);
            string line4 = def != null && def.lines.Count > 4 ? def.lines[4] : "Không tối nữa.";

            bool freed = ctrl.CompleteChildWish(childKey);
            if (freed)
            {
                if (placedWishVisual != null) placedWishVisual.SetActive(true);
                StartReleaseEffect();
                ctrl.SyncAllCluesFromLoop();
                BlackwoodHUD.Subtitle(GetTextOrFallback(subFreedKey, line4, "It's not dark anymore."), 4.5f);
                BlackwoodHUD.Toast(GetTextOrFallback(toastFreedKey,
                    "Toby đã được giải thoát!",
                    "Toby has been freed!"));
            }
            else
            {
                BlackwoodHUD.Toast(GetTextOrFallback(toastNotReadyKey,
                    "Chưa thể hoàn thành nguyện vọng lúc này — hãy kiểm tra lại manh mối và vật phẩm.",
                    "Cannot complete this wish yet — check clues and required items."));
            }
            ctrl.RefreshHud();
        }
    }
}
