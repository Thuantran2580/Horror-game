# Q1R — Kết quả kiểm tra độc lập

| Mục | Kết quả | Bằng chứng |
|---|---|---|
| 1. Phạm vi kế hoạch | KHÔNG ĐẠT | **Việc 1 — Một phần.** `CoopSessionManager.cs:529` chuyển sang `Boot` và dòng 540 xóa yêu cầu nạp save. `menu-test.txt:1–4` xác nhận hai lượt tải lỗi, nút **Thử lại** hoạt động, lý do rời phòng được giữ và game về `Menu` ở slot 2. Chưa có ca rời phòng tải thành công ngay lượt đầu. **Việc 2 — Một phần.** `NetStorySync.cs:89–131` giữ thông báo trên proxy owner và `NetPlayerProxy.cs:115,153` xử lý khi UI sẵn sàng hoặc khi despawn. `deferred-test.txt:1–3` ghi một lượt phạt và một lần hiện màn chết. `respawn-server.txt:1–5` ghi cả hai vẫn bị hạ khi mới có ACK, sau đó được hồi sinh tại hai điểm cách nhau 2,200 m khi máy chủ xác nhận đã tới nơi. Còn khoảng hở khi UI biến mất trong lúc chạy hiệu ứng chết. **Việc 3 — Một phần.** Hai ca hồi quy và hai log dự án đã có. `editor.log:2873,2895` ghi lượt chạy EditMode, còn số 165/165 và việc khôi phục PlayerPrefs/save theo SHA-256 được ghi trong báo cáo. |
| 2. Rà soát mã | KHÔNG ĐẠT | Có hai chuỗi UI viết trực tiếp và một đường có thể làm mất màn hồi sinh. Trong thay đổi Q1R, chưa thấy đăng ký sự kiện trùng, lỗi null trực tiếp, ký tự cấm trong chuỗi hiển thị mới hay thay đổi trực tiếp vào chuỗi Ollie và cơ chế lưu/đọc save. Đường rời phòng đã thoát `Playing`, còn đường hiện thông báo chờ kiểm tra `GameFlow.IsPlaying`. |
| 3. Ảnh | ĐẠT | Đã mở cả hai PNG. Chữ và nút theo yêu cầu đọc được, trạng thái hiển thị khớp với từng ca. Thao tác bấm và trình tự hồi sinh được đối chiếu bằng log. |
| 4. Console | BỎ QUA (không có Unity MCP) | Báo cáo ghi 0 lỗi trên hai Editor sau EditMode và một lỗi công cụ Unity AI Relay trong Play. |
| 5. Đối chiếu báo cáo | KHÔNG ĐẠT | Ảnh và log hỗ trợ hai kết quả chính. Riêng khẳng định yêu cầu bắt lặp bị từ chối thiếu kết quả riêng trong `deferred-test.txt`. Log chỉ ghi bộ đếm phạt vẫn là `1`. Chữ ký SHA-256 và tổng số EditMode chỉ có ghi nhận từ người làm trong các bằng chứng đã đối chiếu. |

## Ảnh

- `q1r_menu_recovery.png` — Lý do rời phòng, thông báo lỗi tải menu và nút đỏ **Thử lại** đều rõ. HUD và tay cầm đèn vẫn hiện dưới lớp phủ. Trạng thái `Boot` và kết quả bấm nút nằm trong log.
- `q1r_deferred_death.png` — **BẠN ĐÃ CHẾT**, **HỒI SINH** và **THOÁT GAME** đều đọc được, dấu tiếng Việt hiển thị đúng. Nền tối và khung hình che chân nhân vật nên chưa thể đánh giá vật nổi hoặc chìm. Vị trí hồi sinh được xác nhận qua log máy chủ.

## Lỗi cần sửa

- `Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs:120` — Cờ chờ bị xóa trước khi coroutine hiện màn chết hoàn tất. Nếu GameObject của UI bị tắt hoặc hủy trong khoảng này, lần cập nhật sau sẽ bỏ qua việc hiện lại khi UI trở về. Máy chủ vẫn giữ owner ở trạng thái bị hạ và người chơi có thể mất nút **Hồi sinh**.
- `Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs:565` và `Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs:570` — Thông báo lỗi tải menu và nhãn **Thử lại** dùng chuỗi Việt/Anh trực tiếp qua `Loc.Pick`. Hai chuỗi mới cần lấy từ `BW_TextTable`.

## Ghi chú

Các thay đổi cũ về đồng bộ Ollie, xác nhận hồi sinh và tương thích save cùng xuất hiện trong diff của cây làm việc. Kết luận này chỉ xét thay đổi Q1R. Ca bắt diễn ra ban ngày trên hai Editor cùng máy, đúng với giới hạn ghi trong báo cáo.

KẾT LUẬN: KHÔNG ĐẠT