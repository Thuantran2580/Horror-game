# Q1S — Khắc phục các lỗi từ bản chấm Q1R

Đầu vào: `Q1R_review.md`, `Q1R_plan.md`, `Q1R_gemini_report.md`, `CLAUDE.md`, `GEMINI.md` và `LESSONS.md`.

Q1S có snapshot riêng để cho phép sửa bảng chữ. Giữ nguyên cổng, báo cáo và ảnh của Q1R. Kiểm trên slot 2, vào ván qua lối chơi bình thường, khôi phục PlayerPrefs và save sau khi kiểm. Harness được gây lỗi và ghi nhận kết quả, không đặt GameFlow. Người làm không commit hoặc chạy F.

## Việc

1. Sửa vòng đời của thông báo chết trong `NetStorySync`, `NetPlayerProxy` và `DeathScreenManager`. Khi hiệu ứng chết bị ngắt do UI bị tắt hoặc thay, giữ khả năng hiển thị lại trên UI sẵn sàng. Xác nhận hiển thị sau khi nút hồi sinh thực sự dùng được. Chặn hai lần phạt, hai coroutine sống đồng thời và UI cũ hiện sau khi rời phiên, hết ván hoặc despawn. Giữ điều kiện server xác nhận tới điểm hồi sinh rồi mới mở quyền điều khiển.
2. Chuyển hai chuỗi lỗi tải menu và **Thử lại** từ `Loc.Pick` sang khóa Việt/Anh trong `BW_TextTable`. Giữ hành vi tải lần đầu và đường thử lại sau lỗi, lý do rời phòng, cơ chế chặn yêu cầu tải trùng và slot hiện hành.
3. Chạy các kiểm tra dưới đây, xem ảnh và cập nhật `CHANGELOG.md`, `HUONG_DAN_CHOI.md` cùng báo cáo `Q1S_gemini_report.md`. Ghi rõ bằng chứng, giới hạn và sai khác. Chỉ ghi dòng PASS khi ca thực sự đạt.

## Kiểm tra

- Trong co-op, làm UI chết bị tắt sau khi hiệu ứng bắt đầu và trước lúc nút xuất hiện. Tạo lại hoặc bật UI rồi kiểm đúng một màn chết khả dụng, một lần phạt, log riêng phản hồi yêu cầu bắt lặp và kiểm hồi sinh theo thứ tự server. Ghi `Q1S DEATH UI RECOVERY PASS` và chụp `Temp/Blackwood/q1s/q1s_death_ui_recovery.png` thấy nút hồi sinh.
- Kiểm riêng ca từ lần chấm thứ hai: giữ `DeathScreenManager` cũ bật và còn sống, hủy `DeathScreenLayer` hoặc canvas con giữa hiệu ứng. Xác nhận UI có thể phục hồi trên manager hiện tại hoặc manager thay thế, chỉ một nút hồi sinh khả dụng, không phát lại sự kiện bắt hoặc phạt và chỉ mở điều khiển sau khi server xác nhận vị trí. Ghi log chứng minh chính manager cũ vẫn đang bật khi UI con mất. Kiểm bảo vệ singleton với một manager mới đến khi UI cũ vẫn lành.
- Kiểm lỗi từ lần chấm thứ ba khi canvas và lớp cha còn nguyên: vô hiệu hóa riêng component Button hoặc GameObject nút Hồi sinh giữa hiệu ứng, và kiểm nút hoặc `CanvasGroup` bị mất khả năng tương tác sau khi hiệu ứng kết thúc. Rà sự khác nhau giữa trạng thái ẩn theo thiết kế và UI hỏng. Dùng tiêu chí sẵn sàng thống nhất để phục hồi giao diện, giữ đúng một trình tự đang chạy và không lặp hiệu ứng trên cùng UI lỗi. Ghi số lần hiệu ứng được khởi chạy, số lần phạt và trạng thái sau khi bấm Hồi sinh ở mỗi ca.
- Kiểm lỗi mới nhất với `GraphicRaycaster` bị tắt hoặc bị hủy trong khi hai nút vẫn hiện. Khi phục hồi, xác nhận EventSystem tìm đến đúng nút và đường sự kiện bấm hoạt động; không dùng gọi `Button.onClick` trực tiếp làm bằng chứng. Đối chiếu cả trạng thái nhận con trỏ thực tế và điều kiện sẵn sàng của canvas, raycaster, lớp chặn click và nút. Giữ đường hồi sinh qua xác nhận máy chủ.
- Rời phòng một lần với tải lần đầu thành công, một lần buộc cả hai tải lỗi rồi bấm **Thử lại**. Kiểm không còn Playing, lý do rời phòng vẫn hiện và không phát sinh nạp save mới. Đổi ngôn ngữ để kiểm cả hai chuỗi Việt/Anh qua TextTable. Ghi `Q1S MENU PATHS PASS` và chụp `Temp/Blackwood/q1s/q1s_menu_retry.png` thấy thông báo và nút.
- Chạy EditMode nhóm Blackwood.Tests qua `run_tests`, ghi tổng Passed/Failed, đọc Console sau khi dừng cả hai Play Mode. Ghi log hoặc đường dẫn tới bằng chứng và checksum trước/sau của slot 2 cùng PlayerPrefs. Chạy `orch_gate.py check Q1S`.
