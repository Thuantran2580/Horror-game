# R6 — Toby trọn vẹn tới giải thoát (đêm 2) + dọn 3 điểm của R5b

Người lập: Claude Opus 5.5 · Người làm: **Gemini 4 Neon High** · Ngày: 2026-12-03
Đầu vào: `R3a_gemini_report.md` (mục #11, #18, bảng tái dùng, rủi ro #1 và #4), `R5b_gemini_report.md`, `R5b_review.md`, `LESSONS.md`, dữ liệu `Data/Story/Children/Child_toby.asset` (chỉ đọc).

## Quyết định đã chốt (không bàn lại)
- **Bà Peake KHÔNG xuống tầng hầm** trong bản B: không làm NavMesh hầm. Bà tuần tra tầng trệt như cũ, **thêm 2 waypoint tầng 2** (hành lang trước Phòng Trẻ Em và trước đồng hồ lớn) để việc lấy hộp nhạc / trả bản đồ ban đêm vẫn có nguy hiểm. Kiểm tra waypoint tầng 2 nằm trên NavMesh (`NavMesh.SamplePosition` ≤ 0.5 m) — nếu không, bỏ waypoint đó và ghi rõ trong báo cáo.
- **Nguyện vọng Toby trả ở đồng hồ lớn tầng 2** (`V11_GrandfatherClock`), không cần Henry (`requireNextChildForWish=false` đã có).
- Lượt vật gọi hồn là **lượt chung mỗi đêm** (giữ logic).

## Việc
1. **Tổng quát đốm sáng, không làm hỏng Ollie:** tách phần dùng chung của `M0OllieWisp` thành component dùng cho nhiều em (vd. `StoryChildWisp` với tham số: khóa em, màu, vị trí, vật gọi hồn, di vật, vật nguyện vọng, điểm trả nguyện vọng). Ollie phải chạy y như cũ — `BlackwoodM0Playtest` vẫn in `PLAYTEST OLLIE FREED`.
2. **Toby (dựng trong `BlackwoodM0Builder` + áp lên `BW_Main` đang mở bằng công cụ hẹp, không chạy converter):**
   - Đốm sáng vàng đất, sát sàn, ở đoạn hầm sập `V11_TunnelCollapse` (~(93.30, -2.94, -93.10)); chỉ hiện ban đêm; tiếng khóc/cào đất khẽ nếu có clip sẵn (không bắt buộc).
   - Di vật **Viên bi đất nung** = model `BW_ClayMarble` đặt trong lòng bàn tay `V11_SkeletonHand`; nhặt được bất kỳ lúc nào.
   - Vật gọi hồn **Hộp nhạc gỗ** = `V11_MusicBox` (Phòng Trẻ Em tầng 2): nhặt được; ban đêm dùng cạnh đốm sáng Toby → em nằm yên **40 s** (theo `BW_StoryCampaign_B`), có nhạc nếu có clip sẵn, trừ 1 lượt chung.
   - Vật nguyện vọng **Bản đồ phấn** = model `BW_ChalkMap` trên tấm ván `V11_TunnelBoards`; nhặt được.
   - 4 manh mối của Toby theo `Child_toby.asset` (nhật ký 21/12 ở hầm Nhà Hale, xẻng gỗ `V11_ToyShovel`, bản nhạc ru ở Phòng Tám Người, hình phấn trên vách — chỉ ban đêm). Tái dùng `M0ClueInteractable` hoặc bản tổng quát của nó. Nếu một vị trí không đi tới được, đặt manh mối ở điểm gần nhất đi được và ghi rõ.
   - Chuỗi: gọi tên Toby (cần đã đọc đủ manh mối như Ollie) → mở hộp nhạc (40 s) → đặt viên bi → nhận nhiệm vụ nguyện vọng → mang bản đồ phấn đặt vào đồng hồ lớn tầng 2 ⇒ `TryCompleteWish` ⇒ **Toby giải thoát**, hiệu ứng ≥ 2 s (tại đồng hồ hoặc đốm sáng), toast/thoại từ `BW_TextTable` (dùng câu thoại trong `Child_toby.asset`).
   - Kiểm tra bằng `BlackwoodAutoWalker` rằng người chơi đi bộ được: giường Nhà Hale → đoạn hầm sập, và tầng trệt → Phòng Trẻ Em / đồng hồ tầng 2. Ghi lộ trình + kết quả vào báo cáo.
3. **Dọn 3 điểm R5b:** (a) đốm sáng (Ollie và Toby) bỏ qua `Update/Interact` khi `!GameFlow.IsPlaying`; (b) bỏ toast "Hoàn thành mạch M0" ở nhánh thất bại — thay bằng câu hướng dẫn từ TextTable; (c) HUD: số lượt vật gọi hồn chung hiện **một lần** ở dòng đầu (cạnh khung giờ, kèm biểu tượng túi), các hàng em chỉ còn tên + 5 chấm + trạng thái (vd. "Đã giải thoát" / biểu tượng đã có vật gọi hồn).
4. Mục tiêu (`ObjectiveTracker`) có khóa mới cho chuỗi Toby (ngày 2 chuẩn bị, đêm 2 các bước) — chữ trong `BW_TextTable` vi+en.
5. `BlackwoodM0Playtest`: thêm đường chạy Toby trên **slot 2** (được phép dùng API `StoryLoopState` để nhảy sang ngày 2 trong test, **không** `GameFlow.Set`), in `PLAYTEST TOBY FREED`; đường Ollie vẫn in `PLAYTEST OLLIE FREED`.
6. EditMode test: chuỗi Toby thuần (đủ manh mối → gọi tên → calm 40 s → di vật → nguyện vọng ở đồng hồ → freed, round-trip JSON) và khóa chữ mới.

## Kiểm tra (Play, slot 2, không `GameFlow.Set`)
- Ảnh 1920×1080 trong `Temp/Blackwood/r6/`: `r6_tunnel.png` (bàn tay xương + viên bi + bản đồ phấn, có đèn pin), `r6_musicbox.png` (hộp nhạc ở Phòng Trẻ Em), `r6_wisp_toby.png` (đốm sáng vàng đất ban đêm ở hầm), `r6_calm.png` (đang chơi nhạc, đốm sáng nằm yên), `r6_clock.png` (đặt bản đồ vào đồng hồ), `r6_freed_hud.png` (HUD: Ollie và Toby đều "Đã giải thoát", lượt chung ở dòng đầu).
- Tự mở từng ảnh, mô tả đúng cái thấy (không lún/lơ lửng, chữ không tràn).
- EditMode `Blackwood.Tests` Failed = 0; Console 0 lỗi sau khi dừng Play; `git checkout` font SDF nếu Unity tự ghi mà trước vòng chưa sửa (xem `git status` lúc bắt đầu).
- Báo cáo `R6_gemini_report.md`; cổng `orch_gate.py check R6` PASS. Sonnet chấm code + ảnh.
