using Blackwood.Core;
using Blackwood.Interaction;
using UnityEngine;

namespace Blackwood.Story
{
    public enum StoryPickupKind
    {
        Clue = 0,
        Relic = 1,
        Counter = 2,
        WishItem = 3,
    }

    /// <summary>
    /// Tương tác tổng quát cho manh mối, di vật, vật gọi hồn và vật nguyện vọng của bất kỳ em nhỏ nào (Toby, ...).
    /// Tự đồng bộ trạng thái đã nhặt (collectedIds) và điều kiện chỉ hiện ban đêm (nightOnly).
    /// </summary>
    public class StoryClueInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string childKey = "toby";
        [SerializeField] private StoryPickupKind pickupKind = StoryPickupKind.Clue;
        [SerializeField] private int clueIndex = -1;
        [SerializeField] private string collectedId = "";
        [SerializeField] private bool unlocksRealName;
        [SerializeField] private bool nightOnly;
        [SerializeField] private bool hideAfterCollect;
        [SerializeField] private GameObject visualTarget;
        [SerializeField] private string promptKey;
        [SerializeField] private string titleKey;
        [SerializeField] private string bodyKey;
        [SerializeField] private string toastKey;
        [SerializeField] private bool openNotePopup = true;

        private bool collected;
        private Collider cachedCollider;

        public string ChildKey => childKey;
        public StoryPickupKind PickupKind => pickupKind;
        public int ClueIndex => clueIndex;
        public string CollectedId => collectedId;
        public bool Collected => collected;
        public bool NightOnly => nightOnly;

        public void Configure(
            string key,
            StoryPickupKind kind,
            int clueIdx,
            string id,
            bool learnsName,
            bool onlyAtNight,
            bool hideOnPick,
            GameObject visual,
            string promptTextKey,
            string titleTextKey = "",
            string bodyTextKey = "",
            string toastTextKey = "",
            bool showPopup = true)
        {
            childKey = key;
            pickupKind = kind;
            clueIndex = clueIdx;
            collectedId = id;
            unlocksRealName = learnsName;
            nightOnly = onlyAtNight;
            hideAfterCollect = hideOnPick;
            visualTarget = visual;
            promptKey = promptTextKey;
            titleKey = titleTextKey;
            bodyKey = bodyTextKey;
            toastKey = toastTextKey;
            openNotePopup = showPopup;
        }

        private void Awake()
        {
            cachedCollider = GetComponent<Collider>();
        }

        private void Start()
        {
            SyncFromLoop();
        }

        private void Update()
        {
            if (!nightOnly) return;
            if (!GameFlow.IsPlaying) return;
            var ctrl = M0SliceController.Instance;
            bool visible = ctrl != null && ctrl.Active && ctrl.Loop != null && ctrl.Loop.IsNight && !(collected && hideAfterCollect);
            ApplyVisibility(visible);
        }

        public void SyncFromLoop()
        {
            var ctrl = M0SliceController.Instance;
            if (ctrl == null || !ctrl.Active || ctrl.Loop == null) return;
            if (!string.IsNullOrEmpty(collectedId) && ctrl.Loop.HasCollected(collectedId))
                collected = true;
            else
                collected = false;

            bool visible = !(collected && hideAfterCollect);
            if (nightOnly && !ctrl.Loop.IsNight) visible = false;
            ApplyVisibility(visible);
        }

