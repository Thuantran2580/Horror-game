# Đối chiếu phạm vi Q1 trước khi chốt và chạy F

Đối chiếu ngày 05/12/2026 từ `Temp/Blackwood/q1-status-before.txt`, snapshot Q1R lập trước lượt sửa, báo cáo Q1 và bản ghi thao tác của người làm. Snapshot Q1 gốc còn thiếu. Danh sách trước Q1 có trạng thái Git theo đường dẫn, nên có thể phân loại nhưng không kiểm được nội dung từng tệp đã sửa từ trước.

- Có 26 tệp thuộc phạm vi Q1 xuất hiện sau danh sách trạng thái ban đầu và còn hiện diện tại đầu Q1R. Nguồn này dùng để xác định tập ứng viên cho bản chấm, sau đó cần đối chiếu từng diff với báo cáo.
- Có 264 tệp trong phạm vi Q1 đã bẩn từ trước và còn hiện diện ở đầu Q1R. Giữ nguyên các tệp này trên cây làm việc. Chỉ tính hunk có bằng chứng thao tác của vòng, tuyệt đối không lấy cả tệp theo phạm vi rộng.
- `Assets/BlackwoodManor/Scripts/Core/SaveData.cs` chứa cả hai loại thay đổi. Bản ghi lần sửa đầu ngày 04/12 lúc 21:33 xác nhận `m0StateJson` đã tồn tại trước Q1. Q1 thêm `hasStoryClock`, `storyClockSeconds` và kiểm dữ liệu truyện. Lượt 23:21 thêm tham số cấu hình khi kiểm dữ liệu truyện. Giữ hunk `m0StateJson` có sẵn trong cây làm việc và xét phụ thuộc của bản vá trước khi tạo commit độc lập.
- Bản chấm Q1R xác nhận còn lỗi vòng đời UI chết và hai chuỗi menu viết trực tiếp. Q1S có snapshot riêng để kiểm đúng bản sửa, bao gồm cập nhật bảng chữ. Sau khi chấm Q1S, cần đánh giá chung bằng chứng của cả Q1, Q1R và Q1S trước khi chốt.

## Chuẩn bị chạy F

- Máy đã có Unity 6000.3.21f1, module Windows, Android cùng SDK/NDK/OpenJDK, và biến thể Linux dedicated server.
- Tại lúc kiểm tra, ổ C còn 36,07 GiB, ổ D còn 8,85 GiB, Docker Linux engine đang tắt và RAM trống 2,56 GiB. Khởi động Docker sau khi lượt dùng Unity hiện tại nhả tài nguyên. Đo lại dung lượng trước khi build, ưu tiên ổ C cho dữ liệu tạm nếu cần.
