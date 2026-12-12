using Blackwood.Core;
using Blackwood.Interaction;
using UnityEngine;

namespace Blackwood.Story
{
    /// <summary>Bể nước Nhà Bếp: nước rút ban ngày để lấy Con thuyền gỗ nhỏ, dâng lên ban đêm.</summary>
    public class M0WaterTankInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform waterSurface;
        [SerializeField] private Transform boatVisual;
        [SerializeField] private GameObject nightScratchHint;

        public void Configure(Transform water, Transform boat, GameObject scratchObj)
        {
            waterSurface = water;
            boatVisual = boat;
            nightScratchHint = scratchObj;
        }

        private void Update()
        {
            var ctrl = M0SliceController.Instance;
            if (ctrl == null || !ctrl.Active) return;

            bool drained = ctrl.Loop.WaterTankDrained;
            if (waterSurface != null)
            {
                Vector3 p = waterSurface.localPosition;
                p.y = Mathf.MoveTowards(p.y, drained ? 0.11f : 0.78f, Time.deltaTime * 1.2f);
                waterSurface.localPosition = p;
            }
            var prog = ctrl.Loop.GetChildProgress("ollie");
            if (boatVisual != null)
                boatVisual.gameObject.SetActive(prog == null || !prog.hasRelic);
            if (nightScratchHint != null)
                nightScratchHint.SetActive(!drained);
        }

        public string Prompt
        {
            get
            {
                var ctrl = M0SliceController.Instance;
                var prog = ctrl?.Loop.GetChildProgress("ollie");
                if (prog != null && prog.hasRelic)
                    return Loc.Pick("Bể nước Nhà Bếp (đã lấy thuyền gỗ)", "Kitchen Cistern (wooden boat collected)");
                return ctrl != null && ctrl.Loop.WaterTankDrained
                    ? Loc.Pick("[E] Lấy con thuyền gỗ nhỏ dưới đáy bể", "[E] Take Small Wooden Boat from drained tank")
                    : Loc.Pick("Bể nước đầy (chỉ lấy được khi ban ngày nước rút)", "Cistern flooded (returns drained at daytime)");
            }
        }

        public bool CanInteract()
        {
            var ctrl = M0SliceController.Instance;
            return ctrl != null && ctrl.Active && !ctrl.IsCampaignEnded;
        }

        public void Interact()
        {
            if (M0SliceController.IsNetworkReplica) return;
            var ctrl = M0SliceController.Instance;
            if (ctrl == null || !ctrl.Active || ctrl.IsCampaignEnded) return;
            var prog = ctrl.Loop.GetChildProgress("ollie");
            if (prog != null && prog.hasRelic)
            {
                BlackwoodHUD.Toast(Loc.Pick("Bạn đã lấy Con thuyền gỗ nhỏ.", "You already took the wooden boat."));
                return;
            }
            if (!ctrl.Loop.CanCollectRelicNow("ollie"))
            {
                BlackwoodHUD.Toast(Loc.Pick("Nước dâng ngập bể vào ban đêm — quay lại vào ban ngày.", "Water is too deep at night — come back during daytime."));
                return;
            }
            if (prog != null) prog.hasRelic = true;
            if (boatVisual != null) boatVisual.gameObject.SetActive(false);
            BlackwoodHUD.Toast(Loc.Pick("Đã nhặt kỷ vật: Con thuyền gỗ nhỏ", "Collected Relic: Small Wooden Boat"));
            ctrl.RefreshHud();
        }
    }
}