        private void ApplyVisibility(bool visible)
        {
            if (visualTarget != null && visualTarget != gameObject)
            {
                if (visualTarget.activeSelf != visible) visualTarget.SetActive(visible);
            }
            if (cachedCollider == null) cachedCollider = GetComponent<Collider>();
            if (cachedCollider != null && cachedCollider.enabled != visible)
                cachedCollider.enabled = visible;
            // Nếu không có visualTarget tách biệt, ẩn/hiện Renderer trên chính object
            if (visualTarget == null || visualTarget == gameObject)
            {
                var rs = GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rs.Length; i++)
                    if (rs[i] != null && rs[i].enabled != visible)
                        rs[i].enabled = visible;
            }
        }

        private static string GetTextOrFallback(string key, string fallback)
        {
            if (!string.IsNullOrEmpty(key) && T.Table != null && T.Table.Has(key))
                return T.Get(key);
            return fallback;
        }

        public string Prompt
        {
            get
            {
                if (!GameFlow.IsPlaying) return "";
                if (!string.IsNullOrEmpty(promptKey) && T.Table != null && T.Table.Has(promptKey))
                    return T.Get(promptKey);
                return "[E]";
            }
        }

        public bool CanInteract()
        {
            if (!GameFlow.IsPlaying) return false;
            if (collected && hideAfterCollect) return false;
            var ctrl = M0SliceController.Instance;
            if (ctrl == null || !ctrl.Active || ctrl.Loop == null || ctrl.IsCampaignEnded) return false;
            if (nightOnly && !ctrl.Loop.IsNight) return false;
            if (pickupKind == StoryPickupKind.Relic && !ctrl.Loop.CanCollectRelicNow(childKey)) return false;
            return true;
        }

        public void Interact()
        {
            if (M0SliceController.IsNetworkReplica) return;
            if (!GameFlow.IsPlaying) return;
            var ctrl = M0SliceController.Instance;
            if (ctrl == null || !ctrl.Active || ctrl.Loop == null || ctrl.IsCampaignEnded) return;
            if (collected && hideAfterCollect) return;

            var child = ctrl.GetChildDef(childKey);
            var prog = ctrl.Loop.GetChildProgress(childKey);
            if (prog == null) return;

            if (nightOnly && !ctrl.Loop.IsNight)
            {
                BlackwoodHUD.Toast(GetTextOrFallback("story.toast.night_only_clue",
                    Loc.Pick("Chỉ nhìn thấy dấu vết này vào ban đêm.", "This trace is only visible at night.")));
                return;
            }

            string title = "";
            string body = "";

            switch (pickupKind)
            {
                case StoryPickupKind.Clue:
                    if (clueIndex >= 0 && !ctrl.Loop.TryReadClue(childKey, clueIndex))
                    {
                        BlackwoodHUD.Toast(GetTextOrFallback("story.toast.night_only_clue",
                            Loc.Pick("Chỉ nhìn thấy dấu vết này vào ban đêm.", "This trace is only visible at night.")));
                        return;
                    }
                    if (unlocksRealName) ctrl.Loop.TryLearnRealName(childKey);
                    if (child != null && clueIndex >= 0 && clueIndex < child.clues.Count)
                    {
                        title = child.clues[clueIndex].where;
                        body = child.clues[clueIndex].reveals;
                    }
                    break;

                case StoryPickupKind.Relic:
                    if (!ctrl.Loop.CanCollectRelicNow(childKey))
                    {
                        BlackwoodHUD.Toast(GetTextOrFallback("story.toast.relic_not_now",
                            Loc.Pick("Chưa thể lấy di vật này lúc này.", "Cannot collect this relic right now.")));
                        return;
                    }
                    prog.hasRelic = true;
                    if (child != null)
                    {
                        title = child.relic.name;
                        body = child.relic.where;
                    }
                    break;

                case StoryPickupKind.Counter:
                    ctrl.Loop.AddCounter(childKey);
                    if (child != null)
                    {
                        title = child.counter.name;
                        body = child.counter.effect;
                    }
                    break;

                case StoryPickupKind.WishItem:
                    prog.hasWishItem = true;
                    if (child != null)
                    {
                        title = child.wish.item;
                        body = child.wish.desire;
                    }
                    break;
            }

            if (!string.IsNullOrEmpty(collectedId))
                ctrl.Loop.MarkCollected(collectedId);
            collected = true;
            if (hideAfterCollect)
                ApplyVisibility(false);

            title = GetTextOrFallback(titleKey, title);
            body = GetTextOrFallback(bodyKey, body);

            if (!string.IsNullOrEmpty(toastKey) && T.Table != null && T.Table.Has(toastKey))
                BlackwoodHUD.Toast(T.Get(toastKey));

            if (openNotePopup && (!string.IsNullOrEmpty(title) || !string.IsNullOrEmpty(body)))
                ctrl.ShowNotePopup(title, body);

            ctrl.RefreshHud();
        }
    }
}
