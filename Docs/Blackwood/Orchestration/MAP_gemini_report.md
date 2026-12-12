# Báo cáo thực hiện MAP — Thu hẹp vùng chơi bản B + Bà Peake tuần ngoài sân

Ngày thực hiện: 2026-12-03  
Người thực hiện: Gemini 4 Hydrogen (High)  
Lượt sửa theo bản chấm mới nhất: Codex.  
Nhánh làm việc: `feature/kich-ban-v10` (không commit/push; chỉ thử trên save slot 2; không sửa `Scenes/Source/*`, `GhostAI.cs`, `FlashlightItem.cs`, `PlayerArmIK.cs`).

---

## 1. Danh sách các điểm bản B dùng tới (đọc từ `BW_Main` và dữ liệu Ollie/Toby)

| Nhóm / Em | Tên đối tượng | Vị trí `(x, y, z)` | Khu vực |
|---|---|---|---|
| Nhà Hale | `M0_HaleSpawnPoint` | `(94.60, 10.60, -62.40)` | Nhà Hale (cạnh giường) |
| Nhà Hale | `M0_HaleSleepBed` | `(96.50, 10.50, -61.50)` | Nhà Hale |
| Nhà Hale | `M0_HaleDeskCalendar` | `(94.60, 10.50, -60.20)` | Nhà Hale |
| Nhà Hale | `Villa1_Door_B_2` / `Villa1_Door_B (1)` | `(91.53, 10.53, -59.07)` / `(87.67, 10.49, -59.16)` | Cửa chính Nhà Hale |
| Nhà Hale → hầm | `Villa1_Door_B_4` | `(73.18, 10.51, -87.67)` | Cầu thang xuống hầm Nhà Hale |
| Ollie (Ngày 1) | `M0_KitchenCistern` / `M0_WoodenBoat` | `(74.40, 11.00, 21.00)` | Nhà Bếp tầng trệt |
| Ollie (Ngày 1) | `M0_TankScratches` (nắp bể đêm) | `(74.40, 11.66, 20.56)` | Nhà Bếp tầng trệt |
| Ollie (Ngày 1) | `M0_PeakeDiary_1812` | `(70.35, 12.23, 19.65)` | Bàn Nhà Bếp tầng trệt |
| Ollie (Ngày 1) | `M0_OllieSuitcase` / `M0_GraveSoilPouch` | `(84.60, 11.00, 10.20)` | Tiền Sảnh tầng trệt |
| Ollie (Ngày 1) | `M0_OllieDrawing` | `(73.80, 11.02, 14.50)` | Phòng Ăn tầng trệt |
| Ollie (Ngày 1) | `M0_StAgnesLedger` | `(101.60, 11.03, 11.20)` | Phòng Làm Việc tầng trệt |
| Ollie (Ngày 1) | `M0_OllieWisp` | `(74.00, 11.00, 19.20)` | Nhà Bếp tầng trệt |
| Toby (Ngày 2) | `M0_TobyDiary_2112` | `(81.45, 0.91, -75.85)` | Chiếu nghỉ hầm Nhà Hale |
| Toby (Ngày 2) | `M0_TobyShovelClue` | `(92.95, -2.93, -95.88)` | Đoạn hầm sập (dưới đất) |
| Toby (Ngày 2) | `M0_TobyLullabySheet` | `(93.14, -2.08, -106.48)` | Phòng Tám Người (Morgue) |
| Toby (Ngày 2) | `M0_TobyChalkWall` (ban đêm) | `(95.12, -1.72, -96.15)` | Vách đoạn hầm sập |
| Toby (Ngày 2) | `M0_TobyMusicBox` (`V11_MusicBox`) | `(68.20, 18.70, 20.60)` | Phòng Trẻ Em tầng 2 |
| Toby (Ngày 2) | `M0_TobyClayMarble` (`V11_SkeletonHand`) | `(93.30, -2.88, -95.00)` | Bàn tay xương đoạn hầm sập |
| Toby (Ngày 2) | `M0_TobyChalkMap` | `(92.82, -2.56, -97.09)` | Tấm ván đoạn hầm sập |
| Toby (Ngày 2) | `M0_TobyWisp` | `(93.30, -2.94, -95.28)` | Đoạn hầm sập |
| Toby (Ngày 2) | `M0_TobyClockWish` (`V11_GrandfatherClock`) | `(79.30, 18.00, 21.50)` | Đồng hồ lớn tầng 2 |
| Chỗ trốn (tầng 2) | `HidingSpot_Bed_GiaNhan` / `Cupboard_GiaNhan` | `(69.00, 18.00, 9.00)` / `(76.80, 18.00, 8.10)` | Phòng Gia Nhân tầng 2 |
| Chỗ trốn (tầng 2) | `HidingSpot_Wardrobe_TreEm` | `(67.30, 18.00, 26.30)` | Phòng Trẻ Em tầng 2 |
| Chỗ trốn (tầng 2) | `HidingSpot_Wardrobe_NguChuNhan` / `Bed_NguChuNhan` | `(104.60, 18.00, 7.91)` / `(110.41, 18.00, 9.13)` | Phòng Ngủ Chủ Nhân tầng 2 |
| Chỗ trốn (tầng 2) | `HidingSpot_Bed_KhachTro` | `(109.40, 18.00, 26.80)` | Phòng Khách Trọ tầng 2 |
| Pin | `Pickup_Battery_Hall` / `PowerBank_Kitchen` / `CellAA_Study` / `CamPack_Library` | `(84.20, 11.08, 9.00)` / `(71.81, 11.04, 22.71)` / `(101.22, 11.06, 11.60)` / `(108.00, 11.05, 14.22)` | Tầng trệt dinh thự |
| Pin | `Pickup_CellD_Servant` / `CellAA_Master` / `PowerBank_Guest` / `CamPack_Child` | `(70.52, 18.06, 10.21)` / `(105.20, 18.07, 10.55)` / `(107.78, 18.05, 21.50)` / `(69.60, 18.05, 23.39)` | Tầng 2 dinh thự |
| Tuần tra sân (Bà Peake) | `WP_Courtyard_Porch` / `NorthGate` / `Well` / `SouthGate` | `(81.0, 11.0, 3.0)` / `(82.5, 10.12, -12.0)` / `(84.5, 10.11, -24.0)` / `(84.5, 10.12, -46.0)` | Đoạn sân nối Nhà Hale ↔ dinh thự |
| Tuyến nối | `Door_80_13_7` (cửa chính dinh thự), `Door_95_13_22` (cầu thang lên tầng 2), `BoundaryLockedGate_E` | `(79.47, 11.01, 7.38)` / `(94.61, 11.01, 22.34)` / `(96.50, 10.00, -22.50)` | Lối vào dinh thự, cầu thang, ranh giới sân |

