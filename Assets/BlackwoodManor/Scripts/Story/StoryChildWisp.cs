using Blackwood.AI;
using Blackwood.Core;
using Blackwood.Interaction;
using UnityEngine;

namespace Blackwood.Story
{
    /// <summary>
    /// Đốm sáng tổng quát dùng chung cho các em nhỏ (Ollie, Toby, ...):
    /// hiện ban đêm, tắt khi Bà Peake lại gần (nếu bật), lắng yên khi dùng vật gọi hồn,
    /// nhận di vật và phát hiệu ứng giải thoát >= 2 giây.
    /// </summary>
    public class StoryChildWisp : MonoBehaviour, IInteractable
    {
        public const float ReleaseDurationSeconds = 2.6f;

        [Header("Định danh & Hiển thị")]
        [SerializeField] protected string childKey = "ollie";
        [SerializeField] protected Transform visualOrb;
        [SerializeField] protected Transform puddleDisc;
        [SerializeField] protected Light wispLight;
        [SerializeField] protected Transform[] patrolPoints = new Transform[0];

        [Header("Hình ảnh & Hành vi")]
        [SerializeField] protected float orbBaseHeight = 1.05f;
        [SerializeField] protected float orbBaseScale = 0.20f;
        [SerializeField] protected float orbCalmScale = 0.30f;
        [SerializeField] protected float bobAmplitude = 0.08f;
        [SerializeField] protected bool hideWhenPeakeNear = true;
        [SerializeField] protected float peakeHideDistance = 7.5f;
        [SerializeField] protected float peakeHideHeightDiff = 2.2f;
        [SerializeField] protected bool deliverWishAtWisp = true;

        [Header("Màu sắc")]
        [SerializeField] protected Color orbBaseColor = new Color(0.05f, 0.55f, 1.0f);
        [SerializeField] protected Color orbBaseEmission = new Color(0.04f, 0.72f, 1.75f);
        [SerializeField] protected Color orbCalmColor = new Color(0.45f, 0.92f, 1.0f);
        [SerializeField] protected Color orbCalmEmission = new Color(0.55f, 1.85f, 2.60f);
        [SerializeField] protected Color lightCalmColor = new Color(0.55f, 0.94f, 1.0f);
        [SerializeField] protected Color releaseStartColor = new Color(0.25f, 0.88f, 1.0f);
        [SerializeField] protected Color releaseEndColor = new Color(1.0f, 0.95f, 0.78f);

        [Header("Âm thanh (tùy chọn)")]
        [SerializeField] protected AudioClip ambientClip;
        [SerializeField] protected float ambientVolume = 0.28f;
        [SerializeField] protected AudioClip calmLoopClip;
        [SerializeField] protected float calmVolume = 0.52f;

        [Header("Khóa chữ TextTable (rỗng = fallback theo childKey)")]
        [SerializeField] protected string promptApproachKey;
        [SerializeField] protected string promptCallKey;
        [SerializeField] protected string promptUseCounterKey;
        [SerializeField] protected string promptNeedCounterKey;
        [SerializeField] protected string promptGiveRelicKey;
        [SerializeField] protected string promptGiveWishKey;
        [SerializeField] protected string promptNeedWishKey;
        [SerializeField] protected string promptWishElsewhereKey;
        [SerializeField] protected string toastNoNameKey;
        [SerializeField] protected string toastNamedKey;
        [SerializeField] protected string toastNeedCounterKey;
        [SerializeField] protected string toastCalmedKey;
        [SerializeField] protected string toastNoUsesKey;
        [SerializeField] protected string toastRelicKey;
        [SerializeField] protected string toastNeedWishKey;
        [SerializeField] protected string toastWishElsewhereKey;
        [SerializeField] protected string toastWishNotReadyKey = "story.toast.wish_not_ready";
        [SerializeField] protected string toastFreedKey;
        [SerializeField] protected string subFreedKey;

        private int ptIdx;
        private float pauseUntil;
        private bool releasing;
        private float releaseElapsed;
        private bool networkVisible;
        private bool networkWasReleasing;
        private bool releaseObserved;
        private Vector3 origPuddleScale;
        private bool origCached;
        private Color origLightColor = new Color(0.25f, 0.78f, 1.0f);
        private float origLightRange = 4.2f;
        private Renderer orbRenderer;
        private ParticleSystem orbParticles;
        private MaterialPropertyBlock orbMpb;
        private Collider wispCollider;
        private AudioSource ambientSource;
        private AudioSource calmSource;

