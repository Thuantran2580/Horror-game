# A2 (BỎ — thay bằng RL1/RL2 + YL1/YL2, người dùng chốt 2026-12-03) — Học sâu: Bà Peake nghe tiếng thật của người chơi qua micro (CNN âm thanh tự huấn luyện)

Người lập: Claude Opus 5.5 (2026-12-03, người dùng chọn phương án A) · Người làm: **Gemini 4 Neon High** · Chạy sau A1 đã commit, trước F.
Đầu vào: `A1_plan.md`, `A1_gemini_report.md`, `Docs/Blackwood/AI_REPORT.md`, `Scripts/AI/PlayerNoiseEmitter.cs`, `Scripts/Core/GameEvents.cs`, `Scripts/AI/HousekeeperAI.cs`.

## Quyết định đã chốt (người dùng duyệt 2026-12-03)
- Mô hình **do nhóm tự huấn luyện**: CNN 2D phân loại âm thanh 1 giây từ micro thành 5 lớp: `silence` (im lặng/tiếng nền), `breath` (thở mạnh, thở dồn), `speech` (nói), `scream` (la, hét, kêu thét), `noise` (ho, vỗ tay, gõ, va đập, tiếng ồn khác).
- **Được phép thêm package** `com.unity.ai.inference` (Unity Inference Engine, trước gọi là Sentis), bản tương thích Unity 6000.3, để chạy ONNX trên PC và Android. Ghi đúng phiên bản vào báo cáo. **Không** đổi phiên bản package khác.
- **Được phép cài vào Python của máy**: `torch` (bản CPU), `torchaudio` hoặc `soundfile`, `numpy`, `matplotlib`, `onnx`, `onnxruntime`, `scikit-learn` (chỉ dùng cho chỉ số). Dùng `pip install --index-url https://download.pytorch.org/whl/cpu torch torchaudio` cho torch.
- **Huấn luyện trên máy người dùng (CPU)** bằng script; kèm notebook chạy được trên **Google Colab GPU** (để trình bày với giáo viên). Game dùng file `.onnx` do script tạo ra.
- **Âm thanh không bao giờ được lưu hay gửi đi.** Game chỉ xử lý trong RAM; co-op chỉ gửi `nhãn + độ tin cậy + độ to` lên server.
- Tính năng **chạy được khi chơi đơn**: micro nghe chính người chơi. Co-op: mỗi máy nghe micro của mình.
- Có công tắc trong Cài đặt **"Bà Peake nghe micro"** (mặc định **TẮT** ở lần chạy đầu; menu chính hiện một dòng gợi ý bật). Không có micro / bị từ chối quyền ⇒ tự tắt, game chạy như cũ.

## Việc
1. **Dữ liệu** (tải vào `Temp/Blackwood/ml_data/`, KHÔNG commit dữ liệu thô; script tải lại được):
   - Chỉ dùng bộ dữ liệu có giấy phép cho phép dùng trong đồ án học tập, ghi rõ tên, link, giấy phép, số mẫu từng lớp vào `Tools/ML/DATASETS.md`. Gợi ý: **ESC-50** (breathing, coughing, clapping, door knock, footsteps… — CC BY-NC 3.0, chỉ dùng phi thương mại), **Google Speech Commands v0.02** hoặc **LibriSpeech dev-clean** (speech — CC BY 4.0), tiếng hét/la từ một bộ có giấy phép rõ (vd. tập scream trên Kaggle/Freesound CC0/CC BY — ghi rõ; nếu không tìm được bộ hợp lệ thì dùng các lớp `crying_baby`/`laughing` của ESC-50 + tăng cường cao độ và ghi rõ giới hạn), `silence` = cắt đoạn yên tĩnh + tiếng nền phòng/mưa của ESC-50 với độ to thấp.
   - Chuẩn hoá: mono, **16 kHz**, cắt/đệm thành đoạn **1,0 s** (16000 mẫu). Cân bằng lớp (mỗi lớp ≥ 400 đoạn sau cắt; ghi số thật).
   - Script `Tools/ML/prepare_voice_data.py` (tải + cắt + chia **theo file gốc/người nói**: train 70 / val 15 / test 15 — không để đoạn cắt từ cùng một file nằm ở cả train và test).
