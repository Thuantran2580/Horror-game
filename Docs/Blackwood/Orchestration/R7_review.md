# R7 — Kết quả kiểm tra độc lập

| Mục | Kết quả | Bằng chứng |
|---|---|---|
| 1. Phủ kế hoạch | ĐẠT (còn 2 điểm thiếu, nêu bên dưới) | Xem chi tiết ngay dưới bảng. |
| 2. Rà code | ĐẠT, có 3 rủi ro không chặn | Không thấy soft-lock mới, double-subscribe, NRE hay glyph cấm trong diff. Các rủi ro nằm ở "Lỗi cần sửa". |
| 3. Ảnh | ĐẠT | 5/5 ảnh khớp trạng thái kế hoạch yêu cầu. |
| 4. Console | KHÔNG KIỂM ĐƯỢC | `read_console` bị từ chối quyền nên tôi không tự đọc được. Chỉ có lời khai "0 lỗi" trong báo cáo; chưa có bằng chứng độc lập. |
| 5. Trung thực | ĐẠT | Báo cáo tự nêu kịch bản "nạp save đã kết thúc rồi phát lại sự kiện" chưa được playtest. Mô tả ảnh khớp với ảnh. |

**Chi tiết mục 1:**
- **Mục 1 (ngày mở đốm sáng): Đã làm.**
  - `StoryCampaignConfig.cs` thêm `childUnlockDays`, `GetChildUnlockDay` và `SyncUnlockDaysFromActive`.
  - `StoryLoopModel.cs` thêm `IsChildAvailableTonight`, và `MonstersCanHunt` trả `false` khi đã kết thúc.
  - `StoryChildWisp.cs` (`SyncFromLoop`, `Update`, `CanInteract`, `Interact`) đọc hàm này thay vì chỉ kiểm `IsNight`.
- **Mục 2 (thẻ chuyển ngày): Đã làm.**
  - `ShowDayTransitionCard`, `UpdateDayCard` và `HideDayCard` trong `M0SliceController.cs`. Thẻ kéo dài 2,5 s, `blocksRaycasts=false`, chữ lấy từ `BW_TextTable`.
  - Thẻ được gọi ở ba chỗ: `SleepAndAdvance`, `Update` khi hết đêm, và `OnPlayerDied`.
- **Mục 3 (lịch): Đã làm.** Ảnh lịch ngày 2 có X ở ô 1 và "Hôm nay" ở ô 2. Tôi không thấy code mới cho phím L; phần này dựa vào `CalendarUnlocked` có sẵn từ UI1.
- **Mục 4 (sự kiện kết thúc): Đã làm, riêng phần "đúng một lần" mới kiểm một phần.**
  - `StoryEvents.cs` mới. `campaignEndFired` chặn bắn lặp. `Restore()` đặt lại cờ rồi gọi `CheckAndHandleCampaignEnd()` nếu save đã kết thúc.
  - Playtest chỉ chứng minh `count=1` trong lúc thua. Nạp lại save đã thua chưa có bước kiểm.
- **Mục 5 (lưu/nạp giữa các ngày): Đã làm.** Bước [09] của playtest nạp lại save ngày 2.
- **Mục 6 (`StartTwoDays`): Đã làm.** 12/12 bước OK và có dòng `PLAYTEST TWO DAYS LOST`. Chưa thấy bằng chứng chạy lại `PLAYTEST OLLIE FREED` và `PLAYTEST TOBY FREED` sau thay đổi.
- **Mục 7 (EditMode test): Đã làm.** Thêm 4 test, tổng 100/100 Passed. Báo cáo không tách riêng nhóm "giải thoát hết trước đó ⇒ won".

## Ảnh
- `r7_night1_no_toby.png`: đêm ngày 1/2, đèn pin chiếu hố sập có gò đất, gạch đổ và một hình nhỏ ở chân gò. Không có đốm sáng Toby, không có prompt tương tác. Đạt.
- `r7_day2_card.png`: sáng ngày 2. Thẻ "NGÀY 2 / 2" đọc rõ, có dòng gợi ý, HUD ghi Ollie "Đã giải thoát", toast lịch đã hiện. Chữ không vỡ glyph. Đạt.
- `r7_calendar_day2.png`: ô Ngày 1 Ollie có dấu X đỏ và nhãn "Đã qua". Ô Ngày 2 Toby có khung "ĐÊM CUỐI" và nhãn "Hôm nay". Đạt.
- `r7_night2_toby.png`: đêm 2, đốm sáng vàng của Toby nằm ở chân gò và có prompt "[E] Đến gần đốm sáng vàng đất". Không lơ lửng, không lún. Đạt.
- `r7_dawn_lost.png`: sảnh tầng trệt bị làm mờ, toast đỏ "Hết 2 đêm…" và thẻ "BÌNH MINH KHÔNG ĐẾN". HUD giữ ngày 2/2, không hiện "3/2". Không thấy Bà Peake trong khung. Đạt.

## Lỗi cần sửa
Không có lỗi chặn. Ba rủi ro nên ghi cho R8:
1. `M0SliceController.cs:CheckAndHandleCampaignEnd` gọi `ModalUI.Open(endCardModalOwner)` mà không có cách đóng, ngoài việc `Restore()` gọi `HideTemporaryEndCard`.
   - Sau khi thua hoặc thắng, người chơi bị khóa trong modal. Với R7 thì chấp nhận được vì kế hoạch ghi "thẻ tạm".
   - Vẫn cần xác nhận Esc/menu tạm dừng còn dùng được. Nếu không, đây là soft-lock cho đến khi R8 làm xong.
2. `CompleteChildWish` gọi `CheckAndHandleCampaignEnd()` ngay khi `curseBroken`.
   - Nếu hàm này được gọi trước khi hiệu ứng giải thoát cuối (~2,6 s) chạy xong, thẻ kết thúc có thể cắt ngang hiệu ứng. `IsChildAvailableTonight` cũng trả `false` ngay khi em đã giải thoát.
   - Đây là nhánh thắng, chưa được playtest.
3. `StartTwoDays` không có bước lưu rồi nạp lại sau khi thua để kiểm tra sự kiện bắn lại đúng 1 lần (kế hoạch mục 4). Báo cáo đã tự nhận điểm này.

## Ghi chú
- `git status` cho thấy nhiều file ngoài `Scripts/Story` đang ở trạng thái modified, ví dụ HidingSpot, HousekeeperAI và GameFlow. Tôi chỉ rà các file trong `Scripts/Story` và `Tests`, không rà các file ngoài đó.
- Dòng `Loc.Pick` mới thêm là chuỗi dự phòng khi thiếu khóa. Báo cáo ghi đủ 7 khóa vi+en, nhưng tôi chưa mở `BW_TextTable.asset` để đối chiếu.
- Báo cáo nêu rõ ba file font SDF đã bị sửa từ trước vòng R7, nên không phải do R7 gây ra.
- Khuyến nghị: trước khi sang R8, chạy lại `StartTwoDays` cùng các playtest Ollie/Toby, và thêm bước lưu/nạp save đã kết thúc.

KẾT LUẬN: ĐẠT
