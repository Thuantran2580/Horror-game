Người làm: Codex GPT‑6.

# Q1R — Khắc phục hai lỗi co-op còn lại của Q1

## Việc đã làm theo từng mục của kế hoạch

1. `CoopSessionManager.cs` dừng gameplay, khóa điều khiển và xóa yêu cầu nạp save đang chờ khi rời phiên. Nếu tải lại cảnh hiện tại rồi tải trực tiếp `BW_Main` đều lỗi, màn khôi phục hiện lý do rời phòng và nút **Thử lại**. Trong lúc tải, yêu cầu rời phòng hoặc thử lại lặp bị chặn. `LoadingScreen.cs` ẩn lớp phủ trước khi gọi callback.
2. `NetStorySync.cs` giữ thông báo trên proxy của người bị bắt và khóa điều khiển trong lúc chờ. `DeathScreenManager.cs` báo sẵn sàng sau khi khởi tạo UI. `NetPlayerProxy.cs` kiểm tra thông báo chờ ở mỗi khung hình và dọn khi despawn. Đường rời phiên và đường kết thúc cũng hủy thông báo chờ. Máy chủ giữ cơ chế xác nhận số thứ tự và vị trí hồi sinh.
3. Chạy hai ca hồi quy bằng Host và Player 2 qua sảnh co-op, dùng slot 2 (ô lưu số 3). Đã cập nhật `CHANGELOG.md` và `HUONG_DAN_CHOI.md` với bước **Thử lại** và hành vi màn chết xuất hiện trễ.

## Ảnh

- `Temp/Blackwood/q1r/q1r_menu_recovery.png` (1920 × 1080, đã mở). Giữa ảnh hiện “Bạn đã rời phòng co-op.”, bên dưới là “Không tải được menu chính.” và nút đỏ **Thử lại**. Sau lớp phủ tối vẫn thấy thẻ mục tiêu, bảng Ngày 1/2 · Sáng, thanh đồ và tay cầm đèn pin.
- `Temp/Blackwood/q1r/q1r_deferred_death.png` (1920 × 1080, đã mở). Hộp viền đỏ giữa ảnh có tiêu đề **BẠN ĐÃ CHẾT**, dòng “Bóng tối dinh thự chưa chịu buông tha.”, nút đỏ **HỒI SINH** bên trái và nút **THOÁT GAME** bên phải. Phía sau là sàn gỗ và bóng người trong cảnh tối.

## Kiểm thử

- **Q1R MENU RECOVERY PASS** — Từ menu tạm dừng của Host, chọn **Về menu chính** và xác nhận. Harness khiến API tải cảnh trả về rỗng đúng hai lượt. Ngay trong callback rời phòng, trạng thái là `Boot`, điều khiển tắt và cờ co-op đã hạ. Sau hai lỗi, kết nối đã đóng và nút **Thử lại** nhận sự kiện bấm qua raycast. Sau khi gỡ lỗi giả lập, nút mở `BW_Main` ở trạng thái `Menu`, hiện lại đúng lý do rời phòng, dọn lớp phủ và giữ slot 2. `SaveSystem.PendingLoad` rỗng. Chi tiết trong `Temp/Blackwood/q1r/menu-test.txt`.
- **Q1R DEFERRED DEATH PASS** — Gọi đường bắt của máy chủ khi singleton màn chết của Host tạm thời vắng mặt và component bị tắt. Trong lúc chờ, người chơi bị hạ, điều khiển tắt, không có sự kiện trình bày màn chết và bộ đếm bị bắt tăng đúng 1. Yêu cầu bắt lặp bị từ chối. Khi khôi phục UI, sự kiện và màn chết xuất hiện đúng một lần, nút **Hồi sinh** khả dụng.
- Cả hai người bấm **Hồi sinh**. Trong lúc harness giữ bước kiểm vị trí server, hai owner đã gửi ACK lượt 1, nhân vật còn bị hạ và điều khiển còn khóa. Khi bước kiểm được chạy lại, máy chủ xác nhận vị trí với đúng lượt 1 rồi bỏ trạng thái bị hạ. Hai proxy đứng tại `(94,600; 10,600; −62,400)` và `(94,600; 10,600; −64,600)`, cách nhau **2,200 m**. Chi tiết trong `Temp/Blackwood/q1r/deferred-test.txt` và `respawn-server.txt`, `respawn-host.txt`, `respawn-peer.txt` cùng thư mục.
- `run_tests` EditMode nhóm `Blackwood.Tests` trả **Passed: 165**, **Failed: 0**, **Skipped: 0**, tỷ lệ thất bại **0%**.
- Đã dừng Play trên cả hai Editor. `read_console` sau EditMode trả **0 lỗi** trên cả hai. Trong Play, Editor chính ghi một lỗi từ tiến trình Unity AI Relay thoát mã 0. Đã ghi nhận lỗi công cụ này trước khi dọn Console và chạy EditMode. Player 2 trả 0 lỗi ở lần đọc trong Play.
- Đã xuất và nhập lại PlayerPrefs Editor, đối chiếu SHA-256 khớp bản sao đầu lượt. SHA-256 của save slot 2 cũng khớp. Ba font SDF đã sửa sẵn là `BeVietnamPro-SemiBold`, `NotoSerif-Bold` và `NotoSerif-Regular`. Trạng thái Git cuối lượt vẫn chỉ liệt kê ba font này.

## Giới hạn / việc chưa làm

- Ca bị bắt diễn ra buổi sáng. Log xác nhận số lượt bị bắt, chưa đo lượng thời gian bị trừ ban đêm. Phạm vi chạy thực tế là hai Editor trên cùng máy.
- Unity MCP ban đầu chưa thấy Editor. Sau khi mở lại dự án, có lượt chờ hết hạn lúc nạp lại assembly. Bản thử đầu của harness đọc sai tên trường bộ đếm nên không biên dịch. Lượt ghi kết quả dùng `telemetry` và chạy qua entry point thật.

## Kết quả cổng

```text
GATE Q1R: PASS  (20/20 mục đạt, 15:51:04)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/Q1R_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/Q1R_gemini_report.md
  [PASS] ảnh Temp/Blackwood/q1r/*.png ≥ 2
  [PASS] ảnh chụp mới trong vòng: q1r_menu_recovery.png
  [PASS] ảnh chụp mới trong vòng: q1r_deferred_death.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/Q1R_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: Q1R MENU RECOVERY PASS
  [PASS] báo cáo có mục/chữ: Q1R DEFERRED DEATH PASS
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: slot 2
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
```
