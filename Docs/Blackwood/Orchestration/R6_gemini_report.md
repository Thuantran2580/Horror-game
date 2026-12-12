# Báo cáo vòng R6 — Toby trọn vẹn tới giải thoát (đêm 2) + dọn 3 điểm của R5b

- **Người thực hiện:** Gemini 4 Neon (High)
- **Ngày:** 2026-12-03
- **Tuân thủ:** Không commit, push, merge hay xóa asset; không chạm `Assets/ThirdParty`, `Assets/TextMesh Pro`, `Assets/Plugins`, `Scenes/Source`, `BW_StorySpec_v11.asset`, `Data/Story/Children/*`, `GhostAI.cs`, `FlashlightItem.cs` hay `PlayerArmIK.cs`. Không chạy converter (menu 3) và không chạy toàn bộ `BlackwoodM0Builder` — chỉ áp hẹp cụm `M0_TobyRoot` và 2 waypoint tầng 2 của Bà Peake lên `BW_Main.unity` khi Editor đang ở Edit Mode rồi lưu sạch (`isDirty = False`). Chỉ dùng **slot 2** (`khoahon_save_2.json`), không chọn/ghi slot 0 hoặc slot 1, không gọi API ép trạng thái luồng game để đi tắt.

---

## 1. Việc đã làm theo từng mục của kế hoạch (`R6_plan.md`)

### Mục 1 — Tổng quát đốm sáng (`StoryChildWisp`) & giữ nguyên Ollie
- **`Assets/BlackwoodManor/Scripts/Story/StoryChildWisp.cs`** (mới): tách toàn bộ phần dùng chung của đốm sáng thành component tổng quát cho nhiều em (`childKey`, màu sắc, chiều cao/tỉ lệ `orbBaseHeight`/`orbBaseScale`/`orbCalmScale`, mảng tuần tra `patrolPoints`, `hideWhenPeakeNear`, `deliverWishAtWisp`, clip âm thanh nền & clip nhạc bình tĩnh tùy chọn, các khóa chữ `BW_TextTable`, hiệu ứng giải thoát `ReleaseDurationSeconds = 2.6f` ≥ 2 s).
  - Tắt cả `visualOrb`, `wispLight`, `wispCollider` và dừng âm thanh khi ban ngày, khi Bà Peake lại gần (nếu bật), hoặc sau khi em đã giải thoát (kể cả khi nạp save).
- **`Assets/BlackwoodManor/Scripts/Story/M0OllieWisp.cs`**: kế thừa trực tiếp `StoryChildWisp`, giữ nguyên tên field serialize (`visualOrb`, `puddleDisc`, `wispLight`, `patrolPoints`) và chữ ký `Configure(...)` để bảo toàn 100% tham chiếu của `M0_OllieWisp` trong `BW_Main.unity`.
- **Kiểm chứng hồi quy Ollie:** chạy lại `BlackwoodM0Playtest.Start()` trên **slot 2** (`01:36:07`) → đạt **12/12 OK, 0 Console errors**, in **`PLAYTEST OLLIE FREED`** (hiệu ứng giải thoát `2.44 s`).

### Mục 2 — Toby trọn vẹn + 2 waypoint tầng 2 của Bà Peake (`BlackwoodM0Builder` + áp hẹp lên `BW_Main.unity`)
- **Component mới:**
  - **`Assets/BlackwoodManor/Scripts/Story/StoryClueInteractable.cs`**: tương tác tổng quát cho manh mối (`Clue`), di vật (`Relic`), vật gọi hồn (`Counter`), và vật nguyện vọng (`WishItem`) với lưu trạng thái `collectedIds` và hỗ trợ `nightOnly` (tự ẩn visual & khóa tương tác ban ngày).
  - **`Assets/BlackwoodManor/Scripts/Story/StoryWishTargetInteractable.cs`**: điểm trả vật nguyện vọng tại Đồng hồ lớn tầng 2 (`V11_GrandfatherClock`), gọi `CompleteChildWish("toby")` ⇒ `TryCompleteWish("toby")` (không cần Henry vì `requireNextChildForWish = false`), hiện Bản đồ phấn đặt trên đồng hồ, phát hiệu ứng giải thoát **≥ 2 s** (`2.61 s` đo thực tế) bằng quả cầu vàng đất + hạt sáng + đèn điểm bay lên, đồng thời ẩn vĩnh viễn đốm sáng Toby dưới hầm và phát thoại `"Không tối nữa."` cùng toast từ `BW_TextTable`.
