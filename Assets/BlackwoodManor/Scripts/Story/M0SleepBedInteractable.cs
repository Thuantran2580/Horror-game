using Blackwood.Core;
using Blackwood.Interaction;
using UnityEngine;

namespace Blackwood.Story
{
    /// <summary>Giường ngủ tại Nhà Hale: lưu game, chuyển Sáng -> Đêm hoặc Đêm -> Bình minh ngày kế.</summary>
    public class M0SleepBedInteractable : MonoBehaviour, IInteractable
    {
        public string Prompt
        {
            get
            {
                var ctrl = M0SliceController.Instance;
                if (ctrl == null) return "";
                return ctrl.Loop.IsNight
                    ? Loc.Pick("[E] Ngủ lưu game & sang bình minh Ngày " + (ctrl.Loop.currentDay + 1), "[E] Sleep, Save & Advance to Dawn Day " + (ctrl.Loop.currentDay + 1))
                    : Loc.Pick("[E] Nghỉ tới Đêm Ngày " + ctrl.Loop.currentDay + " & lưu game", "[E] Rest until Night Day " + ctrl.Loop.currentDay + " & Save");
            }
        }

        public bool CanInteract() => M0SliceController.Instance != null && M0SliceController.Instance.Active && !M0SliceController.Instance.IsCampaignEnded;

        public void Interact()
        {
            if (!CanInteract()) return;
            M0SliceController.Instance.SleepAndAdvance();
        }
    }
}
