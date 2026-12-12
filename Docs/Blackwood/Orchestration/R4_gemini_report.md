# Báo cáo vòng R4 — Cấu hình bản B + logic thuần vào Unity (không đụng scene)

- **Người thực hiện:** Gemini 4 Neon (High)
- **Ngày:** 2026-12-02
- **Phạm vi tuân thủ:** Chỉ chỉnh sửa code + dữ liệu (ScriptableObject). **Không** mở/sửa/lưu bất kỳ scene `.unity` nào, **không** vào Play Mode, **không** chạy converter hoặc `BlackwoodM0Builder`, **không** sửa `BW_StorySpec_v11.asset`, **không** chạm `Tools/Blender/*` (luồng B1).
- **Console sau biên dịch:** `read_console` (types: `error`) trả về **0 lỗi** biên dịch và 0 ngoại lệ.

---

## 1. Danh sách file đã tạo / sửa / xóa

### Tạo mới
| File | Mục đích |
|---|---|
| `Assets/BlackwoodManor/Scripts/Story/BuildConfig.cs` | Chuyển từ `Tools/StoryLogic/`; giữ **một** định nghĩa duy nhất của enum `DayPeriod` và lớp `BuildConfig` (namespace `Blackwood.Story`, không `using UnityEngine`) |
| `Assets/BlackwoodManor/Scripts/Story/GameClock.cs` | Chuyển từ `Tools/StoryLogic/` (logic thuần 5 khung giờ `DAY_TIMELINE`, ngủ, phạt chết +2h) |
| `Assets/BlackwoodManor/Scripts/Story/CounterUses.cs` | Chuyển từ `Tools/StoryLogic/` (3 lượt vật gọi hồn/đêm, nạp lại lúc bình minh) |
| `Assets/BlackwoodManor/Scripts/Story/ChildRelease.cs` | Chuyển từ `Tools/StoryLogic/` (`ReleaseStage`, `ChildDefinition`, `ChildRelease`) |
| `Assets/BlackwoodManor/Scripts/Story/Outcome.cs` | Chuyển từ `Tools/StoryLogic/` (`GameOutcome`, `Outcome.Evaluate`) |
| `Assets/BlackwoodManor/Scripts/Story/StoryCampaignConfig.cs` | ScriptableObject cấu hình chiến dịch bọc ngoài `StorySpecAsset` |
| `Assets/BlackwoodManor/Data/Configs/BW_StoryCampaign_B.asset` | Asset cấu hình bản B: tham chiếu `BW_StorySpec_v11.asset`, `totalDays = 2`, `activeChildKeys = [ollie, toby]`, `requireNextChildForWish = false`, `childCalmDurations = [ollie: 30s, toby: 40s]` trích trực tiếp từ `Child_ollie.asset` và `Child_toby.asset` |
| `Assets/BlackwoodManor/Tests/Editor/StoryLogicTests.cs` | 12 EditMode test chép từ L1 (`namespace Blackwood.Tests`) |
| `Assets/BlackwoodManor/Tests/Editor/StoryCampaignBTests.cs` | 8 EditMode test mới cho cấu hình B, `StoryCampaignConfig`, `StoryLoopState`, `ownedCounters`/`collectedIds`, `TryLearnRealName`, và bảng chữ `BW_TextTable` (`namespace Blackwood.Tests`) |

