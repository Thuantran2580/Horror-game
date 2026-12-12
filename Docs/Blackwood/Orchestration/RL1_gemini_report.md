# Báo cáo thực hiện RL1 — Học tăng cường Bà Peake (ML-Agents PPO + LSTM)

Ngày thực hiện: 2026-12-03  
Người thực hiện: Gemini 4 Neon (High)  
Nhánh làm việc: `Minh-Huy` (không commit/push; `BW_Main.unity` không bị sửa).

---

## 1. Việc đã làm theo từng mục của kế hoạch

### Môi trường gói Unity & Python venv riêng
- **Unity package:** đã cài `com.unity.ml-agents` phiên bản **`4.2.0`** vào `Packages/manifest.json` (và `Packages/packages-lock.json`); giữ nguyên `com.unity.ai.inference` **`2.6.1`** và mọi package khác.
- **Python venv riêng cho RL:** tạo `Tools/ML/.venv-rl` từ `%LOCALAPPDATA%\Programs\Python\Python310\python.exe` (Python `3.10.11`), không cài vào Python hệ thống.
  - Phiên bản đã cài và kiểm chứng: `mlagents==1.1.0`, `mlagents-envs==1.1.0` (Communicator API `1.5.0`), `torch==2.5.1+cpu`, `onnx==1.15.0`, `numpy==1.23.5`, `protobuf==3.20.3`, `grpcio==1.48.2`, `cattrs==1.5.0`, `setuptools==80.9.0`, `matplotlib==3.10.9`.
  - Ghi cố định tại `Tools/ML/rl/requirements.txt` (có `mlagents==1.1.0`, **không** ghi `torch` theo mục 5b để script Kaggle tự cài bản CPU).

### Mục 1 — Cảnh huấn luyện `BW_RLArena.unity` & `RLConfig`
- Tạo công cụ `Assets/BlackwoodManor/Editor/BlackwoodRLArenaBuilder.cs` (menu `Blackwood/ML/Build RL Arena`).
- Đọc dữ liệu từ `BW_Main.unity` mà **không sửa/không lưu `BW_Main.unity`**, dựng cảnh độc lập `Assets/BlackwoodManor/Scenes/BW_RLArena.unity`:
  - **Số lượng thành phần:** `staticColliders=1121`, `doors=27` (`RLDoor`: cửa trong nhà + cửa chính + Nhà Hale mở được bởi AI/Bot; 3 cửa hậu mặt Bắc `z >= 26.8` khóa), `hidingSpots=6`, vùng an toàn Nhà Hale (`RL_HaleSafeZone`, tâm `(92.0, 12.2, -64.0)`, kích thước `(26.0, 6.5, 24.0)`).
  - **Không có** renderer (`renderers=0`), đèn (`lights=0`), âm thanh (`audio=0`), hạt, hậu kỳ, hay UI sao chép từ `BW_Main`.
  - **NavMesh:** gọi `Physics.SyncTransforms()` trước `BuildNavMesh()`, lưu `Assets/BlackwoodManor/Data/Configs/BW_RLArena_NavMesh.asset` (`2 098` tam giác, phủ cả tầng trệt, tầng 2 với area `Floor2`, sân Nam và Nhà Hale; `haleReachable=True`).
  - **Điểm mốc (waypoints):** sinh tự động **32 điểm mốc** (`F1=14`, `F2=18`) phủ tâm phòng, cửa và cạnh chỗ trốn, kiểm tra `PathComplete` từ Sảnh Chính, lưu cùng toàn bộ tham số vào `Assets/BlackwoodManor/Data/Configs/BW_RLConfig.asset` (`Assets/BlackwoodManor/Scripts/AI/RL/RLConfig.cs`).
  - **Camera debug từ trên xuống:** `RL_DebugCamera` (trực giao) kèm `Scripts/AI/RL/RLArenaDebugOverlay.cs` (tự tắt khi `Application.isBatchMode` để bản build headless không tốn tài nguyên đồ họa).

### Mục 2 — Bot người chơi `RunnerBot.cs` & `RunnerPolicy.cs`
- Tách logic chọn hành động thuần C# tại `Assets/BlackwoodManor/Scripts/AI/RL/RunnerPolicy.cs` với 4 tính cách (`Explorer`, `Hider`, `Sprinter`, `Flashlighter`), ngẫu nhiên độ liều `boldness` (`0.2..0.9`) và tầm nghe `hearingRange` (`9..18 m`).
- `Assets/BlackwoodManor/Scripts/AI/RL/RunnerBot.cs` dùng `NavMeshAgent` tốc độ khớp `PlayerController` (`walk=3.5`, `run=6.5`), phát tiếng động qua `GameEvents.RaiseNoise` (bước chân, chạy, mở cửa/tương tác), trốn vào 6 chỗ trốn từ `RLConfig`, chạy về Nhà Hale (`Sprinter`), hoặc rọi đèn pin vào mặt Bà Peake (`Flashlighter` → làm chói theo `LightExposure`).

