# Báo cáo vòng R5a — Luồng chơi bản B: Ván mới → Nhà Hale; chết/hồi sinh; lưu/nạp

- **Người thực hiện:** Claude Sonnet 5.5 High (qua `agy`) — tiếp quản vòng đang làm dở của Gemini (hết hạn mức giữa chừng). Đã soát lại phần việc cũ trong cây làm việc, giữ phần đúng, kiểm chứng lại toàn bộ bằng Play thật và chụp lại ảnh.
- **Ngày:** 2026-12-02
- **Tuân thủ:** không commit/push/merge; không chạm `Assets/ThirdParty`, `Assets/TextMesh Pro`, `Assets/Plugins`, `Scenes/Source`, `GhostAI.cs`, Flashlight/Slot 1, `BlackwoodV11ModelSetup.cs`, `Tools/Blender/*`. Không chạy converter (menu 3) và không chạy `BlackwoodM0Builder` (chỉ sửa code). Không gọi lệnh ép trạng thái luồng game để đi tắt. Chỉ dùng **slot 2** (`khoahon_save_2.json`); lúc bắt đầu thư mục lưu không có file nào, slot 0 và slot 1 không bị chọn/ghi.

## 1. Việc đã làm theo từng mục của kế hoạch

### Mục 0 — Nối `campaignConfig` vào scene
- `BlackwoodM0Builder.cs`: thêm hằng `DefaultCampaignBAssetPath`, nạp `BW_StoryCampaign_B.asset` và gán `campaignConfig` (cùng `haleSpawnPoint`) bằng `SerializedObject` trong `BuildInActiveScene`; `BuildHaleHouseSafeZone` giờ trả về điểm `M0_HaleSpawnPoint`. **Builder không được chạy** (chỉ biên dịch).
- `BW_Main` đang mở: `campaignConfig` = `BW_StoryCampaign_B` (guid `e40c64bf…`), `haleSpawnPoint` = `M0_HaleSpawnPoint` (94.60, 10.60, −62.40, yaw 65°). Kiểm lại trực tiếp trong file `BW_Main.unity` (dòng 158511–158512), scene không còn dirty, Editor không ở Play khi lưu.
- `M0SliceController.HasGraveSoil` đọc/ghi qua `Loop.ownedCounters` (`HasCounter/AddCounter/RemoveCounter("ollie")`) — R4 đã làm, tôi chỉ xác nhận.

### Mục 1 — Ván mới = bản B
- `MainMenuController`: Ván mới → chọn slot → chọn nhân vật → `NewGame()` đặt `GameFlow.VerticalSliceM0 = true` → `Intro()` (bản B bỏ vòng lái xe `GateLoopSequence`, vào thẳng Nhà Hale) → `EnterPlaying` gọi `EnsureRuntimeSystems()` + `RefreshHud()`. Nút ẩn `Btn_M0Slice` (`ui.m0_slice`) vẫn còn nhưng `SetActive(false)`, giữ cho test tự động; chơi thật không ép Evelyn hay slot 2.
- `Continue()` / `GameManager.LoadFromDisk()` tự bật `VerticalSliceM0` khi save có `m0StateJson`. `StartMode` có thêm `M0Slice`.
- Điểm spawn riêng `M0_HaleSpawnPoint` cạnh giường (`M0_HaleSleepBed` ở (96.5, 10.5, −61.5), cách 2.1 m). **Không dời `SpawnPoint` gốc**; `CheckpointManager.Restore` bỏ qua teleport về `CP_Gate` khi đang ở bản B.

### Mục 2 — Chết / hồi sinh
- `DeathScreenManager.OnRespawnButtonClicked`: khi bản B chạy (`VerticalSliceM0 && M0SliceController.Active`) hồi sinh qua `M0SliceController.TryGetHaleRespawnPose` (giường Nhà Hale); chế độ cũ vẫn dùng `SpawnPoint`. Áp lại góc nhìn sau `OnPlayerRespawned` để listener `JumpscareFX` không reset pitch.
- Font nút HỒI SINH / THOÁT GAME: `ResolveButtonFont()` ưu tiên `BeVietnamPro-SemiBold SDF` (qua `buttonFont` → Style của GameManager/HUD → AssetDatabase khi ở Editor); `BlackwoodHUD.Start` chỉ thay nhãn đang dùng Liberation. Đã kiểm lúc chạy: `HỒI SINH` và `THOÁT GAME` đều dùng font **BeVietnamPro-SemiBold SDF**; dòng `BẠN ĐÃ CHẾT` dùng NotoSerif-Bold SDF. Không còn LiberationSans.
- Phạt 2 giờ vẫn qua `M0SliceController.OnPlayerDied → Loop.OnPlayerCaught("peake")` (không sửa `GhostAI.cs`).

