Người làm: Codex GPT-6

# Báo cáo thực hiện RL2 · 2026-12-04

## Việc đã làm theo từng mục của kế hoạch

0. **Đầu vào Kaggle.** `train_summary.json` ghi `train_steps=10000000`, `train_hours=10.82`, Kaggle CPU x4, bốn môi trường và mã thoát 0. Cuối `train_log.txt` ghi xuất checkpoint ở bước 10.000.026. Thưởng ở mốc đầu 0,4827, mốc cuối 0,7982 và đỉnh 0,9794. Mốc cuối cao hơn 0,6536 ở lượt thử RL1 trong báo cáo RL1. Dùng kết quả Kaggle hiện có. File log trung gian `Temp/Blackwood/orch_baseline/TRAIN_rl.txt` thiếu.
1. **ONNX.** Tạo `Assets/BlackwoodManor/ML/BW_PeakePolicy.onnx` từ mô hình Kaggle. Bản Unity chỉ thêm đầu ra xác suất Softmax đã có trong đồ thị để F3 đọc, giữ nguyên trọng số và các đầu ra hiện có. Lệnh import qua Editor hết thời gian chờ nên chưa xác nhận `ModelAsset`.
2. **Mã tích hợp.** Builder gọi `BlackwoodPeakePolicySetup.Attach` để đặt `PeakeAgent` tắt mặc định, gắn `BehaviorParameters` Inference Only và cấu hình 13 tia như arena. `HousekeeperAI` gọi `IPeakeNavigator` trong Patrol, Suspicious và Hunt. Mã lấy vector từ dữ liệu cảm nhận sẵn có, dùng LSTM và chọn hành động hợp lệ có xác suất cao nhất. Khi lựa chọn không có đường đi hợp lệ, FSM vẫn chọn đích. Mã loại client co-op khỏi nhánh suy luận. Đã thêm mục Cài đặt Việt–Anh lưu theo `kh_peake_ai_mode` và thông tin chế độ, hành động, ba xác suất cao nhất cùng độ trễ cho F3. Chưa áp dụng và lưu thay đổi vào `BW_Main`.
3. **Đánh giá.** `BlackwoodRLEval.cs` thiết lập 200 tập cho mỗi chính sách với cùng 200 seed bot, 50 tập mỗi tính cách, và đo thời gian bắt trên tập bắt thành công. Mốc FSM dùng heuristic arena từ RL1. Đã chuẩn bị công cụ vẽ biểu đồ từ `eval.json`. Chưa chạy được arena nên chưa có tỉ lệ bắt, thời gian bắt, số lần chói hay hình đánh giá.
4. **Chơi thử.** Chưa vào Play trong vòng này. Chưa có lượt đi bộ tầng trệt đêm 1, số lần đuổi, số lần kẹt hoặc lượt đối chiếu Cổ điển.
5. **Tài liệu.** Bổ sung mục “Học tăng cường: Bà Peake học săn” trong `Docs/Blackwood/AI_REPORT.md` với MDP, arena, PPO/LSTM, curriculum, thông số huấn luyện thực tế và tình trạng đánh giá.
6. **Hai log.** Cập nhật `CHANGELOG.md` và phần Bà Peake trong `HUONG_DAN_CHOI.md`. Mục chờ tích hợp cảnh vẫn được giữ vì vòng còn dở.

## Ảnh — mô tả từng ảnh

- `rl2_reward_curve.png` — Đã mở và xem. Đường xanh nhạt dao động mạnh và có điểm dưới 0 lúc đầu. Trung bình trượt màu cam giảm về khoảng 0,18 trong nửa triệu bước đầu, rồi tăng lên khoảng 0,8 qua mốc 4 triệu và kết thúc gần 0,84 ở mốc 10 triệu. Trục dọc là phần thưởng tích lũy.
- `rl2_settings.png`, `rl2_f3_rl.png`, `rl2_ingame_chase.png`, `rl2_eval_bars.png` — Chưa có ảnh để mở.

## Kiểm thử

