# R9 — Chơi thử tự động từ đầu tới cuối (thắng + thua), sửa mọi chỗ kẹt, soát lỗi vặt

Người lập: Claude Opus 5.5 (viết sẵn 2026-12-03) · Người làm: **Gemini 4 Neon High** · Chạy **sau khi R8 đã commit**.
Đầu vào: báo cáo + bản chấm R5a…R8, `LESSONS.md`. Công cụ: `BlackwoodM0Playtest`, `BlackwoodAutoWalker`, `BlackwoodAudit.Run()`.

## Việc
1. **Chơi thử trọn vẹn bằng đường đi thật** (không dịch chuyển tức thời trừ khi ghi rõ lý do): `BlackwoodM0Playtest.StartFull(bool win)` trên **slot 2**, bắt đầu từ **menu chính → Ván mới** (bản B):
   - Thắng: ngày 1 manh mối + đồ Ollie → đêm 1 giải thoát Ollie → ngủ → ngày 2 đồ Toby (hầm sập, Phòng Trẻ Em) → đêm 2 giải thoát Toby (hộp nhạc, viên bi, bản đồ → đồng hồ) → Siêu Thoát → credits → menu ⇒ `PLAYTEST FULL WIN`.
   - Thua: ngày 1 + đêm 1 như trên → ngày 2 + đêm 2 bỏ Toby → bình minh ⇒ Bình minh không đến → credits → menu ⇒ `PLAYTEST FULL LOSE`.
   - Đi bộ bằng `BlackwoodAutoWalker` giữa các điểm (giường → bể Bếp → Phòng Ăn → hầm sập → tầng 2…); được tăng `Time.timeScale` tối đa ×4 khi chờ thời gian trôi. Ghi mỗi chặng (từ → tới, giây, kẹt hay không) vào `Temp/Blackwood/full_playtest_report.txt`.
   - Ít nhất một lần **bị Bà Peake bắt thật** (đứng ở đường tuần tra ban đêm, không gọi thẳng `KillRoutine`) → hồi sinh ở giường, mất 2 giờ, chơi tiếp được.
2. **Sửa mọi chỗ kẹt** tìm thấy (kẹt đường đi, tương tác không hiện, mục tiêu sai, đốm sáng không hiện, HUD sai, chữ tràn). Mỗi sửa: file:line + vì sao. Không đổi logic AI của Bà Peake ngoài waypoint/tốc độ trong cấu hình bản B; không sửa `GhostAI.cs`.
3. `BlackwoodAudit.Run()` (khóa chữ + vật lơ lửng/lún) — sửa các lỗi thuộc vùng bản B (Nhà Hale, Bếp, Phòng Ăn, hầm sập, tầng 2 Phòng Trẻ Em/đồng hồ); liệt kê lỗi ngoài vùng nhưng không sửa.
4. **Hiệu năng:** đo FPS trung bình 10 s ở 3 chỗ (Bếp ban đêm có đốm sáng, hầm sập đêm 2, sân nhìn về dinh thự) ở 1920×1080; ghi vào báo cáo. Dưới 30 FPS thì nêu nguyên nhân khả dĩ (đèn/bóng đổ — xem `ShadowBudget`) và chỉ sửa nếu thay đổi nhỏ, an toàn.
5. **Không hồi quy chế độ cũ:** từ menu chính mở Cài đặt, Thông tin (credits), thoát về menu — không lỗi. Không chạm slot 0/1.
6. Cập nhật mục tiêu/chữ hướng dẫn nếu playtest cho thấy người chơi không biết đi đâu (chữ trong `BW_TextTable`).

## Kiểm tra (Play, slot 2, không `GameFlow.Set` từ code test; sao lưu/khôi phục PlayerPrefs bằng `reg export`/`reg import`)
- Ảnh `Temp/Blackwood/r9/`: `r9_start.png` (vừa vào game cạnh giường), `r9_caught.png` (khoảnh khắc bị bắt hoặc màn chết thật), `r9_win_end.png` (màn chữ Siêu Thoát), `r9_lose_end.png` (màn chữ thua), `r9_fps_kitchen.png` (Bếp ban đêm, có bộ đếm FPS hoặc ghi số trong báo cáo).
- `full_playtest_report.txt` có cả `PLAYTEST FULL WIN` và `PLAYTEST FULL LOSE`, không chặng nào "kẹt".
- EditMode `Blackwood.Tests` Failed = 0; Console 0 lỗi (kể cả trong lúc chơi — liệt kê warning lặp lại nhiều lần nếu có).
- Báo cáo `R9_gemini_report.md` (bảng chặng, danh sách sửa, FPS, kết quả Audit); cổng `orch_gate.py check R9` PASS.
- Sau R9: **người dùng chơi thử (U2)**. Viết thêm cuối báo cáo một mục "Hướng dẫn chơi thử cho người dùng" (5–8 dòng: vào game thế nào, ngày 1 làm gì, ngày 2 làm gì, phím tắt).