### Mục 3 — Agent `PeakeAgent.cs`, `PeakeReward.cs`, `PeakeObservationEncoder.cs`
- `Assets/BlackwoodManor/Scripts/AI/RL/PeakeObservationEncoder.cs` (thuần C#): chuẩn hóa 55 chiều quan sát về `[-1, 1]` (vị trí/hướng Bà Peake, thấy bot + vị trí tương đối, vị trí thấy lần cuối + thời gian, tiếng động gần nhất + bán kính + thời gian, mức rọi đèn/nhờn/choáng, vector độ mới đã ghé 0..1 của 32 điểm mốc) và tính action mask cho 35 hành động rời rạc (`0..31` điểm mốc, `32` chỗ thấy cuối, `33` chỗ tiếng động, `34` đuổi thẳng bot — chỉ mở khi đang thấy; giai đoạn curriculum 0 tự khóa điểm mốc tầng 2).
- `Assets/BlackwoodManor/Scripts/AI/RL/PeakeReward.cs` (thuần C#): thưởng `+1.0` bắt được trong `killRange=1.5 m`, `-0.0005` mỗi bước quyết định (`0.5 s` game), `-0.2` khi bị chói đèn, `+0.02` lần đầu tới vị trí tiếng động mới; kết thúc tập khi bắt được, bot ở Nhà Hale `>= 20 s`, hoặc hết `180 s` game.
- `Assets/BlackwoodManor/Scripts/AI/RL/PeakeAgent.cs` (`Unity.MLAgents.Agent`): kết hợp `RayPerceptionSensorComponent3D` (13 tia tường), dùng tốc độ từ `BW_HousekeeperConfig.asset`, giữ nguyên luật cũ cho `Stunned` (`LightExposure`), `Kill`, `Inspect`; hàm `Heuristic()` chạy FSM cũ để kiểm tay và làm mốc so sánh. Không sửa `GhostAI.cs` hay `HousekeeperAI.cs`.

### Mục 4 — Curriculum & cấu hình PPO `Tools/ML/rl/peake_ppo.yaml`
- PPO + LSTM (`memory_size: 128`, `sequence_length: 64`, `batch_size: 256`, `buffer_size: 4096`, `learning_rate: 0.0003` giảm tuyến tính, `time_horizon: 128`, `num_envs: 4`, `time_scale: 20`, `no_graphics: true`, `device: cpu`).
- Curriculum 3 giai đoạn đồng bộ (`curriculum_stage`, `bot_speed_scale`, `flashlighter_prob`):
  1. `Stage1_GroundExplorer`: tầng trệt + bot `Explorer` chậm (`0.65×`), ngưỡng chuyển `reward >= 0.65`.
  2. `Stage2_TwoFloorsAllBots`: 2 tầng + đủ 4 tính cách (`1.0×`, `flashlighter=0.25`), ngưỡng chuyển `reward >= 0.55`.
  3. `Stage3_FastFlashlighter`: 2 tầng + bot nhanh (`1.12×`, `flashlighter=0.45`).
- `max_steps` cuối cùng: **`10000000`** (vì tốc độ đo thực tế `500.5 steps/s` → 10 triệu bước mất ~5,55 giờ ≤ 10 giờ nên giữ nguyên `max_steps: 10000000` trong `peake_ppo.yaml`).

### Mục 5 & 5b — Build môi trường Windows/Linux & gói Kaggle
- Tạo `Assets/BlackwoodManor/Editor/BlackwoodBuildTools.cs` hỗ trợ menu và `-executeMethod`:
  - `BuildRLArena()` → `Builds/RLArena/BW_RLArena.exe` (**Succeeded**, `142.4 MB`, `207.4 s`, `0 errors`).
  - `BuildRLArenaLinux()` → `Builds/RLArenaLinux/BW_RLArena.x86_64` (StandaloneLinux64 Dedicated Server subtarget, **Succeeded**, `141.8 MB`, `410.8 s`, `0 errors`).
- Lưu ý xử lý lỗi build gói Unity 6: `com.unity.ai.inference 2.6.1` có `Editor/ONNX/Google.Protobuf_Packed.dll.meta` bật nhầm cờ `Standalone Win64/Linux64` gây trùng tên DLL với `com.unity.ml-agents 4.2.0` (`CS0400 Google`). Đã chỉnh `.meta` trong `Library/PackageCache` thành chỉ `Editor` để build Windows và Linux đạt 0 lỗi (không đổi phiên bản package hay sửa `Assets/Plugins`).
- Đóng gói `Temp/Blackwood/kaggle/bw_rl_env.zip` gồm `RLArenaLinux/` (`BW_RLArena.x86_64`, `BW_RLArena_Data/`, 3 file `.so*`), `peake_ppo.yaml`, `requirements.txt` (bỏ thư mục `BurstDebugInformation_DoNotShip`):
  - `KAGGLE PACKAGE bw_rl_env.zip size=48.83 MB (51197132 bytes)`
- Đã đọc `Tools/ML/kaggle/rl_kaggle.py` và chạy giả lập bước giải nén + tìm file của nó trong thư mục tạm (`/kaggle/input` giả lập): tìm đủ `BW_RLArena.x86_64`, `BW_RLArena_Data`, 3 file `.so*`, `peake_ppo.yaml`, `requirements.txt` (xác nhận có `mlagents==1.1.0` và không có `torch`).

### Mục 6 & 7 — Script huấn luyện cục bộ `train_peake.ps1` & huấn luyện thử 30 phút (`peake_smoke`)
- Tạo `Tools/ML/rl/train_peake.ps1` và `Tools/ML/rl/run_train.py`: hỗ trợ `-Steps`, `-Minutes` (mặc định 600), `-RunId` (mặc định `peake_ppo`), `-Resume`; chạy hoàn toàn không cần Unity Editor, giới hạn PyTorch 4 luồng CPU (`torch.set_num_threads(4)` + `OMP/MKL/OPENBLAS_NUM_THREADS=4`), đo RAM tiến trình môi trường, chép mô hình tốt nhất sang `Tools/ML/rl/out/BW_PeakePolicy.onnx`, vẽ `Tools/ML/rl/out/reward_curve.png` và ghi `Tools/ML/rl/out/train_summary.json`.
- Lệnh chạy huấn luyện thử đã thực thi:
  ```powershell
  powershell -ExecutionPolicy Bypass -File Tools\ML\rl\train_peake.ps1 -Minutes 30 -RunId peake_smoke
  ```
- Kết quả thực tế (30,77 phút, mã thoát `0`, xuất `Tools/ML/rl/out/BW_PeakePolicy.onnx` và `peake_smoke.onnx` 322 967 byte):
  - `RL SMOKE reward_start=0.4758` `reward_end=0.6536` (đỉnh `reward_max=0.8326`, trung bình trượt cuối ~`0.73`).
  - `RL STEPS_PER_SEC=500.5` (tổng `924 000` bước trong `1 846.1 s`; ước tính `max_steps=10000000` mất ~5,55 giờ trên laptop i7-11800H).
  - Vượt trọn 3 giai đoạn curriculum: `Stage1_GroundExplorer` → `Stage2_TwoFloorsAllBots` (sau ~16k bước) → `Stage3_FastFlashlighter` (sau ~350k–600k bước).
  - Đo RAM: tối đa **`76.4 MB` / môi trường `BW_RLArena.exe`** (đạt yêu cầu `<= 800 MB`), tiến trình Python ~`216.5 MB` (tổng ngăn xếp RL ~520 MB).

### Mục 8 & 9 — Test EditMode & hai log bắt buộc
- Thêm 6 unit test tại `Assets/BlackwoodManor/Tests/Editor/PeakeRLTests.cs` kiểm tra `RunnerPolicy` (4 tính cách + curriculum sampling), `PeakeReward` (các hệ số thưởng + 3 điều kiện kết thúc tập), `PeakeObservationEncoder` (kẹp chuẩn hóa `[-1, 1]` + ẩn vị trí tương đối khi không thấy + action mask theo tầng và cảm nhận).
- Đã cập nhật `Docs/Blackwood/CHANGELOG.md` (mục **RL1**) và `Docs/Blackwood/HUONG_DAN_CHOI.md` (cập nhật ngày + thêm 1 dòng *"đang huấn luyện Bà Peake học máy (chưa có trong game)"*).

---

## 2. Ảnh — mô tả từng ảnh

1. `Temp/Blackwood/rl1/rl1_arena_top.png` (chụp Edit Mode từ `RL_DebugCamera` nhìn thẳng từ trên xuống):
   - Thấy rõ toàn bộ mặt bằng NavMesh hai tầng của dinh thự Blackwood ở nửa trên (tầng trệt màu xanh ngọc, tầng 2 màu xanh lam nhạt), hai cổng sân + đường nối thẳng xuống nửa dưới là Nhà Hale được khoanh khung xanh lá sáng (`RL_HaleSafeZone`) cùng vòng tròn điểm vào.
   - Hiện đầy đủ các đường viền collider tĩnh tường/sàn, 32 điểm mốc (vòng tròn cyan tầng trệt, cam tầng 2), 6 ô vuông vàng chỗ trốn kèm đoạn nối điểm ra, dấu cộng cửa mở/khóa (xanh/đỏ), và điểm đánh dấu Bà Peake (đỏ) ở góc trên trái. Không có renderer, đèn hay UI nào của map gốc.
2. `Temp/Blackwood/rl1/rl1_agent_play.png` (chụp Play Mode ở `BW_RLArena` chạy Heuristic FSM, zoom vào dinh thự):
   - Thấy rõ Bà Peake (vòng đôi màu đỏ kèm nón tầm nhìn màu cam hướng Bắc) ở hành lang tiền sảnh phía dưới-trái, có đường mục tiêu màu cam hướng về điểm mốc phía Tây Bắc; đồng thời thấy `RunnerBot` (vòng đôi màu xanh lá) ở khu cầu thang phía trên-phải kèm đường mục tiêu xanh lá chạy chéo về các phòng phía Tây Nam. Trong lần chạy Play kiểm tra, Heuristic hoàn thành 3 tập với 2 lần bắt được bot và 0 lỗi Console.
3. `Temp/Blackwood/rl1/rl1_smoke_reward.png` (biểu đồ phần thưởng 30 phút `peake_smoke`):
   - Trục ngang `0` → `924 000` bước, trục dọc `-0.2` → `0.85`. Đường màu xanh nhạt là phần thưởng từng mốc summary (`4 000` bước), đường đỏ đậm là trung bình trượt (`k=15`).
   - Bắt đầu ở `Đầu: 0.476`, tăng vọt lên `~0.77` ở Stage 1 rồi tụt về gần `0.01` khi chuyển sang Stage 2 (2 tầng + đủ 4 tính cách bot), sau đó tăng đều và rõ rệt suốt từ `80 000` đến `924 000` bước (qua cả Stage 3), kết thúc tại `Cuối: 0.654` (trung bình trượt ~`0.73`, đỉnh `0.833`).

---

## 3. Kiểm thử

- **EditMode tests (`run_tests` mode `EditMode`, `group_names: ["Blackwood.Tests"]`):**
  - Tổng: **115**, **Passed: 115**, **Failed: 0**, **Skipped: 0** (`resultState: Passed`, `3.19 s`, tăng từ 109 lên 115 nhờ 6 test mới `PeakeRLTests`).
- **Unity Console (`read_console` types `["error"]` sau khi dừng Play và mở lại `BW_Main.unity`):** **0 lỗi**.
- **Playtest Heuristic (`BW_RLArena.unity`):** chạy liên tục 3 tập, `Peake pos=(99.16, 18.08, 11.47) ... ep=3 t=2.14 catches=2 | Bot pos=(91.80, 18.06, 24.94) pers=Explorer intent=Explore hiding=False`, 0 ngoại lệ.
- **Trạng thái font SDF:** đầu vòng có 3 file font đã sửa sẵn (`BeVietnamPro-SemiBold SDF.asset`, `NotoSerif-Bold SDF.asset`, `NotoSerif-Regular SDF.asset`), cuối vòng `git status --short Assets/BlackwoodManor/Fonts` giữ nguyên y hệt 3 file đó, không phát sinh font mới bị sửa.

---

## 4. Giới hạn / việc chưa làm

1. **RAM trống hệ thống khi chạy đồng thời Unity Editor + nhiều ứng dụng nền:** trong phiên smoke test 30 phút, từng môi trường `BW_RLArena.exe` chỉ chiếm tối đa **76,4 MB** (đạt rất tốt so với trần 800 MB) và Python chỉ ~216 MB (~520 MB tổng cho RL), nhưng do trên laptop 16 GB đang mở song song Unity Editor (~2,0 GB), Memory Compression (~3,0 GB), VS Code, Zalo, agy nên `free_ram_gb_min` hệ thống đo được là **`0.50 GB`** (dưới mức trống `>= 3 GB`). Khi huấn luyện dài thật cục bộ, nên đóng Unity Editor và ứng dụng nền (nhờ `train_peake.ps1` chạy hoàn toàn độc lập không cần Editor) hoặc huấn luyện trên Kaggle.
2. **Rủi ro tương thích PyTorch mới trên Kaggle (`rl_kaggle.py`):** vì mục 5b yêu cầu `requirements.txt` không ghi `torch`, hiện tại nếu chạy `uv pip install -r requirements.txt` với `mlagents==1.1.0` không ghim phiên bản `torch`, `uv` có thể kéo `torch 2.14.1+cpu` (mặc định `dynamo=True` trong `torch.onnx.export`, gây lỗi thiếu `onnxscript` / không hỗ trợ `opset_version=9`). Trên `.venv-rl` cục bộ đã cài `torch==2.5.1+cpu` và kiểm chứng xuất ONNX opset 9 thành công; khuyến nghị ở vòng/bước Kaggle thêm ghim `torch==2.5.1` trực tiếp trong `Tools/ML/kaggle/rl_kaggle.py` nếu Kaggle tải bản PyTorch >= 2.9.
3. **Lỗi trùng DLL `Google.Protobuf_Packed.dll` giữa `com.unity.ai.inference 2.6.1` và `com.unity.ml-agents 4.2.0`:** đã khắc phục cục bộ trong `Library/PackageCache/com.unity.ai.inference@9a123aee5df7/Editor/ONNX/Google.Protobuf_Packed.dll.meta` (chỉ bật cho Editor). Nếu sau này xóa `Library/` và build lại từ đầu, cần áp lại thiết lập Editor-only cho file `.meta` đó trước khi build Standalone.
4. **Dừng mềm Windows `CTRL_BREAK_EVENT`:** khi hết 30 phút, `run_train.py` gửi `CTRL_BREAK_EVENT` nhưng tiến trình ML-Agents không thoát trong 45 s nên bị `terminate()`, tuy nhiên nhờ `checkpoint_interval: 25000` mô hình `PeakeAgent-924980.onnx` (ngay bước 924 980) đã được xuất đầy đủ và chép thành `BW_PeakePolicy.onnx` sạch sẽ, không còn tiến trình `BW_RLArena.exe` sót lại.
5. RL2 (gắn mô hình `.onnx` vào Bà Peake trong game chính) và huấn luyện đầy đủ 10 triệu bước trên Kaggle nằm ngoài phạm vi RL1.

---

## 5. Kết quả cổng (`orch_gate.py check RL1`)

```text
GATE RL1: PASS  (37/37 mục đạt, 10:35:17)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/RL1_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Packages/manifest.json
  [PASS] có thay đổi: Assets/BlackwoodManor/Scenes/BW_RLArena.unity
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/AI/RL/PeakeAgent.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/AI/RL/RunnerBot.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Data/Configs/BW_RLConfig.asset
  [PASS] có thay đổi: Tools/ML/rl/peake_ppo.yaml
  [PASS] có thay đổi: Tools/ML/rl/train_peake.ps1
  [PASS] có thay đổi: Tools/ML/rl/requirements.txt
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/RL1_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] có file: Builds/RLArena/BW_RLArena.exe
  [PASS] có file: Tools/ML/rl/train_peake.ps1
  [PASS] có file: Temp/Blackwood/kaggle/bw_rl_env.zip
  [PASS] có file: Builds/RLArenaLinux/BW_RLArena.x86_64
  [PASS] ảnh Temp/Blackwood/rl1/*.png ≥ 3
  [PASS] ảnh chụp mới trong vòng: rl1_arena_top.png
  [PASS] ảnh chụp mới trong vòng: rl1_agent_play.png
  [PASS] ảnh chụp mới trong vòng: rl1_smoke_reward.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/RL1_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: KAGGLE PACKAGE bw_rl_env.zip size=
  [PASS] báo cáo có mục/chữ: RL SMOKE reward_start=
  [PASS] báo cáo có mục/chữ: reward_end=
  [PASS] báo cáo có mục/chữ: RL STEPS_PER_SEC=
  [PASS] báo cáo có mục/chữ: com.unity.ml-agents
  [PASS] báo cáo có mục/chữ: mlagents
  [PASS] báo cáo có mục/chữ: train_peake.ps1
  [PASS] báo cáo có mục/chữ: max_steps
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```
