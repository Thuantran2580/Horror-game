# Q1 — Kết quả kiểm tra độc lập

| Mục | Kết quả | Bằng chứng |
|---|---|---|
| 1. Độ phủ kế hoạch | KHÔNG ĐẠT | Việc 2, 4 và 6 còn thiếu. Chi tiết từng việc ở dưới. |
| 2. Rà soát mã | KHÔNG ĐẠT | Nhánh rời co-op vẫn có thể để game ở `Playing` sau khi ngắt mạng. Luồng hồi sinh còn có thể kẹt nếu màn chết chưa sẵn sàng lúc bị bắt. |
| 3. Ảnh | ĐẠT | Hai góc nhìn cho thấy Alex và Evelyn ở hai vị trí riêng. Kết quả `isGrounded=true` và khoảng cách 2,200 m đến từ `review6-respawn.json`. Ảnh restart cho thấy menu và toast đọc được. Trạng thái Docker `healthy` được xác nhận bằng `docker-ps-review2-final.txt:2`. |
| 4. Console | BỎ QUA (không có Unity MCP) | `review6-respawn.json` ghi lần đọc Console của host trả về 0 mục. Báo cáo dòng 410 ghi Player 2 từng có ba lỗi công cụ Editor. |
| 5. Báo cáo và bằng chứng | KHÔNG ĐẠT | `Q1_gemini_report.md:21` đánh dấu Q1-03 **ĐÃ SỬA**, nhưng bằng chứng mới xác nhận đã giới hạn nhịp gửi và thêm bộ đếm. Chưa có số đo đối chiếu hoặc ca tái kiểm lỗi đầy hàng đợi. Các marker Docker có bằng chứng cho lượt cũ. Lượt sửa cuối được kiểm trong Editor, như báo cáo đã ghi. |

### Đối chiếu từng việc trong kế hoạch

| Việc | Mức hoàn thành | Bằng chứng |
|---|---|---|
| 1. Lập bảng rà soát | Xong | `Q1_gemini_report.md:19–51` ghi trạng thái, vị trí mã và bằng chứng hoặc lý do hoãn cho các mục rà soát. |
| 2. Sửa P0/P1 và lỗi N3 chuyển sang | Một phần | `HousekeeperAI.cs:622, 625, 941, 1002, 1024` chặn phát clip trên dedicated. `docker-review2-native-trace.log:221` truy lỗi tài nguyên về Analytics. `docker-review2-verified.log:74–75` ghi server khởi động qua điểm lỗi cũ. Quy tắc phạt giờ Q1-04 và build sạch Q1-09 còn hoãn. Q1-03 và Q1-18 thiếu phép đo giữa ván với hai client. Gợi ý rọi đèn đúng người chưa được kiểm bằng hai máy. |
| 3. EditMode | Xong | `CoopNetTests.cs:85–96` có ca kiểm quyền, phiếu ngủ và vị trí hồi sinh. `StoryCampaignBTests.cs:743–798` có ca tương thích save, dữ liệu hỏng và ghi nguyên tử. Báo cáo dòng 59 và 410 ghi từ 141 lên 165 ca đạt, 0 thất bại. |
| 4. Hồi quy qua Docker và save cũ | Một phần | `docker-q1-fix.log:247` ghi cả hai owner xác nhận giải thoát Ollie. `respawn-positions.txt:1` ghi hai vị trí hồi sinh cách 2,200 m. `network-drop-result.txt:1`, `rejoin-result.txt:1` và `restart-menu-result.txt:1` ghi ngắt mạng, vào lại và về menu sau restart. `save-playtest.txt:1` và `save-review2.txt:1` ghi nạp save cũ ở slot 2 và trao thuyền khi còn 0 lượt trấn an. Luồng Docker đầy đủ chưa chạy lại với hai thay đổi cuối về ACK hồi sinh và tải cảnh. |
| 5. Vận hành Docker | Xong | `Docker/docker-compose.yml:15–32` có cờ Ollama, kiểm tiến trình/cổng UDP và xoay log. `docker-review2-verified.log:74–75` ghi dùng lời thoại có sẵn rồi `SERVER READY`. Báo cáo dòng 11 ghi mục xử lý sự cố trong README. |
| 6. Nợ kỹ thuật an toàn | Một phần | `Q1_gemini_report.md:96–104` phân loại thay đổi và ghi tham chiếu asset cần rà soát. Dòng 76 xác nhận chưa lọc biến thể shader, chưa đo hai lượt build sạch PC/Android và chưa có ứng viên mã chết đủ căn cứ để xóa. |
| 7. Báo cáo vận hành và nợ còn lại | Xong | `Q1_gemini_report.md:81–94` có đánh giá server, PC, Android, chạy lâu và danh sách nợ còn lại. |

## Ảnh