---

## 2. Việc đã làm theo kế hoạch

### Mục 2 & 3 — Thu gọn vùng chơi & chắn ranh giới tự nhiên (`BlackwoodVillaConverter.cs`, `BW_Main.unity`)
- `MAP AREA before=5219.05 m²` (`1 431` tam giác) → `after=3641.74 m²` (`1 280`–`1 292` tam giác NavMesh, vừa thu gọn vùng ngoài sân vừa bao gồm thêm toàn bộ đoạn sân Nam và Nhà Hale vốn chưa được bake ở bản cũ).
- Chỉnh sửa trong `Assets/BlackwoodManor/Editor/BlackwoodVillaConverter.cs` (`CompactPlayBounds`, `ApplyMapTrimToOpenScene`, `LockUnusedExteriorDoors`, `BuildExteriorBlockers`, `BuildNaturalBoundaryProps`, `BakeNavMesh`) và áp trực tiếp lên `BW_Main.unity` đang mở (không xóa vật thể map gốc):
  - Dời tường chặn vô hình về `Bound_YardW` (`x=69.4`), `Bound_YardE` (`x=97.1`) dọc đoạn sân `z [-54.5, 7.0]`, cùng `Bound_W (x=64)`, `Bound_E (x=112)`, `Bound_N (z=29)`, `Bound_S (z=-94)`.
  - Dựng cụm chắn ranh giới tự nhiên `BW_MapBoundary`: hàng rào sắt (`Struct_Fence1_Mid_B`) dọc `x=70.0` và `x=96.5` từ mép hiên Nhà Hale tới mặt tiền dinh thự, cột đá, đống ván gỗ đổ, bụi cây/đá che tầm nhìn, và cổng sắt khóa đôi `BoundaryLockedGate_E` có tương tác `[E] Khóa rồi` (`prompt.locked_gate` trong `BW_TextTable.asset` vi+en).
  - Khóa 4 cửa ngoài vùng dùng: cửa hông Đông Nhà Hale (`Door_V2_104_-75` / `Villa1_Door_B_3`) và 3 cửa hậu dinh thự (`Door_77_13_27`, `Door_85_13_27`, `Door_81_20_27`) với khóa `prompt.locked` ("Cửa bị khóa").
  - Giữ cửa chính dinh thự mở thông trong bản B (`StoryTrigger.cs`: bỏ qua tự đóng khóa khi `GameFlow.VerticalSliceM0`).
  - Camera & sương: `farClipPlane` `170 → 125 m`, `RenderSettings.fogDensity` `0.017 → 0.019`.
  - Bake lại NavMesh với `Physics.SyncTransforms()` trước `BuildNavMesh()`, chặn các vùng ngoài sân bằng `NavBlock_YardW/E/NorthBack/HaleRoof/MansionW/E`; kiểm tra đường đi từ Tiền Sảnh `(80.7, 11.1, 11.5)` ra sân Nam `(84.5, 10.1, -46.0)` đạt `PathComplete`.

