# Bảng điểm & bài học — quy trình 3 vai (kịch bản v11)

Mọi vai đọc file này **trước khi bắt đầu một vòng**. Sau mỗi vòng, Opus chấm điểm (thang 10) và thêm bài học mới. Điểm dựa trên kết quả kiểm tra độc lập, không dựa trên tự khai.

## Bảng điểm

| Vòng | Vai | Điểm | Làm được | Sai sót |
|---|---|---|---|---|
| R1 | Opus (kế hoạch) | 6 | Kế hoạch đủ chi tiết, tiêu chí đo được, Gemini làm đúng phần lớn | Tiêu chí tự mâu thuẫn: `navMeshDistance ≤ 2` cho #14 dù biết NavMesh không phủ hầm; `groundGap` cho #2 dù yêu cầu nó nằm *trong* thân đồng hồ. Không soát nội dung model (BrokenLantern là 3 đèn gộp). Khởi chạy người chấm 3 lần thất bại (plan mode chặn lệnh) → tốn ~44% hạn mức Claude của Antigravity |
| R1 | Gemini XHigh | 7 | Đủ 14 vật, công cụ đúng, 72/72 test, tự nêu 2 điểm lệch | Không phát hiện model đèn lồng là 3 đèn 0.12 m; báo cáo ghi "không bỏ sót" khi còn tiêu chí chưa đạt; tự thêm bàn kê không hỏi |
| R1 | Sonnet | 8 | Bắt đúng lỗi đèn lồng + 2 chỗ lệch | Chỉ mở 3/14 ảnh |
| R1b | Gemini High | 9.5 | Đạt hết ngay lần đầu, tách mesh sạch, báo cáo trung thực | — |
| R1b | Sonnet | 9 | Mở đủ 14 ảnh, tự đo lại bounds | Không chạy lại test (giới hạn quyền) |
| R2 | Opus (kế hoạch) | 6.5 | Phạm vi gọn, tách NavMesh sang R3 | Không yêu cầu "ngõ cụt không có cửa phía sau" → đống đổ chặn lối vào `MachineRoom`; không cấm `GameFlow.Set` dù đã biết rủi ro; không cho waypoint cầu thang |
| R2 | Gemini High | 5.5 | Đúng công cụ, đúng kích thước, không chạm file cấm | Đi bộ kiểm thử bỏ dở; NRE do ép `GameFlow.Set`; ảnh Play không thấy bàn tay; đống đổ như tấm gạch lát; ván như thanh đen; báo "0 lỗi" khi có lỗi |
| R2 | Sonnet | 7 | Vẫn bắt được 4 lỗi dù mất Unity MCP | Unity MCP không khởi động (pypi) → không đo được scene; không nói thẳng việc đống đổ chặn phòng |
| R2b | Opus (kế hoạch) | 7.5 | Bắt được lỗi chặn MachineRoom, cổng tự động chặn đúng | Cho phép tay lún ≤ 60% mà không yêu cầu "nhìn thấy được ở 1 m" → tay 0.12 m lún 52% gần như vô hình; không ràng buộc độ sáng vật liệu đất |
| R2b | Gemini High | 7 | Qua cổng 40/40; xử lý MachineRoom có bằng chứng; đi bộ hết tuyến; đống đổ đẹp hơn | **Lặp lại lỗi tự khai sai ảnh**: báo "thấy rõ bàn tay" trong khi ảnh không có; gò đất trắng chói dưới đèn pin; lại ghi "không còn tiêu chí bị bỏ sót" |
| R2b | Sonnet | 9 | Chỉ chấm phần cần mắt như được giao; bắt đúng ảnh không có bàn tay; tiết kiệm bước | Chưa tự quét waypoint Bà Peake |
| R2c | Opus (kế hoạch) | 7.5 | Tiêu chí ảnh rõ (albedo, tay 1 m, tương phản), giao Medium đúng mức, tự mở ảnh thay vì gọi Sonnet | Danh sách ignore của cổng song song thiếu file font SDF Unity tự ghi khi Play → R3a/L1 bị FAIL giả |
| R2c | Gemini Medium | 8 | Sửa đúng 2 lỗi, đất nâu không chói, tay xương sáng tương phản, tự hoàn tác font SDF, qua cổng 35/35 | Mô tả ảnh Play hơi phóng đại ("nhận ra ngay các ngón") trong khi tay chỉ là đốm nhỏ ở giữa vòng sáng |
| R3a | Gemini Medium | 9 | Kiểm kê 20 mục có file:dòng, phát hiện 6 lỗi thật bằng đọc code (nhảy cóc gọi tên, mất `HasGraveSoil` khi nạp, hồi sinh ở sân, font LiberationSans, lịch 5 ô cứng, thua không có màn hình); báo FAIL cổng trung thực | — |
| L1 | Gemini Medium | 9 | 5 lớp thuần + 12 test xanh, C# 9/netstandard2.1, tự chỉ ra enum `DayPeriod` trùng cho R4 | — |
| R4 | Gemini High | 9 | Qua cổng 21/21 lần đầu, 72→92 test xanh, link file Assets cho dotnet test, chữ vào TextTable | Chưa gán `campaignConfig` vào scene (đúng phạm vi "không đụng scene", nhưng không nêu thành việc R5 bắt buộc) |
| B1 | Gemini Medium | 8.5 | 3 model đúng hình (thuyền mũi vát, lòng lõm, buồm), đo bounding, báo vật liệu mới cần Spec | Bi là cầu tròn đều (kế hoạch: hơi méo tay nặn); bảng màu xám thay vì đen → phấn kém tương phản |
| B1/R5a | Opus (kế hoạch) | 7 | Song song 2 luồng đúng luật 1 Unity | Cổng B1 không ignore file của R5a (luồng giao sau) → FAIL giả; phải cập nhật ignore của luồng đang chạy khi giao luồng mới |
| R5a | Claude Sonnet High (thay Gemini) | 9 | Tiếp quản vòng dở dang, dừng Play cũ, kiểm chứng thật trên slot 2, qua cổng 24/24 trong 13 phút, tự nêu 5 giới hạn + 1 lệch phạm vi | Tốn 100% hạn mức Claude 5 giờ + ~50% tuần (quá đắt cho người thực hiện) |
| R5a | Opus (kế hoạch) | 7 | Chuyển nhanh sang Claude khi Gemini cạn | Không đo chi phí Claude trước khi giao vòng lớn → đốt hạn mức tuần, mất luôn người chấm Opus |
| UI1 | Gemini High | 9 | Tự chụp ảnh trước/sau, sửa bố cục 2 lượt, qua cổng 21/21 trong ~27 phút, tự hoàn tác font Regular, 33 khóa vi+en đủ | HUD dựng chuỗi mỗi frame (không tệ hơn cũ) |
| UI1 | Sonnet (Claude Code) | 8.5 | Soát logic/khóa chữ/glyph/cô lập có trích dòng, rẻ (~108k token) | Không xem ảnh (Opus đã xem) |
| UI1 | Opus (kế hoạch) | 8.5 | Hẹn giờ đúng lúc đặt lại hạn mức, tự xem 5 ảnh, chấm bằng subagent thay agy | Không tách được thay đổi cũ trong file lẫn → commit kèm |
| R5b | Gemini High | 9 | Nhập 51 FBX, thay thuyền đúng đáy bể, chuỗi Ollie 12/12 bước + hiệu ứng 2,6 s, 94/94 test, cổng 23/23 trong ~25 phút | Hiện lượt chung mỗi đêm trên từng hàng em (dễ hiểu nhầm); thiếu kiểm IsPlaying ở đốm sáng; lại để Unity ghi font Regular |
| R5b | Sonnet (Claude Code) | 8.5 | Lần theo chuỗi có số dòng, nêu 3 điểm không chặn đúng | Tự nhận grep glyph có thể không chạy |
| R5b | Opus (kế hoạch) | 8.5 | Kế hoạch đủ chi tiết, phát hiện chỗ HUD 2/3 khi xem ảnh | — |
| R6 | Gemini High | 9 | Vòng lớn nhất tới giờ: tổng quát đốm sáng không làm hỏng Ollie, chuỗi Toby + đi bộ thật 0 kẹt, kiểm NavMesh waypoint, 96/96 test, cổng 27/27 (~42 phút) | Tốn ~9% hạn mức tuần + 38% 5 giờ; viên bi hơi nhỏ |
| R6 | Sonnet (Claude Code) | 9 | Lần soft-lock có dẫn chứng, phát hiện lỗi cũ counterCalmUntil theo Time.time | Không kiểm từng khoá vi/en |
| R6 | Opus (kế hoạch) | 7.5 | Kế hoạch chốt rõ (Peake không xuống hầm, lượt chung) | Prompt chép từ UI1 còn luật mâu thuẫn (Opus 13) |

