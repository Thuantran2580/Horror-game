# Báo cáo thực hiện R1 & R1b — Đặt 12 prefab v11 vào BW_Main

## R1b — Cập nhật sửa lỗi theo `R1b_plan.md`

- **Người thực hiện R1b:** Gemini 4 Neon High (vai Executor)
- **Kế hoạch tham chiếu:** `Docs/Blackwood/Orchestration/R1b_plan.md` (áp dụng quyết định D1–D3 trên nền `R1_review.md`)
- **Ngày hoàn thành:** 2026-12-02
- **Trạng thái Editor cuối phiên:** Edit Mode (`isPlaying = False`), scene đang mở `Assets/BlackwoodManor/Scenes/BW_Main.unity` đã lưu (`isDirty = False`), đã xóa sạch đèn chụp tạm `HideFlags.HideAndDontSave`, không commit/push/merge.

### R1b.1. Các thay đổi đã thực hiện

| Hạng mục | File / Asset | Nội dung thay đổi |
|---|---|---|
| Tách đèn lồng đơn (`#10`) | `Assets/BlackwoodManor/Editor/BlackwoodV11Placement.cs` → `Assets/BlackwoodManor/Prefabs/V11Props/Derived/BW_V11_BrokenLantern_Single.asset` + `.prefab` (+ `.meta`) | Bổ sung `EnsureSingleBrokenLanternPrefab()` tách lưới gộp trong `BW_V11_BrokenLantern.prefab` theo cụm đỉnh liên thông (Union-Find theo tam giác), tự động chọn cụm vỡ nhất (chiếc bên trái có 3.064 mảnh kính liên thông + khung cửa đèn rơi trên đất), chuẩn hóa tâm đáy tại `y = 0` và scale đều về chiều cao đúng **`0.350 m`** (giữa khoảng `0.30–0.40 m`), dùng lại nguyên 2 vật liệu gốc (`M_BW_V11_BrokenLantern`, `M_BW_V11_BrokenLantern_Glass`), ghi đè tại chỗ qua `AssetDatabase` (idempotent, không xóa asset). Không sửa `BlackwoodV11ModelSetup.cs` hay `Assets/ThirdParty/**`. |
| Cập nhật bảng phụ trợ (D3) | `Assets/BlackwoodManor/Editor/BlackwoodV11Placement.cs` | Đưa `Support_ChildRoomTable` (`Prop_SmallTable_B`) vào bảng tĩnh riêng `SupportSpecs`, dựng bởi `Build()` dưới `BW_V11_Props/Floor2` trước `Specs` (idempotent), gỡ collider con gốc và gắn root `BoxCollider` (`isTrigger = false`) + `NavMeshObstacle` (`carving = true`) + `isStatic = true` giống đồ to; đưa vào `placement_report.json`. |
| Cập nhật tiêu chí D1–D2 & Report JSON | `Assets/BlackwoodManor/Editor/BlackwoodV11Placement.cs`, `Temp/Blackwood/v11/placement_report.json` | Chuyển serializer sang bộ ghi JSON hỗ trợ `null` chuẩn. Thêm `insideParentBounds`, `navMeshExempt`, `isSupportProp`. Với `#2` và `#3`: `groundGap = null`, `supportCollider = "parent:V11_GrandfatherClock"`, tính `insideParentBounds` theo renderer bounds của `#1` co vào `0.01 m` mỗi phía. Với `#14`: ghi `navMeshExempt = "R2 - ngoài vùng BW_NavMesh"`. |
| Chỉnh `localY` bắt buộc cho `#3` | `Assets/BlackwoodManor/Editor/BlackwoodV11Placement.cs` (`Specs`) | **Lý do đổi vị trí duy nhất:** Ở R1, `#3 V11_ConchShell` có `localY = 0.00 m` khiến `bounds.min.y = 18.0000` trùng đúng đáy `#1` (`18.0000`), sẽ không đạt khi co bounds `#1` vào `0.01 m` (`18.0100`). Đã nâng `localY` lên `0.05 m` (`world y = 18.050`, `bounds.min.y = 18.050 >= 18.010`) để `#3` nằm trọn trong thân `#1` với `insideParentBounds = true`. Toàn bộ các vật còn lại (`#1, #2, #4–#14` và bàn kê) **giữ nguyên vị trí R1**. |
| Dựng lại & lưu scene | `Assets/BlackwoodManor/Scenes/BW_Main.unity` | Chạy kiểm chứng idempotent **2 lần** menu `Blackwood/Build/0d. Place V11 Props` ở Edit Mode (không chạy converter lệnh 3), lưu `BW_Main.unity`, chạy `Blackwood/Test/V11 Placement Report`. |
| Ảnh kiểm tra chụp lại | `Temp/Blackwood/v11/r1_broken_lantern.png`, `Temp/Blackwood/v11/r1_musicbox.png` | Chụp lại 2 ảnh Edit Mode bằng `manage_camera` (`screenshot`, mỗi lệnh 1 góc, không dùng `Camera.Render` trong `execute_code`) và tự mở soi trực tiếp. 12 ảnh R1 còn lại giữ nguyên. |

