# F — Báo cáo chơi thử cuối (Đơn thắng/thua · Co-op Docker · Ollama LLM · ML/Ống kính AI · Android · Gói nộp)

## 1. Tóm tắt kết quả
- `BlackwoodAudit.Run()`: `338` key trong code, `574` dòng trong `BW_TextTable`, `0` thiếu EN / rỗng VI.
- **Đơn thắng:** `PLAYTEST FULL WIN` (`28/28 OK`, `0 Console errors`, slot 2, bị bắt thật 1 lần rồi hồi sinh -2h, giải thoát Ollie & Toby về Menu).
- **Đơn thua:** `PLAYTEST FULL LOSE` (`16/16 OK`, `0 Console errors`, slot 2, bỏ mặc Toby sang bình minh Đêm 2 -> *Bình minh không đến* -> về Menu).
- **ML + Ống kính AI:** `F ML OK` (`5/5 OK`, `0 Console errors`; Night 1 x3 trong 60s thực tương đương 3 phút game: `UsesPeakePolicy=True`, `chaseCount=10`, `stuck=0`; Alex ô 3 Ống kính AI bắt khung đỏ Bà Peake `class=0 conf=0.87`, `55.6 ms`).
- **Co-op qua Docker + Ollama LLM:** `NET COOP OLLIE FREED`, `LLM OK` (`22/22 OK`, `0 Console errors`; Editor Client 1 + `Builds/Windows/Blackwood.exe` Client 2 kết nối `127.0.0.1:7777` vào container `blackwood-game-server-1`, container `blackwood-ollama-1` chạy `qwen2.5:1.5b` trả `HTTP 200` / câu tiếng Việt `"Tôi sợ nước và sợ Lord."` trong `4792 ms`, server log `NET OLLIE FREED BOTH (owners=2, day=1)`).
- **Android Build & Device Simulator:** Build `Builds/Android/Blackwood.apk` mới thành công (`0 errors`) và vượt qua smoke trên Android Device Simulator `Punch Hole Left (1080x2340)` ở chế độ ngang `2340x1080` (`ANDROID SMOKE OK`, `7/7 OK`, `0 Console errors`).
- **Hiệu năng FPS đo được:**
  - PC (`1920x1080`): **51.0 FPS** (Bếp ban đêm có Ollie, `511 frames / 10.01s`), **68.3 FPS** (Sân nhìn dinh thự, `684 frames / 10.01s`), **79.6 FPS** (Hầm sập đêm 2, `797 frames / 10.01s`).
  - Android Device Simulator (`2340x1080`): **45.5 FPS** (`274 frames / 6.02s`).
- **EditMode & Console cuối:** `run_tests` (`Blackwood.Tests`, `EditMode`): `ResultState: Passed` (`total: 165`, `passed: 165`, `failed: 0`, `skipped: 0`, `3.79 s`), `read_console`: `0` lỗi.

---

## 2. Sửa lỗi kỹ thuật thực hiện trong vòng F
1. `Assets/BlackwoodManor/Scripts/Debug/BlackwoodAutoWalker.cs`: đổi vòng lặp `CharacterController.Move` sang `Time.fixedDeltaTime` + `WaitForFixedUpdate()` với lực bám đất `-2f` (khi grounded) / `-9.8f` (trên không), khắc phục triệt để tình trạng khựng ở dốc `SouthGate_Ramp` khi chạy ở FPS cao trên bản build Windows.
2. `Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs`: đồng bộ tốc độ `WALK` (`4.8f`), giãn cách quét mở cửa (`1.5s`) và ghi chi tiết `BlackwoodAutoWalker.Log` vào file `.done` cho Client 2.
3. `Assets/BlackwoodManor/Editor/BlackwoodM0Playtest.cs`:
   - Sửa cơ chế mở cửa tự động trong Co-op (`OpenNearbyUnlockedDoorsCoop`): kiểm tra `Physics.RaycastAll` tránh xuyên tường và thêm global cooldown `0.9s` để hai cánh `linkedDoor` (`Villa1_Door_B_2` / `Villa1_Door_B (1)`) không đóng/mở ngược nhau trong cửa sổ RPC.
   - Bổ sung phục hồi/làm chói Bà Peake ở Step 17–21 khi Client 2 di chuyển tới Bếp giải thoát Ollie.
   - Bổ sung `StartF_AndroidSmoke()` kiểm chứng flow Android Device Simulator (Menu → Ván mới → Slot 2 → Alex → nhặt Túi đất mộ → kiểm tra `YoloDetector` → ngủ sang Ngày 2 → đo FPS → mở Lịch → chụp HUD & Lịch).