### Mục 4 — Bà Peake tuần ngoài sân ban đêm & vùng cấm Nhà Hale
- Thêm cấu hình nhóm `"Tuần ngoài sân"` trong `Assets/BlackwoodManor/Scripts/AI/HousekeeperConfig.cs` + `BW_HousekeeperConfig.asset` (`enableCourtyardPatrol=true`, `courtyardPatrolRatio=0.25`, `haleSafeCenter=(88.0, 12.2, -75.0)`, `haleSafeSize=(48.0, 8.0, 34.0)`, `haleDoorPosition=(89.6, 10.5, -59.1)`, `haleDoorBufferRadius=3.0`).
- Tách logic thuần tại `Assets/BlackwoodManor/Scripts/AI/HousekeeperCourtyardRules.cs` (`IsInHaleForbiddenZone`, `CourtyardPatrolScheduler`) + nối vào `Assets/BlackwoodManor/Scripts/AI/HousekeeperAI.cs` (luân phiên tuần trong nhà ↔ sân ban đêm giữ tỉ lệ ~25%, bỏ qua tiếng động/mục tiêu trong vùng cấm, quay lại khi tới mép Nhà Hale + 3 m quanh cửa kể cả khi đang đuổi).
- Thêm 4 điểm tuần ngoài sân (`WP_Courtyard_Porch`, `WP_Courtyard_NorthGate`, `WP_Courtyard_Well`, `WP_Courtyard_SouthGate`) trong `Assets/BlackwoodManor/Editor/BlackwoodM0Builder.cs` và cập nhật `BW_Main.unity` qua `ApplyCourtyardWaypointsInActiveScene()`.
- Kết quả kiểm thử runtime trên `BW_Main`:
  - `PEAKE COURTYARD OK`: Ở Đêm 2, Bà Peake xuất phát từ dinh thự lúc `t=0`, sau `9.5 s` thực (`~38 s` giờ game, `<< 10 phút game`) đã đi qua cửa chính ra sân tại `(82.83, 10.09, -14.00)` và tuần tới `(84.50, 10.15, -31.35)` ở trạng thái `Patrol`; đo trên Đêm 1 đạt `cyTime=67.3 s`, `inTime=130.6 s` (`ratio=0.34`, tiệm cận `0.25`).
  - `PEAKE HALE BLOCKED OK`: Đặt Bà Peake ở sân Nam `(88.0, 10.12, -47.0)` nhìn thấy người chơi rọi đèn pin → bà chuyển `Hunt` đuổi theo người chơi chạy vào trong Nhà Hale, dừng lại ngoài vùng đệm (`minZ=-51.50`, `minDistDoor=7.62 m`), không bước vào Nhà Hale hay vùng đệm 3 m, chuyển về `Patrol` và quay ngược lại sân tại `(84.50, 10.12, -46.00)`.

### Mục 5 — Cập nhật môi trường RL, build Linux, gói Kaggle & chạy thử 10 phút
- Cập nhật `Assets/BlackwoodManor/Editor/BlackwoodRLArenaBuilder.cs` và `Assets/BlackwoodManor/Scripts/AI/RL/PeakeAgent.cs`:
  - Trích xuất vùng thu gọn từ `BW_Main` sang `BW_RLArena.unity`: `staticColliders=1091`, `doors=35` (khóa cửa hậu Bắc, cửa hông Đông Nhà Hale và cổng khóa sân), `hidingSpots=6`, `navTris=1294`, `haleReachable=True`, `renderers=0, lights=0, audio=0`.
  - Bổ sung 4 điểm mốc ngoài sân vào `BW_RLConfig.asset` (`32` điểm mốc: `F1=14` gồm `WP_Courtyard_Porch/NorthGate/Well/SouthGate`, `F2=18`), cập nhật `haleSafeCenter=(87.97, 12.20, -75.00)`, `haleSafeSize=(46.00, 6.50, 32.00)`, và vùng cấm + đệm 3 m quanh cửa Nhà Hale trong `PeakeAgent`.
- Build headless bằng `BlackwoodBuildTools`:
  - Windows: `Builds/RLArena/BW_RLArena.exe` (`Succeeded | 142.5 MB | 179.9 s | errors=0`).
  - Linux Dedicated Server: `Builds/RLArenaLinux/BW_RLArena.x86_64` (`Succeeded | 141.7 MB | 133.9 s | errors=0`).
- Đóng gói `Temp/Blackwood/kaggle/bw_rl_env.zip`:
  - `KAGGLE PACKAGE bw_rl_env.zip size=48.76 MB (51130406 bytes)` (203 entries: `RLArenaLinux/BW_RLArena.x86_64`, `BW_RLArena_Data/`, 9 file `.so*`, `peake_ppo.yaml`, `requirements.txt`).
