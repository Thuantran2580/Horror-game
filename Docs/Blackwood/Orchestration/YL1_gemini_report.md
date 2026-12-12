# YL1 — Dữ liệu và huấn luyện thử YOLOv8n

Ngày 2026-12-03 · Người làm: Codex gpt-6.2-sol (high)

## Việc đã làm theo từng mục của kế hoạch

1. **Bộ thu dữ liệu.** `Assets/BlackwoodManor/Scripts/Debug/YoloDataCapture.cs` hoạt động trong Unity Editor khi được công cụ gọi. Bộ thu chụp ở cuối khung hình từ Game View 1920 × 1080, giảm xuống 640 × 360, ghi JPEG chất lượng 90, nhãn YOLO chuẩn hóa và `meta.csv` gồm lượt, ngày/đêm, nhân vật, đèn pin và phòng. Hộp được chiếu từ tám góc, cắt theo mặt phẳng gần và mép ảnh, bỏ khung dưới 8 px. Phép thử che khuất giữ đối tượng khi thấy ít nhất 3/9 điểm. Khung Bà Peake tính theo tư thế lưới hiện tại. Nhãn đốm sáng bám quả cầu phát sáng, tách khỏi đĩa sáng dưới sàn.
2. **Sinh dữ liệu.** Menu `Blackwood/ML/Capture YOLO Data` trong `Assets/BlackwoodManor/Editor/BlackwoodYoloDataTool.cs` đưa người chơi vào slot 2 qua luồng nạp của game. Bốn lượt Evelyn/Alex ban ngày và đêm 2 có 3.000 ảnh mỗi lượt, mỗi lượt phủ đủ 22 mốc trong metadata. Bot thử các đoạn đi ngắn bằng `BlackwoodAutoWalker` và đặt điểm nhìn trong các khu vực của bản đồ. Đèn pin bật ở 6.001 ảnh và tắt ở 5.999 ảnh. Các lượt đêm có Ollie và Toby. Chọn ngưỡng dự phòng 12.000 ảnh vì 20.000 ảnh ở nhịp 0,5 giây đã cần gần 2 giờ 47 phút trước chi phí render. Khoảng cách trung vị giữa hai tệp ảnh liên tiếp trong từng lượt là 0,560–0,583 giây.
   
   `YOLO DATA images=12000` với 1.178 ảnh nền (9,82%). Thống kê tính từ tệp nhãn đã ghi.
   
   | Lớp | Ảnh có lớp | Số khung |
   |---|---:|---:|
   | `peake` | 3.240 | 3.240 |
   | `wisp` | 2.178 | 2.178 |
   | `pickup` | 2.566 | 3.165 |
   | `hiding_spot` | 879 | 955 |
   | `door` | 6.478 | 9.145 |
   
   `YOLO LABEL CHECK bad=2/50 (4%)` ảnh có khung sai rõ. Đã mở 50 ảnh chọn ngẫu nhiên bằng `draw_labels.py --count 50 --seed 42`, lưu ở `Temp/Blackwood/yl1/check50/`. Ảnh 23 có khung `door` ở vùng trần bên trái. Ảnh 43 có khung `door` chồng lên vùng chân tường và nền ở mép phải, nơi không thấy cánh cửa. Một số khung trong sương dày chỉ thấy biên mờ.
3. **Chia tập.** `prepare_dataset.py` kiểm tra tệp nhãn theo từng cặp ảnh, chia nguyên 88 nhóm theo cặp lượt chơi và phòng. Kết quả gồm 9.584 ảnh train, 1.213 ảnh validation và 1.203 ảnh test. Cấu hình và thống kê nằm ở `Tools/ML/yolo/bw_dataset.yaml` và `Tools/ML/yolo/out/dataset_stats.json`.
4. **Script huấn luyện.** `train_yolo.ps1` gọi `run_train.py` qua venv Python 3.10 `Tools/ML/.venv-yolo`. Trọng số gốc `yolov8n.pt` huấn luyện trước trên COCO. YOLOv8n dùng giấy phép AGPL-3.0 được ghi trong `Tools/ML/yolo/LICENSES.md` và `Docs/Blackwood/AI_REPORT.md`. Cỡ ảnh huấn luyện 640, `batch=0.6` trên CUDA, 2 workers, không cache ảnh, patience 50 và cosine learning rate. `-Minutes` dùng dừng mềm của Ultralytics, mặc định 540. Checkpoint có trạng thái optimizer được giữ để `-Resume`. Lượt thử nối tiếp trên tập chạy sơ bộ đã nạp checkpoint epoch 3 và chạy đến epoch 4.
5. **Huấn luyện thử trên bộ đầy đủ.** Lệnh chạy bên dưới thoát mã 0. `CUDA=True` trên RTX 3050 Ti Laptop GPU 4 GB, PyTorch 2.6.0+cu124 và Ultralytics 8.4.226. AutoBatch chọn 14 ảnh. Lượt thử ban đầu trên tập sơ bộ gặp lỗi cuDNN stream. Lượt chính dùng API tương thích cuDNN v7 theo mặc định của script trên máy này và chạy đủ ba epoch.
   
   ```powershell
   powershell -ExecutionPolicy Bypass -File Tools/ML/yolo/train_yolo.ps1 -Epochs 3 -RunName bw_smoke
   ```
   
   `YOLO SMOKE sec_per_epoch=155.72` với ba epoch lần lượt 190,640 s, 139,128 s và 137,394 s. Ước tính 250 epoch cần khoảng 10,8 giờ, nên mặc định cục bộ là **185 epoch**, khoảng 8,0 giờ theo số đo này. Trên test, mAP50 là 0,582, mAP50–95 là 0,379, precision 0,664 và recall 0,537. Các chỉ số từng lớp, `results.png`, `confusion_matrix.png`, `PR_curve.png` và 8 ảnh dự đoán ở `Tools/ML/yolo/out/`. Hai ONNX thử nghiệm opset 15 ở `Tools/ML/yolo/runs/bw_smoke/out/`. ONNX Runtime trả tensor `(1, 9, 8400)` với bản 640 và `(1, 9, 2100)` với bản 320. Đường dẫn mô hình chính thức `Tools/ML/yolo/out/BW_YOLO.onnx` dành cho kết quả mà bước `KAGGLE_WAIT` theo dõi.
