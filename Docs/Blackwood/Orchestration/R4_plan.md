# R4 — Cấu hình bản B + logic thuần vào Unity (không đụng scene)

Người lập: Claude Opus 5.5 · Người làm: **Gemini 4 Neon High** (code mới) · Ngày: 2026-12-02
Đầu vào bắt buộc đọc: `R3a_gemini_report.md` (mục 1, 2, 3, 5), `L1_gemini_report.md` (mục 5), `ROADMAP_B.md`, `LESSONS.md`.
Chạy song song với luồng **B1** (Blender, không dùng Unity) — không đụng `Tools/Blender/*`.

## Phạm vi
Chỉ code + dữ liệu. **Không mở/sửa/lưu scene** (`BW_Main.unity` và mọi `.unity`), không vào Play, không chạy converter (lệnh 3), không chạy `BlackwoodM0Builder`. Việc nhìn bằng mắt để sang R5.

## Việc
1. **Đưa L1 vào Unity:** chuyển `BuildConfig`, `GameClock`, `CounterUses`, `ChildRelease`, `Outcome` từ `Tools/StoryLogic/` vào `Assets/BlackwoodManor/Scripts/Story/` (namespace `Blackwood.Story`, không `using UnityEngine`). Gỡ enum `DayPeriod` trùng (giữ **một** định nghĩa). Sau đó sửa `Tools/StoryLogic/StoryLogic.csproj` để **link** các file trong `Assets/` (`<Compile Include="..\..\Assets\...\X.cs" Link=...>`) và xóa bản sao trong `Tools/StoryLogic/` — `dotnet test Tools/StoryLogic.Tests` vẫn phải xanh.
2. **`StoryCampaignConfig`** (ScriptableObject, file `Scripts/Story/StoryCampaignConfig.cs`) + asset `Assets/BlackwoodManor/Data/Configs/BW_StoryCampaign_B.asset`: `storySpec` (tham chiếu `BW_StorySpec_v11.asset`), `totalDays = 2`, `activeChildKeys = [ollie, toby]`, `requireNextChildForWish = false`, thời gian bình tĩnh theo em (ollie 30 s, toby 40 s — lấy từ `Child_*.asset`, không gõ tay nếu asset có sẵn số). **Không sửa** `BW_StorySpec_v11.asset` (validator vẫn ép 5 ngày/5 em).
3. **`StoryLoopState`** đọc cấu hình: `TotalDays`, chỉ tạo tiến trình cho em đang bật, thua ở bình minh sau đêm `TotalDays`, `ownedCounters` (thay `M0SliceController.HasGraveSoil`), `collectedIds` (manh mối đã nhặt — để R5 lưu/nạp), giai đoạn 5 / `IsFreed`, tự đặt `curseBroken = true` khi mọi em đang bật đã giải thoát. Nguyện vọng hoàn thành khi mang vật tới đúng điểm, không đòi em kế tiếp nếu `requireNextChildForWish = false`. Không có config ⇒ hành vi cũ (5 ngày, 5 em) — test cũ phải giữ xanh.
4. **Bỏ số 5 cứng** trong `M0SliceController` (HUD `/5`, toast "5 đêm", "5 ô", lịch `i < 5`, `i == 4`), `M0CalendarInteractable` (prompt). Chữ hiển thị đặt trong ScriptableObject chữ có sẵn (`BW_TextTable` hoặc trường chữ của config) — không hardcode câu mới trong `.cs`. Lịch vẽ theo `TotalDays` ô.
5. **Sửa lỗi nhảy cóc gọi tên:** `M0ClueInteractable` chỉ đặt `knowsRealName = true`, không tự nâng `stage = NhanRa` (bước `[E] Gọi tên Ollie` ở đốm sáng phải còn ý nghĩa).
6. **Test EditMode** (`Assets/BlackwoodManor/Tests/Editor/`, namespace `Blackwood.Tests`): chép test L1 vào + test mới cho cấu hình B (2 ngày, 2 em, thua sau đêm 2, thắng khi cả 2 giải thoát trong đêm 2, cấu hình rỗng ⇒ 5 ngày). Chạy MCP `run_tests` mode `EditMode`, `group_names: ["Blackwood.Tests"]` — **trước khi sửa** (ghi số mốc, R3a đếm 72) và **sau khi sửa**. Dán cả hai kết quả (Passed/Failed/Total) vào báo cáo.

## Tiêu chí nghiệm thu
- 0 lỗi biên dịch trong Console sau khi xong (`read_console`); đã `git checkout` font SDF nếu Unity tự ghi (xem LESSONS).
- `run_tests` EditMode: Failed = 0; Total ≥ mốc trước + số test mới.
- `dotnet test Tools/StoryLogic.Tests`: Failed = 0, dùng file link từ `Assets/`.
- `git diff` không có `.unity`, không có `BW_StorySpec_v11.asset`.
- Báo cáo `Docs/Blackwood/Orchestration/R4_gemini_report.md`: file đã đổi, API mới, 2 kết quả test, danh sách việc R5 cần nối trong scene (đặc biệt: lưu/nạp `ownedCounters`/`collectedIds`, `M0SliceController` dùng config B), mọi chỗ chưa làm được (ghi rõ, không viết "không có hạng mục nào bị bỏ sót").
- Chạy `python -I -X utf8 Tools/Orchestration/orch_gate.py check R4` tới khi PASS.
