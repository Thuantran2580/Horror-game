using System.Collections;
using Blackwood.Core;
using Blackwood.Story;
using Blackwood.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Blackwood.Narrative
{
    /// <summary>Các kết thúc của Blackwood Manor (gồm bản gốc và bản B). Chỉ thêm giá trị mới ở cuối.</summary>
    public enum EndingId
    {
        Release = 0,        // Kết 1 — Giải thoát
        NewMaster = 1,      // Kết 2 — Tân Chủ Nhân
        Coward = 2,         // Kết ẩn — Kẻ Hèn Nhát
        PlanBFreed = 3,     // Bản B — Siêu Thoát (Ollie + Toby)
        PlanBDawnLost = 4,  // Bản B — Bình minh không đến
    }

    /// <summary>
    /// Điều phối kết thúc: đặt cờ, lưu thành tích, chạy cutscene (nếu có) rồi hiện màn kết thúc (tiêu đề, lời kể, thống kê),
    /// cuộn danh sách người làm (bản B) và về menu chính. Cutscene từng kết đăng ký qua <see cref="CutsceneHook"/>.
    /// </summary>
    public class EndingDirector : MonoBehaviour
    {
        public static EndingDirector Instance { get; private set; }

        /// <summary>Cutscene riêng cho từng kết (Phase F / R8 gán). Trả về IEnumerator chạy trước màn chữ.</summary>
        public static System.Func<EndingId, IEnumerator> CutsceneHook;

        public static readonly string[] EndingKeys = { "end.1", "end.2", "end.3", "end.b_free", "end.b_lost" };
        public bool Running { get; private set; }
        public bool IsTitleScreenVisible { get; private set; }
        public EndingId CurrentEndingId { get; private set; }

        private bool planBEndingHandled;
        private bool continueRequested;

        public static EndingId ResolvePlanBEnding(bool won) => won ? EndingId.PlanBFreed : EndingId.PlanBDawnLost;
        public static bool IsPlanBEnding(EndingId id) => id == EndingId.PlanBFreed || id == EndingId.PlanBDawnLost;

        /// <summary>Cho phép test tự động nhấn tiếp tục sau khi đã chụp màn chữ kết thúc.</summary>
        public void RequestContinue()
        {
            if (IsTitleScreenVisible) continueRequested = true;
        }

        private void Awake()
        {
            Instance = this;
            planBEndingHandled = false;
            DeathScreenManager.OnPlayerDied += CountDeath;
            StoryEvents.CampaignEnded += OnPlanBCampaignEnded;
        }

        private void OnDestroy()
        {
            DeathScreenManager.OnPlayerDied -= CountDeath;
            StoryEvents.CampaignEnded -= OnPlanBCampaignEnded;
            if (Instance == this) Instance = null;
        }

        private static void CountDeath() { PlayerPrefs.SetInt("kh_deaths_run", PlayerPrefs.GetInt("kh_deaths_run", 0) + 1); }

        private void OnPlanBCampaignEnded(bool won)
        {
            if (!GameFlow.VerticalSliceM0) return;
            var m0 = M0SliceController.Instance;
            if (m0 == null || !m0.Active) return;
            if (planBEndingHandled || Running) return;
            planBEndingHandled = true;
            DeathScreenManager.Instance?.HideAllImmediate();
            if (Net.CoopSessionManager.Instance?.IsListening == true)
            {
                Net.CoopSessionManager.Instance.BeginEndingPresentation();
            }
            Play(ResolvePlanBEnding(won));
        }

        public void Play(EndingId id)
        {
            if (Running) return;
            StartCoroutine(Run(id));
        }

        private IEnumerator Run(EndingId id)
        {
            Running = true;
            bool savesEnding = Net.CoopSessionManager.Instance?.IsClientOnly != true;
            CurrentEndingId = id;
            IsTitleScreenVisible = false;
            continueRequested = false;

            M0SliceController.Instance?.HideTemporaryEndCard();

            var gm = GameManager.Instance;
            if (IsPlanBEnding(id))
            {
                if (gm != null) gm.SetStage(GameStage.Ending);
            }
            else
            {
                if (gm != null)
                {
                    gm.SetFlag(id == EndingId.Release ? StoryFlag.Ending1 : id == EndingId.NewMaster ? StoryFlag.Ending2 : StoryFlag.EndingSecret);
                    gm.SetStage(GameStage.Ending);
                }
                AchievementService.OnEnding((int)id, gm != null ? gm.Character : PlayerCharacter.Evelyn, PlayerPrefs.GetInt("kh_deaths_run", 0));
            }
            PlayerPrefs.SetInt("kh_ending_" + (int)id, 1);
            PlayerPrefs.Save();
            GameFlow.Set(FlowState.Intro);
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) pc.enabled = false;

            if (CutsceneHook != null)
            {
                var cs = CutsceneHook(id);
                if (cs != null)
                {
                    // Chạy riêng + giới hạn thời gian: cutscene lỗi cũng không làm kẹt màn hình đen (20s cho bản B, 90s cho bản gốc)
                    bool done = false;
                    StartCoroutine(Guard(cs, () => done = true));
                    float timeout = IsPlanBEnding(id) ? 20f : 90f;
                    float limit = 0f;
                    while (!done && limit < timeout) { limit += Time.unscaledDeltaTime; yield return null; }
                }
            }

            // Màn chữ kết thúc
            var canvas = UIFactory.Canvas("BW_EndingCanvas", 120);
            var bg = UIFactory.Panel("Bg", canvas.transform, Color.black, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var cg = bg.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0f;
            string k = EndingKeys[(int)id];
            Color titleColor = id == EndingId.PlanBFreed ? UIKit.Gold : UIKit.Blood;
            var title = UIKit.Label(bg.transform, T.Get(k + ".title"), 54, titleColor, TextAlignmentOptions.Center, true, true);
            title.rectTransform.anchorMin = new Vector2(0.1f, 0.72f); title.rectTransform.anchorMax = new Vector2(0.9f, 0.86f);
            title.characterSpacing = 8f;
            var body = UIKit.Label(bg.transform, T.Get(k + ".body"), 30, UIKit.Ink, TextAlignmentOptions.Top, true);
            body.rectTransform.anchorMin = new Vector2(0.16f, 0.24f); body.rectTransform.anchorMax = new Vector2(0.84f, 0.68f);
            body.lineSpacing = 14f;
            var stats = UIKit.Label(bg.transform, StatsLine(id), 22, UIKit.Dim, TextAlignmentOptions.Bottom);
            stats.rectTransform.anchorMin = new Vector2(0.08f, 0.09f); stats.rectTransform.anchorMax = new Vector2(0.92f, 0.19f);
            var cont = UIKit.Label(bg.transform, T.Get("end.continue"), 20, new Color(0.45f, 0.42f, 0.4f), TextAlignmentOptions.Bottom);
            cont.rectTransform.anchorMin = new Vector2(0.1f, 0.03f); cont.rectTransform.anchorMax = new Vector2(0.9f, 0.07f);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;

            float t = 0f;
            while (t < 2.5f) { t += Time.unscaledDeltaTime; cg.alpha = t / 2.5f; yield return null; }
            cg.alpha = 1f;
            IsTitleScreenVisible = true;
            float wait = 0f;
            while (wait < 1.5f || (!continueRequested && !AnyKey())) { wait += Time.unscaledDeltaTime; yield return null; }
            IsTitleScreenVisible = false;
            continueRequested = false;

            if (IsPlanBEnding(id))
            {
                if (title != null) title.gameObject.SetActive(false);
                if (body != null) body.gameObject.SetActive(false);
                if (stats != null) stats.gameObject.SetActive(false);
                if (cont != null) cont.gameObject.SetActive(false);
                string creditsText = T.Get("ui.credits_b") + "\n\n\n" + T.Get("ui.credits_more");
                yield return CreditsRoll.Run(null, creditsText);
            }

            // Xóa save chơi dở của slot đang chơi rồi về menu chính
            if (savesEnding) SaveSystem.Delete();
            GameFlow.PendingStart = StartMode.None;
            GameFlow.VerticalSliceM0 = false;
            ModalUI.Reset();
            UI.LoadingScreen.Load();
        }

        private static IEnumerator Guard(IEnumerator inner, System.Action finished)
        {
            yield return inner;
            finished();
        }

        private static string StatsLine(EndingId id)
        {
            int docs = Notebook.NotebookManager.Instance != null ? Notebook.NotebookManager.Instance.Entries.Count : 0;
            var span = System.TimeSpan.FromSeconds(GameManager.Instance != null ? GameManager.Instance.PlaySeconds : Time.timeSinceLevelLoad);
            string baseStats = T.Format("end.stats", $"{(int)span.TotalHours:00}:{span.Minutes:00}:{span.Seconds:00}", PlayerPrefs.GetInt("kh_deaths_run", 0), docs);
            if (!IsPlanBEnding(id)) return baseStats;

            int freed = 0;
            int total = 2;
            var m0 = M0SliceController.Instance;
            if (m0 != null && m0.Loop != null && m0.Loop.children != null && m0.Loop.children.Count > 0)
            {
                total = m0.Loop.children.Count;
                for (int i = 0; i < m0.Loop.children.Count; i++)
                    if (m0.Loop.children[i] != null && m0.Loop.children[i].IsFreed)
                        freed++;
            }
            string freedLine = T.Table != null && T.Table.Has("end.stats_freed")
                ? T.Format("end.stats_freed", freed, total)
                : Loc.Pick($"Đã giải thoát {freed}/{total} em", $"Freed {freed}/{total} children");
            return baseStats + "\n" + freedLine;
        }

        private static bool AnyKey() =>
            Mobile.MobileControls.Tapped || (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
    }
}
