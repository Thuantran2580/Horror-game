# R7 — Vòng 2 ngày chạy liền: chuyển ngày, lịch theo ngày, thua lúc bình minh sau đêm 2

Người lập: Claude Opus 5.5 (viết sẵn 2026-12-03) · Người làm: **Gemini 4 Neon Medium** · Chạy **sau khi R6 đã commit**.
Đầu vào: `R4_gemini_report.md` (API `StoryLoopState`), `R5a_gemini_report.md` (ngủ/hồi sinh/lưu), `R6_gemini_report.md` + `R6_review.md`, `LESSONS.md`.
Code chính: `Scripts/Story/StoryLoopModel.cs` (`AdvanceDawn`, `SleepAtBed`, `Tick`, `campaignLost`, `curseBroken`, `EvaluateCurseBroken`), `Scripts/Story/M0SliceController.cs` (`Update`, `SleepAndAdvance`, `OnPlayerDied`), `Data/Configs/BW_StoryCampaign_B.asset`.

## Luật bản B (chốt, không bàn lại)
- Ngày 1: Ollie. Ngày 2: Toby. Mỗi ngày: Sáng → … → Chập tối → Đêm (theo `BW_StoryCampaign_B`). Ngủ ở giường Nhà Hale: ban ngày → nhảy tới đêm; ban đêm → nhảy tới sáng hôm sau (có sẵn).
- **Đốm sáng của một em chỉ hiện từ đêm của ngày em đó trở đi** (Ollie từ đêm 1, Toby từ đêm 2). Em ngày trước chưa giải thoát thì vẫn hiện ở đêm sau. Đồ vật (di vật, vật gọi hồn, vật nguyện vọng, manh mối ban ngày) nhặt được từ ngày 1.
- Bình minh sau **đêm 2** mà chưa giải thoát hết ⇒ `campaignLost`. Giải thoát hết (bất kỳ lúc nào) ⇒ `curseBroken`.
- Khi `campaignLost` hoặc `curseBroken`: gameplay dừng (Bà Peake đứng yên/ẩn, không chết thêm, không tương tác), phát **một** sự kiện C# tĩnh `StoryEvents.CampaignEnded(bool won)` (tạo mới trong `Scripts/Story/StoryEvents.cs`) — R8 sẽ nối màn kết thúc vào đây. Ở R7 chỉ cần toast + thẻ chữ tạm.

## Việc
1. Thêm trường cấu hình "ngày mở" cho từng em trong `StoryCampaignConfig` (vd. `childUnlockDay`: ollie=1, toby=2) và ghi giá trị vào `BW_StoryCampaign_B.asset`; đốm sáng đọc trường này (không hardcode). Thêm hàm thuần `StoryLoopState.IsChildAvailableTonight(key)` có test.
2. **Thẻ chuyển ngày:** khi sang sáng ngày mới (ngủ hoặc hết đêm), hiện thẻ toàn màn mờ dần ~2,5 s: "NGÀY 2 / 2" + 1 dòng gợi ý (chữ trong `BW_TextTable` vi+en), dùng phong cách `UIKit`. Không chặn input quá 3 s.
3. Lịch (đã có từ UI1): đảm bảo ô ngày 1 có X sau khi sang ngày 2, ô "Hôm nay" đúng ngày, và mở được bằng phím L từ ngày 2 (`CalendarUnlocked`).
4. Sự kiện kết thúc chiến dịch (luật ở trên) + dừng gameplay + toast tạm; gọi đúng **một lần** kể cả khi nạp lại save đã kết thúc (save đã kết thúc ⇒ nạp xong phát sự kiện lại để R8 hiện màn kết).
5. Lưu/nạp giữa các ngày: lưu khi ngủ (có sẵn) — kiểm tra nạp save ngày 2 giữ: `currentDay=2`, Ollie đã giải thoát, đồ đã nhặt, lượt vật gọi hồn của đêm.
6. `BlackwoodM0Playtest`: thêm đường `StartTwoDays()` trên **slot 2**: ngày 1 (giải thoát Ollie bằng đường R5b) → ngủ tới sáng ngày 2 → thấy thẻ "NGÀY 2" → nạp lại save ngày 2 kiểm tra trạng thái → đêm 2 không làm gì cho Toby → chờ/đẩy tới bình minh (được dùng API `StoryLoopState`/tăng tốc thời gian trong test, không `GameFlow.Set`) ⇒ in `PLAYTEST TWO DAYS LOST` khi `campaignLost` và sự kiện bắn 1 lần. Giữ nguyên các dòng `PLAYTEST OLLIE FREED`, `PLAYTEST TOBY FREED`.
7. EditMode test: ngày mở của em, bình minh sau đêm 2 ⇒ lost, giải thoát hết trước đó ⇒ won (không lost), sự kiện bắn 1 lần, round-trip JSON ngày 2.

## Kiểm tra (Play, slot 2, không `GameFlow.Set`)
- Ảnh `Temp/Blackwood/r7/`: `r7_day2_card.png` (thẻ NGÀY 2/2), `r7_calendar_day2.png` (lịch: ô 1 có X, ô 2 "Hôm nay"), `r7_night1_no_toby.png` (đêm 1 ở đoạn hầm sập: không có đốm sáng Toby), `r7_night2_toby.png` (đêm 2: có đốm sáng Toby), `r7_dawn_lost.png` (bình minh sau đêm 2: toast/thẻ thua tạm, Bà Peake không còn đuổi).
- EditMode `Blackwood.Tests` Failed = 0; Console 0 lỗi sau khi dừng Play; hoàn tác font SDF Unity tự ghi.
- Báo cáo `R7_gemini_report.md` (có các dòng PLAYTEST đã in); cổng `orch_gate.py check R7` PASS.
