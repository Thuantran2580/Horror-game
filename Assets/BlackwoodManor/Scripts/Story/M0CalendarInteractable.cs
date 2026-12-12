using Blackwood.Core;
using Blackwood.Interaction;
using UnityEngine;

namespace Blackwood.Story
{
    /// <summary>Cuốn lịch vẽ bằng bút sáp trong Nhà Hale (hiện từ sáng Ngày 2).</summary>
    public class M0CalendarInteractable : MonoBehaviour, IInteractable
    {
        private Renderer cachedRenderer;
        private Collider cachedCollider;

        private void Awake()
        {
            cachedRenderer = GetComponent<Renderer>();
            cachedCollider = GetComponent<Collider>();
        }

        private void Update()
        {
            var ctrl = M0SliceController.Instance;
            if (ctrl == null || !ctrl.Active) return;
            bool show = ctrl.Loop.CalendarUnlocked;
            if (cachedRenderer != null && cachedRenderer.enabled != show) cachedRenderer.enabled = show;
            if (cachedCollider != null && cachedCollider.enabled != show) cachedCollider.enabled = show;
        }

        public string Prompt => T.Get("story.prompt.calendar");

        public bool CanInteract()
        {
            var ctrl = M0SliceController.Instance;
            return ctrl != null && ctrl.Active && !ctrl.IsCampaignEnded && ctrl.Loop.CalendarUnlocked;
        }

        public void Interact()
        {
            if (!CanInteract()) return;
            M0SliceController.Instance.OpenCalendarModal();
        }
    }
}
