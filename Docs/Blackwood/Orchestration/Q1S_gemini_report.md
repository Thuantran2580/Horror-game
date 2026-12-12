Người làm: Codex GPT-6.

# Q1S — Khắc phục các lỗi từ bản chấm Q1R

## Việc đã làm theo từng mục của kế hoạch

1. `NetStorySync.cs` giữ thông báo bị bắt trên proxy của người chơi đến lúc hồi sinh hoặc hủy. `NetPlayerProxy.cs` kiểm tra giao diện mỗi khung hình và dọn thông báo khi despawn. `DeathScreenManager.cs` dừng hiệu ứng cũ khi giao diện bị tắt hoặc dựng lại. Khi giao diện sẵn sàng, hiệu ứng có thể chạy lại với cùng thông báo. Nút hồi sinh chỉ nhận yêu cầu sau khi màn chết hiện đủ và nút bấm được. Đường rời phiên và kết thúc ván dọn màn chết. Máy chủ vẫn kiểm ACK theo lượt và vị trí proxy trước khi xác nhận hồi sinh.
2. `CoopSessionManager.cs` đọc hai khóa `net.menu_load_failed` và `net.menu_retry` từ `BW_TextTable.asset`. Hai nhãn cập nhật theo ngôn ngữ trên màn khôi phục. Giữ lý do rời phòng, cờ chặn tải trùng và slot hiện hành.
3. Chơi thử qua sảnh co-op bằng Host và Player 2, dùng slot 2 (ô lưu số 3). Đã cập nhật `CHANGELOG.md` và `HUONG_DAN_CHOI.md`.

## Ảnh

- `Temp/Blackwood/q1s/q1s_death_ui_recovery.png` (1920 × 1080, đã mở). Giữa ảnh có hộp viền đỏ, tiêu đề **BẠN ĐÃ CHẾT**, dòng “Bóng tối dinh thự chưa chịu buông tha.”, nút đỏ **HỒI SINH** bên trái và nút **THOÁT GAME** bên phải. Phía sau thấy sàn gỗ và bóng người trong phòng tối.
- `Temp/Blackwood/q1s/q1s_menu_retry.png` (1920 × 1080, đã mở). Giữa ảnh hiện “Bạn đã rời phòng co-op.”, dòng “Không tải được menu chính.” và nút đỏ **Thử lại**. Sau lớp phủ tối thấy bảng mục tiêu, HUD Ngày 1/2 · Sáng, tiến độ Ollie và Toby, thanh đồ và tay cầm đèn pin.

## Kiểm thử

- **Q1S DEATH UI RECOVERY PASS**. Hai Editor vào ván qua nút mở và vào phòng. Máy chủ chấp nhận lần bắt đầu tiên. Log riêng `repeatAccepted=False` ghi kết quả lần bắt lặp, với mức tăng bộ đếm vẫn là 1. Harness tắt GameObject màn chết khi hiệu ứng đang chạy và trước lúc nút hiện. Khi bật lại, có đúng một nút khả dụng, một sự kiện bị bắt và một sự kiện chết. Bấm **Hồi sinh** qua trình xử lý sự kiện UI. ACK lượt 1 đã đến, còn nhân vật vẫn bị hạ và khóa điều khiển khi proxy bị đẩy cách điểm đến 5 m. Khi proxy trở về `(94.600, 10.600, -62.400)`, máy chủ xác nhận, sau đó mở điều khiển và màn chết biến mất. Bằng chứng trong `Temp/Blackwood/q1s/death-test.txt`.
- **Q1S MENU PATHS PASS**. Từ đường **Về menu chính** của menu tạm dừng, game chuyển từ `Playing` sang `Boot` ngay. Lượt đầu tải cảnh một lần, về `Menu` và hiện lý do rời phòng. Lượt hai buộc API nạp cảnh trả rỗng đúng hai lần. Màn khôi phục giữ lý do gốc, và cả hai nhãn khớp `BW_TextTable` ở tiếng Anh và tiếng Việt khi đổi ngôn ngữ trong lúc màn còn mở. Sau khi bỏ lỗi, thao tác raycast vào **Thử lại** đưa game về `Menu`, dọn màn khôi phục và hiện lại lý do rời phòng. Cả hai lượt giữ slot 2, `PendingLoad` luôn rỗng tại các mốc kiểm. Bằng chứng trong `Temp/Blackwood/q1s/menu-first.txt` và `menu-fail.txt`.
- `run_tests` EditMode nhóm `Blackwood.Tests`, job `984df936b08043f38d0f45b9609413ae`. **Passed: 165**, **Failed: 0**, **Skipped: 0**. Hai Editor đã dừng Play. `read_console` trả **0 lỗi** trên cả hai sau khi dừng và sau EditMode.
- Đã nhập lại PlayerPrefs. SHA-256 trước và sau khớp `19C7B623F16B12CB8206AEC5BFB1EC0B91E2376CA31D07733579A5A699B5564F`. Save slot 2 khớp `D7562BF124466AF3230EDA96B6D72F18B85FE449E145152FD7CFC5A0E77CD2DC` cả trước và sau lượt kiểm. Log tại `Temp/Blackwood/q1s/checksums.txt`. Git chỉ liệt kê ba font đã sửa từ đầu lượt, gồm `BeVietnamPro-SemiBold SDF`, `NotoSerif-Bold SDF` và `NotoSerif-Regular SDF`.

## Giới hạn / việc chưa làm

- Ca kiểm dùng hai Editor trên cùng máy. Ca bắt trên Host diễn ra ban ngày và xác nhận số lượt phạt. Chưa đo số giờ bị trừ vào ban đêm. Ca gián đoạn dùng thao tác tắt rồi bật cùng GameObject. Các nhánh kết thúc ván, despawn khi màn chết còn hiện và thay GameObject được rà trong mã.
- Sau khi Unity đổi cổng trong lúc nạp lại assembly, một yêu cầu qua Unity MCP hết thời gian chờ. Các lượt chức năng tiếp tục qua cầu nối Unity MCP cục bộ. Kết nối cầu nối ngắt sau thao tác **Thử lại**. Callback trong Editor vẫn ghi kết quả cuối và kiểm tra độc lập bằng `read_console` sau đó trả về 0 lỗi.

