# UI1 — Bản chấm độc lập

Người chấm: Sonnet 5.5 (subagent Claude Code, chỉ đọc diff) + Opus 5.5 (xem 5 ảnh 1920×1080).

## Ảnh (Opus)
- `ui1_hud_day` / `ui1_hud_night`: khối HUD góc trên phải "NGÀY 1/2 · Sáng/Chập tối" + thanh khung giờ + hàng Ollie/Toby với 5 chấm giai đoạn và lượt vật gọi hồn 3/3; thẻ Mục tiêu theo bản B; đọc rõ trên nền sáng và tối, không tràn.
- `ui1_calendar`: tờ giấy sáp màu, 2 ô = TotalDays, dấu X sáp đỏ ở ngày đã qua, khung "ĐÊM CUỐI"; HUD/thanh đồ ẩn sau lịch.
- `ui1_death`: thẻ viền đỏ, "BẠN ĐÃ CHẾT", câu phụ, nút HỒI SINH / THOÁT GAME đủ dấu.
- `ui1_pause`: panel trái cùng phong cách, dòng ngày hiện tại.
- Còn lại (ngoài phạm vi): chỉ báo PIN góc dưới phải vẫn kiểu cũ.

## Code (Sonnet)
1. Logic gameplay không đổi (chỉ dựng UI + Push/PopOverlayHide).
2. 33 khóa T.Get mới đều có vi + en.
3. Không có glyph ▮■█●→□ trong chuỗi hiển thị.
4. Không chặn: `RefreshHud()` gán chuỗi mỗi frame — nên chỉ gán khi đổi.
5. Không đụng FlashlightItem / PlayerArmIK / GhostAI / GameFlow.Set.

KẾT LUẬN: ĐẠT
