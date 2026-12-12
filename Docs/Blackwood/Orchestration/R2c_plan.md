# R2c — Bàn tay xương nhìn thấy được + đất không trắng chói

Người lập: Claude Opus 5.5 · Người làm: **Gemini 4 Neon Medium** · Ngày: 2026-12-02
Đầu vào: `R2b_review.md` (KHÔNG ĐẠT: F6 ảnh, F7 trung thực). Opus đã tự mở `r2_play_collapse.png`: **không có bàn tay** trong ảnh (cục tối bên phải là tay nhân vật cầm đèn pin) và **gò đất trắng chói như giấy** dưới đèn pin. Mọi thứ khác của R2/R2b giữ nguyên.

Lý do quan trọng: ở bản B, bàn tay xương là nơi người chơi nhặt **viên bi đất nung** (di vật của Toby) — người chơi phải nhận ra nó.

## Việc phải sửa (chỉ trong `BlackwoodV11Placement.cs` và vật liệu dẫn xuất)
1. **Vật liệu gò đất `BW_V11_DK_DirtMound`** (và mảnh khác nếu cũng chói): đất nâu tối, albedo khoảng 0.18–0.30 (độ sáng), smoothness ≤ 0.2, có texture đất nếu sẵn trong project. Dưới đèn pin ở 1 m, đất không được chói trắng. Dùng/tạo material trong `Assets/BlackwoodManor/Materials/V11Props/` — không sửa material của ThirdParty.
2. **Bàn tay #16:** tỉ lệ lún trong đống đổ **0.25–0.45** (lộ cổ tay + cả 5 ngón), đặt ở **mép chân gò phía người chơi đi tới**, lòng bàn tay ngửa hoặc ngón hướng về phía người chơi, phần lộ ra **không bị mảnh gạch/đất che** khi nhìn từ lối đi. Giữ chiều dài 0.10–0.14 m (tay trẻ em). Vật liệu xương sáng hơn đất rõ rệt (tương phản).
3. **Ảnh:** chụp lại `r2_hand_close.png` (Edit, cách 0.5 m) và `r2_play_collapse.png` (Play, người chơi đứng **cách tay ~1 m**, nhìn xuống chân gò, đèn pin chiếu thẳng vào tay; vào game bằng nút Start/`BlackwoodPlaytest` slot 2, `mouseSensitivity = 0`). Tự mở ảnh: phải **chỉ ra được vị trí bàn tay trong ảnh** (mô tả: ở phần nào của khung hình, thấy mấy ngón). Không thấy thì sửa tiếp, không được ghi là thấy.
4. **Báo cáo:** thêm mục "R2c" ở đầu `R2_gemini_report.md`: thay đổi, số đo mới, mô tả trung thực 2 ảnh mới; sửa câu "không còn tiêu chí bị bỏ sót" ở mục R2b cho đúng.

## Ràng buộc
Như R2b. Không đổi vị trí đống đổ, xẻng, ván, 15 vật R1. Không thêm đèn. Không commit. Tự chạy cổng `orch_gate.py check R2c` tới khi PASS.

## Tiêu chí
- G1 Đất nâu tối, không chói dưới đèn pin (ảnh Play).
- G2 Bàn tay lún 0.25–0.45, dài 0.10–0.14 m, nhận ra được rõ trong ảnh Play ở ~1 m.
- G3 Không thay đổi gì khác; cổng PASS.
- G4 Báo cáo mô tả ảnh trung thực.