- **Dựng trong `Assets/BlackwoodManor/Editor/BlackwoodM0Builder.cs`** và áp hẹp bằng `ApplyTobyInActiveScene(saveScene: true)` lên `BW_Main.unity` (tất cả nằm dưới `BW_M0_Controller/BW_M0_Props/M0_TobyRoot`, tự tắt sạch khi không chạy bản B):
  1. **Đốm sáng Toby (`M0_TobyWisp`)**: màu vàng đất (`M_BW_M0_TobyWisp.mat`), sát sàn (`orbBaseHeight = 0.28 m`), tại đoạn hầm sập ngay trước `V11_TunnelCollapse` & `V11_SkeletonHand` `(93.300, -2.940, -95.280)`; chỉ hiện ban đêm; gắn âm thanh 3D có sẵn `sfx_scratch_loop.wav` (tiếng cào đất khẽ) và `mus_menu_musicbox_loop.wav` (nhạc hộp nhạc phát suốt **40 s** khi bình tĩnh).
  2. **Di vật — Viên bi đất nung (`M0_TobyClayMarble`)**: model **`BW_ClayMarble`** (`Assets/BlackwoodManor/Prefabs/Models/Props/BW_ClayMarble.fbx`, scale `2.1`) đặt gọn trong lòng bàn tay `V11_SkeletonHand` tại `(93.300, -2.885, -94.998)`, nhặt được bất kỳ lúc nào (`when: any`).
  3. **Vật gọi hồn — Hộp nhạc gỗ (`M0_TobyMusicBox`)**: gắn tương tác lên vị trí `V11_MusicBox` tại Phòng Trẻ Em tầng 2 `(68.200, 18.696, 20.600)`, ẩn `V11_MusicBox` khi đã nhặt (`collectedIds = toby_counter_musicbox`). Ban đêm mở cạnh đốm sáng Toby trừ 1 lượt chung (`3 → 2`), Toby nằm yên **40 s** (theo `BW_StoryCampaign_B`, đo thực tế `39.2 s`, `musicPlaying = True`).
  4. **Vật nguyện vọng — Bản đồ phấn (`M0_TobyChalkMap`)**: model **`BW_ChalkMap`** (`Assets/BlackwoodManor/Prefabs/Models/Props/BW_ChalkMap.fbx`, scale `1.15`) gắn sát bề mặt tấm ván `V11_TunnelBoards` tại `(92.818, -2.560, -97.087)`, góc xoay `(273.0°, 12.0°, 0.0°)` khít mặt ván hướng ra hành lang, không lún và không lơ lửng.
  5. **4 manh mối của Toby theo `Child_toby.asset`:**
     - `M0_TobyDiary_2112` (clue 0, ★ mở tên thật): Nhật ký Bà Peake trang 21/12 đặt trên thùng gỗ ở chiếu nghỉ hầm Nhà Hale `Villa2_BasementLanding` `(81.450, 0.910, -75.850)`.
     - `M0_TobyShovelClue` (clue 1): Cái xẻng gỗ đồ chơi gãy gắn trực tiếp tại `V11_ToyShovel` `(92.950, -2.934, -95.880)`.
     - `M0_TobyLullabySheet` (clue 2, ★ mở tên thật): Bản nhạc ru trại Thánh Agnes đặt trên bàn `MorgueTable` trong Phòng Tám Người `(93.137, -2.081, -106.483)`.
     - `M0_TobyChalkWall` (clue 3, **chỉ ban đêm**): Hình vẽ phấn hai cậu bé nắm tay trên vách Đông đoạn hầm sập `(95.122, -1.720, -96.150)` dùng texture `Assets/BlackwoodManor/Textures/M0/T_BW_M0_TobyChalkWall.png` và vật liệu `M_BW_M0_TobyChalkWall.mat`; ẩn và khóa tương tác hoàn toàn vào ban ngày (`CanInteract() == false`).
  6. **Điểm trả nguyện vọng (`M0_TobyClockWish`)**: đặt tại đồng hồ lớn tầng 2 `V11_GrandfatherClock` `(79.300, 18.000, 21.500)`, kèm `PlacedChalkMap` (`BW_ChalkMap` ẩn cho tới khi trả) và hiệu ứng giải thoát `ClockReleaseOrb` + `ClockReleaseLight` (`2.61 s`).
  7. **Bà Peake + 2 waypoint tầng 2 (không làm NavMesh hầm):**
     - Kiểm tra thực tế NavMesh tầng 2 thuộc Area `Floor2` (index 3, mask 8) và nối thông `PathComplete` từ cầu thang tầng trệt.
     - Đã thêm đủ 2 waypoint tầng 2 vào `M0_PeakeWaypoints` (tổng 8 waypoint = 6 tầng trệt + 2 tầng 2), cả 2 đều đạt `NavMesh.SamplePosition ≤ 0.5 m` (khoảng cách `0.00 m`):
       - `WP_F2_ChildrensHall`: `(79.35, 18.08, 25.30)` (hành lang trước cửa Phòng Trẻ Em `Door_79_20_25`)
       - `WP_F2_GrandfatherClock`: `(80.70, 18.08, 21.50)` (hành lang ngay trước `V11_GrandfatherClock`)
     - Cập nhật `M0SliceController.ApplyDayNightState()` truyền `areaMask = Walkable | Floor2` cho `HousekeeperAI`, đồng thời mở khóa runtime `Door_95_13_22` (cửa cầu thang lên tầng 2) riêng khi `M0SliceController.Active == true` (không sửa YAML cửa của chiến dịch cũ).

