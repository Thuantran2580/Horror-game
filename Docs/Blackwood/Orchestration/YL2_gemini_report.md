# YL2 — Ống kính AI trong Blackwood Manor

Người làm: Codex · Ngày 2026-12-04

## Việc đã làm theo từng mục của kế hoạch

0. Đọc bộ kết quả Kaggle trong `Tools/ML/yolo/out/`. `train_hours=7.03`, 322 epoch, Tesla T4, YOLOv8n từ trọng số COCO, cỡ 640, batch 32. Tệp theo dõi `TRAIN_yolo.txt` không có trong workspace. Thời lượng và GPU lấy từ `train_summary.json`. Hai ONNX, checkpoint và chỉ số mở được nên bỏ qua nhánh huấn luyện tiếp.
1. Chép `BW_YOLO.onnx` và `BW_YOLO_320.onnx` sang `Assets/BlackwoodManor/ML/`, xác nhận SHA-256 trùng nguồn. ONNX Runtime và checkpoint Ultralytics dùng chung 20 ảnh test (seed 42), letterbox, NMS theo lớp, ngưỡng tin cậy 0,25 và IoU 0,45. Model 640 khớp 26 khung, IoU thấp nhất 0,999995. Model 320 khớp 28 khung, IoU thấp nhất 0,999994. Log `Temp/Blackwood/yl2/onnx_match.txt` ghi `YOLO ONNX MATCH OK`.
2. `VisionConfig`, `YoloDetector` và `YoloPostprocess` ở `Scripts/AI/Vision/`. `CameraCaptureBridge` sao chép ảnh đã render của camera người chơi vào RenderTexture thu nhỏ. Readback ảnh và kết quả bất đồng bộ, tối đa bốn lần/giây và một lần đang chạy. Tensor RGB dùng letterbox 640 trên PC (GPUCompute) hoặc 320 trên Android (CPU). Gỡ đệm, cắt khung tại mép ảnh và NMS riêng từng lớp. Chỉ nối camera khi được chơi và máy quay còn pin.
3. `YoloOverlay` bật khi Alex cầm máy quay nhìn đêm (ô 3). Dùng chung pin và mức hao hiện có trong `ToolsConfig`, 0,42 đơn vị/s. Chế độ nhìn đêm đã tự tính hao nên Ống kính AI chỉ tính khi hiệu ứng đó tắt. `BW_TextTable` chứa nhãn Việt/Anh. Khung đỏ của Bà Peake nhấp nháy. Mắt đỏ xuất hiện khi khung thấp hơn 20% chiều cao ảnh, Bà Peake chưa thấy người chơi và không ở trạng thái đuổi hoặc bắt. F3 thêm số khung, ms/lần và FPS bật/tắt. `BlackwoodHorrorBuilder` gọi `BlackwoodVisionBuilder.Wire`. Đã gọi riêng đúng hàm này trên `BW_GameSystems` bằng MCP khi ở Edit Mode và lưu `BW_Main`.
4. Đánh giá Kaggle và hiệu năng trong mục Kiểm thử.
5. Chơi thử Alex trên save slot 2, dùng luồng nạp bản B. Ban ngày đặt điểm quan sát gần `Relic_Moc`. Đêm 1 dùng luồng ngủ của bản B, quan sát Ollie ở bếp và Bà Peake ở sân. Lượt Bà Peake cuối dùng vị trí trên NavMesh và chạy ở `Time.timeScale=0.26` để giữ khoảng cách trong lúc đo 10 giây thực. AI vẫn ở trạng thái Patrol tại các mẫu đã ghi.
6. `AI_REPORT.md` có dữ liệu, phương pháp gắn nhãn, chỉ số từng lớp, biểu đồ, triển khai, giới hạn và đường dẫn huấn luyện lại.
7. Đã cập nhật `CHANGELOG.md` và `HUONG_DAN_CHOI.md`.

## Ảnh — mô tả từng ảnh

Ảnh trong `Temp/Blackwood/yl2/`. Ảnh Game View đều 1920 × 1080, chụp từ khung hình đang hiển thị để lấy cả HUD và khung nhận diện.

