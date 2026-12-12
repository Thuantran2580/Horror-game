# Báo cáo thực hiện RL1b — Arena huấn luyện Bà Peake

Người làm: Codex · Vòng RL1b · 2026-12-03

## Việc đã làm theo từng mục của kế hoạch

1. **RL1B INSPECT FIX OK** — `RunnerBot.cs` gọi `CanSeeBotNow()` và lưu `SeenEnteringHide` trước khi đặt `IsHiding`. Log `Peake/SeenEnteringHide` ghi lần đầu Peake thấy bot vào chỗ trốn trong mỗi tập, kể cả khi cùng tập có nhiều lần trốn. Đã rà các chỗ dùng `IsHiding` và `CanSeeBotNow()`. Cảm nhận trực tiếp cố ý bỏ qua bot đã trốn. Inspect và kiểm tra bắt bot đang trốn dùng trạng thái đã ghi từ lúc vào. Các kiểm tra còn lại điều khiển hành vi, tiếng động, đèn pin hoặc hiển thị bot đang trốn.
2. **RL1B NAVMESH FIX OK** — `PeakeAgent.cs` thử điểm sinh ban đầu và tối đa 5 waypoint ngẫu nhiên khác nhau, có lọc tầng theo curriculum hiện hành và kiểm tra kết quả đặt agent. Nếu hết điểm hợp lệ, tập kết thúc ở tick vật lý kế tiếp, không thêm thưởng hay phạt. Việc hoãn một tick tránh đệ quy vì ML-Agents gọi lại `OnEpisodeBegin()` ngay trong `EndEpisode()`. Cảnh báo cách nhau ít nhất 100 tập. Trong `FixedUpdate()`, đồng hồ tập luôn tăng trước các nhánh thoát. Khi agent mất NavMesh, tập kết thúc nếu mất liên tục quá 2 giây hoặc tới giới hạn thời lượng. Khi agent trở lại NavMesh, bộ đếm mất NavMesh về 0.
3. **EditMode** — Thêm 6 ca trong `PeakeRLTests.cs` cho việc thấy bot trước khi trốn, trường hợp bot ngoài tầm nhìn, ngưỡng 2 giây, giới hạn thời lượng tập và trường hợp agent đang trên NavMesh.
4. **Build và gói** — Dùng hai entry point của `BlackwoodBuildTools`. Windows đạt `Succeeded` (142,3 MiB, 47,2 giây, 0 lỗi, 5 cảnh báo). Linux Dedicated Server đạt `Succeeded` (141,7 MiB, 138,7 giây, 0 lỗi, 933 cảnh báo). Lệnh Unity MCP đợi bản Linux hết thời gian chờ trong lúc Editor đang build. Sau đó đã xác minh báo cáo build mới, timestamp và assembly mới trong gói. Đã giải nén thử và chạy đoạn dò tệp của `rl_kaggle.py` với thư mục Kaggle giả lập. Tìm được file ELF, thư mục dữ liệu, 9 thư viện `.so*`, YAML và `requirements.txt` với `mlagents==1.1.0`.
   - `KAGGLE PACKAGE bw_rl_env.zip size=51131940 bytes` (203 mục), tại `Temp/Blackwood/kaggle/bw_rl_env.zip`.
5. **Hai log** — Thêm mục RL1b vào `CHANGELOG.md` và một dòng về bản huấn luyện vào `HUONG_DAN_CHOI.md`. Mục còn thiếu trong hướng dẫn vẫn ghi mô hình học máy chưa có trong bản chơi.

## Ảnh

- `Temp/Blackwood/rl1b/smoke_out/reward_curve.png` — Bản lưu biểu đồ lượt đầu, PNG 1300 × 650. Trục ngang là bước huấn luyện, trục dọc là phần thưởng tích lũy trung bình. Đường xanh nhạt có mốc đầu **0,203**, đỉnh khoảng **0,807** ở bước 76.000 và mốc cuối **0,297**. Đường đỏ là trung bình trượt 9 mốc, lên khoảng 0,61 rồi giảm và nhích lên ở cuối.

## Kiểm thử