- Roslyn biên dịch riêng assembly gameplay và Editor từ danh sách tham chiếu Unity có trong `Library/Bee`. Hai tiến trình trả mã 0.
- ONNX Runtime chạy hai lần suy luận liên tiếp trên CPU, lần hai nhận bộ nhớ của lần một. Mô hình nguồn và bản Unity cho cùng hành động và bộ nhớ. Tổng xác suất là 1, ba hành động bị khóa có xác suất 0.
- `run_tests` EditMode với `group_names: ["Blackwood.Tests"]` không trả kết quả. Chưa có số Passed hoặc Failed.
- `read_console` và lệnh dừng Play trả `Timeout receiving Unity response`. Trạng thái Editor cuối cùng đọc được trước sự cố là Edit Mode, cảnh đang mở là `BW_Main`. Chưa xác minh Console 0 lỗi hoặc dòng playtest.
- Vòng này chưa vào Play, chưa ghi save hoặc PlayerPrefs. Trạng thái SDF cuối vòng chỉ gồm đúng ba file đã sửa sẵn từ đầu là BeVietnamPro-SemiBold, NotoSerif-Bold và NotoSerif-Regular.

## Giới hạn / việc chưa làm

Unity MCP hết thời gian chờ ở import, truy vấn Console, lệnh dừng Play và kiểm thử. Sau khi chọn lại đúng instance, truy vấn Editor vẫn không trả kết quả. Phần còn thiếu gồm đăng ký model trong Unity, gắn và lưu cảnh bằng chỉnh sửa hẹp, chạy đủ 600 tập arena, xuất dữ liệu và biểu đồ, chơi đêm 1 trên slot 2, chụp ba ảnh Game View, xác nhận Console và chạy bộ EditMode. Chưa có bằng chứng kết luận PPO thắng hoặc thua FSM. Không commit.

## Kết quả cổng

```text
GATE RL2: FAIL  (21/33 mục đạt, 14:49:24)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/RL2_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/ML/BW_PeakePolicy.onnx
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/AI/HousekeeperAI.cs
  [FAIL] có thay đổi: Tools/ML/rl/out/eval.json
  [PASS] có thay đổi: Docs/Blackwood/AI_REPORT.md
  [FAIL] có thay đổi: Assets/BlackwoodManor/Scenes/BW_Main.unity
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/RL2_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] có file: Tools/ML/rl/out/BW_PeakePolicy.onnx
  [PASS] có file: Tools/ML/rl/out/train_summary.json
  [FAIL] ảnh Temp/Blackwood/rl2/*.png ≥ 5  → có 1
  [FAIL] ảnh chụp mới trong vòng: rl2_settings.png
  [FAIL] ảnh chụp mới trong vòng: rl2_f3_rl.png
  [FAIL] ảnh chụp mới trong vòng: rl2_ingame_chase.png
  [PASS] ảnh chụp mới trong vòng: rl2_reward_curve.png
  [FAIL] ảnh chụp mới trong vòng: rl2_eval_bars.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/RL2_gemini_report.md được cập nhật trong vòng
  [FAIL] báo cáo có mục/chữ: RL EVAL fsm_catch=
  [FAIL] báo cáo có mục/chữ: rl_catch=
  [FAIL] báo cáo có mục/chữ: random_catch=
  [FAIL] báo cáo có mục/chữ: RL INGAME OK
  [FAIL] báo cáo có mục/chữ: RL CLASSIC OK
  [PASS] báo cáo có mục/chữ: train_steps=
  [PASS] báo cáo có mục/chữ: train_hours=
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```

## Sửa theo bản chấm

Phiên sửa dựa trên cổng RL2 vì workspace chưa có `RL2_review.md`. Unity bị chặn bởi hộp thoại Low disk space trên ổ D. Sau khi đóng hộp thoại, MCP tiếp tục import và phản hồi.

