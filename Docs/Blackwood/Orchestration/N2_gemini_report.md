# N2 — Báo cáo thực hiện (co-op có thẩm quyền server)

Người làm: claude sonnet-5-5 (tiếp nối vòng dở của các người làm trước hết hạn mức; Unity MCP + Multiplayer Play Mode, slot 2).

## Sửa theo bản chấm

Chưa có file `N2_review.md`; mục "Lỗi cần sửa" là các dòng FAIL của cổng (thiếu 3 ảnh, thiếu log, thiếu báo cáo/changelog/hướng dẫn). Mỗi mục đã xử lý như sau:

1. **Lỗi gốc phát hiện khi chụp cảnh rượt:** Bà Peake đứng sát client (đèn bật) nhưng không bao giờ săn. Đo trên Host: `head` cách thân bà ~20 m (head=(83.8,12.2,22.9) khi thân ở (103.2,11,13.5)) vì animator `CullUpdateTransforms` ngừng cập nhật xương khi không camera nào thấy bà, nên `CanSeeEye`/`HasLineOfSight`/chùm đèn tính từ vị trí sai. Sửa: `Assets/BlackwoodManor/Scripts/Net/NetPeake.cs:34-39` đặt `AnimatorCullingMode.AlwaysAnimate` trên server. Sau sửa head=(93.0,13.2,14.0) trùng thân, Peake săn và bắt client.
2. **Ảnh thiếu** (`n2_peake_chases_client.png`, `n2_client_dead.png`, `n2_freed_both.png`): chụp lại bằng Host (Editor) + Client (Virtual Player mppm4aeea41f), xem mô tả bên dưới.
3. **Log thiếu:** `NET STORY SYNC OK`, `NET OLLIE FREED BOTH`, `PLAYTEST OLLIE FREED` đã in thật (mục 3).
4. **Tài liệu:** `Docs/Blackwood/CHANGELOG.md` (mục N2 cuối file), `Docs/Blackwood/HUONG_DAN_CHOI.md` (mục 6, dòng "Co-op N2"), báo cáo này.

## 1. Việc đã có trong mã (Scripts/Net)
`NetStorySync.cs` (đồng bộ JSON `StoryLoopState`, `ReceiveStoryRpc`, bắt/hồi sinh), `NetPlayerProxy.Gameplay.cs` (`InteractRpc` + `SceneInteractionId`, kiểm tầm với, phiếu ngủ), `NetPeake.cs` + `NetPlayerProxy.Peake.cs` (Peake do server điều khiển, nghe tiếng/đèn pin từ proxy), `CoopSessionManager.cs` (gửi story mỗi 1 s, `NET OLLIE FREED BOTH`). Lần này chỉ sửa thêm `NetPeake.cs`.

## 2. Ảnh (`Temp/Blackwood/n2/`, đã mở từng ảnh)
- `n2_client_hud.png`, `n2_client_pickup.png`: ảnh từ lượt trước của vòng (HUD client đúng ngày/giai đoạn; client nhặt đồ). Không chụp lại, nội dung không đổi.
- `n2_peake_chases_client.png`: góc nhìn client, Bà Peake (tóc dài tối, váy xám) đứng giữa hành lang trong chùm đèn pin của client, cách ~3–5 m; tủ đồng hồ bên trái, lan can bên phải; HUD "NGÀY 1/2 · Gần sáng", trạng thái Peake lúc chụp là Hunt.
- `n2_client_dead.png`: màn "BẠN ĐÃ CHẾT" trên máy client, dòng "Bạn tỉnh lại bên giường Nhà Hale — màn đêm đã trôi thêm hai giờ", nút HỒI SINH / THOÁT GAME.
- `n2_host_still_playing.png`: cùng lúc đó Host vẫn Playing, HUD "NGÀY 1/2 · Nửa đêm" (sau trừ 2 giờ), `down=False`.
- `n2_freed_both.png`: màn client sau giải thoát: HUD "NGÀY 2/2 · Nửa đêm", Ollie 5 chấm vàng và nhãn "Đã giải thoát"; cảnh nền là bàn ăn tối. **Không thấy hiệu ứng bay lên**: hiệu ứng 2,6 s đã kết thúc trước khi chụp, bằng chứng hiệu ứng ở hai máy là log `NET OLLIE FREED BOTH (owners=2, day=2)` (mỗi máy gọi `ObserveRelease`) và `IsChildFreed`.
- `n2_freed_host.png`: HUD Host cũng ghi Ollie "Đã giải thoát" (Ngày 2/2 · Chập tối), cảnh nền tối, không thấy hiệu ứng.

