# M1 — Kết quả kiểm tra độc lập

Mình đã đọc plan, báo cáo, kết quả gate, diff code và mở cả 8 ảnh. Không đọc được console Unity vì tool `read_console` bị từ chối quyền. Vì vậy Mục 4 chỉ dựa vào báo cáo của executor. Mình cũng chưa xem được `MobileControls.cs` và `LESSONS.md`, vì lệnh `Get-ChildItem` và `Select-String` bị từ chối. Mục 2 do đó chỉ phủ phần diff đã đọc.

| Mục | Kết quả | Bằng chứng |
|---|---|---|
| 1. Phủ kế hoạch | ĐẠT (có điều kiện) | Xem chi tiết bên dưới. Mục 1, 2, 3, 4, 6 xong. Mục 5 làm một phần. Cái còn thiếu đều được báo cáo nêu rõ. |
| 2. Review code | ĐẠT (có điều kiện) | Đã đọc diff 6 file chính, không thấy lỗi nặng. Chỉ có các nhận xét ở "Ghi chú". |
| 3. Ảnh | ĐẠT | 8/8 ảnh đọc được. Không có vật thể nổi hay lún. |
| 4. Console | CHƯA XÁC MINH | Không đọc được console. Báo cáo ghi "0 lỗi" và EditMode 130/130 Passed. |
| 5. Trung thực | ĐẠT | Báo cáo tự nêu các giới hạn thực tế. Có một điểm lệch nhỏ, xem "Ghi chú". |

**Chi tiết mục 1**
- **Mục 1 (SDK/NDK/JDK):** xong. Báo cáo ghi Unity 6000.3.21f1, NDK r27c, OpenJDK 17.
- **Mục 2 (điều khiển cảm ứng):**
  - Xong. Có `Scripts/Mobile/`, `MobileControls.Pressed/Held/Move/TakeLook`.
  - Việc đọc đầu vào cảm ứng nằm ở `PlayerController.cs` (HandleMovement, HandleCameraLook), `HotbarInventory.cs` (HandleSlotInput, HandlePrimaryActionInput) và `NotebookUI.cs`.
  - Trong ảnh có đủ nút Tương tác, Đèn/Dùng, Đổi đồ, Chạy, Nín thở, Thay pin, Sổ tay, Dừng, Sơ đồ.
  - Chưa thấy nút Lịch trong ảnh. Báo cáo nói Lịch có.
- **Mục 3 (đồ họa mobile):**
  - Xong. Android tự chọn mức Mobile hiện có, render scale 0,7.
  - Đã tắt vài hậu kỳ nặng.
  - Báo cáo ghi 55,82 FPS bằng Device Simulator trên RTX 3050 Ti. Con số này không đại diện cho máy tầm trung.
- **Mục 4 (UI co giãn):** xong. Có xử lý safe area và chữ tối thiểu 18 px. Báo cáo ghi đã kiểm ở 1920×1080 và 2400×1080.
- **Mục 5 (sảnh co-op):** làm một phần.
  - Ô IP, kết nối Docker qua LAN và log máy chủ "approved" đều có.
  - Chưa kiểm bàn phím ảo Android gốc.
  - Chưa chạy ván hai thiết bị.
- **Mục 6 (build APK):** xong. `BuildAndroid()` có trong `BlackwoodBuildTools.cs`. APK 941.835.136 byte (khoảng 898 MiB) và đã verify chữ ký. Bản APK này có trước đợt sửa theo bản chấm.
  - Không có điện thoại thật để chạy `adb install`.

**Phần "Kiểm tra" của plan**
- Hai tiêu chí còn lại đều có trong báo cáo: dòng `ANDROID BUILD OK` và `PLAYTEST OLLIE FREED` (12/12 bước).

