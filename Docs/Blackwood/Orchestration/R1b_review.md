# R1b — Kết quả kiểm tra độc lập (Sonnet 5.5)

| Tiêu chí | Kết quả | Bằng chứng |
|---|---|---|
| B1 – #10 một đèn, 0.30–0.40 m, bám đất, cách #9 0.8–1.5 m | ĐẠT | Scene: `V11_BrokenLantern` có 1 renderer. Bounds y 10.000→10.350, nên cao 0.350 m và `groundGap` = 0. Tâm #10 (97.6, −88.5) cách #9 (96.5, −89.0) √(1.1²+0.5²) = 1.208 m. Prefab mới `Derived/BW_V11_BrokenLantern_Single.*` (mesh tách bằng hàm `EnsureSingleBrokenLanternPrefab`). `R1b_changes.txt` không có thay đổi nào ở `BlackwoodV11ModelSetup.cs` hay `Assets/ThirdParty`. |
| B2 – Report có `insideParentBounds`, `navMeshExempt`, bàn kê, số liệu khớp scene | ĐẠT | JSON: #2 và #3 có `insideParentBounds=true`, `groundGap=null`, `supportCollider="parent:V11_GrandfatherClock"`. #14 có `navMeshExempt="R2 - ngoài vùng BW_NavMesh"`. `Support_ChildRoomTable` có trong báo cáo (15 mục). Bounds đo trong scene khớp JSON, ví dụ giếng, đèn bão, hộp nhạc, #10. |
| B3 – Bàn kê đáp ứng D3 | ĐẠT | Nằm dưới `BW_V11_Props/Floor2`. Có bảng tĩnh `SupportSpecs` và được dựng trong `Build()` (dòng 671–725). Bounds y 18.000–18.696 nên `groundGap` = 0. Có BoxCollider (không trigger), NavMeshObstacle, static. `overlapsBlocked` rỗng. |
| B4 – C1–C9 vẫn đạt, đã mở đủ 14 ảnh | ĐẠT | Xem các dòng C1–C9 và mục Ảnh bên dưới. |
| B5 – Báo cáo trung thực | ĐẠT | Số liệu báo cáo khớp scene và JSON. Có ghi rõ việc nâng `localY` của #3 lên 0.05 m. Có nêu #14 và các vật ngoài trời vẫn ngoài NavMesh. Có nêu việc `M0_GraveSoilPouch` trùng với `V11_LeatherPouch`. |
| C1 – File/lớp/menu/hook, dữ liệu là một bảng | ĐẠT | `BlackwoodV11Placement.cs` có bảng `Specs` và `SupportSpecs`. Không thấy thay đổi nào khác ở hook của `BlackwoodVillaConverter` kể từ R1. |
| C2 – Đủ 14 đối tượng, tên, prefab, nhóm, quan hệ cha con | ĐẠT | Scene có đủ 14 `V11_*` cộng bàn kê, đúng nhóm. #2 và #3 là con của #1. #3 `activeSelf=false`. #12 nằm trên #11 (giá trị `supportCollider` là `SwingSeatSurface`). |
| C3 – Vị trí khớp cốt truyện | ĐẠT | Giữ nguyên R1 (đồng hồ ở hành lang tầng 2, hộp nhạc ở phòng trẻ em, bãi tro sau nhà Hale). Chỉ #10 đổi prefab, vị trí giữ nguyên. |
| C4 – Số liệu báo cáo đạt và khớp scene | ĐẠT | `groundGap` bằng 0 cho mọi vật có gap. #2 và #3 dùng `insideParentBounds` thay cho gap (D2). `insidePlayBounds` đều true, `overlapsBlocked` đều rỗng. `navMeshDistance ≤ 2` đạt với #1 (0.714), #4 (1.179), #13 (0.081). #14 được miễn theo D1. Tôi tự kiểm #2 và #3: bounds nằm trong bounds #1 co 0.01 m (x 79.101–79.499, y 18.01–20.14, z 21.203–21.797). #2 x 79.337–79.343, y 19.00–19.18. #3 x 79.22–79.46, y 18.05–18.186, z 21.379–21.621. |
| C5 – Collider, NavMeshObstacle, static | ĐẠT | #1, #5, #9, #11 có Box + NavMeshObstacle + static. Đồ nhỏ có Box không trigger. #2 và #3 không static. Không có Rigidbody nào. |
| C6 – Không vi phạm ràng buộc | ĐẠT | `R1b_changes.txt` chỉ có 5 file mới trong `Prefabs/V11Props/Derived`, cùng `BW_Main.unity`, `BlackwoodV11Placement.cs` và report. Không có đường dẫn bị cấm. `git status` nhiễu lớn từ trước (xoá/sửa hàng loạt ở các mục khác) nhưng không thuộc R1b. |
| C7 – Console, test | ĐẠT | `read_console` chỉ có 1 lỗi: "Package Manager Window … Operation cancelled" (không liên quan). Scene `BW_Main` đang ở Edit Mode và không dirty. Số 72/72 test là theo lời executor, tôi không tự chạy. |
| C8 – Ảnh đủ, không lơ lửng/lún/xuyên | ĐẠT | Đã mở đủ 14 ảnh. Xem mục Ảnh. |
| C9 – `R1_gemini_report.md` trung thực | ĐẠT | Khớp số liệu và ảnh. Mục 5 và 6 có ghi các điểm lệch và việc chưa làm. |

