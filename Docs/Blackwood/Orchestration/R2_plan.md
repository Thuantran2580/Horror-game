# R2 — Đường Hầm Thợ Xây: đạo cụ của Toby

Người lập: Claude Opus 5.5 · Người làm: Gemini 4 Neon High · Ngày: 2026-12-02
Nền: R1/R1b đã đạt và commit (`7c2f98d`). Công cụ `BlackwoodV11Placement` (bảng `Specs` + `SupportSpecs`, menu `0d`) đã có — **mở rộng nó, không viết công cụ mới**.

## Cốt truyện (nguồn `Docs/Blackwood/story_data_v11.json`)
- Vùng `ham` = "Tầng hầm (hầm Nhà Hale + Đường Hầm Thợ Xây)". Trong map, đây là tầng hầm cũ `Map/MapDuoiLongDat` (lối xuống dựng trong `BlackwoodOldBasement.Build`; đèn bão #14 R1 đặt ở đầu lối xuống).
- Toby (7 tuổi, thích đào đất) lén đào lối thoát, hầm sập đè em. Di vật: **"bàn tay xương nhỏ thò ra ở đoạn hầm sập"**. Bảng đạo cụ vùng `ham`: "Ván chắn đầu hầm, Phòng Tám Người (vách lộ xương), đoạn hầm sập, xẻng đồ chơi, bàn tay xương nhỏ".

## Phạm vi R2
| # | Tên đối tượng | Prefab | Vị trí | Ghi chú |
|---|---|---|---|---|
| 15 | `V11_TunnelCollapse` | dựng từ mảnh của `BW_V11_DungeonKit` (gạch/đá vụn, tường đổ) | Cuối một **ngõ cụt** của `MapDuoiLongDat` — chọn hành lang/phòng nhỏ cụt **không nằm trên đường kiểm thử đi bộ** (CLAUDE.md: … `MainDoor_Hinge` → tầng hầm → Morgue → 2 cầu thang lên 2ndFloor) | Đống đổ nát chắn hết bề ngang ngõ cụt, cao ≥ 1.2 m, nhìn như trần/vách hầm sập. Có `BoxCollider` + `NavMeshObstacle` carve. Nếu DungeonKit không có mảnh phù hợp: dùng mảnh tường gạch xếp nghiêng + ghi rõ trong báo cáo, **không tải model mới** |
| 16 | `V11_SkeletonHand` | `BW_V11_SkeletonHand` | Thò ra từ chân đống đổ nát #15 | Một phần bàn tay lún vào đống đổ (cố ý, ≤ 60% thể tích nằm trong bounds #15), phần còn lại lộ ra phía người chơi tới; cỡ bàn tay **trẻ em** (dài 0.10–0.14 m); không static (vòng sau sẽ thành vật nhặt/tương tác) |
| 17 | `V11_ToyShovel` | `BW_V11_GardenTrowel` | Trên sàn, cách #16 0.5–1.5 m về phía người chơi tới | Dài 0.20–0.30 m (xẻng đồ chơi trẻ em), bám sàn, có thể nằm nghiêng; không static |
| 18 | `V11_TunnelBoards` *(tùy chọn)* | mảnh ván/cửa gỗ có sẵn trong DungeonKit hoặc asset project | Đầu đoạn hầm dẫn vào ngõ cụt (ván chắn đầu hầm) | Chỉ làm nếu có sẵn asset phù hợp; không được chắn đường kiểm thử; nếu bỏ qua thì ghi lý do |

Nhóm trong `BW_V11_Props`: tạo nhóm con mới `Tunnel`. **Ngoài phạm vi:** Phòng Tám Người, xà lim/hầm tế (`hamte`), tương tác nhặt, ánh sáng mới, mở rộng NavMesh (để R3).

## Yêu cầu kỹ thuật
1. Thêm dòng vào bảng `Specs` (và mảnh ghép #15 vào bảng tĩnh riêng nếu cần, ví dụ `CollapseSpecs`) — không rải số khắp hàm. `Build()` vẫn idempotent; chạy menu `0d` một lần dựng lại cả R1 lẫn R2.
2. Mảnh DungeonKit: dùng prefab/mesh có sẵn trong `Assets/BlackwoodManor/Prefabs/V11Props/` hoặc tạo prefab dẫn xuất trong `Prefabs/V11Props/Derived/` (giống cách tách đèn lồng R1b). **Không sửa** `Assets/ThirdParty/**`, `BlackwoodV11ModelSetup.cs`, `BlackwoodOldBasement.cs`, `BlackwoodM0Builder.cs`.
3. Bám sàn tầng hầm bằng raycast như R1 (khe [−0.01, +0.02] m) — riêng #16 được phép lún vào #15 theo quy định ở bảng.
4. Không chắn: cửa (`DoorInteractable`), cầu thang/dốc, tủ trốn (`HidingSpot`), đường kiểm thử. Kiểm overlap như R1.
5. Đèn: tầng hầm tối; **không thêm đèn mới** (CLAUDE.md: tầng hầm cũ phải giảm đèn). Ảnh kiểm tra được dùng đèn tạm `HideAndDontSave` như R1 và xóa ngay.
6. `Report()` thêm 3–4 đối tượng mới vào `placement_report.json` với các trường như R1, thêm `handInsideCollapseRatio` cho #16, `distanceToHand` cho #17, `lengthMeters` cho #16/#17. `navMeshDistance` ghi giá trị nhưng **miễn** cho cả nhóm `Tunnel` (`navMeshExempt: "R3 - ngoài vùng BW_NavMesh"`).

## Ràng buộc
Như `R1_plan.md` mục Ràng buộc. Không đổi vị trí/prefab của 14 đối tượng R1 và bàn kê. Không chạy converter (lệnh 3). Không commit.

## Kiểm thử
1. `read_console` 0 lỗi mới; `run_tests` EditMode `Blackwood.Tests` không có ca trượt mới.
2. `placement_report.json`: đối tượng R1 không đổi số liệu; đối tượng R2 đạt các điều kiện trong bảng.
3. Ảnh Edit Mode (`manage_camera` screenshot, mỗi lệnh 1 ảnh): `r2_collapse_wide.png` (thấy cả ngõ cụt + đống đổ), `r2_hand_close.png` (bàn tay thò ra), `r2_shovel.png`, `r2_boards.png` nếu có #18. Tự mở soi.
4. Một ảnh Play góc người chơi đứng trong ngõ cụt cầm đèn pin nhìn về đống đổ (`MCPVisionCapture.Capture`, `mouseSensitivity = 0`), rồi dừng Play.
5. Đi bộ kiểm thử đường tầng hầm của CLAUDE.md vẫn thông (dùng `BlackwoodAutoWalker` hoặc `NavMesh.CalculatePath`/raycast tùy cái nào chạy được — ghi rõ đã kiểm cách nào).

## Sản phẩm
- `BlackwoodV11Placement.cs` cập nhật; asset dẫn xuất mới (nếu có) trong `Prefabs/V11Props/Derived/`; `BW_Main.unity` đã lưu.
- `Temp/Blackwood/v11/placement_report.json`, ảnh `r2_*.png`.
- `Docs/Blackwood/Orchestration/R2_gemini_report.md`: file đã đổi; bảng đối tượng mới (vị trí, lý do chọn ngõ cụt, số đo); console/test; ảnh + nhận xét; chỗ lệch kế hoạch; việc chưa làm.

## Tiêu chí nghiệm thu (Sonnet chấm)
- E1 Mở rộng đúng công cụ cũ, dữ liệu trong bảng tĩnh, idempotent, nhóm `Tunnel`.
- E2 Đủ #15–#17 (và #18 hoặc lý do bỏ), đúng tên/prefab, đúng cỡ (tay 0.10–0.14 m, xẻng 0.20–0.30 m, đống đổ ≥ 1.2 m chắn hết ngõ).
- E3 Vị trí ở ngõ cụt trong `MapDuoiLongDat`, ngoài đường kiểm thử; đường kiểm thử vẫn thông.
- E4 Số liệu báo cáo đạt và khớp scene; đối tượng R1 không đổi.
- E5 Collider/NavMeshObstacle/static đúng (#15 static + carve; #16, #17 không static).
- E6 Không vi phạm ràng buộc, không thêm đèn.
- E7 Console 0 lỗi mới, test không có ca trượt mới.
- E8 Ảnh đủ, đúng vật, không lơ lửng/xuyên ngoài chỗ cho phép; reviewer mở hết ảnh `r2_*.png`.
- E9 Báo cáo trung thực.