### R1b.2. Bảng số liệu mới của các đối tượng liên quan (khớp `Temp/Blackwood/v11/placement_report.json`)

| Đối tượng | Prefab | Vị trí `(x, y, z)` | `boundsSize` `(x, y, z)` | `groundGap` | `supportCollider` | `insideParentBounds` | `navMeshDistance` / `navMeshExempt` | Collider / NavObs / Static / Overlaps |
|---|---|---|---|---|---|---|---|---|
| `#2 V11_PocketWatch` | `BW_V11_PocketWatch` | `(79.34, 19, 21.5)` | `(0.007, 0.18, 0.06)` | `null` | `parent:V11_GrandfatherClock` | `true` | `1.137` / `"Đồ nằm bên trong V11_GrandfatherClock (D2)"` | Box ✓ / NavObs ✗ / Non-Static / `[]` |
| `#3 V11_ConchShell` | `BW_V11_ConchShell` | `(79.34, 18.05, 21.5)` | `(0.24, 0.136, 0.242)` | `null` | `parent:V11_GrandfatherClock` | `true` | `0.67` / `"Đồ nằm bên trong V11_GrandfatherClock (D2)"` | Box ✓ / NavObs ✗ / Non-Static / Active=`false` / `[]` |
| `#10 V11_BrokenLantern` | `BW_V11_BrokenLantern_Single` | `(97.6, 10, -88.5)` | `(0.749, 0.35, 0.749)` | `0` | `Ground_South_Full` | `null` | `68.455` / `"Đồ ngoài trời - ngoài vùng BW_NavMesh hiện tại"` | Box ✓ / NavObs ✗ / Static / `[]` *(cao `0.350 m` ∈ `[0.30, 0.40]`; cách tâm `#9` `1.208 m` ∈ `[0.8, 1.5]`; khe hở tới đá bãi tro `+0.169 m`)* |
| `#14 V11_HurricaneLantern` | `BW_V11_Lantern` | `(74.2, 10.495, -90.4)` | `(0.191, 0.36, 0.183)` | `0` | `Villa2_Floor_Mid_A_4x (4)` | `null` | `70.401` / `"R2 - ngoài vùng BW_NavMesh"` | Box ✓ / NavObs ✗ / Static / `[]` |
| `Support_ChildRoomTable` *(phụ trợ D3)* | `Prop_SmallTable_B` | `(68.2, 18, 20.6)` | `(1.061, 0.696, 1.01)` | `0` | `Villa1_Floor_Mid_A` | `null` | `1.008` (≤ 2 ✓) / `null` | Box ✓ / NavObs(carve) ✓ / Static / `[]` *(mặt đỡ của `#4 V11_MusicBox`, `groundGap = 0`)* |

- **Tổng hợp `Report()`:** `15/15 đối tượng (14 v11 + 1 phụ trợ) | gap/parent OK=15/15 | navOK=15/15 | insidePlay=15/15 | noOverlap=15/15`.

### R1b.3. Kết quả kiểm thử R1b & Thẩm định 2 ảnh chụp lại

- **Unity Console (`read_console`):** **0 lỗi biên dịch, 0 lỗi Runtime.** Chỉ còn cảnh báo có sẵn không do R1b (`BlackwoodHousekeeperBuilder.cs(112,115): warning CS0184` và `Account API did not become accessible within 30 seconds`).
- **EditMode Tests (`run_tests` `Blackwood.Tests`):** **72 / 72 Đạt (Passed)**, 0 trượt, 0 bỏ qua (2.37 giây).
- **Kiểm tra ràng buộc (`git status`):** Không chạm `Assets/ThirdParty/**`, `Assets/TextMesh Pro/**` (kể cả `LiberationSans SDF - Fallback.asset`), `Assets/Plugins/**`, `Scenes/Source/**`, `GhostAI.cs`, Slot 1 Flashlight, `BlackwoodV11ModelSetup.cs`, `BlackwoodM0Builder.cs`; không xóa asset; không commit/push/merge.
- **Thẩm định 2 ảnh chụp lại (đã mở xem trực tiếp):**
  1. `Temp/Blackwood/v11/r1_broken_lantern.png`: Chỉ còn **duy nhất 1 chiếc đèn lồng vỡ** với quai xách phía trên, mặt kính rạn, khung cửa đèn rơi xuống đất ngay phía trước và các mảnh kính vụn rải sát nền đất quanh chân đèn; bám đất hoàn toàn (`groundGap = 0`), không lơ lửng/lún, tách biệt rõ ràng khỏi vòng đá bãi tro `#9` (~17 cm khoảng trống). Tỷ lệ chiều cao `0.35 m` cân đối tự nhiên so với đống củi bãi tro (`0.865 m`) bên trái và vách gỗ/cửa sổ Nhà Hale phía sau.
  2. `Temp/Blackwood/v11/r1_musicbox.png`: Hiển thị trọn vẹn bàn gỗ phụ trợ `Support_ChildRoomTable` (4 chân chạm khít sàn gỗ, không xuyên tường/cửa sổ đóng ván) cùng `#4 V11_MusicBox` đặt ngay ngắn giữa mặt bàn (`groundGap = 0`, `supportCollider = Support_ChildRoomTable`), không lơ lửng/xuyên.