## Kết quả cổng

```text
GATE Q1S: PASS  (19/19 mục đạt, 18:09:25)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/Q1S_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/Q1S_gemini_report.md
  [PASS] ảnh Temp/Blackwood/q1s/*.png ≥ 2
  [PASS] ảnh chụp mới trong vòng: q1s_death_ui_recovery.png
  [PASS] ảnh chụp mới trong vòng: q1s_menu_retry.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/Q1S_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: Q1S DEATH UI RECOVERY PASS
  [PASS] báo cáo có mục/chữ: Q1S MENU PATHS PASS
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: slot 2
  [PASS] báo cáo không có câu: /Failed: [1-9]/
```

## Sửa theo bản chấm

- `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs:70` và `:101` — Chuyển đăng ký singleton sang `OnEnable` và nhả singleton trong `OnDisable`, đồng thời dừng hiệu ứng co-op cũ. GameObject thay thế có thể đảm nhiệm màn chết ngay cả khi đối tượng cũ vẫn tồn tại. Khi có màn đang hoạt động, bản trùng vẫn bị loại bỏ. Proxy tiếp tục dùng thông báo đang giữ tại `Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs:104`.
- **Q1S DEATH UI RECOVERY PASS**. Vào ván qua sảnh co-op với hai Editor, dùng slot 2. Tắt màn cũ giữa hiệu ứng, trước khi nút xuất hiện, rồi tạo GameObject khác trong khi màn cũ vẫn tồn tại và bị ẩn. Log ghi một nút hồi sinh dùng được, một lượt phạt, một sự kiện bị bắt, một sự kiện chết và `repeatAccepted=False`. Bấm **Hồi sinh** qua sự kiện UI. Khi ACK đã tới mà proxy vẫn cách điểm hồi sinh 5 m, điều khiển vẫn khóa. Server xác nhận khi proxy về giường, rồi điều khiển mở và màn chết đóng. Ca này chạy trên Host ban ngày. Log ở `Temp/Blackwood/q1s/fix/death-replacement.txt`.
- Đã chụp lại và mở `Temp/Blackwood/q1s/q1s_death_ui_recovery.png` (1920 × 1080). Ảnh cho thấy một hộp viền đỏ giữa màn hình, tiêu đề **BẠN ĐÃ CHẾT**, dòng “Bóng tối dinh thự chưa chịu buông tha.”, nút đỏ **HỒI SINH** bên trái và **THOÁT GAME** bên phải. Nền thấy sàn gỗ và bóng người. Luồng ảnh menu thuộc phần đã đạt của vòng.
- Hai Editor đã dừng Play. `read_console` trả 0 lỗi trên cả hai sau khi dừng, và trên Editor chính sau EditMode. `run_tests` nhóm `Blackwood.Tests`, job `8624b9ee2c774031b60ce3b7823fe1f0`, cho Passed: 165, Failed: 0, Skipped: 0.
- Đã sao lưu và nhập lại Editor PlayerPrefs. SHA-256 khớp trước/sau cho PlayerPrefs và save slot 2, xem `Temp/Blackwood/q1s/fix/checksums.txt`. Các font SDF có cùng checksum với bản lưu đầu lượt sửa. Ba font đã sửa từ trước vẫn giữ nguyên nội dung đầu lượt.

### Kết quả gate sau khi sửa


```text
GATE Q1S: PASS  (19/19 mục đạt, 18:19:44)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/Q1S_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/Q1S_gemini_report.md
  [PASS] ảnh Temp/Blackwood/q1s/*.png ≥ 2
  [PASS] ảnh chụp mới trong vòng: q1s_death_ui_recovery.png
  [PASS] ảnh chụp mới trong vòng: q1s_menu_retry.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/Q1S_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: Q1S DEATH UI RECOVERY PASS
  [PASS] báo cáo có mục/chữ: Q1S MENU PATHS PASS
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: slot 2
  [PASS] báo cáo không có câu: /Failed: [1-9]/
```


## Sửa theo bản chấm

- `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs:63` — Manager đang bật tự dựng lại giao diện co-op khi mất `DeathScreenLayer` hoặc canvas con. `DeathScreenManager.cs:238` tắt canvas cũ ngay trong khung hình dựng lại để chặn raycast và hiển thị trùng trong lúc Unity chờ hủy.
- `Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs:121` và `:123` — Dọn màn và coroutine cũ, yêu cầu manager kiểm tra hoặc dựng lại UI, rồi dùng thông báo đang giữ để phục hồi cùng lần bị bắt. Chốt sự kiện và xác nhận hồi sinh của máy chủ giữ nguyên.
- `Docs/Blackwood/CHANGELOG.md:358` và `Docs/Blackwood/HUONG_DAN_CHOI.md:90` ghi cách màn chết tự phục hồi.
- **Q1S DEATH UI RECOVERY PASS** hai ca trên Host ban ngày, với hai Editor vào ván qua sảnh co-op và dùng slot 2. Một ca hủy `DeathScreenLayer`, một ca hủy `DeathJumpscareCanvas`, đều giữa hiệu ứng trước khi nút xuất hiện. Log xác nhận manager cũ vẫn bật, giữ singleton và dựng đúng một nút **Hồi sinh** dùng được. Mỗi ca có một sự kiện bắt, một sự kiện chết và một lượt phạt. Yêu cầu bắt lặp trả `False`. Manager trùng bị hủy khi UI hiện tại còn lành. Sau khi bấm **Hồi sinh** và có ACK, điều khiển vẫn khóa khi proxy cách giường 5 m. Máy chủ xác nhận tại giường Nhà Hale, sau đó UI đóng và điều khiển mở. Bằng chứng trong `Temp/Blackwood/q1s/child-recovery/layer.txt` và `canvas.txt`.
- Đã chụp và mở `Temp/Blackwood/q1s/q1s_death_ui_recovery.png` (ca hủy lớp) và `Temp/Blackwood/q1s/child-recovery/canvas.png` (ca hủy canvas). Cả hai ảnh 1920 × 1080 đều thấy một hộp giữa màn hình viền đỏ, tiêu đề **BẠN ĐÃ CHẾT**, dòng “Bóng tối dinh thự chưa chịu buông tha.”, nút đỏ **HỒI SINH** bên trái và **THOÁT GAME** bên phải. Nền tối thấy sàn gỗ và bóng người.
- Hai Editor đã dừng Play và `read_console` trả 0 lỗi trên cả hai. Sau `run_tests` EditMode nhóm `Blackwood.Tests`, job `bf2ffd6a5ec94a7d8e1f6179c6172585` ghi Passed: 165, Failed: 0, Skipped: 0. Console Editor chính vẫn 0 lỗi.
- Đã nhập lại Editor PlayerPrefs. Checksum trước/sau của PlayerPrefs và save slot 2 khớp, xem `Temp/Blackwood/q1s/child-recovery/checksums.txt`. Tất cả font SDF khớp checksum đầu lượt, gồm ba font đã có thay đổi trước lượt sửa này.

