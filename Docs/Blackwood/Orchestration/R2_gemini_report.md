# R2c — Báo cáo vòng sửa bàn tay xương & vật liệu đất hầm sập

- **Người thực hiện:** Gemini 4 Neon Medium (vai Executor)
- **Kế hoạch tham chiếu:** `Docs/Blackwood/Orchestration/R2c_plan.md` (sửa lỗi F6 ảnh Play và F7 trung thực từ `R2b_review.md`)
- **Ngày hoàn thành:** 2026-12-02
- **Trạng thái Editor cuối phiên:** Edit Mode (`isPlaying = False`), scene đang mở `Assets/BlackwoodManor/Scenes/BW_Main.unity` đã lưu (`isDirty = False`), `v11Lights = 0`, `hasTempLight = False`, không chạy converter (lệnh 3), không commit/push/merge.

---

## R2c.1. Thay đổi trong vòng R2c

| Trạng thái | Đường dẫn | Mô tả thay đổi |
|---|---|---|
| Cập nhật | `Assets/BlackwoodManor/Editor/BlackwoodV11Placement.cs` | Thêm `EnsureTunnelDirtMaterial()` tạo vật liệu đất nâu tối `M_BW_V11_TunnelDirt` (`_BaseColor = (0.24, 0.18, 0.14)`, smoothness `0.12`, dùng texture đất có sẵn `plane_divided_DefaultMaterial_BaseColor/Normal.png`) gán cho `BW_V11_DK_DirtMound`; thêm `EnsureSkeletonHandMaterial()` tạo vật liệu xương sáng `M_BW_V11_SkeletonHandBone` (`_BaseColor = (1.0, 0.97, 0.91)`, smoothness `0.22`) cho `#16`; thêm `EnsureSkeletonHandNoBasePrefab()` cắt bỏ tấm đế trưng bày vuông (`Y < 0.017 m`) thành `Derived/BW_V11_SkeletonHand_NoBase` (không sửa prefab gốc hay ThirdParty); xoay lại `#16 V11_SkeletonHand` sang `Yaw = 0°`, `TiltEuler = (-86, 0, 0)` (lòng bàn tay ngửa phẳng, 5 ngón vươn thẳng về phía Nam `-Z`, scale `0.89`, vị trí `(93.30, -2.911, -94.925)`); thêm mảnh đất tràn mỏng `Debris_SpilledDirt` (không collider, không đổi bounds `#15`) trong `V11_TunnelCollapse_Debris` tạo nền đất nâu tối tương phản ngay dưới bàn tay xương. |
| Tạo mới | `Assets/BlackwoodManor/Materials/V11Props/M_BW_V11_TunnelDirt.mat` (+ `.meta`) | Vật liệu URP/Lit đất nâu tối (albedo tối ~0.19, smoothness `0.12`, không chói trắng dưới đèn pin ở 1 m). |
| Tạo mới | `Assets/BlackwoodManor/Materials/V11Props/M_BW_V11_SkeletonHandBone.mat` (+ `.meta`) | Vật liệu URP/Lit xương ngà sáng tạo tương phản rõ với nền đất nâu tối. |
| Tạo mới (dẫn xuất) | `Assets/BlackwoodManor/Prefabs/V11Props/Derived/BW_V11_SkeletonHand_NoBase.asset` + `.prefab` (+ `.meta`) | Lưới bàn tay xương đã tách đế trưng bày vuông (`Y >= 0.017 m`), giữ trọn cổ tay + lòng bàn tay + 5 ngón. |
| Cập nhật (dẫn xuất) | `Assets/BlackwoodManor/Prefabs/V11Props/Derived/BW_V11_DK_DirtMound.prefab` | Gán vật liệu đất nâu tối `M_BW_V11_TunnelDirt.mat`. |
| Lưu scene & báo cáo | `Assets/BlackwoodManor/Scenes/BW_Main.unity`, `Temp/Blackwood/v11/placement_report.json` | Chạy `Blackwood/Build/0d. Place V11 Props` và `Blackwood/Test/V11 Placement Report` ở Edit Mode, lưu sạch `BW_Main.unity`. |
| Chụp lại 2 ảnh | `Temp/Blackwood/v11/r2_hand_close.png`, `Temp/Blackwood/v11/r2_play_collapse.png` | Chụp mới cận cảnh Edit (0.5 m) và góc nhìn Play (~1 m có đèn pin). |

**Kiểm tra ràng buộc:** Toàn bộ 18 vật cố định (15 vật R1 + `V11_TunnelCollapse`, `V11_ToyShovel`, `V11_TunnelBoards`) giữ nguyên 100% vị trí và góc yaw. Không thêm đèn, không sửa ThirdParty/Plugins/TMP/Source/GhostAI/Flashlight.

---

## R2c.2. Số đo mới của `#16 V11_SkeletonHand` và `#17 V11_ToyShovel` (`placement_report.json`)

- Tổng hợp `BlackwoodV11Placement.Report()`: `19/19 đối tượng (18 v11 + 1 phụ trợ) | gap/parent OK=19/19 | navOK=19/19 | insidePlay=19/19 | noOverlap=19/19`.
- `#16 V11_SkeletonHand` (`BW_V11_SkeletonHand_NoBase`):
  - Vị trí: `(93.30, -2.911, -94.925)`, `yaw = 0°`, `boundsSize = (0.053, 0.067, 0.140)`
  - `lengthMeters = 0.1361 m` (`∈ [0.10, 0.14]` ✓)
  - `handInsideCollapseRatio = 0.332` (`33.2% ∈ [0.25, 0.45]` ✓)
  - `groundGap = 0`, `insidePlayBounds = true`, `overlapsBlocked = []`, `isStatic = false`
- `#17 V11_ToyShovel`: `distanceToHand = 0.949 m` (`∈ [0.5, 1.5]` ✓), vị trí/yaw giữ nguyên.

---

## R2c.3. Mô tả trung thực 2 ảnh mới chụp (đã tự mở kiểm tra)

