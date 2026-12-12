# R7 — Báo cáo thực hiện (Gemini 4 Neon Medium)

## 1. Việc đã làm theo từng mục của kế hoạch

1. **Cấu hình ngày mở đốm sáng & hàm thuần `IsChildAvailableTonight`:**
   - Thêm lớp `ChildUnlockDayEntry`, danh sách `childUnlockDays`, `GetChildUnlockDay(string childKey)` và `SyncUnlockDaysFromActive()` trong `Assets/BlackwoodManor/Scripts/Story/StoryCampaignConfig.cs`.
   - Ghi giá trị `childUnlockDays` (`ollie = 1`, `toby = 2`) vào `Assets/BlackwoodManor/Data/Configs/BW_StoryCampaign_B.asset`.
   - Thêm `GetChildUnlockDay(string childKey)` và hàm thuần `IsChildAvailableTonight(string childKey)` vào `Assets/BlackwoodManor/Scripts/Story/StoryLoopModel.cs` (yêu cầu ban đêm, chưa `campaignLost`/`curseBroken`, em đang bật chưa giải thoát và `currentDay >= GetChildUnlockDay(key)`). Cập nhật `MonstersCanHunt` trả `false` khi `campaignLost || curseBroken`.
   - Cập nhật `Assets/BlackwoodManor/Scripts/Story/StoryChildWisp.cs` (`SyncFromLoop`, `Update`, `CanInteract`, `Interact`) đọc `ctrl.Loop.IsChildAvailableTonight(childKey)` thay vì chỉ kiểm `IsNight`.

2. **Thẻ chuyển ngày toàn màn (`NGÀY 2 / 2`):**
   - Trong `Assets/BlackwoodManor/Scripts/Story/M0SliceController.cs`, thêm `ShowDayTransitionCard(int day, int totalDays)` / `UpdateDayCard()` / `HideDayCard()`: phủ toàn màn trên `UIKit.TopLayer`, thẻ giữa màn hình dùng `UIKit.Card` + `UIKit.Divider` + chữ từ `BW_TextTable` (`story.daycard.title`, `story.daycard.hint`, đủ vi+en, không có glyph thiếu).
   - Mờ dần vào/giữ/tắt trong đúng 2,5 giây; `CanvasGroup.blocksRaycasts = false`, `interactable = false` nên không chặn input người chơi. Tự kích hoạt khi chuyển sang sáng ngày mới qua giường ngủ (`SleepAndAdvance`), qua hết đêm (`Update` khi `dawnReached`), hoặc khi chết đẩy qua bình minh (`OnPlayerDied`).

3. **Cuốn lịch theo ngày (UI1 + R7):**
   - Kiểm chứng trên Ngày 2 (`CalendarUnlocked == true`, `CalendarBoxesMarked == 1`): ô Ngày 1 (Ollie) có dấu `X` bút sáp đỏ và nhãn `Đã qua`; ô Ngày 2 (Toby) có khung cảnh báo `ĐÊM CUỐI` và nhãn `Hôm nay`; phím `L` mở lịch từ Ngày 2 (và ngừng mở khi chiến dịch đã kết thúc).