- `run_tests` EditMode với `group_names: ["Blackwood.Tests"]` → **Passed: 128**, **Failed: 0**, **Skipped: 0**, 2,87 giây. Job `c2dfdfbcb2ce4d5e866d2f8cf97bb43f`.
- Unity Editor ở Edit Mode. `read_console` trả 0 lỗi trước và sau lượt EditMode cuối. Trạng thái font cuối vòng có đúng ba SDF đã sửa sẵn lúc đầu là BeVietnamPro SemiBold, NotoSerif Bold và NotoSerif Regular.
- Lượt Windows chạy bằng `powershell -ExecutionPolicy Bypass -File Tools/ML/rl/train_peake.ps1 -Minutes 10 -RunId peake_rl1b_smoke` với `PYTHONUTF8=1` sau khi lần mở đầu gặp lỗi đọc YAML bằng CP1252. Bốn tiến trình chạy đủ 10 phút huấn luyện. TensorBoard ghi 184.000 bước tại mốc cuối, thưởng 0,2032 → 0,2975, đỉnh 0,8073. Trainer đạt `Stage2_TwoFloorsAllBots`.
- `SEEN_ENTERING_HIDE count=2` — `Player-0.log:26` ghi `episode=137`, `Player-2.log:26` ghi `episode=145`. Hai Player còn lại không có mẫu dương. Log nằm trong `Tools/ML/rl/results/peake_rl1b_smoke/run_logs/`. Đã xác nhận cả bốn tiến trình arena đã thoát.
- Checkpoint `PeakeAgent-174988.onnx` được xuất trong lúc huấn luyện và qua `onnx.checker.check_model`. Đã lưu đầu ra smoke tại `Temp/Blackwood/rl1b/smoke_out/` và khôi phục đầu ra mặc định của công cụ từ bản sao trước lượt chạy.

## Giới hạn / việc chưa làm

- Không thấy lỗi khởi tạo hoặc mất NavMesh trong log của lượt huấn luyện. Lượt chạy chưa đạt điều kiện tắt sạch. Khi đủ 10 phút, trainer quá hạn dừng mềm 45 giây và bị cưỡng bức dừng, trả mã 1. Script bọc trả mã 0 vì có checkpoint. Log Player ghi ngắt gRPC lúc tắt, hai cảnh báo ghi timers và một dòng `Curl error 23` ngay trước lúc một Player báo ngắt kết nối.
- RAM trống thấp nhất do script ghi nhận là 0,04 GB trong lúc chạy cùng Editor. Bản Linux đã qua build, đóng gói và kiểm tra dò tệp cục bộ. Chạy Linux trên Kaggle ở ngoài lượt kiểm thử này.

## Kết quả cổng