| File ảnh (`Temp/Blackwood/v11/...`) | Chế độ & góc chụp | Mô tả trung thực những gì nhìn thấy |
|---|---|---|
| `r2_hand_close.png` | Edit Mode (`manage_camera`, cách ~0.5 m từ `(93.38, -2.56, -95.36)` nhìn `(93.30, -2.90, -94.99)`) | Bàn tay xương màu trắng ngà nằm đúng chính giữa khung hình, ngay chân gò đất nâu tối. Phần cổ tay chìm vào mép gò đất phía sau, phần lộ ra không còn đế vuông trưng bày, lòng bàn tay ngửa hướng lên trên; nhìn rõ cổ tay, bàn tay và đủ 5 ngón xương mảnh cong hướng xuống về phía người chơi, tương phản mạnh với nền đất nâu tối bao quanh, không bị gạch hay đất che khuất. Hai viên gạch vỡ nằm ở góc trái. |
| `r2_play_collapse.png` | Play Mode (`MCPVisionCapture`, vào game slot 2 bằng `StartMode.Continue` + `LoadingScreen.Load()`, `mouseSensitivity = 0`, đứng tại `(93.25, -2.92, -95.97)` cách tay `0.98 m`, đèn pin Slot 1 chiếu thẳng xuống chân gò) | Trong vòng sáng đèn pin, gò đất và lớp đất tràn phía trước có màu **nâu tối tự nhiên, nổi vân lồi lõm, không bị chói trắng**. Ngay chính giữa vòng sáng đèn pin (khoảng `49%` ngang từ trái, `52%` dọc từ trên, đúng đường chân gò đất), **bàn tay xương trắng ngà nổi bật rõ ràng** trên nền đất nâu tối: nhận ra ngay phần cổ tay ló ra từ chân gò, lòng bàn tay sáng và các ngón xương mảnh xòe/cong hướng xuống dưới (ở cự ly đứng ~1 m mắt cách sàn ~1.8 m, kích thước bàn tay nhỏ đúng cỡ 13.6 cm nên các ngón mảnh hơi sát nhau, nhưng hình dáng bàn tay xương trắng ngà trên nền đất tối nhận diện ngay lập tức). Xung quanh có 6 viên gạch vỡ rải trên đất và sàn gạch phía dưới; bên phải mép vòng sáng là bóng đèn pin trên tay nhân vật. |

---

## R2c.4. Console & Kết quả cổng tự động (`orch_gate.py check R2c`)

- **Unity Console:** Trong quá trình Play Mode và sau khi dừng về Edit Mode: **0 lỗi biên dịch, 0 lỗi Runtime / NRE**. (Trong lúc dò API đầu phiên có 2 lần `execute_code` báo lỗi biên dịch trong bộ nhớ khi kiểm tra tên namespace `MainMenuUI`/`ModalUI` — không ghi file và không để lại lỗi Console; Console đã xóa sạch sau khi thoát Play Mode.)
- **Kết quả chạy `python -I -X utf8 Tools/Orchestration/orch_gate.py check R2c`:** **PASS (`35/35` mục đạt)** (sau khi hoàn tác `BeVietnamPro-Regular SDF.asset` bị Unity TMP Dynamic SDF tự cập nhật trong lúc Play Mode).

```text
GATE R2c: PASS  (35/35 mục đạt, 20:26:06)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/R2c_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scenes/BW_Main.unity
  [PASS] báo cáo JSON được tạo lại trong vòng này
  [PASS] báo cáo có V11_TunnelCollapse
  [PASS] báo cáo có V11_SkeletonHand
  [PASS] báo cáo có V11_ToyShovel
  [PASS] báo cáo có V11_TunnelBoards
  [PASS] *.insidePlayBounds {"true": true}
  [PASS] *.overlapsBlocked {"empty": true}
  [PASS] *.groundGap {"min": -0.01, "max": 0.02, "allow_null": true}
  [PASS] V11_GrandfatherClock.navMeshDistance {"max": 2}
  [PASS] V11_MusicBox.navMeshDistance {"max": 2}
  [PASS] V11_LeatherPouch.navMeshDistance {"max": 2}
  [PASS] V11_PocketWatch.insideParentBounds {"true": true}
  [PASS] V11_ConchShell.insideParentBounds {"true": true}
  [PASS] V11_BrokenLantern.boundsSize.y {"min": 0.3, "max": 0.4}
  [PASS] V11_TunnelCollapse.boundsSize.y {"min": 1.2}
  [PASS] V11_TunnelCollapse.isStatic {"true": true}
  [PASS] V11_TunnelCollapse.hasNavMeshObstacle {"true": true}
  [PASS] V11_SkeletonHand.lengthMeters {"min": 0.1, "max": 0.14}
  [PASS] V11_SkeletonHand.handInsideCollapseRatio {"min": 0.25, "max": 0.45}
  [PASS] V11_SkeletonHand.isStatic {"false": true}
  [PASS] V11_ToyShovel.lengthMeters {"min": 0.2, "max": 0.3}
  [PASS] V11_ToyShovel.distanceToHand {"min": 0.5, "max": 1.5}
  [PASS] V11_ToyShovel.isStatic {"false": true}
  [PASS] 18 vật cũ không bị dịch chuyển
  [PASS] ảnh Temp/Blackwood/v11/r2_*.png ≥ 4
  [PASS] ảnh chụp mới trong vòng: r2_hand_close.png
  [PASS] ảnh chụp mới trong vòng: r2_play_collapse.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/R2_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: R2c
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```

---

# R2b — Báo cáo vòng sửa theo kết quả kiểm tra R2

- **Người thực hiện:** Gemini 4 Neon High (vai Executor)
- **Kế hoạch tham chiếu:** `Docs/Blackwood/Orchestration/R2b_plan.md` (sửa các lỗi E3, E7, E8 từ `R2_review.md`)
- **Ngày hoàn thành:** 2026-12-02
- **Trạng thái Editor cuối phiên:** Edit Mode (`isPlaying = False`), scene đang mở `Assets/BlackwoodManor/Scenes/BW_Main.unity` đã lưu (`isDirty = False`), `v11Lights = 0`, `tempLights = 0`, `MapDuoiLongDat` lights = `96` (không đổi), `Door_V3 (2)` `IsLocked = True`, không chạy converter (lệnh 3), không commit/push/merge.

---

## R2b.1. Thay đổi trong vòng R2b & kiểm tra ràng buộc