### Sửa đổi
| File | Thay đổi chính |
|---|---|
| `Tools/StoryLogic/StoryLogic.csproj` | Liên kết (`<Compile Include="..\..\Assets\BlackwoodManor\Scripts\Story\*.cs" Link="Linked\*.cs" />`) cả 5 file L1 + `StorySpecTypes.cs` từ `Assets/` |
| `Assets/BlackwoodManor/Scripts/Story/StoryLoopModel.cs` | Gỡ enum `DayPeriod` trùng; thêm hỗ trợ `StoryCampaignConfig`, `TotalDays`, lọc em đang bật, `ownedCounters`, `collectedIds`, `ChildProgressEntry.IsFreed` (GĐ 5 `SanSangSieuThoat`), tự đặt `curseBroken = true` khi mọi em đang bật đã giải thoát, `TryCompleteWish` bỏ ràng buộc em kế tiếp khi `requireNextChildForWish = false`, `TryLearnRealName` / `TryCallChildName` / `TryFreeChild`, giữ hành vi cũ (5 ngày, 5 em) khi không có config |
| `Assets/BlackwoodManor/Scripts/Story/M0SliceController.cs` | Thêm `[SerializeField] private StoryCampaignConfig campaignConfig`, nối `HasGraveSoil` qua `Loop.ownedCounters`, bỏ toàn bộ số 5 cứng (HUD `/5`, toast `"5 đêm"`, `"5 ô"`, lịch `i < 5`, `i == 4`), vẽ lịch động theo `Loop.TotalDays` ô, chuyển câu hiển thị sang `BW_TextTable` (`T.Get`/`T.Format`) |
| `Assets/BlackwoodManor/Scripts/Story/M0CalendarInteractable.cs` | Đổi prompt từ cứng `"5 ngày"` sang `T.Get("story.prompt.calendar")` |
| `Assets/BlackwoodManor/Scripts/Story/M0ClueInteractable.cs` | Sửa lỗi nhảy cóc gọi tên: chỉ gọi `Loop.TryLearnRealName("ollie")` (đặt `knowsRealName = true`, không tự nâng `stage = NhanRa`); ghi nhận `Loop.AddCounter("ollie")` và `Loop.MarkCollected("m0_clue_" + kind)` |
| `Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset` | Bổ sung 9 key động song ngữ Việt/Anh (`story.hud.day_header`, `story.toast.campaign_lost`, `story.toast.dawn_recharged`, `story.toast.calendar_unlocked`, `story.prompt.calendar`, `story.calendar.title`, `story.calendar.day_label`, `story.calendar.note_fmt`, `story.calendar.last_box`) |
| `Assets/BlackwoodManor/Editor/BlackwoodM0Playtest.cs` | Bổ sung bước `ollie.Interact()` gọi tên Ollie trước bước rắc đất để đồng bộ với sửa lỗi ở `M0ClueInteractable` (không chạy Play trong R4) |

### Xóa bản sao trùng (theo mục 1 kế hoạch)
- Đã xóa 5 bản sao trong `Tools/StoryLogic/`: `BuildConfig.cs`, `GameClock.cs`, `CounterUses.cs`, `ChildRelease.cs`, `Outcome.cs` (nay biên dịch từ link sang `Assets/BlackwoodManor/Scripts/Story/`).

---

## 2. API mới (namespace `Blackwood.Story`)

### `StoryCampaignConfig` (`ScriptableObject`)
- Trường: `storySpec`, `totalDays`, `activeChildKeys`, `requireNextChildForWish`, `childCalmDurations` (`List<ChildCalmDurationEntry>`).
- Thuộc tính & phương thức:
  - `EffectiveTotalDays` (`int`)
  - `IsChildActive(string childKey)` (`bool`)
  - `GetCalmDurationSeconds(string childKey)` (`float`) — ưu tiên bảng đã đồng bộ, sau đó trích từ `StoryChildAsset.counter.effect`, mặc định `30f`
  - `static ExtractCalmDurationSeconds(StoryChildAsset child, float fallback = 30f)` / `static ParseCalmDurationSeconds(string effectText, float fallback = 30f)` — đọc số giây (`(\d+)\s*giây`) trực tiếp từ `Child_*.asset`
  - `SyncCalmDurationsFromSpec()` — đồng bộ `childCalmDurations` từ các `Child_*.asset`
  - `GetEffectiveActiveChildKeys()` (`List<string>`)
  - `ToBuildConfig()` (`BuildConfig`) — chuyển sang lớp thuần L1

### `StoryLoopState` & `ChildProgressEntry` (`StoryLoopModel.cs`)
- `ChildProgressEntry.IsFreed` (`bool`): `stage >= ChildStage.SanSangSieuThoat` (GĐ 5).
- Trường serialize mới trên `StoryLoopState`:
  - `public List<string> ownedCounters` — thay cho cờ `HasGraveSoil` rời rạc, tự lưu/nạp qua `JsonUtility`
  - `public List<string> collectedIds` — danh sách ID manh mối/đồ đã nhặt để R5 đồng bộ khi lưu/nạp
- Thuộc tính mới: `TotalDays`, `RequireNextChildForWish`, `MaxCounterUsesPerNight`, `AllActiveChildrenFreed`.
- Overload khởi tạo / gắn config (giữ nguyên các overload cũ không có config ⇒ 5 ngày, 5 em):
  - `StoryLoopState.Create(StoryCampaignConfig, string)` / `Create(StorySpecAsset, StoryCampaignConfig, string)`
  - `Bind(StoryCampaignConfig, string)` / `Bind(StorySpecAsset, StoryCampaignConfig, string)`
  - `ResetNewRun(StoryCampaignConfig, string)` / `ResetNewRun(StorySpecAsset, StoryCampaignConfig, string)`
