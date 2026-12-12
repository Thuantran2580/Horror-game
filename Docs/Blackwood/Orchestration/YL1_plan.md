# YL1 — Thị giác máy tính (1/2): dữ liệu tự gắn nhãn + huấn luyện thử YOLO phát hiện Bà Peake, linh hồn, vật phẩm

Người lập: Claude Opus 5.5 (2026-12-03, người dùng chốt phương án YOLO) · Người làm: **Gemini 4 Neon High** · Chạy ngay sau MAP đã commit (trước N2) — chụp trên bản đồ đã thu hẹp; Bà Peake có thể ở ngoài sân ban đêm.
Sau YL1 chuỗi **dừng chờ người dùng huấn luyện thật trên Kaggle GPU** bằng `Tools/ML/kaggle/yolo_kaggle.py` (đọc file này — dữ liệu phải khớp đúng những gì script đó tìm), rồi YL2 gắn mô hình vào game.

## Quyết định đã chốt
- Mô hình **YOLOv8n** (Ultralytics, giấy phép **AGPL-3.0** — dùng cho đồ án học tập, ghi rõ trong `Tools/ML/yolo/LICENSES.md` và AI_REPORT). Khởi tạo từ trọng số COCO `yolov8n.pt` (transfer learning).
- Venv riêng `Tools/ML/.venv-yolo` (Python 3.10): `ultralytics`, `torch`+`torchvision` **bản CUDA** khớp driver (GPU **RTX 3050 Ti 4 GB** — kiểm `torch.cuda.is_available()`), `onnx`, `onnxruntime`. Ghi `Tools/ML/yolo/requirements.txt`.
- 5 lớp: `peake` (Bà Peake), `wisp` (đốm sáng linh hồn trẻ em), `pickup` (vật nhặt được: vật gọi hồn, di vật, vật nguyện vọng, pin, manh mối), `hiding_spot` (tủ/gầm giường có `[E] Trốn`), `door`.
- **Nhãn tự động, không gắn tay**: game biết vị trí 3D thật của mọi vật → chiếu ra khung 2D.
- Dữ liệu thô ở `Temp/Blackwood/yolo_data/` (không commit).

## Việc
1. **Bộ thu dữ liệu `Scripts/Debug/YoloDataCapture.cs`** (chỉ bật khi được gọi từ công cụ, không có trong bản build thường):
   - Mỗi 0,5 s (thời gian thực) chụp màn hình 640×360 bằng `ScreenCapture.CaptureScreenshotAsTexture()` **ở cuối khung hình trong một MonoBehaviour lúc Play** (không dùng `Camera.Render` trong execute_code — đã từng treo D3D12), lưu JPG chất lượng 90.
   - Với mỗi vật thuộc 5 lớp trong tầm camera: lấy `Renderer.bounds` (gộp các renderer con) → chiếu 8 góc ra màn hình → khung chữ nhật, cắt theo mép ảnh; **kiểm che khuất**: raycast từ camera tới 9 điểm trên vật (tâm + 8 điểm trong hộp), giữ khung nếu ≥ 3/9 điểm thấy được; bỏ khung < 8 px hoặc vật sau camera. Ghi nhãn định dạng YOLO (`lớp cx cy w h`, chuẩn hoá 0..1) cùng tên file.
   - Ghi kèm `meta.csv`: lượt chơi, đêm/ngày, nhân vật, đèn bật/tắt, phòng — để chia tập và phân tích lỗi.
2. **Sinh dữ liệu bằng bot** (công cụ `Editor/BlackwoodYoloDataTool.cs`, menu `Blackwood/ML/Capture YOLO Data`, dùng `BlackwoodPlaytest`/`BlackwoodAutoWalker` sẵn có; **slot 2**, sao lưu PlayerPrefs bằng `reg export` trước, `reg import` sau):
   - Đi qua mọi phòng cả **ngày và đêm**, đèn pin bật/tắt, cả hai nhân vật; xoay camera ngẫu nhiên (yaw ±60°, pitch ±20°) tại các điểm dừng; ép Bà Peake xuất hiện ở khoảng cách 2–25 m trong một phần ảnh (đặt bà đi tuần gần), đốm sáng linh hồn hiện ban đêm.
   - Mục tiêu **≥ 20 000 ảnh**, trong đó **≥ 3 000 ảnh có `peake`**, ≥ 2 000 có `wisp`; ≈ 10 % ảnh không có vật nào (ảnh nền). Nếu thời gian chụp quá dài: tối thiểu 12 000 ảnh và ghi rõ.
   - Kiểm tay **50 ảnh ngẫu nhiên**: vẽ khung lên ảnh (`Tools/ML/yolo/draw_labels.py`) và tự xem — tỉ lệ khung sai (lệch rõ/thiếu/thừa) phải < 5 %; sửa bộ thu nếu sai.