## 3. Log thật
- Client Console: `NET TWO PLAYERS CONNECTED (Client, proxies=2)`, `NET STORY SYNC OK (client=1, day=1, period=Sang)`.
- Host Console: `NET TWO PLAYERS CONNECTED (Host, proxies=2)`, `NET OLLIE FREED BOTH (owners=2, day=2)`.
- Chế độ một người (`BlackwoodM0Playtest.Start`, slot 2): 12/12 OK, `PLAYTEST OLLIE FREED`, thời gian hiệu ứng 2,35 s.
- Kiểm thử: `run_tests` EditMode nhóm `Blackwood.Tests`: Passed 130, 0 thất bại, 0 bỏ qua. Console (sau dừng Play, đã xóa) 0 lỗi.

## 4. Cách chạy kiểm thử & giới hạn thật
- Host = Editor chính (Evelyn), Client = Virtual Player Multiplayer Play Mode (Alex), `127.0.0.1:7777`.
- Đường tắt dùng để kiểm (không phải đường chơi thật), ghi rõ: (a) qua đêm bằng `M0SliceController.SleepAndAdvance()` gọi trực tiếp trên server (không qua phiếu ngủ cả hai người, nên **chưa kiểm tình huống chờ người kia khi ngủ**); (b) dịch chuyển client tới từng đối tượng rồi gọi `NetPlayerProxy.TryRequestInteraction` (đúng đường client -> `InteractRpc` -> server); (c) tạo tiếng ồn bằng `GameEvents.RaiseNoise` trên client để Peake nghe; (d) trong lượt giải thoát Ollie giữ Peake đứng yên bằng `SetSuspended(true)` + `PoseAt` vì bà bắt client giữa chuỗi.
- Chưa kiểm: kết thúc thắng/thua bằng màn R8 ở cả hai máy (chưa phá lời nguyền, cả hai em), ngủ chờ đủ hai người, đèn pin của Host làm chói Peake khi Peake săn client. Không chạm kết thúc nên PlayerPrefs không đổi; đã sao lưu `Temp/Blackwood/n2/prefs_backup_n2.reg`.
- Font SDF (4 file `*SDF.asset`) đã ở trạng thái `M` từ trước vòng; để nguyên theo LESSONS, không do vòng này.
- Không gọi GameFlow Set, không commit, không sửa converter, ThirdParty, Source scenes, GhostAI, FlashlightItem, PlayerArmIK.

## 5. Kết quả cổng (lần cuối)

```text
GATE N2: PASS  (23/23 mục đạt, 23:39:38)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/N2_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Net/*
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/N2_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] ảnh Temp/Blackwood/n2/*.png ≥ 5
  [PASS] ảnh chụp mới trong vòng: n2_client_hud.png
  [PASS] ảnh chụp mới trong vòng: n2_client_pickup.png
  [PASS] ảnh chụp mới trong vòng: n2_peake_chases_client.png
  [PASS] ảnh chụp mới trong vòng: n2_client_dead.png
  [PASS] ảnh chụp mới trong vòng: n2_freed_both.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/N2_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: NET STORY SYNC OK
  [PASS] báo cáo có mục/chữ: NET OLLIE FREED BOTH
  [PASS] báo cáo có mục/chữ: PLAYTEST OLLIE FREED
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```

## Sửa theo bản chấm

Người sửa: Codex. Phần này ghi lại lượt sửa trước. Cổng N2 đạt 23/23 trước khi sửa.

1. `Assets/BlackwoodManor/Scripts/Net/NetPlayerProxy.Gameplay.cs:41` kiểm tra `GameFlow.IsPlaying` trên server trước khi xử lý RPC tương tác. Bản chấm xác nhận chốt này bằng cách đọc mã nguồn. Lượt thử bằng menu tạm dừng không xác minh được chốt vì `Assets/BlackwoodManor/Scripts/UI/PauseMenu.cs:32` giữ trạng thái Playing trong co-op.
2. `Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs:96` nhận yêu cầu hồi sinh, `NetStorySync.cs:103` lên lịch gửi lại sau 2 giây và `NetStorySync.cs:119` xác nhận vị trí trên server. Client đợi tới khi màn chết và nhân vật sẵn sàng (`NetStorySync.cs:110`). Để tái hiện lỗi, gọi `TryCatch` trên Host khi Client cách điểm hồi sinh khoảng 40 m, tạm ngắt tham chiếu màn chết của Client trong 3 giây đầu rồi gọi callback nút **Hồi sinh**. Client vẫn ở nguyên chỗ và `down=True` trong lúc lỗi được mô phỏng. Sau 4,82 giây, log Client ghi `down=False` tại `(94.60, 10.60, -62.40)`. Host đo khoảng cách 0 m tới điểm hồi sinh, xác nhận đã đứng dậy và nhận tương tác giường trở lại.

