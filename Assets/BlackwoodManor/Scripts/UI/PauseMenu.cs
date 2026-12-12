using Blackwood.Core;
using Blackwood.Story;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Blackwood.UI
{
    /// <summary>Menu tạm dừng (Esc): Tiếp tục · Cài đặt · Tải lại điểm lưu · Về menu chính · Thoát.</summary>
    public class PauseMenu : MonoBehaviour
    {
        private GameObject root;
        public bool IsOpen => root != null;

        private void OnDestroy()
        {
            BlackwoodHUD.PopOverlayHide(this);
        }

        private void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame != true && !Mobile.MobileControls.Pressed(Mobile.MobileControls.Action.Pause)) return;
            if (MainMenuController.IsConfirmOpen) return; // Esc thuộc về hộp xác nhận đang mở
            if (SettingsMenuUI.Instance != null && SettingsMenuUI.Instance.IsOpen) { SettingsMenuUI.Instance.Close(); return; }
            if (IsOpen) { Resume(); return; }
            if (GameFlow.State != FlowState.Playing || ModalUI.IsAnyOpen || Time.frameCount == ModalUI.LastClosedFrame) return;
            Open();
        }

        private void Open()
        {
            if (Net.CoopSessionManager.Instance?.IsInCoopGame != true)
            {
                GameFlow.Set(FlowState.Paused);
                Time.timeScale = 0f;
                AudioListener.pause = true;
            }
            ModalUI.Open(this);
            BlackwoodHUD.PushOverlayHide(this);
            BuildUI();
        }

        private void BuildUI()
        {
            if (root != null) Destroy(root);
            // Canvas trên cùng + ẩn HUD phía sau để menu tạm dừng gọn sạch, thống nhất phong cách UIKit
            var bg = UIFactory.Panel("BW_Pause", UIKit.TopLayer, new Color(0.015f, 0.012f, 0.014f, 0.78f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            root = bg.gameObject;

            var side = UIKit.Card(bg.transform, "PauseCard", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(44f, 44f), new Vector2(560f, -44f), UIKit.Panel, UIKit.Border, UIKit.Blood);

            var title = UIKit.Label(side, T.Get("ui.paused"), 58f, UIKit.Blood, TextAlignmentOptions.TopLeft, true, true);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.offsetMin = new Vector2(54f, -150f);
            title.rectTransform.offsetMax = new Vector2(-36f, -68f);
            title.characterSpacing = 10f;

            float divY = -168f;
            var m0 = M0SliceController.Instance;
            if (GameFlow.VerticalSliceM0 && m0 != null && m0.Active && m0.Loop != null)
            {
                string periodKey = "story.hud.period." + (int)m0.Loop.period;
                string pName = T.Table != null && T.Table.Has(periodKey) ? T.Get(periodKey) : m0.Loop.period.ToString();
                string statusText = T.Format("story.hud.day_short", m0.Loop.currentDay, m0.Loop.TotalDays, pName);
                var sub = UIKit.Label(side, statusText, 20f, UIKit.Gold, TextAlignmentOptions.TopLeft, false, true);
                sub.rectTransform.anchorMin = new Vector2(0f, 1f);
                sub.rectTransform.anchorMax = new Vector2(1f, 1f);
                sub.rectTransform.offsetMin = new Vector2(56f, -196f);
                sub.rectTransform.offsetMax = new Vector2(-36f, -158f);
                divY = -212f;
            }

            UIKit.Divider(side, "TopRule", UIKit.BorderBlood, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(54f, divY - 2f), new Vector2(-42f, divY));

            var col = UIKit.Column(side, "Buttons", new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(54f, 130f), new Vector2(-36f, divY - 26f), 8f);
            UIKit.MenuButton(col, T.Get("ui.resume"), Resume, 36f, 60f);
            UIKit.MenuButton(col, T.Get("ui.settings"), () => { root.SetActive(false); SettingsMenuUI.Instance.Open(() => { if (root != null) BuildUI(); }); }, 36f, 60f);
            var reload = UIKit.MenuButton(col, T.Get("ui.reload_checkpoint"), () => MainMenuController.Confirm(T.Get("ui.confirm_reload"), () => { Resume(); GameManager.Instance.LoadFromDisk(); }), 36f, 60f);
            reload.interactable = Net.CoopSessionManager.Instance?.IsInCoopGame != true && SaveSystem.Exists;
            UIKit.MenuButton(col, T.Get("ui.main_menu"), () => MainMenuController.Confirm(T.Get("ui.confirm_menu"), ToMenu), 36f, 60f);
            UIKit.MenuButton(col, T.Get("ui.quit"), () => MainMenuController.Confirm(T.Get("ui.confirm_quit"), MainMenuController.Quit), 36f, 60f);

            UIKit.Divider(side, "BottomRule", UIKit.Border, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(54f, 96f), new Vector2(-42f, 98f));

            var tip = UIKit.Label(side, T.Get("ui.pause_tip"), 19f, UIKit.Dim, TextAlignmentOptions.BottomLeft, true);
            tip.fontStyle = FontStyles.Italic;
            tip.rectTransform.anchorMin = new Vector2(0f, 0f);
            tip.rectTransform.anchorMax = new Vector2(1f, 0f);
            tip.rectTransform.offsetMin = new Vector2(54f, 34f);
            tip.rectTransform.offsetMax = new Vector2(-36f, 84f);
        }

        public void Resume()
        {
            if (root != null) Destroy(root);
            root = null;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            BlackwoodHUD.PopOverlayHide(this);
            GameFlow.Set(FlowState.Playing);
            ModalUI.Close(this);
        }

        private void ToMenu()
        {
            Time.timeScale = 1f; AudioListener.pause = false;
            BlackwoodHUD.PopOverlayHide(this);
            ModalUI.Reset();
            var coop = Net.CoopSessionManager.Instance;
            if (coop != null && (coop.IsListening || coop.IsInCoopGame))
            {
                coop.CancelOrLeave(returnToMenuIfInGame: true);
                return;
            }
            GameFlow.VerticalSliceM0 = false;
            GameFlow.PendingStart = StartMode.None;
            LoadingScreen.Load();
        }
    }
}
