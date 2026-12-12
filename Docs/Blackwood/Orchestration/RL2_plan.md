# RL2 — Học tăng cường (2/2): gắn chính sách Bà Peake đã huấn luyện vào game + đánh giá với FSM

Người lập: Claude Opus 5.5 (2026-12-03) · Người làm: **Gemini 4 Neon High** · Chạy sau A1, khi người dùng đã đưa kết quả Kaggle vào `Tools/ML/rl/out/` (bộ điều phối chờ ở bước KAGGLE_WAIT). Lưu ý: arena RL1 dựng trước N2 — nếu N2 đổi cấu trúc Bà Peake (NetworkObject, chỉ chạy trên server) thì gắn agent theo cấu trúc mới.
Đầu vào: `RL1_plan.md`, `RL1_gemini_report.md`, `Temp/Blackwood/orch_baseline/TRAIN_rl.txt` (log bước TRAIN), `Tools/ML/rl/out/` (`BW_PeakePolicy.onnx`, `reward_curve.png`, `train_summary.json`).

## Việc
0. **Kiểm kết quả huấn luyện Kaggle** (người dùng đã giải nén `bw_rl_results.zip` vào `Tools/ML/rl/out/`): đọc `train_summary.json` + `train_log.txt`. Nếu không có `BW_PeakePolicy.onnx` hoặc huấn luyện dừng sớm vì lỗi: sửa lỗi, chạy lại `train_peake.ps1 -Resume -Minutes 240` (tối đa 4 giờ — ghi rõ), rồi tiếp. Nếu phần thưởng không tăng so với lần chạy thử: vẫn làm tiếp các bước dưới (đánh giá trung thực), ghi rõ.
1. Chép `BW_PeakePolicy.onnx` vào `Assets/BlackwoodManor/ML/BW_PeakePolicy.onnx`; import là model của Inference Engine; gắn vào `Behavior Parameters` (Inference Only) của `PeakeAgent`.
2. **Gắn vào Bà Peake trong BW_Main** (sửa `BlackwoodHousekeeperBuilder`/M0 builder **và** áp cùng thay đổi vào BW_Main đang mở bằng execute_code hẹp, rồi lưu BW_Main):
   - Thêm `PeakeAgent` (Inference Only) lên Bà Peake, **tắt** mặc định.
   - Cài đặt mới **"Bà Peake: Cổ điển / Học máy (AI)"** trong bảng Cài đặt (text vi + en trong `BW_TextTable`; lưu PlayerPrefs khoá `kh_peake_ai_mode`), mặc định **Cổ điển**.
   - Khi chế độ Học máy: trong các trạng thái Patrol / Suspicious / Hunt, `HousekeeperAI` lấy **điểm đến** từ quyết định của `PeakeAgent` (qua một interface `IPeakeNavigator`), còn Stunned / Kill / Inspect, tốc độ, âm thanh, hoạt ảnh giữ nguyên. Không sửa `GhostAI.cs`. Quan sát lấy từ người chơi thật (thay cho bot), cùng cách mã hoá như lúc huấn luyện.
   - Co-op: chỉ chạy trên server/host (như HousekeeperAI).
   - Bảng **F3** thêm phần **RL**: chế độ hiện tại, hành động vừa chọn (tên điểm mốc), xác suất top-3 hành động, ms/lần suy luận.
3. **Đánh giá trong arena** (công cụ `Editor/BlackwoodRLEval.cs` hoặc script dùng bản build arena, chạy không cần người): cùng **200 tập** với cùng **seed bot** (đủ 4 tính cách, chia đều), so 3 Bà Peake: (a) **FSM cổ điển** (heuristic), (b) **RL đã huấn luyện**, (c) **ngẫu nhiên** (chọn điểm mốc ngẫu nhiên). Ghi `Tools/ML/rl/out/eval.json` + bảng trong báo cáo: tỉ lệ bắt được, thời gian trung bình tới khi bắt (chỉ tính tập bắt được), số lần bị chói đèn, theo từng tính cách bot. Biểu đồ cột `Tools/ML/rl/out/eval_bars.png`.
4. **Chơi thử trong BW_Main** (slot 2, `reg export` PlayerPrefs trước/`reg import` sau): bật chế độ Học máy, đêm 1, để người chơi (autowalker) đi qua tầng trệt trong 3 phút — bà đi tuần không kẹt, khi thấy người chơi thì đuổi; ghi dòng `RL INGAME OK chase=<số lần> stuck=<số lần đứng yên > 10 s>`. Chuyển về Cổ điển: hành vi như cũ (`RL CLASSIC OK`).
5. **Tài liệu**: mục **"Học tăng cường: Bà Peake học săn"** trong `Docs/Blackwood/AI_REPORT.md`: bài toán (MDP: trạng thái, hành động, thưởng), môi trường arena, bot 4 tính cách, PPO + LSTM + curriculum (siêu tham số từ yaml), thời gian huấn luyện thật + số bước + phần cứng (từ `train_summary.json`), đường cong phần thưởng, kết quả đánh giá 3 bên (bảng + biểu đồ), nhận xét hành vi học được (kể cả hành vi lạ), giới hạn, cách huấn luyện lại (`train_peake.ps1`). Trung thực: nếu RL thua FSM thì nói rõ và giải thích.
6. Hai log; `HUONG_DAN_CHOI.md`: mục Bà Peake thêm "Chế độ Học máy (Cài đặt): bà được huấn luyện bằng học tăng cường…" + mẹo tương ứng.

## Kiểm tra
- Ảnh `Temp/Blackwood/rl2/`: `rl2_settings.png` (lựa chọn chế độ), `rl2_f3_rl.png` (bảng F3 phần RL khi chơi), `rl2_ingame_chase.png` (bà chế độ Học máy đang đuổi), `rl2_reward_curve.png` (chép từ out), `rl2_eval_bars.png`.
- Báo cáo có nguyên văn: `RL EVAL fsm_catch=`, `rl_catch=`, `random_catch=`, `RL INGAME OK`, `RL CLASSIC OK`, `train_steps=`, `train_hours=`.
- EditMode Failed = 0; Console 0 lỗi; PlayerPrefs đã khôi phục.
- Báo cáo `RL2_gemini_report.md`; cổng `orch_gate.py check RL2` PASS.