- `yl2_lens_peake.png` — Chạng tối ngày 1, Bà Peake đứng giữa sân trước dinh thự trong khung đỏ **Bà Peake 88%**. Khung thấp điểm 37% ở mép trái phủ vùng giếng và nền, không thấy Bà Peake ở đó. F3 ghi Patrol.
- `yl2_early_eye.png` — Bóng Bà Peake nhỏ phía trước dinh thự nằm trong khung đỏ **79%**. Mắt đỏ viền mảnh hiện ở mép trái, cùng phía với bà.
- `yl2_lens_wisp.png` — Quả cầu xanh của Ollie sáng dưới mép bàn bếp, có khung xanh **Linh hồn 81%** và dòng nhắc “Đến gần đốm sáng xanh lam”. Phía trên phải có khung tím “Cửa 89%”.
- `yl2_lens_pickup.png` — Ban ngày, khung vàng **Vật phẩm 74%** bao búp bê đỏ trắng trên sàn cạnh tấm ván dựng và giường. Khung “Chỗ trốn 93%” bên trái và “Cửa 91%” ở mép phải.
- `yl2_f3_yolo.png` — Cùng góc nhìn búp bê. Bảng đen bên trái ghi **YOLO | 3 khung | 47.7 ms/lần | FPS bật 13.7 / tắt 12.5**. Đây là số tại thời điểm chụp F3.
- `yl2_results.png` — Biểu đồ Kaggle 2400 × 1200. Loss train giảm cả ba đường, loss validation giảm rồi ổn định. Hai đường mAP validation tăng nhanh giai đoạn đầu rồi chững quanh 0,88 và 0,73.
- `trial_pickup.png` — Thân máy quay che phần giữa khi cúi nhìn, không thấy vật phẩm hay khung.
- `input_diagnostic.png` — Bản đọc từ RenderTexture 640 × 360 của góc thử trên. Thấy thân máy quay và màn hình xanh, ảnh đúng chiều và không có HUD.
- `trial_scan.png` — Khung tím **Cửa 93%** quanh cửa mép trái. Vật đỏ nhỏ trên sàn ở chân khung, chưa có khung vật phẩm.
- `trial_hoa.png` — Hai cánh cửa và dòng “Nhặt lá thư cầu cứu”. Khung vàng **Vật phẩm 79%** nằm trên mép cửa/cột, không xác nhận được vật ở trong khung.
- `trial_peake_manual.png` — Màn đen “Bạn đã chết”, bảng F3 ghi Kill và 0 khung.
- `trial_peake_clear.png` — Bà Peake đi ngang sân. Nhãn đỏ **89%** lệch trái, dáng bà ở sát mép phải của khung.

## Kiểm thử — EditMode, Console và playtest

**Kaggle test** — `mAP50=0.879533`, `mAP50-95=0.735692`, precision 0,938960, recall 0,831684.

| Lớp | Precision | Recall | AP50 | AP50–95 |
|---|---:|---:|---:|---:|
| peake | 0,994945 | 0,981752 | 0,989672 | 0,832365 |
| wisp | 0,990651 | 0,985772 | 0,989088 | 0,911299 |
| pickup | 0,894022 | 0,581081 | 0,689361 | 0,462494 |
| hiding_spot | 0,859378 | 0,694620 | 0,777370 | 0,618170 |
| door | 0,955802 | 0,915195 | 0,952174 | 0,854134 |

```text
YOLO ONNX MATCH OK
YOLO INGAME pickup=Relic_Moc conf=0.7436547
YOLO INGAME wisp=ollie conf=0.810
YOLO INGAME peake_detected=1 conf=0.885 samples_within_5_20m=2 patrol_samples=2 distance=9.20-9.78m duration=10s
YOLO INFER ms=45.71 n=100 fps_on=59.09 fps_off=59.70 backend=GPUCompute platform=WindowsEditor resolution=1920x1080
YOLO INFER ms=48.38 n=100 fps_on=55.18 fps_off=58.58 backend=GPUCompute platform=WindowsPlayerDevelopment resolution=1920x1080 GPU=NVIDIA GeForce RTX 3050 Ti Laptop GPU
```

Độ trễ đo từ `Schedule` đến lúc đọc kết quả sẵn sàng, gồm thời gian chờ giữa các khung hình. Phép đo Editor ở cùng góc nhìn trong nhà, tốc độ game 1×, tắt riêng bộ dò để lấy FPS đối chiếu. Lượt ở sân chậm hơn nhiều và chỉ hoàn tất 2 mẫu ở khoảng cách yêu cầu trong 10 giây. Hai lần bố trí ban đầu không đủ mẫu, có lượt bị Bà Peake bắt.