### Mục 3 — Lưu/nạp
- `M0SliceController.Capture/Restore`: `ownedCounters`, `collectedIds` nằm trong `m0StateJson`. `EnsureRuntimeSystems()` (idempotent: ánh sáng ban ngày, HUD, đăng ký `OnPlayerDied`) gọi được cả từ `Start()` lẫn `Restore()`. `SyncAllCluesFromLoop()` + `M0ClueInteractable.SyncFromLoop()` đặt lại `collected` và tắt vật `hideAfterCollect` (bức vẽ Ollie) khi `collectedIds` có `m0_clue_<kind>`.

## 2. Kiểm chứng Play (slot 2, đi từ menu thật)
Mọi nút menu bấm bằng cách gọi `Button.onClick` trong `execute_code` (không phải chuột thật). Không dùng lệnh ép trạng thái luồng.

| Bước | Kết quả đo được |
|---|---|
| Menu → Trò chơi mới → `Slot2` → thẻ Evelyn | `CurrentSlot = 2`, vào `Playing`, `VerticalSliceM0 = True`, `campaignConfig = BW_StoryCampaign_B`, người chơi đứng ở (94.60, 10.60, −62.40) yaw 65° trong Nhà Hale, HUD "NGÀY 1/2 · Sáng (07:00–17:00)". Ảnh `r5a_spawn.png` |
| Chết ban ngày (gọi `HousekeeperAI.KillRoutine`, đúng đường giết thật: jumpscare → `DeathScreenManager.TriggerJumpscareSequence`) | Màn "BẠN ĐÃ CHẾT" + 2 nút tiếng Việt đủ dấu; ban ngày **không** trừ giờ (đúng logic R4: `OnPlayerCaught` chỉ phạt khi đang Đêm); `deathsPeake` 0 → 1 |
| Nhặt va li (túi đất) + bức vẽ rồi ngủ ở giường (`M0SleepBedInteractable.Interact`) | Sang Đêm Ngày 1 (Chập tối), tự lưu slot 2. File lưu: `ownedCounters:["ollie"]`, `collectedIds:["m0_clue_OllieWishDrawing","m0_clue_OllieSuitcaseSoil"]`, `hasWishItem:true`, `knowsRealName:true` |
| Chết ban đêm, từ sân trước (83.25, 10.05, −24) | `periodElapsedSeconds` 16.2 → 331.7 trong 8.8 s thực ⇒ **bị trừ ≈ 307 giây thực (= 2 giờ game, đúng `deathCostsGameHours = 2`)**; `deathsPeake` → 2. Ảnh `r5a_death.png` |
| Bấm HỒI SINH | Người chơi về (94.60, 10.60, −62.40) cạnh giường (cách 2.10 m), yaw 65°, camera cục bộ (0, 1.82, 0.25), `Playing`; HUD "NGÀY 1/2 · Chập tối (21:00–00:00)". Ảnh `r5a_respawn.png` |
| Pause → Về menu chính → Đồng ý → Tải trò chơi → `Slot2` | Nạp lại scene, `Playing`, `VerticalSliceM0 = True`, Day 1 / Chập tối; **`ownedCounters=[ollie]`, `HasGraveSoil=True`, `collectedIds=[m0_clue_OllieWishDrawing,m0_clue_OllieSuitcaseSoil]`**; `OllieWishDrawing` `collected=True` và `activeInHierarchy=False` (**bức vẽ không hiện lại**); `OllieSuitcaseSoil collected=True`; `hasWishItem=True`; HUD `M0_Hud` còn, đang bật: "NGÀY 1/2 · Chập tối (21:00–00:00)" / "Ollie: GĐ 1 (Lạc lối) · Đất: 3/3"; `BW_M0_Daylight` có. Ảnh `r5a_loaded.png` |

Ảnh (trong `Temp/Blackwood/r5a/`), mô tả đúng những gì nhìn thấy:
- `r5a_spawn.png` (chụp Camera người chơi): trong phòng Nhà Hale thấy giường sắt có chăn sọc, tường giấy dán xanh, cửa sổ bên trái, tay cầm đèn pin. Không có HUD vì `MCPVisionCapture` chỉ chụp camera 3D.
- `r5a_death.png` (chụp màn hình thật): nền đen, dòng "BẠN ĐÃ CHẾT" đỏ sẫm, hai nút "HỒI SINH" (đỏ) và "THOÁT GAME" (xám), dấu tiếng Việt hiển thị đủ.
- `r5a_respawn.png`: cạnh giường trong Nhà Hale, tối (ban đêm), thanh đồ 1–4 và HUD M0 góc phải trên đọc được "NGÀY 1/2 · Chập tối". Chi tiết chữ HUD nhỏ, chỉ đọc chắc dòng tiêu đề.
- `r5a_loaded.png` (= `r5a_loaded_bed.png`): sau khi nạp slot 2, đứng cạnh giường, HUD M0 còn ở góc phải trên với "NGÀY 1/2 · Chập tối", thanh đồ hiện.
- `r5a_loaded_drawing_spot.png` / `r5a_loaded_3d.png`: nhìn xuống chỗ đặt bức vẽ trong bếp; ảnh **rất tối**, chỉ thấy thảm và sàn, không nhận ra được vật nào là bức vẽ — **không đủ làm chứng cứ thị giác**, bằng chứng chính là số đo `activeInHierarchy=False` ở bảng trên.