- Phương thức mới:
  - `GetCalmDurationSeconds(string childKey)`
  - `HasCounter(string)`, `AddCounter(string)`, `RemoveCounter(string)`
  - `HasCollected(string)`, `MarkCollected(string)`
  - `TryLearnRealName(string)` — đặt `knowsRealName = true` mà **không** nâng `stage`
  - `TryCallChildName(string)` — gọi tên ban đêm nâng `LacLoi` → `NhanRa`
  - `TryUseCounterOnChild(string, float, bool requireOwnedCounter = false)` — dùng thời gian bình tĩnh theo từng em (`30s` Ollie / `40s` Toby)
  - `TryCompleteWish(string)` — khi `RequireNextChildForWish == false` hoàn thành trực tiếp lên `SanSangSieuThoat` (`IsFreed = true`) và gọi `EvaluateCurseBroken()`
  - `TryFreeChild(string)`, `IsChildFreed(string)`, `EvaluateCurseBroken()`

### Các lớp thuần L1 chuyển vào `Assets/BlackwoodManor/Scripts/Story/`
- `DayPeriod` (1 định nghĩa duy nhất trong `BuildConfig.cs`), `BuildConfig`, `PeriodSpec`, `GameClock`, `CounterUses`, `ReleaseStage`, `ChildDefinition`, `ChildRelease`, `GameOutcome`, `Outcome`.

---

## 3. Kết quả kiểm thử

### 3.1. Unity EditMode `run_tests` (`group_names: ["Blackwood.Tests"]`)

| Thời điểm | Total | Passed | Failed | Skipped | Thời gian | Trạng thái |
|---|---:|---:|---:|---:|---:|---|
| **Trước khi sửa (mốc R4)** | 72 | 72 | 0 | 0 | 0.77s | `Passed` |
| **Sau khi sửa (R4 xong)** | 92 | 92 | 0 | 0 | 2.54s | `Passed` |

*(+20 test mới: 12 test L1 trong `StoryLogicTests.cs` + 8 test bản B trong `StoryCampaignBTests.cs`; toàn bộ 72 test gốc kể cả `StorySpecV11Tests` và `StoryLoopModelTests` vẫn xanh 100%.)*

### 3.2. `dotnet test Tools/StoryLogic.Tests` (biên dịch từ file link trong `Assets/`)

```text
> dotnet test Tools/StoryLogic.Tests/StoryLogic.Tests.csproj --verbosity normal

Test run for D:\github\Fork\refactored-adventure\Tools\StoryLogic.Tests\bin\Debug\net10.0\StoryLogic.Tests.dll (.NETCoreApp,Version=v10.0)
A total of 1 test files matched the specified pattern.
NUnit Adapter 4.6.0.0: Test execution started
Running all tests in D:\github\Fork\refactored-adventure\Tools\StoryLogic.Tests\bin\Debug\net10.0\StoryLogic.Tests.dll
   NUnit3TestExecutor discovered 12 of 12 NUnit test cases using Current Discovery mode, Non-Explicit run
  Passed BuildConfig_FromRules_CopiesStoryRulesDefValues [10 ms]
  Passed BuildConfig_RoadmapB_HasExpectedDaysChildrenAndRules [3 ms]
  Passed ChildRelease_MissingConditions_BlocksProgressionAndRelease [5 ms]
  Passed ChildRelease_Ollie_CompletesAllFourStagesToRelease [< 1 ms]
  Passed CounterUses_AllowsThreePerNightAndRechargesAtDawn [< 1 ms]
  Passed GameClock_DeathPenaltyNearDawn_ReachesNextMorning [3 ms]
  Passed GameClock_DeathPenaltyNormal_AddsTwoGameHoursWithoutSkippingNight [< 1 ms]
  Passed GameClock_SleepAtBed_AdvancesDirectlyToNextMorningAndRechargesCounter [< 1 ms]
  Passed GameClock_TransitionsThroughAllFiveTimelinePeriodsAndReachesDawn [< 1 ms]
  Passed Outcome_FiveDayConfig_DoesNotLoseAfterNight2AndWorksAcrossFiveDays [2 ms]
  Passed Outcome_RoadmapB_DefeatAtDawnAfterNight2IfAnyActiveChildNotReleased [< 1 ms]
  Passed Outcome_RoadmapB_VictoryWhenBothChildrenReleasedDuringNight2 [< 1 ms]

Test Run Successful.
Total tests: 12
     Passed: 12
 Total time: 1.1860 Seconds

Build succeeded.
    0 Warning(s)
    0 Error(s)
```

---

## 4. Danh sách việc R5 cần nối trong scene

1. **Gắn `BW_StoryCampaign_B.asset` vào `M0SliceController`:**
   - Trong `BlackwoodM0Builder.cs` (và dựng lại/cập nhật trong `BW_Main.unity` ở R5), gán trường serialized `campaignConfig` của `BW_M0_Controller` trỏ tới `Assets/BlackwoodManor/Data/Configs/BW_StoryCampaign_B.asset`.