- `run_tests` EditMode với `group_names: ["Blackwood.Tests"]` trả **Passed 141**, **Failed 0**, **Skipped 0**, gồm 5 ca `YoloPostprocessTests`. Job `8ce36ae244414ad4abc094dd94332585`. Kết quả có trong `Temp/Blackwood/yl2/editmode_results.xml`. Đã dừng Play, đọc Console sau khi dọn log build rồi đọc lại sau kiểm thử. Cả hai lần đọc trả **0 lỗi**.
- Windows Development dùng Direct3D 11 trên RTX 3050 Ti Laptop. 100 lần ở 1920 × 1080 có cùng góc nhìn và tắt riêng bộ dò trong 10 giây để đối chiếu FPS. Kết quả xem ở `bench_windows.txt`. Bản dựng sạch có 0 lỗi, 544 cảnh báo. Bản thử đầu hết ổ D, và lần dựng sau trả Succeeded nhưng gói `data.unity3d` ghi dở. Đã xác minh gói đầy đủ ở lần dựng sạch trước khi chạy Player. Player Development có cảnh báo khởi tạo NavMesh nhưng hoàn tất phép đo. Đã bỏ trình đo tạm khỏi mã bàn giao.
- Android build lần cuối có 0 lỗi, 14 cảnh báo và mất 266,13 giây sau khi tận dụng bộ đệm. `C:/Users/tranl/AppData/Local/Temp/Blackwood-YL2/Android/Blackwood.apk` dài 967.286.016 byte, ARM64, min SDK 25, target SDK 36. `apksigner` xác nhận chữ ký v2. SHA-256 `0C729286463635CE92EEA2D5C8E1B2DE85D4538DBA721CB56ABD2E1E66BC63C9`.
- Các lần Android trước vướng thiếu dung lượng ở bước IL2CPP, rồi Gradle khi gộp tài nguyên và chạy lint. Đã chuyển bộ đệm `Library/Bee/artifacts/Android` và `Library/Bee/Android` sang ổ C qua junction. Đã trả thư mục Kaggle tạm và APK M1 về chỗ cũ, APK M1 khớp SHA-256 trước khi di chuyển.
- Unity tự ghi `m_PrefilterDBufferMRT3` trong bốn asset URP khi build. Đã khôi phục đúng bốn file về giá trị trước vòng để giữ cấu hình render pipeline của dự án.

Playtest có một `NullReferenceException` trong `Unity.Netcode.NetworkObject.OnDestroy` khi chuyển scene. Các lần biên dịch lỗi của đoạn lệnh chẩn đoán MCP đã được sửa trước khi chạy lại. Đã thêm chốt dừng bộ dò khi người chơi chết sau khi thấy GameFlow còn ở Playing trên màn chết.

PlayerPrefs Editor đã phục hồi bằng `reg import`, bản xuất sau phục hồi và bản sao trước lượt có cùng SHA-256. Save slot 2 cũng phục hồi và kiểm bằng SHA-256. Ba font đã sửa sẵn lúc bắt đầu là BeVietnamPro-SemiBold, NotoSerif-Bold và NotoSerif-Regular. Đã checkout hai font Unity tự ghi trong phiên là BeVietnamPro-Regular và LiberationSans SDF - Fallback. PlayerPrefs của Windows Player cũng được khôi phục, bản xuất trước và sau có cùng SHA-256.

## Giới hạn / việc chưa làm

- Khung sai sát giếng và khung cửa ở rìa là lỗi dự đoán còn gặp. Recall vật phẩm chỉ 0,581 trên test. Tập huấn luyện chỉ lấy từ game và tập test ít nhóm cảnh đêm.
- Chưa đo được ms/lần Android. `adb devices -l` trả danh sách trống, nên vòng này xác minh được APK và cấu hình mô hình 320, chưa có số đo CPU từ thiết bị.

## Kết quả cổng


~~~text
GATE YL2: PASS  (32/32 mục đạt, 21:28:19)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/YL2_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/ML/BW_YOLO.onnx
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/AI/Vision/YoloPostprocess.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/AI/Vision/YoloDetector.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Data/Configs/BW_VisionConfig.asset
  [PASS] có thay đổi: Docs/Blackwood/AI_REPORT.md
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/YL2_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] có file: Tools/ML/yolo/out/BW_YOLO.onnx
  [PASS] có file: Tools/ML/yolo/out/metrics.json
  [PASS] ảnh Temp/Blackwood/yl2/*.png ≥ 5
  [PASS] ảnh chụp mới trong vòng: yl2_lens_peake.png
  [PASS] ảnh chụp mới trong vòng: yl2_lens_wisp.png
  [PASS] ảnh chụp mới trong vòng: yl2_lens_pickup.png
  [PASS] ảnh chụp mới trong vòng: yl2_f3_yolo.png
  [PASS] ảnh chụp mới trong vòng: yl2_results.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/YL2_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: mAP50=
  [PASS] báo cáo có mục/chữ: mAP50-95=
  [PASS] báo cáo có mục/chữ: YOLO ONNX MATCH OK
  [PASS] báo cáo có mục/chữ: YOLO INGAME peake_detected=
  [PASS] báo cáo có mục/chữ: YOLO INFER ms=
  [PASS] báo cáo có mục/chữ: train_hours=
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
~~~