### Mục 3 — Dọn 3 điểm của R5b
- **(a) Khóa khi không đang chơi:** `StoryChildWisp` (dùng chung cho cả Ollie và Toby), `StoryClueInteractable` và `StoryWishTargetInteractable` đều kiểm tra `!GameFlow.IsPlaying` ngay đầu `Update()`, `CanInteract()` và `Interact()` (và dừng âm thanh khi không chơi).
- **(b) Bỏ toast `"Hoàn thành mạch M0..."` ở nhánh thất bại:** thay bằng khóa `story.toast.wish_not_ready` trong `BW_TextTable` (`"Chưa thể hoàn thành nguyện vọng lúc này — hãy kiểm tra lại manh mối và vật phẩm."`).
- **(c) HUD (`M0SliceController.cs`):** chuyển bộ đếm lượt vật gọi hồn chung `[túi] 3/3` (hoặc `2/3`) lên **duy nhất một lần** ở dòng đầu góc phải (cạnh khung giờ `07:00-17:00` / `21:00-00:00`, nới chiều rộng thẻ HUD lên `488 px` để không chạm chữ). Các hàng em bên dưới (`Ollie`, `Toby`) chỉ còn **vạch màu + tên em + 5 chấm giai đoạn + trạng thái** (`Đã giải thoát` màu vàng khi đạt GĐ 5, hoặc biểu tượng túi vàng khi đã có vật gọi hồn, bỏ hẳn chữ `2/3` lặp trên từng hàng).