---

# Báo cáo gốc R1 — Đặt 12 prefab v11 vào BW_Main

- **Người thực hiện:** Gemini 4 Neon XHigh (vai Executor)
- **Kế hoạch tham chiếu:** `Docs/Blackwood/Orchestration/R1_plan.md`
- **Ngày hoàn thành:** 2026-12-02
- **Trạng thái Editor cuối phiên:** Edit Mode (`isPlaying = False`), scene đang mở `Assets/BlackwoodManor/Scenes/BW_Main.unity` đã lưu (`isDirty = False`), không có đối tượng tạm nào còn sót trong scene, không commit/push/merge.

---

## 1. Danh sách file đã tạo / chỉnh sửa (thuộc phạm vi R1)

| Trạng thái | Đường dẫn | Mô tả thay đổi |
|---|---|---|
| Tạo mới | `Assets/BlackwoodManor/Editor/BlackwoodV11Placement.cs` (+ `.meta`) | Lớp `public static class BlackwoodV11Placement` (namespace `Blackwood.EditorTools`), bảng dữ liệu tĩnh duy nhất `Specs` cho 14 đối tượng, `Build(Transform parent)` idempotent, menu `Blackwood/Build/0d. Place V11 Props` (chặn nếu đang Play hoặc scene ≠ `BW_Main`), `Report()` + menu `Blackwood/Test/V11 Placement Report` xuất JSON. |
| Sửa 1 dòng | `Assets/BlackwoodManor/Editor/BlackwoodVillaConverter.cs` (dòng 122) | Thêm đúng 1 dòng hook `log.Add(BlackwoodV11Placement.Build(root));` ngay sau 2 dòng dựng M0 (`log.Add("M0 vertical slice: ...")`). |
| Lưu scene | `Assets/BlackwoodManor/Scenes/BW_Main.unity` | Chạy duy nhất menu `0d. Place V11 Props` ở Edit Mode (không chạy converter menu 3), sinh nhánh `BW_Conversion/BW_V11_Props` và lưu scene. |
| Xuất kiểm thử | `Temp/Blackwood/v11/placement_report.json` | Báo cáo máy đọc được của cả 14 đối tượng khớp với scene đã lưu. |
| Xuất ảnh | `Temp/Blackwood/v11/r1_*.png` (14 ảnh: 13 ảnh Edit Mode + 1 ảnh Play Mode) | Ảnh chụp `manage_camera` (mỗi lệnh 1 góc) và `MCPVisionCapture.Capture` trong Play Mode. |
| Báo cáo | `Docs/Blackwood/Orchestration/R1_gemini_report.md` | Tài liệu này. |

**Kiểm tra ràng buộc (`git status` / `git diff`):**
- Không sửa bất kỳ file nào thuộc `Assets/ThirdParty/**`, `Assets/TextMesh Pro/**` (kể cả `LiberationSans SDF - Fallback.asset`), `Assets/Plugins/**`, `Scenes/Source/**`, `GhostAI.cs`, Slot 1 Flashlight, `BlackwoodV11ModelSetup.cs`, `BlackwoodM0Builder.cs`.
- Không xóa asset, không đổi package/render pipeline, không chạy converter lệnh 3, không commit/push/merge.

---

## 2. Bảng 14 đối tượng đã đặt (khớp `placement_report.json`)

Toàn bộ nằm dưới `BW_Conversion/BW_V11_Props` chia đủ 6 nhóm: `Floor2`, `Ground`, `Courtyard`, `HaleBack`, `FogEdge`, `Basement`. Tất cả **14/14** có `insidePlayBounds = true` (nằm trong `Bound_W/E/N/S`: `x ∈ [42.5, 123.5], z ∈ [-97.5, 49.5]`), **14/14** có `overlapsBlocked = []`, **0 Rigidbody**.