## Ảnh
- `m1_touch_hud.png` — Phòng ngủ ban ngày, cần tròn vàng ở dưới trái, cụm nút bên phải kèm nút "Sơ đồ". Không đè lên bảng Mục tiêu, bảng Ngày và thanh đồ.
- `m1_mobile_quality.png` — Chập tối, đèn pin chiếu lên giường, HUD cảm ứng vẫn đọc được. Không thấy dấu hiệu rõ về mức chất lượng Mobile; ảnh không chứng minh việc này.
- `m1_lobby_android.png` — Bảng "CHƠI CÙNG BẠN" với ô IP 192.168.1.9 và dòng "Đã kết nối!". Không có bàn phím ảo trong ảnh. Ảnh này 1920×1080, chụp trước đợt sửa.
- `m1_pc_unchanged.png` — Cùng góc phòng, không có cần hay nút cảm ứng. Ảnh 1920×1080, chụp trước đợt sửa. Chụp ở Editor đang để target Android, chưa phải target Windows.
- `m1_notebook_touch.png` — Sổ tay nền giấy, 5 tab, nút "Đóng" ở góc trên phải, không đè lên tab. Chữ đọc rõ.
- `m1_mindmap_touch.png` — Bảng ghim, chỉ thẻ "Bức ảnh cuối của Julian" lộ ra, các thẻ còn lại là "?". Đường nối bám đúng thẻ, nút "Đóng" ở góc dưới phải. Tiêu đề "SƠ ĐỒ TRINH THÁM" đè lên chữ mờ của bảng Mục tiêu nhưng chỉ là nền mờ.
- `m1_safe_touch.png` — Két 4 ô số, nút + và − to, hàng cuối có "Đóng" và "Xác nhận". Đủ lớn để chạm, không bị cắt.
- `m1_altar_touch.png` — Hộp chọn trang cho bệ Isabella Blackwood, có một mục Vademecum và nút "Đóng" bên dưới. Chữ đọc rõ.

## Lỗi cần sửa
Không có lỗi chặn. Ba điểm sau nên xem lại ở vòng sau:
- `Scripts/Puzzles/SafeKeypad.cs` (dòng `status = UIKit.Label(... touch ? "" : ...)`): trên cảm ứng, dòng trạng thái bị để trống và `offsetMax` đặt là −572. Khi nhập sai mã sẽ không có phản hồi bằng chữ ngoài hiệu ứng rung. Nên thử trên màn hình thấp.
- `Scripts/Inventory/HotbarInventory.cs` (`HandlePrimaryActionInput`): khi `MobileControls.Enabled`, hàm `return` sớm và bỏ hết nhánh chuột trái. Nếu máy có chuột nhưng cảm ứng đang bật, người chơi sẽ không dùng được vật đang cầm bằng chuột. Chỉ ảnh hưởng thiết bị lai, không ảnh hưởng PC thường.
- `Scripts/Core/ModalUI.cs` (`CloseAll`): hàm gọi `open.Clear()` hai lần và `SetPlayerControl(true)` ngay cả khi game đang ở Menu hay đang trốn. Phần kiểm `!GameFlow.IsPlaying || PlayerState.IsHiding` bên trong đã chặn trường hợp này, nên không phải lỗi. Nhưng nên kiểm thủ công đường bị bắt rồi hồi sinh ở giường.

## Ghi chú
- Gate 23/23 đạt, đã bỏ qua theo yêu cầu.
- Diff có nhiều file ngoài phạm vi M1 (`GateLoopSequence.cs` +187 dòng, `JumpscareFX.cs` +69 dòng, `BlackwoodVegetationTidy.cs` +128 dòng, `Reports.meta` bị xoá, ...). Phần lớn là từ vòng trước chưa commit, nên mình không quy cho M1.
- Báo cáo ghi "sáu ảnh 2658×960". Thực tế `m1_lobby_android.png` và `m1_pc_unchanged.png` là 1920×1080, chụp lúc 10:21–10:22 trước đợt sửa. Đây là lệch nhỏ, không làm đổi kết luận.
- Bốn ảnh plan yêu cầu đều có. Có thêm bốn ảnh phụ.
- Ba font SDF vẫn đang bị Unity ghi đè và không còn bản gốc trước thử nghiệm để khôi phục. Báo cáo có nêu.
- Chưa có số đo trên điện thoại thật, chưa kiểm cảm ứng đa điểm hay bàn phím Android gốc. Báo cáo nói rõ điều này.
- Chưa chứng minh được "0 lỗi console" bằng bằng chứng độc lập.

KẾT LUẬN: ĐẠT