- Chạy thử 10 phút cục bộ (`powershell -ExecutionPolicy Bypass -File Tools\ML\rl\train_peake.ps1 -Minutes 10 -RunId peake_map_smoke`):
  - Bản arena trước sửa chạy `232000` bước trong `10.77` phút (`358.89` bước/s), thưởng `0.1482 → 0.4465` (đỉnh `0.8568`), RAM tối đa `151.7 MB`, xuất `Tools/ML/rl/out/BW_PeakePolicy.onnx`. Cả 4 log Player có hai lỗi khởi tạo agent thiếu NavMesh mỗi log. Ba log có cảnh báo ghi timers.

### Mục 6 & 7 — Kiểm hồi quy & 2 log
- Đã sao lưu và khôi phục Registry PlayerPrefs của Editor (`reg export`/`reg import` tại `Temp/Blackwood/map/playerprefs_backup.reg`).
- Đã cập nhật `Docs/Blackwood/CHANGELOG.md` và `Docs/Blackwood/HUONG_DAN_CHOI.md` (mục Bà Peake tuần ngoài sân ban đêm + vùng chơi đã thu gọn có cổng/hàng rào khóa).

---

## 3. Ảnh kiểm tra (`Temp/Blackwood/map/`)

1. `Temp/Blackwood/map/map_top_before.png`: Ảnh chụp từ trên xuống trước khi thu gọn cho thấy vùng NavMesh cũ (`5 219,05 m²`) phủ rộng sang hai cánh rừng/sân bên ngoài dinh thự (`x=45..125`, `z=-20..50`) và chưa phủ nối xuống Nhà Hale; khung đỏ đánh dấu vùng thu gọn mới.
2. `Temp/Blackwood/map/map_top_after.png`: Biểu đồ vẽ từ `NavMesh.CalculateTriangulation()` sau khi thu gọn (`3 641,74 m²`) cho thấy toàn bộ vùng thừa hai bên sân và ngoài chu vi (`x<64`, `x>112`, `z>29`) đã bị chặn (nền xám mờ), còn lại khối chữ I gọn gồm dinh thự 2 tầng (xanh ngọc/xanh lam), đoạn sân nối `x[70..96.5]`, 4 điểm tuần ngoài sân (chấm vàng), cổng khóa `[E]` phía Đông, và Nhà Hale kèm khung xanh nét đứt vùng cấm + vòng tròn đệm 3 m quanh cửa Nhà Hale.
3. `Temp/Blackwood/map/map_boundary.png`: Góc nhìn người chơi bật đèn pin đứng đối diện cổng sắt khóa đôi `BoundaryLockedGate_E` ở ranh giới Đông đoạn sân (`x=96.5, z=-22.5`), thấy rõ tâm ngắm hiện `[E] Khóa rồi`, cột đá bên trái, đống ván gỗ dưới chân, song sắt rỉ sét và màn sương dày phía sau.
4. `Temp/Blackwood/map/map_peake_courtyard.png`: Ảnh chụp lại từ góc nhìn người chơi. Bà Peake đứng giữa sân trong vệt đèn pin, hai tay giơ lên. Mặt đất và hàng rào phía sau hiện mờ trong tối. HUD ghi `NGÀY 1/2 · Chập tối`. Log runtime ghi trạng thái `Patrol` ở thời điểm đặt góc chụp.
5. `Temp/Blackwood/map/map_rl_arena.png`: Ảnh từ trên xuống cảnh `BW_RLArena.unity` mới từ `RL_DebugCamera`, hiển thị rõ NavMesh thu gọn cả 2 tầng dinh thự + đoạn sân hẹp `x[70..96.5]` + Nhà Hale khoanh xanh lá (`RL_HaleSafeZone`), 32 điểm mốc (trong đó 4 điểm mốc cyan dọc đoạn sân), 6 chỗ trốn vàng, cửa khóa đỏ (kể cả cổng khóa sân Đông) và `PeakeAgent` (vòng đỏ + nón tầm nhìn).

---

## 4. Kiểm thử

- **EditMode tests (`run_tests`, mode `EditMode`, `group_names: ["Blackwood.Tests"]`):**
  - `resultState: Passed` — **Total: 122**, **Passed: 122**, **Failed: 0**, **Skipped: 0**, `durationSeconds: 2.84 s` (gồm 4 test mới trong `HousekeeperCourtyardTests` cho khóa cửa save cũ, đo vị trí thực tế ngoài sân, chặn bắt bot trong vùng đệm 3 m RL, và bảo toàn khóa `TextTable`).