### Kết quả gate cuối


```text
GATE Q1S: PASS  (19/19 mục đạt, 19:03:57)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/Q1S_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/Q1S_gemini_report.md
  [PASS] ảnh Temp/Blackwood/q1s/*.png ≥ 2
  [PASS] ảnh chụp mới trong vòng: q1s_death_ui_recovery.png
  [PASS] ảnh chụp mới trong vòng: q1s_menu_retry.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/Q1S_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: Q1S DEATH UI RECOVERY PASS
  [PASS] báo cáo có mục/chữ: Q1S MENU PATHS PASS
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: slot 2
  [PASS] báo cáo không có câu: /Failed: [1-9]/
```


## Sửa theo bản chấm

- `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs:60` và `:64` kiểm tra component **Hồi sinh**, thuộc tính tương tác và trạng thái bật của các GameObject bên dưới lớp màn chết. Lớp màn chết vẫn được ẩn theo thiết kế trong jumpscare.
- `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs:79` và `:89` dựng lại UI khi nút hỏng giữa hiệu ứng hoặc mất tương tác sau hiệu ứng. Sau khi hiện đủ, màn chết cần nhận tương tác và chặn raycast, nút cần đang bật và bấm được.
- `Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs:117` kiểm tra UI của manager hiện tại trước khi dọn trạng thái hiển thị, để việc dựng lại xử lý đúng UI lỗi và dừng coroutine cũ. `Docs/Blackwood/CHANGELOG.md:358` và `Docs/Blackwood/HUONG_DAN_CHOI.md:90` ghi hành vi phục hồi.
- **Q1S DEATH UI RECOVERY PASS 4/4.** Hai Editor vào ván qua sảnh, dùng slot 2. Trên Host ban ngày, gây bốn lỗi khi canvas và manager vẫn bật: tắt component Button, tắt GameObject nút giữa hiệu ứng, tắt tương tác của nút sau hiệu ứng, và tắt tương tác cùng raycast của CanvasGroup sau hiệu ứng. Mỗi ca chạy hiệu ứng hai lượt (một lượt ban đầu và một lượt sau dựng lại), có đúng một nút khả dụng sau phục hồi, một sự kiện bị bắt, một sự kiện chết và một lượt phạt. Yêu cầu bắt lặp trả `False`. Sau khi bấm **Hồi sinh** và nhận ACK, điều khiển vẫn khóa khi proxy cách giường 5 m. Máy chủ xác nhận khi proxy về giường Nhà Hale, rồi điều khiển mở và màn chết đóng. Log ở `Temp/Blackwood/q1s/button-recovery/cases.txt`.
- Đã chụp lại và mở `Temp/Blackwood/q1s/q1s_death_ui_recovery.png` cho ca tắt component. Đã mở ba ảnh mới `button-recovery/object-during.png`, `button-recovery/button-after.png` và `button-recovery/group-after.png`. Cả bốn ảnh 1920 × 1080 đều thấy một hộp viền đỏ giữa màn hình, tiêu đề **BẠN ĐÃ CHẾT**, nút đỏ **HỒI SINH** bên trái và **THOÁT GAME** bên phải. Phía sau thấy sàn gỗ và bóng người.
- Hai Editor đã dừng Play. `read_console` trả 0 lỗi trên cả hai. `run_tests` EditMode nhóm `Blackwood.Tests`, job `9f8b93e00a5d478aa627948b2a20679a` ghi Passed: 165, Failed: 0, Skipped: 0. Console Editor chính vẫn 0 lỗi sau kiểm thử.
- Đã khôi phục Editor PlayerPrefs và save slot 2. SHA-256 trước và sau khớp. Sáu font SDF đều khớp checksum đầu lượt, gồm ba font đã có sửa đổi từ trước. Bằng chứng ở `Temp/Blackwood/q1s/button-recovery/checksums.txt`.

### Kết quả gate cuối


```text
GATE Q1S: PASS  (19/19 mục đạt, 19:14:03)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/Q1S_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/Q1S_gemini_report.md
  [PASS] ảnh Temp/Blackwood/q1s/*.png ≥ 2
  [PASS] ảnh chụp mới trong vòng: q1s_death_ui_recovery.png
  [PASS] ảnh chụp mới trong vòng: q1s_menu_retry.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/Q1S_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: Q1S DEATH UI RECOVERY PASS
  [PASS] báo cáo có mục/chữ: Q1S MENU PATHS PASS
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: slot 2
  [PASS] báo cáo không có câu: /Failed: [1-9]/
```

## Sửa theo bản chấm

