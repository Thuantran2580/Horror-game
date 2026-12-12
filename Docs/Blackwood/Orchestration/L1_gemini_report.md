# Báo cáo vòng L1 — Logic thuần bản B (dotnet ngoài Unity)

- **Người thực hiện:** Gemini 4 Neon (Medium)
- **Ngày:** 2026-12-02
- **Tuân thủ cách ly Unity:** Không gọi `unityMCP`, không vào Play Mode, không tạo/sửa/xóa bất kỳ file nào trong `Assets/`, `Packages/`, `ProjectSettings/`. Chỉ đọc các file có sẵn trong `Assets/BlackwoodManor/Scripts/Story/` và liên kết chỉ-đọc `StorySpecTypes.cs` qua `<Compile Include=... Link=... />`.

---

## 1. File đã tạo

| File | Mục đích |
|---|---|
| `Tools/StoryLogic/StoryLogic.csproj` | Thư viện logic thuần, `netstandard2.1`, `LangVersion 9.0` (tương thích Unity 6), liên kết chỉ-đọc `StorySpecTypes.cs` |
| `Tools/StoryLogic/BuildConfig.cs` | Enum `DayPeriod` và lớp `BuildConfig` (cấu hình số ngày, danh sách em/quái đang bật, hằng luật `RULES`) |
| `Tools/StoryLogic/GameClock.cs` | Struct `PeriodSpec` và lớp `GameClock` (5 khung giờ `DAY_TIMELINE`, giờ trong game, chuyển ngày/đêm, ngủ ở giường, phạt chết +2h) |
| `Tools/StoryLogic/CounterUses.cs` | Lớp `CounterUses` (giới hạn 3 lượt vật gọi hồn mỗi đêm, tự nạp lại lúc bình minh) |
| `Tools/StoryLogic/ChildRelease.cs` | Enum `ReleaseStage`, lớp `ChildDefinition` (dữ liệu Ollie, Toby) và máy trạng thái 4 giai đoạn `ChildRelease` |
| `Tools/StoryLogic/Outcome.cs` | Enum `GameOutcome` và lớp tĩnh `Outcome` (đánh giá thắng Siêu Thoát / thua hết hạn / đang chơi) |
| `Tools/StoryLogic.Tests/StoryLogic.Tests.csproj` | Project test NUnit (`net10.0`, `NUnit 3.14.0`, `NUnit3TestAdapter 4.6.0`) |
| `Tools/StoryLogic.Tests/StoryLogicTests.cs` | Bộ 12 test NUnit phủ toàn bộ yêu cầu của `L1_plan.md` |

---

## 2. API công khai (namespace `Blackwood.Story`, không `using UnityEngine`)

- **`BuildConfig`**:
  - Thuộc tính: `TotalDays`, `ActiveChildren`, `ActiveMonsters`, `SafeZones`, `CounterUsesPerNight`, `CounterRechargesAtDawn`, `DeathCostsGameHours`, `DeathSkipsRestOfNight`, `NightmareDeathSkipsNight`, `GhostsHuntByDay`, `MonstersEnterHale`, `DayZoneLimit`.
  - Factory: `CreateRoadmapB()` (2 ngày, `ollie` + `toby`, `peake`), `CreateFullV11()` (5 ngày, 5 em, `peake` + `demon`), `FromRules(int totalDays, IEnumerable<string> activeChildren, StoryRulesDef rules, ...)`.
  - Hàm kiểm tra: `IsChildActive(string)`, `CanMonstersHunt(DayPeriod)`, `CanMonsterEnterZone(string)`.
- **`GameClock`**:
  - Hằng: `DefaultTimeline` (5 `PeriodSpec` theo `DAY_TIMELINE`).
  - Thuộc tính: `CurrentDay`, `Period`, `PeriodElapsedSeconds`, `TotalDays`, `CurrentSpec`, `PeriodProgress01`, `CurrentGameHour`, `IsNight`, `IsDay`, `CanMonstersHunt`, `HasPassedFinalDawn`.
  - Sự kiện: `event Action<int> DawnReached`.
  - Phương thức: `Reset()`, `Tick(float deltaSeconds)`, `SleepAtBed()`, `StartNight()`, `ApplyDeathPenalty(bool isNightmare = false)`, `AdvanceGameHours(float gameHours)`.