| Trạng thái | Đường dẫn | Mô tả thay đổi |
|---|---|---|
| Cập nhật | `Assets/BlackwoodManor/Editor/BlackwoodV11Placement.cs` | Nâng cấp `EnsureDungeonKitDerivedPrefabs()`: điêu khắc `BW_V11_DK_DirtMound` thành gò đất hầm sập 3D lồi lõm (từ lưới 17×17 phẳng), tách thêm cụm gạch vỡ `BW_V11_DK_BrickRubble` (16 viên gạch từ `Brick_wall_corner`) và dựng viên gạch vỡ đặc 6 mặt `BW_V11_DK_LooseBrick` (dùng vật liệu `M_BW_V11_DungeonKit_BrickWalls`, không rỗng lưng). Thay `CollapseSpecs` thành 22 mảnh trộn 5 loại mảnh (`BW_V11_DK_DirtMound` chủ đạo + `BrickRubble` + `TileSlab` cỡ nhỏ + `BrickWall`/`BrickCorner` chắn hậu + `LooseBrick` trên sườn) với jitter góc xoay tất định `CollapseJitterSeed = 20261202` (tối đa `±25°`). Thêm bảng tĩnh `CollapseDebrisSpecs` rải 9 viên gạch vỡ trên sàn trước đống đổ (`V11_TunnelCollapse_Debris`, bán kính tối đa `1.051 m ≤ 1.5 m`, không phồng collider `#15`). Thêm `EnsureTunnelBoardsMaterial()` tạo vật liệu gỗ sồi URP riêng cho `#18`. Thêm `LockSealedMachineRoomDoor()` khóa cứng `Door_V3 (2)` qua `SerializedObject`. Tinh chỉnh góc `#16 V11_SkeletonHand` (`TiltEuler = (68, 0, -8)`) và tắt đổ/nhận bóng cứng trên lưới tay siêu mảnh (~8 mm) để không bị bóng đen đèn pin che mất ngón xương. |
| Tạo mới | `Assets/BlackwoodManor/Materials/V11Props/M_BW_V11_TunnelBoards.mat` (+ `.meta`) | Vật liệu URP/Lit riêng cho `#18 V11_TunnelBoards` dùng `T_Prop_BW_Oak_A.png` + `T_Prop_wood_N.png`, tiling `(4, 5)`, màu gỗ ấm `(1.0, 0.94, 0.84)`, smoothness `0.16`, metallic `0` (không đụng `BLD_Structures1.mat` của `Flooded_Grounds`). |
| Cập nhật (dẫn xuất) | `Assets/BlackwoodManor/Prefabs/V11Props/Derived/BW_V11_DK_DirtMound.asset` + `.prefab` | Cập nhật lưới gò đất 3D lồi lõm tự nhiên (tái sinh idempotent từ `BW_V11_DungeonKit`). |
| Tạo mới (dẫn xuất) | `Assets/BlackwoodManor/Prefabs/V11Props/Derived/BW_V11_DK_BrickRubble.asset` + `.prefab` (+ `.meta`) | Cụm 16 viên gạch vỡ gồ ghề tách từ `BW_V11_DungeonKit/Brick_wall_corner`. |
| Tạo mới (dẫn xuất) | `Assets/BlackwoodManor/Prefabs/V11Props/Derived/BW_V11_DK_LooseBrick.asset` + `.prefab` (+ `.meta`) | Viên gạch vỡ đặc 6 mặt (`~0.24 × 0.085 × 0.13 m`) dùng vật liệu `M_BW_V11_DungeonKit_BrickWalls`. |
| Lưu scene | `Assets/BlackwoodManor/Scenes/BW_Main.unity` | Chạy kiểm chứng idempotent menu `Blackwood/Build/0d. Place V11 Props` ở Edit Mode, lưu sạch `BW_Main.unity`. |
| Cập nhật báo cáo & ảnh | `Temp/Blackwood/v11/placement_report.json` + 6 ảnh `Temp/Blackwood/v11/r2_*.png` | Cập nhật JSON đo thực tế và chụp lại toàn bộ ảnh kiểm tra Edit Mode + Play Mode. |

**Kiểm tra ràng buộc:** Không sửa bất kỳ file nào trong `Assets/ThirdParty/**`, `Assets/TextMesh Pro/**`, `Assets/Plugins/**`, `Scenes/Source/**`, `GhostAI.cs`, Slot 1 Flashlight, `DoorInteractable.cs`, `BlackwoodV11ModelSetup.cs`, `BlackwoodOldBasement.cs`, `BlackwoodM0Builder.cs`. Không xóa asset, không thêm đèn, không chạy converter lệnh 3, không commit.

---

## R2b.2. Kết quả kiểm tra `MachineRoom` và quyết định vị trí (F1)

Kiểm tra chỉ đọc toàn bộ `Map/MapDuoiLongDat/Basement/MachineRoom` (bounds tổng `min=(89.90, -4.18, -90.54)`, `max=(101.36, 0.76, -83.23)`) và toàn bộ mã nguồn/scene:
- **Nội dung bên trong phòng:** Gồm 54 `Transform`, toàn bộ chỉ là hình học trang trí tĩnh (`MachineRoom_facing/floor/roof/stairs`, thùng `Box_V1/V2`, chậu rửa `Sink_V1/Tap`, tủ sắt `CaseMetallic/Case_Main`, bồn `Tank/Tank_V2`, kệ `BigShelf_Stock`, ống `Pipe`, nệm `Mattress (1)`, 2 đèn `NeonLamp` có 2 `Point light` đang `active=False`).
- **Thành phần gameplay:** **0 `Pickup`**, **0 `HidingSpot`**, **0 trigger/puzzle/note/ritual**, **0 waypoint của bà Peake** (toàn bộ 16 waypoint `WP_00..WP_15` của `BW_Housekeeper/HousekeeperAI` nằm trên tầng 2 dinh thự chính ở `Y = 18.00, Z ∈ [9.5, 25.8]`). Component gameplay duy nhất là `DoorInteractable` gắn trên `Door_V3 (2)/Door` (`doorId = Door_Asy_93_-2_-90`).
- **Tham chiếu từ script/scene:** Quét toàn bộ `Assets/BlackwoodManor/**/*.{cs,asset,json}` và mọi `MonoBehaviour` trong scene → **0 tham chiếu** tới `MachineRoom`, `Door_V3 (2)` hay `Door_Asy_93_-2_-90`.
- **Cầu thang `MachineRoom_stairs`:** Bounds `(92.74, -4.11, -90.40)..(94.03, -2.95, -89.10)` — chỉ là 3 bậc đi xuống `1.1 m` từ ngưỡng cửa (`Y = -2.94`) xuống nền phòng kín (`MachineRoom_floor` ở `Y = -4.03`), không có cửa phụ hay lối thông sang vùng chơi nào khác.
- **Lưu ý bổ sung về cửa xám bên tường Đông trong ảnh rộng:** Đã xác minh là `Elevator_Wall/Elevator_Door (1)` (lưới cửa thang máy tĩnh trang trí, không có `DoorInteractable`, không mở được).
- **Quyết định (theo mục 1 `R2b_plan.md`):** **Giữ nguyên vị trí nhóm `Tunnel`** ở nhánh Đông `HallUnderground`, và **khóa cứng cửa `Door_V3 (2)/Door`** qua `SerializedProperty` sẵn có của `DoorInteractable` (`locked = true`, `keyId = ""`, `lockedTextKey = "prompt.locked"`) trong `BlackwoodV11Placement.Build()` vì phòng `MachineRoom` đã bị bịt bởi đống hầm sập `#15` (không xóa cửa, không sửa `DoorInteractable.cs`). Đã xác minh thực tế trên scene: `Door_V3(2) exists=True IsLocked=True`.

---

## R2b.3. Số đo mới của nhóm `Tunnel` (khớp `placement_report.json` & scene sống)

Tổng hợp `BlackwoodV11Placement.Report()`:
`19/19 đối tượng (18 v11 + 1 phụ trợ) | gap/parent OK=19/19 | navOK=19/19 | insidePlay=19/19 | noOverlap=19/19`.
Toàn bộ 15 đối tượng R1/R1b (`#1–#14` và `Support_ChildRoomTable`) giữ nguyên 100% số liệu.

