# RL1b — Sửa 2 lỗi môi trường RL trước khi gói zip Kaggle

Người lập: Claude Opus 5.5 (2026-12-03, người dùng chốt "ok vậy bắt đầu công việc đi") · Người làm: **Codex Business `gpt-6.2-sol` medium** (theo `Tools/Orchestration/accounts.json`) · Chạy ngay sau MAP đã commit, **trước YL1/KAGGLE_NOTIFY** (zip RL phải chứa bản đã sửa).
Đầu vào: `RL1_plan.md`, `RL1_review_codex.md` (bản chấm độc lập của Codex tìm ra lỗi), `MAP_gemini_report.md`, `Scripts/AI/RL/*`, `Tests/Editor/PeakeRLTests.cs`, `Editor/BlackwoodBuildTools.cs`.

## Mục tiêu
Môi trường huấn luyện phải cho Bà Peake **học được** hành vi kiểm tra chỗ trốn và không bao giờ kẹt một tập. Không đổi gì khác (không đổi phần thưởng, quan sát, hành động, curriculum, số liệu).

## Việc
1. **Bot trốn vô hiệu hóa Inspect** — `RunnerBot.EnterHide` (`RunnerBot.cs` ~dòng 264): tính `SeenEnteringHide = peake != null && peake.CanSeeBotNow();` **trước** khi đặt `IsHiding = true` (vì `PeakeAgent.CanSeeBotNow()` trả `false` khi bot đang trốn). Kiểm lại mọi chỗ khác đọc `IsHiding` rồi mới kiểm tầm nhìn theo cùng thứ tự (ghi kết quả rà vào báo cáo).
2. **Tập kẹt khi Peake không nằm trên NavMesh** — `PeakeAgent.OnEpisodeBegin` (~dòng 154) và `FixedUpdate` (~dòng 169):
   - Nếu `NavMesh.SamplePosition` thất bại: thử lại tối đa 5 điểm sinh khác (waypoint ngẫu nhiên của `RLConfig`); vẫn thất bại thì `EndEpisode()` (không cộng/trừ thưởng) và ghi `Debug.LogWarning` một lần mỗi 100 tập.
   - Trong `FixedUpdate`: nếu `!navAgent.isOnNavMesh` thì vẫn tăng `episodeElapsed` và khi quá thời lượng tập thì `EndEpisode()`; nếu mất NavMesh liên tục > 2 giây thì `EndEpisode()`. Không bao giờ `return` trước bộ đếm thời gian.
3. **Test EditMode** (thêm vào `Tests/Editor/PeakeRLTests.cs` hoặc file mới cùng thư mục, namespace `Blackwood.Tests`): (a) thứ tự "thấy rồi mới trốn" — tách phần quyết định thành hàm thuần nếu cần (vd. `RunnerPolicy`/hàm tĩnh nhận `canSee` trước khi đổi trạng thái); (b) logic "mất NavMesh quá 2 giây → kết thúc tập" bằng hàm thuần (đầu vào: thời gian, cờ onNavMesh; đầu ra: có kết thúc không). Chạy `run_tests` EditMode `group_names: ["Blackwood.Tests"]` → Failed = 0.
4. **Build lại và gói lại**: build Linux headless (`BlackwoodBuildTools`, cùng cách RL1/MAP), đóng gói lại `Temp/Blackwood/kaggle/bw_rl_env.zip` đúng định dạng RL1. Chạy thử 10 phút trên Windows build (`Tools/ML/rl/train_peake.ps1 -Minutes 10 -RunId peake_rl1b_smoke`) không lỗi; ghi số tập có `SeenEnteringHide == true` trong 10 phút (thêm bộ đếm vào stats của ML-Agents `Academy.Instance.StatsRecorder` khóa `Peake/SeenEnteringHide` hoặc log) — phải > 0.
5. **Hai log**: `CHANGELOG.md` (mục RL1b) và `HUONG_DAN_CHOI.md` (một dòng: bản huấn luyện Bà Peake đã sửa lỗi chỗ trốn — không đổi cách chơi).

## Không làm
Không sửa scene `BW_Main`, không sửa `HousekeeperAI.cs`/`GhostAI.cs`/đèn pin, không đổi `peake_ppo.yaml` ngoài đường dẫn build nếu cần, không đổi package.

## Kiểm tra
- Báo cáo `Docs/Blackwood/Orchestration/RL1b_gemini_report.md` (tên giữ theo quy ước dù người làm là Codex) có nguyên văn: `RL1B INSPECT FIX OK`, `RL1B NAVMESH FIX OK`, `SEEN_ENTERING_HIDE count=`, `KAGGLE PACKAGE bw_rl_env.zip size=`, kết quả `run_tests` có `Passed`.
- Ảnh `Temp/Blackwood/rl1b/rl1b_smoke_reward.png` (đường thưởng 10 phút).
- EditMode Failed = 0; Console 0 lỗi.
- Cổng `orch_gate.py check RL1b` PASS.
