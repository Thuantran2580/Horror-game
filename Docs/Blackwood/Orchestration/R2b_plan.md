# R2b — Sửa theo kết quả kiểm tra R2

Người lập: Claude Opus 5.5 · Người làm: Gemini 4 Neon High · Ngày: 2026-12-02
Đầu vào: `R2_review.md` (KHÔNG ĐẠT: E3, E7, E8). Giữ nguyên phần R2 đã đạt (E1, E2, E5, kích thước tay/xẻng); chỉ sửa các mục dưới đây.

## Việc phải sửa
1. **Vị trí đống đổ chặn lối vào `MachineRoom`.** Đống đổ #15 phủ hết bề ngang hành lang (z −97.2…−91.2) trong khi cửa `Door_V3 (2)` vào `MachineRoom` ở z −90.48 — tức đây không phải ngõ cụt mà là đường duy nhất vào một phòng. Làm như sau:
   - Kiểm tra (bằng `execute_code` chỉ đọc) trong `MachineRoom` và phía sau cửa có gì: `Pickup`, `HidingSpot`, waypoint của bà Peake (`HousekeeperAI`/waypoint), vật có script gameplay, cầu thang `MachineRoom_stairs` dẫn đi đâu, cửa này có được script nào tham chiếu không.
   - Nếu **không có gì** gameplay và cầu thang không nối tới vùng chơi khác: được giữ vị trí, nhưng khóa cửa `Door_V3 (2)` bằng cách hợp lệ sẵn có của `DoorInteractable` (nếu có cờ khóa) hoặc ghi rõ "phòng bị bịt bởi hầm sập" — không xóa cửa, không sửa `DoorInteractable.cs`.
   - Nếu **có** bất cứ thứ gì ở trên: dời cả nhóm `Tunnel` sang một ngõ cụt thật (đầu cụt không có cửa phía sau trong 3 m), vẫn ngoài đường kiểm thử.
   - Ghi kết quả kiểm tra và quyết định vào báo cáo.
2. **Đống đổ trông như tấm gạch ô vuông xếp nghiêng.** Làm cho giống hầm sập: trộn ≥ 3 loại mảnh (`BW_V11_DK_DirtMound` là chủ đạo, gạch vỡ, phiến đá), xoay lệch ngẫu nhiên có seed cố định (yaw/pitch/roll ±25°), chồng lớp không đều, vài mảnh gạch nhỏ văng ra sàn trước đống đổ trong bán kính 1.5 m. Vẫn cao ≥ 1.2 m, chắn hết bề ngang ngõ, có `BoxCollider` + `NavMeshObstacle` carve ở gốc #15. Bàn tay #16 vẫn thò ra rõ ở chân đống (tỉ lệ lún ≤ 60%), xẻng #17 vẫn cách tay 0.5–1.5 m.
3. **Ván chắn #18 trông như thanh đen.** Kiểm tra vật liệu: nếu thiếu texture/sai shader trong URP thì dùng một vật liệu gỗ có sẵn trong `Assets/BlackwoodManor/Materials/` (hoặc tạo material variant mới trong đó, không sửa material của ThirdParty). Ván phải đọc được là gỗ dưới đèn pin.
4. **Đi bộ kiểm thử hết đường của CLAUDE.md**, gồm cả 2 cầu thang lên `2ndFloor` (chân cầu thang lệch z ≈ −82 / −72 theo R2 báo cáo). Dùng `BlackwoodAutoWalker.Begin` với waypoint đúng; nếu walker không leo được thì dùng thêm `NavMesh.CalculatePath` và ghi rõ đoạn nào kiểm bằng cách nào. Ghi kết quả từng chặng.
5. **Console:** không dùng `GameFlow.Set(...)` để bỏ qua menu (đã gây NRE ở `ObjectiveTracker`). Vào Play rồi bắt đầu game bằng đường hợp lệ (nút Start / `BlackwoodPlaytest` theo CLAUDE.md) hoặc chụp ảnh Play theo cách R1 đã làm. Sau khi dừng Play: xóa console (`read_console` action `clear`), chạy lại menu `0d` + `Report()`, đọc console → 0 lỗi mới.
6. **Ảnh:** chụp lại `r2_collapse_wide.png`, `r2_hand_close.png`, `r2_boards.png`, và ảnh Play `r2_play_collapse.png` ở **cách bàn tay ~1 m, nhìn xuống chân đống đổ, đèn pin chiếu vào tay** sao cho nhận ra bàn tay xương. Tự mở soi từng ảnh.
7. **Báo cáo:** thêm mục "R2b" ở đầu `R2_gemini_report.md` (thay đổi, kết quả kiểm `MachineRoom`, số đo mới, kết quả đi bộ từng chặng, console). Không ghi "0 lỗi" nếu trong phiên có lỗi do script thử — ghi rõ nguồn và đã xử lý.

## Ràng buộc
Như `R2_plan.md`. Không đổi 15 đối tượng R1/R1b. Không thêm đèn. Không commit.

## Tiêu chí nghiệm thu R2b (Sonnet chấm)
- F1 Quyết định về `MachineRoom` có bằng chứng; nếu giữ vị trí thì phòng không có nội dung gameplay; nếu dời thì ngõ mới là ngõ cụt thật.
- F2 Đống đổ trộn ≥ 3 loại mảnh, bề mặt không đều, có mảnh văng; điều kiện kích thước/collider/tay/xẻng của R2 vẫn đạt.
- F3 Ván đọc được là gỗ.
- F4 Đường kiểm thử thông hết tới `2ndFloor`, có bằng chứng từng chặng.
- F5 Console 0 lỗi mới sau khi dừng Play; test EditMode không có ca trượt mới.
- F6 Ảnh mới đạt, ảnh Play thấy rõ bàn tay. Reviewer mở hết ảnh `r2_*.png`.
- F7 E1–E9 của R2 đều đạt; báo cáo trung thực.