- `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs:40`, `:61` và `:279` — Lưu `GraphicRaycaster` khi dựng canvas và yêu cầu component còn tồn tại, đang bật trong điều kiện sẵn sàng chung của màn chết co-op. Khi component bị tắt hoặc hủy, proxy dùng thông báo bị bắt đã giữ để dựng lại giao diện theo đường phục hồi hiện có (`Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs:118` và `:125`).
- **Q1S DEATH UI RECOVERY PASS (2/2)** trên Host ban ngày, hai Unity Editor vào qua sảnh co-op ở slot 2. Tắt rồi thử hủy riêng `GraphicRaycaster` ở hai lần bị bắt, khi cả hai nút còn hiện và canvas lẫn manager vẫn bật. Trong mỗi ca, EventSystem raycast tới đúng **Hồi sinh** và **Thoát game** sau khi dựng lại. Sự kiện `pointerClick` được gửi tới nút **Hồi sinh** mà raycast tìm được. Mỗi ca có một nút hồi sinh khả dụng, hai lần bắt đầu hiệu ứng (ban đầu và khi dựng lại), một lượt phạt, một sự kiện bị bắt, một sự kiện chết và yêu cầu bắt lặp bị từ chối. Khi ACK đã đến và proxy còn cách giường 5 m, điều khiển vẫn khóa. Máy chủ xác nhận khi proxy về giường, sau đó điều khiển mở và màn chết đóng. Log tại `Temp/Blackwood/q1s/raycaster-recovery/cases.txt`. Kết quả bấm áp dụng cho hai lỗi raycaster đã tiêm trong lượt này.
- Đã chụp và mở ảnh 1920 × 1080 cho hai ca. `Temp/Blackwood/q1s/raycaster-recovery/disabled.png` cho thấy một hộp viền đỏ **BẠN ĐÃ CHẾT**, phụ đề rõ, nút đỏ **HỒI SINH** bên trái và **THOÁT GAME** bên phải. Ảnh chính `Temp/Blackwood/q1s/q1s_death_ui_recovery.png` lấy từ ca hủy raycaster và có bố cục tương tự, với nền sàn gỗ và bóng người. Log raycast xác nhận khả năng bấm.
- Đã dừng Play trên hai Editor. `read_console` trả 0 lỗi trên cả hai sau khi dừng và trên Editor chính sau EditMode. `run_tests` EditMode nhóm `Blackwood.Tests`, job `636da9972d60485ba49037cafd9323c8`, cho Passed: 165, Failed: 0, Skipped: 0.
- Đã nhập lại Editor PlayerPrefs và xác nhận SHA-256 của PlayerPrefs, save slot 2 và sáu font SDF khớp bản sao lưu đầu lượt. Xem `Temp/Blackwood/q1s/raycaster-recovery/checksums.txt`.

### Kết quả gate sau khi sửa


```text
GATE Q1S: PASS  (19/19 mục đạt, 19:55:25)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/Q1S_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/Q1S_gemini_report.md
  [PASS] ảnh Temp/Blackwood/q1s/*.png ≥ 2
  [PASS] ảnh chụp mới trong vòng: q1s_death_ui_recovery.png
  [PASS] ảnh chụp mới trong vòng: q1s_menu_retry.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/Q1S_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: Q1S DEATH UI RECOVERY PASS
  [PASS] báo cáo có mục/chữ: Q1S MENU PATHS PASS
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: slot 2
  [PASS] báo cáo không có câu: /Failed: [1-9]/
```

## Sửa theo bản chấm

- `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs:96` và `:98` kiểm tra `Cursor.lockState == None` và `Cursor.visible == true` trước khi báo màn chết có thể thao tác và cho gửi yêu cầu hồi sinh.
- `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs:101` và `:542`, cùng `Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs:119`, khôi phục con trỏ trên màn chết đã hiện đủ. Cùng giao diện tiếp tục nhận thao tác. Mất con trỏ không khởi động lại jumpscare. Đã ghi hành vi tại `Docs/Blackwood/CHANGELOG.md:360` và `Docs/Blackwood/HUONG_DAN_CHOI.md:90`.
- **Q1S DEATH UI RECOVERY PASS** trên Host ban ngày, hai Editor vào phòng qua sảnh co-op, dùng slot 2. Ép chuột sang `Locked` và ẩn sau khi hai nút hiện, rồi kiểm riêng ca chỉ ẩn con trỏ. Trong cả hai ca UI báo chưa thao tác được khi có lỗi, rồi về `None`, `visible=True` và sẵn sàng. EventSystem raycast tới đúng hai nút. Cùng một UI có đúng một nút **Hồi sinh** khả dụng, một lượt jumpscare, một lượt phạt, một sự kiện bị bắt và một sự kiện chết. Yêu cầu bắt lặp trả `False`.
- Bấm **Hồi sinh** bằng chuột Windows qua Game View. Native Mouse trên Editor chính ở trạng thái tắt trong phiên Multiplayer Play Mode, nên harness bật thiết bị trong Play Mode trước khi bấm. Nút nhận sự kiện tại tọa độ chuột trong Game View `(807.80, 405.10)` khi chuột đã mở khóa và hiện. Khi ACK đã tới nhưng proxy cách giường 5 m, máy chủ chưa xác nhận và điều khiển vẫn khóa. Sau khi proxy về giường, máy chủ xác nhận, trả điều khiển và đóng màn chết. Bằng chứng tại `Temp/Blackwood/q1s/cursor-recovery/case.txt`.
- Đã chụp lại và mở `Temp/Blackwood/q1s/q1s_death_ui_recovery.png` (1920 × 1080). Một hộp viền đỏ giữa màn hình hiện tiêu đề **BẠN ĐÃ CHẾT**, phụ đề “Bóng tối dinh thự chưa chịu buông tha.”, nút đỏ **HỒI SINH** bên trái và **THOÁT GAME** bên phải. Nền tối thấy sàn gỗ và bóng người. Trạng thái con trỏ được ghi trong log.
- Đã dừng Play trên hai Editor. `read_console` trả 0 lỗi trên cả hai sau khi dừng và trên Editor chính sau EditMode. `run_tests` EditMode nhóm `Blackwood.Tests`, job `0eddb83d599c43f58fdfdb28ada30672`, ghi Passed: 165, Failed: 0, Skipped: 0.
- Đã sao lưu và nhập lại Editor PlayerPrefs. SHA-256 trước/sau của PlayerPrefs, save slot 2 và cả sáu font SDF khớp bản sao lưu đầu lượt. Xem `Temp/Blackwood/q1s/cursor-recovery/checksums.txt`.

### Kết quả gate sau khi sửa


```text
GATE Q1S: PASS  (19/19 mục đạt, 20:05:58)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/Q1S_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/Q1S_gemini_report.md
  [PASS] ảnh Temp/Blackwood/q1s/*.png ≥ 2
  [PASS] ảnh chụp mới trong vòng: q1s_death_ui_recovery.png
  [PASS] ảnh chụp mới trong vòng: q1s_menu_retry.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/Q1S_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: Q1S DEATH UI RECOVERY PASS
  [PASS] báo cáo có mục/chữ: Q1S MENU PATHS PASS
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: slot 2
  [PASS] báo cáo không có câu: /Failed: [1-9]/
```