4. **Sự kiện kết thúc chiến dịch `StoryEvents.CampaignEnded(bool won)` + dừng gameplay + toast/thẻ chữ tạm:**
   - Tạo mới `Assets/BlackwoodManor/Scripts/Story/StoryEvents.cs` với sự kiện tĩnh `CampaignEnded(bool won)` và `RaiseCampaignEnded(bool won)`.
   - Trong `M0SliceController.cs`, thêm `IsCampaignEnded`, `CheckAndHandleCampaignEnd()`, `ShowTemporaryEndCard(bool won)`:
     - Khi `campaignLost` (bình minh sau đêm 2 chưa giải thoát đủ) hoặc `curseBroken` (giải thoát đủ): đặt cờ `campaignEndFired = true`, đóng modal/thẻ ngày, gọi `HousekeeperAI.Instance.SetSuspended(true)` + đưa Bà Peake về `peakeDaySafePos`, khóa điều khiển/tương tác qua `ModalUI.Open`, hiện toast + thẻ chữ tạm (`story.endcard.*`, `story.toast.campaign_won`/`story.toast.campaign_lost`), rồi phát `StoryEvents.CampaignEnded(won)` đúng **1 lần**.
     - Khóa `CanInteract()`/`Interact()` theo `!ctrl.IsCampaignEnded` trên toàn bộ tương tác cốt truyện (`M0SleepBedInteractable`, `M0CalendarInteractable`, `M0WaterTankInteractable`, `M0ClueInteractable`, `StoryClueInteractable`, `StoryWishTargetInteractable`, `StoryChildWisp`) và khóa hiển thị số ngày HUD (`Mathf.Clamp(currentDay, 1, TotalDays)`) để không hiện `NGÀY 3/2`.
     - Trong `Restore(SaveData)`: đặt lại `campaignEndFired = false`, rồi nếu save nạp lên đã kết thúc (`IsCampaignEnded`), gọi `CheckAndHandleCampaignEnd()` để phát `CampaignEnded` lại 1 lần cho màn kết thúc R8.
   - Bổ sung 7 khóa chữ song ngữ vi+en vào `Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset`: `story.daycard.title`, `story.daycard.hint`, `story.toast.campaign_won`, `story.endcard.lost_title`, `story.endcard.lost_body`, `story.endcard.won_title`, `story.endcard.won_body`.

5. **Lưu/nạp giữa các ngày:**
   - Xác minh nạp lại save Ngày 2 trên **slot 2** giữ nguyên: `currentDay = 2`, `!IsNight`, `IsChildFreed("ollie") = true`, `HasCounter("ollie") = true`, `HasCollected("m0_clue_OllieSuitcaseSoil") = true`, `counterUsesRemaining = 3`, `CalendarUnlocked = true`, và không phát `CampaignEnded` sớm.

6. **`BlackwoodM0Playtest.StartTwoDays()` (slot 2):**
   - Thêm `StartTwoDays()` + menu `Blackwood/Test/Auto Playthrough - R7 Two Days Lost (Slot 2)` trong `Assets/BlackwoodManor/Editor/BlackwoodM0Playtest.cs`: vào bản B trên slot 2 từ Menu → Ngày 1 nhặt đồ Ollie → Đêm 1 kiểm tra hầm sập không có đốm sáng Toby → giải thoát Ollie theo đường R5b → ngủ sang Sáng Ngày 2 kiểm tra thẻ `NGÀY 2 / 2` và tự tắt ≤ 3 s → mở Cuốn lịch Ngày 2 → nạp lại save Ngày 2 trên slot 2 kiểm tra trạng thái → ngủ sang Đêm 2 kiểm tra đốm sáng Toby hiện → đẩy thời gian qua bình minh bằng `StoryLoopState.Tick` ⇒ `campaignLost = true`, `StoryEvents.CampaignEnded` bắn đúng 1 lần với `won = false`, in `PLAYTEST TWO DAYS LOST`. Giữ nguyên `PLAYTEST OLLIE FREED` và `PLAYTEST TOBY FREED`.

7. **EditMode tests & 2 tài liệu nhật ký:**
   - Thêm 4 test mới trong `Assets/BlackwoodManor/Tests/Editor/StoryCampaignBTests.cs` (tổng `Blackwood.Tests` từ 96 lên 100): ngày mở đốm sáng + giữ em chưa giải thoát qua đêm sau, round-trip JSON Ngày 2 + thua lúc bình minh sau Đêm 2, sự kiện `StoryEvents.CampaignEnded`, kiểm tra khóa chữ R7 vi+en không glyph cấm.
   - Cập nhật `Docs/Blackwood/CHANGELOG.md` (mục R7) và `Docs/Blackwood/HUONG_DAN_CHOI.md` (gỡ mục R7 khỏi danh sách "Chưa có").

## 2. Ảnh — mô tả từng ảnh (`Temp/Blackwood/r7/`, 1920x1080)