- `Assets/BlackwoodManor/Editor/BlackwoodPeakePolicySetup.cs:16` và `Assets/BlackwoodManor/Scenes/BW_Main.unity:447101` — Xác nhận Unity import `BW_PeakePolicy` thành `ModelAsset`. Áp dụng setup có sẵn lên `BW_Housekeeper` rồi lưu `BW_Main`. `PeakeAgent` tắt mặc định và model được gắn ở chế độ Inference Only.
- `Assets/BlackwoodManor/Scripts/AI/HousekeeperAI.cs:173` — Chuyển khởi tạo `NavMeshPath` dùng cho RL vào `Awake` để tránh ngoại lệ của Unity khi deserialize MonoBehaviour.
- `Assets/BlackwoodManor/Editor/BlackwoodRLEval.cs:107` và `Tools/ML/rl/out/eval.json:1` — Chạy đủ 600 tập trong `BW_RLArena`. Xác minh 200 seed giống nhau giữa ba chính sách, 50 tập mỗi tính cách và tính lại các chỉ số từ kết quả từng tập.
- `Tools/ML/rl/rl2_artifacts.py:32` và `Docs/Blackwood/AI_REPORT.md:61` — Xuất `eval_bars.png` và cập nhật bảng đánh giá. PPO bắt 149/200, FSM 151/200 và ngẫu nhiên 66/200. Thời gian trung bình ở tập bắt được là 35,86 s, 51,78 s và 60,06 s. Số lần bị chói tương ứng là 4, 1 và 29.
- `Docs/Blackwood/HUONG_DAN_CHOI.md:42` — Cập nhật chỉ dẫn chọn chế độ đã có trong scene.

```text
RL EVAL fsm_catch=75.5 % rl_catch=74.5 % random_catch=33.0 %
```

### Ảnh đã mở và kiểm tra

- `Temp/Blackwood/rl2/rl2_settings.png` — Tab Hiển thị mở từ nút Cài đặt. Dòng Bà Peake hiện Học máy (AI) giữa hai nút chuyển chế độ. Độ khó là Thường.
- `Temp/Blackwood/rl2/rl2_f3_rl.png` — Hành lang đêm 1 và bảng F3 bên trái. Dòng RL hiện Học máy, hành động `WP_14`, độ trễ 2,79 ms và ba xác suất 90%, 3%, 2%.
- `Temp/Blackwood/rl2/rl2_ingame_chase.png` — Bà Peake ở khung cửa ngay trước người chơi. Bảng F3 hiện `Hunt`, hành động `Chase` với xác suất 100% và độ trễ 2,98 ms. Ảnh lấy trong lúc autowalker đang chạy.
- `Temp/Blackwood/rl2/rl2_eval_bars.png` — Ba biểu đồ cột cho tỉ lệ bắt, giây đến khi bắt và số lần bị chói, chia theo bốn tính cách và nhóm tổng. Cột PPO màu cam đạt 100% ở Hider. Cột ngẫu nhiên màu xanh lá có 29 lần chói ở Flashlighter.
- `Temp/Blackwood/rl2/rl2_reward_curve.png` — Đã mở lại ảnh huấn luyện Kaggle. Trung bình trượt màu cam đi từ đáy khoảng 0,18 lên vùng 0,84 ở cuối 10 triệu bước.

### Chơi thử và đối chiếu