## Sửa theo bản chấm

- `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs:118`, `:140` và `:162` — Khi màn chết co-op đã hiện đủ, kiểm tra EventSystem và đích raycast ở vị trí thao tác. Nếu lớp khác chặn raycast hoặc module bỏ qua click, đường dự phòng đọc thao tác chuột hoặc chạm trực tiếp và chỉ xử lý khi nhấn, thả trên cùng một nút còn dùng được. Nhả bên ngoài hoặc hủy chạm thì bỏ qua. `:631` và `:724` đánh dấu khi sự kiện thông thường đã tới để đường dự phòng không xử lý lặp.
- `Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs:144` — Cả hai đường đều gửi yêu cầu qua proxy đang giữ màn chết của chủ nhân. Máy chủ vẫn kiểm ACK và vị trí ở giường trước khi trả điều khiển. `Docs/Blackwood/CHANGELOG.md:361` và `Docs/Blackwood/HUONG_DAN_CHOI.md:91` ghi hành vi của hai nút.
- **Q1S DEATH UI RECOVERY PASS 4/4.** Hai Editor vào sảnh co-op bằng slot 2. Trên Host ban ngày, một lớp UI phủ nhận raycast đầu tiên ở vị trí **Hồi sinh**. Nhả bên ngoài không gửi yêu cầu, còn nhấn và thả cùng nút hồi sinh thành công. Kết quả tương tự khi tắt riêng action click trong module đang bật. Với đường bình thường, Button nhận đúng một click. Khi tắt cả module, thao tác **Thoát game** đưa Editor ra khỏi Play Mode. Mỗi ca có một lượt jumpscare, một sự kiện bị bắt, một sự kiện chết và một lượt phạt. Yêu cầu bắt lặp đều bị từ chối.
- Trong ba ca hồi sinh, harness tạm dừng lượt kiểm đến đích tự động để thử ACK khi proxy cách giường 5 m. Máy chủ chưa xác nhận, nhân vật còn bị hạ và điều khiển vẫn khóa. Khi proxy về giường Nhà Hale, máy chủ xác nhận, mở điều khiển và đóng màn chết. Harness gửi trạng thái nhấn và nhả qua thiết bị chuột ảo của Unity Input System, không gọi nút trực tiếp. Chưa chạy trên thiết bị cảm ứng. Log tại `Temp/Blackwood/q1s/click-recovery/cases.txt`.
- Đã chụp và mở `Temp/Blackwood/q1s/q1s_death_ui_recovery.png` ở ca lớp phủ và `Temp/Blackwood/q1s/click-recovery/module-disabled-quit.png` ở ca tắt module. Cả hai ảnh 1920 × 1080 cho thấy một hộp viền đỏ giữa màn hình, tiêu đề **BẠN ĐÃ CHẾT**, phụ đề “Bóng tối dinh thự chưa chịu buông tha.”, nút đỏ **HỒI SINH** bên trái và **THOÁT GAME** bên phải. Phía sau là sàn gỗ tối và bóng người. Log xác nhận đường bấm trong từng ca.
- Hai Editor đã dừng Play. `run_tests` EditMode nhóm `Blackwood.Tests`, job `79728c98b02f42e9a3e292ba5a2e3a4e`, ghi Passed: 165, Failed: 0, Skipped: 0. Player 2 có một ngoại lệ đồng bộ scene rỗng từ `Unity.Multiplayer.PlayMode.Editor.CloneInternalRuntime`, từng có trước khi chạy ca kiểm. Sau khi xóa Console và đọc lại, `read_console` trả 0 lỗi ở cả hai Editor.
- Đã sao lưu và nhập lại Editor PlayerPrefs. SHA-256 của PlayerPrefs, save slot 2 và sáu font SDF khớp bản sao lưu đầu lượt. Không có SDF nào cần chép đè ở lượt này. Xem `Temp/Blackwood/q1s/click-recovery/checksums.txt`.

### Kết quả gate cuối

```text
GATE Q1S: PASS  (19/19 mục đạt, 20:20:20)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/Q1S_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/Q1S_gemini_report.md
  [PASS] ảnh Temp/Blackwood/q1s/*.png ≥ 2
  [PASS] ảnh chụp mới trong vòng: q1s_death_ui_recovery.png
  [PASS] ảnh chụp mới trong vòng: q1s_menu_retry.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/Q1S_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: Q1S DEATH UI RECOVERY PASS
  [PASS] báo cáo có mục/chữ: Q1S MENU PATHS PASS
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: slot 2
  [PASS] báo cáo không có câu: /Failed: [1-9]/
```


## Sửa theo bản chấm

