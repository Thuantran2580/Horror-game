# Q1 — Sửa lỗi tồn đọng, test hồi quy, khả năng vận hành, nợ kỹ thuật

Người lập: Claude Opus 5.5 (2026-12-04, theo yêu cầu người dùng "sửa hết lỗi, kiểm thử lỗi tương lai, đánh giá vận hành, khắc phục nợ kỹ thuật") · Chạy sau YL2 đã commit, trước F.
Đầu vào: `Side/TECH_DEBT_AUDIT.md` (bản rà soát chỉ đọc, có thể đã cũ vài vòng — **kiểm lại từng mục trước khi sửa**), mọi `*_review.md` từ N1, `LESSONS.md`.
Hạn nộp 8/12: chỉ sửa cái an toàn. Mục audit đánh dấu "không nên sửa trước hạn" thì ghi lại, không làm.

## Việc
1. **Lập bảng** trong báo cáo: mọi mục P0/P1 của audit + mọi "Lỗi cần sửa"/"Ghi chú" còn mở ở các bản chấm N2, N3, M1, A1, RL2, YL2. Mỗi dòng: mã (Q1-01…), file:dòng, trạng thái `ĐÃ SỬA` / `ĐÃ CÓ TỪ TRƯỚC` / `HOÃN (lý do)`, bằng chứng (test/log/ảnh).
2. **Sửa toàn bộ P0 và P1** còn đúng. Tối thiểu phải xét: hồi sinh co-op chồng chỗ (`RespawnAtBedRpc` dùng `ComputeCoopSpawnPose`); gợi ý "rọi đèn" chỉ hiện cho người bị săn; `LoadingScreen` NullReference khi client rời phiên; RPC phía server kiểm `GameFlow.IsPlaying`; mọi chỗ phát âm thanh/hiệu ứng chạy được trên headless (không có AudioSource/camera); cửa/vật tương tác không đổi trạng thái nửa chừng khi gặp lỗi.
   **Chuyển từ bản chấm cuối N3 (người lập cho commit N3, dồn sang đây):** (a) `HousekeeperAI.cs` dòng ~482–484 và ~790 vẫn `PlayOneShot` trên dedicated server — chặn khi headless (giữ tín hiệu tiếng động cho AI); (b) log Docker vẫn có "Built-in Resource" truy cập sớm ngay sau `SERVER READY` (`Temp/Blackwood/n3/fix-door-docker.log:73`) — truy ra component khởi tạo và chặn trên headless; log Docker sạch lỗi là tiêu chí đạt.
3. **Test hồi quy EditMode** (`Tests/Editor/`, nhóm `Blackwood.Tests`) cho mọi logic thuần vừa sửa hoặc chưa có test (phiếu ngủ 2 người, chọn vị trí hồi sinh, kiểm quyền RPC tách ra hàm thuần, nạp save phiên bản cũ — dùng JSON mẫu cũ trong test). Ghi số test trước/sau.
4. **Kiểm thử tình huống tương lai qua Docker** (server trong compose + client exe/Editor), slot 2, sao lưu PlayerPrefs trước:
   - giải thoát Ollie, hồi sinh tại giường, ngủ cần cả hai người — in `Q1 COOP REGRESSION OK`;
   - client rớt mạng giữa ván rồi vào lại; server `docker restart` giữa ván → client về sảnh có thông báo, không treo — in `Q1 RESILIENCE OK`;
   - nạp một save cũ (tạo trước khi sửa) — in `Q1 SAVE COMPAT OK`.
5. **Vận hành:** thêm `healthcheck` cho `game-server` trong `Docker/docker-compose.yml` (vd. kiểm tiến trình/log `SERVER READY`), giới hạn log (`logging: max-size`), server không có Ollama vẫn chạy (LLM tắt êm, ghi log một dòng). Ghi vào `Docker/README.md` mục "Sự cố thường gặp".
6. **Nợ kỹ thuật an toàn:** lọc biến thể shader không dùng (URP: tắt tính năng không dùng trong asset pipeline / `IPreprocessShaders` trong `Editor/`) để build PC/Android nhanh hơn — đo thời gian build trước/sau (build thứ hai cùng cache không tính); xoá code chết chắc chắn không dùng (chỉ code, không xoá asset); liệt kê thay đổi chưa commit ngoài các vòng (`git status`) thành bảng "nên commit / nên bỏ / cần người dùng quyết" — **không tự revert**.
   **Lưu ý (người dùng xác nhận 2026-12-04):** ~2.070 file bị xoá trong `Assets/ThirdParty/` và `Assets/BlackwoodManor/` (Models, Textures…) là người dùng **chủ động dọn để giải phóng ổ SSD** — không khôi phục, không commit việc xoá. Chỉ kiểm: scene `BW_Main` và prefab đang dùng có tham chiếu bị thiếu (Missing Prefab/Material/Mesh) do việc dọn này không; có thì ghi danh sách vào báo cáo (đường dẫn asset gốc trong git) để người dùng quyết.
7. Báo cáo cuối có mục **"Đánh giá khả năng vận hành"** (server, client PC, Android, chạy lâu) và **"Nợ còn lại sau Q1"**.

## Kiểm tra
- Ảnh `Temp/Blackwood/q1/`: `q1_coop_respawn.png` (hai người hồi sinh không chồng nhau), `q1_server_restart.png` (client sau khi server restart), `q1_docker_health.png` (hoặc ghi nguyên văn `docker ps` có `healthy` vào báo cáo và chụp client).
- Báo cáo có `Q1 COOP REGRESSION OK`, `Q1 RESILIENCE OK`, `Q1 SAVE COMPAT OK`, `healthy`, bảng Q1-xx, số test trước/sau.
- EditMode Failed = 0; Console 0 lỗi. `Builds/` không commit.
- Báo cáo `Q1_gemini_report.md`; cổng `orch_gate.py check Q1` PASS.