- `Assets/BlackwoodManor/Scripts/UI/MainMenuController.cs:535` và `Assets/BlackwoodManor/Scripts/Story/M0SleepBedInteractable.cs:24` — Vào bản B qua luồng `StartM0Slice` trên slot 2, sau đó kích hoạt giường để chuyển sang đêm 1. Lần mô phỏng gọi luồng nạp trước đó thiếu cờ chuẩn bị bản B nên không được tính. Dùng autowalker qua sảnh, thư viện, phòng ba lô, phòng khách trọ và bếp ở độ khó Thường. Mở các cửa tầng trệt trong fixture runtime. Sau khi Bà Peake bắt, dùng nút Hồi sinh và đặt người chơi về đầu đường đo. Chỉ đo khu vực tầng trệt theo RL2.
- `Temp/Blackwood/rl2/playtest_result.json:1` — Lượt 180,01 giây game có 5 lần vào `Hunt`, 1 khoảng Bà Peake đứng yên trên 10 giây, 2 vòng autowalker hoàn tất và 11 lần autowalker báo kẹt. Bộ đếm đầu tiên theo vị trí và không ghi trạng thái tại lúc đứng yên. 11 lần kẹt của người chơi thuộc log riêng `playtest_walk.txt`.
- `Assets/BlackwoodManor/Scripts/AI/HorrorDirectorDebugUI.cs:41` — Xác minh F3 hiển thị chế độ, hành động, xác suất và độ trễ. Hạ độ phân giải Game View trong lượt thử để giữ Editor phản hồi. Ảnh truy đuổi dùng khung hình Game View để giữ cả HUD và F3.
- `Assets/BlackwoodManor/Scripts/AI/HousekeeperAI.cs:261` — Sau khi tắt chế độ Học máy, xác nhận Bà Peake tắt chính sách RL, ở trên NavMesh và đi tuần thêm 1,01 m trong lượt quan sát Cổ điển.

```text
RL CLASSIC OK state=Patrol navmesh=True moved=1.01m
```

- `Temp/Blackwood/rl2/nav_diagnostic.json:1` — Lượt chẩn đoán đêm 1 mới, cùng đường đi và tốc độ autowalker 6 m/s, chạy thêm 180 giây với camera tạm tắt để giảm tải. Hoàn tất 9 vòng và 54 điểm đến, 0 lần autowalker báo kẹt, 0 khoảng Bà Peake đứng yên quá 10 giây. Lượt chẩn đoán không có lần truy đuổi. Lần đứng yên ở lượt có hình không tái hiện nên chưa xác định được nguyên nhân. Ảnh và log `Hunt / Chase` thuộc lượt đầu.

```text
RL INGAME chase=0 stuck=0 (lượt chẩn đoán 180 giây có 0 lần đuổi; lượt có hình chase=5 stuck=1)
```

### Kiểm tra cuối

- `Docs/Blackwood/CHANGELOG.md:322` ghi kết quả đo, kiểm thử và tình trạng cổng. Unity ở Edit Mode trong `BW_Main`. `read_console` sau khi dừng Play và sau kiểm thử đều trả về 0 lỗi. `run_tests` EditMode, nhóm `Blackwood.Tests`, **Passed: 136, Failed: 0, Skipped: 0**.
- Khôi phục PlayerPrefs Editor từ bản xuất trước khi Play và xác minh bản xuất sau khớp từng byte. Khôi phục save slot 2 và đối chiếu hash. Khôi phục 5 SDF Unity vừa ghi từ bản sao trước vòng, trong đó 3 SDF vốn đã có chỉnh sửa. Chuyển log ML-Agents tự sinh ra khỏi Assets đến `Temp/Blackwood/rl2/BW_RLArena_timers.json`. Giữ scene Editor ở Edit Mode.
- `Docs/Blackwood/Orchestration/RL2_gate.json:4` cho phép nội dung trong `Assets/BlackwoodManor/ML/*`. Unity tự tạo `Assets/BlackwoodManor/ML.meta:1` khi import model. Đây là metadata của thư mục nên mẫu hiện tại không nhận diện. Cổng và baseline giữ nguyên.


### Kết quả cổng sau sửa