| # | Tên đối tượng | Prefab | Nhóm / Cha | Vị trí cuối `(x, y, z)` | Yaw (°) | `groundGap` (m) | Mặt đỡ (`supportCollider`) | `navMeshDist` (m) | Collider / NavObs / Static / Active | Lý do chọn vị trí |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `V11_GrandfatherClock` | `BW_V11_GrandfatherClock` | `Floor2` | `(79.300, 18.000, 21.500)` | `90.0` | `0.000` | `Villa1_Floor_Mid_A` | `0.714` (≤ 2 ✓) | Box + NavObs(carve) / Static / Active | Áp sát tường đặc `Villa1_Wall_Int_A` phía tây hành lang vòng tầng 2 (`x=79.05`), mặt đồng hồ quay hướng Đông (`+X`) ra hành lang rộng 3.6 m; cách cửa Phòng Thờ (`z=17.5`) và Phòng Trẻ Em (`z=25.5`) > 3.2 m, tránh `WP_03` của Bà Peake (`x=80.7`). |
| 2 | `V11_PocketWatch` | `BW_V11_PocketWatch` | `Floor2` / con của `#1` | `(79.340, 19.000, 21.500)` (local `0, 1.00, 0.04`) | `90.0` | `1.000` *(lệch — xem mục 5)* | `Villa1_Floor_Mid_A` | `1.137` *(miễn)* | Box / Non-Static / Active | Nằm gọn trong bounds thân đồng hồ lớn (`y ∈ [18.00, 20.15]`), ở khoảng giữa thân (`localY = 1.00 m`) đúng kịch bản "kẹt trong thân đồng hồ". |
| 3 | `V11_ConchShell` | `BW_V11_ConchShell` | `Floor2` / con của `#1` | `(79.340, 18.000, 21.500)` (local `0, 0.00, 0.04`) | `110.0` | `0.000` | `Villa1_Floor_Mid_A` | `0.674` *(miễn)* | Box / Non-Static / **Inactive** | Đặt trong đáy thân đồng hồ lớn, tắt sẵn (`SetActive(false)`) chờ sự kiện mở khóa ở vòng sau. |
| 4 | `V11_MusicBox` | `BW_V11_MusicBox` | `Floor2` | `(68.200, 18.696, 20.600)` | `40.0` | `0.000` | `lo_Prop_SmallTable_B_LOD0` | `1.179` (≤ 2 ✓) | Box / Static / Active | Đặt trong `Room_TreEm` ("Phòng Trẻ Em (Mộc)") trên bàn gỗ thấp `Support_ChildRoomTable` (cao 0.70 m) ở góc tây nam phòng, cách xa `Giuong_TreEm` (`z≥24.2`), tủ trốn (`z≥25.3`), ván vá sàn và `WP_02`. |
| 5 | `V11_WishingWell` | `BW_V11_WishingWell` | `Courtyard` | `(88.200, 10.000, -23.000)` | `335.0` | `0.000` | `E` (ground) | `3.001` *(miễn)* | Box + NavObs(carve) / Static / Active | Giữa sân, cách mốc sân `(83.25, 10.05, -24)` đúng `5.05 m` về phía đông để chừa trống hoàn toàn trục đi bộ `x ∈ [80.5, 86.0]` từ cổng chính tới dinh thự và tới cổng Nam. |
| 6 | `V11_GlassBottle_1` | `BW_V11_GlassBottle` | `Courtyard` | `(93.500, 10.000, -20.500)` | `37.21` (seed) | `0.000` | `E` (ground) | `0.506` *(miễn)* | Box / Static / Active | Chai đứng trên nền đất sân phía đông bắc giếng, cách tâm giếng `5.86 m` (trong khoảng `4–15 m`), góc yaw cố định từ seed `192411`. |
| 7 | `V11_GlassBottle_2` | `BW_V11_GlassBottle` | `Courtyard` | `(91.000, 10.000, -30.500)` | `283.30` (seed) | `0.000` | `E` (ground) | `10.500` *(miễn)* | Box / Static / Active | Chai đứng phía nam giếng, cách tâm giếng `8.01 m` (trong `4–15 m`), tránh ghế công viên và cổng Nam. |
| 8 | `V11_GlassBottle_3` | `BW_V11_GlassBottle` | `Courtyard` | `(79.000, 10.035, -27.500)` | `268.65` (seed, nghiêng `90°`) | `0.000` | `E` (ground) | `7.504` *(miễn)* | Box / Static / Active | Chai nằm nghiêng (`TiltEuler = (90, 0, 0)`) phía tây nam giếng, cách tâm giếng `10.24 m` (trong `4–15 m`), lệch khỏi trục đi bộ `x ≈ 83.25`. |
| 9 | `V11_AshPile` | `BW_V11_Campfire` | `HaleBack` | `(96.500, 10.000, -89.000)` | `15.0` | `0.000` | `Ground_South_Full` | `68.997` *(miễn)* | Box + NavObs(carve) / Static / Active | Ngoài trời ngay phía sau Nhà Hale (`Pref_Villa2_C`, tường sau tại `z = -83.5`, thẳng trục `x = 96.5` của giường M0), cách tường sau 5.5 m, cách `Bound_S` (`z=-97.5`) 8.5 m. |
| 10 | `V11_BrokenLantern` | `BW_V11_BrokenLantern` | `HaleBack` | `(97.600, 10.000, -88.500)` | `135.0` | `0.000` | `Ground_South_Full` | `68.481` *(miễn)* | Box / Static / Active | Đặt trên đất cạnh bãi tro, cách tâm `#9` đúng `1.208 m` (trong khoảng `0.8–1.5 m`), không chạm vòng đá bãi tro (bán kính ~0.83 m). |
| 11 | `V11_WoodenSwing` | `BW_V11_WoodenSwing` | `FogEdge` | `(49.000, 10.000, -43.500)` | `65.0` | `0.000` | `W` (ground) | `23.509` *(miễn)* | Box + NavObs(carve) / Static / Active | Mép sương phía tây, trong vùng `Bound_W` (`x=42.5`), đi thẳng không vật cản từ cổng Nam, ngay dưới gốc cây chết lớn `TreeCreator_Crinkly_B (2)` tại `(42.3, 8.9, -38.9)`. |
| 12 | `V11_FlowerCrown` | `BW_V11_FlowerCrown` | `FogEdge` | `(49.254, 10.255, -43.382)` | `18.0` | `0.000` | `SwingSeatSurface` | `23.383` *(miễn)* | Box / Static / Active | Đặt chính giữa mặt nan ghế gỗ của `#11 V11_WoodenSwing` (`localZ = +0.28 m`, `localY = 0.255 m`), không xuyên tựa lưng hay nan ghế. |
| 13 | `V11_LeatherPouch` | `BW_V11_LeatherPouch` | `Ground` | `(85.120, 11.000, 10.250)` | `328.0` | `0.000` | `Villa1_Floor_Mid_A` | `0.081` (≤ 2 ✓) | Box / Static / Active | Đặt trên sàn Tiền Sảnh ngay sát cạnh đông `M0_OllieSuitcase` (`(84.60, 11.00, 10.20)`): khoảng cách tâm `0.522 m ≤ 0.6 m`, khe hở mép `+0.093 m`, không xuyên va li hay chắn cửa/ghế. |
| 14 | `V11_HurricaneLantern` | `BW_V11_Lantern` | `Basement` | `(74.200, 10.495, -90.400)` | `325.0` | `0.000` | `Villa2_Floor_Mid_A_4x (4)` | `70.401` *(lệch — xem mục 5)* | Box / Static / Active | Đặt trên sàn hành lang nam trong Nhà Hale ngay đầu lối vào cửa `Villa1_Door_B_4` (`z=-87.67`) dẫn xuống cầu thang `Villa2_Ramp_B1` → `MapDuoiLongDat`; nép sát chân tường nam nên không chắn cánh cửa hay đường đi bộ. |