- **`CounterUses`**:
  - Thuộc tính: `MaxPerNight`, `RechargesAtDawn`, `Remaining`, `HasRemaining`.
  - Phương thức: `TryConsume()`, `OnDawn()`.
- **`ChildDefinition` & `ChildRelease`**:
  - Factory mẫu: `ChildDefinition.CreateOllie()`, `ChildDefinition.CreateToby()`.
  - Thuộc tính `ChildRelease`: `Definition`, `ChildKey`, `Stage` (`ReleaseStage`: `LacLoi=1`, `NhanRa=2`, `CamOn=3`, `GiaiThoat=4`), `HasRelic`, `HasCounterItem`, `CounterUsed`, `CalmUntilSeconds`, `RelicPlaced`, `HasWishItem`, `IsReleased`, `RequiredStarClueCount`, `StarCluesReadCount`, `HasAllStarClues`.
  - Phương thức: `IsCalmedAt(float)`, `TryReadClue(int, bool isNight)`, `TryRecognize(bool isNight)`, `TryCollectCounterItem()`, `TryCollectRelic(bool isNight)`, `TryUseCounter(bool isNight, CounterUses, float nowSeconds)`, `TryPlaceRelic(bool isNight, float nowSeconds)`, `TryCollectWishItem()`, `TryRelease(bool isNight)`.
- **`Outcome`**:
  - `Outcome.Evaluate(BuildConfig config, GameClock clock, IEnumerable<ChildRelease> children)` → `GameOutcome` (`Ongoing`, `VictorySieuThoat`, `DefeatExpired`).

---

## 3. Chỗ đọc từ `Docs/Blackwood/story_data_v11.json`

- **`RULES`**: `counter_uses_per_night = 3`, `counter_recharges_at_dawn = true`, `death_costs_game_hours = 2`, `death_skips_rest_of_night = false`, `nightmare_death_skips_night = true`, `ghosts_hunt_by_day = false`, `monsters_enter_hale = false`, `day_zone_limit = 2`.
- **`SAFE_ZONES`**: `["hale"]`.
- **`DAY_TIMELINE`**:
  - `Sáng` (`07:00–17:00`, 6 phút thực = 360s)
  - `Hoàng hôn` (`17:00–21:00`, 1 phút thực = 60s)
  - `Chập tối` (`21:00–00:00`, 7 phút thực = 420s)
  - `Nửa đêm` (`00:00–03:00`, 9 phút thực = 540s)
  - `Gần sáng` (`03:00–06:00`, 7 phút thực = 420s)
- **`CHILDREN`**:
  - `ollie` (`Thủy`, khu `tret`): 4 manh mối (2 ★ đọc được ban ngày, 1 `night_only`), di vật `"Con thuyền gỗ nhỏ"` (`when = "day"`), vật gọi hồn `"Túi đất mộ mẹ"` (đứng yên 30s), vật nguyện vọng `"Bức vẽ của Ollie"`, `action` ban đêm.
  - `toby` (`Thổ`, khu `ham`): 4 manh mối (2 ★ đọc được ban ngày, 1 `night_only`), di vật `"Viên bi đất nung"` (`when = "any"`), vật gọi hồn `"Hộp nhạc gỗ của trại"` (đứng yên 40s), vật nguyện vọng `"Bản đồ đường hầm Toby vẽ bằng phấn trên tấm ván"`, `action` ban đêm.
- **`DAYS`**: 5 (dùng cho `BuildConfig.CreateFullV11()` để kiểm chứng không hard-code số ngày = 2).

---

## 4. Bảng kết quả test NUnit

