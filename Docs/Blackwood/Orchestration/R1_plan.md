# R1 — Đặt 12 prefab v11 vào BW_Main theo kịch bản

Người lập: Claude Opus 5.5 · Người làm: Gemini 4 Neon XHigh · Ngày: 2026-12-02

## Bối cảnh (đã có, KHÔNG làm lại)
- 15 model gốc ở `Assets/ThirdParty/BlackwoodV11/`, 15 prefab chuẩn hóa (tâm đáy tại y = 0, vật liệu URP) ở `Assets/BlackwoodManor/Prefabs/V11Props/BW_V11_*.prefab` — do `BlackwoodV11ModelSetup` tạo.
- Mốc M0 (`BlackwoodM0Builder`, gọi trong `BlackwoodVillaConverter.Convert` sau `FixPlacement()`, dòng ~120) đã dựng: bể nước bếp (74.4, ~11.08, 21.0), va li Ollie ở Tiền Sảnh (84.6, ~11.08, 10.2), giường + bàn Nhà Hale (96.5, ?, −61.5).
- Nguồn cốt truyện: `Docs/Blackwood/story_data_v11.json` (`CHILDREN[*].clues/relic/counter/wish`).

## Phạm vi R1
Đặt 12 prefab dưới đây. **Ngoài phạm vi:** `BW_V11_DungeonKit`, `BW_V11_SkeletonHand`, `BW_V11_GardenTrowel` (thuộc Đường Hầm Thợ Xây — để R2), mở thân đồng hồ, tương tác/nhặt, logic gameplay.

