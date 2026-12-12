# Báo cáo vòng R5b — Vòng Ollie trọn vẹn tới giải thoát + nhập model B1

- **Người thực hiện:** Gemini 4 Neon (High)
- **Ngày:** 2026-12-03
- **Tuân thủ:** Không commit, push, merge hay xóa asset; không chạm `Assets/ThirdParty`, `Assets/TextMesh Pro`, `Assets/Plugins`, `Scenes/Source`, `BW_StorySpec_v11.asset`, `GhostAI.cs`, Flashlight/Slot 1 hay `BlackwoodV11ModelSetup.cs`. Không chạy converter (menu 3) và không chạy toàn bộ `BlackwoodM0Builder` — chỉ cập nhật hẹp riêng `M0_WoodenBoat` trên `BW_Main.unity` khi Editor đang ở Edit Mode rồi lưu sạch. Chỉ dùng **slot 2** (`khoahon_save_2.json`), không chọn/ghi slot 0 hoặc slot 1, không ép trạng thái luồng game để đi tắt.

---

## 1. Việc đã làm theo từng mục của kế hoạch (`R5b_plan.md`)

### Mục 1 — Nhập model B1 & thay con thuyền gỗ ở đáy bể
- **`Assets/BlackwoodManor/Editor/BlackwoodPropTextures.cs`**: thêm dòng `Spec` cho vật liệu mới `M_BW_Terracotta` (`new Spec("stone", 0.18f, 0.07f, 0.03f, 0.45f, 0.45f, 0.8f)`).
- Chạy menu **`Blackwood/Build/2b. Import Blender Models`** ở Edit Mode: nhập 51 model Blender và tạo chất liệu PBR cho 41 vật liệu (Console báo `Imported Blender models: 51` / `Prop textures: 41 vật liệu`).
  - Xác nhận cả 3 model B1 nạp thành công trong `Assets/BlackwoodManor/Prefabs/Models/Props/`:
    - `BW_WoodenBoat.fbx`: kích thước mesh `0.1114 × 0.2401 × 0.3100 m` (chiều dài **0.3100 m**, đạt ngưỡng 0.28–0.34 m; đáy `min.y = 0.0000`), đủ 5 vật liệu PBR (`M_WoodDark`, `M_BW_SignGreen`, `M_BW_SignWhite`, `M_BW_Oak`, `M_ClothBeige`).
    - `BW_ClayMarble.fbx`: `0.0197 × 0.0188 × 0.0183 m`, dùng `M_BW_Terracotta` (`Universal Render Pipeline/Lit`, `_BaseMap = T_Prop_BW_Terracotta_A`).
    - `BW_ChalkMap.fbx`: `0.2600 × 0.0110 × 0.1900 m`, đủ 3 vật liệu PBR.
- **`Assets/BlackwoodManor/Editor/BlackwoodM0Builder.cs`**: cập nhật `BuildWoodenBoat` dùng `BW_WoodenBoat.fbx` căn đáy sát mặt trên `Cistern_Base` (chừa 2 mm tránh trùng mặt), thêm công cụ hẹp `UpgradeWoodenBoatInActiveScene` thay riêng `M0_WoodenBoat` trong `BW_Main.unity` đang mở mà không dựng lại toàn bộ M0.
- **Đo đạc trực tiếp trong `BW_Main.unity` sau khi áp và lưu:**
  - `Cistern_Base` mặt trên: `worldY = 11.0800 m`.
  - `M0_WoodenBoat` (`BW_WoodenBoat`): `boatMinY = 11.0820 m` ⇒ **cách đáy bể 0.20 cm** (đạt ≤ 2 cm, không lún, không lơ lửng); kích thước mesh dài **0.3100 m** (world AABB xoay 25°: `0.2320 × 0.2401 × 0.3281 m`, đều trong khoảng 0.28–0.34 m).
  - Tham chiếu `M0WaterTankInteractable.boatVisual` đã nối sang `M0_WoodenBoat` mới; scene lưu sạch (`isDirty = False`).

### Mục 2 & 3 — Chuỗi Ollie trọn vẹn 1 ngày + 1 đêm theo cấu hình B, hiệu ứng giải thoát, HUD & TextTable
- **`Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset`**: bổ sung 6 khóa song ngữ Việt/Anh:
  - `story.hud.child_freed` (`Đã giải thoát` / `Freed`)
  - `story.toast.ollie_named`, `story.toast.ollie_calmed`, `story.toast.ollie_relic`
  - `story.toast.ollie_freed` (`Ollie đã được giải thoát!` / `Ollie has been freed!`)
  - `story.sub.ollie_freed` (`Tớ nghe thấy biển rồi.` / `I can hear the sea now.`)
