# Q1R — Khắc phục hai lỗi co-op còn lại của Q1

Người lập: Codex · Ngày 2026-12-05 · Thực hiện trên cây làm việc hiện có sau bản chấm Q1 lúc 00:23.
Đầu vào: Q1_review.md, Q1_gemini_report.md, LESSONS.md và luật Unity trong CLAUDE.md, GEMINI.md.
Snapshot Q1 gốc không còn trên đĩa. Hai bản ghi CLI bị cắt và thiếu hash của các mục ban đầu. Lượt này chụp snapshot mới chỉ để kiểm các thay đổi Q1R. Các thay đổi trước đó vẫn phải được đối chiếu và duyệt riêng trước khi chốt Q1 hoặc mở F.

## Quyết định đã chốt

- Chỉ sửa hai lỗi còn lại trong bản chấm Q1, giữ snapshot và báo cáo Q1 cũ. Không tự commit, không chạy F.
- Kiểm Play Mode bằng Unity MCP, slot 2, vào ván bằng lối chơi bình thường. Harness chỉ gây lỗi và quan sát, không đặt GameFlow. Kiểm và dừng Play trước khi sửa/lưu.
- Giữ cờ xác nhận hồi sinh theo số thứ tự và vị trí server đã có. Tiến trình ngủ, Rọi đèn và kết thúc không đổi vì lượt sửa này.

## Việc

1. CoopSessionManager.ReturnToMenuWithToast / RetryMenuLoad và LoadingScreen.Load: ngừng gameplay ngay khi phiên co-op kết thúc. Thử cả đường tải thường và đường tải lại. Nếu cả hai cùng lỗi, người chơi phải còn thao tác được qua đường khôi phục hiển thị, có thể thử lại để về menu khi đường tải được khôi phục. Giữ lý do rời phòng, tránh nhiều tác vụ tải trùng và không nạp save mới.
2. NetStorySync.TryCatch / ShowDeathRpc và UI chết: nếu DeathScreenManager chưa tồn tại hoặc chưa sẵn sàng lúc bị bắt, lưu thông báo chờ theo owner và hiển thị đúng một lần khi UI xuất hiện. Không trừ phạt lần hai, không bật lại điều khiển trước quy trình xác nhận hồi sinh. Hủy thông báo chờ khi rời phiên, hết ván hoặc despawn.
3. Test hồi quy hai lỗi bằng entry point đang dùng. Cập nhật hai log chơi/hướng dẫn theo hành vi đã kiểm, và viết Q1R_gemini_report.md, ghi riêng kết quả và hạn chế.

## Kiểm tra

- Buộc cả hai lần tải menu lỗi giữa một ván co-op, xác minh người chơi đã ra khỏi trạng thái Playing, có đường thử lại dùng được và về menu sau khi bỏ lỗi. Ghi Q1R MENU RECOVERY PASS. Chụp Temp/Blackwood/q1r/q1r_menu_recovery.png, thấy rõ thao tác khôi phục.
- Tạm thiếu UI ngay lúc bị bắt, khôi phục UI rồi xác minh chỉ một màn chết và nút hồi sinh dùng được. Hai người vẫn về hai vị trí khác nhau, server giữ đúng thứ tự xác nhận. Ghi Q1R DEFERRED DEATH PASS. Chụp Temp/Blackwood/q1r/q1r_deferred_death.png, thấy trạng thái chết và nút hồi sinh.
- Mở hai ảnh để kiểm nội dung, chạy run_tests EditMode nhóm Blackwood.Tests, dừng Play và đọc Console. Ghi số Passed và tỷ lệ thất bại thực tế. Giữ PlayerPrefs và save slot 2 như trước lượt.
- Chạy orch_gate.py check Q1R. Báo rõ mọi tiêu chí thiếu. Cổng Q1R không thay thế cổng hoặc bản chấm Q1 cũ.