| # | Tên đối tượng trong scene | Prefab | Vị trí theo kịch bản | Ghi chú |
|---|---|---|---|---|
| 1 | `V11_GrandfatherClock` | BW_V11_GrandfatherClock | Hành lang tầng 2 dinh thự (Henry) | Lưng sát tường, mặt quay ra hành lang, không chắn cửa/cầu thang |
| 2 | `V11_PocketWatch` | BW_V11_PocketWatch | Kẹt trong thân đồng hồ lớn (con của #1) | Nằm bên trong bounds đồng hồ, khoảng giữa thân |
| 3 | `V11_ConchShell` | BW_V11_ConchShell | Phần thưởng Henry (con của #1) | `SetActive(false)` — chỉ hiện khi có sự kiện ở vòng sau |
| 4 | `V11_MusicBox` | BW_V11_MusicBox | Phòng Trẻ Em tầng 2 (vật gọi hồn của Toby) | Chọn một phòng ngủ tầng 2 làm Phòng Trẻ Em; đặt trên mặt bàn/tủ thấp, không lơ lửng |
| 5 | `V11_WishingWell` | BW_V11_WishingWell | Giữa sân (Rosie) | Gần mốc sân (83.25, 10.05, −24); không chắn lối từ cổng/sân vào dinh thự |
| 6–8 | `V11_GlassBottle_1..3` | BW_V11_GlassBottle | Chai rỗng quanh sân | Rải trên nền sân, cách giếng 4–15 m, xoay ngẫu nhiên cố định (seed), 1 chai nằm nghiêng |
| 9 | `V11_AshPile` | BW_V11_Campfire | Bãi tro sau Nhà Hale (nơi Rosie chết) | Phía sau Nhà Hale (giường ~ (96.5, −61.5)), ngoài trời, trên nền đất |
| 10 | `V11_BrokenLantern` | BW_V11_BrokenLantern | Đèn lồng của Rosie, cạnh bãi tro | Cách tâm bãi tro 0.8–1.5 m, đặt trên đất |
| 11 | `V11_WoodenSwing` | BW_V11_WoodenSwing | Mép sương phía tây (Annie) | Trong vùng người chơi tới được (bên trong `Bound_*`), gần một cây chết lớn nếu có |
| 12 | `V11_FlowerCrown` | BW_V11_FlowerCrown | Trên ghế xích đu (#11) | Nằm trên mặt ghế, không xuyên |
| 13 | `V11_LeatherPouch` | BW_V11_LeatherPouch | Túi đất mộ mẹ Ollie, cạnh va li M0 ở Tiền Sảnh | Trên sàn, sát va li (≤ 0.6 m), không xuyên va li |
| 14 | `V11_HurricaneLantern` | BW_V11_Lantern | Lối xuống hầm (sẽ nối Đường Hầm ở R2) | Đặt trên sàn ngay đầu lối xuống tầng hầm cũ `MapDuoiLongDat` (xem `BlackwoodOldBasement`) |

(14 đối tượng từ 12 prefab — GlassBottle dùng 3 lần.)

## Yêu cầu kỹ thuật
1. **Công cụ, không sửa tay scene.** Tạo `Assets/BlackwoodManor/Editor/BlackwoodV11Placement.cs`, namespace `Blackwood.EditorTools`, lớp `public static class BlackwoodV11Placement`:
   - `public static string Build(Transform parent)` — idempotent: xóa `BW_V11_Props` cũ (nếu có) rồi dựng lại. Gốc `BW_V11_Props` có các nhóm con theo vùng: `Floor2`, `Ground`, `Courtyard`, `HaleBack`, `FogEdge`, `Basement`.
   - Dữ liệu đặt vật là **một bảng tĩnh** (tên, prefab, vị trí gợi ý, góc yaw, nhóm, câu ghi chú cốt truyện tiếng Việt) — không rải số khắp hàm.
   - `[MenuItem("Blackwood/Build/0d. Place V11 Props")]` — từ chối nếu đang Play hoặc scene đang mở không phải `BW_Main`.
   - Gọi trong `BlackwoodVillaConverter.Convert` ngay sau 2 dòng M0 (sau dòng `log.Add("M0 vertical slice: ...")`): `log.Add(BlackwoodV11Placement.Build(root));` (dùng biến gốc mà các builder khác đang dùng).
   - Comment/tooltip tiếng Việt, tên biến tiếng Anh.
2. **Bám mặt đất/mặt bàn:** raycast xuống từ vị trí gợi ý + 1.5 m (bỏ qua collider của chính vật và trigger) để lấy y; sau khi đặt, khe hở đáy bounds so với mặt đỡ phải trong **[−0.01, +0.02] m**. Gọi `Physics.SyncTransforms()` trước khi raycast.
3. **Collider:** đồ to (#1, #5, #9, #11) có `BoxCollider` ôm bounds renderer + `NavMeshObstacle` (`carving = true`) vì vật đặt sau khi bake NavMesh. Đồ nhỏ có `BoxCollider` ôm bounds (không trigger). Không thêm Rigidbody.
4. **Không chắn đường:** không vật nào chồng lên cửa (`DoorInteractable`), cầu thang/dốc, giường, tủ trốn, hay đường kiểm thử đi bộ trong CLAUDE.md. Kiểm bằng overlap bounds (mở rộng 0.3 m) với collider của các đối tượng đó.
5. **Static:** đánh cờ static cho đồ to và đồ trang trí, **trừ** #2 và #3 (sẽ được bật/lấy ra ở vòng sau).
6. **Báo cáo máy đọc được:** `public static string Report()` + menu `Blackwood/Test/V11 Placement Report` ghi `Temp/Blackwood/v11/placement_report.json`: mỗi đối tượng gồm `name, prefab, position, yaw, boundsSize, groundGap, supportCollider, insidePlayBounds, navMeshDistance (NavMesh.SamplePosition, ≤ 2 m), overlapsBlocked (danh sách)`.

## Ràng buộc (vi phạm = KHÔNG ĐẠT)
- Tuân thủ `GEMINI.md` (4 quy tắc), `CLAUDE.md` mục "Không được làm", và skill `.agents/skills/unity-mcp-workflow/SKILL.md`.
- Không sửa: `Assets/ThirdParty/**`, `Assets/TextMesh Pro/**`, `Assets/Plugins/**`, `Scripts/Ghost/GhostAI.cs`, mọi thứ của Slot 1 Flashlight, các scene trong `Scenes/Source/`, `BlackwoodV11ModelSetup.cs`, `BlackwoodM0Builder.cs`.
- Không chạy lại toàn bộ converter (lệnh 3). Chỉ chạy menu `0d` trên `BW_Main` đang mở, rồi lưu `BW_Main` (kiểm tra không Play trước khi lưu).
- Không xóa asset, không commit, không push, không đổi package/render pipeline.
- Nếu `git status` thấy `LiberationSans SDF - Fallback.asset` bị sửa thì `git checkout` lại.

## Kiểm thử Gemini phải tự làm
1. `read_console`: 0 lỗi biên dịch; liệt kê riêng các lỗi đã có trước (lúc bắt đầu console có 2 lỗi) và nói rõ có phải do R1 không.
2. `run_tests` EditMode, `group_names: ["Blackwood.Tests"]`: ghi số đạt/trượt.
3. Chạy `Report()`; mọi đối tượng đạt: `groundGap` trong khoảng ở mục 2, `insidePlayBounds = true`, `navMeshDistance ≤ 2` chỉ áp dụng cho đồ **trong nhà** (#1, #4, #13, #14) — NavMesh hiện chỉ phủ x 45..125, z −20..50 nên đồ ngoài trời (#5–#11) và đồ nằm trên vật khác (#2, #3, #12) được miễn, nhưng vẫn ghi giá trị vào báo cáo, `overlapsBlocked` rỗng.
4. Ảnh: mỗi vị trí 1 ảnh Edit Mode bằng `manage_camera` action `screenshot` (`view_position`/`view_target`, **mỗi lệnh 1 ảnh** — không dùng `Camera.Render` trong `execute_code`, đã từng làm treo D3D12). Lưu `Temp/Blackwood/v11/r1_<tên>.png` (≥ 11 ảnh: gộp #2/#3 vào ảnh đồng hồ, #12 vào ảnh xích đu, 3 chai có thể chung 1 ảnh). Tự mở từng ảnh để soi: không lơ lửng, không lún, không xuyên tường, kích thước hợp lý so với người (cao ~1.7 m).
5. Một ảnh khi Play ở góc nhìn người chơi đứng trước đồng hồ tầng 2 hoặc giếng (`MCPVisionCapture.Capture`, đặt `PlayerController.mouseSensitivity = 0`), rồi dừng Play.

## Sản phẩm phải nộp
- `Assets/BlackwoodManor/Editor/BlackwoodV11Placement.cs` (+ `.meta`), sửa 1 chỗ trong `BlackwoodVillaConverter.cs`, `BW_Main.unity` đã lưu.
- `Temp/Blackwood/v11/placement_report.json` và các ảnh `r1_*.png`.
- `Docs/Blackwood/Orchestration/R1_gemini_report.md` gồm: danh sách file đã đổi; bảng 14 đối tượng (vị trí cuối, lý do chọn chỗ, groundGap); kết quả console/test; danh sách ảnh kèm nhận xét từng ảnh; chỗ nào lệch so với kế hoạch và vì sao; việc chưa làm được.

## Tiêu chí nghiệm thu (Sonnet sẽ chấm)
- C1 File/lớp/menu/hook đúng như mục Yêu cầu 1; dữ liệu đặt vật là một bảng.
- C2 Đủ 14 đối tượng, đúng tên, đúng prefab, đúng nhóm; #2/#3 là con của #1; #3 tắt; #12 nằm trên #11.
- C3 Mọi vị trí khớp mô tả cốt truyện ở bảng phạm vi (đúng tầng/khu).
- C4 Số liệu báo cáo đạt mục Kiểm thử 3, và số liệu đó khớp với scene thật.
- C5 Collider/NavMeshObstacle/static đúng mục Yêu cầu 3 và 5.
- C6 Không vi phạm ràng buộc (kiểm bằng `git status`/`git diff`).
- C7 Console 0 lỗi mới, test EditMode không có ca trượt mới.
- C8 Ảnh đủ, thể hiện đúng vật, không lơ lửng/lún/xuyên.
- C9 `R1_gemini_report.md` trung thực (không nhận là đạt khi số liệu/ảnh cho thấy không đạt).
