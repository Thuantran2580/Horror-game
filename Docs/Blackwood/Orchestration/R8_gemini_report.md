# R8 — Báo cáo thực hiện (Gemini 4 Hydrogen High)

## 1. Việc đã làm theo từng mục của kế hoạch

1. **Mở rộng `EndingId`, `EndingKeys` và bảng chữ `BW_TextTable.asset`:**
   - Trong `Assets/BlackwoodManor/Scripts/Narrative/EndingDirector.cs`, thêm `PlanBFreed = 3` và `PlanBDawnLost = 4` vào **cuối** enum `EndingId` (giữ nguyên `Release = 0`, `NewMaster = 1`, `Coward = 2`), mở rộng `EndingKeys` thêm `"end.b_free"` và `"end.b_lost"`.
   - Bổ sung 8 khóa song ngữ vi+en vào `Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset` (tổng 518 mục): `end.b_free.title`, `end.b_free.body`, `end.b_free.cut`, `end.b_lost.title`, `end.b_lost.body`, `end.b_lost.cut`, `end.stats_freed`, `ui.credits_b` (không có ký tự thiếu glyph).

2. **Nối `StoryEvents.CampaignEnded(won)` → `EndingDirector.Play`:**
   - Trong `EndingDirector.cs`, thêm `ResolvePlanBEnding(bool won)` (`won ? PlanBFreed : PlanBDawnLost`) và `IsPlanBEnding(EndingId id)`.
   - Đăng ký `StoryEvents.CampaignEnded += OnPlanBCampaignEnded` trong `Awake` (gỡ trong `OnDestroy`), chỉ chạy khi `GameFlow.VerticalSliceM0 && M0SliceController.Instance.Active`, dùng cờ `planBEndingHandled || Running` để đảm bảo chỉ gọi `Play(ResolvePlanBEnding(won))` đúng **1 lần**.
   - Với các kết thúc bản B (`IsPlanBEnding`), `EndingDirector.Run` không gọi `AchievementService.OnEnding` (vốn ánh xạ chỉ số >= 2 sang `"end_coward"`) và không đặt `StoryFlag.EndingSecret`; đồng thời ẩn thẻ chữ tạm `M0SliceController.HideTemporaryEndCard()` trước khi vào cắt cảnh. Cập nhật `M0SliceController.IsEndCardVisible` để giữ tương thích với `StartTwoDays()`.

3. **Hai cảnh ngắn trước màn chữ qua `CutsceneHook` (≤ 12 s):**
   - Trong `Assets/BlackwoodManor/Scripts/Sequences/EndingCutscenes.cs`, thêm nhánh `EndingId.PlanBFreed` và `EndingId.PlanBDawnLost` trong `Play(EndingId)` và giới hạn timeout `Guard` xuống `20f` giây cho bản B (vẫn giữ `90f` cho bản gốc) trong `EndingDirector.cs` để cảnh lỗi vẫn qua màn chữ.
   - **`PlanBFreed` (~8,7 s ≤ 12 s):** camera cố định tại sân trước dinh thự `(85.5, 13.6, -14.2)` nhìn về `(85.5, 18.2, 5.0)`, dùng `ClearSky()`, hai đốm sáng phát sáng kèm hạt (Ollie xanh lam + Toby vàng đất) xoắn nhẹ bay lên từ `y = 13,6` lên `y = 22,4` rồi tan dần khi đèn bình minh `BW_PlanB_DawnSun` và ánh sáng môi trường chuyển ấm dần, kèm phụ đề `end.b_free.cut` và nhạc hộp nhạc `mus_menu_musicbox_loop` + `sfx_chains_break`.
   - **`PlanBDawnLost` (~8,2 s ≤ 12 s):** camera tại hành lang tầng 2 `(81.6, 19.65, 25.35)` nhìn dọc hành lang về `(90.7, 19.35, 25.50)`, đặt model Bà Peake có sẵn qua `HousekeeperAI.PoseAt((90.70, 18.08, 25.50), -90f)` (không sửa logic AI), ánh sáng trời xám `BW_PlanB_LostDawn` qua cửa sổ bên trái + ánh viền lạnh phía sau bà, toàn bộ đèn hành lang bên trong nhấp nháy và tắt dần về 0 trong 5,6 s, phát tiếng khóc xa `sfx_radio_cry_loop` + nền trầm `mus_dread_drone_loop` và phụ đề `end.b_lost.cut`.
   - Gắn 3 clip âm thanh (`planBFreedClip`, `planBLostCryClip`, `planBLostDroneClip`) vào `EndingCutscenes` trong `Assets/BlackwoodManor/Editor/BlackwoodM0Builder.cs` (`WirePlanBEndingAudio`) và đồng bộ trực tiếp vào `BW_GameSystems` trong `Assets/BlackwoodManor/Scenes/BW_Main.unity` ở Edit Mode rồi lưu scene.