4. **Hồ sơ bản dựng & môi trường AI:**
   - PC Client dùng trong Co-op test: `Builds/Windows/Blackwood.exe` (`build_report.txt`: `Succeeded | 1187761861 bytes | 248.9 s | errors=0`).
   - Linux Server trong Docker (`Docker/docker-compose.yml`): `Builds/Server/BlackwoodServer.x86_64` (`build_report.txt`: `Succeeded | 177798441 bytes | 45.3 s | errors=0`).
   - Android APK mới: `Builds/Android/Blackwood.apk` (`966,835,484` bytes; `build_report.txt`: `Succeeded | 3372936394 bytes | 1029.5 s | errors=0`).
   - **Ống kính AI trên Android (`BW_YOLO_320`):** `YoloDetector` (`Scripts/AI/Vision/YoloDetector.cs`) tải `config.androidModel` (`BW_YOLO_320.onnx`, `BackendType.CPU`) khi chạy trên `RuntimePlatform.Android`; trong smoke trên Device Simulator (`active=True`, `samples=50`, `64.5 ms`), `YoloDetector` hoạt động không lỗi Console/runtime.

---

## 3. Ảnh chụp & Gói nộp (`Builds/Submit/`, không commit)
### Bộ ảnh tại `Temp/Blackwood/f/` (đã mở kiểm tra bằng mắt):
- `Temp/Blackwood/f/f_win_end.png` (`119,220` bytes): màn hình **SIÊU THOÁT** (`Thời gian chơi: 00:05:12 · Đã giải thoát 2/2 em`).
- `Temp/Blackwood/f/f_lose_end.png` (`120,025` bytes): màn hình **BÌNH MINH KHÔNG ĐẾN** (`Đã giải thoát 1/2 em`).
- `Temp/Blackwood/f/f_caught.png` (`248,960` bytes): màn hình chết khi bị Bà Peake bắt Đêm 1 trước khi bấm Hồi sinh.
- `Temp/Blackwood/f/f_ml_lens.png` (`1,867,893` bytes): Alex cầm Ống kính AI (ô 3) bắt khung đỏ Bà Peake (`conf=0.87`).
- `Temp/Blackwood/f/f_coop_two_views.png` (`4,100,521` bytes, `3840x1080`): ghép song song góc nhìn Editor (Vy thấy Alex cầm đèn pin) và `Blackwood.exe` (Alex thấy Vy trong Nhà Hale + khung livestream).
- `Temp/Blackwood/f/f_llm_coop.png` (`2,069,922` bytes): phụ đề tiếng Việt thật từ Docker Ollama `qwen2.5:1.5b` (`"Tôi sợ nước và sợ Lord."`) khi Ollie ở trạng thái `NhanRa` trong Bếp co-op.
- `Temp/Blackwood/f/f_android_sim.png` (`1,825,874` bytes): ghép HUD cảm ứng `2340x1080` (`BW_MobileControls` Ngày 2) và cửa sổ `CUỐN LỊCH BÚT SÁP (NHÀ HALE)` trên Device Simulator.

### Thành phần gói nộp `Builds/Submit/`:
| Tệp | Kích thước (bytes) | Ghi chú |
|---|---:|---|
| `Builds/Submit/Blackwood-Windows.zip` | `1,047,708,586` | Đóng gói `Blackwood.exe`, `Blackwood_Data`, `D3D12`, `MonoBleedingEdge`, `DirectML.dll`, `UnityPlayer.dll`, `UnityCrashHandler64.exe` |
| `Builds/Submit/Blackwood.apk` | `966,835,484` | Bản APK arm64 mới build |
| `Builds/Submit/HOW_TO_RUN.md` | `3,969` | Hướng dẫn chạy `.exe`, cài `.apk`, bật Docker Compose và nhập IP vào phòng Co-op |
| `Builds/Submit/Screenshots/` | 7 tệp PNG | `f_win_end.png`, `f_lose_end.png`, `f_coop_two_views.png`, `f_android_sim.png`, `f_llm_coop.png`, `f_caught.png`, `f_ml_lens.png` |

---

