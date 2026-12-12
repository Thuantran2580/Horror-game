# F — Chơi thử cuối: đơn (thắng/thua) · co-op qua Docker · Android · gói nộp

Người lập: Claude Opus 5.5 (viết sẵn 2026-12-03) · Chạy sau Q1 và các lượt khắc phục co-op được chấm, đối chiếu và commit. Chọn người làm theo `Tools/Orchestration/accounts.json`. **Thay cho R9.**
Đầu vào: `R9_plan.md` (phần chơi thử đơn), báo cáo và bản chấm R6…YL2, Q1/Q1R/Q1S và `LESSONS.md`.

Trước khi chạy: kiểm lại dung lượng C/D, module Windows/Android/Linux Dedicated Server và Docker Linux engine. Dùng thư mục tạm trên C nếu bước đóng gói cần thêm chỗ, xuất bản nộp vào `Builds/Submit/`. Giữ riêng bản thử cũ với bản dựng mới và ghi đường dẫn bản dựng được dùng ở từng phép thử. Khởi động Docker khi đã nhả phiên Unity dùng cho lượt Q1S.

## Việc
1. **Đơn:** làm mục 1–3 của `R9_plan.md` (StartFull thắng + thua bằng đường đi thật, bị bắt thật 1 lần, sửa chỗ kẹt, `BlackwoodAudit`) — in `PLAYTEST FULL WIN`, `PLAYTEST FULL LOSE`.
2. **Co-op qua Docker:** server trong Docker (`Docker/README.md`) + 2 client (exe + Editor, hoặc 2 exe): cùng giải thoát Ollie (một người gọi tên, người kia rắc đất…), một người bị bắt rồi hồi sinh, ngủ chuyển ngày cần cả hai → in `NET COOP OLLIE FREED`. Ghi các chỗ lệch đồng bộ và sửa.
3. **Android:** build .apk mới; Device Simulator (hoặc máy thật) chạy từ menu → Ván mới → nhặt 1 đồ → mở lịch; đo FPS. In `ANDROID SMOKE OK`.
4. **AI:** hỏi Ollie 1 câu qua LLM trong ván co-op (server Docker gọi Ollama trong compose) → `LLM OK`.
5. **Gói nộp** `Builds/Submit/` (không commit): `Blackwood-Windows.zip`, `Blackwood.apk`, hướng dẫn `HOW_TO_RUN.md` (chạy exe, cài apk, `docker compose up`, vào phòng bằng IP), ảnh chụp chính. Ghi kích thước từng file.
6. "Hướng dẫn chơi thử cho người dùng" cuối báo cáo (như R9) + cách chơi co-op.

- **AI học máy (RL2, YL2):** trong lượt chơi đơn bật chế độ "Bà Peake: Học máy" chơi 3 phút đêm 1 (không kẹt, có đuổi) và bật Ống kính AI nhìn Bà Peake (khung đỏ đúng). Bản Android: Ống kính AI dùng `BW_YOLO_320` không lỗi (hoặc ghi rõ tắt trên Android). Ghi dòng `F ML OK`.

## Kiểm tra (slot 2; `reg export/import` PlayerPrefs trước/sau khi chạy tới kết thúc)
- Ảnh `Temp/Blackwood/f/`: `f_win_end.png`, `f_lose_end.png`, `f_coop_two_views.png`, `f_android_sim.png`, `f_llm_coop.png`.
- Báo cáo có `PLAYTEST FULL WIN`, `PLAYTEST FULL LOSE`, `NET COOP OLLIE FREED`, `ANDROID SMOKE OK`, `LLM OK`, FPS PC + Android.
- EditMode Failed = 0; Console 0 lỗi.
- Báo cáo `F_gemini_report.md`; cổng `orch_gate.py check F` PASS. Sau F: người dùng chơi thử (U2) → R10.