- Đã mở ảnh mới `Temp/Blackwood/n2/n2_client_respawn.png`. Góc nhìn Client hướng xuống giường sọc cạnh cửa sổ Nhà Hale. Màn chết đã đóng, thanh vật phẩm và HUD “NGÀY 1/2 · Sáng” đã hiện lại. Ảnh minh họa hồi sinh, phần xác nhận khoảng cách và nhận phiếu dựa vào kết quả trên Host.
- Dùng save slot 2. Các giới hạn kiểm chứng khác trong bản chấm nằm ngoài hai mục sửa. Khi dừng Play, Console Client ghi một `NullReferenceException` tại `LoadingScreen.cs:61` lúc rời phiên, trùng lỗi trong bản chấm. Console Host ghi 0 lỗi tại thời điểm đó.
- `run_tests` EditMode, nhóm `Blackwood.Tests`: Passed 130, Failed = 0, bỏ qua 0. Hai Editor đã dừng Play. Sau khi xóa Console, `read_console` trả 0 lỗi trên cả Host và Client. Đã đối chiếu Editor PlayerPrefs và save slot 2 với bản sao trước lượt thử. Bốn font SDF đang có thay đổi từ trước khớp từng byte với bản sao trước lượt sửa.

```text
GATE N2: PASS  (23/23 mục đạt, 04:40:35)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/N2_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Net/*
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/N2_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] ảnh Temp/Blackwood/n2/*.png ≥ 5
  [PASS] ảnh chụp mới trong vòng: n2_client_hud.png
  [PASS] ảnh chụp mới trong vòng: n2_client_pickup.png
  [PASS] ảnh chụp mới trong vòng: n2_peake_chases_client.png
  [PASS] ảnh chụp mới trong vòng: n2_client_dead.png
  [PASS] ảnh chụp mới trong vòng: n2_freed_both.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/N2_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: NET STORY SYNC OK
  [PASS] báo cáo có mục/chữ: NET OLLIE FREED BOTH
  [PASS] báo cáo có mục/chữ: PLAYTEST OLLIE FREED
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```

## Sửa theo bản chấm

Người sửa: Codex. Kiểm thử bằng Unity MCP trên Host và một Virtual Player qua `127.0.0.1:7777`, cả hai dùng slot 2.

1. **Phiếu ngủ.** `Assets/BlackwoodManor/Scripts/Interaction/PlayerInteractor.cs:46` và `Assets/BlackwoodManor/Scripts/Net/NetPlayerProxy.Gameplay.cs:106`, `:142`. Đặt hai nhân vật cạnh giường Nhà Hale, hướng camera vào giường và gửi phím E qua Input System trên từng máy. Phiếu Client được server ghi (`0:False,1:True`) và Client thấy “Đang chờ người kia…”. HUD giữ nguyên ngày và giai đoạn. Khi Host bấm E, hai máy cùng chuyển từ Sáng sang Chập tối Ngày 1. Lặp lại trong đêm, cả hai sang Sáng Ngày 2. Tương tác đi qua raycast, RPC, kiểm tầm với và chốt hai phiếu như khi chơi.
2. **Hai kết thúc R8.** `Assets/BlackwoodManor/Scripts/Story/M0SliceController.cs:331`, `:1175`, `Assets/BlackwoodManor/Scripts/Narrative/EndingDirector.cs:76`, `:166`, `:174` và `Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs:297`. Với nhánh thắng, chuẩn bị tiến trình Ollie và các điều kiện của Toby bằng API cốt truyện phía Host, rồi gọi tương tác thật của đồng hồ lớn để hoàn thành nguyện vọng cuối. Với nhánh thua, đặt đồng hồ Host còn 1,5 giây cuối Gần sáng Ngày 2 và để vòng cập nhật tự đến bình minh. Hai máy nhận cùng kết quả `PlanBFreed` hoặc `PlanBDawnLost`. Log `N2 R8` trên mỗi máy ghi đủ cảnh kết, màn chữ, danh sách người làm và menu slot 2. Ở nhánh thắng, Host về menu trước trong khi Client vẫn ở màn chữ và có thể tiếp tục. Ở nhánh thua, Client về trước và Host vẫn xem tiếp được.
3. **Đính chính cách thử chốt Playing.** `Docs/Blackwood/Orchestration/N2_gemini_report.md:71` đã rút kết luận từ menu tạm dừng. `Assets/BlackwoodManor/Scripts/UI/PauseMenu.cs:32` giữ Playing khi co-op. Chốt server tại `Assets/BlackwoodManor/Scripts/Net/NetPlayerProxy.Gameplay.cs:41` được xác nhận bằng đọc mã nguồn.