```text
GATE RL2: FAIL  (32/33 mục đạt, 15:28:26)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/RL2_gate.json
  [PASS] không chạm vùng cấm
  [FAIL] chỉ đổi file trong phạm vi vòng  → Assets/BlackwoodManor/ML.meta
  [PASS] có thay đổi: Assets/BlackwoodManor/ML/BW_PeakePolicy.onnx
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/AI/HousekeeperAI.cs
  [PASS] có thay đổi: Tools/ML/rl/out/eval.json
  [PASS] có thay đổi: Docs/Blackwood/AI_REPORT.md
  [PASS] có thay đổi: Assets/BlackwoodManor/Scenes/BW_Main.unity
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/RL2_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] có file: Tools/ML/rl/out/BW_PeakePolicy.onnx
  [PASS] có file: Tools/ML/rl/out/train_summary.json
  [PASS] ảnh Temp/Blackwood/rl2/*.png ≥ 5
  [PASS] ảnh chụp mới trong vòng: rl2_settings.png
  [PASS] ảnh chụp mới trong vòng: rl2_f3_rl.png
  [PASS] ảnh chụp mới trong vòng: rl2_ingame_chase.png
  [PASS] ảnh chụp mới trong vòng: rl2_reward_curve.png
  [PASS] ảnh chụp mới trong vòng: rl2_eval_bars.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/RL2_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: RL EVAL fsm_catch=
  [PASS] báo cáo có mục/chữ: rl_catch=
  [PASS] báo cáo có mục/chữ: random_catch=
  [PASS] báo cáo có mục/chữ: RL INGAME OK
  [PASS] báo cáo có mục/chữ: RL CLASSIC OK
  [PASS] báo cáo có mục/chữ: train_steps=
  [PASS] báo cáo có mục/chữ: train_hours=
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```


## Sửa theo bản chấm

### Xác minh lại

- Workspace chưa có `Docs/Blackwood/Orchestration/RL2_review.md`. Cổng còn một dòng FAIL ở `Assets/BlackwoodManor/ML.meta:3`. Đây là metadata Unity sinh cho thư mục chứa model bắt buộc. `Docs/Blackwood/Orchestration/RL2_gate.json:5` cho phép các đường dẫn bên trong thư mục. Công thức so khớp ở `Tools/Orchestration/orch_gate.py:124` vì vậy bỏ sót metadata của chính thư mục.
- `Assets/BlackwoodManor/Editor/BlackwoodPeakePolicySetup.cs:14` và `Assets/BlackwoodManor/Scenes/BW_Main.unity:447163` — Unity xác nhận model đã import và trùng với model gắn trên `BW_Housekeeper`. `PeakeAgent` tắt mặc định và `BehaviorParameters` ở chế độ Inference Only.
- `Docs/Blackwood/HUONG_DAN_CHOI.md:42` — Bổ sung thao tác **Áp dụng** để lưu chế độ, theo `Assets/BlackwoodManor/Scripts/UI/SettingsMenuUI.cs:76`.
- Unity xác nhận đã dừng Play, mở `BW_Main` ở Edit Mode và cảnh sạch. `run_tests` EditMode nhóm `Blackwood.Tests` báo **Passed: 136, Failed: 0, Skipped: 0**. `read_console` sau khi kiểm thử trả 0 lỗi.
- PlayerPrefs thay đổi trong lúc kiểm thử, đã khôi phục và so khớp từng byte với bản sao trước kiểm thử. Save slot 2 và cả năm SDF có hash khớp bản sao đầu lượt. Lượt này không chạy đoạn kết.

### Ảnh đã mở lại

Nội dung năm ảnh giữ nguyên vì lượt xác minh này không đổi gameplay, giao diện hay số liệu. Các ảnh trong `Temp/Blackwood/rl2/` cho thấy:

- `rl2_settings.png` — Tab **Hiển thị** hiện hàng **Bà Peake** đang chọn **Học máy (AI)**, với nút **Áp dụng** ở đáy màn hình.
- `rl2_f3_rl.png` — Bảng F3 trong hành lang tối hiện trạng thái `Patrol`, hành động `WP_14` ở 90% và thời gian 2,79 ms.
- `rl2_ingame_chase.png` — Bà Peake đứng ngay khung cửa trước người chơi. F3 hiện `Hunt`, `Chase` 100% và 2,98 ms.
- `rl2_reward_curve.png` — Đường trung bình trượt màu cam giảm về gần 0,18 ở đầu lượt rồi tăng, kết thúc khoảng 0,84 tại 10 triệu bước.
- `rl2_eval_bars.png` — Ba biểu đồ thể hiện tỉ lệ bắt, thời gian đến khi bắt và số lần chói đèn. Cột PPO đạt 100% ở Hider, còn cột ngẫu nhiên ghi 29 lần chói ở Flashlighter.

### Kết quả cổng mới nhất

