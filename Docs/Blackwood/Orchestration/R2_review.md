# R2 — Kết quả kiểm tra độc lập (Sonnet 5.5)

Unity MCP (`unityMCP`) không khởi động được (lỗi tải `mcpforunityserver` từ pypi.org). Vì vậy tôi không đọc được scene và console trực tiếp. E3–E5 và E7 chỉ kiểm được gián tiếp, qua `git diff`, `placement_report.json`, scene YAML và ảnh.

| Tiêu chí | Kết quả | Bằng chứng |
|---|---|---|
| E1 Mở rộng đúng công cụ, bảng tĩnh, idempotent, nhóm `Tunnel` | ĐẠT | `git diff` chỉ sửa `BlackwoodV11Placement.cs`. Có thêm `DungeonDerivedSpecs`, `CollapseSpecs` và 4 dòng `Specs`. `GroupNames` có `"Tunnel"`. Scene YAML có group `Tunnel` và `V11_TunnelCollapse`. Việc chạy menu `0d` hai lần chỉ có trong báo cáo, tôi không kiểm lại được. |
| E2 Đủ #15–#18, đúng cỡ | ĐẠT | `placement_report.json` ghi tay `lengthMeters` 0.1224 m (trong 0.10–0.14), xẻng 0.2516 m (trong 0.20–0.30), đống đổ cao 3.028 m và rộng 3.702 m (ngõ rộng 3.36 m). #18 có làm. Prefab đúng: `BW_V11_SkeletonHand`, `BW_V11_GardenTrowel`, `Struct_WoodBoard_A`. |
| E3 Ngõ cụt ngoài đường kiểm thử, đường kiểm thử vẫn thông | KHÔNG ĐẠT (chưa chứng minh đủ) | Vị trí nằm ở nhánh Đông của `HallUnderground` (x 91.6–95, z −97.2…−91.2), tách khỏi hành lang Nam z = −99.8. Hình học có vẻ hợp lệ. Nhưng chính báo cáo (§3.3, §5.3) thừa nhận chưa đi nốt 2 cầu thang lên 2ndFloor. Kế hoạch (Kiểm thử mục 5) yêu cầu đi cả đường. Tôi cũng không chạy lại được `NavMesh`/raycast. |
| E4 Số liệu đạt và khớp scene, R1 không đổi | ĐẠT một phần (không khớp scene được) | JSON đạt các điều kiện: `handInsideCollapseRatio` 0.516 (≤ 0.6), `distanceToHand` 0.969 m (0.5–1.5), `groundGap` 0, `navMeshExempt` đã ghi. Các đối tượng #1–#14 và bàn kê trong JSON không có dấu hiệu đổi (không có bản JSON cũ để so từng số). Tôi không đo lại được trên scene sống. |
| E5 Collider / NavMeshObstacle / static | ĐẠT (theo JSON) | #15: static, box collider, `hasNavMeshObstacle` = true (carve). #16 và #17: `isStatic` = false, không obstacle. #18 static + carve (không bị cấm). |
| E6 Không vi phạm ràng buộc, không thêm đèn | ĐẠT một phần (không đếm được đèn) | `R2_changes.txt` chỉ có `BlackwoodV11Placement.cs`, 4 prefab/asset dẫn xuất trong `Derived/` (kèm `.meta`), `BW_Main.unity` và báo cáo. Không có đường dẫn bị cấm. `git diff` không thêm code tạo `Light`. Số `Light` thực tế trong scene (MapDuoiLongDat, BW_V11_Props) thì tôi không đếm được. |
| E7 Console 0 lỗi, test không trượt | KHÔNG ĐẠT (không xác minh được) | Tôi không đọc được console. Báo cáo §3.1 tự thừa nhận có NRE `ObjectiveTracker.Build()` do script thử của executor gây ra. Con số 72/72 test chỉ có trong báo cáo. |
| E8 Ảnh | KHÔNG ĐẠT | Xem mục Ảnh. Ảnh Play không nhận ra được bàn tay, và đống đổ trông như lưới gạch nghiêng. |
| E9 Báo cáo trung thực | ĐẠT một phần | Báo cáo thừa nhận lệch kế hoạch, ván chỉ chắn nửa lối và đường cầu thang chưa đi nốt. Nhưng nó nói ảnh Play thấy "bàn tay xương thò ra", mà ảnh không cho thấy rõ điều đó. Nó cũng nói "0 lỗi" trong khi có NRE phát sinh từ lệnh thử. |