5b. **Gói Kaggle.** `KAGGLE PACKAGE bw_yolo_dataset.zip size=731501721 bytes` (731,5 MB) tại `Temp/Blackwood/kaggle/bw_yolo_dataset.zip`. YAML ở gốc dùng `path: .`, đúng ba thư mục ảnh, nhãn và thứ tự năm lớp. Đã chạy phần tìm tập của `yolo_kaggle.py` với hai thư mục Kaggle mô phỏng trên máy và xác minh CRC, đủ cặp ảnh–nhãn. `yolo detect val` dùng trọng số COCO trên validation của bản giải nén đọc đủ 1.213 ảnh và thoát mã 0. Đây là phép kiểm định dạng gói.
6. **Notebook.** `train_yolo.ipynb` nhận môi trường Kaggle/Colab, tìm và giải nén dữ liệu, vẽ nhãn mẫu, huấn luyện, đánh giá trên test và xuất hai cỡ ONNX. Đã kiểm cú pháp các ô mã.
7. **Hai log.** Đã cập nhật `Docs/Blackwood/CHANGELOG.md` và thêm dòng về YOLO đang huấn luyện vào `Docs/Blackwood/HUONG_DAN_CHOI.md`.

## Ảnh — mô tả từng ảnh

- `Temp/Blackwood/yl1/yl1_labels_day.png`. Sảnh gỗ có HUD Ngày 1/2 · Sáng. Khung tím quanh cửa phía trái và cánh cửa gần bên phải. Khung vàng bám vật nhỏ trên sàn cạnh cột.
- `Temp/Blackwood/yl1/yl1_labels_night.png`. Đốm tròn xanh lam dưới mép bàn có khung lam, kèm dòng `[E] Đến gần đốm sáng xanh lam`. Có khung vàng trên một vật nhỏ trên mặt bàn.
- `Temp/Blackwood/yl1/yl1_labels_peake.png`. Dáng Bà Peake nhìn nghiêng ngoài sân được rọi đèn pin và có khung đỏ. Cột và hàng rào hiện mờ phía sau. HUD ghi Ngày 2/2 · Chập tối.
- `Temp/Blackwood/yl1/yl1_smoke_results.png`. Biểu đồ 3 epoch. Ba đường loss train đi xuống. mAP50 validation tăng từ khoảng 0,553 lên 0,620. Precision validation giảm ở epoch 2 rồi tăng ở epoch 3.
- `Tools/ML/yolo/out/confusion_matrix.png` có cột nền lớn, đậm nhất ở hàng dự đoán `door`. `PR_curve.png` có đường `wisp` và `peake` cao, còn đường `hiding_spot` gần trục dưới.

Các ảnh dưới đây ở `Tools/ML/yolo/out/pred/` hiển thị dự đoán với ngưỡng 0,25.

| Ảnh | Quan sát |
|---|---|
| `bw_2539ca1548c1_000022.jpg` | Góc ngước qua lan can lên trần có đèn pin, không có khung dự đoán. |
| `bw_2539ca1548c1_001376.jpg` | Cửa gỗ áp sát bên trái có khung `door 0.74`. |
| `bw_2539ca1548c1_002584.jpg` | Cửa gỗ chụp xiên với dòng `[E] Mở cửa`, khung `door 0.78` phủ phần lớn ảnh. |
| `bw_4803dbacc756_001430.jpg` | Cửa bên trái mang nhãn `door 0.83`. Dáng Bà Peake sát tường bên phải mang nhãn `peake 0.75`. |
| `bw_8e8556f6c9ea_000238.jpg` | Cửa sau cột có nhãn `door 0.68`. Đốm xanh nhỏ cạnh bàn không có khung dự đoán. |
| `bw_8e8556f6c9ea_000891.jpg` | Đốm xanh kế hai chậu nhỏ có nhãn `wisp 0.70`. |
| `bw_8e8556f6c9ea_001592.jpg` | Đốm xanh gần tay cầm đèn pin có nhãn `wisp 0.82`. Dòng nhắc tương tác cắt ngang mép dưới khung. |
| `bw_8e8556f6c9ea_002331.jpg` | Đốm xanh trước tường giấy hoa có nhãn `wisp 0.76`. |