Đã mở và kiểm tra ảnh trong `Temp/Blackwood/n2/`:

- `n2_sleep_client_waiting.png` cho thấy Client nhìn xuống giường, thông báo “Đang chờ người kia…” ở trên cùng và HUD vẫn ở Chập tối Ngày 1.
- `n2_sleep_host_night.png` và `n2_sleep_client_night.png` cho thấy giường trong phòng tối và HUD “NGÀY 1/2 · Chập tối”. Ảnh Host có thông báo bắt đầu đêm.
- `n2_sleep_host_dawn.png` và `n2_sleep_client_dawn.png` cho thấy giường sáng trở lại và HUD “NGÀY 2/2 · Sáng”. Ảnh Host còn hiện thẻ chuyển ngày ở giữa màn hình.
- `n2_r8_freed_host_scene.png` và `n2_r8_freed_client_scene.png` cho thấy hai đốm sáng xanh lam và vàng trước dinh thự. Hai ảnh `n2_r8_freed_*_title.png` hiện chữ vàng “SIÊU THOÁT” và “Đã giải thoát 2/2 em”.
- `n2_r8_lost_host_scene.png` và `n2_r8_lost_client_scene.png` cho thấy Bà Peake đứng trong hành lang xám. Hai ảnh `n2_r8_lost_*_title.png` hiện chữ đỏ “BÌNH MINH KHÔNG ĐẾN” và “Đã giải thoát 0/2 em”.
- Hai ảnh `n2_r8_*_client_credits.png` hiện danh sách người làm trên nền đen. Bốn ảnh `n2_r8_*_menu.png` hiện tiêu đề BLACKWOOD MANOR và các nút menu chính trên cả Host lẫn Client.

Hai Editor đã dừng Play. `run_tests` EditMode nhóm `Blackwood.Tests` đạt 130 Passed, Failed = 0, bỏ qua 0. Trong Play, Console Client ghi lỗi đầy hàng đợi nhận của Unity Transport và một ngoại lệ từ đoạn thu log TMP dùng khi thử. Hai nhánh vẫn hoàn tất. Sau khi dừng Play và xóa Console, `read_console` trả 0 lỗi trên cả hai máy.

Đã khôi phục Editor PlayerPrefs và save slot 2, đối chiếu SHA-256 với bản sao trước thử tại `Temp/Blackwood/n2/fix-n2-ending/`. Bốn font SDF đã có thay đổi từ trước và vẫn trùng từng byte với bản sao đầu lượt. Cập nhật changelog và hướng dẫn chơi cho hai luồng vừa xác minh.

### Kết quả cổng cuối

```text
GATE N2: PASS  (23/23 mục đạt, 04:55:48)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/N2_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Net/*
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/N2_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] ảnh Temp/Blackwood/n2/*.png ≥ 5
  [PASS] ảnh chụp mới trong vòng: n2_client_hud.png
  [PASS] ảnh chụp mới trong vòng: n2_client_pickup.png
  [PASS] ảnh chụp mới trong vòng: n2_peake_chases_client.png
  [PASS] ảnh chụp mới trong vòng: n2_client_dead.png
  [PASS] ảnh chụp mới trong vòng: n2_freed_both.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/N2_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: NET STORY SYNC OK
  [PASS] báo cáo có mục/chữ: NET OLLIE FREED BOTH
  [PASS] báo cáo có mục/chữ: PLAYTEST OLLIE FREED
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```
