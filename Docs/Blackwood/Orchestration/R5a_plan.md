# R5a — Luồng chơi bản B: Ván mới → mở đầu → Nhà Hale; chết/hồi sinh; lưu/nạp

Người lập: Claude Opus 5.5 · Người làm: **Gemini 4 Neon High** · Ngày: 2026-12-02
Đầu vào: `R3a_gemini_report.md` mục 1 (#1, #6, #9), `R4_gemini_report.md` (API cấu hình B), `LESSONS.md`.

## Việc
0. **Nối cấu hình B vào scene:** `M0SliceController.campaignConfig` (trường `[SerializeField]` có từ R4) hiện **chưa** được gán trong `BW_Main`. Thêm phép gán `BW_StoryCampaign_B.asset` vào `BlackwoodM0Builder` (để converter dựng lại vẫn giữ) **và** gán trên `BW_Main` đang mở bằng `SerializedObject` (không chạy lại toàn bộ builder/converter), kiểm `isPlaying == false`, rồi lưu `BW_Main`. Dùng API R4: `StoryLoopState.Create/Bind/ResetNewRun(StoryCampaignConfig, …)`, `HasCounter/AddCounter`, `HasCollected/MarkCollected`. Chuyển `M0SliceController.HasGraveSoil` sang đọc/ghi `Loop.ownedCounters` (nếu R4 chưa làm).
1. **Ván mới = bản B.** `MainMenuController`: nút Ván mới → chọn slot → chọn nhân vật → `Intro()` → vào game với `GameFlow.VerticalSliceM0 = true` và `M0SliceController` dùng `BW_StoryCampaign_B.asset`. Nút ẩn `ui.m0_slice` giữ cho test nhưng không ép Evelyn/slot 2 khi chơi thật. Người chơi bắt đầu **trong Nhà Hale cạnh giường** (`M0_HaleSleepBed` ≈ (96.5, 10.50, −61.5)), không phải sân trước — đặt bằng điểm spawn riêng của bản B, **không dời `SpawnPoint` gốc** nếu chế độ cũ còn dùng.
2. **Chết/hồi sinh:** khi bản B đang chạy, `DeathScreenManager` hồi sinh ở giường Nhà Hale; vẫn trừ 2 giờ qua `OnPlayerCaught`. Nút HỒI SINH/THOÁT dùng font `BeVietnamPro-SemiBold SDF` (bỏ LiberationSans). Không sửa `GhostAI.cs`.
3. **Lưu/nạp:** `ownedCounters`, `collectedIds` (R4) được lưu trong `m0StateJson`; `M0ClueInteractable` đọc lại trạng thái đã nhặt khi nạp (vật `hideAfterCollect` không hiện lại). HUD/mặt trời M0 khởi tạo idempotent, chạy đúng cả khi `Restore` đến sau `Start`.

## Kiểm tra (Play, slot 2, theo LESSONS — không `GameFlow.Set`)
- Từ menu bấm Ván mới (slot 2) → intro → ảnh `Temp/Blackwood/r5a/r5a_spawn.png` đứng trong Nhà Hale thấy giường.
- Để Bà Peake bắt (hoặc gọi `DeathScreenManager` đúng đường chết thật của game) → ảnh màn chết có chữ tiếng Việt đủ dấu `r5a_death.png` → Hồi sinh → ảnh `r5a_respawn.png` ở giường; ghi số giây bị trừ.
- Nhặt túi đất + bức vẽ → ngủ (lưu) → về menu → Tải slot 2 → kiểm `ownedCounters`, `collectedIds`, bức vẽ không hiện lại, HUD còn → ảnh `r5a_loaded.png`.
- Console 0 lỗi sau khi dừng Play; EditMode `Blackwood.Tests` Failed = 0.
- Báo cáo `R5a_gemini_report.md`, cổng `orch_gate.py check R5a` PASS. Sonnet chấm ảnh + luồng.