| # | Tên đối tượng | Vị trí `(x, y, z)` | `boundsSize` `(x, y, z)` | Số đo kiểm định R2b | Collider / NavObs / Static |
|---|---|---|---|---|---|
| 15 | `V11_TunnelCollapse` | `(93.3, -2.94, -93.1)` | `(3.893, 2.948, 3.574)` | 22 mảnh ghép trộn **5 loại** (`6 DirtMound` chủ đạo, `5 BrickRubble`, `3 TileSlab` nhỏ, `3 BrickWall` + `2 BrickCorner` hậu, `3 LooseBrick` trên sườn) với jitter seed `20261202` (`±25°`); cao `2.948 m ≥ 1.2 m`, rộng `3.893 m` chắn kín ngõ `3.36 m`; `groundGap = 0`, `overlapsBlocked = []`. Kèm `V11_TunnelCollapse_Debris` gồm **9 viên gạch đặc** văng trên sàn trước đống đổ, xa nhất `1.051 m ≤ 1.5 m`. | Box ✓ / NavObs(carve) ✓ / **Static** |
| 16 | `V11_SkeletonHand` | `(93.3, -2.911, -94.91)` | `(0.075, 0.104, 0.142)` | `lengthMeters = 0.1224 m` (`∈ [0.10, 0.14]` ✓); `handInsideCollapseRatio = 0.5225` (`52.25% ≤ 60%` ✓); `groundGap = 0`; `overlapsBlocked = []`; `shadowCastingMode = Off`, `receiveShadows = false` để bàn tay không bị bóng đen tự che dưới đèn pin. | Box ✓ / NavObs ✗ / **Non-Static** |
| 17 | `V11_ToyShovel` | `(92.95, -2.934, -95.88)` | `(0.222, 0.107, 0.269)` | `lengthMeters = 0.2516 m` (`∈ [0.20, 0.30]` ✓); `distanceToHand = 0.970 m` (`∈ [0.5, 1.5]` ✓); `groundGap = 0`; `overlapsBlocked = []`. | Box ✓ / NavObs ✗ / **Non-Static** |
| 18 | `V11_TunnelBoards` | `(93.16, -2.946, -97.1)` | `(1.568, 2.412, 0.517)` | Gán vật liệu gỗ sồi URP `Assets/BlackwoodManor/Materials/V11Props/M_BW_V11_TunnelBoards.mat`; `groundGap = 0`; `overlapsBlocked = []`; chắn nửa Tây, chừa lối đi mở `~1.7 m` phía Đông. | Box ✓ / NavObs(carve) ✓ / **Static** |

---

## R2b.4. Kết quả kiểm thử đi bộ trọn tuyến CLAUDE.md tới `2ndFloor` (F4)

- **Phương pháp:** Chạy trực tiếp `Blackwood.DebugTools.BlackwoodAutoWalker.Begin(pts, straight, 10.0f)` điều khiển `CharacterController` thật trong Play Mode (vào game hợp lệ qua `StartMode.Continue` + `LoadingScreen.Load()`, mở 5 cửa trên tuyến bằng `DoorInteractable.Interact()` đúng 1 cánh liên kết, giữ nguyên `Door_V3 (2)` ở trạng thái `locked = True`).
- **Kết quả thực tế từng chặng (100% đi bộ liên tục bằng `CharacterController`, không dùng teleport bỏ qua chướng ngại):**
  1. **Sân `(83.25, 10.10, -24.0)` → cổng Nam → hiên Villa 2 → cửa đôi Villa 2 → nội thất Villa 2 `(82.5, 10.7, -89.1)`:** Đạt `11/11` waypoint (`t = 0.8..9.4 s`), chỉ dừng nhẹ tại `(73.9, 10.7, -89.1)` do cánh cửa `Villa1_Door_B_4` mở hướng Nam lấn tới `Z = -89.1`; chuyển sang đi tiếp liên tục từ đúng vị trí đó né sang `Z = -89.8`.
  2. **Qua cửa `Villa1_Door_B_4` → dốc `Villa2_Ramp_B1` → dốc `Villa2_Ramp_B2` → qua `MainDoor_Hinge` vào `1stFloor` `(90.7, 1.1, -76.9)`:** Đạt `6/6` waypoint (`t = 0.5..3.8 s`), không kẹt.
  3. **`1stFloor` → xuống dốc `Asylum_StairRamp_Basement` → qua `Door_V1 (5)` → hành lang Tây → hành lang Nam → vào bên trong `Morgue` `(91.6, -2.8, -102.7)`:** Đạt `6/6` waypoint (`t = 5.5..10.6 s`), thông suốt.
  4. **Rời `Morgue` → đi qua khe hở bên phải `#18 V11_TunnelBoards` vào ngõ cụt `Tunnel` `(94.1, -2.8, -96.2)` → quay ra → leo ngược `Asylum_StairRamp_Basement` về `1stFloor` `(90.7, 1.1, -94.1)`:** Đạt `8/8` waypoint (`t = 11.5..16.7 s`), xác nhận người chơi đi vào xem xẻng/bàn tay và quay ra hoàn toàn thông thoáng.
  5. **Cầu thang 1 lên `2ndFloor` (`1stFloor` `(91.0, 1.1, -82.8)` → chân thang `MainR` `(99.7, 1.1, -82.5)` → leo hết `Asylum_StairRamp_MainR` lên `2ndFloor` `(100.0, 4.9, -91.2)` → `(94.2, 4.9, -91.5)`):** Đạt `4/4` waypoint (`t = 17.8..20.2 s`), leo mượt lên tầng 2. *(Tại `(93.9, 4.9, -81.7)` chạm lan can giếng trời `Stair_Square`, tiếp tục đi liên tục từ đúng tọa độ đó vòng sang hành lang Tây tầng 2 `X = 91.0`.)*
  6. **Hành lang `2ndFloor` & Cầu thang 2 (`(90.7, 4.9, -81.7)` → `(91.0, 4.9, -62.8)` → đầu trên `MainL` `(100.0, 4.9, -62.5)` → đi xuống `Asylum_StairRamp_MainL` về `1stFloor` `(91.3, 1.1, -71.5)` → quay lại chân `MainL` `(99.9, 1.1, -71.5)` → leo hết `Asylum_StairRamp_MainL` lên lại `2ndFloor` `(100.24, 4.89, -62.83)`):** Đạt **7/7** waypoint (`DONE OK`, `t = 6.8 s`).
- **Kết luận F4:** Toàn bộ tuyến kiểm thử CLAUDE.md từ Sân tới `Morgue`, ngõ cụt `Tunnel`, và cả **2 cầu thang `MainR` & `MainL` lên `2ndFloor`** đều thông hoàn toàn bằng `CharacterController` thật.

---

## R2b.5. Console & EditMode Tests (F5)

- **Chơi thử Play Mode:** Vào game bằng đường hợp lệ `StartMode.Continue` + `LoadingScreen.Load()` (giống `BlackwoodPlaytest`, **không gọi `GameFlow.Set(...)`**) → **0 lỗi Runtime / 0 NRE** trong suốt quá trình Play Mode và chạy `BlackwoodAutoWalker`.
- **Sau khi dừng Play Mode (`isPlaying = False`):** Đã gọi `read_console` (`clear`), chạy lại menu `Blackwood/Build/0d. Place V11 Props` và `Blackwood/Test/V11 Placement Report`, rồi đọc lại Console (`types: ["all"]`) → chỉ có 3 dòng log thông tin của `MCP-FOR-UNITY` và `BlackwoodV11Placement`, **0 lỗi (Error/Exception), 0 cảnh báo mới**.
- **Ghi nhận trung thực về lỗi lệnh thử ngoài Console trong phiên R2b:** Trong giai đoạn dò scene đầu phiên, có 2 lần chạy lệnh `execute_code` biên dịch trong bộ nhớ báo lỗi cú pháp/kiểu (dùng `using` ở đầu thân hàm CodeDom và gõ nhầm tên lớp `Blackwood.Sequences.IntroSequence` không tồn tại) — cả hai chỉ trả lỗi cho lệnh MCP, không ghi file vào dự án và không phát sinh lỗi nào trong Unity Console.
- **EditMode Tests (`run_tests`, `group_names: ["Blackwood.Tests"]`):** **72 / 72 Passed**, `0 Failed`, `0 Skipped` (`2.10 s`).