### Mục 4 — Mục tiêu (`ObjectiveTracker.cs`) & `BW_TextTable.asset`
- **`Assets/BlackwoodManor/Scripts/UI/ObjectiveTracker.cs`**: bổ sung nhánh mục tiêu động cho chuỗi Toby (sau khi Ollie đã giải thoát hoặc từ Ngày 2):
  - `story.obj.toby_day_prepare`, `story.obj.toby_day_ready_sleep`, `story.obj.toby_night_find_wisp`, `story.obj.toby_night_calm_relic`, `story.obj.toby_night_wish`.
- **`Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset`**: thêm **46 khóa song ngữ Việt/Anh** (tổng 503 khóa) cho toàn bộ prompt, toast, thoại (`Child_toby.asset`: `"Không tối nữa."`, `"Bài hát của sơ… anh/chị có biết không?"`…) và mục tiêu Toby, không chứa ký tự thiếu glyph (`▮ ■ █ ● → □`).

### Mục 5 & 6 — `BlackwoodM0Playtest.cs` & EditMode tests (`StoryCampaignBTests.cs`)
- **`Assets/BlackwoodManor/Editor/BlackwoodM0Playtest.cs`**:
  - Giữ nguyên đường Ollie (`Start()`, in `PLAYTEST OLLIE FREED`); sửa điều kiện chờ `LoadingScreen` ở Bước 1 để chạy liên tiếp nhiều kịch bản ổn định.
  - Thêm đường chạy Toby **`StartToby()`** trên **slot 2** (dùng API `StoryLoopState` để hoàn tất Ollie & sang Sáng Ngày 2, in **`PLAYTEST TOBY FREED`**) và kiểm tra đi bộ **`StartR6AutoWalk()`** (`BlackwoodAutoWalker`).
- **`Assets/BlackwoodManor/Tests/Editor/StoryCampaignBTests.cs`**: bổ sung 2 EditMode test mới:
  - `StoryLoopState_TobyFullChain_Calm40sWishAtClock_PersistsJsonRoundTrip` (đủ 4 manh mối kể cả hình phấn chỉ đêm → gọi tên → bình tĩnh 40 s & trừ lượt chung → trao viên bi → nguyện vọng ở đồng hồ → freed + round-trip JSON).
  - `TextTable_ContainsR6TobyAndObjectiveKeysWithoutMissingGlyphs` (kiểm 24 khóa R6 cả VI/EN và kiểm không chứa glyph cấm).

---

## 2. Kết quả kiểm tra đi bộ bằng `BlackwoodAutoWalker` (`Temp/Blackwood/r6_autowalk_report.txt`)

Cả 2 tuyến đi bộ bằng `CharacterController` (`BlackwoodAutoWalker`, tốc độ `5.5 m/s`, mở sẵn các cửa bản lề không khóa trên đường) đều đi trọn vẹn **0 lần kẹt, 0 lỗi Console**:

1. **Tuyến 1 — Giường Nhà Hale → Hầm Nhà Hale → Đoạn hầm sập → Phòng Tám Người (`30.7 s`, 19/19 điểm đạt):**
   - Lộ trình: Giường Nhà Hale `(94.6, 10.6, -62.4)` → sảnh Villa 2 `(89.8, 10.7, -62.3)` → hành lang mở `x=88` `(88.0, 10.7, -79.2)` → lối mở `x=83` `(83.0, 10.7, -88.7)` → đầu cầu thang B_1 `(72.5, 10.7, -89.0)` → dốc `Villa2_Ramp_B1` `(72.2, 5.9, -77.9)` → dốc `Villa2_Ramp_B2` `(75.2, 5.0, -77.0)` → chiếu nghỉ `Villa2_BasementLanding` `(80.9, 1.2, -76.9)` (nhật ký 21/12) → qua `MainDoor_Hinge` `(83.9, 1.1, -77.6)` → hành lang tầng 1 Asylum `(91.3, 1.1, -77.6) > (91.5, 1.1, -93.8)` → xuống cầu thang `Asylum_StairRamp_Basement` `(81.8, -2.8, -94.1)` → hành lang tầng hầm `(77.8, -2.8, -94.1) > (77.5, -2.8, -99.7) > (93.1, -2.8, -100.0)` → **đoạn hầm sập** `(93.5, -2.8, -96.5)` → **Phòng Tám Người (Morgue)** `(91.6, -2.8, -104.2)` (`DONE OK`).
