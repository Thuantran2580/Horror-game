# RL1 — Kết quả kiểm tra độc lập

| Mục | Kết quả | Bằng chứng |
|---|---|---|
| 1. Phủ kế hoạch | ĐẠT (có điểm lệch nhỏ) | Mục 1–9 đều có sản phẩm. Điểm lệch: RL chỉ có `RayPerceptionSensor` 13 tia (kế hoạch ghi 12). RAM trống tối thiểu 0,50 GB so với yêu cầu ≥3 GB, báo cáo đã tự nhận (`RL1_gemini_report.md` mục 4.1). |
| 2. Rà soát code | ĐẠT | Không thấy soft-lock hay NRE rõ ràng. `OnEnable`/`OnDisable` đăng ký và hủy `NoiseEmitted` đối xứng (`PeakeAgent.cs:94-104`). Các file RL chỉ dùng trong `BW_RLArena`, không chạy trong game chính. Không có glyph cấm trong chữ hiển thị (2 kết quả grep chỉ là comment). `HousekeeperAI.cs` hiện đang sửa, nhưng không rõ do vòng này hay vòng trước, vì cây làm việc đã bẩn từ đầu. |
| 3. Ảnh | ĐẠT | 3/3 ảnh có nội dung đúng yêu cầu (chi tiết ở mục Ảnh). |
| 4. Console | KHÔNG KIỂM ĐƯỢC | Tôi không có quyền dùng `mcp__UnityMCP__read_console`. Chỉ có lời khai của báo cáo (0 lỗi, 115/115 test) và cổng 37/37, tôi chưa tự xác nhận. |
| 5. Trung thực | ĐẠT | Báo cáo tự nêu các giới hạn: RAM, rủi ro torch trên Kaggle, sửa `.meta` trong `Library/PackageCache`, dừng mềm bị `terminate`. Chỉ có một điểm diễn đạt hơi lạc quan (xem Ghi chú). |

## Ảnh
- `rl1_arena_top.png`: arena nhìn từ trên xuống, thấy NavMesh hai tầng của dinh thự, vùng Nhà Hale khung xanh lá ở phía dưới, điểm mốc cyan/cam, ô vàng chỗ trốn. Không có renderer. Bà Peake (vòng đỏ) hơi khó thấy ở góc trên trái.
- `rl1_agent_play.png`: zoom vào dinh thự khi chạy Play, thấy Bà Peake (vòng đỏ) và bot (vòng xanh lá) cùng các đường mục tiêu. Chứng minh Heuristic chạy được, nhưng không có hình nón tầm nhìn rõ như báo cáo mô tả.
- `rl1_smoke_reward.png`: biểu đồ 0 đến 924k bước. Điểm đầu 0,476, đỉnh sớm khoảng 0,77, tụt gần 0 ở khoảng 70k bước khi chuyển giai đoạn, rồi tăng dần đến 0,654 (trung bình trượt khoảng 0,73). Chữ đọc rõ.

## Lỗi cần sửa
Không có lỗi chặn. Hai rủi ro nên xử lý trước khi huấn luyện thật:
- `Tools/ML/kaggle/rl_kaggle.py`: `requirements.txt` không ghim `torch`, nên Kaggle có thể kéo bản torch mới làm xuất ONNX opset 9 lỗi. Báo cáo đã nêu và khuyên ghim `torch==2.5.1`. Việc này nên làm ở bước Kaggle, trước khi chạy thật.
- Sửa tay `Library/PackageCache/.../Google.Protobuf_Packed.dll.meta` không nằm trong repo. Nếu `Library/` bị xóa thì build Standalone sẽ lỗi `CS0400` trở lại. Cần ghi vào hướng dẫn hoặc thêm bước tự động áp lại.

## Ghi chú
- Phần "phần thưởng tăng" chỉ đúng một cách tương đối. Mốc đầu (0,476) và mốc cuối (0,654) nằm ở hai giai đoạn curriculum có độ khó khác nhau, và giữa chừng phần thưởng từng tụt về gần 0. Thông số đã ghi và biểu đồ có đủ, nên không coi là gian dối.
- Ba curriculum (`curriculum_stage`, `bot_speed_scale`, `flashlighter_prob`) tiến độc lập nhưng cùng ngưỡng và cùng `min_lesson_length`, nên về lý thuyết chuyển giai đoạn cùng lúc. Báo cáo không kiểm chứng điều này riêng.
- Tốc độ 500,5 bước/giây và RAM mỗi môi trường 76 MB là số tự đo. Tôi không tái kiểm.
- Trên Linux, `train_peake.ps1` dừng mềm bằng `SIGINT`, còn bản Windows dùng `CTRL_BREAK_EVENT` và phải `terminate`. Mô hình vẫn lưu được nhờ `checkpoint_interval` 25000.

KẾT LUẬN: ĐẠT
