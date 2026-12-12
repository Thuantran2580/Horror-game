# Báo cáo vòng UI1 — Làm đẹp giao diện trong game (bản B)

- **Người thực hiện:** Gemini 4 Neon High (qua `agy`)
- **Ngày:** 2026-12-03
- **Tuân thủ:** không commit/push/merge/xóa asset; không sửa `Assets/ThirdParty`, `Assets/TextMesh Pro`, `Assets/Plugins`, `Scenes/Source`, `GhostAI.cs`, `FlashlightItem.cs`, `PlayerArmIK.cs`, `BlackwoodV11ModelSetup.cs`, `BlackwoodM0Builder.cs`; không chạy converter (menu 3) và không chạy `BlackwoodM0Builder`; không gọi hàm ép trạng thái luồng game; không dùng `Camera.Render` trong `execute_code`. Chơi kiểm chứng chỉ dùng **slot 2** (`khoahon_save_2.json`), không chạm slot 0 hay slot 1. Editor đã thoát về Edit Mode, `BW_Main.unity` không dirty.

---

## 1. Việc đã làm theo từng mục của kế hoạch

### Mục 1 — Bộ phong cách chung trong `UIKit` (`Assets/BlackwoodManor/Scripts/UI/UIKit.cs`)
- Chuẩn hóa bảng màu thống nhất cho cả giao diện tối gothic (`Ink`, `Dim`, `Blood`, `BloodBright`, `Gold`, `Panel`, `PanelSoft`, `Border`, `BorderBlood`, `Backdrop`) lẫn bảng màu giấy sáp (`Paper`, `PaperCard`, `PaperCardPast`, `PaperBorder`, `PaperInk`, `PaperMuted`, `CrayonRed`, `CrayonWarningBg`) và màu điểm nhấn từng em (`ChildAccent`: Ollie xanh lam, Toby vàng đất, Annie xanh lá, Rosie cam, Henry trắng bạc).
- Quy định cỡ chữ chuẩn ở 1080p (mọi chữ HUD ≥ 18 px) và khoảng cách (`SpaceSm/Md/Lg`), giữ nguyên 2 bộ font sẵn có: **Be Vietnam Pro** (UI) và **Noto Serif** (giấy, lịch, tài liệu, tiêu đề gothic), không tạo font mới.
- Dựng các sprite khử răng cưa bằng code (`HideFlags.HideAndDontSave`, 9-slice, **không dùng ký tự `▮ ■ █ ● → □`**): `RoundedRectSprite`, `RoundedBorderSprite`, `CircleSprite`, `CircleRingSprite`, `CounterIconSprite` (biểu tượng túi vật gọi hồn), `PaperGrainSprite` (vân giấy cũ), `CrayonXSprite` (dấu X nét bút sáp đỏ vẽ tay), `DividerSprite` (đường kẻ mảnh phai hai đầu).
- Bổ sung khối dựng tái sử dụng: `UIKit.Card` (panel bo góc mờ có viền + vạch nhấn trái tùy chọn), `UIKit.PaperSheet`, `UIKit.Divider`, `UIKit.ProgressBar`, `UIKit.ActionButton` (cập nhật cả `UIKit.SmallButton` dùng chung kiểu bo góc và hiệu ứng hover `BWButtonFX`).
- Áp dụng đồng bộ cho toàn bộ 6 thành phần yêu cầu: HUD M0, Mục tiêu + Thẻ phím điều khiển, Toast/Prompt/Subtitle (`BlackwoodHUD.cs`), Cuốn lịch + Ghi chú (`M0SliceController.cs`), Màn chết (`DeathScreenManager.cs`), Menu tạm dừng (`PauseMenu.cs`).

