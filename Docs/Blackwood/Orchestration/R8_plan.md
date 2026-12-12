# R8 — Hai kết thúc bản B (Siêu Thoát / Bình minh không đến) + danh sách người làm

Người lập: Claude Opus 5.5 (viết sẵn 2026-12-03) · Người làm: **Gemini 4 Neon Medium** · Chạy **sau khi R7 đã commit**.
Đầu vào: `R7_gemini_report.md` (sự kiện `StoryEvents.CampaignEnded(bool won)`), `LESSONS.md`.
Code có sẵn: `Scripts/Narrative/EndingDirector.cs` (enum `EndingId` — **chỉ thêm giá trị ở cuối**; `Play(id)` → cờ, thành tích, `CutsceneHook`, màn chữ `end.N.title/body`, thống kê, `SaveSystem.Delete()` rồi về menu), `Scripts/UI/MainMenuController.cs` (`RollCredits`, khóa `ui.credits_body`, `ui.credits_more`).

## Việc
1. Thêm `EndingId.PlanBFreed = 3`, `EndingId.PlanBDawnLost = 4` ở **cuối** enum; mở rộng `EndingKeys` tương ứng ("end.b_free", "end.b_lost"); thêm chữ `end.b_free.title/body`, `end.b_lost.title/body` vào `BW_TextTable` (vi+en). Gợi ý nội dung (viết lại cho hay, ngắn, tiếng Việt đủ dấu):
   - **SIÊU THOÁT** — Ollie nghe thấy biển, Toby báo được cho anh Henry; hai đốm sáng tan vào bình minh, dinh thự lặng tiếng khóc; bà Peake mất chỗ bám.
   - **BÌNH MINH KHÔNG ĐẾN** — trời sáng nhưng Nhà Hale vẫn tối; tiếng khóc trẻ con còn đó; bà Peake vẫn chờ người kế tiếp.
2. Nối `StoryEvents.CampaignEnded(won)` → `EndingDirector.Play(won ? PlanBFreed : PlanBDawnLost)` (chỉ ở bản B, chỉ 1 lần).
3. **Cảnh ngắn trước màn chữ** qua `CutsceneHook` (≤ 12 s, không cần Timeline): Siêu Thoát — camera đứng yên ở Nhà Hale/sân, hai đốm sáng (xanh lam + vàng đất) bay lên và tan, ánh sáng ấm dần, có âm thanh nếu có clip sẵn (`BlackwoodAudioSynth.Load`). Thua — màn trời sáng xám, đèn trong nhà tắt dần, tiếng khóc xa, bóng bà Peake ở cuối hành lang (dùng model bà có sẵn, không đổi AI). Có cổng an toàn: cảnh lỗi thì vẫn hiện màn chữ (đã có `Guard` 90 s — hạ còn 20 s cho bản B).
4. **Danh sách người làm sau màn chữ:** tách phần cuộn của `RollCredits` thành hàm dùng chung (vd. `UI/CreditsRoll.cs`), gọi sau màn chữ của cả hai kết thúc, phím bất kỳ để bỏ qua, rồi về menu chính. Nội dung lấy khóa mới `ui.credits_b` (vi+en) — dựa trên `ui.credits_body`, thêm dòng "Phiên bản ngắn — 2 ngày, Ollie & Toby".
5. `EndingDirector` cho bản B: thống kê thêm "Đã giải thoát X/2 em" (khóa mới). `SaveSystem.Delete()` chỉ xóa slot đang chơi — kiểm tra đó là slot 2 khi test.
6. `BlackwoodM0Playtest`: `StartEnding(bool won)` trên slot 2 — đường thắng: giải thoát Ollie + Toby (tái dùng đường R6, có thể bắt đầu từ save ngày 2) ⇒ in `PLAYTEST ENDING FREED` khi màn chữ Siêu Thoát hiện; đường thua: tái dùng `StartTwoDays` R7 ⇒ `PLAYTEST ENDING LOST`; cả hai chờ credits rồi về menu chính ⇒ in `PLAYTEST BACK TO MENU`.
7. **PlayerPrefs:** trước khi chạy tới kết thúc phải `reg export "HKCU\Software\Unity\UnityEditor\DefaultCompany\Blackwood Manor" Temp\Blackwood\prefs_backup.reg /y`, xong thì `reg import` lại; ghi lệnh và kết quả vào báo cáo (có chữ `reg export`).
8. EditMode test: enum giữ giá trị cũ (Release=0, NewMaster=1, Coward=2), khóa chữ mới đủ vi+en, ánh xạ won→PlanBFreed / lost→PlanBDawnLost.

## Kiểm tra (Play, slot 2, không `GameFlow.Set` từ code test)
- Ảnh `Temp/Blackwood/r8/`: `r8_freed_scene.png` (hai đốm sáng bay lên), `r8_freed_title.png` (màn chữ SIÊU THOÁT + thống kê), `r8_lost_scene.png`, `r8_lost_title.png`, `r8_credits.png` (đang cuộn), `r8_menu_after.png` (đã về menu chính).
- Tự mở từng ảnh: chữ tiếng Việt đủ dấu, không tràn, không ô vuông.
- EditMode `Blackwood.Tests` Failed = 0; Console 0 lỗi; hoàn tác font SDF; đã `reg import` PlayerPrefs.
- Báo cáo `R8_gemini_report.md`; cổng `orch_gate.py check R8` PASS.