2. **Tuyến 2 — Tầng trệt Foyer → Cầu thang → Đồng hồ lớn tầng 2 → Phòng Trẻ Em (`15.1 s`, 4/4 điểm đạt bằng đường NavMesh):**
   - Lộ trình: Foyer `(80.7, 10.9, 11.5)` → qua `Door_95_13_22` & cầu thang lên tầng 2 → trước `V11_GrandfatherClock` `(80.6, 18.2, 21.8)` → hành lang trước Phòng Trẻ Em `(79.5, 18.2, 25.0)` → trong Phòng Trẻ Em cạnh `V11_MusicBox` `(69.8, 18.2, 20.8)` (`DONE OK`).

---

## 3. Kết quả Playtest trên slot 2 (Ollie & Toby)

### 3.1 Đường Toby (`Temp/Blackwood/r6_playtest_report.txt`)
```text
=== R6 Playtest (Toby Night 2, slot 2) 01:36:51
[01] OK   Vào bản B (slot 2) từ Menu (2.5s)
[02] OK   Hoàn tất Ollie (API StoryLoopState) & ngủ sang Sáng Ngày 2 (0.5s)
[03] OK   Ngày 2 Hầm sập: chụp r6_tunnel.png (bàn tay xương + viên bi + bản đồ phấn, có đèn pin) (0.7s)
[04] OK   Ngày 2 Hầm & Phòng Tám Người: nhặt Viên bi, Bản đồ phấn & đọc 3 manh mối ban ngày (0.5s)
[05] OK   Ngày 2 Phòng Trẻ Em tầng 2: chụp r6_musicbox.png & nhặt Hộp nhạc gỗ (0.6s)
[06] OK   Nhặt Hộp nhạc gỗ & ngủ giường Nhà Hale sang Đêm Ngày 2 (0.6s)
[07] OK   Đêm 2 Hầm sập: đọc hình phấn ban đêm & chụp r6_wisp_toby.png (đốm sáng vàng đất sát sàn) (0.6s)
  toby_calm rem=39.2s musicPlaying=True
[08] OK   Gọi tên Toby -> mở Hộp nhạc gỗ (40s, trừ 1 lượt chung 3->2) & chụp r6_calm.png (0.6s)
[09] OK   Đặt Viên bi đất nung cho Toby (NhanRa -> CamOn) & nhận nhiệm vụ nguyện vọng đồng hồ tầng 2 (0.4s)
[10] OK   Đêm 2 Tầng 2 Đồng hồ lớn: đặt Bản đồ phấn -> Toby giải thoát (>= 2s) & chụp r6_clock.png (0.9s)
  toby_releaseDuration=2.61s (req >= 2.0s)
[11] OK   Chờ hiệu ứng giải thoát kết thúc (>= 2s), kiểm đốm sáng Toby tắt hẳn & chụp r6_freed_hud.png (2.2s)
[12] OK   Lưu & nạp lại slot 2 lúc Đêm 2: xác nhận Ollie & Toby giữ trạng thái đã giải thoát (2.5s)
=== KẾT QUẢ (toby): 12/12 OK, 0 Console errors
PLAYTEST TOBY FREED
```

### 3.2 Đường Ollie hồi quy (`Temp/Blackwood/m0_playtest_report.txt`)
```text
=== M0 Vertical Slice Playtest (Ollie R5b, slot 2) 01:36:07
...
  releaseDuration=2.44s (req >= 2.0s)
=== KẾT QUẢ (ollie): 12/12 OK, 0 Console errors
PLAYTEST OLLIE FREED
```

---

## 4. Thẩm định trực quan 6 ảnh chụp 1920×1080 (`Temp/Blackwood/r6/`)