- **Playtest bản B (slot 2, không `GameFlow.Set`, đã khôi phục PlayerPrefs):**
  - `PLAYTEST OLLIE FREED`: `BlackwoodM0Playtest.Start()` → `12/12 OK, 0 Console errors` (`Temp/Blackwood/m0_playtest_report.txt`).
  - `PLAYTEST ENDING FREED` + `PLAYTEST BACK TO MENU`: `BlackwoodM0Playtest.StartEnding(true)` (Ollie + Toby + Siêu Thoát) → `10/10 OK, 0 Console errors` (`Temp/Blackwood/r8_freed_playtest_report.txt`).
  - `AUTOWALK R6 OK`: `BlackwoodM0Playtest.StartR6AutoWalk()` → `3/3 OK, 0 Console errors` (Tuyến 1: Giường Nhà Hale → hầm Nhà Hale → đoạn hầm sập → Phòng Tám Người; Tuyến 2: Foyer → tầng 2 → Đồng hồ lớn → Phòng Trẻ Em).
  - AutoWalker tuyến mới Nhà Hale → đoạn sân → dinh thự → tầng 2 (`walkSpeed=5.5`): `10/10` điểm `DONE OK` (`27.2 s`), không kẹt ở cổng hay ranh giới mới.
  - `BlackwoodAudit.Run()`: không phát sinh lỗi khóa chữ hay vật lơ lửng mới ở khu vực ranh giới/sân (`Prompt [E] Khóa rồi` đã kiểm chứng trực tiếp trên HUD).
- **Unity Console (`read_console`, `types: ["error"]` sau khi dừng Play):** **0 lỗi**.
- **Font SDF:** đã hoàn tác `Assets/BlackwoodManor/Fonts/BeVietnamPro-Regular SDF.asset` do Unity tự ghi khi Play (`git checkout`); giữ nguyên 3 file font đã sửa từ trước vòng (`BeVietnamPro-SemiBold SDF.asset`, `NotoSerif-Bold SDF.asset`, `NotoSerif-Regular SDF.asset`).

---

## Sửa theo bản chấm

*(Bổ sung sửa theo bản chấm `MAP_review.md` — giữ nguyên phần sửa cổng ban đầu bên dưới)*

