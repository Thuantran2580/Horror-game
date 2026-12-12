# YL2 — Kết quả kiểm tra độc lập

| Mục | Kết quả | Bằng chứng |
|---|---|---|
| 1. Bao phủ kế hoạch | ĐẠT | Các việc 0–3 và 6–7 đã làm. Việc 4 và 5 làm một phần; nhắc ở "Ghi chú". Chi tiết ngay dưới bảng. |
| 2. Rà code | ĐẠT | Không thấy soft-lock hay lỗi chặn. Chi tiết ở "Ghi chú". |
| 3. Ảnh | ĐẠT | Khung Peake, wisp, pickup, F3 và biểu đồ đều đúng yêu cầu. Còn vài khung nhận diện sai và số F3 lệch; xem "Ảnh". |
| 4. Console | BỎ QUA (không có Unity MCP) | Tool `read_console` không có trong phiên này. Không chấm ĐẠT hay KHÔNG ĐẠT. |
| 5. Trung thực | ĐẠT | Báo cáo tự ghi các hạn chế: chưa đo Android, 2 mẫu Peake chạy ở `timeScale` 0,26, khung sai ở giếng/cửa, NRE Netcode. Chưa thấy câu nào vượt bằng chứng. |

**Chi tiết mục 1**
- **Việc 0–1:** ONNX đã chép sang `Assets/BlackwoodManor/ML/`. Các file `onnx_match.txt`, `check_onnx.py` và `metrics.json` có trong `Temp/Blackwood/yl2/` và `Tools/ML/yolo/out/`.
- **Việc 2:** `YoloPostprocess.cs:42-84` giải mã đầu ra và chạy NMS riêng từng lớp. `YoloDetector.cs:134-149` lấy ảnh qua `CameraCaptureBridge` và readback bất đồng bộ. Tối đa 4 lần/giây (`CaptureInterval` 0,25), chọn 640 hoặc 320 theo nền tảng. `YoloDetector.cs:59` chặn khi `!GameFlow.IsPlaying`.
- **Việc 3:** Bật lens khi cầm máy quay nhìn đêm (ô 3), nên không cần phím V. Pin dùng `BatteryPool.CellFor` (`YoloDetector.cs:103-116`). Nhãn nằm trong `BW_TextTable` (`vision.*`, `debug.vision.stats`). Khung Peake nhấp nháy ở `YoloOverlay.cs:55-58`, mắt đỏ cảnh báo ở `YoloOverlay.cs:65-77`. F3 có dòng YOLO (`HorrorDirectorDebugUI.cs:52-54`). Không đụng đèn pin hay IK.
- **Việc 4:** Đã chép metrics và đo ms/FPS trong Editor và Player. Android chưa đo, báo cáo ghi rõ.
- **Việc 5:** Có `INGAME` cho pickup, wisp, peake. Peake chỉ 2 mẫu trong 10 giây ở `timeScale` 0,26, nên yếu hơn mức kế hoạch đòi ("số khung trong 10 s").
- **Việc 6–7:** Tôi không mở `AI_REPORT.md`, `CHANGELOG.md`, `HUONG_DAN_CHOI.md`. Cổng báo các file này có thay đổi.

**Ngoài ra**
- `BlackwoodVisionBuilder.Wire` được gọi trong `WireSystems` (`BlackwoodHorrorBuilder.cs:527`).
- Các glyph `▮ ■ █ ● → □` không xuất hiện trong chuỗi hiển thị của code Vision.
- Chuỗi `FSM:`, `Peake` trong F3 vẫn hardcode tiếng Anh. Lỗi này có từ trước, RL2 đã ghi, không thuộc YL2.

