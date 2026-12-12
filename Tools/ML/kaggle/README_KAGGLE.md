# Huấn luyện trên Kaggle — hướng dẫn từng bước

Hai mô hình của dự án được huấn luyện trên Kaggle:
- **YOLO** (thị giác máy tính) chạy trên **GPU**, mất khoảng 5–8,5 giờ.
- **RL** (Bà Peake học săn) chạy trên **CPU**, mất khoảng 11 giờ.

File để tải lên do vòng **YL1** và **RL1** tự đóng gói, nằm trong thư mục dự án:
- `Temp/Blackwood/kaggle/bw_yolo_dataset.zip`: ảnh chụp từ game kèm nhãn khung, cùng file `bw_dataset.yaml`.
- `Temp/Blackwood/kaggle/bw_rl_env.zip`: bản build Linux headless `BW_RLArena.x86_64` kèm `peake_ppo.yaml` và `requirements.txt`.

Khi hai file này sẵn sàng, chuỗi tự động sẽ dừng và ghi "CHỜ KAGGLE" vào `Docs/Blackwood/Orchestration/AUTO_LOG.md`.

## 0. Chuẩn bị (làm 1 lần)
1. Đăng nhập kaggle.com. Vào **Settings → Phone verification**, xác minh số điện thoại. Có bước này mới bật được GPU và Internet.
2. Hạn mức miễn phí:
   - GPU: 30 giờ mỗi tuần.
   - Mỗi phiên chạy (GPU hay CPU) dài tối đa 12 giờ.

## 1. Tạo Dataset (mỗi file zip một dataset)
1. Bấm **Create → New Dataset**, kéo thả `bw_yolo_dataset.zip` vào, đặt tên `bw-yolo-dataset`, chọn **Private**, bấm **Create**.
2. Kaggle tự giải nén file zip, không sao cả, vì script tìm được cả hai dạng.
3. Làm tương tự với `bw_rl_env.zip`, đặt tên `bw-rl-env`.

## 2. Huấn luyện YOLO (GPU)
1. Bấm **Create → New Notebook**.
2. Ở cột phải, bấm **Add Input** và chọn dataset `bw-yolo-dataset`.
3. Trong **Settings** ở cột phải:
   - **Accelerator** = `GPU T4 x2` (hoặc `GPU P100`).
   - **Internet** = `On`.
4. Xoá ô mẫu, dán **toàn bộ** nội dung `Tools/ML/kaggle/yolo_kaggle.py` vào một ô code.
5. Bấm **Save Version**, chọn **Save & Run All (Commit)**, rồi **Save**. Notebook chạy nền, bạn có thể tắt trình duyệt.
6. Theo dõi ở trang notebook, mục **Versions**. Xong khi trạng thái là **Complete**, sau khoảng 9 giờ.
7. Mở bản vừa chạy, vào tab **Output**, tải **`bw_yolo_results.zip`**.

## 3. Huấn luyện RL (CPU), chạy song song với YOLO được
Làm giống bước 2, khác ở mấy chỗ:
- **Add Input** là `bw-rl-env`.
- **Accelerator** = `None`, vì RL chỉ dùng CPU và không tốn hạn mức GPU.
- **Internet** = `On`.
- Dán nội dung `Tools/ML/kaggle/rl_kaggle.py`.

Chạy xong, tải **`bw_rl_results.zip`**.

## 4. Đưa kết quả về dự án
Giải nén:
- `bw_yolo_results.zip` vào `Tools/ML/yolo/out/`. Phải có `BW_YOLO.onnx`, `BW_YOLO_320.onnx`, `metrics.json`, `train_summary.json`, các file `.png` và thư mục `pred/`.
- `bw_rl_results.zip` vào `Tools/ML/rl/out/`. Phải có `BW_PeakePolicy.onnx`, `train_summary.json`, `reward_curve.png`.

Mở PowerShell ở thư mục dự án và chạy tiếp chuỗi, gồm gắn mô hình vào game, đánh giá, rồi chơi thử cuối:
```powershell
python -I -X utf8 Tools/Orchestration/orch_auto.py RL2 YL2 F
```
Cách khác: báo Claude hoặc Codex là "đã có kết quả Kaggle".

## Khi có sự cố
| Hiện tượng | Cách xử lý |
|---|---|
| `Không thấy GPU` | Vào Settings, đặt Accelerator = GPU (cần đã xác minh số điện thoại) |
| `CUDA out of memory` | Ở đầu `yolo_kaggle.py`, đổi `BATCH = 32` thành `16` |
| `pip`/`uv` lỗi mạng | Vào Settings, đặt Internet = On |
| Bị cắt sau 12 giờ, hoặc muốn huấn luyện thêm | Notebook mới, **Add Input** thêm Output của lần trước (vào **Your Work**, chọn notebook, tab **Output**). Script tự chạy tiếp từ chỗ dừng |
| RL báo lỗi môi trường (`UnityTimeOutException`, thiếu `.so`) | Gửi file `train_log.txt` (có trong Output) cho Claude, Codex hoặc Gemini |

## Ghi cho báo cáo
- YOLO dùng Ultralytics YOLOv8n, giấy phép AGPL-3.0, khởi tạo từ trọng số COCO.
- RL dùng Unity ML-Agents với thuật toán PPO, có LSTM và curriculum.
- Phần cứng: Kaggle GPU T4/P100 cho YOLO, Kaggle CPU 4 nhân cho RL.
- Thời gian huấn luyện thật lấy từ `train_summary.json`.

---

# Bản Google Colab (`yolo_colab.py`, `rl_colab.py`)

Hai file này cùng nội dung huấn luyện với bản Kaggle, chỉ khác chỗ đọc dữ liệu và chỗ lưu kết quả: cả hai đều nằm trên **Google Drive**. Bạn có thể dùng một bản Colab và một bản Kaggle cùng lúc, ví dụ YOLO trên Colab còn RL trên Kaggle.

## Các bước
1. Trên Google Drive, tạo thư mục **`MyDrive/Blackwood/`**, rồi tải `bw_yolo_dataset.zip` và/hoặc `bw_rl_env.zip` vào đó.
2. Vào colab.research.google.com, bấm **New notebook**, rồi chọn **Runtime → Change runtime type**:
   - YOLO: chọn **L4 GPU** hoặc **A100** nếu chọn được, không thì **T4 GPU**. **Không chọn TPU.**
   - RL: chọn **CPU**, bật High-RAM nếu có.
3. Dán toàn bộ nội dung `yolo_colab.py` hoặc `rl_colab.py` vào một ô, bấm Run, rồi cho phép truy cập Google Drive.
4. **Để tab trình duyệt mở** và đừng cho máy ngủ. Gói Google AI Pro không có chế độ chạy nền, chỉ gói Ultra mới có.
5. Chạy xong, kết quả nằm ở Drive: `MyDrive/Blackwood/work/bw_yolo_results.zip` (hoặc `bw_rl_results.zip`). Giải nén vào `Tools/ML/yolo/out/` (hoặc `Tools/ML/rl/out/`).

## Khi bị ngắt giữa chừng
Mở lại notebook và Run lại ô đó. Checkpoint đã lưu trên Drive (`MyDrive/Blackwood/work/runs/` và `work/results/`), nên script tự chạy tiếp từ chỗ dừng.

## Hạn mức
- Gói Google AI Pro có 200 compute units mỗi tháng.
- Theo bảng giá Colab trước đây, mức tốn xấp xỉ: T4 khoảng 2 units/giờ, L4 khoảng 5, A100 khoảng 11. Xem số dư thật ở **Runtime → View resources**.