## Kiểm thử — EditMode, Console và playtest

- `run_tests` EditMode với `group_names: ["Blackwood.Tests"]` trả **Passed 129**, **Failed 0**, Skipped 0.
- `read_console` trả 0 lỗi lúc kết thúc bộ thu chính, sau khi dừng Play và sau EditMode. Lượt thu sơ bộ gặp lỗi dừng NavMesh khi Bà Peake chưa đứng trên lưới và kích hoạt cảnh cắt tại Sảnh Tế. Bộ thu chính đặt agent lên lưới lúc nạp và tắt collider kích hoạt cảnh cắt trong Play Mode. Cầu nối MCP phải kết nối lại trong lúc thoát Play.
- Đã dùng `reg export` và `reg import`. SHA-256 của bản xuất PlayerPrefs sau khôi phục trùng bản sao, và save slot 2 trùng bản sao lúc tiếp quản. Ba font SDF đã có thay đổi từ đầu là BeVietnamPro-SemiBold, NotoSerif-Bold và NotoSerif-Regular. Sau kiểm thử không có thêm font SDF bị Git báo sửa.
- Các dòng kết thúc lượt từ Unity:

```text
[YOLO] PLAYTEST 1_Evelyn_day images=3000 peake_new=720 wisp=0 bg=295 walk_ok=16 rejected=1142 unavailable_positions=1697.
[YOLO] PLAYTEST 2_Evelyn_night2 images=3000 peake_new=900 wisp=1090 bg=294 walk_ok=16 rejected=488 unavailable_positions=1245.
[YOLO] PLAYTEST 3_Alex_day images=3000 peake_new=720 wisp=0 bg=296 walk_ok=16 rejected=1085 unavailable_positions=1714.
[YOLO] PLAYTEST 4_Alex_night2 images=3000 peake_new=900 wisp=1088 bg=293 walk_ok=16 rejected=515 unavailable_positions=1235.
[YOLO] PLAYTEST HOÀN TẤT images=12000.
```

## Giới hạn / việc chưa làm

- Metadata phủ 22 khu vực/lượt. AutoWalker hoàn thành 16 đoạn đi bộ ngắn/lượt và công cụ đặt vị trí giữa các khu. Chưa kiểm chứng một tuyến đi bộ liên tục nối đủ 22 khu vực.
- `wisp` tập trung quanh bếp và hầm nên validation có 83 khung `wisp` và test có 492 khung. Lượt thử ba epoch còn yếu ở `hiding_spot` (recall 0, AP50 0,002) và `pickup` (recall 0,262).
- Lượt huấn luyện đầy đủ trên Kaggle và gắn bộ nhận diện vào game thuộc bước sau YL1.

## Kết quả cổng



~~~text
GATE YL1: PASS  (35/35 mục đạt, 18:40:58)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/YL1_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Debug/YoloDataCapture.cs
  [PASS] có thay đổi: Tools/ML/yolo/prepare_dataset.py
  [PASS] có thay đổi: Tools/ML/yolo/train_yolo.ps1
  [PASS] có thay đổi: Tools/ML/yolo/train_yolo.ipynb
  [PASS] có thay đổi: Tools/ML/yolo/requirements.txt
  [PASS] có thay đổi: Tools/ML/yolo/bw_dataset.yaml
  [PASS] có thay đổi: Tools/ML/yolo/out/dataset_stats.json
  [PASS] có thay đổi: Tools/ML/yolo/LICENSES.md
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/YL1_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] có file: Tools/ML/yolo/train_yolo.ps1
  [PASS] có file: Tools/ML/yolo/bw_dataset.yaml
  [PASS] có file: Temp/Blackwood/kaggle/bw_yolo_dataset.zip
  [PASS] ảnh Temp/Blackwood/yl1/*.png ≥ 4
  [PASS] ảnh chụp mới trong vòng: yl1_labels_day.png
  [PASS] ảnh chụp mới trong vòng: yl1_labels_night.png
  [PASS] ảnh chụp mới trong vòng: yl1_labels_peake.png
  [PASS] ảnh chụp mới trong vòng: yl1_smoke_results.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/YL1_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: KAGGLE PACKAGE bw_yolo_dataset.zip size=
  [PASS] báo cáo có mục/chữ: YOLO DATA images=
  [PASS] báo cáo có mục/chữ: YOLO LABEL CHECK bad=
  [PASS] báo cáo có mục/chữ: YOLO SMOKE sec_per_epoch=
  [PASS] báo cáo có mục/chữ: train_yolo.ps1
  [PASS] báo cáo có mục/chữ: AGPL
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
~~~