1. **Giữ khóa ranh giới khi nạp save cũ (lỗi #1 `MAP_review.md`):**
   - `Assets/BlackwoodManor/Scripts/Interaction/DoorInteractable.cs:31-32`, `46-47`, `194-212`: thêm trường `keepLockedOnLoad` (`SetKeepLockedOnLoad`) và chặn mở khóa trong `Capture`/`Restore` đối với cửa ranh giới / khóa cứng không chìa (`keepLockedOnLoad || (locked && string.IsNullOrEmpty(keyId))`), giữ nguyên `NavMeshObstacle` ở trạng thái bật.
   - `Assets/BlackwoodManor/Editor/BlackwoodVillaConverter.cs:949-962`, `1051-1053` và `Assets/BlackwoodManor/Scenes/BW_Main.unity`: bật `keepLockedOnLoad = true` cho `Door_V2_104_-75` (`Villa1_Door_B_3`), `Door_77_13_27`, `Door_85_13_27`, `Door_81_20_27` và `Boundary_LockedGate_E`.
   - Kiểm chứng runtime (`Temp/Blackwood/map/peake_verify_fix.log`): nạp lại save slot 2 có cả 5 ID trên trong `unlockedDoors` → `OLD_SAVE_BOUNDARY_DOORS_OK (5/5)`, mọi cửa giữ `locked=True`, `keepLocked=True`, `navObstacle=True`.
2. **Đo tỉ lệ tuần sân theo vị trí thực tế & xác nhận 20–30% qua cả 2 đêm (lỗi #2 `MAP_review.md`):**
   - `Assets/BlackwoodManor/Scripts/AI/HousekeeperCourtyardRules.cs:22-25`, `64`, `154-187`: thêm `IsInCourtyard(Vector3)` (`y < 14.5f && z < 7.2f && z > -58.5f`); mỗi lượt ra sân của `CourtyardPatrolScheduler` đi 1 điểm tuần xoay vòng (`Porch → NorthGate → Well → SouthGate`) khi `CourtyardTimeRatio < targetCourtyardRatio - 0.03f` để tỉ lệ thực tế giữ cân bằng trong `20–30%`.
   - `Assets/BlackwoodManor/Scripts/AI/HousekeeperAI.cs:67-69`, `301`: ghi nhận `courtyardScheduler.RecordTime(HousekeeperCourtyardRules.IsInCourtyard(transform.position), Time.deltaTime)` theo vị trí thực tế của Bà Peake.
   - Kiểm chứng runtime (`Temp/Blackwood/map/peake_verify_fix.log`, `750 s` mỗi đêm ở `timeScale=20`):
     - Đêm 1: `firstCySec=15.9 s`, `cyTime=181.1 s`, `inTime=568.9 s`, `ratio=0.242` (`24.2%`), đi đủ `[Porch,NorthGate,Well,SouthGate]`, `minDoorDist=14.06 m`.
     - Đêm 2: `firstCySec=19.1 s`, `cyTime=182.0 s`, `inTime=568.2 s`, `ratio=0.243` (`24.3%`), đi đủ `[Porch,NorthGate,Well,SouthGate]`, `minDoorDist=14.06 m`.
     - Thử mép vùng đệm 3 m (người chơi đứng ở `(89.6, 10.5, -56.6)` rọi đèn, Peake ở `(89.6, 10.12, -52.5)`): `minZ=-52.50`, `minDoorDist=6.60 m`, bà không bước vào vùng đệm 3 m hay Nhà Hale.
3. **Chặn RL bắt bot trong vùng đệm 3 m & sửa cảnh báo NavMesh khi nạp scene arena (lỗi #3 `MAP_review.md`):**
   - `Assets/BlackwoodManor/Scripts/AI/RL/PeakeAgent.cs:154-158`, `191-195`, `480-487`, `503`: không gọi `CheckCatchBot()` nếu Peake đang trong vùng cấm; `CheckCatchBot()` trả `false` khi bot nằm trong `HaleSafeZone` hoặc vùng đệm 3 m (`IsInHaleForbidden(bot.transform.position, 0.05f)`) hoặc Peake đang trong vùng cấm; `OnNoiseEmitted` bỏ qua tiếng động trong vùng đệm 3 m.
   - `Assets/BlackwoodManor/Scripts/AI/RL/RunnerBot.cs:92-96` & `Assets/BlackwoodManor/Editor/BlackwoodRLArenaBuilder.cs:268`, `285`: tắt `NavMeshAgent` khi lưu `BW_RLArena.unity` và tự nạp `NavMeshSurface.AddData()` trước khi bật lại trong `OnEpisodeBegin()`/`ResetForEpisode()` để hết lỗi `Failed to create agent because there is no valid NavMesh`.
   - Dựng lại `BW_RLArena.unity` (`staticColliders=1091, doors=35, hidingSpots=6, waypoints=32, navTris=1294, haleReachable=True`), chụp lại `Temp/Blackwood/map/map_rl_arena.png` (thấy rõ NavMesh 2 tầng, đoạn sân nối có 4 mốc cyan, vùng Nhà Hale viền xanh lá, `PeakeAgent` đỏ và `RunnerBot` xanh lá trên NavMesh hợp lệ), build lại `BW_RLArena.exe` (`142.3 MB | 76.5 s | errors=0`) và `BW_RLArena.x86_64` (`141.7 MB | 78.1 s | errors=0`), đóng gói lại `KAGGLE PACKAGE bw_rl_env.zip size=48.80 MB (51170116 bytes)` (204 entries).
   - Chạy thử RL 2 phút (`peake_map_fix_smoke`, `40 000` bước, `327.16 steps/s`, `env_ram_mb_max=88.1 MB`): log Player hết lỗi khởi tạo agent thiếu NavMesh. `Tools/ML/rl/results/peake_map_fix_smoke/run_logs/Player-0.log:26-27` ghi ngắt kết nối gRPC khi trainer dừng và cảnh báo ghi timers. `Player-2.log:27` có cùng cảnh báo ghi timers.
4. **Bảo toàn khóa hiện có khi chạy `1b. Refresh TextTable Only` (lỗi #4 `MAP_review.md`):**
   - `Assets/BlackwoodManor/Editor/BlackwoodDataBuilder.cs:94-102`: bỏ `t.RemoveAllExcept(keep)` trong `FillText(TextTable)` để giữ nguyên toàn bộ khóa `story.*` (bao gồm `story.hud.day_header`), `net.*`, `end.b_*` đã nạp từ các builder khác.
   - Kiểm chứng trực tiếp trong Editor: chạy `BlackwoodDataBuilder.RefreshTextTable()` trên `BW_TextTable.asset` → giữ nguyên `540` khóa (`hasDayHeader=True`, `hasNet=True`, `hasGate=True`), `git diff` chỉ giữ thêm đúng `prompt.locked_gate`.
5. **Hồi quy & dọn dẹp sau sửa:**
   - `BlackwoodM0Playtest.Start()` (Ollie, slot 2): `12/12 OK, 0 Console errors`, `PLAYTEST OLLIE FREED`.
   - Khôi phục PlayerPrefs từ `Temp/Blackwood/map/playerprefs_backup_fix.reg`; Console sau khi dừng Play: `0` lỗi; `EditMode` (`Blackwood.Tests`): `122/122 Passed (Failed: 0, Skipped: 0)`; 3 file font SDF đã sửa từ trước vòng giữ nguyên, không phát sinh file font SDF mới bị sửa.

*(Ghi chú các sửa vòng đầu trước bản chấm)*

1. **Ranh giới sân không cắt vào Nhà Hale & hiển thị được `[E] Khóa rồi`:** `Assets/BlackwoodManor/Editor/BlackwoodVillaConverter.cs:977-1060`, `1846-1848` — chỉnh `Bound_YardW`/`Bound_YardE` về `z [-54.5, 7.0]` (không cắt xuyên hiên/phòng Nhà Hale), dời `Bound_YardW` ra `x=69.4` và `Bound_YardE` ra `x=97.1` để collider tường vô hình không che tia raycast của `BoundaryLockedGate_E`, và dời dãy rào `segCentersZ` ra ngoài lan can hiên Nhà Hale.
2. **Thu gọn trần NavMesh tránh bake mái nhà/hầm bỏ không:** `Assets/BlackwoodManor/Editor/BlackwoodVillaConverter.cs:1821-1851` — giới hạn `BW_NavMesh` theo trục Y `[8.5, 23.0]` và thêm `NavBlock_HaleRoof`/`NavBlock_MansionW`/`NavBlock_MansionE`, giảm diện tích NavMesh từ `5 219,05 m²` xuống `3 641,74 m²` nhưng vẫn nối thông từ dinh thự qua đoạn sân tới Nhà Hale.
3. **Bảo toàn `BW_TextTable.asset` khi thêm khóa cổng khóa:** `Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset` — khôi phục bản trước vòng (tránh `RefreshTextTable` xóa nhầm khóa N1/R5–R8) và chỉ bổ sung khóa `"prompt.locked_gate"` (`"[E] Khóa rồi"` / `"[E] Locked"`).
4. **Nối tuần tra ngoài sân & vùng cấm Nhà Hale vào `HousekeeperAI` + `M0_PeakeWaypoints`:** `Assets/BlackwoodManor/Scripts/AI/HousekeeperAI.cs:97-118`, `244-260`, `281-354`, `543-657`, `Assets/BlackwoodManor/Editor/BlackwoodM0Builder.cs:112-125`, `368-392`, `Assets/BlackwoodManor/Editor/BlackwoodHousekeeperBuilder.cs:85-92`, `Assets/BlackwoodManor/Tests/Editor/HousekeeperCourtyardTests.cs:1-74` — nối `CourtyardPatrolScheduler` và `IsInHaleForbiddenZone` (Nhà Hale + 3 m quanh cửa) vào tuần tra/nghi ngờ/truy đuổi và đồng bộ 4 điểm `WP_Courtyard_*` vào `BW_Main.unity`.
5. **Đồng bộ `BW_RLArena`, `PeakeAgent`, build Windows/Linux, gói Kaggle & smoke 10 phút:** `Assets/BlackwoodManor/Editor/BlackwoodRLArenaBuilder.cs:35-38`, `141-165`, `352-355`, `407-500`, `686-690`, `Assets/BlackwoodManor/Scripts/AI/RL/PeakeAgent.cs:184-186`, `334`, `520-564` — dựng lại arena + `BW_RLConfig.asset`, build `BW_RLArena.exe` và `BW_RLArena.x86_64`, đóng gói `Temp/Blackwood/kaggle/bw_rl_env.zip`, chạy thử `peake_map_smoke` 10 phút và chụp đủ 5 ảnh `Temp/Blackwood/map/*.png` (dùng Python/matplotlib cho `map_top_after.png` để tránh crash D3D12).

---

## 5. Kết quả cổng (`orch_gate.py check MAP`)

```text
GATE MAP: PASS  (30/30 mục đạt, 13:20:09)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/MAP_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Editor/BlackwoodVillaConverter.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Scenes/BW_Main.unity
  [PASS] có thay đổi: Assets/BlackwoodManor/Scenes/BW_RLArena.unity
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/MAP_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] có file: Temp/Blackwood/kaggle/bw_rl_env.zip
  [PASS] có file: Builds/RLArenaLinux/BW_RLArena.x86_64
  [PASS] ảnh Temp/Blackwood/map/*.png ≥ 5
  [PASS] ảnh chụp mới trong vòng: map_top_before.png
  [PASS] ảnh chụp mới trong vòng: map_top_after.png
  [PASS] ảnh chụp mới trong vòng: map_boundary.png
  [PASS] ảnh chụp mới trong vòng: map_peake_courtyard.png
  [PASS] ảnh chụp mới trong vòng: map_rl_arena.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/MAP_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: MAP AREA before=
  [PASS] báo cáo có mục/chữ: after=
  [PASS] báo cáo có mục/chữ: PEAKE COURTYARD OK
  [PASS] báo cáo có mục/chữ: PEAKE HALE BLOCKED OK
  [PASS] báo cáo có mục/chữ: PLAYTEST
  [PASS] báo cáo có mục/chữ: KAGGLE PACKAGE bw_rl_env.zip size=
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```

## Sửa theo bản chấm

1. **Giữ cập nhật tiến trình khi qua cửa chính.** `Assets/BlackwoodManor/Scripts/Interaction/StoryTrigger.cs:31` ghi cờ và đổi giai đoạn trước điều kiện bỏ qua thao tác đóng khóa và phụ đề cửa sập của bản B. Trên slot 2, AutoWalker đi qua tiền sảnh và chuyển từ `EnteredHouse=False`, `Stage0_Gate` sang `EnteredHouse=True`, `Stage1_GroundFloor`. Cửa vẫn mở và chưa khóa. `Temp/Blackwood/map/map_review_play.log:1`.
2. **Bà Peake chỉ thử mở cửa chắn đoạn đường đang đi.** `Assets/BlackwoodManor/Scripts/AI/HousekeeperAI.cs:265` dò theo đoạn từ vị trí hiện tại đến góc NavMesh kế tiếp và xử lý collider vật lý gặp đầu tiên. Cửa chính đóng, chưa khóa được bà mở sau 13,9 giây mô phỏng. Phép thử trong Play giữ cửa bên cạnh và cửa sau vách đóng, rồi mở được cửa chắn đường khi bỏ vách. Ảnh `map_peake_courtyard.png` đã chụp lại và mở kiểm tra sau khi Bà Peake đi ra sân. Đèn pin chiếu vào nhân vật đang giơ tay. HUD ghi Ngày 1/2, Chập tối. `Temp/Blackwood/map/map_review_play.log:3`, `Temp/Blackwood/map/map_review_play.log:9`.
3. **Chạy lại bản Windows cuối và xác minh timers.** Smoke test `peake_map_review_smoke` dùng `Tools/ML/rl/run_train.py:149` với `--minutes 10 --num-envs 1 --time-scale 20 --threads 4` để một tiến trình ghi timers. ML-Agents dùng chung đường dẫn timers theo tên scene khi các tiến trình chạy cùng một bản build, phù hợp với cảnh báo ở lượt chạy song song trước đó. Lượt mới chạy 600,9 giây, đạt 76.000 bước, xuất ONNX thử nghiệm vào `Temp/Blackwood/map/rl_review_out/` và ghi mới `Builds/RLArena/BW_RLArena_Data/ML-Agents/Timers/BW_RLArena_timers.json`, đọc được dưới dạng JSON. Log Player hết lỗi khởi tạo NavMesh và cảnh báo ghi timers. Khi hết giờ, trainer nhận Ctrl+Break (mã `3221225786`), Player ghi ngắt kết nối gRPC rồi dừng, trình chạy trả mã `0`. Đã sửa mô tả lượt cũ tại dòng 76 của báo cáo và `Docs/Blackwood/CHANGELOG.md:282`. Kết quả mới tại `Temp/Blackwood/map/rl_review_out/train_summary.json:2` và `Temp/Blackwood/map/rl_review_results/peake_map_review_smoke/run_logs/Player-0.log:24`.
4. **Xác minh sau sửa.** Đã dừng Play. `read_console` trả 0 lỗi trước khi dừng và sau khi chạy `run_tests` EditMode `Blackwood.Tests` với 122/122 Passed, Failed: 0, Skipped: 0. Đã khôi phục và đối chiếu mã băm Editor PlayerPrefs cùng save slot 2. Font SDF trùng bản đầu lượt sửa, gồm ba file đã có thay đổi từ trước. Hướng dẫn cửa chính cập nhật tại `Docs/Blackwood/HUONG_DAN_CHOI.md:49`.

```text
GATE MAP: PASS  (30/30 mục đạt, 13:39:26)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/MAP_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Editor/BlackwoodVillaConverter.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Scenes/BW_Main.unity
  [PASS] có thay đổi: Assets/BlackwoodManor/Scenes/BW_RLArena.unity
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/MAP_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] có file: Temp/Blackwood/kaggle/bw_rl_env.zip
  [PASS] có file: Builds/RLArenaLinux/BW_RLArena.x86_64
  [PASS] ảnh Temp/Blackwood/map/*.png ≥ 5
  [PASS] ảnh chụp mới trong vòng: map_top_before.png
  [PASS] ảnh chụp mới trong vòng: map_top_after.png
  [PASS] ảnh chụp mới trong vòng: map_boundary.png
  [PASS] ảnh chụp mới trong vòng: map_peake_courtyard.png
  [PASS] ảnh chụp mới trong vòng: map_rl_arena.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/MAP_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: MAP AREA before=
  [PASS] báo cáo có mục/chữ: after=
  [PASS] báo cáo có mục/chữ: PEAKE COURTYARD OK
  [PASS] báo cáo có mục/chữ: PEAKE HALE BLOCKED OK
  [PASS] báo cáo có mục/chữ: PLAYTEST
  [PASS] báo cáo có mục/chữ: KAGGLE PACKAGE bw_rl_env.zip size=
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```