4. **Danh sách người làm dùng chung sau màn chữ & sửa lỗi về menu chính:**
   - Tách logic cuộn dọc thành `Assets/BlackwoodManor/Scripts/UI/CreditsRoll.cs` (`CreditsRoll.Run`), cho phép nhấn phím bất kỳ hoặc chuột trái sau `0,5 s` để bỏ qua.
   - `Assets/BlackwoodManor/Scripts/UI/MainMenuController.cs` (`RollCredits`) gọi lại `CreditsRoll.Run` thay cho đoạn cuộn trùng lặp.
   - `EndingDirector.Run` ẩn nhãn tiêu đề/nội dung/thống kê trước khi chạy `CreditsRoll.Run(null, ...)` với nội dung `ui.credits_b` + `ui.credits_more` trên nền đen đặc (`Color.black`), sau đó mới `SaveSystem.Delete()`, đặt `GameFlow.VerticalSliceM0 = false`, `GameFlow.PendingStart = StartMode.None` và gọi `LoadingScreen.Load()` về menu chính.
   - Sửa lỗi phát hiện qua ảnh lần chạy đầu: đổi tên canvas của `Assets/BlackwoodManor/Scripts/UI/LoadingScreen.cs` từ `"Canvas"` thành `"BW_LoadingCanvas"` để `MainMenuController.Start()` (`GameObject.Find("Canvas")`) không nhận nhầm canvas đang mờ dần của `LoadingScreen` và ẩn đúng thanh đồ khi về menu chính.

5. **Thống kê `Đã giải thoát X/2 em` & kiểm tra xóa đúng slot 2:**
   - `EndingDirector.StatsLine(EndingId)` đọc số em đã `IsFreed` từ `M0SliceController.Instance.Loop.children` và nối thêm dòng `end.stats_freed` (`Đã giải thoát {0}/{1} em`).
   - Kiểm chứng `SaveSystem.CurrentSlot == 2` trước khi kết thúc (save slot 2 đã tồn tại trên đĩa) và sau khi về menu chính `SaveSystem.SlotExists(2) == false` (chỉ xóa slot 2, không chạm slot 0/1).

6. **`BlackwoodM0Playtest.StartEnding(bool won)` trên slot 2:**
   - Thêm `StartEnding(bool won)` và hai menu `Blackwood/Test/Auto Playthrough - R8 Ending Freed (Slot 2)` / `R8 Ending Lost (Slot 2)` trong `Assets/BlackwoodManor/Editor/BlackwoodM0Playtest.cs`:
     - Đường thắng (`won = true`): tái dùng chuỗi giải thoát Ollie + Toby (qua ngày 2 lưu slot 2) ⇒ bắn `StoryEvents.CampaignEnded(true)` ⇒ cắt cảnh Siêu Thoát ⇒ màn chữ **SIÊU THOÁT** (`PLAYTEST ENDING FREED`) ⇒ credits bản B ⇒ về menu chính (`PLAYTEST BACK TO MENU`).
     - Đường thua (`won = false`): tái dùng luồng 2 ngày R7 tới `campaignLost` ở bình minh sau Đêm 2 ⇒ bắn `StoryEvents.CampaignEnded(false)` ⇒ cắt cảnh Bình minh không đến ⇒ màn chữ **BÌNH MINH KHÔNG ĐẾN** (`PLAYTEST ENDING LOST`) ⇒ credits bản B ⇒ về menu chính (`PLAYTEST BACK TO MENU`).

