# R5b — Vòng Ollie trọn vẹn tới giải thoát + nhập model B1

Người lập: Claude Opus 5.5 · Người làm: **Gemini 4 Neon High** · Ngày: 2026-12-02
Đầu vào: `R3a_gemini_report.md` (#12–#17), `R4_gemini_report.md`, `R5a_gemini_report.md`, `B1_gemini_report.md`, `LESSONS.md`.

## Việc
1. **Model B1:** thêm dòng `Spec` cho `M_BW_Terracotta` trong `BlackwoodPropTextures`; chạy `Blackwood/Build/2b. Import Blender Models`. Thay cụm hộp `M0_WoodenBoat` bằng `BW_WoodenBoat` (sửa trong `BlackwoodM0Builder` + áp lên `BW_Main` đang mở bằng công cụ hẹp, không chạy converter). Thuyền nằm **đáy bể**, nhìn thấy ban ngày khi nước rút, không lún/lơ lửng (đáy thuyền cách đáy bể ≤ 2 cm), dài 0.28–0.34 m.
2. **Chuỗi Ollie trong 1 ngày + 1 đêm theo cấu hình B:** ban ngày đọc 3 manh mối + nhặt túi đất (va li) + nhặt thuyền ở đáy bể + nhặt bức vẽ (gầm bàn Phòng Ăn); ban đêm đọc vết cào nắp bể → đến đốm sáng `[E] Gọi tên Ollie` (LacLoi → NhanRa) → rắc đất (bình tĩnh 30 s, trừ 1/3 lượt) → trao thuyền (CamOn) → trao bức vẽ ⇒ `TryCompleteWish` ⇒ **Ollie giải thoát** (`IsChildFreed("ollie")`). Có hiệu ứng giải thoát nhìn thấy được (đốm sáng bay lên/tan, ≥ 2 s) và toast/chữ từ TextTable. Đốm sáng không hiện lại sau khi giải thoát, kể cả sau khi nạp save.
3. Đốm sáng tắt khi Bà Peake < 7.5 m (đã có) — giữ nguyên.
4. Cập nhật `BlackwoodM0Playtest` để tự chạy hết chuỗi trên slot 2 và in `PLAYTEST OLLIE FREED` khi xong.

## Kiểm tra (Play, slot 2, không `GameFlow.Set`)
- `BlackwoodM0Playtest.Start()` qua hết, báo cáo `m0_playtest_report.txt` có `OLLIE FREED`.
- Ảnh `Temp/Blackwood/r5b/`: `r5b_boat_day.png` (thuyền thấy rõ trong bể cạn, đèn ban ngày, ≤ 1.5 m), `r5b_wisp_night.png` (đốm sáng trong Bếp ban đêm), `r5b_calm.png` (đốm sáng bình tĩnh sau rắc đất), `r5b_freed.png` (khoảnh khắc giải thoát), `r5b_hud.png` (HUD ghi Ollie đã giải thoát).
- EditMode `Blackwood.Tests` Failed = 0; Console 0 lỗi sau khi dừng Play.
- Báo cáo `R5b_gemini_report.md`; cổng `orch_gate.py check R5b` PASS. Sonnet chấm ảnh + cốt truyện. Sau R5b → R6 (U1 đã bỏ, người dùng chơi thử ở U2).