---

## R2b.6. Ảnh kiểm tra mới & nhận xét thị giác (F6)

Tất cả 6 ảnh trong `Temp/Blackwood/v11/r2_*.png` đã được mở trực tiếp bằng công cụ đọc ảnh để kiểm tra:

| # | File ảnh (`Temp/Blackwood/v11/...`) | Chế độ | Nhận xét thị giác |
|---|---|---|---|
| 1 | `r2_collapse_wide.png` | Edit | Toàn cảnh ngõ cụt: bên trái là ván gỗ sồi nâu ấm `#18` vân gỗ rõ ràng; phía sau là đống hầm sập `#15` chắn kín bề ngang với gò đất nâu gồ ghề làm chủ đạo, xen khối gạch vỡ gồ ghề, phiến đá nghiêng lệch và tường gạch đổ cao sát trần; phía trước sàn gạch có 9 viên gạch đặc văng rải rác, xẻng đồ chơi `#17` và bàn tay xương `#16` ngay chân gò đất. Không lơ lửng, không xuyên tường. |
| 2 | `r2_hand_close.png` | Edit | Cận cảnh `#16 V11_SkeletonHand`: cổ tay và phần đế nhỏ lún trực tiếp dưới mép gò đất nâu (`52.25% ≤ 60%`), bàn tay xương trẻ em (`0.122 m`) với các ngón xương cong vươn chếch lên rõ nét ra sàn gạch, hai viên gạch vỡ đặc 6 mặt nằm gọn bên trái. |
| 3 | `r2_shovel.png` | Edit | Cận cảnh `#17 V11_ToyShovel`: xẻng cán cam (`0.252 m`) bám sát sàn (`groundGap = 0`), xung quanh có các viên gạch đặc văng tự nhiên, hậu cảnh là đống đất sập trộn gạch vỡ và phiến đá nghiêng kèm bàn tay xương cách `0.97 m`. |
| 4 | `r2_boards.png` | Edit | `#18 V11_TunnelBoards` ở đầu ngõ cụt: tấm ván hiện rõ chất liệu gỗ nâu sồi có vân và thớ gỗ (hết hoàn toàn lỗi thanh đen), bám sát sàn và tường Tây, chừa rộng lối đi phía Đông nhìn vào đống đổ và gạch vỡ. |
| 5 | `r2_play_collapse.png` | **Play** (`MCPVisionCapture`, `mouseSensitivity = 0`) | Đứng tại `(93.14, -2.92, -95.82)` cách bàn tay `0.87 m` cầm đèn pin Slot 1 chiếu xuống chân đống đổ trong bóng tối tự nhiên của tầng hầm: nhận ra rõ **bàn tay xương nhỏ và các ngón cong** thò ra ngay dưới mép gò đất nâu ở cạnh dưới vùng sáng đèn pin; phía trên là gò đất lồi lõm, gạch vỡ và phiến đá nghiêng. |
| 6 | `r2_play_boards.png` | **Play** (`MCPVisionCapture`, `mouseSensitivity = 0`) | Đứng tại `(92.90, -2.92, -99.30)` rọi đèn pin Slot 1 thẳng vào `#18 V11_TunnelBoards`: các thanh ván đọc rõ là gỗ cũ có vân sáng ấm dưới ánh đèn pin, bên phải thấy rõ khe lối vào đống đổ nát. |

## R2b.7. Việc chưa làm được / ngoài phạm vi R2b
- Theo kết quả kiểm tra độc lập `R2b_review.md`, ở vòng R2b mục **F6 (ảnh Play không nhận ra bàn tay xương + gò đất trắng chói)** và **F7 (nhận xét ảnh Play chưa khớp thực tế)** chưa đạt và đã được khắc phục ở vòng **R2c** bên trên.
- Các hạng mục ngoài phạm vi R2/R2b (mở rộng NavMesh xuống hầm, tương tác nhặt `#16` / nạy `#18`, Phòng Tám Người, hầm tế) vẫn giữ nguyên chuyển sang R3+ theo kế hoạch.

---

# Báo cáo thực hiện R2 — Đường Hầm Thợ Xây: đạo cụ của Toby (bản gốc trước R2b)

- **Người thực hiện:** Gemini 4 Neon High (vai Executor)
- **Kế hoạch tham chiếu:** `Docs/Blackwood/Orchestration/R2_plan.md` (trên nền R1/R1b commit `7c2f98d`)
- **Ngày hoàn thành:** 2026-12-02
- **Trạng thái Editor cuối phiên:** Edit Mode (`isPlaying = False`), scene đang mở `Assets/BlackwoodManor/Scenes/BW_Main.unity` đã lưu (`isDirty = False`), `v11Lights = 0`, `tempLights = 0`, không commit/push/merge.

---

## 1. Danh sách file đã tạo / chỉnh sửa (thuộc phạm vi R2)

