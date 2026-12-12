# UI1 — Làm đẹp giao diện trong game (bản B)

Người lập: Claude Opus 5.5 · Người làm: **Gemini 4 Neon High** · Ngày: 2026-12-02 · Chạy **sau R5a**, trước R5b.
Yêu cầu người dùng: "phần giao diện hơi xấu". Ảnh hiện trạng: `Temp/verify_m0_day_kitchen_hud.png`, `Temp/verify_m0_calendar_hud.png`, `Temp/Blackwood/r5a/*.png`.

## Lỗi nhìn thấy ở hiện trạng
- HUD M0 góc trên phải là chữ nhỏ kiểu debug ("GĐ 1 (Lạc lối) · Đất: 3/3", "Bể nước Bếp: Rút cạn"), không có nhịp chữ/biểu tượng.
- Mục tiêu góc trên trái vẫn ghi "Vào dinh thự Blackwood" khi đã ở bản B.
- Lịch: 5 ô phẳng màu tím/đỏ, hầu như trống, chữ ô quá nhỏ, nút "Đóng" lệch phong cách; bảng hướng dẫn phím (góc dưới trái) lộ đè sau lớp mờ.
- Màn chết/hồi sinh (xem ảnh R5a) — đánh giá lại theo cùng phong cách.

## Việc (chỉ phong cách hiển thị — không đổi logic gameplay, không đổi Slot 1/IK đèn pin)
1. **Một bộ phong cách chung trong `UIKit`** (màu, cỡ chữ, viền, panel bo góc mờ, khoảng cách) và dùng nó cho: HUD M0, mục tiêu, toast, lịch, màn chết, menu tạm dừng. Không tạo font mới; dùng Be Vietnam Pro (UI) / Noto Serif (giấy, lịch, tài liệu). Không dùng ký tự `▮ ■ █ ● → □` (font thiếu) — vẽ bằng `Image`.
2. **HUD bản B (góc trên phải):** khối gọn: dòng 1 "NGÀY 1/2 · Sáng" + thanh tiến trình khung giờ (Image); dòng 2 mỗi em đang bật một hàng: tên em + 5 chấm giai đoạn (Image, sáng/tối) + biểu tượng vật gọi hồn còn mấy lượt. Chữ ≥ 18 px ở 1080p, đọc được trên nền sáng và tối (panel nền mờ).
3. **Mục tiêu** lấy theo trạng thái bản B (chữ trong `BW_TextTable`), không còn câu của chiến dịch cũ.
4. **Lịch** kiểu tờ giấy vẽ sáp màu: nền giấy (Noto Serif), số ô = `TotalDays`, ô đã qua có dấu X sáp đỏ vẽ bằng Image, ô đêm cuối có câu cảnh báo; nút đóng cùng kiểu `UIKit`; mở lịch thì ẩn bảng hướng dẫn phím và HUD phía sau.
5. Màn chết: tiêu đề, nút HỒI SINH / THOÁT cùng kiểu `UIKit`, chữ tiếng Việt đủ dấu.
6. Chữ hiển thị mới đặt trong `BW_TextTable` (tiếng Việt + tiếng Anh).

## Kiểm tra (Play, slot 2, không `GameFlow.Set`)
- Ảnh trước/sau cùng góc ở 1920×1080 trong `Temp/Blackwood/ui1/`: `ui1_hud_day.png`, `ui1_hud_night.png`, `ui1_calendar.png`, `ui1_death.png`, `ui1_pause.png` (+ `*_before.png` nếu chụp được).
- Tự mở từng ảnh, mô tả đúng cái thấy: chữ không tràn/không đè nhau, không ô vuông thiếu glyph, đọc được ở nền sáng (ban ngày) và tối (ban đêm).
- Console 0 lỗi; EditMode `Blackwood.Tests` Failed = 0; `git checkout` font SDF nếu Unity tự ghi mà trước vòng chưa sửa.
- Báo cáo `UI1_gemini_report.md`; cổng `orch_gate.py check UI1` PASS. Sonnet chấm ảnh.
