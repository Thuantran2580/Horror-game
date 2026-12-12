# R6 — Bản chấm độc lập

Người chấm: Sonnet 5.5 (subagent Claude Code, đọc diff) + Opus 5.5 (xem 6 ảnh).

## Ảnh (Opus)
- `r6_tunnel`: đoạn hầm sập ban ngày, bàn tay xương + viên bi, xẻng, tấm ván có bản đồ phấn; HUD "NGÀY 2/2 · Sáng", lượt chung 3/3 ở dòng đầu.
- `r6_calm`: đốm sáng vàng đất sát sàn, toast "hộp nhạc ru Toby nằm yên 40 giây", thoại "Bài hát của sơ…", prompt "[E] Đặt Viên bi đất nung cho Toby"; lượt chung 2/3.
- `r6_freed_hud`: đồng hồ lớn tầng 2 bừng sáng, thoại "Không tối nữa.", HUD Ollie + Toby "Đã giải thoát", mục tiêu "Mọi linh hồn đã sẵn sàng siêu thoát".
- Ghi chú: viên bi khá nhỏ trên màn hình (có prompt [E] nên vẫn tìm được).

## Code (Sonnet)
1. Đủ 6 việc: `StoryChildWisp` dùng chung (Ollie kế thừa, giữ API), chuỗi Toby đúng thứ tự, 4 manh mối (vẽ phấn chỉ ban đêm), 2 waypoint tầng 2 (kiểm NavMesh), 3 điểm R5b đã sửa.
2. Không soft-lock: đồ nguyện vọng/di vật không bị tiêu, `TryCompleteWish` chặn sai thứ tự, trạng thái lưu qua JSON hiện có.
3. Không mất gì riêng của Ollie.
4. Khoá chữ Toby đủ; không glyph cấm.
5. Không đụng FlashlightItem/PlayerArmIK/GhostAI/GameFlow.Set (dòng HidingSpot tắt đèn pin là thay đổi cũ, không thuộc R6).
- Không chặn: `counterCalmUntil` lưu theo `Time.time` tuyệt đối → sau khi nạp save, thời gian nằm yên có thể sai (có từ trước, không kẹt) → đưa vào F/R10.

KẾT LUẬN: ĐẠT