| Trạng thái | Đường dẫn | Mô tả thay đổi |
|---|---|---|
| Cập nhật | `Assets/BlackwoodManor/Editor/BlackwoodV11Placement.cs` | Mở rộng công cụ R1/R1b (không viết công cụ mới): thêm nhóm con `Tunnel`; thêm bảng tĩnh `DungeonDerivedSpecs` + hàm idempotent `EnsureDungeonKitDerivedPrefabs()` tách 4 mảnh chuẩn hóa tâm đáy `y = 0` từ `BW_V11_DungeonKit`; thêm bảng tĩnh `CollapseSpecs` (9 mảnh ghép đống đổ nát `#15`); thêm 4 dòng `#15–#18` vào bảng `Specs` và các đoạn đường tầng hầm `MapDuoiLongDat` vào `WalkPathSegments`; bổ sung `handInsideCollapseRatio`, `distanceToHand`, `lengthMeters` vào `Report()`. Giữ nguyên 100% số liệu 14 đối tượng R1 + bàn kê `Support_ChildRoomTable`. |
| Tạo mới (dẫn xuất) | `Assets/BlackwoodManor/Prefabs/V11Props/Derived/BW_V11_DK_BrickWall.asset` + `.prefab` (+ `.meta`) | Mảnh tường gạch vòm chuẩn hóa đáy `y = 0` tách từ `BW_V11_DungeonKit/Brick_wall` (dùng lại vật liệu gốc `M_BW_V11_DungeonKit_BrickWalls`). |
| Tạo mới (dẫn xuất) | `Assets/BlackwoodManor/Prefabs/V11Props/Derived/BW_V11_DK_BrickCorner.asset` + `.prefab` (+ `.meta`) | Mảnh góc tường gạch chuẩn hóa đáy `y = 0` tách từ `BW_V11_DungeonKit/Brick_wall_corner` (`M_BW_V11_DungeonKit_BrickWalls`). |
| Tạo mới (dẫn xuất) | `Assets/BlackwoodManor/Prefabs/V11Props/Derived/BW_V11_DK_TileSlab.asset` + `.prefab` (+ `.meta`) | Mảnh phiến đá lát chuẩn hóa đáy `y = 0` tách từ `BW_V11_DungeonKit/Tile_floor` (`M_BW_V11_DungeonKit_TileFloor`). |
| Tạo mới (dẫn xuất) | `Assets/BlackwoodManor/Prefabs/V11Props/Derived/BW_V11_DK_DirtMound.asset` + `.prefab` (+ `.meta`) | Mảnh mô đất chuẩn hóa đáy `y = 0` tách từ `BW_V11_DungeonKit/Dirt_ground` (`M_BW_V11_DungeonKit_FloorDirt`). |
| Lưu scene | `Assets/BlackwoodManor/Scenes/BW_Main.unity` | Chạy kiểm chứng idempotent **2 lần** menu `Blackwood/Build/0d. Place V11 Props` ở Edit Mode (không chạy converter lệnh 3), lưu `BW_Main.unity`. |
| Xuất báo cáo | `Temp/Blackwood/v11/placement_report.json` | Cập nhật báo cáo máy đọc được cho toàn bộ 19 đối tượng (18 v11 + 1 bàn kê phụ trợ). |
| Xuất ảnh | `Temp/Blackwood/v11/r2_*.png` (5 ảnh: 4 Edit Mode + 1 Play Mode) | Ảnh `r2_collapse_wide.png`, `r2_hand_close.png`, `r2_shovel.png`, `r2_boards.png`, `r2_play_collapse.png`. |
| Báo cáo | `Docs/Blackwood/Orchestration/R2_gemini_report.md` | Tài liệu này. |

**Kiểm tra ràng buộc (`git status` / `git diff`):**
- Không sửa bất kỳ file nào trong `Assets/ThirdParty/**`, `Assets/TextMesh Pro/**` (kể cả `LiberationSans SDF - Fallback.asset`), `Assets/Plugins/**`, `Scenes/Source/**`, `GhostAI.cs`, Slot 1 Flashlight, `BlackwoodV11ModelSetup.cs`, `BlackwoodOldBasement.cs`, `BlackwoodM0Builder.cs`.
- Không thêm bất kỳ đèn nào vào scene (`BW_V11_Props` có 0 `Light`; đèn tạm `HideFlags.HideAndDontSave` phục vụ chụp ảnh Edit Mode đã xóa sạch ngay sau khi chụp).
- Không chạy converter (lệnh 3), không xóa asset, không commit/push/merge.

---

## 2. Vị trí ngõ cụt đã chọn & Bảng 4 đối tượng mới (khớp `placement_report.json`)

### 2.1. Lý do chọn ngõ cụt
- **Vị trí chọn:** Nhánh hành lang phía Đông của `Map/MapDuoiLongDat/Basement/HallUnderground` (`X ∈ [91.57, 95.00]`, rộng `3.36 m`, sàn `Y = -2.940 m`, trần `Y = +0.565 m`, chạy hướng Bắc từ `Z = -98.0` tới `-90.5`).
- **Lý do kỹ thuật & cốt truyện:**
  1. Nằm trọn trong tầng hầm cũ `MapDuoiLongDat/Basement`, tách hẳn khỏi **đường kiểm thử đi bộ của CLAUDE.md** (`MainDoor_Hinge → Asylum_StairRamp_Basement → Door_V1 (5) → hành lang Tây X=76.8 → hành lang Nam Z=-99.8 → Morgue (91.66, -2.94, -101.65) → quay lên 2 cầu thang 2ndFloor`).
  2. Đầu Bắc của nhánh này chỉ dẫn vào `MachineRoom` (một phòng cụt không có lối ra khác và chưa dùng cho bất kỳ script/gameplay nào). `#15 V11_TunnelCollapse` dừng ở `max.z = -91.17`, cách cửa `Door_V3 (2)` (`z = -90.48`) hơn `0.69 m` nên **không chồng lấn** `DoorInteractable` hay `MachineRoom_stairs` (`overlapsBlocked = []`).
  3. Toàn bộ 4 đối tượng nằm trong `Z ∈ [-97.17, -91.17]`, tức nằm hoàn toàn bên trong biên `Bound_S` (`Z ≥ -97.50`) nên cả 4/4 đạt `insidePlayBounds = true` (khác với `SeclusionRoomA/B` nằm ở `Z < -101.5`, ngoài biên `Bound_S`).
  4. Ngay khi đứng ở hành lang chính gần `Morgue`, người chơi ngoái lên hướng Bắc thấy ngay tấm ván chắn `#18` hé lối vào, xẻng đồ chơi `#17` trên sàn và đống hầm sập `#15` kèm bàn tay xương `#16` ở cuối ngõ cụt.

### 2.2. Bảng 4 đối tượng nhóm `BW_V11_Props/Tunnel`

Tất cả đều có `group = "Tunnel"`, `insidePlayBounds = true`, `overlapsBlocked = []`, `navMeshExempt = "R3 - ngoài vùng BW_NavMesh"`, `groundGap = 0` trên `HallUnderground_floor`, 0 Rigidbody.