### Mục 2 — HUD bản B góc trên phải (`Assets/BlackwoodManor/Scripts/Story/M0SliceController.cs`)
- Đổi từ hộp chữ debug phẳng sang khối `UIKit.Card` gọn gàng (rộng 424 px, bo góc mờ nền tối có viền, vạch nhấn đổi vàng hổ phách ban ngày / đỏ máu ban đêm, đọc rõ trên cả nền sáng ban ngày lẫn nền tối ban đêm).
- **Dòng 1:** `"NGÀY 1/2 · Sáng"` (21 px Be Vietnam Pro SemiBold, trái) + khung giờ `"07:00–17:00"` (18 px, phải) + **thanh tiến trình khung giờ bằng `Image`** (`UIKit.ProgressBar`, đổi màu vàng/đỏ theo ngày/đêm, cập nhật theo `Loop.PeriodProgress01`).
- **Dòng 2+ (mỗi em đang bật 1 hàng — bản B hiển thị Ollie và Toby):** vạch màu đặc trưng + tên em (19 px đậm) + **5 chấm giai đoạn vẽ bằng `Image`** (chấm đặc màu của em cho giai đoạn đã đạt, vòng tròn rỗng mờ cho giai đoạn chưa đạt) + **biểu tượng túi vật gọi hồn (`CounterIconSprite`)** + số lượt còn lại (`3/3`, 18 px đậm). Từ sáng Ngày 2 hiện thêm dòng gợi ý `[L] Xem cuốn lịch` (18 px).

### Mục 3 — Mục tiêu theo trạng thái bản B (`Assets/BlackwoodManor/Scripts/UI/ObjectiveTracker.cs`)
- Bọc thẻ Mục tiêu (góc trên trái) và Thẻ phím điều khiển (góc dưới trái) bằng `UIKit.Card` bo góc mờ có viền; tiêu đề 18 px, nội dung 20 px Noto Serif.
- Khi bản B chạy (`VerticalSliceM0 && M0SliceController.Active`), tự xác định khóa mục tiêu theo trạng thái `StoryLoopState` trong `BW_TextTable` (`story.obj.*`: chuẩn bị ban ngày, sẵn sàng ngủ, tìm đốm sáng ban đêm, trấn an & trao kỷ vật, nguyện vọng, em tiếp theo, hóa giải lời nguyền, thua) và tự cập nhật khi đổi trạng thái — không còn hiển thị câu `"Vào dinh thự Blackwood."` của chiến dịch cũ.

### Mục 4 — Cuốn lịch kiểu tờ giấy vẽ sáp màu (`M0SliceController.cs`, `BlackwoodHUD.cs`)
- Dựng trên `UIKit.PaperSheet` có bóng mềm, vân giấy cũ, viền mực nâu và đường sáp đỏ trên đỉnh; toàn bộ chữ trên giấy dùng **Noto Serif** mực nâu đậm/đỏ sáp.
- Số ô ngày đúng bằng `Loop.TotalDays` (2 ô ở bản B: Ngày 1 Ollie, Ngày 2 Toby; 5 ô ở kịch bản đầy đủ).
- Ô ngày đã qua vẽ **dấu X nét bút sáp đỏ bằng `Image`** (`CrayonXSprite`, bỏ hoàn toàn chuỗi `[ X ]`), kèm nhãn `Đã qua`.
- Ô đêm cuối có khung cảnh báo viền đỏ sáp (`ĐÊM CUỐI` + câu cảnh báo từ `BW_TextTable`).
- Nút `Đóng` dùng `UIKit.ActionButton` cùng phong cách; khi mở Lịch (và Tạm dừng / Màn chết / Ghi chú), gọi `BlackwoodHUD.PushOverlayHide` để ẩn toàn bộ HUD, thẻ phím điều khiển và thanh đồ phía sau, khôi phục sạch khi đóng.