        public string ChildKey => childKey;
        public bool IsReleasing => releasing;
        public float ReleaseProgress01 => releasing ? Mathf.Clamp01(releaseElapsed / ReleaseDurationSeconds) : 0f;
        public bool IsVisualVisible => (visualOrb != null && visualOrb.gameObject.activeSelf) || (wispLight != null && wispLight.enabled);
        public bool IsPuddleVisible => puddleDisc != null && puddleDisc.gameObject.activeSelf;
        public bool IsCalmAudioPlaying => calmSource != null && calmSource.isPlaying;

        public void ApplyNetworkPose(Vector3 position, bool visible, bool release)
        {
            transform.position = position;
            networkVisible = visible;
            if (release && !networkWasReleasing) StartReleaseEffect();
            networkWasReleasing = release;
        }

        public void ConfigureWisp(
            string key,
            Transform orb,
            Transform puddle,
            Light l,
            Transform[] pts,
            float baseHeight,
            float baseScale,
            float calmScale,
            bool hideNearPeake,
            bool wishAtWisp,
            Color baseCol,
            Color baseEm,
            Color calmCol,
            Color calmEm,
            Color lightCalm,
            Color relStart,
            AudioClip ambClip = null,
            AudioClip calmClip = null)
        {
            childKey = key;
            visualOrb = orb;
            puddleDisc = puddle;
            wispLight = l;
            patrolPoints = pts ?? new Transform[0];
            orbBaseHeight = baseHeight;
            orbBaseScale = baseScale;
            orbCalmScale = calmScale;
            hideWhenPeakeNear = hideNearPeake;
            deliverWishAtWisp = wishAtWisp;
            orbBaseColor = baseCol;
            orbBaseEmission = baseEm;
            orbCalmColor = calmCol;
            orbCalmEmission = calmEm;
            lightCalmColor = lightCalm;
            releaseStartColor = relStart;
            ambientClip = ambClip;
            calmLoopClip = calmClip;
            ApplyDefaultTextKeysForChild();
        }

        protected virtual void ApplyDefaultTextKeysForChild()
        {
            if (string.IsNullOrEmpty(childKey)) return;
            string k = childKey.ToLowerInvariant();
            if (string.IsNullOrEmpty(promptApproachKey)) promptApproachKey = $"story.prompt.{k}_approach";
            if (string.IsNullOrEmpty(promptCallKey)) promptCallKey = $"story.prompt.{k}_call";
            if (string.IsNullOrEmpty(promptUseCounterKey)) promptUseCounterKey = $"story.prompt.{k}_use_counter";
            if (string.IsNullOrEmpty(promptNeedCounterKey)) promptNeedCounterKey = $"story.prompt.{k}_need_counter";
            if (string.IsNullOrEmpty(promptGiveRelicKey)) promptGiveRelicKey = $"story.prompt.{k}_give_relic";
            if (string.IsNullOrEmpty(promptGiveWishKey)) promptGiveWishKey = $"story.prompt.{k}_give_wish";
            if (string.IsNullOrEmpty(promptNeedWishKey)) promptNeedWishKey = $"story.prompt.{k}_need_wish";
            if (string.IsNullOrEmpty(promptWishElsewhereKey)) promptWishElsewhereKey = $"story.prompt.{k}_wish_elsewhere";
            if (string.IsNullOrEmpty(toastNoNameKey)) toastNoNameKey = $"story.toast.{k}_no_name";
            if (string.IsNullOrEmpty(toastNamedKey)) toastNamedKey = $"story.toast.{k}_named";
            if (string.IsNullOrEmpty(toastNeedCounterKey)) toastNeedCounterKey = $"story.toast.{k}_need_counter";
            if (string.IsNullOrEmpty(toastCalmedKey)) toastCalmedKey = $"story.toast.{k}_calmed";
            if (string.IsNullOrEmpty(toastNoUsesKey)) toastNoUsesKey = "story.toast.no_counter_uses";
            if (string.IsNullOrEmpty(toastRelicKey)) toastRelicKey = $"story.toast.{k}_relic";
            if (string.IsNullOrEmpty(toastNeedWishKey)) toastNeedWishKey = $"story.toast.{k}_need_wish";
            if (string.IsNullOrEmpty(toastWishElsewhereKey)) toastWishElsewhereKey = $"story.toast.{k}_wish_elsewhere";
            if (string.IsNullOrEmpty(toastWishNotReadyKey)) toastWishNotReadyKey = "story.toast.wish_not_ready";
            if (string.IsNullOrEmpty(toastFreedKey)) toastFreedKey = $"story.toast.{k}_freed";
            if (string.IsNullOrEmpty(subFreedKey)) subFreedKey = $"story.sub.{k}_freed";
        }