## Bài học — Opus (lập kế hoạch)
1. **Soát mâu thuẫn trước khi giao:** mỗi tiêu chí số phải khả thi với điều kiện thật của map (vùng NavMesh x 45..125, z −20..50; vật nằm trong vật khác; vật trên vật khác). Ghi miễn trừ ngay trong kế hoạch.
2. **Soát nội dung model trước khi giao đặt vật** (số mảnh, kích thước thật) — mở ảnh xem trước hoặc yêu cầu Gemini báo cấu trúc prefab trước khi đặt.
3. **Vật nhỏ quan trọng (di vật, manh mối) phải có tiêu chí "nhận ra được ở 1 m dưới đèn pin"**, không chỉ kích thước/tỉ lệ lún; vật liệu phải có độ sáng hợp lý dưới đèn pin (không trắng chói).
4. **"Ngõ cụt" phải định nghĩa rõ:** không có cửa/lối ra phía sau trong 3 m; không chặn đường vào phòng nào.
5. **Luôn ghi các luật cấm đi tắt** (mục Gemini bên dưới) vào prompt.
6. **Người chấm:** chạy `agy` chế độ thường + `--settings` allow-list lệnh chỉ đọc (không `--mode plan`, không `--dangerously-skip-permissions`). Đưa sẵn file thay đổi đã tính (`R<n>_changes.txt`) để giảm số bước.
7. Mỗi kế hoạch kèm `<vòng>_gate.json` (ngưỡng số, phạm vi file, ảnh phải chụp mới) và chạy `orch_gate.py snapshot` **trước** khi giao việc. Chọn mức Gemini theo bảng độ khó trong README, không mặc định High.
8. Kiểm `agy usage` trước mỗi lần giao; Gemini 5 giờ < ~15% thì chờ đặt lại, không chạy giữa chừng.
9. **Luồng song song:** mọi cổng chạy cùng lúc với một vòng có Play phải `ignore` `Assets/BlackwoodManor/Fonts/*SDF.asset` (Unity tự ghi atlas font động khi Play) và file của luồng kia. **Giao thêm luồng mới khi luồng cũ đang chạy → thêm phạm vi luồng mới vào `ignore` của cổng cũ ngay** (rồi cập nhật hash guard).
10. Vòng chỉ sửa ảnh/vật liệu nhỏ: Opus tự mở ảnh kiểm thay vì gọi Sonnet (tiết kiệm hạn mức Claude); Sonnet để dành cho R5/R6/R8/R9.
11. **Claude qua `agy` rất đắt** (1 vòng High = 100% hạn mức 5 giờ, ~50% tuần): không dùng làm người thực hiện cho vòng lớn; mặc định chờ Gemini đặt lại.