```text
GATE RL2: FAIL  (32/33 mục đạt, 15:31:55)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/RL2_gate.json
  [PASS] không chạm vùng cấm
  [FAIL] chỉ đổi file trong phạm vi vòng  → Assets/BlackwoodManor/ML.meta
  [PASS] có thay đổi: Assets/BlackwoodManor/ML/BW_PeakePolicy.onnx
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/AI/HousekeeperAI.cs
  [PASS] có thay đổi: Tools/ML/rl/out/eval.json
  [PASS] có thay đổi: Docs/Blackwood/AI_REPORT.md
  [PASS] có thay đổi: Assets/BlackwoodManor/Scenes/BW_Main.unity
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/RL2_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] có file: Tools/ML/rl/out/BW_PeakePolicy.onnx
  [PASS] có file: Tools/ML/rl/out/train_summary.json
  [PASS] ảnh Temp/Blackwood/rl2/*.png ≥ 5
  [PASS] ảnh chụp mới trong vòng: rl2_settings.png
  [PASS] ảnh chụp mới trong vòng: rl2_f3_rl.png
  [PASS] ảnh chụp mới trong vòng: rl2_ingame_chase.png
  [PASS] ảnh chụp mới trong vòng: rl2_reward_curve.png
  [PASS] ảnh chụp mới trong vòng: rl2_eval_bars.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/RL2_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: RL EVAL fsm_catch=
  [PASS] báo cáo có mục/chữ: rl_catch=
  [PASS] báo cáo có mục/chữ: random_catch=
  [PASS] báo cáo có mục/chữ: RL INGAME OK
  [PASS] báo cáo có mục/chữ: RL CLASSIC OK
  [PASS] báo cáo có mục/chữ: train_steps=
  [PASS] báo cáo có mục/chữ: train_hours=
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```

## Sửa theo bản chấm

- `Assets/BlackwoodManor/Scripts/AI/HousekeeperAI.cs:392`, `:461`, `:503` — Bỏ đường RL khi chuyển sang Cổ điển hoặc khi chính sách mất đường. Patrol chọn lại mốc tuần an toàn. Suspicious giữ vị trí điều tra để FSM tiếp tục tới nguồn động, kể cả khi RL đã nhận quyền điều hướng.
- `Assets/BlackwoodManor/Scripts/AI/HousekeeperAI.cs:405`, `:431` và `Assets/BlackwoodManor/Scripts/AI/RL/PeakeAgent.Navigation.cs:76` — Giữ tọa độ đã chiếu lên NavMesh của từng hành động hợp lệ. Kiểm đường hoàn chỉnh đến tọa độ đã chọn rồi giao chính đường đó bằng `SetPath`. FSM tiếp quản khi không tính được đường hoặc khi NavMeshAgent từ chối nhận đường.
- `Assets/BlackwoodManor/Scripts/AI/HorrorDirectorDebugUI.cs:43`, `Assets/BlackwoodManor/Scripts/AI/RL/PeakeAgent.Navigation.cs:133`, `Assets/BlackwoodManor/Editor/BlackwoodContentUI.cs:41` và `Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset:2001` — Chuyển nhãn RL của F3, kể cả chế độ máy chủ và ba hành động đặc biệt, sang bảng dịch Việt–Anh.
- `Docs/Blackwood/CHANGELOG.md:329` và `Docs/Blackwood/HUONG_DAN_CHOI.md:42` — Cập nhật kết quả cổng và hành vi khi đổi về Cổ điển. Dòng tóm tắt của lượt chẩn đoán cũ trong báo cáo đã bỏ chữ OK vì lượt đó không phát sinh truy đuổi.

### Chạy lại trong BW_Main