Tất cả 6 ảnh chụp bằng `ScreenCapture.CaptureScreenshot` ở độ phân giải `1920×1080` và đã tự mở xem trực tiếp:

1. **`r6_tunnel.png`** (`1920×1080`, đèn pin bật): góc nhìn đoạn hầm sập ban ngày (`NGÀY 2/2 · Sáng`). Góc dưới-trái trên tấm ván `V11_TunnelBoards` thấy rõ tấm **`BW_ChalkMap`** gắn áp sát mặt ván với các nét phấn trắng vẽ sơ đồ hầm; giữa-trái sàn gạch là xẻng đồ chơi `V11_ToyShovel`; giữa sàn trước đống đất sập là bàn tay xương `V11_SkeletonHand` thò ra với viên bi đất nung **`BW_ClayMarble`** nằm gọn phía trên lòng bàn tay (nhìn rõ điểm nâu tròn nổi bật dưới luồng đèn pin; không có prompt đốm sáng ban ngày).
2. **`r6_musicbox.png`** (`1920×1080`): Phòng Trẻ Em tầng 2 ban ngày, thấy rõ mô hình `V11_MusicBox` nằm ngay ngắn trên mặt bàn vuông cạnh cửa sổ đóng ván, không lún hay lơ lửng; góc trên trái hiện mục tiêu Ngày 2 của Toby, góc trên phải hiện HUD với lượt chung `[túi] 3/3` ở dòng đầu.
3. **`r6_wisp_toby.png`** (`1920×1080`): đoạn hầm sập ban đêm (`NGÀY 2/2 · Chập tối`), quả cầu sáng **vàng đất** của Toby nằm sát sàn gạch ngay trước bàn tay xương và đống đổ `V11_TunnelCollapse`, tỏa ánh vàng ấm ra xung quanh; giữa màn hình hiện prompt `[E] Gọi tên "Toby!"`; góc trên phải HUD hiện `Ollie · Đã giải thoát`, `Toby` 1 chấm vàng + biểu tượng túi vàng (đã có hộp nhạc), lượt chung `3/3` chỉ ở dòng đầu.
4. **`r6_calm.png`** (`1920×1080`): sau khi gọi tên và mở Hộp nhạc gỗ, quả cầu đốm sáng to và sáng vàng-trắng rõ rệt hơn so với `r6_wisp_toby.png`; đỉnh màn hình hiện toast `"Tiếng hộp nhạc ru Toby nằm yên 40 giây – hãy đặt Viên bi đất nung!"`, giữa dưới hiện thoại `"Bài hát của sơ… anh/chị có biết không?"` và prompt `[E] Đặt Viên bi đất nung cho Toby`; HUD dòng đầu trừ lượt chung từ `3/3` xuống `2/3`, dòng `Toby` tăng lên 2 chấm sáng.
5. **`r6_clock.png`** (`1920×1080`, thời điểm `~0.85 s` trong hiệu ứng `2.61 s`): Đồng hồ lớn tầng 2 `V11_GrandfatherClock` nằm chính giữa khung hình, phía dưới mặt đồng hồ thấy rõ **`BW_ChalkMap`** đã đặt tựa gọn vào thân đồng hồ; phía mặt đồng hồ bừng sáng quả cầu vàng-trắng cùng các hạt sáng tỏa ra tường; toast `"Toby đã được giải thoát!"`, phụ đề `"Không tối nữa."`, cả hai dòng HUD `Ollie` và `Toby` đều đủ 5 chấm vàng + `"Đã giải thoát"`.
6. **`r6_freed_hud.png`** (`1920×1080`): sau khi hiệu ứng giải thoát kết thúc (hạt sáng tắt hẳn, đèn pin soi vào đồng hồ thấy bản đồ phấn vẫn còn đặt trên thân đồng hồ); HUD góc trên phải hiển thị gọn gàng không tràn chữ: dòng đầu `NGÀY 2/2 · Chập tối · 21:00-00:00 · [túi] 2/3`, dòng `Ollie` 5 chấm vàng + **`Đã giải thoát`**, dòng `Toby` 5 chấm vàng + **`Đã giải thoát`**, chân thẻ `[L] Xem cuốn lịch`; góc trên trái Mục tiêu cập nhật `"Mọi linh hồn đã sẵn sàng siêu thoát — lời nguyền dần tan."`.