<pre>
GATE RL1b: PASS  (24/24 mục đạt, 13:59:52)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/RL1b_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/AI/RL/RunnerBot.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/AI/RL/PeakeAgent.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Tests/Editor/*
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/RL1b_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] có file: Temp/Blackwood/kaggle/bw_rl_env.zip
  [PASS] có file: Builds/RLArenaLinux/BW_RLArena.x86_64
  [PASS] ảnh Temp/Blackwood/rl1b/*.png ≥ 1
  [PASS] ảnh chụp mới trong vòng: rl1b_smoke_reward.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/RL1b_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: RL1B INSPECT FIX OK
  [PASS] báo cáo có mục/chữ: RL1B NAVMESH FIX OK
  [PASS] báo cáo có mục/chữ: SEEN_ENTERING_HIDE count=
  [PASS] báo cáo có mục/chữ: KAGGLE PACKAGE bw_rl_env.zip size=
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /SEEN_ENTERING_HIDE count=&#48;\b/
</pre>

## Sửa theo bản chấm

1. `Assets/BlackwoodManor/Scripts/AI/RL/RunnerBot.cs:289` kiểm tra `IsStunned` cùng tầm nhìn trước khi bật `IsHiding`. Thêm ca hồi quy tại `Assets/BlackwoodManor/Tests/Editor/PeakeRLTests.cs:13`. Bot nằm trong tầm nhìn theo hình học nhưng Peake đang choáng, nên `SeenEnteringHide` phải là `false`.
2. `Tools/ML/rl/run_train.py:178` kết thúc vòng lặp giữa hai bước huấn luyện khi hết giờ theo đồng hồ đơn điệu. ML-Agents sau đó tự lưu ONNX và đóng môi trường. `Tools/ML/rl/run_train.py:156` cho RPC đang xử lý thời gian trao phản hồi kết thúc, và `Tools/ML/rl/run_train.py:169` tạo thư mục Player riêng trên Windows để mỗi tiến trình ghi timers vào tệp riêng. `Tools/ML/rl/run_train.py:357` yêu cầu trainer thoát mã 0 mới báo chạy thành công.

- Bản Windows mới build thành công với 0 lỗi và 10 cảnh báo. Lệnh `powershell -ExecutionPolicy Bypass -File Tools/ML/rl/train_peake.ps1 -Minutes 10 -RunId peake_rl1b_fix_smoke` chạy đủ 600 giây huấn luyện với 4 môi trường. Từ khởi tạo đến lúc đóng trainer là 635,5 giây. Trainer và script đều thoát mã 0. TensorBoard ghi mốc cuối 236.000 bước và trainer tự lên `Stage2_TwoFloorsAllBots`.
- `SEEN_ENTERING_HIDE count=2`. `Tools/ML/rl/results/peake_rl1b_fix_smoke/run_logs/Player-0.log:26` ghi tập 225 và dòng 27 ghi tập 236. Cả bốn Player ghi trạng thái `Shutdown` rồi thoát. Kiểm toàn bộ log trainer và Player ghi nhận 0 dòng lỗi, gồm các lỗi I/O, gRPC và lưu timers từng xuất hiện. Trainer có cảnh báo `pkg_resources` và cảnh báo PyTorch khi xuất ONNX với LSTM. Mô hình cuối là `PeakeAgent-239930.onnx`.
- Đã mở ảnh mới `Temp/Blackwood/rl1b/rl1b_smoke_reward.png` (1300 × 650). Trục ngang là số bước, trục dọc là phần thưởng tích lũy trung bình. Đường xanh bắt đầu ở 0,417, đạt đỉnh khoảng 0,755 ở 192.000 bước và kết thúc ở 0,114. Đường đỏ là trung bình trượt 11 mốc, lên khoảng 0,55 rồi giảm gần cuối.
- ONNX cuối qua `onnx.checker.check_model`. Bản smoke lưu tại `Temp/Blackwood/rl1b/fix_smoke_out/`. Đã khôi phục các tệp đầu ra mặc định sau lượt chạy.
- Bản Linux Dedicated Server mới build thành công với 0 lỗi và 929 cảnh báo. Lệnh MCP hết thời gian chờ trong lúc build, kết quả được xác nhận bằng báo cáo build mới. `KAGGLE PACKAGE bw_rl_env.zip size=51131948 bytes`. Gói gồm 203 tệp và 9 thư viện động. Đã kiểm CRC toàn gói, chữ ký ELF, cấu hình và hash assembly khớp bản build Linux mới. Bản Linux được kiểm tra cục bộ ở bước build và đóng gói.
- `run_tests` EditMode `Blackwood.Tests` trả về **Passed: 129**, **Failed: 0**, **Skipped: 0** trong 3,81 giây, job `39da826e76894805a9c0457f0159552e`. Unity ở Edit Mode và lần `read_console` sau build trả 0 lỗi. Ba SDF có thay đổi từ trước khớp hash đầu vòng RL1b. Lượt này chạy arena headless và EditMode, không nạp save hay chạy kết thúc cốt truyện.
- Cổng tạm báo ngoài phạm vi với bốn tệp `Assets/Resources/PerformanceTestRun*.json*` Unity tạo trong lúc build. Unity tự dọn chúng sau khi build xong.

### K?t qu? c?ng sau s?a

<pre>
GATE RL1b: PASS  (24/24 mục đạt, 14:26:26)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/RL1b_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/AI/RL/RunnerBot.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/AI/RL/PeakeAgent.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Tests/Editor/*
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/RL1b_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] có file: Temp/Blackwood/kaggle/bw_rl_env.zip
  [PASS] có file: Builds/RLArenaLinux/BW_RLArena.x86_64
  [PASS] ảnh Temp/Blackwood/rl1b/*.png ≥ 1
  [PASS] ảnh chụp mới trong vòng: rl1b_smoke_reward.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/RL1b_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: RL1B INSPECT FIX OK
  [PASS] báo cáo có mục/chữ: RL1B NAVMESH FIX OK
  [PASS] báo cáo có mục/chữ: SEEN_ENTERING_HIDE count=
  [PASS] báo cáo có mục/chữ: KAGGLE PACKAGE bw_rl_env.zip size=
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /SEEN_ENTERING_HIDE count=&#48;\b/
</pre>
