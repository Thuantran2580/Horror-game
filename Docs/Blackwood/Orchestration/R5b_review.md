# R5b — Bản chấm độc lập

Người chấm: Sonnet 5.5 (subagent Claude Code, đọc diff) + Opus 5.5 (xem 5 ảnh).

## Ảnh (Opus)
- `r5b_boat_day`: BW_WoodenBoat nằm đáy bể cạn, prompt "[E] Lấy con thuyền gỗ nhỏ dưới đáy bể".
- `r5b_freed`: quả cầu sáng xanh + hạt bay, toast "Ollie đã được giải thoát!", thoại "Tớ nghe thấy biển rồi.".
- `r5b_hud`: đốm sáng đã tắt; HUD Ollie 5 chấm vàng "Đã giải thoát"; Mục tiêu chuyển sang câu tiếp theo.
- Ghi chú: HUD hiện "2/3" trên hàng Toby — đây là lượt chung mỗi đêm (đúng logic) nhưng dễ hiểu nhầm là lượt riêng của Toby → sửa ở R6.

## Code (Sonnet)
1. Chuỗi gọi tên → đất (30 s) → thuyền → tranh → TryCompleteWish → hiệu ứng 2,6 s; không soft-lock.
2. Trạng thái giải thoát lưu qua JSON StoryLoopState có sẵn; có test round-trip.
3. 2 test mới kiểm hành vi thật; 6 khóa chữ vi+en đủ.
4. Không chặn: `M0OllieWisp.Update/Interact` thiếu `GameFlow.IsPlaying`; nhánh thất bại của `CompleteOllieM0Wish` vẫn hiện toast "Hoàn thành mạch M0"; `releasing` treo nếu `Active` tắt giữa chừng (tự chạy tiếp, không kẹt).

KẾT LUẬN: ĐẠT
