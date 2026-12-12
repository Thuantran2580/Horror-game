# MAP — Kết quả kiểm tra độc lập

| Mục | Kết quả | Bằng chứng |
|---|---|---|
| 1. Phủ kế hoạch | ĐẠT (có điểm yếu ở ảnh) | Xem bảng chi tiết dưới đây. |
| 2. Code review | ĐẠT (có lưu ý) | Không thấy soft-lock hay lỗi null chắc chắn. Chi tiết ở "Ghi chú". |
| 3. Ảnh | ĐẠT một phần | 3/5 ảnh chứng minh rõ. `map_peake_courtyard.png` yếu, `map_top_before.png` chỉ đúng khi đọc kèm báo cáo. |
| 4. Console | BỎ QUA | Unity MCP từ chối quyền `read_console` trong phiên chấm này. Chỉ dựa vào báo cáo ("0 lỗi") và không kiểm được. |
| 5. Trung thực | ĐẠT (có lưu ý) | Không thấy khẳng định nào vượt bằng chứng. Hai điểm cần đọc kỹ ở "Ghi chú". |

**Phủ kế hoạch từng mục**

| Mục | Kết quả | Bằng chứng |
|---|---|---|
| 1. Danh sách điểm dùng tới | Đã làm | Bảng 30+ dòng ở báo cáo mục 1, đủ Ollie, Toby, chỗ trốn, pin và đường đi. |
| 2. Vùng chơi mới + `MAP AREA` | Đã làm | `before=5219.05`, `after=3641.74`. Ảnh `map_top_after.png` đúng vùng chữ I (Nhà Hale, sân, dinh thự). |
| 3. Chặn phần thừa | Đã làm | `Bound_N` ở z=29, `Bound_S` ở z=-94 (`BlackwoodVillaConverter.cs:983-984`). Có hàng rào, cổng `[E] Khóa rồi` (ảnh `map_boundary.png`), khóa 4 cửa thừa, fog và far-clip ghi số cũ/mới. |
| 4. Peake ra sân | Đã làm | `HousekeeperAI.cs` có `CourtyardPatrolScheduler`, `IsInHaleForbiddenZone`, `TryOpenDoorAhead`. Config có nhóm "Tuần ngoài sân". Tỉ lệ đo 24,2% và 24,3%. Bà dừng cách cửa Hale 6,6 m. |
| 5. RL | Đã làm | `PeakeAgent.cs` chặn bắt bot trong vùng đệm 3 m. Có gói `bw_rl_env.zip` và smoke 10 phút. Báo cáo ghi lượt cuối chạy 600,9 giây, 76.000 bước. |
| 6. Hồi quy | Đã làm | Báo cáo nêu Ollie 12/12, ending 10/10, AUTOWALK R6 3/3, EditMode 122/122. |
| 7. Hai log + hướng dẫn | Đã làm | Cổng xác nhận các file CHANGELOG và HUONG_DAN_CHOI có thay đổi. |

## Ảnh
- `map_top_before.png`: Một ô NavMesh xanh ngọc nhỏ ở phía bắc (dinh thự) nằm giữa tán cây tối, có khung đỏ vùng mới. Không có Nhà Hale và sân, nên không so sánh trực quan được với "after".
- `map_top_after.png`: Biểu đồ matplotlib có số m² trước/sau. Thấy vùng chữ I gọn: dinh thự (2 tầng), sân với 4 điểm vàng, cổng khóa `[E]`, Nhà Hale với vòng đệm 3 m. Đủ để chứng minh phạm vi vùng chơi.
- `map_boundary.png`: Góc nhìn người chơi tới cổng sắt, dòng `[E] Khóa rồi` đọc rõ. Có song gỗ cong và sương phía sau, không thấy vật lơ lửng hay lún. Đèn pin chói ở giữa nhưng chấp nhận được.
- `map_peake_courtyard.png`: Bà Peake đứng giơ tay trong vệt đèn pin, HUD "Chập tối". Nền quá tối nên không nhận ra đây là sân hay trong nhà. Ảnh không chứng minh được vị trí, phải dựa vào log `PEAKE COURTYARD OK`.
- `map_rl_arena.png`: Bản vẽ NavMesh thu gọn gồm dinh thự, sân và Nhà Hale (viền xanh lá), kèm các điểm mốc và chỗ trốn. Ảnh bị cắt nửa dưới Nhà Hale nhưng đủ để thấy đoạn sân đã nằm trong arena.

## Lỗi cần sửa
Không có lỗi chặn.

## Ghi chú
- **Soft-lock:** không thấy. `Bound_S` cao y 9..19 nên không chặn hầm Toby ở y≈-3. Lượt AUTOWALK R6 tới Phòng Tám Người báo qua. Cửa còn lại có chìa hoặc khóa vĩnh viễn nên `Restore` giữ khóa không làm kẹt đường.
- **Cửa NavMeshObstacle:** `DoorInteractable.cs:SetupObstacle` thêm `NavMeshObstacle` có carving vào mọi cửa lúc `Awake`. Chỉ bật khi cửa khóa và đóng. Hơi rộng so với phạm vi MAP nhưng có test và playtest xanh.
- **Chặn sớm:** khi Peake đang đuổi người chơi trong Hale thì `Sense()` chặn tầm nhìn bằng `blockSightForRetreat` và `haleRetreatUntil` (4,5 giây). Hợp lý và đúng ý "người chơi chạy về Hale vẫn an toàn".
- **Điều kiện:** `StoryTrigger.cs` bỏ khóa cửa chính ở bản B bằng `GameFlow.VerticalSliceM0`, đúng yêu cầu "cửa chính mở thông".
- **Khóa chữ:** `prompt.locked_gate` đã có trong `BW_TextTable.asset:1944` (vi, en không xem hết). Không thấy glyph cấm trong các file AI đã quét.
- **Lưu ý đọc báo cáo:** `before` 5219 m² không gồm Nhà Hale và sân Nam (báo cáo có nói), nên "thu hẹp" 30% không phải so sánh cùng phạm vi.
- **Chạy 10 phút:** kế hoạch yêu cầu `train_peake.ps1 -Minutes 10`. Lượt cuối dùng `run_train.py` (1 env). Báo cáo ghi rõ, không phải che giấu.
- **Không kiểm:** không bước nào trong đợt chấm này chạy lại playtest hay Console vì giới hạn quyền. Ba mục này dựa vào báo cáo và log đã lưu.

KẾT LUẬN: ĐẠT