## Bài học — Người thực hiện (Gemini và Codex — áp dụng cho cả hai)
1. **Không đi tắt khi test:** không gọi `GameFlow.Set(...)` để bỏ qua menu; vào game bằng nút Start / `BlackwoodPlaytest`.
2. **Đi bộ kiểm thử phải đi hết đường** của CLAUDE.md (kể cả 2 cầu thang lên 2ndFloor). Đoạn nào không đi được thì nói rõ, không coi là đạt.
3. **Console:** xóa console sau khi dừng Play rồi mới đọc; lỗi do script thử của chính mình cũng phải ghi ra, không ghi "0 lỗi".
4. **Soi model trước khi dùng:** số mảnh, kích thước so với người 1.7 m; model gộp nhiều vật thì tách.
5. **Ảnh phải chứng minh đúng điều kế hoạch yêu cầu** (ví dụ thấy rõ bàn tay) — chụp gần, chiếu đèn vào vật. **Mô tả ảnh chỉ những gì thật sự thấy**; không chắc thì ghi "không nhận ra được" (lỗi lặp ở R2 và R2b).
6. **Không chặn lối vào phòng/cửa**; kiểm cả cửa phía sau vật.
7. Vật liệu trông đen/sai dưới URP → thay bằng vật liệu có sẵn trong `Assets/BlackwoodManor/Materials/`.
8. Mục "việc chưa làm được" trong báo cáo phải liệt kê mọi tiêu chí chưa đạt.
9. Unity tự ghi `*SDF.asset` khi Play: nếu file đó **không** bị sửa trước vòng (xem `git status` lúc bắt đầu) thì `git checkout` lại; nếu đã sửa sẵn từ trước thì để nguyên và ghi vào báo cáo.