- `Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs:137` và `:151` — Proxy ghi thời điểm bắt đầu, thời lượng và trạng thái ảnh của một lượt hiệu ứng. Giao diện dựng lại, kể cả manager thay thế, dùng cùng dữ liệu này. Xóa mốc khi dọn thông báo chết.
- `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs:344`, `:509`, `:532`, `:559` và `:604` — Dựng lại canvas trên cùng manager giữ tiến độ phát âm thanh. Khi hiệu ứng còn chạy, hình và độ mờ tiếp tục theo thời gian đã trôi. Chỉ lượt trình chiếu đầu phát tiếng hét. Khi hiệu ứng đã hết, bảng và hai nút sẵn sàng ngay trong lần dựng lại. Gameplay được ghi tại `Docs/Blackwood/CHANGELOG.md:362` và `Docs/Blackwood/HUONG_DAN_CHOI.md:92`.
- Các nhãn PASS cũ của nhóm lỗi nút/`CanvasGroup` và nhóm lỗi raycaster chỉ có giá trị đối với việc dựng lại UI và hồi sinh. Cả sáu ca cũ chưa đạt tiêu chí hiệu ứng vì log ghi `starts=2`. Kết quả kiểm lại dưới đây thay thế hai kết luận cũ.
- **Q1S DEATH UI RECOVERY PASS 10/10.** Hai Unity Editor vào sảnh co-op bằng slot 2. Trên Host ban ngày, kiểm bốn lỗi nút/`CanvasGroup`, hai lỗi raycaster, hủy lớp màn chết, hủy canvas, hủy `CanvasGroup` khi bảng đang hiện dần và thay manager giữa jumpscare. Sáu ca gián đoạn giữa hiệu ứng hoặc lúc hiện dần mở nút sau 3,524–3,591 giây tính từ mốc gốc 3,5 giây. Ca hiện dần tiếp tục từ alpha 0,410 lên 0,653. Bốn ca lỗi sau hiệu ứng dựng bảng ở alpha 1 ngay, với coroutine rỗng và đoạn âm kiểm tra vẫn dừng. Con trỏ phát của đoạn âm im lặng tăng tiếp trên cùng manager. Ca thay manager giữ mốc hình nhưng manager mới không phát lại âm. Harness đo trạng thái `AudioSource` bằng đoạn âm im lặng. Phép đo theo dõi tiến độ phát trong Unity.
- 10/10 ca có đúng một nút **Hồi sinh** khả dụng, một sự kiện bị bắt, một sự kiện chết và một lượt phạt. Yêu cầu bắt lặp bị từ chối. EventSystem tìm đúng cả hai nút và gửi `pointerClick` tới nút **Hồi sinh**. Khi ACK đã tới mà proxy cách giường 5 m, điều khiển vẫn khóa. Về tới giường thì máy chủ xác nhận, mở điều khiển và đóng bảng. Bằng chứng tại `Temp/Blackwood/q1s/effect-recovery/cases.txt`.
- Đã chụp và mở ảnh chính `Temp/Blackwood/q1s/q1s_death_ui_recovery.png` cùng các ảnh 1920 × 1080 của 10 ca trong `Temp/Blackwood/q1s/effect-recovery/`. Mỗi ảnh có một bảng viền đỏ **BẠN ĐÃ CHẾT** giữa màn hình, phụ đề “Bóng tối dinh thự chưa chịu buông tha.”, nút đỏ **HỒI SINH** bên trái và **THOÁT GAME** bên phải. Nền tối thấy sàn gỗ và bóng người. Ảnh chính lấy từ ca hủy raycaster.
- Hai Editor đã dừng Play. `read_console` trả 0 lỗi trên cả hai sau khi dừng và trên Editor chính sau EditMode. `run_tests` nhóm `Blackwood.Tests`, job `c69ed90691a14c4bb48ef1f5a453b1e7`, ghi Passed: 165, Failed: 0, Skipped: 0.
- Đã sao lưu và nhập lại Editor PlayerPrefs. SHA-256 của PlayerPrefs, save slot 2 và sáu font SDF khớp bản sao lưu đầu lượt. Không có font nào bị Unity ghi lại trong lượt này. Bằng chứng tại `Temp/Blackwood/q1s/effect-recovery/checksums.txt`.

### Kết quả gate cuối

```text
GATE Q1S: PASS  (19/19 mục đạt, 21:27:24)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/Q1S_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/Q1S_gemini_report.md
  [PASS] ảnh Temp/Blackwood/q1s/*.png ≥ 2
  [PASS] ảnh chụp mới trong vòng: q1s_death_ui_recovery.png
  [PASS] ảnh chụp mới trong vòng: q1s_menu_retry.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/Q1S_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: Q1S DEATH UI RECOVERY PASS
  [PASS] báo cáo có mục/chữ: Q1S MENU PATHS PASS
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: slot 2
  [PASS] báo cáo không có câu: /Failed: [1-9]/
```


## Sửa theo bản chấm

- `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs:71`, `:99`, `:555` và `:596` — Kiểm tra lớp jumpscare còn tồn tại và đang bật trong pha cần hiển thị. Khi lớp bị tắt hoặc bị hủy, đường phục hồi tại `Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs:119` dùng lại mốc và trạng thái ảnh của lượt bắt hiện tại.
- `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs:75`, `:77` và `:106` — Áp dụng cùng điều kiện sẵn sàng cho **Hồi sinh** và **Thoát game**. Kiểm tra từng nút khi bảng còn ẩn theo trình tự và kiểm tra tương tác của cả hai khi bảng đã hiện. Cập nhật hành vi tại `Docs/Blackwood/CHANGELOG.md:363` và `Docs/Blackwood/HUONG_DAN_CHOI.md:92`.
- **Q1S DEATH UI RECOVERY PASS 16/16.** Hai Editor vào sảnh co-op bằng slot 2. Trên Host ban ngày, chạy lại 10 ca cũ và sáu ca mới. Hai ca tắt hoặc hủy lớp jumpscare dùng ảnh đang bật. Sau 0,105–0,132 giây, ảnh cùng texture hiện lại, âm mẫu im lặng tiếp tục tiến và cả hai nút sẵn sàng ở 3,529–3,605 giây tính từ mốc gốc 3,500 giây. Bốn ca còn lại tắt component, tắt GameObject, hủy component hoặc tắt tương tác riêng của nút **Thoát game**.
- `Temp/Blackwood/q1s/final-review/cases.cs.txt` đếm các đối tượng coroutine thực sự được Unity trả về ngay sau lượt bắt và ở các frame sau đó. `cases.txt:5`–`:95` ghi từng ca. Có 2 lần khởi chạy khi coroutine cũ được thay giữa hiệu ứng hoặc giữa lúc hiện dần, và 1 lần khi giao diện hỏng sau hiệu ứng. Khi cả hai nút sẵn sàng, cả 16 ca đều có 0 coroutine đang chạy, 1 nút mỗi loại, 1 sự kiện bị bắt, 1 sự kiện chết và 1 lượt phạt. Yêu cầu bắt lặp bị từ chối. Ca hủy CanvasGroup trong lúc hiện dần tiếp tục từ alpha 0,390 lên 0,598.
- EventSystem raycast đúng cả hai nút trong 16 ca. Sự kiện bấm **Hồi sinh** có ACK ở 5 m, điều khiển vẫn khóa tới khi máy chủ xác nhận proxy đã về giường. Ca riêng trong `Temp/Blackwood/q1s/final-review/quit-click.txt` xác nhận **Thoát game** đã phục hồi và đưa Host ra khỏi Play khi ACK đã đến nhưng máy chủ vẫn chờ xác nhận tại giường. Harness gửi sự kiện bấm của EventSystem đến đích tìm được qua raycast. Kiểm thử tập trung vào Host trong Unity Editor.
- Đã chụp lại và mở 18 ảnh 1920 × 1080. Hai ảnh `jumpscare-layer-disabled-image.png` và `jumpscare-layer-destroyed-image.png` cho thấy khuôn mặt jumpscare phủ kín màn hình trước khi bảng chết hiện. 16 ảnh sau phục hồi cho thấy mỗi ảnh chỉ có một bảng viền đỏ **BẠN ĐÃ CHẾT**, phụ đề đọc rõ, **HỒI SINH** bên trái và **THOÁT GAME** bên phải trên nền sàn gỗ tối. Ảnh chính `Temp/Blackwood/q1s/q1s_death_ui_recovery.png` lấy từ ca hủy component nút **Thoát game**. Các ảnh còn lại nằm trong `Temp/Blackwood/q1s/final-review/`.
- Hai Editor đã dừng Play. `read_console` trả 0 lỗi trên cả hai. `run_tests` EditMode nhóm `Blackwood.Tests`, job `de3a0e986b9843bca4651de52f78f653`, ghi Passed: 165, Failed: 0, Skipped: 0. Editor chính vẫn có 0 lỗi sau EditMode.
- Đã sao lưu và khôi phục Editor PlayerPrefs. SHA-256 khớp trước và sau cho PlayerPrefs, save slot 2 và cả sáu font SDF. Không có font bị Unity ghi lại trong lượt này. Kết quả nằm trong `Temp/Blackwood/q1s/final-review/checksums.txt`.