2. **Nối lưu/nạp `ownedCounters` và `collectedIds` khi `Continue` / `Load`:**
   - `StoryLoopState` đã serialize sẵn `ownedCounters` và `collectedIds` vào `SaveData.m0StateJson`, và `M0SliceController.HasGraveSoil` đã đọc/ghi trực tiếp qua `Loop.ownedCounters`.
   - R5 cần: (a) tách phần khởi tạo `CreateDaySun()` / `BuildHud()` / đăng ký `OnPlayerDied` trong `M0SliceController` thành hàm idempotent gọi từ cả `Start()` lẫn `Restore(SaveData)` (tránh mất HUD/ánh sáng khi Continue); (b) ở `M0ClueInteractable.Start()` hoặc sau `Restore`, đọc `ctrl.Loop.HasCollected("m0_clue_" + kind)` để đồng bộ lại trạng thái `collected` và ẩn các vật `hideAfterCollect = true` (như bức vẽ Ollie) sau khi nạp save.
3. **Kiểm chứng trực quan (Play Mode) cho bước gọi tên Ollie & lịch 2 ô:**
   - Xác nhận trong Play rằng sau khi đọc Nhật ký 18/12 hoặc mở Va li, Ollie vẫn ở `LacLoi`, hiện prompt `[E] Gọi tên "Ollie!"` ở đốm sáng vào ban đêm rồi mới sang `NhanRa`.
   - Kiểm tra trực quan UI Cuốn Lịch vẽ đúng 2 ô (Ngày 1 Ollie, Ngày 2 Toby) và HUD hiển thị `NGÀY 1/2` / `NGÀY 2/2` bằng chữ đọc từ `BW_TextTable` không vỡ font tiếng Việt.
4. **Nối điểm đặt bức vẽ Ollie (nguyện vọng) & luồng vào game bản B:**
   - Thêm điểm tương tác hốc cây sồi mép sương (hoặc chốt luồng trả nguyện vọng gọi `Loop.TryCompleteWish("ollie")` để Ollie lên `SanSangSieuThoat` / `IsFreed = true`).
   - Nối menu `New Game` → `Intro` → Nhà Hale, sửa `DeathScreenManager` hồi sinh về giường Nhà Hale và thay font `LiberationSans` sang `BeVietnamPro`, nâng cấp model thuyền gỗ từ luồng B1.

---

## 5. Hạng mục chưa kiểm chứng / giới hạn vòng R4

- **Không kiểm tra runtime / hình ảnh trong Play Mode:** theo đúng phạm vi R4 (chỉ code + dữ liệu, cấm mở/sửa scene và cấm vào Play), chưa chạy thử trực tiếp `M0SliceController` trong `BW_Main.unity`, chưa chụp ảnh kiểm tra bố cục modal Cuốn Lịch 2 ô hay HUD thực tế trên màn hình — toàn bộ phần xác minh trực quan và gắn `campaignConfig` trong scene để sang vòng R5.
- **`BlackwoodM0Builder.cs` chưa chỉnh sửa:** không cần sửa trong R4 vì R4 không dựng lại scene; việc gán `campaignConfig` mặc định vào `BlackwoodM0Builder` thuộc danh sách việc R5 ở mục 4.
- **Một vài chuỗi phụ trong `M0SliceController` và `M0OllieWisp`:** các câu không chứa số 5 cứng (như thông báo ngủ vào đêm ở `M0SliceController.SleepAndAdvance` dòng 137 hay prompt chi tiết trong `M0OllieWisp`) vẫn dùng `Loc.Pick(...)` như mã gốc để giữ gọn phạm vi R4; sẽ tiếp tục chuẩn hóa vào `BW_TextTable` khi tổng quát hóa `M0OllieWisp` → `StoryChildWisp` ở R5–R6.

---

## 6. Kết quả cổng tự kiểm tra (`orch_gate.py check R4`)

```text
GATE R4: PASS  (21/21 mục đạt, 20:47:17)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/R4_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Story/*
  [PASS] có thay đổi: Assets/BlackwoodManor/Tests/Editor/*
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/R4_gemini_report.md
  [PASS] có file: Assets/BlackwoodManor/Scripts/Story/StoryCampaignConfig.cs
  [PASS] có file: Assets/BlackwoodManor/Data/Configs/BW_StoryCampaign_B.asset
  [PASS] có file: Assets/BlackwoodManor/Scripts/Story/BuildConfig.cs
  [PASS] có file: Assets/BlackwoodManor/Scripts/Story/GameClock.cs
  [PASS] báo cáo Docs/Blackwood/Orchestration/R4_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: dotnet test
  [PASS] báo cáo có mục/chữ: StoryCampaignConfig
  [PASS] báo cáo có mục/chữ: DayPeriod
  [PASS] báo cáo có mục/chữ: ownedCounters
  [PASS] báo cáo có mục/chữ: R5
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```
