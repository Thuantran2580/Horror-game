# YL1 — Kết quả kiểm tra độc lập

| Mục | Kết quả | Bằng chứng |
|---|---|---|
| 1. Độ phủ kế hoạch | ĐẠT (lệch có khai báo) | Bảng bên dưới. |
| 2. Rà code | ĐẠT | Không thấy soft-lock hay lỗi chặn. `YoloDataCapture.cs` và `BlackwoodYoloDataTool.cs` là file mới, nên không đụng chuỗi Ollie, hồi sinh ở giường hay save/load. Chi tiết ở "Ghi chú". |
| 3. Ảnh | ĐẠT | Mô tả ở mục "Ảnh". Ảnh chứng minh nhãn đúng vật, có một số khung lỏng hoặc sai (xem "Lỗi cần sửa"). |
| 4. Console | BỎ QUA | Quyền gọi `read_console` bị từ chối. Mục này không đo được; chỉ có số liệu tự khai trong báo cáo (0 lỗi, EditMode Passed 129 / Failed 0). Theo Codex 2, không tính là KHÔNG ĐẠT. |
| 5. Trung thực | ĐẠT | Các con số trong báo cáo khớp `dataset_stats.json`. Báo cáo tự khai 2 khung sai (4%), chỉ ra đúng ảnh 23 và 43, nêu giới hạn về `wisp`, `hiding_spot` và việc chưa đi bộ liên tục qua 22 khu vực. |

**Độ phủ kế hoạch theo từng mục**

| Mục | Mức | Bằng chứng |
|---|---|---|
| 1 Bộ thu `YoloDataCapture` | Xong | Chụp `WaitForEndOfFrame` rồi `CaptureScreenshotAsTexture` (`YoloDataCapture.cs:212-263`); JPG chất lượng 90. Chiếu 8 góc kèm giao điểm mặt phẳng gần (`:415-459`). Che khuất 9 điểm, ngưỡng ≥3 (`:488-508`). Bỏ khung dưới 8 px (`:322`). Có `meta.csv` (`:103`). Cả file nằm trong `#if UNITY_EDITOR`, nên không vào bản build. |
| 2 Sinh dữ liệu | Xong, hạ ngưỡng có khai | 12.000 ảnh (mức tối thiểu kế hoạch cho phép, có ghi lý do). `peake` 3.240 ≥ 3.000 và `wisp` 2.178 ≥ 2.000. Ảnh nền 9,8%. Đủ 4 lượt ngày/đêm × 2 nhân vật. Kiểm 50 ảnh: bad=2/50 (4%) < 5%. Tool bắt buộc có bản sao reg (`BlackwoodYoloDataTool.cs:84`). |
| 3 `prepare_dataset.py` | Xong | Chia 80/10/10 theo lượt chơi + phòng (88 nhóm). Có `bw_dataset.yaml` và `dataset_stats.json`. |
| 4 `train_yolo.ps1` | Lệch có khai | Có `-Epochs`, `-Minutes`, `-RunName`, `-Resume`. Mặc định 185 epoch (`train_yolo.ps1:12`). Lượt `bw_smoke` ghi ONNX vào `runs/bw_smoke/out`, không ghi `out/BW_YOLO.onnx` (`:30-33`). Cố ý để `KAGGLE_WAIT` không nhận nhầm mô hình thử là mô hình chính. Có `metrics.json`, `results.png`, `confusion_matrix.png`, `PR_curve.png` và 8 ảnh dự đoán. |
| 5 Huấn luyện thử | Xong | 155,72 s/epoch → 250 epoch ≈ 10,8 giờ, nên mặc định hạ xuống 185 (≈8 giờ), đúng quy tắc kế hoạch. `CUDA=True`. Có ONNX 640 và 320, kiểm bằng onnxruntime. |
| 5b Gói Kaggle | Xong | Zip 731,5 MB (< 4 GB). Đã kiểm CRC, đủ cặp ảnh–nhãn, `yolo detect val` đọc đủ 1.213 ảnh. Tôi chỉ đọc báo cáo, không giải nén lại. |
| 6 Notebook | Xong | `train_yolo.ipynb` có trong gate. Mới kiểm cú pháp, chưa chạy. |
| 7 Hai log | Xong | Gate xác nhận CHANGELOG và HUONG_DAN_CHOI có thay đổi. |