7. **Sao lưu và khôi phục PlayerPrefs:**
   - Trước khi vào Play Mode, chạy:
     `reg export "HKCU\Software\Unity\UnityEditor\DefaultCompany\Blackwood Manor" Temp\Blackwood\prefs_backup.reg /y` → `The operation completed successfully.`
   - Sau khi dừng Play Mode hoàn tất kiểm thử, chạy:
     `reg import Temp\Blackwood\prefs_backup.reg` → `The operation completed successfully.`

8. **EditMode tests & 2 log bắt buộc:**
   - Thêm 2 test mới trong `Assets/BlackwoodManor/Tests/Editor/StoryCampaignBTests.cs` (`EndingDirector_PreservesLegacyEnumValuesAndMapsPlanBEndings`, `TextTable_ContainsR8EndingAndCreditsKeysWithoutMissingGlyphs`), nâng tổng `Blackwood.Tests` từ 100 lên 102.
   - Cập nhật `Docs/Blackwood/CHANGELOG.md` (thêm mục R8) và `Docs/Blackwood/HUONG_DAN_CHOI.md` (bổ sung mô tả kết thúc/credits bản B và gỡ `màn kết thúc + credits (R8)` khỏi danh sách "Chưa có").

## 2. Ảnh — mô tả từng ảnh (`Temp/Blackwood/r8/`, 1920x1080)

- **`Temp/Blackwood/r8/r8_freed_scene.png`**: Cắt cảnh Siêu Thoát nhìn thẳng mặt tiền dinh thự (có 2 thanh letterbox đen trên dưới, không vướng hàng rào). Hai đốm sáng tròn rực kèm hạt sáng — vàng đất (Toby) bên trái và xanh lam (Ollie) bên phải — đang bay lên ngang tầng 2 giữa các cột hiên trong ánh bình minh ấm dần; phía dưới là phụ đề chữ trắng viền đen sắc nét `Hai đốm sáng bay lên và tan vào bình minh…`.
- **`Temp/Blackwood/r8/r8_freed_title.png`**: Màn kết thúc nền đen đặc, tiêu đề vàng serif lớn `SIÊU THOÁT` căn giữa phía trên, đoạn lời kể 3 dòng tiếng Việt đủ dấu ở giữa, phía dưới là 2 dòng thống kê `Thời gian chơi: 00:00:05 · Số lần chết: 5 · Tài liệu: 1` và `Đã giải thoát 2/2 em`, dưới cùng là dòng mờ `Nhấn phím bất kỳ`. Không có chữ tràn hay ký tự ô vuông.
- **`Temp/Blackwood/r8/r8_lost_scene.png`**: Cắt cảnh Bình minh không đến trong hành lang tầng 2 (có letterbox đen, không bị cột che). Các khung cửa sổ bên trái hắt ánh sáng trời xám mờ bên ngoài, đèn trong hành lang tối dần xuống, chính giữa cuối hành lang là bóng Bà Peake mặc váy đen dài quay về phía camera trên sàn có vết máu loang; phía dưới hiện phụ đề `Trời sáng xám… nhưng tiếng khóc vẫn còn trong dinh thự.`.
- **`Temp/Blackwood/r8/r8_lost_title.png`**: Màn kết thúc nền đen đặc, tiêu đề đỏ sẫm `BÌNH MINH KHÔNG ĐẾN`, đoạn lời kể 3 dòng tiếng Việt đủ dấu về bóng tối trong Nhà Hale và tiếng khóc còn vọng lại, thống kê phía dưới ghi rõ `Đã giải thoát 1/2 em` (chỉ có Ollie được giải thoát), dưới cùng có `Nhấn phím bất kỳ`.
- **`Temp/Blackwood/r8/r8_credits.png`**: Màn danh sách người làm cuộn dọc trên nền đen tuyệt đối (không còn chữ màn kết thúc lộ phía sau), đang hiển thị cụm `BLACKWOOD MANOR: THE SOUL-LOCK CURSE`, dòng `Phiên bản ngắn — 2 ngày, Ollie & Toby`, cùng các dòng tác giả/tài nguyên/phông chữ đủ dấu tiếng Việt; góc dưới phải có gợi ý nhỏ `Nhấn phím bất kỳ`.
- **`Temp/Blackwood/r8/r8_menu_after.png`**: Màn hình Menu chính sau khi rời kết thúc và về menu (`LỜI NGUYỀN KHÓA HỒN` / `BLACKWOOD MANOR` bên trái trên nền dinh thự đêm có bóng sau cửa sổ), thanh đồ hotbar không còn đè lên màn hình; hai nút `Tiếp tục` và `Tải trò chơi` chuyển sang màu xám (không khả dụng) vì file save slot 2 đã bị xóa sạch sau khi kết thúc.