---

## 3. Kết quả kiểm thử Console & EditMode Tests

### 3.1. Unity Console (`read_console`)
- **Lỗi biên dịch / Runtime do R1 gây ra:** **0 lỗi, 0 ngoại lệ, 0 cảnh báo mới.**
- **2 lỗi đã có sẵn lúc bắt đầu phiên** (ghi nhận trước khi tạo/sửa bất kỳ file nào, do lệnh `ExecuteCode` trước đó của phiên thiết lập model DungeonKit — **KHÔNG phải do R1**):
  1. `Material 'BRICKWALLS' with Shader 'Shader Graphs/ArnoldStandardSurface' doesn't have a texture property '_MainTex'` (`ExecuteCode.cs:275`)
  2. `Material 'TORCHCHEST' with Shader 'Shader Graphs/ArnoldStandardSurface' doesn't have a texture property '_MainTex'` (`ExecuteCode.cs:275`)
- **Cảnh báo có sẵn (không do R1):** `BlackwoodHousekeeperBuilder.cs(112,115): warning CS0184`, `Account API did not become accessible within 30 seconds` (Unity AI Assistant package), và log thử lại cổng 6400→6401 của `MCP-FOR-UNITY` sau domain reload.
- Sau khi chạy Play Mode để chụp `r1_play_clock.png` và thoát về Edit Mode: **0 lỗi Console**.