        protected virtual void Awake()
        {
            ApplyDefaultTextKeysForChild();
            CacheOriginals();
            EnsureAudioSources();
        }

        protected virtual void Start()
        {
            ApplyDefaultTextKeysForChild();
            CacheOriginals();
            EnsureAudioSources();
            SyncFromLoop();
        }

        private void CacheOriginals()
        {
            if (origCached) return;
            origCached = true;
            if (puddleDisc != null) origPuddleScale = puddleDisc.localScale;
            if (wispLight != null)
            {
                origLightColor = wispLight.color;
                origLightRange = wispLight.range;
            }
            if (visualOrb != null)
            {
                orbRenderer = visualOrb.GetComponent<Renderer>();
                if (!Net.ServerBootstrap.IsRequested) orbParticles = visualOrb.GetComponent<ParticleSystem>();
            }
            wispCollider = GetComponent<Collider>();
            orbMpb = new MaterialPropertyBlock();
        }

        private void EnsureAudioSources()
        {
            if (Net.ServerBootstrap.IsRequested) return;

            if (ambientClip != null && ambientSource == null)
            {
                var go = new GameObject("WispAmbientAudio");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, orbBaseHeight, 0f);
                ambientSource = go.AddComponent<AudioSource>();
                ambientSource.clip = ambientClip;
                ambientSource.loop = true;
                ambientSource.playOnAwake = false;
                ambientSource.spatialBlend = 1f;
                ambientSource.minDistance = 1.5f;
                ambientSource.maxDistance = 12f;
                ambientSource.volume = ambientVolume;
            }
            if (calmLoopClip != null && calmSource == null)
            {
                var go = new GameObject("WispCalmAudio");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, orbBaseHeight, 0f);
                calmSource = go.AddComponent<AudioSource>();
                calmSource.clip = calmLoopClip;
                calmSource.loop = true;
                calmSource.playOnAwake = false;
                calmSource.spatialBlend = 1f;
                calmSource.minDistance = 2.0f;
                calmSource.maxDistance = 16f;
                calmSource.volume = calmVolume;
            }
        }

        private void StopAllAudio()
        {
            if (ambientSource != null && ambientSource.isPlaying) ambientSource.Stop();
            if (calmSource != null && calmSource.isPlaying) calmSource.Stop();
        }

        /// <summary>Đồng bộ trạng thái hiển thị sau khi khởi tạo hoặc nạp save (đảm bảo không hiện lại sau khi giải thoát hoặc chưa tới ngày mở).</summary>
        public void SyncFromLoop()
        {
            CacheOriginals();
            var ctrl = M0SliceController.Instance;
            if (ctrl == null || !ctrl.Active || ctrl.Loop == null) return;
            if (!releasing && (ctrl.Loop.IsChildFreed(childKey) || !ctrl.Loop.IsChildAvailableTonight(childKey)))
                HideCompletely();
        }

        public void HideCompletely()
        {
            releasing = false;
            StopAllAudio();
            if (orbParticles != null)
                orbParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (visualOrb != null) visualOrb.gameObject.SetActive(false);
            if (puddleDisc != null) puddleDisc.gameObject.SetActive(false);
            if (wispLight != null) wispLight.enabled = false;
            if (wispCollider != null) wispCollider.enabled = false;
        }

        public void StartReleaseEffect()
        {
            CacheOriginals();
            StopAllAudio();
            releasing = true;
            releaseObserved = false;
            releaseElapsed = 0f;

            if (visualOrb != null) visualOrb.gameObject.SetActive(true);
            if (wispLight != null) wispLight.enabled = true;

            if (orbParticles != null)
            {
                var main = orbParticles.main;
                main.startSpeed = 1.15f;
                main.startLifetime = 1.35f;
                main.startSize = 0.065f;
                main.startColor = Color.Lerp(releaseStartColor, releaseEndColor, 0.5f);
                main.maxParticles = 64;
                var em = orbParticles.emission;
                em.rateOverTime = 42f;
                if (!orbParticles.isPlaying) orbParticles.Play();
                orbParticles.Emit(28);
            }
        }

        private void UpdateReleaseEffect()
        {
            releaseElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(releaseElapsed / ReleaseDurationSeconds);
            float smooth = t * t * (3f - 2f * t);

            float rise = Mathf.Lerp(0f, 2.25f, smooth);
            float swirl = (1f - t) * 0.14f;
            Vector3 localPos = new Vector3(
                Mathf.Sin(t * 10.5f) * swirl,
                orbBaseHeight + rise,
                Mathf.Cos(t * 10.5f) * swirl);

            float scale = t < 0.35f
                ? Mathf.Lerp(orbCalmScale, orbCalmScale * 1.46f, t / 0.35f)
                : Mathf.Lerp(orbCalmScale * 1.46f, 0.015f, (t - 0.35f) / 0.65f);

            Color curCol = Color.Lerp(releaseStartColor, releaseEndColor, Mathf.Clamp01(t * 1.25f));
            float fadeOut = t < 0.45f ? 1f : Mathf.Clamp01(1f - (t - 0.45f) / 0.55f);
            float emissionBoost = t < 0.35f
                ? Mathf.Lerp(2.2f, 5.0f, t / 0.35f)
                : Mathf.Lerp(5.0f, 0f, (t - 0.35f) / 0.65f);

            if (visualOrb != null)
            {
                visualOrb.gameObject.SetActive(true);
                visualOrb.localPosition = localPos;
                visualOrb.localScale = Vector3.one * scale;

                if (orbRenderer != null)
                {
                    orbRenderer.GetPropertyBlock(orbMpb);
                    orbMpb.SetColor("_BaseColor", curCol * Mathf.Lerp(0.3f, 1f, fadeOut));
                    orbMpb.SetColor("_EmissionColor", curCol * emissionBoost);
                    orbRenderer.SetPropertyBlock(orbMpb);
                }
            }

            if (wispLight != null)
            {
                wispLight.enabled = true;
                wispLight.transform.localPosition = localPos;
                wispLight.color = curCol;
                wispLight.intensity = t < 0.30f
                    ? Mathf.Lerp(3.5f, 7.0f, t / 0.30f)
                    : Mathf.Lerp(7.0f, 0f, (t - 0.30f) / 0.70f);
                wispLight.range = Mathf.Lerp(5.5f, 8.2f, Mathf.Sin(t * Mathf.PI));
            }

            if (puddleDisc != null)
            {
                float pFade = Mathf.Clamp01(1f - t * 2.2f);
                puddleDisc.gameObject.SetActive(pFade > 0.01f);
                puddleDisc.localScale = origPuddleScale * pFade;
            }

            if (orbParticles != null && t > 0.68f)
            {
                var em = orbParticles.emission;
                em.rateOverTime = 0f;
            }

            if (!releaseObserved && IsVisualVisible && releaseElapsed > 0f)
            {
                releaseObserved = true;
                Net.NetStorySync.ObserveRelease(childKey);
            }
            if (releaseElapsed >= ReleaseDurationSeconds)
                HideCompletely();
        }

        private void Update()
        {
            if (!GameFlow.IsPlaying)
            {
                StopAllAudio();
                return;
            }

            var ctrl = M0SliceController.Instance;
            if (ctrl == null || !ctrl.Active || ctrl.Loop == null)
            {
                if (releasing) HideCompletely();
                else StopAllAudio();
                return;
            }

            if (releasing)
            {
                UpdateReleaseEffect();
                return;
            }

            var prog = ctrl.Loop.GetChildProgress(childKey);
            if (prog == null || prog.IsFreed)
            {
                HideCompletely();
                return;
            }

            bool availableTonight = ctrl.Loop.IsChildAvailableTonight(childKey);
            bool peakeNear = false;
            if (!M0SliceController.IsNetworkReplica && hideWhenPeakeNear && availableTonight)
            {
                var hk = HousekeeperAI.Instance;
                if (hk != null && hk.gameObject.activeInHierarchy)
                {
                    float d = Vector3.Distance(hk.transform.position, transform.position);
                    peakeNear = d < peakeHideDistance && Mathf.Abs(hk.transform.position.y - transform.position.y) < peakeHideHeightDiff;
                }
            }

            bool visible = availableTonight && (M0SliceController.IsNetworkReplica ? networkVisible : !peakeNear);
            if (!M0SliceController.IsNetworkReplica && visible != IsVisualVisible)
                ctrl.MarkNetworkChange();
            if (visualOrb != null) visualOrb.gameObject.SetActive(visible);
            if (puddleDisc != null)
            {
                puddleDisc.gameObject.SetActive(availableTonight);
                if (origCached) puddleDisc.localScale = origPuddleScale;
            }
            if (wispLight != null) wispLight.enabled = visible;
            if (wispCollider != null && wispCollider.enabled != visible) wispCollider.enabled = visible;
            if (!visible)
            {
                StopAllAudio();
                return;
            }

            bool calmed = Time.time <= prog.counterCalmUntil;

            // Âm thanh đốm sáng: nhạc hộp nhạc khi bình tĩnh, tiếng cào đất/khóc khẽ khi chưa bình tĩnh
            if (calmSource != null)
            {
                if (calmed)
                {
                    if (!calmSource.isPlaying) calmSource.Play();
                }
                else if (calmSource.isPlaying) calmSource.Stop();
            }
            if (ambientSource != null)
            {
                if (!calmed)
                {
                    if (!ambientSource.isPlaying) ambientSource.Play();
                }
                else if (ambientSource.isPlaying) ambientSource.Stop();
            }

            float bob = calmed
                ? Mathf.Sin(Time.time * 1.3f) * (bobAmplitude * 0.35f)
                : Mathf.Sin(Time.time * 2.4f) * bobAmplitude;
            float orbY = Mathf.Max(0.14f, orbBaseHeight + bob);

            if (visualOrb != null)
            {
                visualOrb.localPosition = new Vector3(0f, orbY, 0f);
                float pulse = calmed ? orbCalmScale : orbBaseScale + Mathf.Sin(Time.time * 4f) * (orbBaseScale * 0.14f);
                visualOrb.localScale = Vector3.one * pulse;

                if (orbRenderer != null && orbMpb != null)
                {
                    orbRenderer.GetPropertyBlock(orbMpb);
                    orbMpb.SetColor("_BaseColor", calmed ? orbCalmColor : orbBaseColor);
                    orbMpb.SetColor("_EmissionColor", calmed ? orbCalmEmission : orbBaseEmission);
                    orbRenderer.SetPropertyBlock(orbMpb);
                }
            }

            if (wispLight != null)
            {
                wispLight.transform.localPosition = new Vector3(0f, orbY, 0f);
                wispLight.color = calmed ? lightCalmColor : origLightColor;
                wispLight.intensity = calmed ? 4.4f : 2.1f;
                wispLight.range = calmed ? 5.6f : origLightRange;
            }

            if (!M0SliceController.IsNetworkReplica && !calmed && patrolPoints != null && patrolPoints.Length > 0 && Time.time >= pauseUntil)
            {
                var target = patrolPoints[ptIdx].position;
                Vector3 next = Vector3.MoveTowards(transform.position, target, Time.deltaTime * 1.1f);
                transform.position = next;
                if (Vector3.Distance(next, target) < 0.05f)
                {
                    ptIdx = (ptIdx + 1) % patrolPoints.Length;
                    pauseUntil = Time.time + 2.5f;
                }
            }
        }

        protected static string GetTextOrFallback(string key, string viFallback, string enFallback)
        {
            if (!string.IsNullOrEmpty(key) && T.Table != null && T.Table.Has(key))
                return T.Get(key);
            return Loc.Pick(viFallback, enFallback);
        }

        protected static string FormatOrFallback(string key, string viFallback, string enFallback, params object[] args)
        {
            if (!string.IsNullOrEmpty(key) && T.Table != null && T.Table.Has(key))
                return T.Format(key, args);
            return string.Format(Loc.Pick(viFallback, enFallback), args);
        }

        public virtual string Prompt
        {
            get
            {
                if (!CanInteract()) return "";
                var ctrl = M0SliceController.Instance;
                var prog = ctrl?.Loop?.GetChildProgress(childKey);
                if (prog == null || prog.IsFreed || releasing) return "";
                var def = ctrl.GetChildDef(childKey);
                string shortName = def != null && !string.IsNullOrEmpty(def.shortName) ? def.shortName : childKey;
                string counterName = def != null && !string.IsNullOrEmpty(def.counter.name) ? def.counter.name : Loc.Pick("vật gọi hồn", "calling item");
                string relicName = def != null && !string.IsNullOrEmpty(def.relic.name) ? def.relic.name : Loc.Pick("di vật", "relic");
                string wishItemName = def != null && !string.IsNullOrEmpty(def.wish.item) ? def.wish.item : Loc.Pick("vật nguyện vọng", "wish item");

                if (prog.stage == ChildStage.LacLoi)
                {
                    return prog.knowsRealName
                        ? FormatOrFallback(promptCallKey, "[E] Gọi tên \"{0}!\"", "[E] Call out \"{0}!\"", shortName)
                        : GetTextOrFallback(promptApproachKey, $"[E] Đến gần đốm sáng của {shortName}", $"[E] Approach {shortName}'s wisp");
                }

                if (prog.stage == ChildStage.NhanRa)
                {
                    if (Time.time <= prog.counterCalmUntil && prog.hasRelic)
                        return FormatOrFallback(promptGiveRelicKey, "[E] Đặt {0} cho {1}", "[E] Offer {0} to {1}", relicName, shortName);
                    return ctrl.Loop.HasCounter(childKey)
                        ? FormatOrFallback(promptUseCounterKey, "[E] Dùng {0} (còn {1}/{2})", "[E] Use {0} ({1}/{2} left)", counterName, ctrl.Loop.counterUsesRemaining, ctrl.Loop.MaxCounterUsesPerNight)
                        : FormatOrFallback(promptNeedCounterKey, "Cần {0}", "Need {0}", counterName);
                }

                if (prog.stage == ChildStage.CamOn)
                {
                    if (!deliverWishAtWisp)
                        return GetTextOrFallback(promptWishElsewhereKey, $"Mang {wishItemName} tới nơi {shortName} dặn", $"Deliver {wishItemName} as {shortName} asked");
                    return prog.hasWishItem
                        ? FormatOrFallback(promptGiveWishKey, "[E] Đặt {0}", "[E] Offer {0}", wishItemName)
                        : FormatOrFallback(promptNeedWishKey, "Tìm {0}", "Find {0}", wishItemName);
                }

                return GetTextOrFallback(promptWishElsewhereKey, $"{shortName} đã sẵn sàng siêu thoát", $"{shortName} is ready to pass on");
            }
        }

        public virtual bool CanInteract()
        {
            if (!GameFlow.IsPlaying) return false;
            var ctrl = M0SliceController.Instance;
            if (ctrl == null || !ctrl.Active || ctrl.Loop == null || ctrl.IsCampaignEnded || !ctrl.Loop.IsChildAvailableTonight(childKey)) return false;
            if (releasing) return false;
            var prog = ctrl.Loop.GetChildProgress(childKey);
            if (prog == null || prog.IsFreed) return false;
            return visualOrb == null || visualOrb.gameObject.activeSelf;
        }

        public virtual void Interact()
        {
            if (M0SliceController.IsNetworkReplica || !GameFlow.IsPlaying) return;
            var ctrl = M0SliceController.Instance;
            if (ctrl == null || !ctrl.Active || ctrl.Loop == null || ctrl.IsCampaignEnded || !ctrl.Loop.IsChildAvailableTonight(childKey)) return;
            if (releasing) return;
            var def = ctrl.GetChildDef(childKey);
            var prog = ctrl.Loop.GetChildProgress(childKey);
            if (prog == null || prog.IsFreed) return;

            string shortName = def != null && !string.IsNullOrEmpty(def.shortName) ? def.shortName : childKey;
            string line0 = def != null && def.lines.Count > 0 ? def.lines[0] : "...";
            string line1 = def != null && def.lines.Count > 1 ? def.lines[1] : line0;
            string line2 = def != null && def.lines.Count > 2 ? def.lines[2] : line1;
            string line3 = def != null && def.lines.Count > 3 ? def.lines[3] : line2;
            string line4 = def != null && def.lines.Count > 4 ? def.lines[4] : line3;

            if (prog.stage == ChildStage.LacLoi)
            {
                if (!prog.knowsRealName)
                {
                    BlackwoodHUD.Subtitle(line0, 3.5f);
                    BlackwoodHUD.Toast(GetTextOrFallback(toastNoNameKey,
                        $"Chưa biết tên thật của {shortName} — hãy tìm thêm manh mối.",
                        $"Real name of {shortName} unknown — investigate more clues."));
                    return;
                }
                if (ctrl.Loop.TryCallChildName(childKey))
                {
                    BlackwoodHUD.Subtitle(line1, 3.5f);
                    BlackwoodHUD.Toast(GetTextOrFallback(toastNamedKey,
                        $"{shortName} đã nhận ra tên mình — hãy dùng vật gọi hồn!",
                        $"{shortName} recognized their name — use the calling item!"));
                    ctrl.RefreshHud();
                }
                return;
            }

            if (prog.stage == ChildStage.NhanRa)
            {
                if (Time.time <= prog.counterCalmUntil && prog.hasRelic)
                {
                    if (ctrl.Loop.TryDeliverRelic(childKey, Time.time))
                    {
                        BlackwoodHUD.Subtitle(line2, 4.0f);
                        BlackwoodHUD.Toast(GetTextOrFallback(toastRelicKey,
                            $"{shortName} đã nhận di vật — hãy hoàn thành nguyện vọng của em!",
                            $"{shortName} received the relic — fulfill their wish!"));
                        ctrl.RefreshHud();
                        return;
                    }
                }
                if (!ctrl.Loop.HasCounter(childKey))
                {
                    BlackwoodHUD.Toast(GetTextOrFallback(toastNeedCounterKey,
                        $"Cần tìm vật gọi hồn của {shortName} trước.",
                        $"Find {shortName}'s calling item first."));
                    return;
                }
                if (ctrl.Loop.TryUseCounterOnChild(childKey, Time.time, requireOwnedCounter: true))
                {
                    int calmSec = Mathf.RoundToInt(ctrl.Loop.GetCalmDurationSeconds(childKey));
                    BlackwoodHUD.Subtitle(line1, 3.5f);
                    BlackwoodHUD.Toast(FormatOrFallback(toastCalmedKey,
                        "{0} lắng xuống trong {1} giây — hãy trao di vật!",
                        "{0} calmed for {1}s — offer the relic!",
                        shortName, calmSec));
                    ctrl.RefreshHud();
                }
                else
                {
                    BlackwoodHUD.Toast(GetTextOrFallback(toastNoUsesKey,
                        "Hết lượt vật gọi hồn đêm nay — ngủ tới bình minh để hồi.",
                        "Out of counter uses tonight — sleep until dawn to recharge."));
                }
                return;
            }

            if (prog.stage == ChildStage.CamOn)
            {
                if (!deliverWishAtWisp)
                {
                    BlackwoodHUD.Subtitle(line3, 4.2f);
                    BlackwoodHUD.Toast(GetTextOrFallback(toastWishElsewhereKey,
                        $"Hãy mang vật nguyện vọng tới đúng nơi {shortName} dặn.",
                        $"Deliver the wish item where {shortName} asked."));
                    return;
                }
                if (!prog.hasWishItem)
                {
                    BlackwoodHUD.Toast(GetTextOrFallback(toastNeedWishKey,
                        $"Hãy tìm vật nguyện vọng của {shortName} trước.",
                        $"Find {shortName}'s wish item first."));
                    return;
                }
                bool freed = ctrl.CompleteChildWish(childKey);
                if (freed)
                {
                    StartReleaseEffect();
                    BlackwoodHUD.Subtitle(GetTextOrFallback(subFreedKey, line4, line4), 4.5f);
                    BlackwoodHUD.Toast(GetTextOrFallback(toastFreedKey,
                        $"{shortName} đã được giải thoát!",
                        $"{shortName} has been freed!"));
                }
                else
                {
                    BlackwoodHUD.Subtitle(line3, 4.2f);
                    BlackwoodHUD.Toast(GetTextOrFallback(toastWishNotReadyKey,
                        "Chưa thể hoàn thành nguyện vọng lúc này — hãy kiểm tra lại manh mối và vật phẩm.",
                        "Cannot complete this wish yet — check clues and required items."));
                }
                ctrl.RefreshHud();
                return;
            }

            BlackwoodHUD.Subtitle(line4, 3.5f);
        }
    }
}