### Kết quả gate cuối


```text
GATE Q1S: PASS  (19/19 mục đạt, 21:45:41)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/Q1S_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/Q1S_gemini_report.md
  [PASS] ảnh Temp/Blackwood/q1s/*.png ≥ 2
  [PASS] ảnh chụp mới trong vòng: q1s_death_ui_recovery.png
  [PASS] ảnh chụp mới trong vòng: q1s_menu_retry.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/Q1S_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: Q1S DEATH UI RECOVERY PASS
  [PASS] báo cáo có mục/chữ: Q1S MENU PATHS PASS
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: slot 2
  [PASS] báo cáo không có câu: /Failed: [1-9]/
```

## Sửa theo bản chấm

- `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs:100` và `:505` lưu trạng thái hiển thị ảnh của lượt bắt và kiểm tra `RawImage.isActiveAndEnabled` trong pha jumpscare. Khi ảnh đáng lẽ đang hiện bị tắt riêng, giao diện được dựng lại theo mốc gốc. Lượt chủ động ẩn ảnh chạy một coroutine.
- `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs:150` và `:172` dùng đích raycast trên cùng ở cả lúc nhấn và lúc nhả. Đường dự phòng chỉ nhận hai nút của màn chết khi chúng là đích raycast, kể cả khi module nhập liệu bị tắt. Cập nhật hai hành vi trong `Docs/Blackwood/CHANGELOG.md:361` và `Docs/Blackwood/HUONG_DAN_CHOI.md:91`.
- **Q1S DEATH UI RECOVERY PASS 2/2** cho hai ca ảnh trên Host ban ngày, với hai Editor vào ván qua sảnh và dùng slot 2. Lúc tắt riêng `RawImage`, lớp jumpscare và manager vẫn bật. Ảnh cùng texture hiện lại sau 0,080 giây, âm mẫu im lặng tiếp tục từ mẫu 57388 đến 62092. Hai nút sẵn sàng ở 3,556 giây so với mốc gốc 3,500 giây. Cả hai ca có một sự kiện bị bắt, một sự kiện chết và một lượt phạt. Máy chủ đã nhận ACK khi proxy cách giường 5 m và chỉ mở điều khiển sau khi xác nhận vị trí tại giường. Xem `Temp/Blackwood/q1s/pointer-image-fix/image-cases.txt`.
- **Q1S DEATH UI RECOVERY PASS 4/4** cho các ca chuột qua Input System. Lớp phủ có Button nhận một click, màn chết nhận 0 click và Host vẫn bị hạ. Khi module tắt, raycast vẫn chặn cả hai nút bên dưới lớp phủ. Sau khi tắt nhận raycast trên lớp phủ, đường dự phòng hồi sinh được. Tắt riêng action click vẫn hồi sinh qua đường dự phòng, luồng bình thường gửi đúng một click, và **Thoát game** vẫn dừng Play khi module tắt và raycast trỏ tới nút. Xem `Temp/Blackwood/q1s/pointer-image-fix/pointer-cases.txt`. Lượt này chạy thao tác chuột trên Host.
- Đã chụp lại và mở ảnh chính `Temp/Blackwood/q1s/q1s_death_ui_recovery.png`. Ảnh hiện một bảng viền đỏ với tiêu đề **BẠN ĐÃ CHẾT**, phụ đề đọc rõ, **HỒI SINH** ở trái và **THOÁT GAME** ở phải trên nền sàn gỗ tối. Ảnh `rawimage-disabled-image.png` trong thư mục `pointer-image-fix/` cho thấy khuôn mặt jumpscare phủ kín khung hình trước khi hiện bảng. Các ảnh `image-intentionally-hidden.png` và `module-disabled-quit.png` đều hiện đủ hai nút trên bảng chết. Các ảnh `active-overlay.png` và `passive-overlay.png` đều đọc rõ hai nhãn nút dưới lớp phủ rất mờ. Log ghi đích click của từng ca.
- Hai Editor đã dừng Play. `read_console` trên Host có 0 lỗi trước và sau EditMode. Player 2 ghi một lỗi đồng bộ cảnh của Unity Multiplayer Play Mode khi thoát Play, `ArgumentException: Scene file not found: ''.` Đã lưu stack trace vào `console-player2-before-clear.json` rồi xóa Console. Lần đọc cuối của Player 2 có 0 lỗi.
- `run_tests` EditMode nhóm `Blackwood.Tests`, job `2969505a7e544352b7b9c51e15a49bb0`, ghi Passed: 165, Failed: 0, Skipped: 0. Đã khôi phục Editor PlayerPrefs từ bản sao lưu. SHA-256 trước và sau khớp cho PlayerPrefs, save slot 2 và sáu font SDF. Xem `Temp/Blackwood/q1s/pointer-image-fix/checksums.txt`.