## 3. Kiểm thử

- **EditMode `run_tests` (`Blackwood.Tests`)**: `Total: 102, Passed: 102, Failed: 0, Skipped: 0` (`resultState: Passed`, `2.71s`).
- **Console sau khi dừng Play Mode**: `0` lỗi (`read_console` types `error` trả về 0 mục).
- **Font SDF**: đã hoàn tác `Assets/BlackwoodManor/Fonts/BeVietnamPro-Regular SDF.asset` bị Unity tự ghi khi Play; giữ nguyên 3 file SDF (`BeVietnamPro-SemiBold SDF.asset`, `NotoSerif-Bold SDF.asset`, `NotoSerif-Regular SDF.asset`) vốn đã modified từ trước vòng R8.
- **Playtest tự động `StartEnding(true)` (slot 2, `Temp/Blackwood/r8_freed_playtest_report.txt`)**:
```text
=== R8 Ending Freed Playtest (slot 2) 07:06:02
[01] OK   Vào bản B (slot 2) từ Menu (5.1s)
[02] OK   Giải thoát Ollie & ngủ sang Sáng Ngày 2 (lưu slot 2) (0.5s)
[03] OK   Ngày 2 Toby: nhặt đồ & ngủ sang Đêm Ngày 2 (0.5s)
  [StoryEvents.CampaignEnded] count=1 won=True
[04] OK   Đêm 2: hoàn thành chuỗi Toby & trả Bản đồ phấn tại đồng hồ -> Siêu Thoát (3.2s)
  PLAYTEST ENDING FREED (màn chữ hiện)
[05] OK   Chờ màn chữ SIÊU THOÁT hiện & chụp r8_freed_title.png (7.7s)
[06] OK   Chờ flush r8_freed_title.png & nhấn tiếp tục sang Credits (0.5s)
[07] OK   Chờ Credits bản B cuộn giữa màn hình & chụp r8_credits.png (4.5s)
[08] OK   Chờ flush r8_credits.png & bỏ qua Credits về Menu chính (0.5s)
[09] OK   Chờ về Menu chính & kiểm tra xóa đúng save slot 2 (3.5s)
[10] OK   Chờ flush cuối sau khi về Menu chính (0.5s)
=== KẾT QUẢ (ending_freed): 10/10 OK, 0 Console errors
PLAYTEST ENDING FREED
PLAYTEST BACK TO MENU
```
- **Playtest tự động `StartEnding(false)` (slot 2, `Temp/Blackwood/r8_lost_playtest_report.txt`)**:
```text
=== R8 Ending Lost Playtest (slot 2) 07:07:13
[01] OK   Vào bản B (slot 2) từ Menu (5.3s)
[02] OK   Ngày 1 -> Đêm 1 giải thoát Ollie -> ngủ sang Ngày 2 (lưu slot 2) (0.5s)
  [StoryEvents.CampaignEnded] count=1 won=False
[03] OK   Ngủ sang Đêm 2 & đẩy qua bình minh (R7) -> Bình minh không đến (2.4s)
  PLAYTEST ENDING LOST (màn chữ hiện)
[04] OK   Chờ màn chữ BÌNH MINH KHÔNG ĐẾN hiện & chụp r8_lost_title.png (8.0s)
[05] OK   Chờ flush r8_lost_title.png & nhấn tiếp tục sang Credits (0.5s)
[06] OK   Chờ Credits bản B cuộn & bỏ qua về Menu chính (3.8s)
[07] OK   Chờ về Menu chính & kiểm tra xóa đúng save slot 2 (2.5s)
[08] OK   Chờ flush cuối sau khi về Menu chính (0.5s)
=== KẾT QUẢ (ending_lost): 8/8 OK, 0 Console errors
PLAYTEST ENDING LOST
PLAYTEST BACK TO MENU
```

