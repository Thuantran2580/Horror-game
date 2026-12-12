# B1 — Model Blender: thuyền gỗ Ollie, bi đất nung + bản đồ phấn Toby (luồng song song)

Người lập: Claude Opus 5.5 · Người làm: **Gemini 4 Neon Medium** · Ngày: 2026-12-02
Chạy **song song** với R4 (agent kia giữ Unity). Vì vậy: **KHÔNG gọi `unityMCP`, KHÔNG tạo/sửa/xóa file trong `Assets/`.** Chỉ dùng Blender chạy nền:
`"C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" --background --factory-startup --python Tools/Blender/blackwood_props.py -- "D:/github/Fork/refactored-adventure/Tools/Blender/out" <TênModel...> [--preview]`
(kiểm tra đường dẫn repo thật trước khi chạy; nếu khác thì dùng đường dẫn thật).

## Việc
Thêm 3 hàm vào `Tools/Blender/blackwood_props.py` (theo kiểu các hàm có sẵn: `prism`, `turned`, `add`, `bevel`, `join`, `assign`) và đăng ký vào `BW_BUILDERS`:
1. `BW_WoodenBoat` — thuyền đồ chơi gỗ tự đẽo của trẻ con, dài 0.28–0.34 m: thân vát mũi nhọn (không phải hộp chữ nhật), lòng thuyền lõm, đuôi phẳng, cột buồm + cánh buồm vải/giấy hơi cong. Gỗ sẫm, sơn bong.
2. `BW_ClayMarble` — viên bi đất nung đường kính 0.016–0.022 m, màu đất nung (nâu đỏ), không bóng, hơi méo tay nặn.
3. `BW_ChalkMap` — tấm bảng đá đen/gỗ mỏng hoặc tờ giấy gấp khoảng 0.22–0.30 × 0.15–0.22 m có nét phấn trắng vẽ đường hầm (lưới đường + dấu X), nét phấn là hình học nổi mỏng (không dùng ảnh).
- Dùng **vật liệu đã có** trong `M()`/`BW()` nếu được. Nếu bắt buộc thêm vật liệu mới (`mat("M_BW_...")`), ghi tên vào báo cáo: R5 sẽ thêm dòng `Spec` trong `BlackwoodPropTextures` (file trong `Assets/` — vòng này không được sửa).
- Tâm (origin) ở **đáy giữa** vật (để đặt lên sàn/bàn không lún).

## Kiểm tra
- Xuất 3 FBX vào `Tools/Blender/out/` và chụp preview: chạy `--preview` hoặc render riêng 3 model, lưu ảnh vào `Temp/Blackwood/b1/b1_preview.png` (có thể thêm ảnh cận từng model `b1_<tên>.png`).
- **Tự mở ảnh** (Read) và mô tả đúng những gì thấy (LESSONS: ảnh phải chứng minh lời khẳng định). Đo kích thước bounding box trong Blender và dán số vào báo cáo.
- Báo cáo `Docs/Blackwood/Orchestration/B1_gemini_report.md`: hàm đã thêm, kích thước đo được, vật liệu dùng (cũ/mới), mô tả ảnh, việc R5 cần làm để nhập (`Blackwood/Build/2b. Import Blender Models`, `Settle` nếu cần).
- Chạy `python -I -X utf8 Tools/Orchestration/orch_gate.py check B1` tới khi PASS.