## 4. Khôi phục môi trường sạch
- Đã chạy `reg export` trước test và `reg import` khôi phục cả Editor prefs (`Temp/Blackwood/f/prefs-before.reg`) lẫn Windows Player prefs (`Temp/Blackwood/f/player-prefs-before.reg`).
- Đã khôi phục save slot 2 từ `Temp/Blackwood/f/khoahon_save_2.json.bak` (`2,865` bytes).
- Đã hoàn nguyên các font SDF mới bị Unity ghi khi chạy (`BeVietnamPro-SemiBold SDF.asset`, `NotoSerif-Bold SDF.asset`) về trạng thái sạch trước vòng F, đóng `SimulatorWindow`, thoát PlayMode (`BW_Main.unity` không dirty), dừng Docker Compose sạch sẽ.
- Chạy lại `run_tests` (`Blackwood.Tests` EditMode): **Passed (165/165, Failed = 0)** và `read_console`: **0 lỗi**.

---

## Hướng dẫn chơi thử cho người dùng

### A. Chơi đơn trên Windows
1. Giải nén `Builds/Submit/Blackwood-Windows.zip` vào một thư mục riêng và mở `Blackwood.exe`.
2. Chọn **Chơi mới** → chọn ô lưu (khuyên dùng **Ô 2** nếu muốn giữ dữ liệu thử nghiệm riêng) → chọn **Evelyn** (có Máy ghi âm + Sơ đồ trinh thám phím `M`) hoặc **Alex** (có Livestream + Ống kính AI ô `3`).
3. **Ban ngày (an toàn):** thu thập manh mối và vật gọi hồn/di vật/nguyện vọng cho **Ollie** (tầng trệt: Vali Foyer, Bức vẽ Bàn ăn, Nhật ký Bàn ăn, Thuyền gỗ dưới Bể nước Bếp, Sổ nhận nuôi Phòng làm việc) và ngày 2 cho **Toby** (Hầm Nhà Hale, Đoạn hầm sập, Phòng Tám Người, Phòng Trẻ Em tầng 2). Bấm giường Nhà Hale (`E`) để ngủ sang đêm.
4. **Ban đêm:** tìm đốm sáng (Ollie ở Bếp từ Đêm 1; Toby ở Đoạn hầm sập từ Đêm 2) → nhấn `E` gọi tên → dùng vật gọi hồn (`E`) để em bình tĩnh → trao di vật (`E`) → hoàn thành nguyện vọng trước bình minh Đêm 2.
5. **Đối phó Bà Peake & chế độ AI:** đi bộ tránh gây ồn, soi đèn pin vào mặt bà để làm chói hoặc trốn vào tủ/gầm giường (`E` + giữ `Space`). Vào **Cài đặt > Hiển thị > Bà Peake** để bật/tắt chế độ **Học máy (AI)**; dùng **Q** sau khi gọi tên linh hồn để hỏi chuyện qua LLM (Ollama).

### B. Chơi Co-op 2 người qua Docker & Ollama LLM
1. Mở Docker Desktop, tại thư mục gốc dự án chạy:
   ```powershell
   docker compose -f Docker/docker-compose.yml up -d --build
   docker compose -f Docker/docker-compose.yml ps
   ```
   Chờ `game-server` chuyển sang `(healthy)` và `ollama` sẵn sàng model `qwen2.5:1.5b`.
2. Mở 2 bản `Blackwood.exe` (cùng máy hoặc 2 máy trong LAN). Ở Menu chính, cả hai chọn **Chơi cùng bạn**.
3. Nhập IP máy chạy Docker (`127.0.0.1` nếu chạy trên cùng máy, hoặc IPv4 LAN từ `ipconfig` nếu chơi qua mạng nội bộ, cổng mặc định UDP `7777`) rồi bấm **Vào phòng**.
4. Người vào trước vào vai **Evelyn**, người thứ hai vào vai **Alex**. Muốn ngủ chuyển ngày/đêm cần cả hai cùng bấm giường Nhà Hale; khi gọi tên linh hồn có thể bấm `Q` để cả hai xem câu trả lời AI của linh hồn.

### C. Chơi trên Android
1. Cài `Builds/Submit/Blackwood.apk` lên máy Android (`adb install -r Builds/Submit/Blackwood.apk` hoặc mở trực tiếp file `.apk`).
2. Xoay ngang màn hình: dùng cần gạt trái để di chuyển, vuốt nửa phải để xoay góc nhìn và các nút chạm **Tương tác / Đèn / Chạy / Nín thở / Đổi đồ / Sổ tay / Lịch** bên phải.