## Bài học — Người chấm (Codex, Claude Sonnet, Gemini — áp dụng cho mọi người chấm)
1. Mở **tất cả** ảnh của vòng, mỗi ảnh một dòng nhận xét.
2. Gom truy vấn Unity vào 1–2 lệnh `execute_code`.
3. Mất Unity MCP thì ghi rõ tiêu chí nào chỉ kiểm gián tiếp; không chấm ĐẠT những gì không kiểm được.
4. Nói thẳng hậu quả gameplay (chặn phòng, chặn đường), không chỉ ghi số đo.
- **Opus 12 (2026-12-03):** đường dẫn trong `forbidden` của cổng phải kiểm bằng `git ls-files` trước khi dùng — UI1 cấm `Scripts/Items/FlashlightItem.cs` (không tồn tại; file thật ở `Scripts/Inventory/`), nên luật cấm đó vô tác dụng.
- **Opus 13 (2026-12-03):** prompt R5b/R6 được tạo bằng `sed` từ prompt UI1 nên mang theo luật riêng của UI1 ("chỉ đổi giao diện", "không sửa BlackwoodM0Builder.cs") mâu thuẫn kế hoạch. Từ R7 dùng mẫu sạch `prompts/executor.txt` qua `orch_run.py`, không chép prompt của vòng khác.

- **Opus 14 (2026-12-03):** gate N1 trượt 3 lần vì cổng cho phép `BlackwoodNetBuilder.cs` mà không cho `.meta` Unity tự tạo — cổng giờ tự chấp nhận `.meta` của file được phép. Lỗi của người lập, không phải Gemini.

- **Opus 15 (2026-12-03, MAP):** `manage_camera` action `screenshot` với `view_position` nhìn TỪ TRÊN XUỐNG cả bản đồ (nhiều đèn + bóng đổ AdditionalLights) làm D3D12 treo (`failed to wait for fence`) và Unity CRASH. Ảnh toàn cảnh/bản đồ: KHÔNG chụp bằng camera — xuất `NavMesh.CalculateTriangulation()` + vị trí vật ra JSON rồi vẽ PNG bằng Python/matplotlib (không dùng GPU). Nếu bắt buộc chụp camera: góc hẹp, một phòng, tắt bóng đổ tạm (`QualitySettings.shadows`) trước khi chụp. Sau crash: chờ Unity mở lại, mở BW_Main, làm lại phần thay đổi scene chưa lưu (lưu scene thường xuyên).

## Bài học — Codex (từ 2026-12-03, Codex vào chuỗi)
- **Codex 1:** Model theo bảng `Tools/Orchestration/accounts.json`, không tự chọn model mạnh nhất. Tên model cũ `gpt-5.5` bị từ chối với tài khoản ChatGPT ("not supported") — dùng tên trong `~/.codex/models_cache.json` (`gpt-6.2-sol`, `gpt-6.2-astra`, `gpt-6.1-terra`).
- **Codex 2 (người chấm):** phiên chấm KHÔNG có Unity MCP (cố ý — công cụ MCP không bị sandbox chặn ghi). Mục Console ghi "BỎ QUA (không có Unity MCP)", không tính là KHÔNG ĐẠT; lỗi ở file ngoài vòng ghi vào "Ghi chú", không vào "Lỗi cần sửa".
- **Codex 3 (người thực hiện):** lệnh Unity MCP chạy ngoài sandbox — tuân thủ đủ `GEMINI.md` (kiểm `isPlaying` trước khi sửa/lưu, không lưu MapKinhDi, chỉ slot 2, không `GameFlow.Set`), không `Camera.Render` trong `execute_code`, không chụp toàn cảnh từ trên xuống (Opus 15). Không commit — Opus commit.
- **Codex 4:** báo cáo vẫn đặt tên `<R>_gemini_report.md` dù Codex làm (cổng tìm đúng tên này). Ghi rõ ở đầu báo cáo: "Người làm: Codex <model>".
- **Codex 5 (bài học từ bản chấm RL1):** soát **thứ tự đổi trạng thái rồi mới kiểm tra điều kiện** — `RunnerBot.EnterHide` đặt `IsHiding=true` trước khi hỏi `CanSeeBotNow()` (hàm này trả false khi đang trốn) nên nhánh Inspect không bao giờ chạy. Người chấm: luôn dò kiểu lỗi này ở mọi hàm có cờ trạng thái.
- **Codex 6:** vòng lặp/tập phải có lối thoát: không `return` sớm trước bộ đếm thời gian (PeakeAgent mất NavMesh → tập kẹt mãi).