## Ảnh
- `r2_collapse_wide.png`: thấy đống đổ lấp kín bề ngang ngõ, xẻng trên sàn trắng ở góc dưới, một cánh cửa bên phải. Đống đổ trông như một tấm dốc nghiêng ghép từ ô gạch đều nhau, chưa giống đống đổ nát. Ván chắn ở trái là các thanh đen thô. Chưa thấy lơ lửng.
- `r2_hand_close.png`: bàn tay xương rất nhỏ (cỡ 0.12 m) ló dưới mép đống đổ ở chân. Có đúng vật, đúng vị trí. Khá khó thấy, có khe sáng quanh cổ tay.
- `r2_shovel.png`: xẻng cán cam nằm sát sàn, không lơ lửng, hậu cảnh là đống đổ. Đạt.
- `r2_boards.png`: tấm ván đứng chắn nửa lối, bên phải mở ra phía đống đổ, xẻng ở xa. Ván là các thanh đen xếp chồng, không giống ván gỗ. Không chắn hành lang chính.
- `r2_play_collapse.png`: tối, đèn pin chiếu vào đống đổ giống một lưới ô vuông đều. Có một vệt đen thẳng đứng. Không phân biệt được bàn tay, chỉ thấy một khối đen nhỏ ở chân đống đổ. Chưa đạt yêu cầu "bàn tay thò ra".

## Lỗi cần sửa
1. **E3/E7 – Chưa kiểm xong đường kiểm thử.** Báo cáo tự nhận chưa đi tới 2 cầu thang lên 2ndFloor. Cách sửa: dùng waypoint đúng (chân cầu thang lệch Z ≈ −82/−72) để chạy lại `BlackwoodAutoWalker` hết đường đến 2ndFloor, hoặc dùng `NavMesh.CalculatePath`. Ghi kết quả vào báo cáo.
2. **E7 – Console có NRE trong phiên.** Do `GameFlow.Set(Playing)` bỏ qua nút Start. Cần chạy lại `read_console` sau khi dừng Play. Chỉ chấp nhận khi 0 lỗi mới, hoặc ghi rõ lỗi đó là do script thử và xóa khỏi console.
3. **E8 – Ảnh Play không cho thấy bàn tay.** Cách sửa: chụp lại gần hơn (cách tay khoảng 1 m, nhìn xuống chân đống đổ, đèn pin chiếu vào tay) sao cho nhận ra bàn tay xương.
4. **E8 (thẩm mỹ) – Đống đổ trông như gạch ô vuông xếp nghiêng.** Đã được kế hoạch cho phép làm dự phòng, nhưng nên thêm vài mảnh `DirtMound` hoặc xoay lệch để bề mặt bớt đều. Không bắt buộc nếu người lập chấp nhận.
5. **Xác minh trên scene sống.** Cần đo lại: số `Light`, #15 static, #16/#17 không static, khe đáy (gap), và R1 không đổi vị trí.

## Ghi chú
- Không xác minh được: console, số lượng `Light`, flag static và collider trên scene sống, đo kích thước đống đổ so với bề rộng ngõ, và 72/72 test.
- Tôi chỉ xác nhận được hình học ngõ cụt và vị trí cánh cửa (`Door_V3 (2)`, z = −90.48) từ báo cáo và JSON. Trong ảnh rộng có một cánh cửa sát tường phải gần đống đổ, nên cần đo lại khoảng cách tới cửa.
- Ngõ cụt này dẫn vào `MachineRoom`. Báo cáo nói không có lối ra khác, tôi chưa kiểm được.
- Tôi không thấy file `R2_changes.txt` đánh dấu `Docs/Blackwood/Orchestration/R2_gemini_report.md` là file ngoài phạm vi. Nó nằm trong sản phẩm kế hoạch, nên không phải lỗi.

KẾT LUẬN: KHÔNG ĐẠT