## 4. Giới hạn / việc chưa làm

- Trong ảnh `r8_freed_title.png` và `r8_lost_title.png`, bộ đếm `Số lần chết: 5` hiển thị theo giá trị `kh_deaths_run` có sẵn trong `PlayerPrefs` tại thời điểm vào test vì `StartEnding` vào bằng `StartMode.M0Slice` (nút `Trò chơi mới` thật của người chơi vẫn đặt lại `kh_deaths_run = 0` trong `MainMenuController.NewGame`); PlayerPrefs gốc của Editor đã được khôi phục lại bằng `reg import`.
- Phần `BlackwoodM0Playtest.StartEnding` dùng `EndingDirector.RequestContinue()` và `CreditsRoll.RequestSkip()` để qua màn chữ và credits thay cho thao tác nhấn phím vật lý từ người dùng.
- Các clip âm thanh cắt cảnh (`mus_menu_musicbox_loop`, `sfx_radio_cry_loop`, `mus_dread_drone_loop`) đã được gắn và kiểm chứng không có lỗi phát trong Play Mode, nhưng chưa có thẩm định nghe trực tiếp bằng tai người.
- Ba file font SDF (`BeVietnamPro-SemiBold SDF.asset`, `NotoSerif-Bold SDF.asset`, `NotoSerif-Regular SDF.asset`) đã ở trạng thái modified từ trước vòng R8 nên được giữ nguyên theo đúng quy tắc.

## 5. Kết quả cổng

```text
GATE R8: PASS  (29/29 mục đạt, 07:09:55)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/R8_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Narrative/EndingDirector.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset
  [PASS] có thay đổi: Assets/BlackwoodManor/Editor/BlackwoodM0Playtest.cs
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/R8_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] ảnh Temp/Blackwood/r8/*.png ≥ 6
  [PASS] ảnh chụp mới trong vòng: r8_freed_scene.png
  [PASS] ảnh chụp mới trong vòng: r8_freed_title.png
  [PASS] ảnh chụp mới trong vòng: r8_lost_scene.png
  [PASS] ảnh chụp mới trong vòng: r8_lost_title.png
  [PASS] ảnh chụp mới trong vòng: r8_credits.png
  [PASS] ảnh chụp mới trong vòng: r8_menu_after.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/R8_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: PLAYTEST ENDING FREED
  [PASS] báo cáo có mục/chữ: PLAYTEST ENDING LOST
  [PASS] báo cáo có mục/chữ: PLAYTEST BACK TO MENU
  [PASS] báo cáo có mục/chữ: reg export
  [PASS] báo cáo có mục/chữ: PlanBFreed
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: slot 2
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```