- **`Temp/Blackwood/r7/r7_night1_no_toby.png`**: Đêm Ngày 1 (`NGÀY 1/2 · Chập tối 21:00-00:00`, lượt chung `3/3`), đứng tại đoạn hầm sập chiếu đèn pin vào gò đất nâu, 2 mảng gạch đổ và bàn tay xương nhỏ ở chân gò; **không có đốm sáng vàng đất của Toby** và không có prompt tương tác.
- **`Temp/Blackwood/r7/r7_day2_card.png`**: Sáng Ngày 2 ngay sau khi ngủ (HUD góc trên phải: `NGÀY 2/2 · Sáng`, Ollie 5 chấm vàng `Đã giải thoát`, `[L] Xem cuốn lịch`; toast `Sáng Ngày 2 – Cuốn lịch 2 ô đã hiện trên bàn Nhà Hale!`). Chính giữa màn hình là thẻ chuyển ngày `UIKit.Card` nền tối viền mảnh có vạch vàng bên trái, tiêu đề vàng serif `NGÀY 2 / 2` và dòng gợi ý `Nhấn [L] xem cuốn lịch · Tìm manh mối và chuẩn bị trước khi đêm xuống.`.
- **`Temp/Blackwood/r7/r7_calendar_day2.png`**: Cửa sổ giấy sáp `CUỐN LỊCH BÚT SÁP (NHÀ HALE)` (HUD phía sau đã ẩn). Ô trái `NGÀY 1 / Ollie` có vạch xanh lam, dấu **X** bút sáp đỏ lớn ở giữa và chữ đỏ `Đã qua`; ô phải `NGÀY 2 / Toby` có vạch vàng, khung cảnh báo `ĐÊM CUỐI — Đêm cuối: giải thoát mọi em trước bình minh.` và chữ đậm `Hôm nay`; nút `Đóng` căn giữa phía dưới.
- **`Temp/Blackwood/r7/r7_night2_toby.png`**: Đêm Ngày 2 (`NGÀY 2/2 · Chập tối 21:00-00:00`, Ollie `Đã giải thoát`) tại cùng góc nhìn đoạn hầm sập: **đốm sáng vàng đất của Toby** phát sáng rõ sát mặt đất ở chân gò đất (chiếu sáng vàng lên tường và gạch sàn, thấy xẻng gỗ ở dưới), cùng prompt `[E] Đến gần đốm sáng vàng đất`.
- **`Temp/Blackwood/r7/r7_dawn_lost.png`**: Bình minh sau Đêm 2 ở sảnh tầng trệt (nền mờ DoF, không có Bà Peake đuổi). Trên cùng có toast viền đỏ `Hết 2 đêm – Lời nguyền chưa được hóa giải!`, HUD góc trên phải giữ `NGÀY 2/2 · Sáng` (Ollie `Đã giải thoát`, Toby 1 chấm), giữa màn hình là thẻ chữ tạm viền đỏ `BÌNH MINH KHÔNG ĐẾN` với nội dung `Hết 2 đêm – vẫn còn linh hồn mắc kẹt trong dinh thự Blackwood.`.

## 3. Kiểm thử

