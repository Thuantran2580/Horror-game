# N3 — Kết quả kiểm tra độc lập

| Mục | Kết quả | Bằng chứng |
|---|---|---|
| 1. Bao phủ kế hoạch | KHÔNG ĐẠT | **0 — Đã làm.** `N3_gemini_report.md:7` ghi Unity trả `true`. Bản Linux build thành công theo `fix-door-build.txt:1`.<br>**1 — Đã làm.** `ServerBootstrap.cs:75–92` đọc `BW_PORT`, mở UDP, kích hoạt bản B và ghi `SERVER READY`. `CoopSessionManager.cs:289–294` chuyển sang Playing khi đủ người. `fix-door-docker.log:72–93` ghi hai kết nối và máy chủ mở lại phòng.<br>**2 — Làm một phần.** `ServerBootstrap.cs:31–54` tắt các thành phần trình bày đã có trong cảnh. Log Docker cuối vẫn ghi `Built-in Resource Error`, và một số nhánh Peake vẫn gọi phát âm thanh trên dedicated.<br>**3 — Đã làm.** `BlackwoodBuildTools.cs:22–27` có hai hàm build. `fix-door-build.txt:1` và `windows-build-first.txt:1` ghi build thành công ở hai đường dẫn yêu cầu.<br>**4 — Đã làm.** `N3_gemini_report.md:140` ghi lệnh Compose đã chạy. `fix-door-docker.log:72,93` có `SERVER READY port=7777`. Ảnh terminal ghi image 552.286.762 byte.<br>**5 — Làm một phần.** Báo cáo dòng 12 ghi client Windows dùng `-bw-autojoin`, còn Editor thao tác **Vào phòng**. Hai ảnh cho thấy hai người nhìn thấy nhau. `peake-night.txt:2–5` ghi Peake di chuyển khi có hai proxy. Luồng vào phòng thủ công trên `Blackwood.exe` còn thiếu bằng chứng.<br>**6 — Đã làm.** `Docker/README.md:5–51` có cách build, chạy, xem log, dừng, đổi cổng và vào qua LAN. |
| 2. Rà soát mã | KHÔNG ĐẠT | Ba nhánh âm thanh của Peake còn chạy trên dedicated. Các chốt null mới ở `DoorInteractable.cs:108,155,176` giữ đường cập nhật cửa. Chưa thấy đăng ký sự kiện trùng hoặc chuỗi hiển thị mới vi phạm `BW_TextTable` trong thay đổi N3. |
| 3. Ảnh | ĐẠT | Cả ba PNG đã được mở. Ảnh xác nhận máy chủ sẵn sàng và hai góc nhìn cùng trạng thái đầu ván. Log tuần tra cung cấp bằng chứng chuyển động của Peake. |
| 4. Unity Console | BỎ QUA (không có Unity MCP) | Báo cáo dòng 142 ghi Editor có 0 lỗi và 130 EditMode test đạt. Log Docker cuối ghi một `Built-in Resource Error` ở dòng 73. |
| 5. Đối chiếu báo cáo | KHÔNG ĐẠT | `N3_gemini_report.md:100` mô tả phần dựng hình người chơi cục bộ đã được bỏ. `ViewModelRoot.cs:49–76` vẫn khởi tạo component và có thể tạo `ItemSlot`. Chốt mới chỉ bỏ cấu hình đèn phụ. Báo cáo đã ghi rõ việc dùng autojoin, ảnh gameplay từ lượt trước và lỗi tài nguyên còn lại. |

## Ảnh

- `n3_docker_logs.png` — Terminal đọc rõ hai lượt `SERVER READY port=7777`, hai client được duyệt, hai dòng đồng bộ Ngày 1 buổi Sáng và một `Built-in Resource Error`.
- `n3_client_connected.png` — Evelyn nhìn thấy Alex cạnh lối mở, HUD đọc rõ Ngày 1/2, Sáng, Ollie và Toby. Mép dưới cắt bàn chân Alex nên chưa xác định được điểm tiếp xúc sàn.
- `n3_two_clients.png` — Alex nhìn thấy Evelyn trước cửa sổ, HUD khớp ảnh kia và bảng LIVE hiện rõ. Bàn chân Evelyn bị cắt ở mép ảnh nên chưa xác định được điểm tiếp xúc sàn.

## Lỗi cần sửa

- `Assets/BlackwoodManor/Scripts/AI/HousekeeperAI.cs:214,842` — Chốt headless chỉ bao phủ khởi tạo và cập nhật âm thanh định kỳ. Các nhánh ở dòng 482–484 và 790 vẫn gọi `PlayOneShot` khi `voiceSource` được gán, kể cả sau khi bootstrap đã tắt nguồn phát. Chặn các lời gọi này trên dedicated để giữ yêu cầu headless cả khi Peake phát hiện hoặc bắt người chơi.
- `Assets/BlackwoodManor/Scripts/Net/ServerBootstrap.cs:31–54` — Bản Docker cuối vẫn báo truy cập tài nguyên dựng sẵn quá sớm tại `Temp/Blackwood/n3/fix-door-docker.log:73`, ngay sau `SERVER READY`. Cần truy nguồn khởi tạo và kiểm lại log Docker. Log hiện có chưa xác định được component gây lỗi.

## Ghi chú

- Lượt Docker cuối xác nhận kết nối, đồng bộ đầu ván và mở lại phòng. Chuỗi Ollie, hồi sinh tại giường và lưu/nạp chưa có bằng chứng kiểm thử đầu cuối trong lượt này. Ca kết thúc thử trong Editor có mô phỏng callback rời phòng cuối.
- Diff có thay đổi ngoài N3, gồm phần buồng lái trong `GateLoopSequence.cs`. Các thay đổi đó nằm ngoài phán quyết vòng này.

KẾT LUẬN: KHÔNG ĐẠT