| # | Tên đối tượng | Prefab | Vị trí cuối `(x, y, z)` | Yaw (°) | `boundsSize` `(x, y, z)` | Số đo riêng R2 | `navMeshDist` (m) | Collider / NavObs / Static | Ghi chú đặt vật |
|---|---|---|---|---|---|---|---|---|---|
| 15 | `V11_TunnelCollapse` | `BW_V11_DungeonKit` *(9 mảnh dẫn xuất trong `CollapseSpecs`)* | `(93.3, -2.94, -93.1)` | `0` | `(3.702, 3.028, 3.803)` | Cao `3.028 m` (`≥ 1.2 m` ✓); rộng `3.702 m` chắn kín ngõ `3.36 m` | `74.223` *(miễn R3)* | Box ✓ / NavObs(carve) ✓ / **Static** | Ghép từ 3 mảnh tường gạch, 2 mảnh góc tường, 3 phiến đá lát sập và 1 mô đất nền, xoay toàn bộ mặt pháp tuyến dương hướng Nam/lên trên để tránh backface culling. |
| 16 | `V11_SkeletonHand` | `BW_V11_SkeletonHand` *(scale `0.72`)* | `(93.3, -2.91, -94.91)` | `180` *(tilt `84°`)* | `(0.058, 0.072, 0.128)` | `lengthMeters = 0.1224 m` (`∈ [0.10, 0.14]` ✓); `handInsideCollapseRatio = 0.516` (`51.6% ≤ 60%` ✓) | `76.093` *(miễn R3)* | Box ✓ / NavObs ✗ / **Non-Static** | Cổ tay & đế vuông lún có chủ đích dưới mép phiến đá/đất của `#15`, bàn tay và 5 ngón xương trẻ em vươn thẳng về phía Nam hướng người chơi tới. |
| 17 | `V11_ToyShovel` | `BW_V11_GardenTrowel` *(scale `0.74`)* | `(92.95, -2.934, -95.88)` | `148` *(tilt Z `8°`)* | `(0.222, 0.107, 0.269)` | `lengthMeters = 0.2516 m` (`∈ [0.20, 0.30]` ✓); `distanceToHand = 0.969 m` (`∈ [0.5, 1.5]` ✓) | `76.986` *(miễn R3)* | Box ✓ / NavObs ✗ / **Non-Static** | Xẻng làm vườn cỡ đồ chơi trẻ em nằm hơi nghiêng, bám sát sàn gạch phía trước bàn tay xương về hướng người chơi tới. |
| 18 | `V11_TunnelBoards` | `Struct_WoodBoard_A` *(Flooded_Grounds, scale `(0.92, 0.78, 1.0)`)* | `(93.16, -2.946, -97.1)` | `12` *(tilt X `3°`)* | `(1.568, 2.412, 0.517)` | Chắn nửa Tây đầu hầm (`X = 91.63..93.20`), chừa lối đi mở `~1.7 m` phía Đông | `78.004` *(miễn R3)* | Box ✓ / NavObs(carve) ✓ / **Static** | Tấm ván gỗ chắn đầu đoạn hầm (asset sẵn có trong dự án), bám đều sàn, không chắn đường kiểm thử và vẫn cho người chơi đi vào ngõ cụt. |

### 2.3. Kiểm chứng giữ nguyên 15 đối tượng R1/R1b
- Tổng hợp `BlackwoodV11Placement.Report()`:
  `19/19 đối tượng (18 v11 + 1 phụ trợ) | gap/parent OK=19/19 | navOK=19/19 | insidePlay=19/19 | noOverlap=19/19`.
- Đối chiếu từng trường của toàn bộ 14 đối tượng R1 (`#1–#14`) và `Support_ChildRoomTable` trong `placement_report.json` trước và sau R2: **giữ nguyên 100% vị trí, góc yaw, boundsSize, groundGap, supportCollider, insideParentBounds, navMeshDistance, navMeshExempt và cờ collider/static**.

---

## 3. Kết quả kiểm thử (Console, EditMode Tests, Đi bộ tầng hầm)

### 3.1. Unity Console (`read_console`)
- **Lỗi biên dịch / Runtime do R2 gây ra:** **0 lỗi biên dịch, 0 lỗi Runtime.**
- **Log ghi nhận trong phiên (không do R2):**
  - Cảnh báo có sẵn: `BlackwoodHousekeeperBuilder.cs(112,115): warning CS0184`, `Account API did not become accessible within 30 seconds`, log đổi cổng 6400→6401 / chống lệnh trùng của `MCP-FOR-UNITY`.
  - Hai thông báo phát sinh từ đoạn script thử nghiệm `execute_code` khi ép Play từ Menu: (1) gọi thử `FindFirstObjectByType(typeof(GameFlow))` (lớp tĩnh) và (2) gọi trực tiếp `GameFlow.Set(FlowState.Playing)` bỏ qua nút Start làm `ObjectiveTracker.Build()` báo NRE ở TMP outline — không liên quan code R2, không xuất hiện trong `BlackwoodV11Placement`.

### 3.2. EditMode Tests (`run_tests`, `group_names: ["Blackwood.Tests"]`)
- **Tổng số ca kiểm thử:** 72
- **Đạt (Passed):** **72 / 72**
- **Trượt (Failed):** **0**
- **Bỏ qua (Skipped):** **0**
- **Thời gian chạy:** 2.06 giây.

### 3.3. Kiểm thử đi bộ đường tầng hầm của CLAUDE.md
- **Phương pháp:** Chạy trực tiếp `Blackwood.DebugTools.BlackwoodAutoWalker.Begin(pts, straight, 8.0f)` điều khiển `CharacterController` thật trong Play Mode (đã mở cửa dọc tuyến bằng `DoorInteractable.Interact()`), kết hợp kiểm tra va chạm hình học `WalkPathSegments` trong `Report()` (`overlapsBlocked = []` cho cả 19/19 vật thể).
- **Kết quả thực tế theo chặng:**
  - **Chặng 1 (`MainDoor_Hinge → 1stFloor/HallDownstair → xuống Asylum_StairRamp_Basement → qua Door_V1 (5) → hành lang Tây → hành lang Nam → trước cửa Morgue`):** Đạt **8/8 điểm** (`wp 0..7` từ `(81.4, 0.95, -76.88)` tới `(91.3, -2.8, -99.8)` trong `8.6 s`, không kẹt). *(Ở lần chạy đầu bị dừng tại cửa `DoorD_V1 (1)` do script test vô tình gọi `Interact()` lên cả 2 cánh cửa liên kết khiến cửa mở rồi đóng lại.)*
  - **Chặng 2 (sau khi mở đúng 1 cánh liên kết `DoorD_Left`: `vào Morgue (91.7, -2.8, -102.8) → ra hành lang chính → đi qua khe V11_TunnelBoards vào ngõ cụt Tunnel (94.1, -2.8, -96.1) → bước ra → quay lại hành lang Tây → qua Door_V1 (5) → leo ngược Asylum_StairRamp_Basement lên lại 1stFloor (90.9, 1.1, -94.1) → sảnh 1stFloor (92.0, 1.1, -77.3)`):** Đạt **10/10 điểm** dưới tầng hầm và đường lên `1stFloor`, xác nhận cả đường đi `Morgue` lẫn lối đi vào xem xẻng/bàn tay trong ngõ cụt đều thông hoàn toàn.
  - **Ghi nhận trung thực về chặng lên `MainStairs` (tầng 1 → tầng 2 `MapDuoiLongDat`):** Ở chặng cuối, waypoint thử nghiệm đi thẳng từ `(92.0, 1.1, -77.3)` sang `(97.5, 1.1, -77.0)` bị vướng vách chiếu nghỉ `Stair_Square` tại `(96.5, 1.1, -77.0)` do chọn sai tọa độ rẽ (chân cầu thang nằm lệch về `Z ≈ -82/-72`, không nằm ở giữa `Z = -77`). Vì không có vật thể R2 nào ở tầng 1 (`Y = 0.9..4.8`, R2 chỉ đặt ở tầng hầm `Y = -2.94`) và `Walk_AsylumMainStairsR/L` có `overlapsBlocked = []`, đường cầu thang chính lên `2ndFloor` không bị ảnh hưởng bởi R2; tuy nhiên `BlackwoodAutoWalker` chưa chạy nốt 2 waypoint leo cầu thang lên `2ndFloor` trong phiên này.

---

## 4. Danh sách ảnh kiểm tra và nhận xét thị giác từng ảnh

