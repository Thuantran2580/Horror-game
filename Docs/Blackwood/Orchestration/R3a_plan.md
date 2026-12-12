# R3a — Kiểm kê M0 bằng ĐỌC CODE (luồng song song, KHÔNG dùng Unity)

Người lập: Claude Opus 5.5 · Người làm: **Gemini 4 Neon Medium** · Ngày: 2026-12-02
Chạy **song song** với một agent khác đang giữ Unity Editor. Vì vậy:
- **TUYỆT ĐỐI KHÔNG gọi bất kỳ tool `unityMCP` nào** (không read_console, không execute_code, không manage_*). Không vào Play. Không tạo/sửa/xóa file trong `Assets/`, `Packages/`, `ProjectSettings/`.
- Chỉ đọc file và ghi `Docs/Blackwood/Orchestration/R3a_gemini_report.md`.

## Việc
Làm **bảng 20 mục** của `R3_plan.md` (đọc file đó), nhưng chỉ bằng đọc code/asset/scene YAML. Mỗi dòng ghi:
- Trạng thái theo code: `CÓ CODE` / `MỘT PHẦN` / `THIẾU` / `CẦN CHẠY THỬ` (khi chỉ Play mới biết).
- Bằng chứng: file:dòng (lớp, hàm, trường), asset nào, scene object nào (tìm trong `BW_Main.unity` bằng tìm chuỗi nếu cần).
- Nếu `CẦN CHẠY THỬ`: ghi **bước kiểm cụ thể** để vòng R3b (có Unity) làm nhanh — gồm vị trí/tọa độ, tên object, lệnh/menu cần gọi.

Ngoài ra:
- Liệt kê các lớp/hệ thống tái dùng được cho Toby (tổng quát hóa từ code Ollie được không, cần đổi gì).
- Liệt kê chỗ hard-code "5 ngày" / danh sách 5 em cần thành cấu hình cho bản B (2 ngày, ollie + toby).
- Con thuyền gỗ của Ollie: model có trong project chưa (tìm `boat`, `thuyen`, `Boat` trong Assets), model tạm nào dùng được.
- Danh sách việc cho R4–R9 (nhỏ/vừa/lớn) và 5 rủi ro lớn nhất.

Đọc `Docs/Blackwood/Orchestration/LESSONS.md` trước. Không bịa: chỗ nào không chắc ghi rõ "chưa xác minh".
Chạy `python -I -X utf8 Tools/Orchestration/orch_gate.py check R3a` trước khi kết thúc, tới khi PASS.
