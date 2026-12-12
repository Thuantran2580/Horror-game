# R8 — Kết quả kiểm tra độc lập

| Mục | Kết quả | Bằng chứng |
|---|---|---|
| 1. Phủ kế hoạch | ĐẠT (có 1 điểm chưa chứng minh bằng ảnh) | Mục 1–8 đều có trong diff, chi tiết bên dưới. |
| 2. Rà soát code | ĐẠT (có ghi chú nhỏ) | Không thấy soft-lock hay đăng ký sự kiện trùng. Có vài điểm cần lưu ý, xem "Ghi chú". |
| 3. Ảnh | ĐẠT (có 1 điểm yếu) | Cả 6 ảnh đã mở. Chữ tiếng Việt đủ dấu, không tràn, không ô vuông. Ảnh cảnh Siêu Thoát chưa chứng minh được ánh sáng ấm dần. |
| 4. Console | KHÔNG KIỂM ĐƯỢC | Gọi `read_console` bị từ chối quyền. Chỉ có lời tự khai trong báo cáo: 0 lỗi. |
| 5. Trung thực | ĐẠT (có 1 chỗ nói hơi quá) | Báo cáo mô tả ảnh Siêu Thoát là "ánh bình minh ấm dần" nhưng ảnh trông tối và lạnh. |

**Chi tiết mục 1**
- **Mục 1 (enum, khóa chữ):** `EndingDirector.cs` có `PlanBFreed = 3`, `PlanBDawnLost = 4` ở cuối enum. `EndingKeys` đã mở rộng. 8 khóa vi+en nằm trong `BW_TextTable` (ảnh tiêu đề đọc được từ bảng chữ).
- **Mục 2 (nối sự kiện):** `Awake` đăng ký `CampaignEnded`, `OnDestroy` gỡ. Có cờ `planBEndingHandled || Running` nên chỉ chạy 1 lần. Chỉ chạy khi `VerticalSliceM0` và `M0SliceController.Active`.
- **Mục 3 (cảnh ngắn):** `EndingCutscenes.cs` có `PlanBFreed` (khoảng 8,7 s) và `PlanBDawnLost`. Có `Guard` 20 s cho bản B, 90 s cho bản gốc.
- **Mục 4 (credits):** `CreditsRoll.cs` mới, dùng chung cho menu và màn kết. Bấm phím hoặc chuột để bỏ qua sau 0,5 s.
- **Mục 5 (thống kê):** `StatsLine` có dòng `end.stats_freed`. Playtest báo slot 2 bị xóa sau khi về menu.
- **Mục 6 (playtest):** Báo cáo có `StartEnding(bool)` và hai lượt chạy 10/10 và 8/8.
- **Mục 7 (PlayerPrefs):** Báo cáo có `reg export` và `reg import`.
- **Mục 8 (test):** Có 2 test mới, tổng 102 test. Tôi không chạy lại, chỉ đọc code test.

## Ảnh
- `r8_freed_scene.png`: Mặt tiền dinh thự có letterbox. Hai đốm sáng vàng (trái) và xanh lam (phải) bay giữa các cột, kèm phụ đề đủ dấu. Cảnh vẫn tối và lạnh, chưa thấy ánh bình minh ấm. Hạt sáng là ô vuông, trông hơi thô.
- `r8_freed_title.png`: Nền đen, "SIÊU THOÁT" màu vàng, lời kể 3 dòng, thống kê "Đã giải thoát 2/2 em". Sạch, không tràn. Thống kê ghi chơi 00:00:05 và chết 5 lần, là số của lượt test chứ không phải số thật.
- `r8_lost_scene.png`: Hành lang tầng 2 xám, có letterbox, bà Peake mặc váy đen đứng cuối hành lang, vết máu dưới chân. Không thấy vật lơ lửng hay lún. Một khung hình đơn nên không chứng minh được việc đèn tắt dần.
- `r8_lost_title.png`: "BÌNH MINH KHÔNG ĐẾN" màu đỏ, lời kể đủ dấu, "Đã giải thoát 1/2 em". Đúng trạng thái.
- `r8_credits.png`: Nền đen, credits đang cuộn, có dòng "Phiên bản ngắn — 2 ngày, Ollie & Toby", gợi ý "Nhấn phím bất kỳ" ở góc dưới phải. Chữ đủ dấu.
- `r8_menu_after.png`: Menu chính. "Tiếp tục" và "Tải trò chơi" bị mờ vì save đã xóa, "Trò chơi mới" bật. Thanh đồ không còn đè lên menu.

## Lỗi cần sửa
Không có lỗi chặn.

## Ghi chú
- **Ánh sáng ấm dần chưa có bằng chứng:** `EndingCutscenes.cs` (`PlanBFreed`) có nội suy màu từ lạnh sang ấm, nhưng ảnh chỉ chụp một lúc đầu cảnh nên không thấy kết quả. Nên chụp thêm một khung ở cuối cảnh.
- **Thống kê test không thật:** số lần chết (5) và thời gian chơi (5 s) trong ảnh là số còn lại của `PlayerPrefs`, báo cáo mục 4 đã nói về số lần chết. Bản chơi thật đặt lại số lần chết khi bấm "Trò chơi mới".
- **Chuỗi gắn cứng:** Trong `EndingDirector.cs` (`StatsLine`), `CreditsRoll.cs` và `EndingCutscenes.cs` có chuỗi tiếng Việt gắn cứng qua `Loc.Pick`. Chúng chỉ là phương án dự phòng khi thiếu khóa, và các khóa đều đã có trong bảng. Mức độ: nhẹ.
- **Không có ký tự thiếu glyph:** Test mới kiểm tra các ký tự `▮ ■ █ ● → □` và ảnh không có ô vuông.
- **Không đổi tên bản B:** Báo cáo ghi người làm là "Gemini 4 Hydrogen High", kế hoạch ghi "Medium". Chênh lệch này không ảnh hưởng kết quả.
- **Thay đổi ngoài R8:** `MainMenuController.cs` có nhiều thay đổi chưa commit không thuộc R8 (đường camera menu, nút M0Slice ẩn, cờ `VerticalSliceM0`, tắt camera thừa). Việc đổi tên canvas trong `LoadingScreen.cs` là hợp lý để sửa lỗi menu.
- **Chưa có tai nghe thật:** Báo cáo tự nhận chưa nghe thử âm thanh cảnh kết, và tôi không đánh giá được phần này.

KẾT LUẬN: ĐẠT