| # | Tên test | Nội dung kiểm tra | Kết quả |
|---|---|---|---|
| 1 | `BuildConfig_RoadmapB_HasExpectedDaysChildrenAndRules` | Cấu hình B (2 ngày, Ollie+Toby, Peake), hằng `RULES`, quái không săn ban ngày, không vào Nhà Hale | Đạt |
| 2 | `BuildConfig_FromRules_CopiesStoryRulesDefValues` | Tạo `BuildConfig` từ `StoryRulesDef` | Đạt |
| 3 | `GameClock_TransitionsThroughAllFiveTimelinePeriodsAndReachesDawn` | Chuyển đủ 5 khung giờ `DAY_TIMELINE` → bình minh ngày mới | Đạt |
| 4 | `GameClock_SleepAtBed_AdvancesDirectlyToNextMorningAndRechargesCounter` | Ngủ ở giường → sáng hôm sau (07:00) + nạp lại `CounterUses` | Đạt |
| 5 | `GameClock_DeathPenaltyNormal_AddsTwoGameHoursWithoutSkippingNight` | Chết chế độ Thường cộng +2 giờ trong game, không bỏ đêm | Đạt |
| 6 | `GameClock_DeathPenaltyNearDawn_ReachesNextMorning` | Chết lúc 04:30 (+2h) chạm bình minh sang ngày kế tiếp | Đạt |
| 7 | `CounterUses_AllowsThreePerNightAndRechargesAtDawn` | Dùng tối đa 3 lượt/đêm, từ chối lượt thứ 4, nạp lại lúc bình minh | Đạt |
| 8 | `ChildRelease_Ollie_CompletesAllFourStagesToRelease` | Ollie đi đủ 4 giai đoạn (★ clues → gọi tên → rắc đất + đặt thuyền → nguyện vọng) → giải thoát | Đạt |
| 9 | `ChildRelease_MissingConditions_BlocksProgressionAndRelease` | Thiếu manh mối ★, ban ngày, di vật `when="day"` lấy ban đêm, chưa dùng/hết hạn vật gọi hồn, nhảy cóc giai đoạn đều bị chặn | Đạt |
| 10 | `Outcome_RoadmapB_VictoryWhenBothChildrenReleasedDuringNight2` | Bản B: giải thoát Ollie (đêm 1) + Toby (đêm 2) → `VictorySieuThoat` | Đạt |
| 11 | `Outcome_RoadmapB_DefeatAtDawnAfterNight2IfAnyActiveChildNotReleased` | Bản B: chạm bình minh sau đêm 2 còn em chưa giải thoát → `DefeatExpired` | Đạt |
| 12 | `Outcome_FiveDayConfig_DoesNotLoseAfterNight2AndWorksAcrossFiveDays` | Cấu hình 5 ngày: sau đêm 2 vẫn `Ongoing`, thắng ở đêm 5 và thua lúc bình minh sau đêm 5 hoạt động đúng | Đạt |

### Kết quả chạy `dotnet test`

```text
> dotnet test Tools/StoryLogic.Tests/StoryLogic.Tests.csproj --no-restore --verbosity normal

Test run for D:\github\Fork\refactored-adventure\Tools\StoryLogic.Tests\bin\Debug\net10.0\StoryLogic.Tests.dll (.NETCoreApp,Version=v10.0)
A total of 1 test files matched the specified pattern.
NUnit Adapter 4.6.0.0: Test execution started
Running all tests in D:\github\Fork\refactored-adventure\Tools\StoryLogic.Tests\bin\Debug\net10.0\StoryLogic.Tests.dll
   NUnit3TestExecutor discovered 12 of 12 NUnit test cases using Current Discovery mode, Non-Explicit run
  Passed BuildConfig_FromRules_CopiesStoryRulesDefValues [9 ms]
  Passed BuildConfig_RoadmapB_HasExpectedDaysChildrenAndRules [3 ms]
  Passed ChildRelease_MissingConditions_BlocksProgressionAndRelease [5 ms]
  Passed ChildRelease_Ollie_CompletesAllFourStagesToRelease [< 1 ms]
  Passed CounterUses_AllowsThreePerNightAndRechargesAtDawn [< 1 ms]
  Passed GameClock_DeathPenaltyNearDawn_ReachesNextMorning [2 ms]
  Passed GameClock_DeathPenaltyNormal_AddsTwoGameHoursWithoutSkippingNight [< 1 ms]
  Passed GameClock_SleepAtBed_AdvancesDirectlyToNextMorningAndRechargesCounter [< 1 ms]
  Passed GameClock_TransitionsThroughAllFiveTimelinePeriodsAndReachesDawn [< 1 ms]
NUnit Adapter 4.6.0.0: Test execution complete
  Passed Outcome_FiveDayConfig_DoesNotLoseAfterNight2AndWorksAcrossFiveDays [2 ms]
  Passed Outcome_RoadmapB_DefeatAtDawnAfterNight2IfAnyActiveChildNotReleased [< 1 ms]
  Passed Outcome_RoadmapB_VictoryWhenBothChildrenReleasedDuringNight2 [< 1 ms]

Test Run Successful.
Total tests: 12
     Passed: 12
 Total time: 1.1319 Seconds

Build succeeded.
    0 Warning(s)
    0 Error(s)
```