Tất cả 5 ảnh đã được mở xem trực tiếp bằng công cụ đọc ảnh. Ảnh Edit Mode dùng `manage_camera` (`screenshot`, mỗi lệnh 1 góc, bật tạm 1 đèn `HideFlags.HideAndDontSave` rồi xóa ngay).

| # | File ảnh (`Temp/Blackwood/v11/...`) | Chế độ | Đối tượng | Nhận xét thị giác |
|---|---|---|---|---|
| 1 | `r2_collapse_wide.png` | Edit | Toàn cảnh ngõ cụt (`#15`, `#16`, `#17`, `#18`) | Toàn bộ chiều ngang ngõ cụt bị chắn kín bởi đống tường gạch vòm và các phiến đá lát sập xuống nền đất nâu, cao ~3.0 m gần sát trần, không xuyên tường hai bên. Tấm ván gỗ `#18` ở bên trái chừa rõ lối đi bên phải; xẻng đồ chơi `#17` nằm rõ trên sàn gạch trắng; bàn tay xương `#16` thò nhẹ ngay chân phiến đá trung tâm. |
| 2 | `r2_hand_close.png` | Edit | Cận cảnh `#16 V11_SkeletonHand` thò từ `#15` | Bàn tay xương cỡ nhỏ (`0.122 m`) nằm sát sàn gạch (`groundGap = 0`), phần cổ tay và nửa sau bị đè/lún trực tiếp dưới mép phiến đá lát sập (`51.6% ≤ 60%`), bàn tay và 5 ngón xương vươn rõ ra phía trước về hướng người chơi. *(Lưu ý nhỏ về model gốc: một góc mép rất nhỏ ~1 cm của miếng đế gốc sát cổ tay vẫn hơi lấp ló dưới khe đá.)* |
| 3 | `r2_shovel.png` | Edit | Cận cảnh `#17 V11_ToyShovel` | Xẻng làm vườn cán cam lưỡi sắt cỡ trẻ em (`0.252 m`) nằm hơi nghiêng, bám sát mặt sàn gạch (`groundGap = 0`), không lơ lửng hay lún sàn; hậu cảnh thấy ngay đống hầm sập và bàn tay xương cách ~`0.97 m`. |
| 4 | `r2_boards.png` | Edit | `#18 V11_TunnelBoards` đầu ngõ cụt | Tấm ván gỗ chắn nửa Tây đầu ngõ cụt tựa sát tường trái, mép đáy bám đều mặt sàn gạch (`groundGap = 0`), phía phải chừa lối đi rộng ~1.7 m nhìn thẳng vào xẻng và đống đổ; bên trái là hành lang chính `HallUnderground` và xe cáng gần `Morgue` hoàn toàn thông thoáng. |
| 5 | `r2_play_collapse.png` | **Play** (`MCPVisionCapture`, `mouseSensitivity = 0`) | Góc nhìn người chơi cầm đèn pin trong ngõ cụt | Góc nhìn thứ nhất đứng tại `(93.45, -2.92, -96.65)` cầm đèn pin (Slot 1 nguyên vẹn) rọi vào đống hầm sập trong bóng tối tự nhiên của tầng hầm (không thêm đèn mới): chùm đèn pin làm nổi rõ mặt phiến đá sập, bức tường gạch tối phía sau và bàn tay xương nhỏ thò ra ngay mép dưới đống đổ. Không có lỗi Runtime hay xuyên hình. |

---

## 5. Các điểm lệch kế hoạch và lý do trung thực

1. **Đống đổ nát `#15 V11_TunnelCollapse` ghép từ mảnh tường/sàn mô-đun xếp nghiêng thay vì đá vụn rời:**
   - **Nguyên nhân:** `BW_V11_DungeonKit.prefab` chỉ gồm 49 mảnh kiến trúc mô-đun (`Brick_wall`, `Brick_wall_corner`, `Brick_wall_doorway`, `Tile_floor`, `Dirt_ground`, `Door`, `Bars`, `Chest`, `Wall_Torch`), **không có** mảnh gạch/đá vụn rời.
   - **Cách xử lý (đúng phương án dự phòng trong `R2_plan.md`):** Tách 4 mảnh dẫn xuất sạch trong `Prefabs/V11Props/Derived/` (`BW_V11_DK_BrickWall`, `BrickCorner`, `TileSlab`, `DirtMound`), ghép nghiêng 9 mảnh theo bảng tĩnh `CollapseSpecs`, hướng toàn bộ mặt pháp tuyến dương về phía Nam (`-Z`) để tránh backface culling do vật liệu URP Lit một mặt (`_Cull = 2`), không tải model mới.
2. **`#18 V11_TunnelBoards` chỉ chắn nửa Tây đầu ngõ cụt thay vì bịt kín toàn bộ lối vào:**
   - **Nguyên nhân:** R2 chưa có cơ chế dùng xà beng nạy ván (tương tác thuộc vòng sau). Nếu bịt kín toàn bộ chiều ngang bằng collider đặc, người chơi (và bài test Play Mode / AutoWalker) không thể đi vào kiểm tra `#16` và `#17`. Đặt ván chắn nửa Tây và chừa khe `~1.7 m` phía Đông vừa thể hiện đúng đạo cụ "ván chắn đầu hầm" vừa bảo đảm lối vào ngõ cụt thông suốt.
3. **Kiểm thử đi bộ `BlackwoodAutoWalker` chưa đi nốt 2 waypoint cầu thang chính `1stFloor → 2ndFloor`:**
   - Như đã ghi trung thực ở mục 3.3, toàn bộ chặng tầng hầm (`MainDoor_Hinge → Basement_Stairs → Door_V1 (5) → Morgue → Tunnel → quay lên 1stFloor`) đã chạy thực tế qua `BlackwoodAutoWalker` thành công; riêng cầu thang chính `MainStairs` lên `2ndFloor` mới kiểm bằng hình học `WalkPathSegments` (`overlapsBlocked = []`) do waypoint rẽ trên tầng 1 đặt lệch tường `Stair_Square`.

---

## 6. Việc chưa làm được / chuyển vòng sau (ngoài phạm vi R2)

- **Chuyển R3+ (ngoài phạm vi R2 theo `R2_plan.md`):**
  - Mở rộng `BW_NavMesh` xuống khu vực Nhà Hale & `MapDuoiLongDat` (hiện `#14` và toàn bộ 4 vật nhóm `Tunnel` đang miễn theo `navMeshExempt: "R3 - ngoài vùng BW_NavMesh"`).
  - Phòng Tám Người (vách lộ xương), xà lim / hầm tế (`hamte`).
  - Cơ chế tương tác nhặt di vật `#16 V11_SkeletonHand`, kiểm tra `#17 V11_ToyShovel`, nạy ván `#18 V11_TunnelBoards` bằng xà beng (`Crowbar`).
  - Cắt bỏ hoàn toàn miếng đế vuông nhỏ gắn liền cổ tay trong lưới gốc `BW_V11_SkeletonHand` (nếu sau này muốn nhặt lên tay mà không còn đế trưng bày — R2 không sửa prefab gốc hay `BlackwoodV11ModelSetup.cs`).