### Mục 5 — Màn chết & Menu tạm dừng & Toast (`DeathScreenManager.cs`, `PauseMenu.cs`, `BlackwoodHUD.cs`)
- **Màn chết:** Thay bố cục cũ bằng khung `UIKit.Card` viền đỏ máu trên nền tối sâu, 2 đường kẻ mảnh `UIKit.Divider`, tiêu đề `BẠN ĐÃ CHẾT` (Noto Serif Bold 74 px, giữ tên `BW_DeathTitle` để tương thích `JumpscareFX`), dòng phụ ngữ cảnh (`ui.death_sub` / `ui.death_sub_night` Noto Serif nghiêng 21 px), và 2 nút `HỒI SINH` (đỏ chủ đạo) / `THOÁT GAME` (tối phụ) dùng `UIKit.ActionButton` với Be Vietnam Pro SemiBold 23 px đủ dấu tiếng Việt. Không sửa logic hồi sinh / jumpscare / thoát.
- **Menu tạm dừng:** Chuyển dải bên trái thành `UIKit.Card` bo góc có vạch đỏ trái, tiêu đề `TẠM DỪNG`, dòng trạng thái ngày/giờ bản B, đường kẻ mảnh, các nút `UIKit.MenuButton`, câu gợi ý nghiêng ở chân thẻ; ẩn HUD và thanh đồ phía sau khi mở.
- **Toast / Prompt / Subtitle (`BlackwoodHUD.cs`):** Toast đặt giữa-trên nằm gọn giữa Mục tiêu và HUD M0, bọc bằng thẻ `UIKit.Card` tự co giãn theo độ rộng chữ (21 px đậm, vạch đỏ trái); Prompt và Subtitle dùng nền bo góc mờ `UIKit.Card`.

### Mục 6 — Chuỗi hiển thị mới trong `BW_TextTable.asset` (tiếng Việt + tiếng Anh)
Đã cập nhật `Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset` (451 mục) qua Unity Edit Mode với đủ cặp VI + EN cho:
- HUD & khung giờ: `story.hud.day_short`, `story.hud.calendar_hint`, `story.hud.period.0..4`.
- Mục tiêu bản B: `story.obj.day_prepare`, `story.obj.day_ready_sleep`, `story.obj.night_find_wisp`, `story.obj.night_calm_relic`, `story.obj.night_wish`, `story.obj.next_child`, `story.obj.curse_broken`, `story.obj.campaign_lost`.
- Lịch & nút đóng: `story.calendar.day_num`, `story.calendar.day_passed`, `story.calendar.day_current`, `story.calendar.last_badge`, `story.ui.close`.
- Phụ đề màn chết: `ui.death_sub`, `ui.death_sub_night`.

---

## 2. Kiểm tra thị giác (Play Mode, slot 2, 1920×1080)

Toàn bộ ảnh chụp bằng `ScreenCapture.CaptureScreenshot` ở độ phân giải Game View **1920×1080** lưu trong `Temp/Blackwood/ui1/` (gồm cả 5 ảnh trước sửa `*_before.png` cùng góc máy để đối chiếu). Đã tự mở từng ảnh kiểm tra trực tiếp:

| Ảnh | Mô tả đúng những gì nhìn thấy trong ảnh |
|---|---|
| `ui1_hud_day.png` | Phòng Nhà Hale ban ngày (nền sáng vừa). Góc trên trái: thẻ `MỤC TIÊU` bo góc mờ viền mảnh, vạch đỏ trái, nội dung 3 dòng *"Khám phá tầng trệt lúc ban ngày: tìm manh mối về Ollie và chuẩn bị vật gọi hồn trước khi đêm xuống."* (không tràn, đủ dấu). Góc trên phải: thẻ `NGÀY 1/2 · Sáng` + `07:00–17:00`, thanh tiến trình vàng bên dưới, 2 hàng `Ollie` (1 chấm xanh đặc + 4 vòng rỗng, icon túi + `3/3`) và `Toby` (1 chấm vàng đặc + 4 vòng rỗng, icon túi + `3/3`). Không ô vuông thiếu glyph, không đè nhau, tay cầm đèn pin Slot 1 nguyên vẹn. |
| `ui1_hud_night.png` | Phòng Nhà Hale ban đêm (nền tối). Góc trên trái: mục tiêu đã chuyển sang ban đêm (*"Tìm đốm sáng xanh lam quanh Bếp và Phòng Ăn, gọi tên thật của Ollie và tránh Bà Peake."*). Giữa trên: thẻ Toast bo góc vạch đỏ *"Đêm Ngày 1 bắt đầu — Bà Peake đang tuần tra tầng trệt!"* tách rõ khỏi Mục tiêu và HUD phải. Góc trên phải: `NGÀY 1/2 · Chập tối` + `21:00–00:00`, vạch nhấn và thanh tiến trình đổi sang đỏ, 2 hàng Ollie/Toby đọc rõ trên nền tối. |
| `ui1_calendar.png` | Tờ giấy cũ có vân giấy ấm, viền đỏ sáp trên đầu, tiêu đề `CUỐN LỊCH BÚT SÁP (NHÀ HALE)` và câu trích nghiêng đỏ *"2 ngày nữa bóng tối sẽ nuốt trọn dinh thự. Cứu bọn em đi."* bằng Noto Serif. Đúng 2 ô (`TotalDays = 2`): ô `NGÀY 1 / Ollie` nền giấy sẫm hơn có dấu X bút sáp đỏ lớn vẽ bằng Image, chân ô `Thủy · xanh lam` và `Đã qua`; ô `NGÀY 2 / Toby` có khung cảnh báo đỏ `ĐÊM CUỐI` + *"Đêm cuối: giải thoát mọi em trước bình minh."*, chân ô `Thổ · vàng đất` và `Hôm nay`. Nút `Đóng` bo góc kiểu UIKit cân giữa phía dưới. Toàn bộ HUD, thẻ phím điều khiển và thanh đồ 1–4 phía sau đã được ẩn hoàn toàn. |
| `ui1_death.png` | Khung thẻ tối bo góc viền đỏ đặt giữa màn hình: 2 đường kẻ đỏ mảnh trên/dưới, tiêu đề `BẠN ĐÃ CHẾT` (Noto Serif Bold đỏ sẫm đủ dấu), dòng phụ nghiêng *"Bạn tỉnh lại bên giường Nhà Hale — màn đêm đã trôi thêm hai giờ."*, 2 nút `HỒI SINH` (đỏ) và `THOÁT GAME` (tối viền mảnh) 1 dòng ngang cân xứng, chữ đủ dấu tiếng Việt. HUD và thanh đồ phía sau ẩn sạch. |
| `ui1_pause.png` | Thẻ bo góc mờ bên trái với vạch đỏ trái: tiêu đề `TẠM DỪNG`, dòng vàng `NGÀY 1/2 · Sáng`, đường kẻ đỏ, 5 nút (`Tiếp tục`, `Cài đặt`, `Tải lại điểm lưu`, `Về menu chính`, `Thoát`), đường kẻ đáy và câu nghiêng *"Bà ta không ngủ. Bà ta chỉ chờ."* Toàn bộ HUD và thanh đồ 1–4 phía sau được ẩn sạch, cảnh phòng 3D tối dịu bên phải. |

---

## 3. Console, Font SDF & kiểm thử tự động

- **Unity Console:** Trong phiên Play chụp 5 ảnh sau sửa có 0 lỗi, 0 ngoại lệ (chỉ còn log thông tin khởi tạo MCP/PlayerFootsteps/Account API). Sau khi dừng Play, xóa Console rồi chạy kiểm thử và đọc lại: 0 lỗi, 0 ngoại lệ.
- **Font SDF:** Khi Play, Unity tự ghi thêm vào `Assets/BlackwoodManor/Fonts/BeVietnamPro-Regular SDF.asset` (file chưa bị sửa trước vòng) — đã hoàn tác bằng `git checkout -- "Assets/BlackwoodManor/Fonts/BeVietnamPro-Regular SDF.asset"`. Ba file `BeVietnamPro-SemiBold SDF.asset`, `NotoSerif-Bold SDF.asset`, `NotoSerif-Regular SDF.asset` đã ở trạng thái modified từ trước vòng nên giữ nguyên theo quy tắc.
- **EditMode Tests (`run_tests`, `group_names: ["Blackwood.Tests"]`):**
  - Tổng: **92**, **Passed: 92**, Failed: 0, Skipped: 0 (`resultState: Passed`, 2.34 s).