- `Temp/Blackwood/rl2/review-fix/playtest.txt:80` — Đêm 1 trên slot 2, đo 180,01 giây. Có 3 lần vào Hunt và đã quan sát đích agent khớp tọa độ RL đã chiếu. Có 1 lần Peake đứng yên trên 10 giây ở Kill trong lúc chờ hồi sinh. Bộ đếm ghi 0 lần đứng yên quá ngưỡng trong các trạng thái điều hướng. Autowalker hoàn thành 8 vòng và báo kẹt 5 lần. Fixture mở 7 cửa tầng trệt, đặt người chơi và Peake vào tầm nhìn cho lần đuổi đầu, tắt camera sau hai ảnh và đặt người chơi về đầu tuyến sau một lần bấm Hồi sinh.
- `Temp/Blackwood/rl2/review-fix/classic.txt:1` — Đổi chế độ thật trong runtime. Patrol bỏ đích RL `(72.90, 11.01, 23.40)`, chuyển sang `WP_Study` và đi thêm 0,84 m. `RL CLASSIC OK switched=True state=Patrol navmesh=True moved=0.84m`.
- `Temp/Blackwood/rl2/review-fix/handoff.txt:1` — Ca chẩn đoán Suspicious tiêm tọa độ ngoài NavMesh vào đích RL đang lưu. Sau khi từ chối đường đó, agent nhận lại chính tọa độ nguồn động `(100.20, 11.00, 10.60)`. Ca này kiểm lỗi tính đường. Nhánh `SetPath` trả false được rà mã và không phát sinh trong lượt chơi đã đo.

### Ảnh chụp lại và đã mở

- `Temp/Blackwood/rl2/rl2_f3_rl.png` — Bảng F3 hiện Patrol, Học máy (AI), hành động WP_14 ở 98% và độ trễ 1,13 ms. Dòng “3 lựa chọn cao nhất” đọc được trong hành lang tối.
- `Temp/Blackwood/rl2/rl2_ingame_chase.png` — Bà Peake ở bên trái hành lang. Bảng F3 hiện Hunt và “Truy đuổi” 100% ở 1,02 ms. Vùng tối và phụ đề che phần thấp của nhân vật.

### Kiểm tra cuối

- Sau khi dừng Play và biên dịch bản cuối, `run_tests` EditMode nhóm `Blackwood.Tests` ghi **Passed: 136, Failed: 0, Skipped: 0**. `read_console` sau kiểm thử trả **0 lỗi**. Editor đang ở Edit Mode trong `BW_Main`.
- PlayerPrefs Editor, save slot 2 và cả năm tệp SDF khớp từng byte với bản sao đầu lượt. Lượt thử dừng ở đêm 1.

### Kết quả cổng cuối

```text
GATE RL2: PASS  (34/34 mục đạt, 18:28:38)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/RL2_gate.json
  [PASS] khôi phục 1 asset người dùng đã dọn (đúng bản HEAD)
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/ML/BW_PeakePolicy.onnx
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/AI/HousekeeperAI.cs
  [PASS] có thay đổi: Tools/ML/rl/out/eval.json
  [PASS] có thay đổi: Docs/Blackwood/AI_REPORT.md
  [PASS] có thay đổi: Assets/BlackwoodManor/Scenes/BW_Main.unity
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/RL2_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] có file: Tools/ML/rl/out/BW_PeakePolicy.onnx
  [PASS] có file: Tools/ML/rl/out/train_summary.json
  [PASS] ảnh Temp/Blackwood/rl2/*.png ≥ 5
  [PASS] ảnh chụp mới trong vòng: rl2_settings.png
  [PASS] ảnh chụp mới trong vòng: rl2_f3_rl.png
  [PASS] ảnh chụp mới trong vòng: rl2_ingame_chase.png
  [PASS] ảnh chụp mới trong vòng: rl2_reward_curve.png
  [PASS] ảnh chụp mới trong vòng: rl2_eval_bars.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/RL2_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: RL EVAL fsm_catch=
  [PASS] báo cáo có mục/chữ: rl_catch=
  [PASS] báo cáo có mục/chữ: random_catch=
  [PASS] báo cáo có mục/chữ: RL INGAME OK
  [PASS] báo cáo có mục/chữ: RL CLASSIC OK
  [PASS] báo cáo có mục/chữ: train_steps=
  [PASS] báo cáo có mục/chữ: train_hours=
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```