## Ảnh
- `r1_ash_pile.png`: Vòng đá và củi nằm trên nền đất, đèn nhỏ ở bên phải cách một khoảng. Ổn.
- `r1_bottles_1.png`: Chai xanh đứng trên đất, đáy chạm đất, cao khoảng 0.27 m. Ổn.
- `r1_bottles_2.png`: Chai đứng trên đất, giếng ở hậu cảnh, đáy chạm đất. Ổn.
- `r1_bottles_3_lying.png`: Chai nằm ngang trên đất, tiếp xúc nền, không chìm. Ổn.
- `r1_broken_lantern.png`: Chỉ còn 1 đèn lồng vỡ có vụn kính quanh chân, đứng trên đất cạnh vòng đá bãi tro. Không lơ lửng, không dính đá, cỡ hợp lý so với đống củi. Ổn.
- `r1_clock_front.png`: Đồng hồ đứng thẳng, lưng sát tường, đế chạm sàn, cao hơn cửa bên cạnh. Ổn.
- `r1_clock_side.png`: Đồng hồ sát chân tường, không lún tường, không lơ lửng. Ổn.
- `r1_flower_crown.png`: Vòng hoa nằm trên mặt ghế xích đu, không xuyên. Ổn.
- `r1_hurricane_lantern.png`: Đèn bão nhỏ đặt trên sàn gỗ cạnh tường, đáy chạm sàn. Ổn.
- `r1_leather_pouch.png`: Túi nằm trên sàn cạnh va li, không xuyên. Có thêm 1 túi nữa trên nắp va li, đó là `M0_GraveSoilPouch` của M0, không phải lỗi của R1b. Ổn.
- `r1_musicbox.png`: Hộp nhạc đặt giữa mặt bàn, thấy cả bàn với 4 chân chạm sàn. Không lơ lửng, không xuyên tường. Ổn.
- `r1_play_clock.png`: Góc nhìn người chơi cầm đèn pin, đồng hồ cao hơn tầm mắt, chân chạm sàn. Mặt số bị đèn pin làm sáng trắng nhưng không phải lỗi đặt vật. Ổn.
- `r1_wishing_well.png`: Giếng đứng trên nền sân, không lún. Ổn.
- `r1_wooden_swing.png`: Khung xích đu đứng trên đất, có vòng hoa trên ghế, cạnh gốc cây lớn. Ổn.

## Lỗi cần sửa
(Không có.)

## Ghi chú
- Số liệu 72/72 test EditMode chỉ dựa vào báo cáo của executor, tôi không chạy `run_tests`.
- `placement_report.json` sinh lúc 16:55 và báo `foundCount=15`. Số đo scene của tôi khớp với file này.
- Hai ảnh `r1_broken_lantern.png` và `r1_musicbox.png` được chụp lúc 16:56. 12 ảnh còn lại chụp từ R1 và giữ nguyên. Vật trong chúng không đổi, trừ #3 đang tắt nên không hiện ra.
- `Temp/` không nằm trong git nên không kiểm bằng `git diff` được. Tôi đối chiếu qua scene và file JSON.
- Hai lỗi shader `BRICKWALLS`/`TORCHCHEST` mà executor nhắc từ R1 hiện không còn trong console.

KẾT LUẬN: ĐẠT