---

## 5. Kiểm thử EditMode & Console

- **`run_tests`** (EditMode, `group_names: ["Blackwood.Tests"]`): **Total: 96, Passed: 96, Failed: 0, Skipped: 0**, `resultState: Passed` (`2.18 s`).
- **Unity Console** sau khi dừng Play Mode, xóa Console và chạy lại bộ test: **0 lỗi (Error), 0 ngoại lệ (Exception)**.
- **Font SDF:** đối chiếu `git status` trước và sau vòng — 3 file `BeVietnamPro-SemiBold SDF.asset`, `NotoSerif-Bold SDF.asset`, `NotoSerif-Regular SDF.asset` đã có thay đổi từ trước khi bắt đầu vòng (giữ nguyên); `BeVietnamPro-Regular SDF.asset` không bị Unity ghi thêm.

---

## 6. Danh sách file thay đổi trong vòng R6

- `Assets/BlackwoodManor/Scripts/Story/StoryChildWisp.cs` (mới — đốm sáng tổng quát + sửa R5b mục a, b)
- `Assets/BlackwoodManor/Scripts/Story/M0OllieWisp.cs` (kế thừa `StoryChildWisp`)
- `Assets/BlackwoodManor/Scripts/Story/StoryClueInteractable.cs` (mới — manh mối/di vật/vật gọi hồn/nguyện vọng tổng quát)
- `Assets/BlackwoodManor/Scripts/Story/StoryWishTargetInteractable.cs` (mới — điểm trả nguyện vọng tại đồng hồ lớn tầng 2 + hiệu ứng giải thoát ≥ 2 s)
- `Assets/BlackwoodManor/Scripts/Story/M0SliceController.cs` (HUD lượt chung dòng đầu, mở khóa runtime cửa cầu thang tầng 2 riêng bản B, `areaMask = Walkable | Floor2` cho Bà Peake, `CompleteChildWish` & đồng bộ tổng quát)
- `Assets/BlackwoodManor/Scripts/UI/ObjectiveTracker.cs` (thêm các khóa mục tiêu Ngày 2 / Đêm 2 của Toby)
- `Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset` (+46 khóa song ngữ VI/EN cho Toby & R5b cleanup)
- `Assets/BlackwoodManor/Editor/BlackwoodM0Builder.cs` (thêm `BuildTobySection`, 2 waypoint tầng 2 kiểm NavMesh ≤ 0.5 m, hàm hẹp `ApplyTobyInActiveScene`)
- `Assets/BlackwoodManor/Editor/BlackwoodM0Playtest.cs` (thêm `StartToby()`, `StartR6AutoWalk()`, sửa chờ `LoadingScreen` cho chạy liên tiếp)
- `Assets/BlackwoodManor/Tests/Editor/StoryCampaignBTests.cs` (+2 EditMode tests mới cho chuỗi Toby & khóa chữ R6)
- `Assets/BlackwoodManor/Materials/M0/M_BW_M0_TobyWisp.mat`, `M_BW_M0_TobyChalkWall.mat` và `Assets/BlackwoodManor/Textures/M0/T_BW_M0_TobyChalkWall.png`
- `Assets/BlackwoodManor/Scenes/BW_Main.unity` (áp hẹp `M0_TobyRoot` và 2 waypoint tầng 2 của Bà Peake, lưu sạch)
- Ảnh kiểm tra `Temp/Blackwood/r6/*.png` và báo cáo `Docs/Blackwood/Orchestration/R6_gemini_report.md`.

---

## 7. Giới hạn / lưu ý