### Kết quả gate cuối


```text
GATE Q1S: PASS  (19/19 mục đạt, 21:57:29)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/Q1S_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/Q1S_gemini_report.md
  [PASS] ảnh Temp/Blackwood/q1s/*.png ≥ 2
  [PASS] ảnh chụp mới trong vòng: q1s_death_ui_recovery.png
  [PASS] ảnh chụp mới trong vòng: q1s_menu_retry.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/Q1S_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: Q1S DEATH UI RECOVERY PASS
  [PASS] báo cáo có mục/chữ: Q1S MENU PATHS PASS
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: slot 2
  [PASS] báo cáo không có câu: /Failed: [1-9]/
```


## Sửa theo bản chấm (Gemini 4 Hydrogen High — tiếp nối phần Codex đang làm dở)

- `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs:80–168` và `:185–191` — Bổ sung `HasCoopButtonRaycastTarget`, `AllowsCoopDeathRaycast` (duyệt mọi `CanvasGroup` từ từng nút lên tổ tiên, tôn trọng `ignoreParentGroups`) và `CanDeathRaycasterReachButton` (gọi `deathRaycaster.Raycast` trực tiếp tại tâm của **Hồi sinh** và **Thoát game**, bỏ qua lớp phủ đặt ngoài `DeathScreenLayer` nhưng bắt kẹt nếu `blocksRaycasts = false`, `raycastTarget = false` hoặc có vật cản bên trong `DeathScreenLayer`). `:708–718` đồng bộ `blocksRaycasts = true` và `LayoutRebuilder.ForceRebuildLayoutImmediate` khi mở nút.
- Cập nhật mô tả tại `Docs/Blackwood/CHANGELOG.md:364` và `Docs/Blackwood/HUONG_DAN_CHOI.md:91`.
- **Q1S DEATH UI RECOVERY PASS 5/5** trên Multiplayer Play Mode (2 Editor Host + Player 2 vào qua sảnh co-op ở slot 2, Ngày 1 · Sáng). Kiểm tra 5 ca trong `Temp/Blackwood/q1s/raycast-path-fix/cases.txt`:
  1. `card-group-noblock`: gắn `CanvasGroup(interactable=true, blocksRaycasts=false)` lên `DeathCard` sau khi 2 nút hiện (`interactableNow=True`, `readyNow=False`, `rayHitNow=DeathScreenLayer`) -> tự dựng lại ở `3,658s` (`activeCoroutines=0`, `rTop=RespawnButton`, `qTop=QuitButton`).
  2. `container-during-jumpscare`: gắn `CanvasGroup(interactable=true, blocksRaycasts=false)` lên `ButtonContainer` giữa jumpscare lúc `1,266s` (`canPresentImmediately=False`, `hasPresentation=False`) -> dựng lại hoàn chỉnh ở `3,539s`.
  3. `canvas-group-noblock`: gắn `CanvasGroup(interactable=true, blocksRaycasts=false)` lên `DeathJumpscareCanvas` (`interactableNow=True`, `readyNow=False`, `rayHitNow=null`) -> dựng lại ở `3,668s`.
  4. `target-graphic-noraycast`: tắt `respawnBtn.targetGraphic.raycastTarget = false` (`readyNow=False`) -> dựng lại ở `3,697s`.
  5. `overlay-preserved`: đặt lớp phủ hợp lệ `Q1SClickBlocker` trực tiếp dưới `DeathJumpscareCanvas` (`sibSameCanvas=True`, `readyWhileSibOverlay=True`, `topHit=Q1SClickBlocker`, không dựng lại UI); bấm chuột thật đánh trúng lớp phủ (`sibClicks=1`, `uiClicks=0`, `isDown=True`), `FindCoopPointerButton` khi tắt input module cũng trả `null` cho cả hai nút (`fallbackBlocked=True`); sau khi tắt `raycastTarget` trên lớp phủ thì bấm **Hồi sinh** bình thường.
  - Cả 5/5 ca đều bấm chuột thật qua Input System Mouse ảo (không gọi `onClick`), qua chốt cách giường 5 m (`ack=True`, `confirmed=False`, `down=True`, `controls=False`) rồi xác nhận về tới giường Nhà Hale `(94.600, 10.600, -62.400)` (`down=False`, `controls=True`).
- Đã chụp và mở kiểm tra bằng mắt các ảnh 1920 × 1080: `Temp/Blackwood/q1s/q1s_death_ui_recovery.png`, `Temp/Blackwood/q1s/raycast-path-fix/card-group-recovered.png`, `canvas-group-recovered.png`, `target-graphic-recovered.png` và `sibling-overlay.png` (mỗi ảnh hiện đúng 1 bảng viền đỏ **BẠN ĐÃ CHẾT**, dòng phụ đề rõ, nút **HỒI SINH** trái và **THOÁT GAME** phải).
- Đã dừng Play Mode trên cả Host và Player 2; `read_console` (lọc `error`) trả **0 lỗi** trên cả Host và Player 2.
- `run_tests` EditMode nhóm `Blackwood.Tests` (job `2a687267d59841beb08942b558c3c0f3`): **Passed: 165, Failed: 0, Skipped: 0**; `read_console` trên Editor chính sau EditMode vẫn **0 lỗi**.
- Đã sao lưu và khôi phục PlayerPrefs, save slot 2 và đối chiếu SHA-256 trước/sau cho PlayerPrefs (`F0513961...`), slot 2 (`D7562BF1...`, `restored=False`) và cả 6 font SDF tại `Temp/Blackwood/q1s/raycast-path-fix/checksums.txt`.

### Kết quả gate sau sửa cuối Q1S

```text
GATE Q1S: PASS  (19/19 mục đạt, 23:05:07)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/Q1S_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/Q1S_gemini_report.md
  [PASS] ảnh Temp/Blackwood/q1s/*.png ≥ 2
  [PASS] ảnh chụp mới trong vòng: q1s_death_ui_recovery.png
  [PASS] ảnh chụp mới trong vòng: q1s_menu_retry.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/Q1S_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: Q1S DEATH UI RECOVERY PASS
  [PASS] báo cáo có mục/chữ: Q1S MENU PATHS PASS
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: slot 2
  [PASS] báo cáo không có câu: /Failed: [1-9]/
```