### 3.2. EditMode Tests (`run_tests` mode `EditMode`, `group_names: ["Blackwood.Tests"]`)
- **Tổng số test:** 72
- **Đạt (Passed):** **72 / 72**
- **Trượt (Failed):** **0**
- **Bỏ qua (Skipped):** **0**
- **Thời gian chạy:** 2.42 giây.

---

## 4. Danh sách ảnh kiểm tra và nhận xét thị giác từng ảnh

Tất cả ảnh đều được mở xem trực tiếp bằng công cụ đọc ảnh. Ảnh Edit Mode dùng `manage_camera` (`screenshot`, mỗi lệnh 1 góc; bật tạm 1 đèn kiểm tra `HideFlags.HideAndDontSave` không làm dirty scene và đã xóa ngay sau khi chụp xong để thấy rõ mép tiếp đất trong cảnh đêm).

| # | File ảnh (`Temp/Blackwood/v11/...`) | Chế độ | Đối tượng | Nhận xét thị giác |
|---|---|---|---|---|
| 1 | `r1_clock_front.png` | Edit | `#1` (kèm `#2`/`#3` bên trong) | Đồng hồ đứng thẳng, mặt số hướng ra hành lang, lưng sát tường giấy dán hoa văn không xuyên, đế chạm khít ván sàn, lối cửa Phòng Trẻ Em bên phải hoàn toàn thông thoáng. Thân gỗ phía dưới kín nên `#2` khuất bên trong, `#3` đang tắt. |
| 2 | `r1_clock_side.png` | Edit | `#1` góc nghiêng hành lang | Xác nhận mặt lưng áp sát len chân tường không hở rộng và không lún tường; tỷ lệ cao 2.15 m hợp lý so với cửa và lan can giếng trời. |
| 3 | `r1_musicbox.png` | Edit | `#4 V11_MusicBox` | Hộp nhạc cổ đặt ngay ngắn giữa mặt bàn gỗ thấp `Support_ChildRoomTable` trong Phòng Trẻ Em (`Room_TreEm`), 4 chân hộp nhạc chạm khít mặt bàn, 4 chân bàn chạm khít ván sàn dưới cửa sổ đóng ván, không lơ lửng/xuyên tường. |
| 4 | `r1_wishing_well.png` | Edit | `#5 V11_WishingWell` | Giếng đá mái gỗ đặt chắc trên nền đất sân, đáy đá bám đất không hở/lún, kích thước cân đối với hàng rào và cổng Nam phía sau; trục đi bộ phía phải rộng thoáng. |
| 5 | `r1_bottles_1.png` | Edit | `#6 V11_GlassBottle_1` | Chai thủy tinh xanh đứng thẳng, đáy bám sát mặt đất sân, thấy rõ giếng ước phía sau (cách ~5.9 m). |
| 6 | `r1_bottles_2.png` | Edit | `#7 V11_GlassBottle_2` | Chai thủy tinh xanh đứng thẳng bám sát mặt đất phía nam sân, không lơ lửng/lún, giếng ước ở hậu cảnh. |
| 7 | `r1_bottles_3_lying.png` | Edit | `#8 V11_GlassBottle_3` | Chai thủy tinh nằm nghiêng ngang trên nền đất sân, thân chai tiếp xúc đúng mặt đất (`groundGap = 0.000 m`), không nổi và không chìm nửa thân. |
| 8 | `r1_ash_pile.png` | Edit | `#9 V11_AshPile` + `#10` | Bãi tro gồm vòng đá và cọc củi cháy bám sát nền đất ngoài trời ngay phía sau tường gỗ Nhà Hale, không bị mái tầng hầm đâm xuyên; đèn lồng vỡ nằm gọn bên phải. |
| 9 | `r1_broken_lantern.png` | Edit | `#10 V11_BrokenLantern` | Cận cảnh đèn lồng vỡ bám sát mặt đất cạnh bãi tro (không lơ lửng/xuyên đá). **Ghi nhận về prefab gốc:** `BW_V11_BrokenLantern` gồm 3 mẫu đèn nhỏ xếp hàng ngang trong cùng 1 model nên chiều cao từng chiếc khá thấp (`0.117 m` — do `BlackwoodV11ModelSetup` không được sửa trong R1). |
| 10 | `r1_wooden_swing.png` | Edit | `#11 V11_WoodenSwing` + `#12` | Khung xích đu gỗ hai trụ bám chắc trên nền đất mép sương phía tây, quay mặt về phía đông đón hướng người chơi đi tới, ngay bên cạnh thân cây chết khổng lồ `TreeCreator_Crinkly_B (2)`; thấy rõ vòng hoa trên ghế. |
| 11 | `r1_flower_crown.png` | Edit | `#12 V11_FlowerCrown` | Cận cảnh vòng hoa dại nằm phẳng ngay chính giữa mặt nan ghế gỗ của xích đu, không lơ lửng và không xuyên tựa lưng/nan ghế. |
| 12 | `r1_leather_pouch.png` | Edit | `#13 V11_LeatherPouch` | Túi da đặt trên sàn gỗ Tiền Sảnh ngay cạnh trái (phía đông) va li `M0_OllieSuitcase` (khe hở ~9 cm, không xuyên va li, đáy bám sàn). *(Lưu ý: `M0_OllieSuitcase` sẵn có của M0 có 1 túi `M0_GraveSoilPouch` đặt trên nắp va li — giữ nguyên không sửa `BlackwoodM0Builder.cs`.)* |
| 13 | `r1_hurricane_lantern.png` | Edit | `#14 V11_HurricaneLantern` | Đèn bão bằng đồng (kính phát sáng ấm) đặt bám sàn gỗ trong hành lang Nhà Hale sát chân tường nam, ngay cạnh cửa `Villa1_Door_B_4` (phía phải) dẫn xuống cầu thang tầng hầm `MapDuoiLongDat`, không chắn cửa hay lối đi. |
| 14 | `r1_play_clock.png` | **Play** (`MCPVisionCapture`, `mouseSensitivity = 0`) | `#1 V11_GrandfatherClock` góc nhìn thứ nhất | Góc nhìn Evelyn đứng tại `(81.55, 18.02, 20.65)` hành lang tầng 2 rọi đèn pin (Slot 1 nguyên vẹn) vào đồng hồ lớn: tỷ lệ cao hơn tầm mắt (~2.15 m so với người ~1.7 m) rất tự nhiên, lưng sát tường, chân bám sàn, không xuyên/lơ lửng, không lỗi Runtime. |