- `q1_coop_respawn.png` — Thấy toàn thân Alex riêng khỏi nhân vật cầm đèn. Mép giày và sàn hiện rõ, nhưng góc nhìn chưa xác nhận chính xác điểm tiếp xúc.
- `q1_coop_respawn_peer.png` — Evelyn đứng cạnh giường, hai giày hiện sát mặt sàn, không thấy xuyên sàn rõ rệt. Đây là góc đối diện từ lượt trước.
- `q1_docker_health.png` — Client ở Nhà Hale, HUD Ngày 1/2 · Sáng đọc được, thanh đồ che chân Alex. Trạng thái `healthy` nằm trong log Compose.
- `q1_door_deferred_closed.png` — Hai cánh cam và xanh của mô hình thử xoay về giữa, chân cánh nhìn sát sàn xám.
- `q1_door_deferred_open.png` — Hai cánh mô hình thử xoay sang hai bên, để lộ lối giữa. Ảnh thể hiện góc mở, còn trạng thái khóa và collider cần log.
- `q1_menu_load_fallback.png` — Menu chính và toast “Mất kết nối tới phòng co-op.” đọc được, màn tải đã biến mất.
- `q1_save_compat.png` — Góc nhìn cạnh giường, HUD đọc được và ghi Ollie “Đã giải thoát”. Phiên bản save được xác định bằng log.
- `q1_save_compat_last_calm.png` — HUD Ngày 2/2 · Gần sáng, còn 0/3 lượt và hiện lời nhắc đặt thuyền cho Ollie.
- `q1_save_compat_last_calm_delivered.png` — Toast xác nhận Ollie đã nhận thuyền, lời nhắc chuyển sang đặt bức vẽ.
- `q1_server_restart.png` — Menu chính hiện toast mất kết nối rõ ràng. Log xác nhận sự kiện restart.
- `review6-respawn-host.png` — Cùng khung hình Alex như ảnh hồi sinh chính, thấy sàn quanh hai giày.
- `diagnostics/editor-after-tests-2.png` — Unity báo ổ dự án còn dưới 1 GB và che Game View.
- `diagnostics/editor-after-tests.png` — Cùng cảnh báo ổ đĩa, bảng Multiplayer Play Mode hiện phía sau.
- `diagnostics/editor-diagnostic.png` — Cửa sổ MCP che phần lớn Game View tối của `BW_Main`.
- `diagnostics/review2-desktop-final.png` — Unity đang chờ callback Test Runner, ảnh chưa hiển thị kết quả test.
- `diagnostics/review2-desktop.png` — Game View nền đen báo “No cameras rendering”.
- `diagnostics/review3-desktop.png` — Cảnh báo ổ đĩa đè lên hộp biên dịch shader khi Player 2 đang kích hoạt.
- `diagnostics/review4-desktop-2.png` — Unity báo thiếu dung lượng, phía sau còn thấy HUD Radar.
- `diagnostics/review4-desktop.png` — Cùng hộp thoại thiếu dung lượng trên Game View tối.
- `diagnostics/review5-desktop.png` — Windows báo thiếu dung lượng trước cửa sổ Unity.
- `review3-before/q1_coop_respawn.png` — Alex đứng đối diện camera vào Nửa đêm, cảnh tối và HUD che chân.
- `review5-before/q1_coop_respawn.png` — Alex đứng riêng trước camera vào buổi sáng, mép ảnh và thanh đồ che bàn chân.
- `review6-before/q1_coop_respawn.png` — Góc thấp thấy toàn thân Alex và sàn, điểm tiếp xúc giày với sàn vẫn khó xác định.

## Lỗi cần sửa

- **Rời co-op có thể để người chơi trong ván đã mất mạng.** `Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs:517–534` đóng phiên và đặt lại cờ, nhưng không chuyển `GameFlow` khỏi `Playing` trong lúc tải. Nếu cả hai lần tải lỗi, callback cuối chỉ nhả `returningToMenu`. Người chơi có thể vẫn ở cảnh cũ, mất phiên và chưa có menu để kết nối lại. `review6-loading.txt:1` cho thấy harness phải gọi lại sau ca lỗi kép.
- **Hồi sinh có thể kẹt nếu UI vắng mặt ngay lúc bị bắt.** `Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs:80–97` đặt `down=true` rồi bỏ qua việc mở màn chết nếu singleton chưa có. Tại dòng 110–113 và 176–177, cơ chế thử lại chỉ chạy sau khi đã nhận yêu cầu hồi sinh. Nếu UI xuất hiện muộn, người chơi vẫn bị hạ và chưa từng nhận nút để gửi yêu cầu. Ca `review6-respawn.json` kiểm UI mất sau khi đã bấm nút, nên chưa phủ nhánh này.

## Ghi chú

- Gate tự động báo `PASS 26/26`. Bản chấm dùng kết quả đó cho các kiểm tra tự động.
- Trong phần mã thuộc Q1, chưa thấy đăng ký event lặp hoặc chuỗi hiển thị mới dùng glyph cấm. Các ô vuông trên HUD pin và thay đổi có sẵn ở `GateLoopSequence.cs`, `JumpscareFX.cs`, `ModalUI.cs` nằm ngoài phần sửa Q1.
- Cảnh báo NavMesh và TMP vẫn xuất hiện lúc khởi động dedicated. Log lượt đã sửa Analytics xác nhận lỗi `Built-in Resource` biến mất trong lượt khởi động đó.

KẾT LUẬN: KHÔNG ĐẠT