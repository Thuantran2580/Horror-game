using System.Collections;
using Blackwood.Core;
using Blackwood.Story;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Blackwood.UI
{
    /// <summary>
    /// Mục tiêu hiện tại (góc trên trái): tự hiện vài giây khi sang bước/chương mới hoặc khi bấm [O], rồi mờ đi để giữ màn hình sạch.
    /// Khi đang ở bản B (VerticalSliceM0), lấy mục tiêu theo trạng thái bản B trong BW_TextTable ("story.obj.*").
    /// Lần đầu vào chơi của mỗi phiên còn hiện thẻ phím điều khiển ("ctrl.card").
    /// </summary>
    public class ObjectiveTracker : MonoBehaviour
    {
        [SerializeField] private float showSeconds = 7f;

        private CanvasGroup group, controls;
        private TextMeshProUGUI head, body, controlsText;
        private RectTransform objectiveCard;
        private Coroutine routine;
        private bool built, controlsShown;
        private string shownKey;
        private static bool controlsShownThisSession;

        private void OnEnable()
        {
            GameEvents.StageChanged += OnStage;
            GameFlow.Changed += OnFlow;
            Loc.Changed += RefreshLocale;
        }

        private void OnDisable()
        {
            GameEvents.StageChanged -= OnStage;
            GameFlow.Changed -= OnFlow;
            Loc.Changed -= RefreshLocale;
        }

        private void RefreshLocale()
        {
            if (head != null) head.text = T.Get("obj.title");
            if (body != null && !string.IsNullOrEmpty(shownKey) && T.Table != null && T.Table.Has(shownKey))
            {
                body.text = T.Get(shownKey);
                ResizeObjectiveCard();
            }
            if (controlsText != null) controlsText.text = T.Get("ctrl.card");
        }

        private void Build()
        {
            var hud = BlackwoodHUD.Instance;
            if (hud == null || built) return;
            built = true;

            // Thẻ Mục tiêu góc trên trái dùng bộ panel bo góc mờ thống nhất của UIKit
            objectiveCard = UIKit.Card(hud.Root, "Objective", new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -148), new Vector2(520, -24), UIKit.Panel, UIKit.Border, UIKit.Blood);
            group = objectiveCard.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;

            head = UIKit.Label(objectiveCard, "", 18f, UIKit.BloodBright, TextAlignmentOptions.TopLeft, false, true);
            head.rectTransform.offsetMin = new Vector2(22, 0);
            head.rectTransform.offsetMax = new Vector2(-18, -12);
            head.characterSpacing = 6f;
            head.raycastTarget = false;

            body = UIKit.Label(objectiveCard, "", 20f, UIKit.Ink, TextAlignmentOptions.TopLeft, true);
            body.rectTransform.offsetMin = new Vector2(22, 12);
            body.rectTransform.offsetMax = new Vector2(-18, -40);
            body.raycastTarget = false;
            body.lineSpacing = 4f;

            // Thẻ phím điều khiển góc dưới trái dùng cùng bộ panel bo góc mờ UIKit
            var cr = UIKit.Card(hud.Root, "Controls", new Vector2(0, 0), new Vector2(0, 0), new Vector2(28, 44), new Vector2(612, 290), UIKit.Panel, UIKit.Border);
            controls = cr.gameObject.AddComponent<CanvasGroup>();
            controls.alpha = 0f;
            controls.blocksRaycasts = false;
            controlsText = UIKit.Label(cr, "", 19f, UIKit.Ink, TextAlignmentOptions.BottomLeft);
            controlsText.rectTransform.offsetMin = new Vector2(18, 14);
            controlsText.rectTransform.offsetMax = new Vector2(-18, -14);
            controlsText.raycastTarget = false;
            controlsText.lineSpacing = 8f;
        }

        private void ResizeObjectiveCard()
        {
            if (objectiveCard == null || body == null) return;
            body.ForceMeshUpdate();
            var sz = body.GetRenderedValues(false);
            float h = Mathf.Clamp(sz.y + 58f, 96f, 180f);
            objectiveCard.offsetMin = new Vector2(28f, -24f - h);
            objectiveCard.offsetMax = new Vector2(520f, -24f);
        }

        /// <summary>Xác định khóa mục tiêu trong BW_TextTable: ưu tiên trạng thái bản B nếu đang chạy bản B.</summary>
        private static string ResolveObjectiveKey()
        {
            var m0 = M0SliceController.Instance;
            if (GameFlow.VerticalSliceM0 && m0 != null && m0.Active && m0.Loop != null)
            {
                var loop = m0.Loop;
                if (loop.campaignLost) return "story.obj.campaign_lost";
                if (loop.curseBroken || loop.AllActiveChildrenFreed) return "story.obj.curse_broken";

                var ollie = loop.GetChildProgress("ollie");
                var toby = loop.GetChildProgress("toby");

                // Ưu tiên chuỗi Ollie khi chưa giải thoát Ollie (Ngày 1, hoặc nếu Toby đã xong trước)
                bool focusOllie = ollie != null && !ollie.IsFreed && (loop.currentDay <= 1 || toby == null || toby.IsFreed);
                if (focusOllie)
                {
                    if (!loop.IsNight)
                    {
                        if (ollie.knowsRealName && ollie.hasRelic && loop.HasCounter("ollie"))
                            return "story.obj.day_ready_sleep";
                        return "story.obj.day_prepare";
                    }

                    if (ollie.stage == ChildStage.LacLoi)
                        return "story.obj.night_find_wisp";
                    if (ollie.stage == ChildStage.NhanRa)
                        return "story.obj.night_calm_relic";
                    return "story.obj.night_wish";
                }

                // Chuỗi Toby (Ngày 2 chuẩn bị, Đêm 2 giải thoát tại hầm + đồng hồ tầng 2)
                if (toby != null && !toby.IsFreed)
                {
                    if (!loop.IsNight)
                    {
                        if (toby.knowsRealName && toby.hasRelic && toby.hasWishItem && loop.HasCounter("toby"))
                            return "story.obj.toby_day_ready_sleep";
                        return "story.obj.toby_day_prepare";
                    }

                    if (toby.stage == ChildStage.LacLoi)
                        return "story.obj.toby_night_find_wisp";
                    if (toby.stage == ChildStage.NhanRa)
                        return "story.obj.toby_night_calm_relic";
                    if (toby.stage == ChildStage.CamOn)
                        return "story.obj.toby_night_wish";
                }

                return "story.obj.next_child";
            }

            var gm = GameManager.Instance;
            int stage = gm != null ? (int)gm.Stage : 0;
            return "obj." + stage;
        }

        private void OnStage(GameStage s) { if (GameFlow.IsPlaying) Show(); }

        private void OnFlow(FlowState s)
        {
            if (s != FlowState.Playing) return;
            Show();
            if (!Mobile.MobileControls.Enabled && !controlsShownThisSession)
            {
                controlsShownThisSession = true;
                StartCoroutine(ShowControls());
            }
        }

        private void Update()
        {
            if (!GameFlow.IsPlaying || ModalUI.IsAnyOpen) return;
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsRestoring)
            {
                string currentKey = ResolveObjectiveKey();
                if (!string.IsNullOrEmpty(shownKey) && currentKey != shownKey)
                    Show();
            }
            if (Keyboard.current != null && Keyboard.current.oKey.wasPressedThisFrame) Show();
        }

        public void Show()
        {
            Build();
            if (group == null) return;
            string key = ResolveObjectiveKey();
            if (T.Table == null || !T.Table.Has(key)) return;
            shownKey = key;
            head.text = T.Get("obj.title");
            body.text = T.Get(key);
            ResizeObjectiveCard();
            if (Mobile.MobileControls.Enabled) { group.alpha = 1f; return; }
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(ShowRoutine());
        }

        private IEnumerator ShowRoutine()
        {
            while (group.alpha < 1f) { group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.unscaledDeltaTime * 2.5f); yield return null; }
            float t = 0f;
            while (t < showSeconds) { if (GameFlow.IsPlaying) t += Time.unscaledDeltaTime; yield return null; }
            while (group.alpha > 0f) { group.alpha = Mathf.MoveTowards(group.alpha, 0f, Time.unscaledDeltaTime * 0.8f); yield return null; }
            routine = null;
        }

        private IEnumerator ShowControls()
        {
            Build();
            if (controls == null || controlsShown) yield break;
            controlsShown = true;
            controlsText.text = T.Get("ctrl.card");
            yield return new WaitForSecondsRealtime(1.5f);
            while (controls.alpha < 1f) { PlaceControls(); controls.alpha = Mathf.MoveTowards(controls.alpha, 1f, Time.unscaledDeltaTime * 2f); yield return null; }
            float t = 0f;
            while (t < 11f) { PlaceControls(); if (GameFlow.IsPlaying) t += Time.unscaledDeltaTime; yield return null; }
            while (controls.alpha > 0f) { PlaceControls(); controls.alpha = Mathf.MoveTowards(controls.alpha, 0f, Time.unscaledDeltaTime * 0.7f); yield return null; }
        }

        /// <summary>Khung chat livestream (Alex) chiếm góc dưới trái → thẻ phím dời sang góc dưới phải để chữ không chồng nhau.</summary>
        private void PlaceControls()
        {
            bool right = Blackwood.Characters.LivestreamChat.Showing;
            var rt = (RectTransform)controls.transform;
            var anchor = right ? new Vector2(1, 0) : Vector2.zero;
            if (rt.anchorMin == anchor) return;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.offsetMin = right ? new Vector2(-612, 110) : new Vector2(28, 44);
            rt.offsetMax = right ? new Vector2(-28, 356) : new Vector2(612, 290);
            controlsText.alignment = right ? TextAlignmentOptions.BottomRight : TextAlignmentOptions.BottomLeft;
        }
    }
}