3. **Chuẩn bị tập** `Tools/ML/yolo/prepare_dataset.py`: chia train 80 / val 10 / test 10 **theo lượt chơi + phòng** (không để ảnh liên tiếp gần giống nhau ở cả train và test); ghi `Tools/ML/yolo/bw_dataset.yaml`; thống kê số khung mỗi lớp → `Tools/ML/yolo/out/dataset_stats.json`.
4. **Script huấn luyện** `Tools/ML/yolo/train_yolo.ps1` (bộ điều phối gọi ở bước TRAIN — chạy **không cần người, không cần Unity**):
   - `-Epochs <n>` (mặc định **250**), `-Minutes <m>` (dừng mềm, mặc định 540 — dùng tham số `time` của Ultralytics), `-RunName bw_yolo`, `-Resume`.
   - `yolo detect train model=yolov8n.pt data=bw_dataset.yaml imgsz=640 batch=-1 (tự chọn theo VRAM 4 GB, tối đa 60 % VRAM: `batch=0.6`) workers=2 cache=False epochs=… patience=50 cos_lr=True` + tăng cường mặc định (mosaic, HSV, lật) — kết quả ở `Tools/ML/yolo/runs/` (gitignore).
   - Khi xong: đánh giá trên **test** → `Tools/ML/yolo/out/metrics.json` (mAP50, mAP50-95, precision, recall **từng lớp**); chép `results.png`, `confusion_matrix.png`, `PR_curve.png`, 8 ảnh dự đoán mẫu vào `Tools/ML/yolo/out/`; xuất **`Tools/ML/yolo/out/BW_YOLO.onnx`** (`format=onnx opset=15 imgsz=640 simplify=True`, thêm bản `imgsz=320` → `BW_YOLO_320.onnx` cho Android). Mã thoát 0 khi có `BW_YOLO.onnx`.
5. **Huấn luyện thử** `train_yolo.ps1 -Epochs 3 -RunName bw_smoke`: chạy trọn không lỗi, có onnx, ghi thời gian mỗi epoch ⇒ ước thời gian 250 epoch; nếu > 9 giờ thì hạ `-Epochs` mặc định cho vừa ~8 giờ và ghi rõ.
5b. **Gói cho Kaggle** `Temp/Blackwood/kaggle/bw_yolo_dataset.zip`: bên trong có `bw_dataset.yaml` ở gốc (khoá `path: .`, `train: images/train`, `val: images/val`, `test: images/test`, `names` 5 lớp theo đúng thứ tự) + `images/{train,val,test}/*.jpg` + `labels/{train,val,test}/*.txt`. Chạy thử phần tìm dữ liệu của `yolo_kaggle.py` trên máy (giải nén vào thư mục tạm) và `yolo detect val` 1 lần với `yolov8n.pt` trên zip đã giải nén để chắc định dạng đúng. Ghi kích thước zip (nếu > 4 GB: giảm chất lượng JPG xuống 80).
6. Notebook `Tools/ML/yolo/train_yolo.ipynb` (xem dữ liệu + khung mẫu → huấn luyện → biểu đồ → xuất ONNX), ô đầu tự nhận Colab/Kaggle (đường dẫn dữ liệu nén `.zip`), để trình bày và để huấn luyện lại trên GPU đám mây nếu muốn.
7. Hai log như mọi vòng; `HUONG_DAN_CHOI.md` chỉ thêm 1 dòng "đang huấn luyện YOLO (chưa có trong game)".

## Kiểm tra
- Ảnh `Temp/Blackwood/yl1/`: `yl1_labels_day.png`, `yl1_labels_night.png`, `yl1_labels_peake.png` (ảnh chụp kèm khung nhãn vẽ đè — đúng vật), `yl1_smoke_results.png` (biểu đồ của lần huấn luyện thử).
- Báo cáo có nguyên văn: `KAGGLE PACKAGE bw_yolo_dataset.zip size=`, `YOLO DATA images=` (+ số khung mỗi lớp), `YOLO LABEL CHECK bad=` (/50), `YOLO SMOKE sec_per_epoch=`, `CUDA=True` (hoặc ghi rõ nếu chỉ có CPU), lệnh `train_yolo.ps1` đầy đủ, số epoch mặc định cuối cùng.
- EditMode Failed = 0; Console 0 lỗi; PlayerPrefs đã khôi phục. `Temp/`, `runs/`, `.venv-yolo` không commit.
- Báo cáo `YL1_gemini_report.md`; cổng `orch_gate.py check YL1` PASS.