- **`Assets/BlackwoodManor/Scripts/Story/M0OllieWisp.cs`**:
  - Giữ nguyên luật đốm sáng tắt khi Bà Peake lại gần `< 7.5 m` (`|dy| < 2.2 m`).
  - Dùng `TryCallChildName("ollie")` ở giai đoạn `LacLoi` → `NhanRa`; rắc đất gọi `TryUseCounterOnChild("ollie", Time.time, requireOwnedCounter: true)` (trừ 1/3 lượt, bình tĩnh 30 s theo cấu hình B, phóng to và tăng sáng rõ rệt); trao thuyền → `CamOn`; trao bức vẽ gọi `ctrl.CompleteOllieM0Wish()` ⇒ `TryCompleteWish("ollie")` ⇒ `IsChildFreed("ollie") == true`.
  - Bổ sung hiệu ứng giải thoát `ReleaseDurationSeconds = 2.6f` (≥ 2 s): quả cầu bay lên cao `+2.25 m`, đổi sắc xanh lam → trắng vàng rực sáng bằng `MaterialPropertyBlock`, phát chùm hạt sáng tỏa ra xung quanh, đèn điểm lóe sáng rồi tắt dần, vũng nước thu nhỏ biến mất. Toast và phụ đề đọc từ `BW_TextTable`.
  - Khi hiệu ứng kết thúc — hoặc ngay lúc `Start()` / `SyncFromLoop()` sau khi nạp save khi `IsChildFreed("ollie") == true` — đốm sáng, đèn điểm, hạt và vũng nước bị tắt hoàn toàn (`HideCompletely()`) và `CanInteract()` trả `false`, bảo đảm **không hiện lại sau khi giải thoát, kể cả sau khi nạp save**.
- **`Assets/BlackwoodManor/Scripts/Story/M0SliceController.cs`**:
  - `CompleteOllieM0Wish()` trả về `bool` (`Loop.IsChildFreed("ollie")`).
  - `SyncAllCluesFromLoop()` đồng bộ thêm `M0OllieWisp.SyncFromLoop()` khi khởi tạo và sau `Restore(SaveData)`.
  - HUD `M0_Hud`: bổ sung nhãn `FreedStatus` trên từng hàng em nhỏ; khi `prog.IsFreed == true`, 5 chấm sáng vàng, tên em sáng vàng và hiển thị chữ **`Đã giải thoát`** từ `BW_TextTable` (`story.hud.child_freed`) thay cho bộ đếm lượt vật gọi hồn.

### Mục 4 — Cập nhật `BlackwoodM0Playtest` & thêm EditMode test
- **`Assets/BlackwoodManor/Editor/BlackwoodM0Playtest.cs`**: cập nhật thành 12 bước chạy tự động trên **slot 2** đi trọn chuỗi Ollie 1 ngày + 1 đêm (chụp cận thuyền ban ngày ≤ 1.5 m, đọc 3 manh mối ban ngày + túi đất + thuyền + bức vẽ, ngủ sang Đêm 1, kiểm rọi đèn pin Bà Peake và xác nhận đốm sáng tắt khi Bà Peake `< 7.5 m`, đọc vết cào nắp bể ban đêm, chụp đốm sáng, gọi tên `LacLoi → NhanRa`, rắc đất bình tĩnh 30 s `3 → 2` + chụp `r5b_calm.png`, trao thuyền `CamOn` → trao bức vẽ giải thoát + chụp `r5b_freed.png`, chờ hiệu ứng kết thúc ≥ 2 s + chụp `r5b_hud.png`, lưu và nạp lại save slot 2 lúc ban đêm xác nhận đốm sáng không hiện lại), kết thúc in **`PLAYTEST OLLIE FREED`**.
- **`Assets/BlackwoodManor/Tests/Editor/StoryCampaignBTests.cs`**: bổ sung 2 EditMode test mới (`TextTable_ContainsOllieReleaseAndHudFreedKeys`, `StoryLoopState_OllieFullOneDayOneNightChain_FreedPersistsAcrossSaveReload`).

---

## 2. Kết quả Playtest trên slot 2 (`Temp/Blackwood/m0_playtest_report.txt`)