## 3. Console & kiểm thử
- Console xóa trước khi vào Play: lúc còn Play chỉ có 2 cảnh báo ngoài phạm vi (`Account API did not become accessible…` của Unity, `MCP-FOR-UNITY … Suppressed duplicate command…`), **0 lỗi, 0 ngoại lệ**. Sau khi dừng Play, xóa console rồi đọc lại (kể cả sau `run_tests`): 0 mục.
- `run_tests` EditMode, `group_names: ["Blackwood.Tests"]`: total 92, **Passed = 92**, failed = 0, skipped = 0, `resultState: Passed` (2.24 s). Không thêm test mới (kế hoạch không yêu cầu; R4 đã có test `ownedCounters`/`collectedIds`).

## 4. Danh sách file đổi trong vòng này
`BlackwoodM0Builder.cs`, `BW_Main.unity`, `DeathScreenManager.cs`, `MainMenuController.cs`, `M0SliceController.cs`, `M0ClueInteractable.cs`, `GameManager.cs`, `CheckpointManager.cs`, `BlackwoodHUD.cs`, ảnh trong `Temp/Blackwood/r5a/`, báo cáo này. Tôi không sửa thêm file nào ngoài báo cáo và ảnh (phần code do lượt làm dở trước, đã soát đọc từng đoạn và kiểm chạy). Bốn file `Fonts/*SDF.asset` đã bị sửa từ trước vòng (git status lúc bắt đầu), Unity ghi thêm khi Play; để nguyên.

## 5. Việc chưa làm được / giới hạn / chỗ lệch kế hoạch
1. **Cái chết không do Bà Peake tự đuổi bắt.** Tôi gọi trực tiếp `HousekeeperAI.KillRoutine` (đường giết thật của game) bằng reflection. Lần ban ngày bà đang bị `SetSuspended`, lần ban đêm bà ở xa sân trước; chưa kiểm cảnh bà tự tìm và bắt người chơi.
2. **Menu bấm bằng `Button.onClick.Invoke()`**, không phải click chuột thật, và tôi không chụp màn Intro chữ; chỉ xác nhận sau đó vào `Playing` đúng chỗ.
3. **Ảnh bức vẽ biến mất không chứng minh được bằng mắt** (xem mục 2) — chỉ có số đo.
4. **`Restore` luôn đặt người chơi về cạnh giường Nhà Hale** (`PlacePlayerAtHaleSpawn`) thay vì vị trí lưu, vì `CheckpointManager.Restore` đã bị bỏ qua ở bản B. Hiện khớp vì lưu xảy ra khi ngủ ở giường; nếu sau này có điểm lưu ở nơi khác thì cần lưu vị trí riêng. Chưa kiểm trường hợp Continue từ save tự lưu lúc đang đứng chỗ khác.
5. **Lệch phạm vi nhỏ:** `BlackwoodHUD.cs` (lượt làm dở trước) ngoài sửa font còn dời `Prompt`/`Subtitle` lên cao và `Toast` xuống dưới (−195…−260) để thông báo không đè khung HUD M0 góc phải trên. Kế hoạch không nêu mục này; tôi giữ lại vì việc dời cần cho HUD đọc được, nhưng người chấm nên cân nhắc. Tôi không có bản gốc để tách chính xác phần nào do vòng này.
6. **Ván mới luôn vào bản B** (`NewGame()` và `GameManager.NewGame()` đều đặt `VerticalSliceM0 = true`), nên chiến dịch 5 ngày cũ không còn vào được từ Ván mới; đây là hệ quả đúng yêu cầu mục 1, nhưng chưa chạy hồi quy chế độ cũ (`VerticalSliceM0 = false`) trong Play. `SpawnPoint` gốc không bị dời.
7. `MainMenuController.cs` có vài dòng dùng xuống dòng LF lẫn CRLF (do lượt sửa trước); không ảnh hưởng biên dịch.
8. Không chạy dotnet test (vòng này không đụng `Tools/StoryLogic`).

## 6. Kết quả cổng tự kiểm tra (`orch_gate.py check R5a`)

```text
GATE R5a: PASS  (24/24 mục đạt, 21:45:27)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/R5a_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scenes/BW_Main.unity
  [PASS] có thay đổi: Assets/BlackwoodManor/Editor/BlackwoodM0Builder.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/R5a_gemini_report.md
  [PASS] ảnh Temp/Blackwood/r5a/*.png ≥ 4
  [PASS] ảnh chụp mới trong vòng: r5a_spawn.png
  [PASS] ảnh chụp mới trong vòng: r5a_death.png
  [PASS] ảnh chụp mới trong vòng: r5a_respawn.png
  [PASS] ảnh chụp mới trong vòng: r5a_loaded.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/R5a_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: campaignConfig
  [PASS] báo cáo có mục/chữ: ownedCounters
  [PASS] báo cáo có mục/chữ: collectedIds
  [PASS] báo cáo có mục/chữ: BeVietnamPro
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: slot 2
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```
