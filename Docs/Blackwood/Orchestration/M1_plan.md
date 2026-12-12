# M1 — Bản Android chơi được (cảm ứng, đồ hoạ mobile) + kết nối co-op

Người lập: Claude Opus 5.5 (viết sẵn 2026-12-03) · Người làm: **Gemini 4 Neon High** · Chạy sau N3 đã commit.
Đầu vào: `ROADMAP_REQ.md`, `N3_gemini_report.md`, `LESSONS.md`.

## Quyết định đã chốt
- Chỉ Android (iOS cần máy Mac — không làm). Không đổi render pipeline (đã là URP), không đổi Input System backend.
- PC giữ nguyên cảm giác chơi; mọi thứ cảm ứng chỉ bật trên Android/khi có màn cảm ứng (`Application.isMobilePlatform` hoặc Device Simulator).

## Việc
1. Kiểm Android SDK/NDK/OpenJDK của Unity (Preferences > External Tools). Thiếu thì dừng, ghi rõ người dùng cần cài gì qua Unity Hub.
2. **Điều khiển cảm ứng** (`Scripts/Mobile/`): cần điều khiển trái (đi), vuốt nửa phải (nhìn), nút: Tương tác (E), Đèn pin, Đổi đồ, Chạy, Nín thở/Nấp, Tạm dừng, Sổ tay/Lịch. Dùng Input System On-Screen Stick/Button nối vào action có sẵn; nếu `PlayerController` đọc phím trực tiếp, thêm lớp đầu vào ảo **không** sửa đèn pin/IK. Nút theo phong cách `UIKit`, đủ to (≥ 120 px ở 1080p), ẩn khi mở menu/lịch.
3. **Đồ hoạ mobile:** tạo URP asset/Quality level "Mobile" (bóng ít, tầm nhìn ngắn, tắt hậu kỳ nặng, độ phân giải render 0.7) tự chọn trên Android; giữ PC như cũ. Mục tiêu ≥ 30 FPS trên máy tầm trung (ghi FPS đo được trong Device Simulator / Profiler nếu không có máy thật).
4. **UI co giãn:** CanvasScaler theo màn 16:9/20:9, vùng an toàn (safe area) tai thỏ; chữ ≥ 18 px quy đổi.
5. Sảnh co-op trên Android: ô nhập IP có bàn phím ảo; vào được server Docker qua LAN.
6. Build `Builds/Android/Blackwood.apk` qua `BlackwoodBuildTools.BuildAndroid()` (thêm vào công cụ của N3); ghi kích thước APK. Có điện thoại thì `adb install` và chụp màn hình máy; không có thì Device Simulator.

## Kiểm tra
- Ảnh `Temp/Blackwood/m1/`: `m1_touch_hud.png` (Device Simulator, nút cảm ứng + HUD không đè nhau), `m1_mobile_quality.png` (cảnh đêm ở chất lượng Mobile), `m1_lobby_android.png`, `m1_pc_unchanged.png` (PC không có nút cảm ứng).
- Báo cáo có dòng `ANDROID BUILD OK` + kích thước APK, FPS đo được, cách đo.
- Chế độ một người PC: `PLAYTEST OLLIE FREED` vẫn in. EditMode Failed = 0; Console 0 lỗi.
- Báo cáo `M1_gemini_report.md`; cổng `orch_gate.py check M1` PASS.