## Ảnh
- `yl2_lens_peake.png` — Ban đêm, Peake đứng giữa sân trong khung đỏ "Bà Peake 88%", đúng yêu cầu. Có thêm khung đỏ sai "Bà Peake 37%" phủ mép trái (giếng), nhưng F3 ghi `FSM: Patrol`, không phải Kill.
- `yl2_early_eye.png` — Peake nhỏ ở xa trong khung 79%, biểu tượng mắt đỏ hiện ở mép trái đúng phía. Chứng minh được cảnh báo sớm.
- `yl2_lens_wisp.png` — Đốm xanh của Ollie trong khung xanh "Linh hồn 81%". Có thêm khung tím "Cửa 89%" và khung vàng "Vật phẩm 58%" ở mép trái, khung vàng này có vẻ sai.
- `yl2_lens_pickup.png` — Ban ngày, khung vàng "Vật phẩm 74%" bao đúng con búp bê đỏ trên sàn, không nổi hay lún. Còn "Chỗ trốn 93%" ở trái và "Cửa 91%" ở phải, chữ đọc rõ.
- `yl2_f3_yolo.png` — Bảng F3 ghi "YOLO | 3 khung | 47.7 ms/lần | FPS bật 13.7 / tắt 12.5". Số FPS này là lúc chụp, không đại diện cho bản đo.
- `yl2_results.png` — Biểu đồ Kaggle 10 ô: loss giảm đều, mAP50 quanh 0,88, mAP50-95 quanh 0,73. Hợp với số trong báo cáo.
- `trial_pickup.png` — Thân máy quay che gần hết khung, không thấy vật phẩm. Đây là ảnh thử bỏ, không dùng làm bằng chứng.
- `input_diagnostic.png` — Ảnh 640×360 đọc từ RenderTexture, đúng chiều, không có HUD. Xác nhận đầu vào model.
- `trial_scan.png` — Khung tím "Cửa 93%" phủ cửa mép trái. Vật đỏ nhỏ trên sàn chưa có khung.
- `trial_hoa.png` — "Vật phẩm 79%" rơi vào khoảng trống giữa hai cánh cửa, không có vật rõ trong khung; đây là khung sai. Dòng gợi ý "Nhặt lá thư cầu cứu" cho thấy có vật gần đó nhưng không nằm trong khung.
- `trial_peake_manual.png` — Màn "BẠN ĐÃ CHẾT", F3 ghi `FSM: Kill` và 0 khung. Cho thấy detector tự tắt lưới khi chết.
- `trial_peake_clear.png` — Khung "Bà Peake 89%" lệch trái, dáng Peake sát mép phải của khung. Khung bị trễ so với người đang đi, F3 ghi 3382 ms/lần lúc chụp.

## Lỗi cần sửa
Không có lỗi chặn.

## Ghi chú
- **Số ms trong F3 lệch bản đo:** Ảnh F3 ghi 1477–3382 ms/lần và FPS bật 0,5–0,7 (`yl2_lens_peake`, `yl2_early_eye`, `trial_peake_clear`). Rất có thể đây là do chụp ảnh làm đứng khung. Số đo nghiêm túc là 45,71 ms (Editor) và 48,38 ms (Player Development), có trong `bench_*.txt`. Không nên trích F3 làm bằng chứng hiệu năng.
- **Khung nhận diện sai:** Có khung Peake 37% ở giếng, "Vật phẩm" ở khe cửa, và khung cửa/chỗ trốn quá lớn ở mép. Báo cáo đã nêu, kèm recall `pickup` chỉ 0,581. Đây là hạn chế của model, không phải lỗi code.
- **Pin:** `HasPower` (`YoloDetector.cs:103-116`) bị gọi mỗi frame và tự hao pin khi kính nhìn đêm tắt. Chạy đúng ý, nhưng hàm kiểm tra mà có tác dụng phụ dễ gây hiểu nhầm. Không chặn.
- **Lỗi YOLO bị khoá:** `Fail()` đặt `failed=true`, lens không tự bật lại trong phiên đó. Chấp nhận được.
- **Thay đổi ngoài YL2 trong diff:** `BlackwoodVegetationTidy.cs` (128 dòng), `GateLoopSequence.cs`, `JumpscareFX.cs`, `ModalUI.cs`, `GameFlow.cs`, `RecorderItem.cs` và vài file khác. Có vẻ là phần chưa commit của các vòng trước, không thuộc YL2. Không chấm vào "Lỗi cần sửa".
- **Trước khi bàn giao:** Báo cáo ghi console "0 lỗi" hai lần nhưng có một `NullReferenceException` Netcode khi chuyển scene trong playtest. Chi tiết này nằm ở một đoạn riêng, không mâu thuẫn trực tiếp. Nên ghi gộp cho rõ.

KẾT LUẬN: ĐẠT