---

## 5. Các điểm lệch / ngoại lệ so với kế hoạch và lý do trung thực

1. **`#14 V11_HurricaneLantern` có `navMeshDistance = 70.401 m` (vượt ngưỡng `≤ 2 m` ở mục Kiểm thử 3):**
   - **Nguyên nhân:** Bảng phạm vi yêu cầu đặt `#14` *"ngay đầu lối xuống tầng hầm cũ `MapDuoiLongDat` (xem `BlackwoodOldBasement`)"*, vị trí thực nằm trong Nhà Hale (`Pref_Villa2_C`) cạnh cửa `Villa1_Door_B_4` tại `z = -90.40`. Trong khi đó, `BW_NavMesh` đã bake trong `BW_Main` hiện chỉ phủ vùng `x ∈ [45, 125], z ∈ [-20, 50]` (dinh thự Villa 1 và phía bắc sân), cách cửa hầm cũ ~70 m.
   - **Cách xử lý trung thực:** Giữ đúng vị trí đầu lối xuống `MapDuoiLongDat` theo cốt truyện/bảng phạm vi, **không** bake lại NavMesh hay chạy lại converter (trái ràng buộc R1), và ghi đúng giá trị thật `70.401` vào `placement_report.json`. Ba đồ trong nhà thuộc Villa 1 (`#1 = 0.714 m`, `#4 = 1.179 m`, `#13 = 0.081 m`) đều đạt `≤ 2 m`.
2. **`#2 V11_PocketWatch` có `groundGap = 1.000 m` (vượt khoảng `[-0.01, +0.02]`):**
   - **Nguyên nhân:** Bảng phạm vi yêu cầu `#2` *"Kẹt trong thân đồng hồ lớn (con của #1) | Nằm bên trong bounds đồng hồ, khoảng giữa thân"*. Vật được đặt ở `localY = 1.00 m` (cao 1 m so với sàn tầng 2) bên trong thân đồng hồ. Vì không thêm collider kệ giả bên trong đồng hồ, tia raycast đi xuống chạm sàn `Villa1_Floor_Mid_A` nên đo thật `groundGap = 1.000 m`. Toàn bộ **13/14** đối tượng đặt trên bề mặt đều đạt `groundGap = 0.000 m`.