---

## 5. Việc vòng R4 cần làm để đưa vào Unity

1. **Chuyển mã nguồn thuần vào `Assets/BlackwoodManor/Scripts/Story/`:**
   - Chép 5 file `.cs` (`BuildConfig.cs`, `GameClock.cs`, `CounterUses.cs`, `ChildRelease.cs`, `Outcome.cs`) từ `Tools/StoryLogic/` sang `Assets/BlackwoodManor/Scripts/Story/`.
   - Không cần chép `StorySpecTypes.cs` vì `Assets/BlackwoodManor/Scripts/Story/StorySpecTypes.cs` đã tồn tại sẵn.
2. **Tránh trùng tên enum `DayPeriod` với `StoryLoopModel.cs`:**
   - Hiện `Assets/BlackwoodManor/Scripts/Story/StoryLoopModel.cs` đang định nghĩa `public enum DayPeriod` (cùng 5 giá trị `Sang..GanSang`). Khi đưa `BuildConfig.cs` vào `Assets/`, cần xóa bản khai báo trùng `DayPeriod` trong `StoryLoopModel.cs` (hoặc tái cấu trúc `StoryLoopState` để dùng trực tiếp `BuildConfig`, `GameClock`, `CounterUses`, `ChildRelease`, `Outcome`).
3. **Đưa bộ test vào EditMode test của Unity:**
   - Chép `Tools/StoryLogic.Tests/StoryLogicTests.cs` vào `Assets/BlackwoodManor/Tests/Editor/` (đổi namespace hoặc giữ nguyên dưới `Blackwood.Tests` theo quy ước `CLAUDE.md` mục EditMode test) và chạy qua `run_tests` (`EditMode`).
4. **Nối `BuildConfig` với `StorySpecAsset`:**
   - Dùng `BuildConfig.FromRules(days, activeChildren, storySpec.rules, ...)` thay vì hard-code 5 ngày / 5 em trong `M0SliceController.cs` (hiện đang ghi cứng `"NGÀY .../5"` ở dòng 273 và `spec.days`).
5. **Chưa xác minh trong vòng L1:**
   - Việc biên dịch trực tiếp bên trong Unity Editor (Assembly-CSharp) chưa chạy ở vòng này do Unity thuộc quyền điều khiển của agent song song; sẽ xác minh tại vòng R4.

---

## 6. Kết quả cổng tự kiểm tra (`orch_gate.py check L1`)

```text
GATE L1: PASS  (18/18 mục đạt, 20:25:56)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/L1_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Tools/StoryLogic/*
  [PASS] có thay đổi: Tools/StoryLogic.Tests/*
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/L1_gemini_report.md
  [PASS] có file: Tools/StoryLogic/StoryLogic.csproj
  [PASS] có file: Tools/StoryLogic.Tests/*.csproj
  [PASS] báo cáo Docs/Blackwood/Orchestration/L1_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: dotnet test
  [PASS] báo cáo có mục/chữ: BuildConfig
  [PASS] báo cáo có mục/chữ: GameClock
  [PASS] báo cáo có mục/chữ: ChildRelease
  [PASS] báo cáo có mục/chữ: Outcome
  [PASS] báo cáo có mục/chữ: R4
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```
