# R1b — Sửa theo kết quả kiểm tra R1

Người lập: Claude Opus 5.5 · Người làm: Gemini 4 Neon High · Ngày: 2026-12-02
Đầu vào: `R1_review.md` (KHÔNG ĐẠT: C4, C8). Giữ nguyên mọi thứ của R1 đã đạt; chỉ sửa các mục dưới đây.

## Quyết định của người lập kế hoạch (sửa lại R1_plan.md, không phải lỗi của Gemini)
- **D1 — #14 `V11_HurricaneLantern`:** chấp nhận vị trí hiện tại (đầu lối xuống tầng hầm cũ trong Nhà Hale). NavMesh chưa phủ khu này nên miễn `navMeshDistance ≤ 2` cho #14 **đến R2** (R2 mở rộng NavMesh). Báo cáo ghi `navMeshExempt: "R2 - ngoài vùng BW_NavMesh"`.
- **D2 — #2 `V11_PocketWatch` và #3 `V11_ConchShell`:** là vật nằm *bên trong* thân đồng hồ nên tiêu chí `groundGap` không áp dụng. Thay bằng: `insideParentBounds = true` (bounds renderer của vật nằm trọn trong bounds renderer của #1, co vào 0.01 m) và `supportCollider = "parent:V11_GrandfatherClock"`, `groundGap = null`.
- **D3 — `Support_ChildRoomTable`:** chấp nhận bàn kê cho hộp nhạc, với điều kiện: được dựng bởi `Build()` (idempotent), nằm dưới `BW_V11_Props/Floor2`, là một dòng trong bảng `Specs` (hoặc bảng phụ trợ tĩnh riêng), có trong `placement_report.json` với `groundGap`, `overlapsBlocked`, collider/static như đồ to; không chắn giường, tủ trốn, cửa.

## Việc phải sửa
1. **#10 `V11_BrokenLantern` — model gộp 3 đèn nhỏ (cao 0.117 m).** Trong `BlackwoodV11Placement` (KHÔNG sửa `BlackwoodV11ModelSetup.cs`, KHÔNG sửa `Assets/ThirdParty/**`):
   - Kiểm tra cấu trúc prefab `BW_V11_BrokenLantern`. Nếu 3 đèn là các object/renderer riêng: sau khi Instantiate, chỉ giữ chiếc **vỡ nhất** (chiếc có mảnh vỡ/kính rơi), tắt hoặc xóa 2 chiếc còn lại khỏi instance trong scene.
   - Nếu là một lưới gộp: viết hàm editor tách lưới theo cụm đỉnh liên thông, lưu chiếc vỡ nhất thành asset mới `Assets/BlackwoodManor/Prefabs/V11Props/Derived/BW_V11_BrokenLantern_Single.asset` (mesh) + prefab `BW_V11_BrokenLantern_Single.prefab` dùng lại vật liệu cũ, tâm đáy tại y = 0; ghi qua `AssetDatabase`, idempotent.
   - Scale đều để chiều cao còn **0.30–0.40 m** (đèn lồng cầm tay). Sau đó vẫn bám đất (`groundGap` trong [−0.01, +0.02]), vẫn cách tâm #9 0.8–1.5 m, không chạm vòng đá bãi tro. Có thể đặt nghiêng/đổ (cốt truyện: đèn bị bỏ lại) nhưng phải bám đất.
2. **Report:** thêm trường `insideParentBounds` (cho #2, #3), `navMeshExempt` (cho đồ được miễn, ghi lý do), và đưa `Support_ChildRoomTable` vào báo cáo (D3). `groundGap = null` cho #2, #3.
3. **Chạy lại** menu `0d` trên `BW_Main` (kiểm không Play), lưu scene, chạy `Report()`.
4. **Ảnh:** chụp lại `r1_broken_lantern.png` (thấy rõ 1 đèn cạnh bãi tro, có người tham chiếu kích thước hoặc vật quen thuộc trong khung) và `r1_musicbox.png` (thấy cả bàn kê). Các ảnh khác giữ nguyên nếu vật không đổi.
5. **Báo cáo:** cập nhật `R1_gemini_report.md` → thêm mục "R1b" ở đầu: thay đổi gì, số liệu mới của #2, #3, #10, #14, bàn kê; mục "việc chưa làm được" phải trung thực (không ghi "không bỏ sót" nếu còn hạng mục chưa đạt).

## Kiểm thử
- `read_console` 0 lỗi mới; `run_tests` EditMode `Blackwood.Tests` không có ca trượt mới.
- `placement_report.json`: mọi đối tượng đạt tiêu chí R1 sau khi áp dụng D1–D3; #10 cao 0.30–0.40 m.
- Tự mở 2 ảnh chụp lại để soi.

## Ràng buộc
Như R1 (`R1_plan.md` mục Ràng buộc). Thêm: không đổi vị trí các vật đã đạt (#1, #3–#9, #11–#13) trừ khi bắt buộc để sửa mục trên; nếu đổi phải ghi lý do.

## Tiêu chí nghiệm thu R1b (Sonnet chấm)
- B1 #10 chỉ còn 1 đèn, cao 0.30–0.40 m, bám đất, đúng khoảng cách với #9; không sửa ModelSetup/ThirdParty.
- B2 Report có `insideParentBounds` đúng cho #2/#3, `navMeshExempt` cho #14, có bàn kê; số liệu khớp scene.
- B3 Bàn kê đáp ứng D3.
- B4 Toàn bộ C1–C9 của R1 vẫn đạt (sau khi áp dụng D1–D3), reviewer phải **mở đủ 14 ảnh**.
- B5 Báo cáo trung thực.
