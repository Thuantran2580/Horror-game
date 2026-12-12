# R10 — Sửa theo góp ý chơi thử của người dùng (U2) + bản build Windows

Người lập: Claude Opus 5.5 (viết sẵn 2026-12-03) · Người làm: **Gemini 4 Neon Medium** (lỗi khó: High) · Chạy **sau U2**.
Đầu vào: `Docs/Blackwood/Orchestration/U2_feedback.md` (người dùng tự viết — mỗi dòng một góp ý, đánh số), `R9_gemini_report.md`, `LESSONS.md`.

## Việc
1. Đọc `U2_feedback.md`. Với **mỗi** góp ý: tái hiện (Play, slot 2) → sửa → kiểm lại; ghi bảng "Góp ý | Nguyên nhân | Sửa (file:line) | Ảnh/bằng chứng". Góp ý mơ hồ hoặc cần quyết định thiết kế lớn (thêm em, thêm kết thúc, đổi luật): **không tự làm**, ghi "cần người dùng quyết định" kèm 2 phương án.
2. Chạy lại `BlackwoodM0Playtest.StartFull(true)` và `StartFull(false)` sau khi sửa — vẫn in `PLAYTEST FULL WIN` / `PLAYTEST FULL LOSE`.
3. **Bản build Windows** (chỉ khi người dùng ghi "build: có" trong `U2_feedback.md`): File > Build Profiles — Windows, chỉ scene khởi động + `BW_Main` theo Build Settings hiện có (không đổi danh sách scene khác, không đổi Player Settings ngoài tên sản phẩm nếu cần), xuất ra `Builds/BlackwoodB/` (ngoài `Assets`, không commit). Chạy file .exe 1 lần tới menu chính, chụp `r10_build_menu.png` bằng chụp màn hình Windows nếu được. Lỗi build: ghi nguyên văn, không đổi package/pipeline để "chữa".
4. Cập nhật `Docs/Blackwood/CHANGELOG.md` mục "Bản B ngắn (2 ngày)" — tóm tắt R4…R10.

## Kiểm tra
- Ảnh `Temp/Blackwood/r10/` — ít nhất 1 ảnh cho mỗi góp ý có thể nhìn thấy (đặt tên `r10_fb<N>.png`).
- EditMode `Blackwood.Tests` Failed = 0; Console 0 lỗi; hoàn tác font SDF; PlayerPrefs đã `reg import`.
- Báo cáo `R10_gemini_report.md` có bảng góp ý và chữ `U2_feedback`; cổng `orch_gate.py check R10` PASS.