## Lỗi đã gặp (tự động từ bản chấm — mọi người làm và người chấm đọc, không lặp lại)
<!-- orch_auto.py tự thêm dòng dưới đây khi một bản chấm có "## Lỗi cần sửa"; giữ 40 dòng mới nhất -->
- [MAP 03/12 · chấm: codex_personal] **Save cũ mở lại cửa hông Nhà Hale.** Builder trước đó tạo cửa này ở trạng thái mở khóa, nên `Capture` lưu ID vào `unlockedDoors`. Sau MAP, `Restore` vẫn dùng ID cũ để gỡ khóa và tắt vật cản NavMesh. Cần giữ khóa ranh giới khi nạp save đã tạo trước MAP. Cấu hì
- [MAP 03/12 · chấm: codex_personal] **Tỷ lệ tuần sân được tính theo waypoint đích.** Thời gian Peake còn ở sảnh trên đường tới Porch được tính là ở sân, còn thời gian đi từ sân về Foyer tính là ở trong nhà. Đo theo vị trí thực tế và xác nhận tỷ lệ 20–30% qua các đêm. Giá trị cấu hình 0,25 và phé
- [MAP 03/12 · chấm: codex_personal] **RL vẫn có thể bắt bot trong vùng đệm 3 m.** Vòng cập nhật chỉ đổi đích của Peake khi chạm vùng cấm, rồi vẫn gọi `CheckCatchBot` ngay trong cùng tick. Hàm bắt chỉ loại bot nằm trong hộp an toàn của `RLConfig`. Một bot ở phần đệm ngoài hộp vẫn có thể bị bắt nế
- [MAP 03/12 · chấm: codex_personal] **Lệnh `Refresh TextTable Only` có thể xóa khóa đang dùng.** Lệnh mới gọi `FillText`, sau đó lưu kết quả của `RemoveAllExcept`. Khóa `story.hud.day_header` có trong asset hiện tại nhưng thiếu trong danh sách nguồn của builder. Chạy lại menu có thể làm mất chữ 
- [MAP 03/12 · chấm: codex_personal] **Trigger cửa chính bỏ luôn cập nhật tiến trình bản B.** `return` chạy trước `SetFlag` và `SetStage`, nên lần đầu qua cửa không ghi `EnteredHouse` hoặc chuyển sang `Stage1_GroundFloor` qua trigger này. Giới hạn điều kiện bản B vào thao tác đóng khóa và phụ đề 
- [MAP 03/12 · chấm: codex_personal] **Peake mở mọi cửa chưa khóa trong vùng dò, kể cả cửa bên cạnh hoặc sau vách.** `OverlapSphereNonAlloc` lấy collider trên mọi layer rồi gọi `OpenByAI` mà không kiểm tra cửa có chắn đường đi hay bị vách che. Điều này có thể làm thay đổi trạng thái cửa ở phòng P
- [MAP 03/12 · chấm: codex_personal] **Bản arena cuối thiếu lượt chạy thử 10 phút theo kế hoạch.** Lượt ngắn xác nhận hai dòng lỗi NavMesh đã biến mất, còn lỗi lưu timers cần được xác minh trong lần chạy lại. Sửa mô tả “0 lỗi” của lượt cũ trong báo cáo và changelog. Báo cáo sau sửa · Log Player ·
- [RL1b 03/12 · chấm: codex_personal] `Assets/BlackwoodManor/Scripts/AI/RL/RunnerBot.cs:289` — Kiểm tra tầm nhìn khi bot vào chỗ trốn cần tính cả trạng thái choáng. `PeakeAgent.cs:460` chỉ công nhận tầm nhìn khi hết choáng, còn `CanSeeBotNow()` ở dòng 411–425 chỉ kiểm tra hình học và trạng thái tr
- [RL1b 03/12 · chấm: codex_personal] `Docs/Blackwood/Orchestration/RL1b_gemini_report.md:28` — Lượt smoke đủ 10 phút huấn luyện nhưng trainer quá hạn dừng mềm và bị buộc dừng với mã 1. `Player-1.log:26–27` còn ghi lỗi ghi dữ liệu và ngắt gRPC. Cần một lượt chạy đáp ứng tiêu chí không lỗi, vẫn ghi
- [YL1 03/12 · chấm: claude] `YoloDataCapture.cs:312-318, 326-328`: nhãn `door` có thể rơi vào vùng không có cửa khi khung bị cắt mép (ảnh 23 và 43). Hàm `VisibleClippedDoor` được nới lỏng cho cửa bị cắt nên cho qua cả khung sai. Với 9.145 khung `door` chiếm áp đảo, nhãn sai này có thể là
- [YL1 03/12 · chấm: claude] `dataset_stats.json`: `wisp` chỉ có 83 khung ở val nhưng 492 ở test, và test gần như toàn cảnh ban ngày (chỉ 1 nhóm đêm). Chỉ số test sẽ lệch về `peake`, `door` và `wisp` ở bếp. Chia lại có tính đến lớp hiếm hoặc nhiều nhóm đêm hơn sẽ đáng tin hơn. Báo cáo đã 