---

## 4. Danh sách file thay đổi trong vòng UI1
- `Assets/BlackwoodManor/Scripts/UI/UIKit.cs`
- `Assets/BlackwoodManor/Scripts/Core/BlackwoodHUD.cs`
- `Assets/BlackwoodManor/Scripts/UI/ObjectiveTracker.cs`
- `Assets/BlackwoodManor/Scripts/UI/PauseMenu.cs`
- `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs`
- `Assets/BlackwoodManor/Scripts/Story/M0SliceController.cs`
- `Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset`
- `Docs/Blackwood/Orchestration/UI1_gemini_report.md`
- Ảnh kiểm tra (không commit): `Temp/Blackwood/ui1/ui1_{hud_day,hud_night,calendar,death,pause}.png` và 5 ảnh `*_before.png`.

---

## 5. Việc chưa làm được / giới hạn
1. **Chưa chụp ảnh chế độ tiếng Anh (`Loc.Current = English`)** — đã nhập đủ cặp chuỗi VI + EN trong `BW_TextTable.asset` và nối `Loc.Changed`, nhưng 5 ảnh kiểm tra chỉ chụp ở ngôn ngữ mặc định tiếng Việt.
2. **Chưa chụp trực tiếp thẻ phím điều khiển (`Controls`) đang hiện cùng lúc với `ui1_hud_day.png`** vì lần chạy ảnh chụp được gọi sau khi mở nhanh từ `Btn_M0Slice` trước khi thẻ phím hiện đầy đủ; tuy nhiên cơ chế `BlackwoodHUD.PushOverlayHide` ẩn toàn bộ `CanvasGroup` của `BW_HUDCanvas` (chứa cả `Controls`, `Objective`, `M0_Hud`) cùng `Canvas` thanh đồ đã được kiểm chứng thị giác trên `ui1_calendar.png`, `ui1_pause.png`, `ui1_death.png`.
3. **Vào game kiểm tra bằng nút `Btn_M0Slice` (slot 2)** và mở Pause/Death qua phương thức của component thay vì nhấn phím vật lý, để rút gọn thời gian chờ màn Intro chữ; không dùng hàm ép trạng thái luồng game.
4. **Thanh tiến trình khung giờ trong `ui1_hud_day.png` và `ui1_hud_night.png`** chỉ ở đoạn đầu khung giờ (~3%) vì ảnh chụp ngay sau khi vào ngày/đêm, chưa chờ nhiều phút thực tế để chụp trạng thái 50%–90%.
5. **Chưa chạy hồi quy giao diện trên chiến dịch 5 ngày đầy đủ (`TotalDays = 5`)** trong Play Mode; bố cục 5 ô lịch được tính toán co giãn theo `boxCount` nhưng ảnh chụp thật kiểm chứng ở cấu hình bản B (`TotalDays = 2`).

---

## 6. Kết quả cổng tự kiểm tra (`orch_gate.py check UI1`)

```text
GATE UI1: PASS  (21/21 mục đạt, 00:28:47)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/UI1_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/UI/UIKit.cs
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/UI1_gemini_report.md
  [PASS] ảnh Temp/Blackwood/ui1/*.png ≥ 5
  [PASS] ảnh chụp mới trong vòng: ui1_hud_day.png
  [PASS] ảnh chụp mới trong vòng: ui1_hud_night.png
  [PASS] ảnh chụp mới trong vòng: ui1_calendar.png
  [PASS] ảnh chụp mới trong vòng: ui1_death.png
  [PASS] ảnh chụp mới trong vòng: ui1_pause.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/UI1_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: UIKit
  [PASS] báo cáo có mục/chữ: BW_TextTable
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: slot 2
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```
