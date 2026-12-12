# N3 — Server multiplayer Linux headless trong Docker

Người lập: Claude Opus 5.5 (viết sẵn 2026-12-03) · Người làm: **Gemini 4 Neon Medium** · Chạy sau N2 đã commit.
**Điều kiện:** người dùng đã cài module "Linux Dedicated Server Build Support" cho Unity 6000.3.21f1 (Unity Hub). Nếu chưa có: dừng ngay, ghi vào báo cáo, không tìm cách khác.
Đầu vào: `ROADMAP_REQ.md`, `N2_gemini_report.md`, file viết sẵn trong `Docker/` (`Dockerfile.server`, `docker-compose.yml`, `README.md`).

## Việc
0. Module Linux Dedicated Server **đã được người dùng cài** (2026-12-03, thư mục `PlaybackEngines/LinuxStandaloneSupport` có). Kiểm bằng `BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneLinux64)`. Nếu `false` (Editor mở trước khi cài nên chưa nhận): dừng Play, lưu `BW_Main`, gọi `EditorApplication.OpenProject(System.IO.Directory.GetCurrentDirectory())` để Unity tự khởi động lại, chờ Unity MCP kết nối lại (thử lại mỗi 30 s, tối đa 10 phút), kiểm lại. Vẫn `false` thì dừng và ghi rõ.
1. Khởi động server không giao diện: khi chạy với `-batchmode -nographics` hoặc build Dedicated Server (`UNITY_SERVER`), bỏ qua menu → `NetworkManager.StartServer()` ở cổng từ biến môi trường `BW_PORT` (mặc định 7777), tự vào bản B với cấu hình `BW_StoryCampaign_B`; ghi log `SERVER READY port=7777`. Code ở `Scripts/Net/` (vd. `ServerBootstrap.cs`).
2. Tắt thứ vô ích trên server: âm thanh, hậu kỳ, UI (giữ NavMesh, vật lý, logic).
3. Công cụ build `Editor/BlackwoodBuildTools.cs`: menu + hàm tĩnh `BuildLinuxServer()` → `Builds/Server/BlackwoodServer.x86_64` (Dedicated Server subtarget), `BuildWindows()` → `Builds/Windows/Blackwood.exe`. Danh sách scene lấy từ Build Settings hiện có. Gọi được bằng `-executeMethod`.
4. Build server, rồi `docker compose -f Docker/docker-compose.yml up -d --build game-server`; kiểm `docker logs` có `SERVER READY`. Sửa `Docker/*` nếu cần (đường dẫn, quyền chạy) — ghi rõ thay đổi.
5. Build Windows client; mở client → sảnh → "Vào phòng" `127.0.0.1` → vào game qua server Docker. Hai client (2 bản exe, hoặc exe + Editor) cùng vào, thấy nhau, Bà Peake di chuyển.
6. Cập nhật `Docker/README.md`: lệnh build, chạy, xem log, dừng, đổi cổng, chơi qua LAN (IP máy chủ).

## Kiểm tra
- Ảnh `Temp/Blackwood/n3/`: `n3_docker_logs.png` (chụp màn hình terminal/Docker Desktop có `SERVER READY`, hoặc ghi log nguyên văn vào báo cáo và chụp client), `n3_client_connected.png` (client vào game qua server Docker), `n3_two_clients.png`.
- Báo cáo có nguyên văn dòng `SERVER READY`, lệnh `docker compose` đã chạy, kích thước image.
- EditMode Failed = 0; Console 0 lỗi. `Builds/` không commit.
- Báo cáo `N3_gemini_report.md`; cổng `orch_gate.py check N3` PASS.