- **EditMode `run_tests` (`Blackwood.Tests`)**: `Total: 100, Passed: 100, Failed: 0, Skipped: 0` (`resultState: Passed`, 4.91s).
- **Console sau khi dừng Play Mode**: `0` lỗi (`read_console` types `error` trả về 0 mục).
- **PlayerPrefs & Font SDF**: đã sao lưu PlayerPrefs trước khi vào Play (`Temp/Blackwood/prefs_backup.reg`) và `reg import` khôi phục sau khi xong; hoàn tác `Assets/BlackwoodManor/Fonts/BeVietnamPro-Regular SDF.asset` do Unity tự ghi khi Play (giữ nguyên 3 font SDF đã có trạng thái modified từ trước khi bắt đầu vòng R7).
- **Playtest tự động `StartTwoDays()` (slot 2, `Temp/Blackwood/r7_playtest_report.txt`)**:
```text
=== R7 Two Days Lost Playtest (slot 2) 01:54:23
[01] OK   Vào bản B (slot 2) từ Menu (8.4s)
[02] OK   Ngày 1: nhặt đủ đồ ban ngày của Ollie theo đường R5b (0.4s)
[03] OK   Ngủ giường Nhà Hale sang Đêm Ngày 1 (0.4s)
[04] OK   Đêm 1 Hầm sập: kiểm tra KHÔNG có đốm sáng Toby & chụp r7_night1_no_toby.png (0.6s)
[05] OK   Đêm 1 Bếp: giải thoát Ollie theo đường R5b (0.5s)
[06] OK   Ngủ giường Nhà Hale sang Sáng Ngày 2: hiện thẻ NGÀY 2 / 2 & chụp r7_day2_card.png (0.7s)
[07] OK   Chờ thẻ chuyển ngày mờ hẳn (<= 3s) & mở Cuốn lịch chụp r7_calendar_day2.png (2.2s)
[08] OK   Chụp ảnh Cuốn lịch Ngày 2 (r7_calendar_day2.png) & đóng lịch (0.5s)
[09] OK   Đóng lịch & nạp lại save Ngày 2 (slot 2) kiểm tra giữ trạng thái (2.4s)
[10] OK   Ngủ sang Đêm Ngày 2 & chụp đốm sáng Toby (r7_night2_toby.png) (0.7s)
  [StoryEvents.CampaignEnded] count=1 won=False
[11] OK   Đêm 2 không giải thoát Toby -> đẩy tới bình minh sau Đêm 2 -> campaignLost & chụp r7_dawn_lost.png (0.7s)
[12] OK   Chờ flush ảnh cuối r7_dawn_lost.png (0.5s)
=== KẾT QUẢ (twodays): 12/12 OK, 0 Console errors
PLAYTEST TWO DAYS LOST
```

## 4. Giới hạn / việc chưa làm

- Ở R7 chỉ hiển thị toast + thẻ chữ tạm khi kết thúc chiến dịch (`campaignLost` / `curseBroken`); màn kết thúc đầy đủ, thống kê và nút về menu/chơi lại sẽ nối vào `StoryEvents.CampaignEnded(bool won)` ở vòng R8 theo đúng kế hoạch.
- Kịch bản nạp lại một file save đã kết thúc (`campaignLost == true` hoặc `curseBroken == true`) đã được cài đặt trong `M0SliceController.Restore()` (reset `campaignEndFired` rồi gọi lại `CheckAndHandleCampaignEnd()`), nhưng `StartTwoDays()` chỉ kiểm tra trường hợp bắn đúng 1 lần trong phiên thua (chưa thêm bước lưu-nạp lại sau khi thua vào cuối `StartTwoDays()`).
- Ba file font SDF (`BeVietnamPro-SemiBold SDF.asset`, `NotoSerif-Bold SDF.asset`, `NotoSerif-Regular SDF.asset`) đã ở trạng thái modified từ trước vòng R7 nên được giữ nguyên theo đúng quy tắc.

## 5. Kết quả cổng

```text
GATE R7: PASS  (26/26 mục đạt, 01:57:39)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/R7_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Story/StoryEvents.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Editor/BlackwoodM0Playtest.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Data/Configs/BW_StoryCampaign_B.asset
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/R7_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] ảnh Temp/Blackwood/r7/*.png ≥ 5
  [PASS] ảnh chụp mới trong vòng: r7_day2_card.png
  [PASS] ảnh chụp mới trong vòng: r7_calendar_day2.png
  [PASS] ảnh chụp mới trong vòng: r7_night1_no_toby.png
  [PASS] ảnh chụp mới trong vòng: r7_night2_toby.png
  [PASS] ảnh chụp mới trong vòng: r7_dawn_lost.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/R7_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: PLAYTEST TWO DAYS LOST
  [PASS] báo cáo có mục/chữ: campaignLost
  [PASS] báo cáo có mục/chữ: CampaignEnded
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: slot 2
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```