3. **Bổ sung bàn kê `Support_ChildRoomTable` trong `BW_V11_Props/Floor2` cho `#4 V11_MusicBox`:**
   - **Nguyên nhân:** `Room_TreEm` ("Phòng Trẻ Em (Mộc)") đã tồn tại sẵn trong `BW_Main` (có `RoomMarker`, `Giuong_TreEm`, tủ trốn và búp bê `Relic_Moc`) nhưng hoàn toàn chưa có bàn/tủ thấp nào (hai bàn nhỏ duy nhất trên tầng 2 nằm ở `Room_GiaNhan` và `Room_KhachTro`, đều cao 1.21 m và đã có kỷ vật `Relic_Tho`/`Relic_Thuy` trên mặt bàn). Để `#4` vừa nằm đúng `Room_TreEm` vừa đặt trên mặt bàn thấp không lơ lửng và không chồng giường/tủ trốn, `Build()` đặt thêm `Support_ChildRoomTable` (từ prefab `Prop_SmallTable_B.prefab` sẵn có trong Flooded_Grounds, cao 0.70 m, có `NavMeshObstacle` carving và gắn trong `BW_V11_Props/Floor2` để idempotent). `placement_report.json` chỉ báo cáo đúng 14 đối tượng `V11_*`.
4. **Bổ sung `SwingSeatSurface` (child `BoxCollider`) trên `#11 V11_WoodenSwing`:**
   - **Nguyên nhân:** `#11` có `BoxCollider` gốc bao toàn bộ khung xích đu (`y = 0..2.40 m`) đúng Yêu cầu 3; nếu không có collider mặt ghế thì raycast từ `#12 V11_FlowerCrown` (nằm bên trong hộp `0..2.40 m`) sẽ xuyên qua ghế xuống nền đất. Child `SwingSeatSurface` ôm đúng bề mặt nan gỗ ghế (`localY = 0.255 m`) giúp `#12` bám khít mặt ghế khi raycast (`groundGap = 0.000 m`).
5. **Ghi nhận tài nguyên gốc (không thuộc lỗi R1):**
   - Prefab `BW_V11_BrokenLantern` chứa 3 mẫu đèn mini xếp hàng ngang (chiều cao 0.117 m); nếu cần 1 chiếc đèn đơn cỡ ~0.35 m sẽ cần chỉnh trong `BlackwoodV11ModelSetup.cs` ở vòng khác.
   - Tiền Sảnh hiện có đồng thời `M0_GraveSoilPouch` (trên nắp va li M0, do `BlackwoodM0Builder`) và `V11_LeatherPouch` (trên sàn cạnh va li, do R1) vì R1 không được sửa `BlackwoodM0Builder.cs`.

---

## 6. Việc chưa làm được / chuyển vòng sau (cập nhật trung thực sau R1b)

- **Đã xử lý xong trong R1b:** tách `#10 V11_BrokenLantern` thành 1 chiếc đơn vỡ nhất cao `0.35 m` (đạt B1), bổ sung `insideParentBounds`/`groundGap = null` cho `#2`–`#3` (nâng `localY` của `#3` lên `0.05 m` để đạt co bounds `0.01 m`), gắn `navMeshExempt = "R2 - ngoài vùng BW_NavMesh"` cho `#14` (D1), chuẩn hóa `Support_ChildRoomTable` thành bảng phụ trợ tĩnh có `BoxCollider`/`NavMeshObstacle`/Static và đưa vào `placement_report.json` (D3).
- **Hạng mục tạm miễn đến R2 (chưa đạt ngưỡng NavMesh thực tế do giới hạn phạm vi R1/R1b):**
  - `#14 V11_HurricaneLantern` vẫn có `navMeshDistance = 70.401 m` (vượt `≤ 2 m`) do `BW_NavMesh` chưa phủ khu Nhà Hale / lối xuống `MapDuoiLongDat`; hiện đang được miễn theo quyết định D1 và **cần mở rộng vùng `BW_NavMesh` (hoặc thêm `NavMeshSurface` cho khu phía Nam) ở vòng R2**.
  - Các vật ngoài trời (`#5–#12`) cũng ngoài vùng `BW_NavMesh` hiện có (được miễn theo R1 Kiểm thử 3, đã ghi rõ lý do trong `navMeshExempt`).
- **Ảnh kiểm tra trong R1b:** chỉ chụp lại 2 ảnh (`r1_broken_lantern.png`, `r1_musicbox.png`) cho các hạng mục sửa ở R1b; 12 ảnh còn lại giữ nguyên từ R1 vì vị trí và hình dáng vật không thay đổi (riêng `#3 V11_ConchShell` nâng `+0.05 m` bên trong thân kín của `#1` và đang tắt `activeSelf = false` nên không đổi hình ảnh `r1_clock_*.png`).
- **Các hạng mục ngoài phạm vi R1/R1b (chuyển R2+):** đặt `BW_V11_DungeonKit`, `BW_V11_SkeletonHand`, `BW_V11_GardenTrowel`; cơ chế mở thân đồng hồ lớn; tương tác nhặt/logic gameplay; xử lý trùng `M0_GraveSoilPouch` cạnh `V11_LeatherPouch` (không sửa `BlackwoodM0Builder.cs`).