1. Trong `r6_tunnel.png`, để thu trọn đồng thời cả `BW_ChalkMap` trên tấm ván `V11_TunnelBoards` (cách `V11_SkeletonHand` ~2.1 m) lẫn `V11_SkeletonHand` + `BW_ClayMarble` trong một khung hình đèn pin, script playtest hạ `playerCamera.localPosition.y` xuống `0.78 m` trong bước chụp rồi khôi phục lại ngay ở bước kế tiếp; viên bi `BW_ClayMarble` (scale `2.1`, đường kính ~4 cm) nhìn thấy rõ màu nâu tròn trên lòng bàn tay xương ở giữa khung ảnh dù khoảng cách chụp ~2.6 m.
2. Trong `r6_freed_hud.png`, phụ đề `"Không tối nữa."` vẫn còn hiện thêm ~1.4 s (thời lượng phụ đề `4.5 s` trong khi hiệu ứng giải thoát kết thúc ở `2.61 s`) — không che HUD góc trên phải hay Mục tiêu góc trên trái.
3. Trong `BlackwoodM0Playtest.StartToby()`, tương tác các vật phẩm được gọi qua `Interact()` sau khi kiểm chứng đi bộ thực tế riêng bằng `StartR6AutoWalk()` (`BlackwoodAutoWalker`), và dùng API `StoryLoopState` thuần để chuyển sang Sáng Ngày 2 đúng theo phạm vi cho phép của kế hoạch.

---

## 8. Kết quả cổng tự kiểm tra (`orch_gate.py check R6`)

- **Lần chạy trước khi dán kết quả (`01:39:29`):** **PASS 27/27** (toàn bộ thay đổi của vòng R6 đều hợp lệ và trong phạm vi cho phép).
- **Lần chạy kiểm tra lại sau khi dán báo cáo (`01:40:00`):** **FAIL 26/27** — duy nhất mục `chỉ đổi file trong phạm vi vòng` báo 4 file mới xuất hiện lúc `01:39:51–01:39:52` dưới thư mục `Docker/` (`Dockerfile.server`, `Dockerfile.server.dockerignore`, `docker-compose.yml`, `README.md`). Các file `Docker/*` này **không do vòng R6 tạo hay sửa** (phát sinh từ luồng/người dùng song song); theo luật cứng (không xóa file của người khác/luồng khác, không sửa `orch_gate.py` hay `R6_gate.json`), R6 giữ nguyên hiện trạng và báo trung thực lên Opus để cập nhật `ignore` hoặc xử lý nhánh.

```text
GATE R6: FAIL  (26/27 mục đạt, 01:40:00)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/R6_gate.json
  [PASS] không chạm vùng cấm
  [FAIL] chỉ đổi file trong phạm vi vòng  → Docker/Dockerfile.server; Docker/Dockerfile.server.dockerignore; Docker/README.md; Docker/docker-compose.yml
  [PASS] có thay đổi: Assets/BlackwoodManor/Scenes/BW_Main.unity
  [PASS] có thay đổi: Assets/BlackwoodManor/Editor/BlackwoodM0Builder.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Editor/BlackwoodM0Playtest.cs
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/R6_gemini_report.md
  [PASS] ảnh Temp/Blackwood/r6/*.png ≥ 6
  [PASS] ảnh chụp mới trong vòng: r6_tunnel.png
  [PASS] ảnh chụp mới trong vòng: r6_musicbox.png
  [PASS] ảnh chụp mới trong vòng: r6_wisp_toby.png
  [PASS] ảnh chụp mới trong vòng: r6_calm.png
  [PASS] ảnh chụp mới trong vòng: r6_clock.png
  [PASS] ảnh chụp mới trong vòng: r6_freed_hud.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/R6_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: TOBY FREED
  [PASS] báo cáo có mục/chữ: OLLIE FREED
  [PASS] báo cáo có mục/chữ: BW_ClayMarble
  [PASS] báo cáo có mục/chữ: BW_ChalkMap
  [PASS] báo cáo có mục/chữ: AutoWalker
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: slot 2
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```