```text
=== M0 Vertical Slice Playtest (Ollie R5b, slot 2) 00:51:50
[01] OK   Vào bản B (slot 2) từ Menu (4.8s)
  boat_day camDist=1.22m boatPos=(74.400, 11.082, 21.040)
[02] OK   Ngày 1 Bếp: chụp cận thuyền gỗ BW_WoodenBoat trong bể cạn (<= 1.5m) (0.5s)
[03] OK   Chờ flush ảnh thuyền & nhặt đủ đồ ban ngày (3 manh mối + túi đất + thuyền + bức vẽ) (0.4s)
[04] OK   Ngủ giường Nhà Hale sang Đêm Ngày 1 (0.8s)
[05] OK   Đêm: kiểm tra Bà Peake rọi đèn pin & làm tắt đốm sáng khi < 7.5m (0.9s)
[06] OK   Đêm: xác nhận đốm sáng Ollie tắt khi Bà Peake < 7.5m (0.3s)
[07] OK   Đêm Bếp: đọc vết cào nắp bể & chụp đốm sáng Ollie (r5b_wisp_night.png) (0.5s)
[08] OK   Gọi tên Ollie (LacLoi -> NhanRa) & rắc đất (bình tĩnh 30s, 3->2) + chụp r5b_calm.png (0.5s)
[09] OK   Trao thuyền (CamOn) -> trao bức vẽ (TryCompleteWish -> Giải thoát) + chụp r5b_freed.png (0.9s)
  releaseDuration=2.34s (req >= 2.0s)
[10] OK   Chờ hiệu ứng giải thoát kết thúc (>= 2s), kiểm đốm sáng tắt hẳn & chụp r5b_hud.png (2.1s)
[11] OK   Lưu & nạp lại slot 2 lúc ban đêm: xác nhận đốm sáng Ollie không hiện lại (3.3s)
[12] OK   Kiểm cuối telemetry & kết thúc lượt thử (0.4s)
=== KẾT QUẢ M0: 12/12 OK, 0 Console errors
PLAYTEST OLLIE FREED
```

---

## 3. Thẩm định trực quan 5 ảnh chụp 1920×1080 (`Temp/Blackwood/r5b/`)

Tất cả 5 ảnh được chụp bằng `ScreenCapture.CaptureScreenshot` ở chế độ Game View `1920×1080` và đã mở xem trực tiếp:

1. **`r5b_boat_day.png`** (`1920×1080`, khoảng cách camera tới thuyền `1.22 m` ≤ `1.5 m`): ánh sáng ban ngày trong Nhà Bếp (`NGÀY 1/2 · Sáng 07:00–17:00`), nhìn thẳng xuống lòng bể cạn thấy trọn vẹn mô hình `BW_WoodenBoat` (thân gỗ nâu sẫm mũi nhọn, lòng rỗng, cột buồm và cánh buồm kem) nằm gọn trên đáy bể trong lớp nước nông màu xanh, không bị dòng prompt `[E] Lấy con thuyền gỗ nhỏ dưới đáy bể` che khuất.
2. **`r5b_wisp_night.png`** (`1920×1080`): Nhà Bếp ban đêm (`NGÀY 1/2 · Chập tối 21:00–00:00`), thấy rõ đốm sáng xanh lam hình cầu lơ lửng ngay trước bể nước đã dâng đầy, vũng nước xanh dưới sàn, prompt `[E] Gọi tên "Ollie!"` ở giữa-dưới và HUD ghi `Ollie · ●○○○○ · 3/3`.
3. **`r5b_calm.png`** (`1920×1080`): sau khi gọi tên và rắc đất, đốm sáng to và sáng trắng-xanh rõ hơn hẳn so với `r5b_wisp_night.png`, chiếu sáng mép bàn và bể nước; toast trên đỉnh màn hình đọc rõ `"Ollie hiện rõ và đứng yên 30 giây — hãy trao Con thuyền gỗ nhỏ!"`, prompt `[E] Đặt Con thuyền gỗ nhỏ cho Ollie`, HUD cập nhật `Ollie · ●●○○○ · 2/3` (trừ đúng 1/3 lượt).
4. **`r5b_freed.png`** (`1920×1080`, thời điểm ~0.85 s trong hiệu ứng dài `2.34 s`): quả cầu ánh sáng trắng sáng rực đã bay vút lên cao phía trên bể nước, xung quanh có đám hạt ánh sáng tỏa tròn chiếu sáng cả tường Bếp; toast trên đỉnh ghi `"Ollie đã được giải thoát!"`, phụ đề giữa dưới ghi `"Tớ nghe thấy biển rồi."`, góc trên phải HUD chuyển sang `Ollie · ●●●●● · Đã giải thoát` màu vàng.
5. **`r5b_hud.png`** (`1920×1080`): sau khi hiệu ứng giải thoát kết thúc, đốm sáng, hạt và vũng nước trong Bếp đã tắt biến hoàn toàn; HUD góc trên phải hiển thị sắc nét `NGÀY 1/2 · Chập tối 21:00–00:00`, dòng `Ollie` đủ 5 chấm vàng cùng chữ **`Đã giải thoát`**, dòng `Toby` bên dưới `●○○○○ · 2/3`, góc trên trái Mục tiêu chuyển sang `"Tiếp tục điều tra các em còn lại trước khi hết đêm cuối."`.

---

## 4. Kiểm thử EditMode & Console

