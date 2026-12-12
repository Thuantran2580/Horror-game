using Blackwood.Core;
using Blackwood.Interaction;
using UnityEngine;

namespace Blackwood.Story
{
    public enum M0NoteKind
    {
        PeakeDiary1812 = 0,
        TankScratchesNight = 1,
        OllieSuitcaseSoil = 2,
        AdoptLedgerSafe = 3,
        OllieWishDrawing = 4,
    }

    /// <summary>Manh mối / vật dụng thuộc mạch thử dọc M0 của Ollie ở tầng trệt.</summary>
    public class M0ClueInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private M0NoteKind kind;
        [SerializeField] private bool hideAfterCollect;
        private bool collected;

        public M0NoteKind Kind => kind;
        public bool Collected => collected;
        public string CollectedId => "m0_clue_" + kind;

        private void Start()
        {
            SyncFromLoop();
        }

        /// <summary>Đồng bộ lại trạng thái đã nhặt từ StoryLoopState.collectedIds (dùng khi Start hoặc sau Restore).</summary>
        public void SyncFromLoop()
        {
            var ctrl = M0SliceController.Instance;
            if (ctrl == null || !ctrl.Active || ctrl.Loop == null) return;
            if (ctrl.Loop.HasCollected(CollectedId))
            {
                collected = true;
                if (hideAfterCollect) gameObject.SetActive(false);
            }
        }

        public void Configure(M0NoteKind k, bool hideOnPick = false)
        {
            kind = k;
            hideAfterCollect = hideOnPick;
        }

        public string Prompt
        {
            get
            {
                switch (kind)
                {
                    case M0NoteKind.PeakeDiary1812: return Loc.Pick("[E] Đọc nhật ký Bà Peake (18/12)", "[E] Read Mrs. Peake's Diary (18/12)");
                    case M0NoteKind.TankScratchesNight: return Loc.Pick("[E] Soi vết cào nắp bể nước", "[E] Inspect Tank Lid Scratches");
                    case M0NoteKind.OllieSuitcaseSoil: return Loc.Pick("[E] Mở va li của Ollie", "[E] Open Ollie's Suitcase");
                    case M0NoteKind.AdoptLedgerSafe: return Loc.Pick("[E] Đọc sổ trại Thánh Agnes", "[E] Read St. Agnes Ledger");
                    case M0NoteKind.OllieWishDrawing: return Loc.Pick("[E] Nhặt bức vẽ của Ollie", "[E] Pick up Ollie's Drawing");
                    default: return "[E]";
                }
            }
        }

        public bool CanInteract()
        {
            if (collected && hideAfterCollect) return false;
            var ctrl = M0SliceController.Instance;
            if (ctrl == null || !ctrl.Active || ctrl.IsCampaignEnded) return false;
            if (kind == M0NoteKind.TankScratchesNight && !ctrl.Loop.IsNight) return false;
            return true;
        }

        public void Interact()
        {
            if (M0SliceController.IsNetworkReplica) return;
            var ctrl = M0SliceController.Instance;
            if (ctrl == null || !ctrl.Active || ctrl.IsCampaignEnded) return;

            var child = ctrl.OllieDef;
            var prog = ctrl.Loop.GetChildProgress("ollie");
            string title = "";
            string body = "";

            switch (kind)
            {
                case M0NoteKind.PeakeDiary1812:
                    ctrl.Loop.TryReadClue("ollie", 0);
                    ctrl.Loop.TryLearnRealName("ollie");
                    ctrl.Loop.MarkCollected(CollectedId);
                    title = child != null ? child.clues[0].where : "18/12";
                    body = child != null ? child.clues[0].reveals : "";
                    break;
                case M0NoteKind.TankScratchesNight:
                    if (!ctrl.Loop.TryReadClue("ollie", 1))
                    {
                        BlackwoodHUD.Toast(Loc.Pick("Chỉ nhìn thấy vết cào vào ban đêm.", "Scratches are only visible at night."));
                        return;
                    }
                    ctrl.Loop.MarkCollected(CollectedId);
                    title = child != null ? child.clues[1].where : "Vết cào";
                    body = child != null ? child.clues[1].reveals : "";
                    break;
                case M0NoteKind.OllieSuitcaseSoil:
                    ctrl.Loop.TryReadClue("ollie", 2);
                    ctrl.Loop.TryLearnRealName("ollie");
                    ctrl.Loop.AddCounter("ollie");
                    ctrl.Loop.MarkCollected(CollectedId);
                    collected = true;
                    title = Loc.Pick("Va li của Ollie & Túi đất mộ mẹ", "Ollie's Suitcase & Mother's Grave Soil");
                    body = child != null ? child.clues[2].reveals + "\n\n+ " + child.counter.name : "";
                    break;
                case M0NoteKind.AdoptLedgerSafe:
                    ctrl.Loop.TryReadClue("ollie", 3);
                    ctrl.Loop.TryLearnRealName("ollie");
                    ctrl.Loop.MarkCollected(CollectedId);
                    title = child != null ? child.clues[3].where : "Thánh Agnes";
                    body = child != null ? child.clues[3].reveals : "";
                    break;
                case M0NoteKind.OllieWishDrawing:
                    if (prog != null) prog.hasWishItem = true;
                    ctrl.Loop.MarkCollected(CollectedId);
                    collected = true;
                    title = child != null ? child.wish.item : "Bức vẽ của Ollie";
                    body = child != null ? child.wish.desire : "";
                    if (hideAfterCollect) gameObject.SetActive(false);
                    break;
            }

            ctrl.ShowNotePopup(title, body);
            ctrl.RefreshHud();
        }
    }
}
