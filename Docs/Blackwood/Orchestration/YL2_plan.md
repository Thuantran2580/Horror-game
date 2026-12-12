# YL2 — Thị giác máy tính (2/2): gắn YOLO đã huấn luyện vào game ("Ống kính AI") + đánh giá

Người lập: Claude Opus 5.5 (2026-12-03) · Người làm: **Gemini 4 Neon High** · Chạy sau RL2 đã commit.
Đầu vào: `YL1_plan.md`, `YL1_gemini_report.md`, `Temp/Blackwood/orch_baseline/TRAIN_yolo.txt`, `Tools/ML/yolo/out/` (`BW_YOLO.onnx`, `BW_YOLO_320.onnx`, `metrics.json`, biểu đồ).

## Việc
0. **Kiểm kết quả huấn luyện Kaggle** (người dùng đã giải nén `bw_yolo_results.zip` vào `Tools/ML/yolo/out/`): nếu thiếu `BW_YOLO.onnx` hoặc lỗi: sửa, chạy `train_yolo.ps1 -Resume -Minutes 240` (tối đa 4 giờ — ghi rõ). mAP thấp vẫn làm tiếp và ghi trung thực.
1. Chép `BW_YOLO.onnx` + `BW_YOLO_320.onnx` vào `Assets/BlackwoodManor/ML/`. Kiểm bằng `onnxruntime` trên 20 ảnh test rằng đầu ra khớp Ultralytics (cùng khung sau NMS, IoU > 0,95) → dòng `YOLO ONNX MATCH OK`.
2. **Bộ chạy YOLO trong Unity** `Scripts/AI/Vision/` (namespace `Blackwood.AI`):
   - `YoloPostprocess` (logic thuần, có test): giải mã đầu ra YOLOv8 `[1, 4+5, N]` → khung + lớp + độ tin cậy, ngưỡng tin cậy và **NMS** theo IoU (tham số trong `Data/Configs/BW_VisionConfig.asset` — `VisionConfig` ScriptableObject).
   - `YoloDetector` (MonoBehaviour): lấy ảnh màn hình đã render của camera người chơi (RenderTexture thu nhỏ có sẵn sau khung hình — **không** gọi `Camera.Render` thêm), letterbox về 640 (PC) / 320 (Android, dùng `BW_YOLO_320`), chạy bằng `Unity.InferenceEngine` (GPUCompute trên PC, CPU trên Android) **không đồng bộ**, tối đa 4 lần/giây; tự tắt khi `!GameFlow.IsPlaying`.
3. **Tính năng "Ống kính AI"** (cách người chơi thấy mô hình):
   - Nếu bản B có dụng cụ máy quay/kính nhìn đêm mà nhân vật dùng được: khi cầm dụng cụ đó, bật Ống kính AI. Nếu không: phím **V** bật/tắt (thêm vào bảng phím trong Cài đặt nếu có), dùng **pin máy quay** (`BatteryPool.CellFor`) và hao theo `ToolsConfig` (thêm tham số).
   - Khi bật: vẽ khung + nhãn tiếng Việt (`Bà Peake 87%`, `Linh hồn`, `Vật phẩm`, `Chỗ trốn`, `Cửa`) lên lớp UI (`Image` viền, chữ Be Vietnam Pro — text trong `BW_TextTable`); khung `peake` màu đỏ nhấp nháy, `wisp` xanh. **Cảnh báo sớm**: nếu thấy `peake` ở khung nhỏ (xa) mà người chơi chưa bị phát hiện → biểu tượng mắt đỏ ở mép màn hình phía có bà.
   - Bảng **F3** thêm phần **YOLO**: số khung, ms/lần, FPS game khi bật/tắt.
   - **Không** đổi đèn pin (Slot 1) hay IK.
4. **Đánh giá**: chép `metrics.json` (mAP50, mAP50-95, precision/recall từng lớp trên test) vào báo cáo; đo trong game (PC, Development): ms/lần suy luận trung bình 100 lần, FPS khi bật/tắt Ống kính AI. Nếu có bản Android từ M1: build lại, đo ms với `BW_YOLO_320` (hoặc ghi rõ chưa đo được).
5. **Chơi thử** (slot 2, `reg export`/`reg import`): đêm 1, bật Ống kính AI, đứng nhìn về phía Bà Peake đang tuần ở 5–20 m → khung `peake` hiện đúng → dòng `YOLO INGAME peake_detected=<số khung trong 10 s> conf=<trung bình>`; nhìn đốm sáng Ollie → `wisp`. Ban ngày nhìn một vật phẩm → `pickup`.
6. **Tài liệu**: mục **"Thị giác máy tính: YOLO phát hiện vật thể"** trong `AI_REPORT.md`: bài toán, dữ liệu tự gắn nhãn (chiếu hộp 3D, kiểm che khuất, số ảnh/khung mỗi lớp, kiểm tay 50 ảnh), YOLOv8n + transfer learning COCO, siêu tham số, thời gian huấn luyện thật + GPU, kết quả (bảng mAP từng lớp, `results.png`, ma trận nhầm lẫn, PR curve, ảnh dự đoán), triển khai ONNX → Inference Engine (letterbox, NMS, ms/lần), giới hạn (dữ liệu chỉ từ game, giấy phép AGPL-3.0), cách huấn luyện lại.
7. Hai log; `HUONG_DAN_CHOI.md`: thêm "Ống kính AI" (cách bật, hao pin, ý nghĩa khung màu, mắt đỏ cảnh báo).

## Kiểm tra
- Ảnh `Temp/Blackwood/yl2/`: `yl2_lens_peake.png` (khung đỏ quanh Bà Peake), `yl2_lens_wisp.png`, `yl2_lens_pickup.png`, `yl2_f3_yolo.png`, `yl2_results.png` (chép từ out).
- Báo cáo có nguyên văn: `mAP50=`, `mAP50-95=`, `YOLO ONNX MATCH OK`, `YOLO INGAME peake_detected=`, `YOLO INFER ms=`, `train_hours=`.
- EditMode test `YoloPostprocess` (giải mã, NMS, letterbox ngược). Failed = 0; Console 0 lỗi; PlayerPrefs đã khôi phục.
- Báo cáo `YL2_gemini_report.md`; cổng `orch_gate.py check YL2` PASS.