2. **Mô hình** `Tools/ML/voice_cnn.py` (PyTorch):
   - Đầu vào ONNX = **sóng âm thô** `float32[1, 16000]` — phần trích đặc trưng **nằm trong mô hình** để Unity không phải tự tính phổ (tránh lệch giữa Python và C#): STFT bằng `Conv1d` có trọng số DFT cố định (cửa sổ Hann 400 mẫu = 25 ms, bước 160 = 10 ms) → độ lớn → nhân ma trận **Mel 64 dải** cố định → `log(x + 1e-6)` → chuẩn hoá theo mean/std của tập train (hằng số trong mô hình).
   - Thân CNN: 4 khối `Conv2d 3×3 → BatchNorm → ReLU → MaxPool 2×2` (16→32→64→128 kênh) → Global Average Pooling → Dropout 0,3 → `Linear(128, 5)`. Khoảng 100–300 nghìn tham số; ghi số thật.
   - Đầu ra ONNX = `logits[1, 5]`. Chỉ dùng toán tử Inference Engine hỗ trợ (Conv, MatMul, Relu, MaxPool, GlobalAveragePool, Log, Pow/Sqrt…); opset 15. Kiểm bằng `onnxruntime` rằng kết quả ONNX khớp PyTorch (sai lệch logits < 1e-3) trên 20 mẫu test.
3. **Huấn luyện** `Tools/ML/train_voice_cnn.py`:
   - Tăng cường dữ liệu: dịch thời gian ±0,2 s, đổi độ to ±10 dB, trộn tiếng nền với SNR 5–20 dB, SpecAugment (che dải tần/thời gian) — áp trên phổ trong lúc train.
   - CrossEntropy (có trọng số lớp nếu lệch), AdamW lr 1e-3, cosine decay, 30–60 epoch, dừng sớm theo val macro-F1, seed cố định.
   - Xuất: `Assets/BlackwoodManor/ML/BW_VoiceCNN.onnx`, `Tools/ML/out/metrics.json` (accuracy, macro-F1, F1 từng lớp trên **test**), `Tools/ML/out/confusion_matrix.png`, `Tools/ML/out/loss_curve.png`, `Tools/ML/out/model_summary.txt` (số tham số, kích thước file, thời gian huấn luyện, phần cứng).
   - **Mốc so sánh** (ghi vào metrics.json): (a) đoán lớp nhiều nhất, (b) ngưỡng độ to RMS đơn thuần (cách "AI giả" mà nhiều game dùng). Mô hình phải vượt (b) rõ rệt — nếu không, ghi thật và giải thích.
   - Notebook `Tools/ML/train_voice_cnn.ipynb`: cùng các bước (tải dữ liệu → xem phổ Mel mẫu từng lớp → huấn luyện → biểu đồ → ma trận nhầm lẫn → xuất ONNX), ô đầu tự phát hiện Colab (`google.colab`) và dùng GPU nếu có. Chạy thử cục bộ ít nhất tới hết ô huấn luyện 2 epoch (`--quick`) để chắc không lỗi.
   - Mục tiêu tham khảo: test accuracy ≥ 80 %, F1 lớp `scream` ≥ 0,75. Không đạt thì ghi thật, không bịa.
4. **Unity — nghe micro** (namespace `Blackwood.AI`, code ở `Scripts/AI/Voice/`):
   - `VoiceFeatureBuffer` (logic thuần, có test): bộ đệm vòng 16000 mẫu, hạ mẫu từ tần số micro (44,1/48 kHz) về 16 kHz (lọc trung bình + lấy mẫu tuyến tính), tính RMS dBFS.
   - `VoiceClassifier` (logic thuần, có test): nhận logits → softmax → làm mượt theo thời gian (trung bình 3 lần gần nhất) → quyết định nhãn với ngưỡng tin cậy từ config; ánh xạ nhãn + độ to → bán kính tiếng động (vd. scream 18 m, speech 9 m, breath 3 m khi đang trốn / 0 khi không trốn, noise 7 m, silence 0) — số trong `Data/Configs/BW_VoiceConfig.asset` (`VoiceConfig` ScriptableObject).
   - `MicListener` (MonoBehaviour trên Player): `Microphone.Start(null, true, 2, tầnSố)`; mỗi **0,25 s** chạy mô hình trên 1 s gần nhất bằng `Unity.InferenceEngine` (backend CPU trên Android, GPUCompute nếu có trên PC); khi có nhãn ≠ silence vượt ngưỡng: `GameEvents.RaiseNoise(vị trí người chơi, bán kính, NoiseType.Voice)`. Thêm `Voice` vào **cuối** enum `NoiseType`. Tạm dừng khi `!GameFlow.IsPlaying`. Android: xin quyền `Permission.Microphone` khi người chơi bật công tắc.
   - Co-op (nếu N1/N2 đã có): client tự phân loại, gửi `ServerRpc(nhãn, tin cậy, dB)`; server phát `RaiseNoise` ở vị trí proxy người đó. Không gửi âm thanh.
   - `HousekeeperAI` chỉ cần nghe `NoiseType.Voice` như các tiếng động khác (nếu đã nghe mọi loại thì không sửa). **Không sửa `GhostAI.cs`.**
   - **Nguồn thử nghiệm không cần micro thật** (để kiểm tự động): `MicListener.InjectClip(AudioClip)` đưa một file WAV vào cùng đường xử lý. Kèm 5 file WAV mẫu (mỗi lớp 1, lấy từ tập **test**, ≤ 1,5 s, giấy phép cho phép) ở `Assets/BlackwoodManor/ML/Samples/`.
5. **Giao diện**: công tắc trong bảng Cài đặt (text trong `BW_TextTable`, vi + en); biểu tượng micro nhỏ trên HUD sáng lên khi bà "nghe thấy" bạn; bảng F3 (của A1) thêm phần **Micro**: thanh xác suất 5 lớp theo thời gian thực, dB, thời gian suy luận (ms).
6. **Thí nghiệm trong game** (slot 2, sao lưu PlayerPrefs trước): đêm 1, Bà Peake đang tuần tra cách người chơi 12–15 m, người chơi đứng yên trong tủ:
   - Tiêm `scream.wav` ⇒ bà chuyển trạng thái (Suspicious/Inspect) và đi về phía người chơi — ghi dòng `VOICE SCREAM HEARD state=<...> dist=<...>`.
   - Tiêm `silence.wav` và `breath.wav` khi bà ở xa > 5 m ⇒ bà **không** đổi hướng — ghi `VOICE SILENCE IGNORED`.
   - Đo thời gian suy luận trung bình 100 lần trên PC — ghi `VOICE INFER ms=<...>`. Nếu M1 đã có build Android: ghi thêm số đo trên Android (hoặc ghi rõ chưa đo được).
7. **Tài liệu**: thêm mục **"Học sâu: CNN nghe micro"** vào `Docs/Blackwood/AI_REPORT.md`: bài toán, dữ liệu + giấy phép + số mẫu, tiền xử lý (phổ Mel, kèm ảnh mẫu mỗi lớp), kiến trúc (sơ đồ lớp + số tham số), tăng cường, huấn luyện (siêu tham số, thời gian, phần cứng), kết quả test (bảng accuracy/F1, ma trận nhầm lẫn, đường cong loss, so với 2 mốc), triển khai (ONNX → Inference Engine, chạy mỗi 0,25 s, ms/lần), quyền riêng tư, giới hạn. Cách huấn luyện lại: `python Tools/ML/prepare_voice_data.py && python Tools/ML/train_voice_cnn.py` hoặc mở notebook trên Colab.

## Kiểm tra
- Ảnh `Temp/Blackwood/a2/`: `a2_confusion.png` (chép từ Tools/ML/out), `a2_loss.png`, `a2_f3_mic.png` (bảng F3 phần Micro khi tiêm scream.wav — thanh scream cao nhất), `a2_peake_heard.png` (Bà Peake quay về phía tủ sau tiếng hét), `a2_settings_mic.png` (công tắc trong Cài đặt).
- Báo cáo có nguyên văn: `test_accuracy=`, `macro_f1=`, `VOICE SCREAM HEARD`, `VOICE SILENCE IGNORED`, `VOICE INFER ms=`, `ONNX MATCH OK`, số tham số, phiên bản `com.unity.ai.inference`.
- EditMode test cho `VoiceFeatureBuffer` (hạ mẫu, RMS) và `VoiceClassifier` (softmax, làm mượt, ánh xạ bán kính, ngưỡng). Failed = 0; Console 0 lỗi.
- `Temp/Blackwood/ml_data/` không commit. File ONNX ≤ 5 MB.
- Báo cáo `A2_gemini_report.md`; cổng `orch_gate.py check A2` PASS.
