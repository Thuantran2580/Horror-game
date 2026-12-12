# R1 — Kết quả kiểm tra độc lập (Sonnet 5.5)

| Tiêu chí | Kết quả | Bằng chứng |
|---|---|---|
| C1 File/lớp/menu/hook | ĐẠT | [BlackwoodV11Placement.cs](file:///D:/github/Fork/refactored-adventure/Assets/BlackwoodManor/Editor/BlackwoodV11Placement.cs) có namespace `Blackwood.EditorTools`, `Build(Transform)` idempotent (dòng 297-306) và bảng tĩnh `Specs` (dòng 52-239). Menu `0d. Place V11 Props` (dòng 263) từ chối khi Play hoặc scene khác `BW_Main`. `Report()` ở dòng 520. Hook `log.Add(BlackwoodV11Placement.Build(root));` đúng 1 dòng trong `BlackwoodVillaConverter.cs`, sau dòng M0 (diff-of-diffs trong `R1_changes.txt`). |
| C2 14 đối tượng, tên, prefab, nhóm, cha/con | ĐẠT | Đủ 14 đối tượng `V11_*` trong 6 nhóm; tên và prefab nguồn đúng (kiểm bằng `execute_code` chỉ đọc). #2 và #3 là con của #1, #3 `activeSelf=false`. #12 nằm trên mặt ghế #11 (`supportCollider=SwingSeatSurface`, y=10.255). Cha của `BW_V11_Props` là `BW_Conversion`. |
| C3 Vị trí khớp cốt truyện | ĐẠT (có lưu ý) | #1 ở hành lang tầng 2 (x79.3, y18, z21.5). #4 ở Room_TreEm. Giếng cách mốc sân 5 m. Chai cách giếng 5.9/8.0/10.2 m. #9 và #10 sau Nhà Hale (z≈−89), #10 cách #9 1.21 m. #11 ở x49 trong Bound_W. Lưu ý: #14 nằm trong Nhà Hale cạnh cửa `Villa1_Door_B_4`, chưa đối chiếu được với `MapDuoiLongDat`. |
| C4 Số liệu đạt Kiểm thử 3 và khớp scene | KHÔNG ĐẠT | #14 có `navMeshDistance = 70.401` trong `placement_report.json` (dòng 363), trong khi #14 là đồ trong nhà phải ≤ 2. #2 có `groundGap = 1.0` (dòng 48), nằm ngoài [−0.01, +0.02]. Các số khác khớp scene: 13/14 `groundGap=0`, `insidePlayBounds` 14/14 đúng, `overlapsBlocked` 14/14 rỗng. #1/#4/#13 có navMesh 0.714/1.179/0.081 nên đạt. |
| C5 Collider/Obstacle/Static | ĐẠT | #1, #5, #9, #11 có BoxCollider và NavMeshObstacle `carving=true`. 10 đối tượng nhỏ còn lại có BoxCollider không trigger, không có Obstacle. Không có Rigidbody. #2 và #3 không static (`st=False`), các đối tượng còn lại static. |
| C6 Không vi phạm ràng buộc | ĐẠT (có lưu ý) | Các file mới và đổi ngoài giao phẩm do planner viết gồm Docs/Orchestration và Tools/Orchestration. Phần executor đổi là `BlackwoodV11Placement.cs` (+`.meta`), một dòng hook ở `BlackwoodVillaConverter.cs`, `BW_Main.unity` và `R1_gemini_report.md`. Không thấy chạm `ThirdParty`, `TMP`, `Plugins`, `GhostAI`, `Scenes/Source`, `ModelSetup`, `M0Builder`. Lưu ý: executor thêm `Support_ChildRoomTable` vào scene, một vật ngoài danh sách 14 (xem lỗi 4). |
| C7 Console và test | ĐẠT (không kiểm lại được test) | `read_console` lúc này trả 0 lỗi. Executor khai 72/72 test EditMode đạt. Tôi không chạy lại test vì ở chế độ chỉ đọc. |
| C8 Ảnh | KHÔNG ĐẠT | Đủ 14 file `r1_*.png`. Tôi mở xem 3 ảnh: `r1_clock_front.png` đạt, `r1_hurricane_lantern.png` đạt (đèn đứng trên sàn, không lơ lửng). `r1_broken_lantern.png` có 3 đèn nhỏ cao 0,117 m xếp hàng, nhìn không giống "đèn lồng của Rosie", kích thước không hợp lý. Chưa xem 11 ảnh còn lại. |
| C9 Báo cáo trung thực | ĐẠT (có lưu ý) | Mục 5 của báo cáo tự thừa nhận #14 navMesh 70,4 và #2 groundGap 1,0, và số liệu báo cáo khớp scene. Nhưng mục 6 ghi "không có hạng mục nào bị bỏ sót" trong khi tiêu chí C4 chưa đạt. |

## Lỗi cần sửa
1. **#14 `V11_HurricaneLantern` vi phạm `navMeshDistance ≤ 2`.**
   - Bằng chứng: `placement_report.json` dòng 363 ghi 70.401. Đèn đặt ở (74.2, 10.5, −90.4), ngoài vùng NavMesh x 45..125, z −20..50.
   - Việc cần yêu cầu: đặt lại #14 ở một đầu lối xuống tầng hầm nằm trong vùng NavMesh hiện có, hoặc có xác nhận rõ ràng của planner rằng ngoại lệ này được chấp nhận. Sau đó chạy lại `Report()` và `navMeshDistance` phải ≤ 2.
2. **#2 `V11_PocketWatch` có `groundGap = 1.0`.**
   - Bằng chứng: report dòng 48. Đồng hồ bỏ túi lơ lửng 1 m so với sàn, raycast bắt sàn chứ không bắt thân đồng hồ.
   - Việc cần yêu cầu: thêm mặt đỡ bên trong thân đồng hồ (collider "kệ" nhỏ) hoặc sửa `Report()` để tính gap của #2 theo mặt đỡ đó. Mục tiêu là gap trong [−0.01, +0.02].
3. **#10 `V11_BrokenLantern` có kích thước không hợp lý.**
   - Bằng chứng: bounds 0.397×0.117×0.370 m, là 3 đèn xếp ngang (`r1_broken_lantern.png`).
   - Việc cần yêu cầu: tách hoặc ẩn bớt để chỉ còn 1 đèn, hoặc scale ra cỡ ~0.3–0.4 m mà không sửa `ModelSetup`. Chụp lại ảnh sau khi sửa.
4. **`Support_ChildRoomTable` là vật phụ thêm vào scene ngoài 14 đối tượng của kế hoạch.**
   - Việc cần yêu cầu: planner quyết định chấp nhận hay dùng đồ có sẵn trong phòng. Nếu chấp nhận thì ghi chú vào kế hoạch.
5. **Báo cáo kết luận chưa nhất quán.** Mục 6 phải ghi rõ #14 (navMesh) và #2 (groundGap) là hạng mục chưa đạt thay vì "không bỏ sót".

## Ghi chú
- Đã xem 3 trong 14 ảnh `r1_*.png` (`clock_front`, `hurricane_lantern`, `broken_lantern`). Còn lại chưa thẩm định nên C8 chưa thể ĐẠT chắc chắn.
- Không kiểm lại được kết quả 72/72 test EditMode vì tôi không được phép chạy test.
- Console hiện có 0 lỗi, nên không xác nhận được hai lỗi "đã có trước" (ArnoldStandardSurface) mà executor nhắc tới.
- Chưa tự đối chiếu #14 với vị trí chính xác của `Map/MapDuoiLongDat`. Tôi chỉ dựa trên vị trí và mô tả trong code và báo cáo.
- Không tự tính lại groundGap bằng raycast riêng. Tôi dùng số liệu báo cáo, và số đó khớp với trạng thái scene (tên, nhóm, collider, static).

KẾT LUẬN: KHÔNG ĐẠT