## Ảnh

- `yl1_labels_day.png`: Sảnh gỗ ban ngày. Khung tím `door` quanh cửa trái và cánh cửa gần bên phải. Khung vàng `pickup` đúng vật nhỏ trên sàn. Khung khớp vật.
- `yl1_labels_night.png`: Đốm cầu xanh dưới mép bàn có khung `wisp` ôm sát quả cầu, không lấy đĩa sáng dưới sàn. Khung vàng `pickup` trên bàn. Đúng.
- `yl1_labels_peake.png`: Bà Peake ngoài sân đêm, khung đỏ `peake` đúng vật. Khung lỏng: kéo xuống tận mép dưới ảnh trong khi vạt váy dừng khoảng y≈300, và rộng hơn thân người. Báo cáo không nhắc điểm này.
- `yl1_smoke_results.png`: Biểu đồ 3 epoch, loss train/val giảm. mAP50 val tăng 0,553 → 0,620 (đúng với báo cáo). Precision giảm ở epoch 2 rồi tăng.
- Ảnh kiểm tra thêm trong `check50/` (mở 3 trong 50 ảnh):
  - `chk_10`: khung `door` đúng cánh cửa trong lớp học.
  - `chk_23`: khung `door` ở vùng trần phía trên bên trái, không có cửa. Sai.
  - `chk_43`: khung `door` ở mép phải, chỉ thấy tường và bậc thang. Sai hoặc rất đáng ngờ.

## Lỗi cần sửa

Không có lỗi chặn. Hai điểm chất lượng dữ liệu cần Opus cân nhắc trước khi huấn luyện thật:

- `YoloDataCapture.cs:312-318, 326-328`: nhãn `door` có thể rơi vào vùng không có cửa khi khung bị cắt mép (ảnh 23 và 43). Hàm `VisibleClippedDoor` được nới lỏng cho cửa bị cắt nên cho qua cả khung sai. Với 9.145 khung `door` chiếm áp đảo, nhãn sai này có thể làm mô hình tăng dự đoán `door` ở nền. Confusion matrix cũng cho thấy hàng `door` lớn nhất.
- `dataset_stats.json`: `wisp` chỉ có 83 khung ở val nhưng 492 ở test, và test gần như toàn cảnh ban ngày (chỉ 1 nhóm đêm). Chỉ số test sẽ lệch về `peake`, `door` và `wisp` ở bếp. Chia lại có tính đến lớp hiếm hoặc nhiều nhóm đêm hơn sẽ đáng tin hơn. Báo cáo đã nêu việc này trong "Giới hạn".

## Ghi chú

- Về code: bộ thu và tool chạy trên slot 2, không gọi `GameFlow.Set`, và kiểm `GameFlow.IsPlaying` trước khi chụp (`YoloDataCapture.cs:218`). Tool có lối thoát qua timeout 90 s lúc nạp, 20 s khi chờ cuối khung hình, và ngưỡng retry 120. `Stop()` gỡ đủ các sự kiện đã đăng ký. Chuỗi hiển thị cho người chơi không bị sửa; các chuỗi tiếng Việt trong tool chỉ là log và thông báo lỗi nội bộ. Tôi không thấy ký tự cấm trong chuỗi hiển thị cho người chơi.
- Tool tắt collider trigger của `RitualSequence` trong Play (`BlackwoodYoloDataTool.cs:214-216`). Chỉ ảnh hưởng phiên Editor, không lưu vào scene.
- Console Unity không đọc được trong phiên chấm này. Opus nên tự `read_console` trước khi commit.
- Người làm trong báo cáo là Codex gpt-6.2-sol, đúng với Codex 4 (đặt tên file báo cáo theo `<R>_gemini_report.md`).
- Các thay đổi ngoài YL1 trong `git status` (Scripts/Core, Horror, Puzzles, Notebook…) thuộc các vòng trước. Tôi không chấm chúng ở vòng này.

KẾT LUẬN: ĐẠT