- **`run_tests`** (EditMode, `group_names: ["Blackwood.Tests"]`): **Total: 94, Passed: 94, Failed: 0, Skipped: 0**, `resultState: Passed` (2.35 s).
- **Unity Console** sau khi dừng Play Mode, xóa console và chạy lại test: **0 lỗi (Error), 0 ngoại lệ (Exception)** (`read_console` types `error` trả về 0 mục).

---

## 5. Danh sách file thay đổi trong vòng R5b

- `Assets/BlackwoodManor/Editor/BlackwoodPropTextures.cs` (thêm `Spec` cho `M_BW_Terracotta`)
- `Assets/BlackwoodManor/Editor/BlackwoodM0Builder.cs` (thay `M0_WoodenBoat` bằng `BW_WoodenBoat` + hàm hẹp `UpgradeWoodenBoatInActiveScene`)
- `Assets/BlackwoodManor/Editor/BlackwoodM0Playtest.cs` (cập nhật chuỗi Ollie 12 bước trên slot 2 + in `PLAYTEST OLLIE FREED`)
- `Assets/BlackwoodManor/Scripts/Story/M0OllieWisp.cs` (hiệu ứng giải thoát ≥ 2 s, ẩn vĩnh viễn sau khi giải thoát/nạp save, dùng `TryCallChildName` & `BW_TextTable`)
- `Assets/BlackwoodManor/Scripts/Story/M0SliceController.cs` (đồng bộ wisp khi nạp save, `CompleteOllieM0Wish` trả bool, HUD hiển thị `Đã giải thoát`)
- `Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset` (6 khóa chữ mới cho Ollie & HUD giải thoát)
- `Assets/BlackwoodManor/Tests/Editor/StoryCampaignBTests.cs` (+2 EditMode test mới)
- `Assets/BlackwoodManor/Scenes/BW_Main.unity` (áp hẹp `BW_WoodenBoat` vào `M0_KitchenCistern` và nối `boatVisual`)
- Tài sản sinh bởi `2b. Import Blender Models`: các FBX/vật liệu/texture trong `Assets/BlackwoodManor/Prefabs/Models/Props/`, `Assets/BlackwoodManor/Textures/Props/`, `Assets/BlackwoodManor/Materials/`.
- Ảnh kiểm tra trong `Temp/Blackwood/r5b/` và báo cáo `Docs/Blackwood/Orchestration/R5b_gemini_report.md`.
- Lưu ý: các file `Assets/BlackwoodManor/Fonts/*SDF.asset` đã có thay đổi từ trước vòng (được ghi nhận ở `git status` ban đầu và nằm trong danh sách `ignore` của cổng); giữ nguyên.

---

## 6. Giới hạn / lưu ý

1. Trong `BlackwoodM0Playtest`, các tương tác được kích hoạt trực tiếp qua `Interact()` và đặt tọa độ nhân vật bằng script kiểm thử (không đi bộ thủ công bằng bàn phím/chuột thật giữa các phòng); để chụp cận cảnh thuyền gỗ trong bể ở `≤ 1.5 m` (`1.22 m`), playtest tạm hạ `playerCamera.localPosition` trong bước chụp rồi khôi phục lại ngay sau đó.
2. Trong `r5b_hud.png`, phụ đề `"Tớ nghe thấy biển rồi."` vẫn còn lưu lại thêm ~1 s (vì thời lượng phụ đề là 4.5 s trong khi hiệu ứng đốm sáng tan hết ở ~2.34 s) — không che HUD góc trên phải.
3. Khi chạy `2b. Import Blender Models`, công cụ nhập lại toàn bộ 51 FBX trong `Tools/Blender/out/` vào `Assets/BlackwoodManor/Prefabs/Models/Props/` và chạy `BlackwoodPropTextures.Apply()` (toàn bộ nằm trong vùng cho phép của `R5b_gate.json`).

---

## 7. Kết quả cổng tự kiểm tra (`orch_gate.py check R5b`)

```text
GATE R5b: PASS  (23/23 mục đạt, 00:54:55)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/R5b_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scenes/BW_Main.unity
  [PASS] có thay đổi: Assets/BlackwoodManor/Editor/BlackwoodPropTextures.cs
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/R5b_gemini_report.md
  [PASS] ảnh Temp/Blackwood/r5b/*.png ≥ 5
  [PASS] ảnh chụp mới trong vòng: r5b_boat_day.png
  [PASS] ảnh chụp mới trong vòng: r5b_wisp_night.png
  [PASS] ảnh chụp mới trong vòng: r5b_calm.png
  [PASS] ảnh chụp mới trong vòng: r5b_freed.png
  [PASS] ảnh chụp mới trong vòng: r5b_hud.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/R5b_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: OLLIE FREED
  [PASS] báo cáo có mục/chữ: BW_WoodenBoat
  [PASS] báo cáo có mục/chữ: M_BW_Terracotta
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: slot 2
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```
