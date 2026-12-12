# CHANGELOG — Khóa Hồn

## Phase 0 — Khảo sát & kế hoạch (2026-11-05)
- Commit WIP của MapKinhDi lên `main` (`8def707`), tạo nhánh `feature/khoa-hon-v2`.
- Khảo sát dự án qua Unity MCP; ghi kết quả vào `PLAN.md` mục 1.
- Thêm font OFL Be Vietnam Pro + Noto Serif và 4 TMP Font Asset Dynamic trong `Assets/_KhoaHon/Fonts/`; đã kiểm chứng hiển thị dấu tiếng Việt.
- Tạo `CLAUDE.md`, `Docs/KhoaHon/PLAN.md`, `ASSETS_NEEDED.md`, `CHANGELOG.md`.
- Chưa sửa scene hay code gameplay nào.

## Phase 1 — Greybox & điều khiển (2026-11-05)
- Scene mới `Assets/_KhoaHon/Scenes/KH_Main.unity` (đã thêm vào Build Settings sau `SampleScene`), dựng hoàn toàn bằng công cụ `KhoaHon/Build/2. Greybox Scene KH_Main`:
  - Sân, cổng, hàng rào, đường 270 m, xe `Prop_Car_A`.
  - Biệt thự 2 tầng, 10 phòng (`Room_*` có `RoomMarker`), cầu thang lên tầng 2 (dốc collider + bậc hiển thị), cửa bản lề.
  - Hầm: cầu thang đá sâu 10 m, chiếu nghỉ + đống đá sập 2009, hành lang, xà lim, sảnh tế bát giác.
  - NavMesh có area mới `Floor2` (index 3 trong NavMeshAreas): tầng 2 + nửa trên cầu thang.
- Player: bản sao Player/Canvas/DeathScreenManager/EventSystem/SpawnPoint từ MapKinhDi (không lưu scene nguồn) → prefab `KH_Player.prefab`. Hotbar: Đèn pin · Máy ghi âm · Máy ảnh film · Xà beng (Radar gỡ khỏi hotbar chiến dịch).
- Code mới (`Assets/_KhoaHon/Scripts`):
  - Core: StoryFlags, GameEvents, SaveData/SaveSystem, GameManager, Checkpoint/CheckpointManager, HUD, ModalUI, TextTable, UIStyle, FlagActivator, RoomMarker.
  - Interaction: PlayerInteractor (E, 2.2 m), DoorInteractable (khóa/chìa, mở ra xa người chơi), Pickup, ReadableDocument + DocumentReaderUI, InfoInteractable, StoryTrigger, KeyRing.
  - Items: BatteryPool, FilmStock, FlashlightBatteryDrain (hook, không sửa FlashlightItem), Recorder/FilmCamera/Crowbar (cầm được), HotbarGate, RelicInventory, ToolsConfig.
  - Notebook: NotebookManager + NotebookUI 5 tab, dữ liệu Document/Tape/Talisman/Relic/PhotoClue, KhoaHonDatabase.
  - Debug: KhoaHonCheatPanel (F10), KhoaHonAutoWalker.
- Dữ liệu: văn bản PROMPT mục 8 (tài liệu 1921–2009, 3 băng của Quân, 5 kỷ vật + 5 trang bùa, ảnh Quân gửi), TextTable tiếng Việt.
- Code dùng chung bị sửa: chỉ thêm `Recorder, FilmCamera, Crowbar` vào cuối enum `ItemType`.
- Test EditMode: 10 test (`Assets/_KhoaHon/Tests/Editor/KhoaHonCoreTests.cs`).

## Hướng B — dùng map cũ, AI mới, model Blender (2026-11-05)
- `KH_Main` giờ là bản sao `MapKinhDi_Ver1`, dựng bằng `KhoaHon/Build/3. Convert MapKinhDi → KH_Main (Hướng B)`. Greybox Phase 1 giữ ở `KH_Greybox.unity`. File map gốc không bị sửa.
- Bố cục 10 phòng + hầm đặt trong biệt thự Villa1 (xem PLAN.md mục 10). Cửa gốc được chuyển thành cửa tương tác, tầng 2 chia phòng bằng mảnh tường gốc, vá 3 lỗ sàn hư, gỡ rào chắn cầu thang của bản demo, thêm dốc vô hình cho cầu thang chữ U.
- Bà Quản Gia thay GhostAI demo: `HousekeeperBrain` (thuần, 11 test) + `HousekeeperAI` với tuần tra 16 waypoint, nghi ngờ (tiếng động, đèn pin rọi mặt), truy sát ×1.15 runSpeed, choáng (flash 3 s / lược 20 s), chế độ yếu, bắt → jumpscare → màn hình chết → hồi sinh ở checkpoint. Chỉ hoạt động ở area Floor2.
- Trốn tủ / gầm giường (`HidingSpot`, 6 chỗ) + nín thở (`BreathHold`) + tiếng bước chân/chạy (`PlayerNoiseEmitter`).
- Model `civilian_girl` mặc áo bà ba đen (thân, vạt, tay), tóc dài, chùm chìa khóa, da tái, mắt đục; Animator Idle/Walk/Run.
- Blender (chạy nền): 22 model đạo cụ + icon hotbar + ảnh xem trước (`Tools/Blender/khoahon_props.py`). Vật cầm tay (máy ghi âm, máy ảnh, xà beng) dùng model Blender.
- Âm thanh tự tổng hợp (`KhoaHonAudioSynth`): chùm chìa khóa kéo lê, hát ru "ầu ơ" (giai điệu tự viết), nhịp truy đuổi, thì thầm "chạy đi".
- Ánh sáng: nến leo lét ở Phòng Thờ (`CandleFlicker`), đèn chập chờn ở hành lang tầng 2, ánh trăng rọi qua cửa sổ sảnh.
- Test EditMode: 21/21.

## Bản kinh dị + giao diện kiểu game Steam (2026-11-05)
- **Luồng vào game như game thương mại** (`Scripts/UI`): màn cảnh báo nội dung → chỉnh độ sáng (lần đầu) → menu chính điện ảnh (biệt thự gothic trong đêm, cửa sổ đỏ ánh máu, sét chớp, nhạc hộp nhạc, tiêu đề chập chờn) → intro chữ gõ → vào game. Nút: Tiếp tục · Trò chơi mới · Cài đặt · Thông tin · Thoát, hộp xác nhận.
- **Cài đặt đầy đủ** 4 tab — Hình ảnh (chế độ màn hình, độ phân giải, VSync, giới hạn FPS, chất lượng, FOV, làm mờ chuyển động, nhiễu hạt), Âm thanh (Tổng/Nhạc/Hiệu ứng/Môi trường/Giọng nói, phụ đề), Điều khiển (độ nhạy, bảng phím), Hiển thị (độ sáng, FPS, ngôn ngữ). Lưu PlayerPrefs; nút Mặc định/Áp dụng/Quay lại.
- **Menu tạm dừng (Esc)**: Tiếp tục · Cài đặt · Tải lại điểm lưu · Về menu chính · Thoát. HUD tối giản: chấm tâm phóng to khi nhắm vật, thanh pin 5 ô, đếm FPS.
- **Hậu kỳ kinh dị** (`KH_HorrorVolume` + `HorrorPostFX`): vignette, quang sai, nhiễu hạt, méo ống kính tăng khi bà Quản Gia lại gần; nhịp đỏ + tim đập khi bị truy sát.
- **Máu me**: ~90 vết máu (vũng, vệt kéo, dấu tay, dấu tay trẻ con, máu chảy trên tường) đặt theo cốt truyện từng phòng; máu nhỏ giọt (particle) ở 5 điểm; sọ + xương lòi ra từ vách đường hầm (8 phu hồ), đống xương và móc treo trong sảnh tế; xác Quân bọc vải liệm thấm máu (model Blender `KH_XacQuan`) nằm trong vũng máu ở xà lim.
- **Bà Quản Gia đáng sợ hơn**: máu thấm vào texture áo bà ba và da (mắt chảy máu, vạt áo đẫm máu), mắt đen ánh đỏ, dáng đi khập khiễng/giật cổ (`HousekeeperCreep`), tiếng thở, tiếng thét, nhạc truy đuổi mới; jumpscare mặt 3D áp sát ống kính + nhiễu đỏ + rung → màn "BẠN ĐÃ CHẾT" tiếng Việt.
- **Âm thanh tự tổng hợp mới** (15 file): không khí nhà cũ, tiếng gõ/kẽo kẹt/thì thầm/đập cửa ngẫu nhiên sau lưng (dày hơn khi tỉnh táo thấp), stinger khi bị phát hiện, tim đập nhanh, jumpscare, hộp nhạc menu, âm UI.
- Sửa: ảnh ma chụp người thật của `DeathScreenManager` cũ không còn hiện (tắt RawImage + tắt tiếng hét cũ, không sửa file gốc); ký tự `▮ ● →` không có trong font được thay.
- Test EditMode: 21/21. Console 0 lỗi.


## Blackwood A — Đa ngôn ngữ + nội dung kịch bản mới (2026-11-07)
- Kịch bản mới `Kich_Ban_Game.docx` (Blackwood Manor: The Soul-Lock Curse). Định danh nội bộ giữ nguyên (`StoryFlag`, `Hanh`, id asset) để không vỡ save/test; chỉ đổi nội dung hiển thị. Ánh xạ kỷ vật: Moc → búp bê Annabelle, Thuy → thư khách trọ, Tho → lược Mrs. Peake (giữ choáng 20 s), Kim → búa Thomas, Hoa → giày Isabella (bài chú thứ 5).
- `Loc` (Core/Localization.cs): ngôn ngữ Việt/Anh, mặc định Việt, lưu PlayerPrefs `kh_lang`, sự kiện `Changed`.
- `TextTable` có cột `en`; `NotebookSource` có `titleEn/bodyEn`; `TapeData.Line.textEn`, `RelicData.pickupLineEn`, `TalismanData.chantLinesEn`.
- Toàn bộ chữ song ngữ nằm ở `Editor/KhoaHonContent.cs`; `KhoaHonDataBuilder` đọc từ đó (175 key, 9 tài liệu, 3 băng, 5 kỷ vật + 5 trang Vademecum, thoại Lord Blackwood, 3 kết).
- `CharacterProfile` (Evelyn, Alex) + `PlayerCharacter`; `GameManager.Character`, `GameFlow.PendingCharacter`; `SaveData` v2 có `character` (v1 tự chuyển, mặc định Evelyn). Intro theo nhân vật.
- Cài đặt: chọn Tiếng Việt / English, đổi ngay; menu chính và menu tạm dừng dựng lại sau khi đóng Cài đặt.
- Test: 27/27 (thêm 6 `LocalizationTests`). Ảnh: `Temp/KhoaHon/a_boot.png`, `a_settings_en.png`, `a_menu_en.png`.

## Blackwood B — Nâng đồ họa URP (2026-11-07)
- Giữ URP (người dùng chọn). Không sửa `Assets/Settings/*`: tạo bản riêng bằng `KhoaHon/Build/4. Graphics (URP + Quality)` (`KhoaHonGraphicsBuilder`).
  - `Assets/_KhoaHon/Settings/KH_Renderer.asset` (Forward+): SSAO chất lượng cao, Decal, **sương thể tích**.
  - `KH_URP_Low/Medium/High/Ultra`: bóng 1024→4096 (đèn phụ tới 8192), khoảng cách 25→70 m, 2→4 cascade, soft shadow; STP cho High/Ultra, render scale 0.75/0.85/1/1.
  - QualitySettings thêm Low/Medium/High/Ultra (Mobile/PC giữ nguyên), mặc định Standalone = High. Cài đặt chỉ hiện 4 mức mới, lưu theo tên (`kh_quality_name`).
- Sương thể tích tự viết cho Render Graph: `Scripts/Rendering/KHVolumetricFogFeature.cs` + `KHVolumetricFog` (VolumeComponent) + `Shaders/KH_VolumetricFog.shader`. Raymarch nửa độ phân giải, tán xạ ánh trăng có bóng (tia sáng qua cửa sổ) và đèn phụ Forward+ (chùm đèn pin, đèn treo), blur giữ cạnh theo depth, trộn `Blend One SrcAlpha`. Bỏ 0,8 m đầu và kẹp suy giảm gần nguồn để không chói ở tay cầm đèn. Chất lượng theo mức đồ họa.
- Hậu kỳ `KH_HorrorVolume`: thêm Lift/Gamma/Gain, Split Toning (bóng lạnh, sáng ấm), Bloom chất lượng cao + lens dirt sinh thủ tục, DoF Bokeh (tự bật khi đọc tài liệu/sổ tay hoặc `HorrorPostFX.CinematicFocus`). Các Volume toàn cục cũ của MapKinhDi/greybox bị tắt — chỉ còn 1 profile.
- Converter: đèn treo tầng 2 có bóng mềm; trăng lạnh bóng mềm; ambient gần đen; LightingSettings riêng `KH_LightingSettings` (không còn trỏ vào Flooded_Grounds); bake 40 reflection probe thành cubemap riêng (`Textures/Probes`, chế độ Custom).
- Quyết định: máu vẫn là quad URP Lit (giữ độ bóng ướt; Decal Shader Graph mặc định không có smoothness). Decal để dành cho chữ máu/dấu chân night vision (Phase D). Chưa bake GI/APV (scene ~2.300 prefab Flooded_Grounds, bake rất lâu) — ánh sáng trực tiếp realtime phù hợp phong cách "một nguồn sáng".
- Đo: editor 1080p mức High ~51 fps trên RTX 3050 Laptop. Test 27/27. Ảnh: `Temp/KhoaHon/b2_hall.png`, `b2_f2.png`, `b_fog_dense.png` (thử mật độ cao).

## Blackwood C — Lớp giải đố (2026-11-08)
- Logic thuần + test: `Scripts/Puzzles/PuzzleLogic.cs` (`SafeLock`, `AltarPuzzle`); `Tests/Editor/PuzzleTests.cs` (5 test).
- `SafeKeypad`: két 4 vòng số ở Phòng Làm Việc, mã 1921 (ảnh gia tộc). UI lớp trên cùng: A/D chọn vòng, W/S/cuộn chuột/gõ số, Enter thử; sai 3 lần hiện gợi ý "năm cơ nghiệp bắt đầu". Mở xong nhấn E lấy đồ (Pickup không hình: chìa khóa cầu thang + Vademecum tập I + bản thiết kế hầm, tự mở tài liệu). Cờ `SafeOpened`.
- `CandleStand` ×5 + `CandleAltar` ở Phòng Thờ: mỗi bệ dưới một tấm bia tên Mắt Trận (Annabelle, Vị khách không tên, Eleanor Peake, Thomas Hale, Isabella). Chọn trang Vademecum trong túi; đúng → nến bùng sáng; sai → nến tắt, −8 lý trí, tiếng động bán kính 14 m (Mrs. Peake nghe được). Đủ 5 → nhà rung (`CameraShake`), 5 xích rơi bằng vật lý, `CellarOpened` + Stage3 + lưu tại CP_Shrine.
- `TapePlayer`: phát băng (rè + clip nếu có + phụ đề "Julian:" theo thời gian), vẫn đi lại được, dừng khi chết/tạm dừng, nghe hết hồi lý trí. Sổ tay: chọn băng + [Space]/Enter để phát.
- `PryableWindow` ở cửa sổ sảnh (đóng ván): cần xà beng → hỏi xác nhận → `EndingDirector.Play(Coward)`.
- `EndingDirector` (bản đầu): đặt cờ kết, lưu thành tích `kh_ending_*`, hook cutscene cho Phase F, màn chữ kết (tiêu đề, lời kể, thống kê thời gian/số lần chết/tài liệu), xóa save rồi về menu.
- Âm thanh tổng hợp mới (`KhoaHonAudioSynthPuzzle.cs`): rè băng, click, núm két, mở két, sai mã, rung nhà, xích đứt, nến bùng/tắt, nạy cửa sổ.
- Sửa: lỗi `GetComponent<Rigidbody>() ?? AddComponent` (null giả của Unity) khiến xích không rơi.
- Ghi nhận cho Phase D: bàn thờ còn dáng Á Đông (bài vị sơn đỏ, đài sen) và các vệt máu nhỏ giọt trên cửa sổ trông như thanh nhựa → thay bằng bia đồng + giá nến sắt kiểu phương Tây, làm lại vệt máu.
- Test 32/32. Ảnh: `Temp/KhoaHon/c_safe_wrong.png`, `c_altar_choice.png`, `c_altar_lit.png`, `c_tape2.png`, `c_flee_confirm.png`, `c_ending_coward.png`.

## Blackwood D — Hai nhân vật và công cụ riêng (2026-11-08)
- **Màn chọn nhân vật** (sau Trò chơi mới): 2 thẻ Evelyn / Alex (tên, vai trò, động cơ, công cụ, icon). `GameFlow.PendingCharacter`; nạp save tự lấy nhân vật trước khi thanh đồ khởi tạo. `CharacterLoadout` (thứ tự −150) gán slot 2–4 theo `CharacterProfile.hotbar`; slot 1 đèn pin không đụng.
- **Evelyn**: máy ghi âm định hướng (`RecorderItem`): khi nghe, tiếng chìa khóa của Mrs. Peake pan trái/phải theo hướng + to dần khi gần, la bàn EVP trên HUD, thỉnh thoảng bắt được giọng EVP. Máy ảnh film có flash (`FilmCameraItem`, tốn phim, làm choáng). **Sơ đồ trinh thám** (phím M, `DetectiveMindMap`): bảng ghim 15 manh mối, 11 sợi chỉ đỏ có chú thích suy luận.
- **Alex**: `ItemType.Phone`, `ItemType.NightVision` (thêm cuối enum). Điện thoại: flash tốn pin, cầm thì khung livestream phóng to. **Livestream** (`LivestreamChat` + logic thuần `ChatDirector`): LIVE, số người xem tăng theo độ sâu, người xem trêu chọc/sợ hãi theo tầng, tài khoản ma (chữ đỏ) báo trước khi Mrs. Peake đến gần hoặc đang săn (từ tầng 2). Máy quay nhìn đêm (`NightVisionItem`): khuếch đại sáng, tông xanh, hạt, đèn hồng ngoại, tốn pin, hiện **dấu vết ẩn** (`HiddenInk`): dấu chân huỳnh quang Sảnh → nắp hầm, chữ "1921", lời cảnh báo của Julian.
- `FlashUtil` dùng chung cho 2 loại flash (nón 30°, tầm 9 m, kiểm tra che khuất → `HousekeeperAI.OnFlashed`). Tham số mới trong `ToolsConfig`.
- **Model Blender mới** (`Tools/Blender/blackwood_props.py`, `KH_BW_*`): bia đồng, giá nến sắt rèn, Vademecum, Khối Cổ Vật, điện thoại, máy quay, xe sedan, biển báo, máy chữ, bóng ma Lord Blackwood. Phòng thờ đổi sang kiểu phương Tây (13 bia đồng treo tường, giá nến sắt, tủ gỗ sồi + khăn đỏ).
- **Sửa lỗi lớn**: camera người chơi (từ MapKinhDi) tắt `renderPostProcessing` và không có tag MainCamera → mọi hậu kỳ chưa từng hiện khi chơi. Converter bật lại + khóa cứng trong `KhoaHonSettings.ApplyLive`. Cân lại tông màu: Tonemapping Neutral (ACES làm tối/ám xanh), phơi sáng nền +0.9, tắt Split Toning/LGG/SMH.
- Test 35/35 (thêm `ChatDirectorTests`). Ảnh: `Temp/KhoaHon/d_alex_phone.png`, `d_nv_pp.png`, `d_evelyn_compass.png`, `d_mindmap.png`, `d_grade_test1.png`, `d_bw_preview.png`.

## Blackwood E — Lý trí ẩn & Mrs. Peake (2026-11-08)
- `Sanity/SanityModel` (thuần, 4 test) + `SanitySystem`: lý trí 5–100 không có thanh hiển thị. Giảm trong bóng tối (0.35/s), nhìn thẳng Mrs. Peake (3.5/s), bị săn (1.2/s); trốn trong tối không giảm; chỗ sáng (đèn pin bật hoặc gần đèn) hồi 0.6/s tới 75. 4 bậc → `GameEvents.SanityTierChanged`.
- Hiệu ứng: quang sai dao động + nhịp tim to dần khi lý trí thấp (HorrorPostFX), bóng người thoáng qua ở rìa tầm nhìn biến mất khi quay sang nhìn, ảo thanh tiếng chìa khóa một bên tai (bậc 2–3).
- `NoisyProp` (5 đồ vật ở hành lang tầng 2) + `PlayerPushProps` (người chơi xô ngã đồ, chạy thì mạnh hơn) → tiếng động bán kính 11 m → Mrs. Peake nghi ngờ. Đã kiểm chứng: xô ấm đổ → bà tới và bắt người chơi.
- Âm thanh mới: `sfx_prop_clatter`, `sfx_prop_thud`.
- Test 39/39.

## Blackwood F — Cutscene & 3 kết thúc (2026-11-08)
- `Sequences/CutsceneKit`: camera điện ảnh tạm thời (tắt camera + điều khiển người chơi, ẩn HUD/thanh đồ), letterbox, màn mờ đen/trắng, phụ đề cutscene, hình người tối.
- **Giai đoạn 0 — vòng lặp cổng** (`GateLoopSequence`, chạy sau chữ mở đầu của Trò chơi mới): ngồi trong xe sedan (model Blender) trên đường z=−18, giữ W lái / S phanh / chuột nhìn quanh, đèn pha có bóng xuyên sương dày (Volume riêng). Lần 1 bóng phụ nữ giữa đường → phanh rít → tỉnh dậy trước cổng; lần 2 ba biển báo đổi thành tên người mất tích + radio khóc; lần 3 chết máy, đèn tắt, 2 cánh cổng sắt tự mở. Cờ GateLoop1–3. Đã kiểm chứng chạy trọn vẹn và trao quyền điều khiển trước bậc thềm dinh thự.
- **Xà lim**: `JulianBody` — xem thi thể Julian → dòng chữ khắc, phản ứng riêng của Alex/Evelyn, nhận chiếc còi (FoundQuan, HasWhistle), −12 lý trí.
- **Sảnh Tế** (`RitualSequence`): Khối Cổ Vật obsidian lơ lửng xoay trên vạc, bóng ma Lord Blackwood (vật liệu bán trong suốt phát sáng). Bước vào → 4 câu đàm phán với góc máy riêng (thoại riêng khi nói với Alex), DoF lấy nét theo chủ thể (`HorrorPostFX.FocusDistance`), rồi bảng lựa chọn. `EndingRules` (thuần, 2 test): Kết 1 cần đủ 5 kỷ vật + búa Thomas; Kết 2 cần bài chú thứ năm.
- **3 kết** (`EndingCutscenes` → `EndingDirector.CutsceneHook`, có lưới an toàn timeout):
  - I Giải thoát: kỷ vật vào vạc, lửa bùng, Cổ Vật vỡ (chớp trắng, rung), Lord tan biến, nhà rung → bình minh ngoài dinh thự (Volume trời quang).
  - II Tân Chủ Nhân: đọc ngược bài chú thứ năm (chữ đỏ), oan hồn quỳ → "Vài tháng sau": cửa sổ tầng 2 có bóng người, xe đỗ trước cổng, "Vào đi…".
  - Ẩn Kẻ Hèn Nhát: lái xe lúc 2 giờ sáng, quay lại thấy bóng quản gia ở ghế sau → Phòng 13 bệnh viện tâm thần (dựng trong converter, hình bát giác cào trên tường, tiếng cào).
- Đếm số lần chết cho màn thống kê (`kh_deaths_run`, reset khi chơi mới).
- Âm thanh mới: động cơ, phanh rít, chết máy, radio khóc, tiếng cào, Cổ Vật vỡ.
- Sửa: camera cutscene là con của xe nên bị xóa theo xe (kết ẩn kẹt màn đen).
- Test 41/41. Ảnh: `Temp/KhoaHon/f_gate1.png`, `f_gate3.png`, `f_after_gate.png`, `f_lord2.png`, `f_choice.png`, `f_nm1.png`, `f_release_end.png`.

## Blackwood G — Giao diện & hệ thống chuẩn Steam (2026-11-08)
- **3 ô lưu** (`SaveSystem`): `khoahon_save_{0..2}.json`, ô hiện tại nhớ trong PlayerPrefs, file cũ tự chuyển sang ô 1. Save thêm `savedAtTicks` + `playSeconds` (GameManager đếm giờ chơi).
- **Menu chính**: Tiếp tục (ô mới nhất) · Trò chơi mới (chọn ô → hỏi ghi đè → chọn nhân vật) · Tải trò chơi (danh sách ô: nhân vật, chương, giờ chơi, ngày lưu) · Cài đặt · Thêm · Thoát.
- **Thêm**: 3 thẻ kết thúc (khóa/mở), 11 thành tựu (`AchievementService`, có `IAchievementBackend` để gắn Steamworks sau), credits cuộn dọc.
- **Màn tải** (`LoadingScreen`): nạp scene bất đồng bộ, tên dinh thự, mẹo chơi ngẫu nhiên (9 mẹo), thanh tiến trình, mờ dần — dùng cho Trò chơi mới/Tiếp tục/Tải/Về menu/Kết thúc.
- **Cài đặt**: thêm Sương thể tích bật/tắt, nhóm Hỗ trợ (cỡ phụ đề 100/125/150%, rung camera bật/tắt).
- Tên vật phẩm trên thanh đồ theo ngôn ngữ (bản sao ItemData lúc chạy, không ghi asset; đổi ngôn ngữ cập nhật ngay). `HotbarGate.ReplaceItem`.
- Thống kê màn kết dùng giờ chơi thật. Phiên bản hiển thị 1.0.
- Test 41/41. Ảnh: `Temp/KhoaHon/g_menu.png`, `g_slots.png`, `g_extras.png`, `g_loading.png`.

## Blackwood H — Build Windows (2026-11-08)
- Sửa lỗi có sẵn khiến bản build phát hành không biên dịch được: `PlayerArmIKTuningUI` chỉ tồn tại trong Editor/Development nhưng `PlayerController` và `HotbarInventory` gọi vô điều kiện → thêm bản rỗng cho bản phát hành (`IsVisible` luôn false). Không sửa PlayerController/HotbarInventory/IK.
- `KhoaHon/Build/5. Windows Build (Blackwood Manor)` (`KhoaHonBuildTool`): chỉ KH_Main, mở lại scene từ đĩa trước khi build, productName "Blackwood Manor", xuất `Builds/BlackwoodManor/BlackwoodManor.exe`.
- Kết quả: **Succeeded**, 0 lỗi, 490 cảnh báo, 1.516 MB, 73 phút (lần đầu biên dịch shader; URP Lit 6144 biến thể). Chạy thử 30 giây ở chế độ cửa sổ: không crash, Player.log không có exception (chỉ lỗi chứng chỉ mạng vô hại).
- Chưa commit: thay đổi URP tự ghi khi build (`m_Prefiltering*` trong `Assets/Settings/*`, `KH_URP_*`, preloadedAssets/batching trong ProjectSettings, LightingData).

## Blackwood I — Sửa lỗi hình ảnh: tay cầm, vật lơ lửng, máu, con ma (2026-11-08)
- **Tay cầm đồ**: `PlayerArmIK` gập ngón cho mọi vật (trước chỉ đèn pin; Radar giữ nguyên tư thế cũ). Xà beng dùng chung HandPose/IK của đèn pin, nắm kín cán (thân dày ×1.35, thép sơn đỏ sẫm `M_KH_CrowbarSteel`). Máy ghi âm, máy ảnh, điện thoại, camera quay đêm xoay đúng mặt (ống kính ra trước, màn hình về người chơi). Thông số nằm trong `TuneHeldGrips` của converter.
- **Vật lơ lửng** (`FixPlacement` chạy cuối converter): tờ biên bản 2009 dán sát cửa chính có đinh ghim (trước cách cửa 0,5 m), ván đóng cửa sổ sảnh áp mặt tường + đinh + texture gỗ thật, 13 bia tưởng niệm gắn lên bảng gỗ dựng trên bàn thờ (trước treo lơ lửng trước cửa sổ). Giấy tờ dùng texture giấy cũ có chữ viết tay (`T_PaperNote`). Balo của Julian là model Blender thật (`KH_BW_Backpack`) thay khối hộp trắng. Giá nến làm lại bằng thân tiện (bản cũ bị xoắn méo thành khối bát diện).
- **Máu**: bỏ quad chữ nhật alpha-clip; thay bằng 103 URP Decal Projector chiếu lên sàn/tường/thảm (ôm theo gờ ván, không lộ khung). Texture sinh mới (`KhoaHonBloodTextures`): vết bắn có tia + giọt nòng nọc + sương li ti, vũng loang nhiều thùy, vệt kéo lê có sọc, dấu tay tách ngón/vân in/vệt trượt, máu chảy trên tường có hạt đọng; mép mềm, viền khô sẫm, normal map theo độ dày. Thêm ~25 vết máu dọc sảnh → cầu thang → hành lang tầng 2 (tường tìm bằng raycast).
- **Con ma (Mrs. Peake)**: bỏ áo bà ba khối cứng + màu phẳng. Giữ lưới skinned và normal map gốc của civilian_girl, albedo xử lý thành xác chết kiểu Banshee (`KhoaHonBansheeTextures`): da xám tái có gân, hốc mắt thâm đen, tròng trắng đục phát sáng nhẹ, nước mắt máu, máu trào miệng xuống cổ, khoang miệng tối, tóc xám bết, quần áo vải trắng ngà bẩn đẫm máu. Dáng cao gầy (scale 0.96/1.08/0.96). `HousekeeperCreep` thêm há hàm như đang gào (hàm + môi trên, mở rộng khi truy đuổi).
- Không sửa file asset pack (texture mới ghi vào `Assets/_KhoaHon/Textures/Housekeeper`, `Textures/Gore`).
- Test 41/41. Ảnh: `Temp/KhoaHon/i_crow3.png`, `i_cam3.png`, `i_rec3.png`, `j_phone2.png`, `j_nv2.png`, `v_doc.png`, `v_plaque.png`, `n_ghost2.png`, `n_crowbar_hall.png`, `blood_preview.png`.

## Blackwood J — Nâng cấp toàn diện: tự vệ bằng đèn pin, con ma mới, giông bão, âm thanh, giao diện (2026-11-16)
- **Tự vệ bằng đèn pin** (`AI/LightExposure` thuần + 6 test): rọi thẳng tia đèn (hướng thật của bóng đèn) vào mặt Mrs. Peake trong 8,5 m → bà chậm dần (tới 42% tốc độ), đủ 1,7 s thì chói mắt choáng 3,5 s, loạng choạng lùi, sau đó còn lóa 2,2 s (chỉ thấy trong 2,5 m) và mất dấu (Suspicious) thay vì lao tới ngay. Bà "nhờn" đèn 15 s sau mỗi lần (mắt rực đỏ, vòng báo đỏ) nên không lạm dụng được; rọi làm chói tốn thêm 2,2% pin/giây. `StunCause.Light`, `HousekeeperBrain.OnBlinded`. Thông số ở `HousekeeperConfig` (nhóm "Chống lại bằng đèn pin"). Vòng tròn quanh tâm ngắm đầy dần khi rọi trúng; gợi ý hiện 2 lần đầu bị đuổi; thành tựu `first_blind`; 3 mẹo màn tải mới.
- **Con ma làm lại bằng Blender** (`Tools/Blender/housekeeper_garments.py` → `Tools/Blender/out/characters/KH_HK_Garments.fbx`): váy tang dài thời Victoria xòe có nếp, gấu rách chấm đất; khăn choàng vai bám theo thân; tóc đen dài rũ hai bên má (3 lớp, ~150 lọn dải phẳng, texture sợi alpha). `KhoaHonHousekeeperLook` gắn lưới vào đúng xương civilian_girl (tính lại bindpose theo xương gốc — lệch 0,0 cm), vẽ thân áo bó/tay dài/cổ cao + viền ren thẳng lên texture thân theo vùng UV (bàn tay vẫn là da tử thi), sinh texture vải đen sờn + normal, texture tóc. Xem trước không đụng scene: menu `KhoaHon/Build/Preview Housekeeper Look` → `Temp/KhoaHon/hk_look_*.png`. Không sửa file asset pack.
- **Chuyển động mượt**: bỏ khựng hình/random tốc độ mỗi khung; ngưỡng blend = tốc độ thật của clip (đi 1,68 m/s, chạy 5,58 m/s) và tốc độ phát khớp tốc độ di chuyển → hết trượt chân; tự xoay người mượt (không bẻ góc tức thời), giảm tốc khi quay gắt, nghiêng người vào cua; giật cổ có nội suy; khập khiễng theo quãng đường. `HousekeeperBodyIK` (IK Pass): quay đầu dõi theo người chơi, giơ hai tay che mặt về phía nguồn sáng khi bị rọi.
- **Không khí**: `StormDirector` (mưa trên mái + gió rít stereo, đục đi khi ở trong nhà; chớp dùng chính đèn trăng nên hắt qua cửa sổ thành luồng sáng trong sương, sấm đến sau), `DustMotes` (bụi chỉ hiện trong luồng đèn), `PresenceFX` (bà ở gần mà chưa thấy bạn: đèn pin nhiễu chập chờn + rè điện, hơi thở hóa khói).
- **Âm thanh**: `AudioOcclusion` (tiếng bà bị tường che thì đục), `HousekeeperFootsteps` (bước chân nặng trên sàn gỗ theo sải chân), `TensionMusic` (drone nền + cụm dây nghịch tai dâng theo mức nguy hiểm/lý trí). Clip tổng hợp mới (`KhoaHonAudioSynthAtmos`, `KhoaHonAudioSynthCombat`): mưa, gió, 3 tiếng sấm, cụm dây, drone (đều stereo), 4 bước chân, rè điện, tiếng rít khi bị rọi, tiếng thét chói mắt.
- **Giao diện**: `ObjectiveTracker` (mục tiêu theo chương ở góc trên trái, tự mờ, bấm [O] để xem lại) + thẻ phím điều khiển lần đầu vào chơi; Cài đặt thêm **Độ khó** (Dễ/Thường/Ác mộng — `Core/Difficulty`: tốc độ đuổi, tầm nhìn, thời gian rọi/nhờn đèn) và bật/tắt bụi không khí; nền menu chính chuyển mượt (bỏ 2 tấm phẳng lộ mép).
- **Chưa làm (chờ duyệt)**: gom thư mục về `Assets/BlackwoodManor` + `Assets/ThirdParty` và đổi tên đồng bộ `KhoaHon`/`KH_` → `Blackwood`/`BW_` — đụng tới quy tắc "không sửa asset pack" trong CLAUDE.md nên cần người dùng xác nhận.

## Blackwood K — Gom thư mục và đổi tên thống nhất (2026-11-17)
- `Assets/` chỉ còn `BlackwoodManor/` (code + asset của game), `ThirdParty/` (Flooded_Grounds, Abandoned_Asylum, FpsHorrorKit, civilian_girl, ZNS3D), `Plugins/`, `TextMesh Pro/`, `Resources/DOTweenSettings.asset`. Các thư mục cũ ở gốc (`_KhoaHon`, `Scripts`, `Editor`, `Audio`, `Ghost`, `Items`, `Prefabs`, `UI`, `Animation`, `Settings`, `MapKinhDi*`, `_Recovery`, terrain, báo cáo .txt) đã gộp vào `BlackwoodManor/` theo loại (script cũ → `Scripts/`, công cụ cũ → `Editor/Setup/`, scene gốc → `Scenes/Source/`, URP → `Settings/URP/`…). Di chuyển bằng `AssetDatabase.MoveAsset` nên GUID và mọi tham chiếu giữ nguyên; không sửa nội dung asset pack.
- Đổi tên: 149 asset `KH_*`/`KhoaHon*` → `BW_*`/`Blackwood*` (scene chính nay là `BW_Main.unity`), namespace `KhoaHon.*` → `Blackwood.*`, `HorrorGame.Inventory` → `Blackwood.Inventory`, `HorrorGame.Lighting` → `Blackwood.Lighting`, `HorrorAudio` → `Blackwood.PlayerAudio`, lớp `KhoaHonX` → `BlackwoodX`, `KHVolumetricFog*`/`KHButtonFX` → `BW*`, menu `Blackwood/Build/...`, shader `Hidden/Blackwood/VolumetricFog`. 173 file code được sửa đường dẫn cứng + tên. `Tools/Blender/khoahon_props.py` → `props_common.py`, FBX/icon trong `Tools/Blender/out` đổi tiền tố theo. Tài liệu chuyển sang `Docs/Blackwood/`.
- Giữ nguyên có chủ ý: khóa PlayerPrefs `kh_*`, file lưu `khoahon_save_*.json`, các lớp global cũ (`PlayerController`, `GhostAI`, `DeathScreenManager`…), tên object bên trong file FBX.
- Kiểm chứng: biên dịch 0 lỗi, test 47/47 (`Blackwood.Tests`), converter dựng lại `BW_Main` trọn vẹn (41 model Blender, 13 cửa, NavMesh, 40/40 reflection probe), chơi thử: menu → sảnh → rượt đuổi/chói mắt chạy như trước. Ảnh: `Temp/Blackwood/r_*.png`.
- Các mục lịch sử phía trên vẫn ghi đường dẫn/tên cũ (`Assets/_KhoaHon`, `KH_*`, `KhoaHon*`) — đọc theo bảng đổi tên này.

## Blackwood L — Chất liệu đạo cụ, model mới, ngoại hình người chơi, sửa lỗi vật liệu tự đổi (2026-11-17)
- **Chất liệu PBR cho toàn bộ 41 model Blender** (trước chỉ là màu phẳng): `props_common.box_uv` trải UV chiếu hộp theo kích thước thật (mét × mật độ của từng vật liệu, vân gỗ/thớ xương chạy dọc mảnh, vật nhỏ tối thiểu 2,5 lần lặp). `BlackwoodPropTextures` sinh texture lặp liền mạch cho 16 loại bề mặt (sắt gỉ rỗ, gỉ bong vảy, đồng thau xỉn xanh + xước, crôm, gỗ vân + nứt, sơn mài rạn, vải dệt, da nhăn, giấy ố, nhựa, sơn tróc, sáp chảy, đá, xương rỗ, da người, máu khô) gồm albedo riêng từng vật liệu + normal + mask (kim loại/AO/độ nhẵn), áp cho 39 vật liệu đạo cụ và thân đèn pin (khía nhám, không đụng transform/IK/đèn). Menu `Blackwood/Build/Prop Textures (regenerate)`, `Preview Props` (→ `Temp/Blackwood/props_*.png`), `2b. Import Blender Models` (chỉ nhập lại model, không dựng scene).
- **Model làm lại**: điện thoại (khung kim loại, mặt kính, cụm camera viền crôm, nút bên), máy quay đêm (ống kính nhiều nấc, vòng hồng ngoại, báng + quai da, ống ngắm, màn lật mở), ô tô sedan (biên dạng nắp máy/cốp, khoang kính thu hẹp, trụ A/B/C, hốc bánh, cản, lưới tản nhiệt, gương, tay nắm, biển số), máy chữ (40 phím tròn chân crôm, quạt cần chữ, cuộn ruy băng, trục cao su, cần xuống dòng), biển báo (bu lông), bóng ma Lord Blackwood (dáng người tiện tròn, mặt có râu quai nón, gậy; hợp thành một lớp vỏ kín bằng voxel remesh nên vật liệu trong suốt không lộ "ruột"). Màn hình điện thoại hiện giao diện livestream, màn lật máy quay hiện khung ngắm nhìn đêm (UV màn hình khít 0..1, `ScreenMaterial`).
- **Ngoại hình người chơi** (`BlackwoodPlayerLook` + `Characters/PlayerLook`): Evelyn mặc áo khoác len dài tay sơn thẳng vào bản sao texture thân (albedo/normal/mask, viền cổ tay), Alex giữ áo thun tay trần; cả hai có normal chi tiết dày cho da (lỗ chân lông, nếp) và vải (sợi dệt) nên tay nhìn sát camera không còn bệt. Đổi theo nhân vật lúc chạy, không đụng xương/IK/tư thế. Xem trước: `Blackwood/Build/Preview Player Look` → `Temp/Blackwood/pl_*.png`.
- **Sửa lỗi cũ "vật liệu tự đổi sau khi Play"**: trên Unity 6, ShaderGUI của URP chỉ giữ `_EMISSION` khi cờ GI có `RealtimeEmissive`; vật liệu tạo bằng script để `None`/`EmissiveIsBlack` nên bị tắt phát sáng và đổi blend mỗi lần Unity kiểm tra lại. Hậu quả thật: mắt Mrs. Peake không đỏ/lóe được khi bị rọi, bóng ma Lord không phát sáng. `BlackwoodMaterialUtil.Emissive` + `Validate` dùng ở mọi chỗ tạo vật liệu; Lord Blackwood chuyển sang blend Additive. Sau khi Play không còn file `.mat` nào bị ghi đè. (`M_RadarScreen` của Slot 2 cũng mất phát sáng theo lỗi này — chưa sửa vì quy tắc cô lập Slot 2; Radar không còn trên thanh đồ.)
- **Mục tiêu sau khi nạp save**: `ObjectiveTracker` tự bắt kịp chương khi nạp file lưu (trước hiện "Vào dinh thự Blackwood" dù đang ở tầng 2).
- Kiểm chứng: biên dịch 0 lỗi, test 47/47, converter dựng lại `BW_Main`. Nạp được file lưu cũ (`khoahon_save_1.json`, Alex, tầng 2) sau khi đổi tên: đúng nhân vật, chương, checkpoint, thanh đồ. Chơi mới với Evelyn qua trọn intro → cổng; đi qua 6 checkpoint: 67–79 FPS trong Editor. Rọi đèn vào Mrs. Peake: độ chói đầy → che mặt → choáng → nhờn đèn. Ảnh: `Temp/Blackwood/props_*.png`, `pl_*.png`, `v5_*.png`, `v6_hk_*.png`, `t_tour_*.png`.
- Lưu ý khi test: game tự lưu đè slot đang chơi (khi chết, khi qua checkpoint) — thử trên bản chép (slot 2), không thử trên save thật.

## Blackwood M — Chơi thử trọn game tự động, sửa lỗi vặt (2026-11-17)
- **Tờ biên bản trên cửa chính** không còn lơ lửng giữa khung cửa khi cửa mở: giấy (kèm đinh ghim) là con của bản lề cánh cửa nó dán lên, cửa sập sau lưng thì tờ giấy nằm đúng mặt trong cánh cửa.
- **Chơi thử tự động** (`Editor/BlackwoodPlaytest`, menu `Blackwood/Test/...`): đi trọn từ menu → cổng → cửa chính → két sắt (1921) → cửa cầu thang → 5 kỷ vật → trốn tủ khi Mrs. Peake đứng ngoài → bàn thờ nến → hầm → thi thể Julian → đàm phán với Lord Blackwood → kết thúc → về menu, bằng đúng các tương tác thật; kiểm tra cờ/chương/chìa sau từng bước, đếm lỗi Console, chụp ảnh mốc. Kết quả: Evelyn/Giải thoát 36/36, Alex/Tân Chủ Nhân 36/36, kết ẩn (cửa sổ) 11/11, đi bộ thật qua 15 chặng 18/19 (bước còn lại do điểm đích đặt lẫn vào giường, đã sửa). 0 lỗi Console, 0 lần chết. Chạy trên slot lưu 2 — không đụng save thật.
- **Hộp xác nhận "bỏ trốn qua cửa sổ" không bấm được**: trong lúc chơi, hộp này không mở khóa chuột và không chặn điều khiển (mỗi lần bấm chuột PlayerController lại khóa chuột). Nay mở qua `ModalUI` khi đang chơi/tạm dừng, Esc = Không, menu tạm dừng nhường phím Esc.
- **Vật lún sàn / đặt sai** (`BlackwoodAudit` dò, converter `Settle` sửa): búp bê kỷ vật lún 21 cm (chỉ ló đầu), két sắt lún 45 cm, búa của Thomas cắm đứng xuống sàn (nay nằm nghiêng), lược lún vào bàn, băng cassette lơ lửng 4 cm; "đèn bàn" là đèn chùm treo nằm dưới gầm bàn → thay bằng cây nến trên mặt bàn.
- **Đồ nhặt là hộp vàng giữ chỗ** → model Blender thật: pin cỡ D, hộp phim 35 mm, băng cassette (nhãn giấy, ô kính, 2 lõi), tờ báo 1953 gấp quăn.
- **Bóng đổ**: 17 đèn điểm/đèn chiếu cùng đổ bóng (84 shadow map > atlas 4096) làm URP bóp độ phân giải mỗi khung — Console báo 6.021 lần trong một lượt chơi. `Rendering/ShadowBudget` chỉ cho 2 đèn điểm + 2 đèn chiếu gần camera đang hiển thị nhất đổ bóng (kể cả menu, cảnh cắt); đèn pin không bị đụng.
- **Cầu thang chữ U**: NavMesh (leo 0,75 m) cho Mrs. Peake đi tắt trèo qua đầu vách giữa hai vế thang; thêm tấm chặn vô hình dọc vách, đường NavMesh giờ đi qua chiếu nghỉ.
- **Âm thanh** (đo bằng số: đỉnh, RMS, DC, cắt đỉnh, tiếng tách chỗ nối vòng lặp): `sfx_jumpscare` bị cắt đỉnh, `jumpscare_scream` cũ quá to (RMS −2,5 dB, gần sóng vuông) → hạ còn −10 dB và lọc bớt phần chói; khử lệch DC. Bộ tổng hợp có tầng master (khử DC + giới hạn −1 dBFS) nên clip sinh mới không bao giờ cắt đỉnh. Mọi vòng lặp nối mượt. Sau sửa: 0/186 file có vấn đề.
- **Lỗi khác**: nguồn tiếng rít của Mrs. Peake tạo bằng `AddComponent` tự phát khi chưa có clip (cảnh báo "Only custom filters…") → tạo sẵn trong builder; converter từng dừng giữa chừng vì Windows khóa file `T_PaperNote.png` (IOException 1224) → mọi chỗ ghi PNG dùng `BlackwoodDataBuilder.WriteBytesIfChanged` (bỏ qua nếu không đổi, thử lại khi bị khóa); Build Settings để `SampleScene` demo đứng đầu → `BW_Main` đứng đầu, scene cũ tắt; component mất script trong `BW_Player.prefab` (greybox); màn hình Radar mất phát sáng (cờ GI) — quy tắc không đụng Slot 2 được người dùng bỏ; bóng ma Lord bớt chói, nền chữ lựa chọn ở Sảnh Tế tối hơn cho dễ đọc, bỏ viền răng cưa ở băng mũ.
- Kiểm chứng chữ: 397 khóa TextTable đủ tiếng Việt + tiếng Anh, mọi khóa dùng trong code đều có.

## Blackwood N — Pin riêng cho từng dụng cụ, sửa đèn pin, trang phục 3D người chơi, soát âm thanh (2026-11-17)
- **Đèn pin hết pin vẫn sáng / không tắt được / đổi slot vẫn sáng** — nguyên nhân: coroutine tăng sáng của `FlashlightItem` chạy xong mới đặt cường độ tối đa, đè lên lệnh tắt của hệ thống pin; nhịp chập chờn khi pin yếu (và khi Mrs. Peake ở gần) "khôi phục" bằng cách bật lại đèn. Nay `SetLightStateImmediate` dừng coroutine trước, coroutine kết thúc bằng trạng thái hiện tại, chập chờn tách thành `SetFlicker` (không đổi trạng thái bật). Hết pin thì đèn tắt hẳn, bấm lại chỉ nghe tiếng công tắc + gợi ý; đổi slot thì tắt. Không đụng IK/tư thế/vị trí/thông số đèn.
- **Pin riêng cho từng dụng cụ** (`Items/PowerCells`, thuần + 6 test): đèn pin = pin đại D, máy ghi âm = pin tiểu AA, điện thoại = sạc dự phòng (đèn flash + hao nhẹ khi cầm, hết thì màn hình tắt), kính nhìn đêm = pin máy quay. HUD hiện thanh pin của dụng cụ đang cầm + số pin dự phòng. **Phím R** thay pin (`Items/BatteryReload`, 1,1 s, tiếng tháo/lắp), hết dự phòng thì báo phải đi tìm; đang bật đèn mà thay (pin yếu) thì lắp xong đèn tự sáng lại, dòng gợi ý "nhấn [R]" tự tắt khi đã thay. Mỗi nhân vật bắt đầu với 1 viên dự phòng mỗi loại.
- **Hết pin nhanh**: trước đây mọi dụng cụ ăn chung một cục pin (kính nhìn đêm của Alex 1,1 %/s + rọi Mrs. Peake 2,2 %/s rút cạn đèn pin). Nay đèn pin 1/6 %/s (≈ 10 phút liên tục), rọi Mrs. Peake 0,5 %/s, máy ghi âm 0,2 %/s, kính nhìn đêm 0,42 %/s (≈ 4 phút), flash điện thoại 4 %/lần.
- **Pin rải trong dinh thự**: 10 viên mới (2 D, 3 AA, 2 sạc dự phòng, 3 pin máy quay) đặt sát tường phòng gia nhân, phòng làm việc, phòng ngủ chủ, phòng khách, bếp, thư viện, phòng trẻ, hầm; model Blender mới `BW_BatteryAA`, `BW_PowerBank`, `BW_CamPack`. Pin của dụng cụ mà nhân vật không có thì tự ẩn. File lưu ghi điện + dự phòng từng loại (save cũ tự chuyển).
- **Trang phục 3D cho tay người chơi** (`BlackwoodPlayerGarments`): tay áo dày có cổ tay áo phồng, dựng thẳng từ lưới tay civilian_girl (giữ UV/bindpose/trọng số → khớp IK cầm đồ, không cần Blender). Alex: áo nỉ xám than + **găng tay da** (bàn tay nữ của model gốc không còn lộ), Evelyn: áo khoác len có tay áo nổi khối. Găng chỉ bật khi chơi Alex.
- **Soát âm thanh** (đo LUFS trọng số K, phân bố phổ, dò tiếng tách, mép đầu/cuối, mối nối vòng lặp + ảnh phổ từng file): tầng `Polish` mới — lọc thông cao 24 Hz (hạ âm vô ích, mối nối vòng lặp không giật), vào 1 ms/tắt 8 ms cho âm một lần (hết "tách" ở đầu/cuối, vd. `sfx_jumpscare`, `sfx_safe_tick`), hạ jumpscare/tiếng thét/rít chói/phanh xe ~3 dB (gần sóng vuông, chói tai). Sửa riêng: `sfx_safe_wrong` từng là bản sao y hệt `sfx_prop_thud` → âm chốt két bị chặn riêng (2 cú cạch + chốt rung + đùng); `sfx_scratch_loop` chỉ là tiếng xì trên 10 kHz → tiếng cào móng tay dải giữa có hạt dính-trượt; chìa khóa leng keng bớt chói; tiếng xèo khi bị rọi bớt rít; nhạc truy đuổi thêm quãng tám cho nền trầm nghe được trên loa nhỏ.
- **Lỗi giao diện**: với Alex, khung chat livestream đè lên thẻ phím điều khiển lúc mới vào game (chữ chồng nhau) → thẻ phím dời sang góc dưới phải khi có khung chat. `BlackwoodHUD.ClearSubtitle` để lại ô nền trống (gặp khi dừng băng cassette) → ẩn luôn nền.
- Kiểm chứng: biên dịch 0 lỗi; test 53/53 (thêm 6 `PowerCellsTests`); converter dựng lại `BW_Main` không cảnh báo (48 model Blender, trang phục cho 2 cánh tay, 40/40 reflection probe). Chơi thử tự động trên slot 2: Evelyn/Giải thoát 47/47, Alex/Tân Chủ Nhân 48/48, 0 lỗi Console, 0 lần chết — gồm các bước pin: cạn thì đèn tắt hẳn, bấm lại không sáng, R thay đúng, hết dự phòng không thay được, thay lúc đèn còn sáng thì lắp xong tự sáng lại, đổi slot thì tắt, (Alex) kính nhìn đêm cạn pin máy quay thì tắt và không ăn pin đèn pin. `BlackwoodAudit`: 10 viên pin mới nằm sát sàn, không lơ lửng/lún. Âm thanh soát bằng số đo + ảnh phổ, **chưa có người nghe thẩm định bằng tai**. Ảnh: `Temp/Blackwood/pl_*.png`, `pt_*_bat_swapped.png`, `audio/spec_*.png`.

## Blackwood O — Thu gọn map + sương mù, bóng ma Lord mới, âm thanh ElevenLabs (đợt 1) (2026-11-18)
- **Thu gọn map** (`BlackwoodVillaConverter.TrimPlayArea`, vùng `VisibleArea` x −45..225, z −130..100 quanh dinh thự): xóa 427 vật thể của map gốc nằm hẳn ngoài vùng (≈ 2 triệu tam giác, 101 đèn), gồm cả tầng hầm cũ `MapDuoiLongDat` dưới sân nam (1.483 renderer + 96 đèn, không ai tới được — hầm của game nằm dưới Nhà Bếp). Sương exp² 0,012 → 0,017 (còn ≈ 4 % ở 100 m) và camera người chơi chỉ vẽ tới 170 m nên ngoài vùng là sương mù. Người chơi vẫn bị chặn trong sân bởi tường vô hình có sẵn (`Bound_*`, nằm gọn trong vùng).
- **Probe phản chiếu**: 40 probe của map gốc đều nằm trong tầng hầm cũ (cách dinh thự ~100 m, không phục vụ phòng nào) → thay bằng 12 probe đặt đúng từng khu (sảnh, bếp, phòng làm việc, thư viện, 5 khu tầng 2, hầm, Sảnh Tế, sân), hộp chiếu theo kích thước phòng.
- **Bóng ma Lord Blackwood** làm lại (Blender, vì tài khoản API Tripo đang 0 credit): bỏ hai chân ghép khối, áo choàng đuôi tôm dài loe rồi rủ thành viền vải rách lơ lửng, tay áo nhiều nấc, ve áo, ngón tay; một lớp vỏ kín (voxel 6,5 mm) làm mịn 17 lượt + nếp vải bằng nhiễu (84k tam giác). `Horror/GhostFloat`: nhấp nhô, nghiêng nhẹ, hào quang phập phồng.
- **Âm thanh ElevenLabs (đợt 1, 10 file)**: mưa trên mái, gió hú, sấm gần, chùm chìa khóa kéo lê, tiếng thét Mrs. Peake, tiếng rít khi bị rọi, tiếng xèo, hơi thở khò khè, jumpscare, cửa kẽo kẹt. `BlackwoodAudioEL`: giải mã bằng Unity, cắt lặng, nối vòng, khớp độ to BS.1770 với bản tổng hợp cũ (giữ cân bằng âm lượng đã chỉnh), nén mềm cho âm có đỉnh nhọn → `Audio/EL/*.wav`; mọi công cụ nạp clip qua `BlackwoodAudioSynth.Load` (ưu tiên bản ElevenLabs). Còn ~30 hiệu ứng, 3 bản nhạc, giọng Lord Blackwood chờ đợt sau (gói miễn phí giới hạn số lượt tạo mỗi phút).
- Kiểm chứng: biên dịch 0 lỗi, test 53/53, converter dựng lại `BW_Main` (13 cửa, 12/12 probe), chơi thử tự động Evelyn/Giải thoát 47/47, 0 lỗi Console, 0 lần chết; trong Editor 107 FPS ở cổng (trước 67–79). Lần dựng đầu lỡ xóa gốc `Door` (chứa 13 cửa của dinh thự, tưởng thuộc tầng hầm) — chơi thử bắt được, đã sửa. Âm thanh soát bằng số đo, chưa có người nghe bằng tai.

## Blackwood P — Âm thanh ElevenLabs đợt 2: nhạc, giọng Lord Blackwood, toàn bộ hiệu ứng (2026-11-18)
- **Nhạc mới (ElevenLabs Music)**: chủ đề menu (hộp nhạc lệch tông + dây trầm + hợp xướng xa, 58 s), nhạc truy đuổi (trống taiko + dây tremolo + kèn đồng, 43 s), nền u ám khi khám phá (drone cello/contrabass, 43 s). Nối vòng đan chéo 2,5 s.
- **Giọng Lord Blackwood** (giọng "Romulus II — Deep, Mysterious", `eleven_v4` có chỉ dẫn diễn xuất: thì thầm, cười khẽ, thở dài): 10 câu tiếng Việt + tiếng Anh, có bản riêng cho Alex (xưng "anh", "em trai anh"). `RitualSequence` phát giọng theo ngôn ngữ đang chọn, phụ đề giữ đến hết câu, tiếng thì thầm nền nhỏ lại khi có giọng. Thiếu 3 câu (câu 3 tiếng Anh, câu 3 bản Alex cả hai thứ tiếng) vì ElevenLabs khóa gói miễn phí giữa chừng — các câu này chỉ hiện phụ đề, không lùi về câu của Evelyn (khác xưng hô).
- **Hiệu ứng ElevenLabs** thay bản tổng hợp: nền nhà, sấm xa, hát ru, stinger phát hiện, gõ cửa, thì thầm, đập cửa, tim đập, két mở/sai mã, xích đứt, vỡ Cổ Vật, nhà rung sập, cạy ván, quẹt diêm/tắt nến, cào cửa, xe chạy/phanh/chết máy, radio khóc, bấm cassette, tháo/lắp pin, đồ rơi, đèn rè, 4 biến thể bước chân Mrs. Peake. Giữ bản tổng hợp cho `sfx_safe_tick` (bản ElevenLabs là 6 tiếng tách thay vì 1) và `sfx_prop_clatter` (bản ElevenLabs gần như im lặng, chỉ còn tiếng xì) — soát bằng ảnh phổ.
- ElevenLabs: tổng cộng ~4.000/10.000 credit tháng; tài khoản miễn phí bị khóa tạo mới ("Unusual activity… Free Tier access has been disabled") sau khi chạy liên tục nhiều đợt.
- Kiểm chứng: biên dịch 0 lỗi, test 53/53, converter dựng lại `BW_Main`, chơi thử tự động Evelyn/Giải thoát 47/47 và Alex/Tân Chủ Nhân 48/48, 0 lỗi Console, 0 lần chết; cảnh Lord đàm phán dài 32–35 s (trước 24 s) do phụ đề chờ giọng đọc hết. Âm thanh soát bằng số đo + ảnh phổ, chưa có người nghe bằng tai (nhất là giọng tiếng Việt của Lord).

## Blackwood Q — Tờ biên bản trên cửa chính hết lơ lửng (2026-11-18)
- **Nguyên nhân thật**: đợt M đã gắn tờ giấy làm con của cánh cửa, nhưng nó vẫn mang cờ **Static** (do `GB.Readable` đặt). Unity gộp lưới mọi vật Static lúc chạy game (static batching) nên tờ giấy + đinh vẫn được vẽ ở chỗ cũ dù transform đã quay theo cửa → mở cửa là thấy tờ giấy đứng giữa khung cửa. Bài chạy thử cũ chỉ kiểm tra quan hệ cha–con nên không bắt được.
- Sửa: bỏ cờ Static cho tờ giấy và đinh khi gắn vào cửa; thêm bước chung trong converter bỏ cờ Static cho mọi vật con của `DoorInteractable` (sau này gắn gì lên cửa cũng không bị lại). `BlackwoodPlaytest` kiểm tra thêm cờ Static.
- Kiểm chứng: trong Play mở cửa chính — cửa xoay 100°, tờ giấy dời theo (80,00; 7,44) → (79,32; 7,90), `isPartOfStaticBatch = False`; ảnh trước/sau (`Temp/Blackwood/note_closed.png`, `note_open.png`) khung cửa trống. Chơi thử Evelyn 47/47, 0 lỗi Console.

## Blackwood R — Thân 3D riêng cho Alex (2026-11-18)
- **Nguồn model**: Tripo Studio tạo được model nhưng muốn xuất file phải mua gói trả phí, còn API Tripo đang 0 credit → dùng **TRELLIS** (Microsoft, giấy phép MIT) qua Hugging Face Space miễn phí (`Tools/Tripo/trellis_gen.py`) để dựng model từ ảnh tham chiếu Alex (`Tools/Tripo/alex_ref.png`): áo nỉ có mũ, ba lô, jean, giày, texture 2048.
- **Gắn xương trong Blender** (`Tools/Blender/alex_body.py`, chỉ đọc `civilian_girl.FBX`):
  - Bỏ tấm nền dưới chân, đưa về cùng chiều cao.
  - Nắn tay: đường tâm tay của model được đặt trùng đường xương tay khung gốc ở tư thế chữ T. Giữ bề rộng vai nam, chỉ co chiều dài nách → ngón; chỉ áp dụng từ ngang vai trở lên.
  - Lấy trọng số xương theo thân gốc (IDW 16 điểm, làm mượt 4 lượt theo cạnh lưới), rồi tháo tư thế về chữ A bằng nghịch đảo phép skin.
  - Bỏ cẳng tay + bàn tay (góc nhìn thứ nhất vẫn dùng tay gốc + tay áo/găng đã khớp IK), bề mặt mượt (không còn mặt phẳng gãy khối).
  - Tách đầu ra lưới riêng, chỉ đổ bóng.
  - Xem trước: `alex_preview.py` → `Temp/Blackwood/alex_*.png`.
- **Unity** (`BlackwoodAlexBody`, menu `Blackwood/Build/Alex Body (3D)`, converter gọi sau Garments): nhập FBX + texture, vật liệu URP `M_PL_Alex_Outfit3D` (vân vải chi tiết), gắn vào xương Player. Bindpose lấy từ bindpose gốc của civilian_girl nên không phụ thuộc tư thế đang lưu trong scene (lệch xương đầu 0,0 cm).
- **PlayerLook**: thêm danh sách `evelynOnly`. Khi chơi Alex thì ẩn 14 lưới thân/đầu gốc và hiện `PL_Alex_Body` (đổ bóng) + `PL_Alex_Head` (chỉ bóng). Evelyn giữ nguyên.
- Kiểm chứng:
  - Biên dịch 0 lỗi, test 53/53.
  - Converter dựng lại `BW_Main` (13 cửa).
  - Trong Play với Alex: nhìn từ ngoài thấy thân mới cầm đèn pin bằng IK, găng + tay áo khớp. Góc nhìn thứ nhất nhìn thẳng/40°/75° không bị mũ áo che camera; cúi xuống thấy áo nỉ và giày.
  - Chơi thử tự động Alex/Tân Chủ Nhân 48/48, 0 lỗi Console, 0 lần chết.
  - Ảnh: `Temp/Blackwood/alex3p_front.png`, `alexfp_*_lit.png`.
- Giới hạn còn lại: mặt và găng của model AI hơi mờ (chỉ thấy qua bóng đổ, đầu không hiện trước camera); vai áo có nếp mũ hơi dày.

## Blackwood S — Thân Alex: vai gọn, đầu không lọt camera (2026-11-18)
- **Vai**: bản R tháo tư thế chữ T → A bằng nghịch đảo phép skin, làm vai nhăn như bèo nhún (khớp vai của khung gốc nằm sâu trong thân Alex rộng vai hơn).
  - Nay giữ lưới ở chữ T và lấy chính tư thế T làm bind của khung xương xuất ra; Unity dùng bindpose theo FBX.
  - Cắt tay ngay tại nách, hạ dốc vai 28° trước khi cắt, bịt kín (pháp tuyến hướng ra, màu vải). Cả cánh tay là tay áo/găng 3D đã khớp IK.
  - Trọng số vai chuyển mượt thân → cánh tay (tối đa 35 %).
- **Đầu**: đầu của model AI thấp hơn xương đầu khung gốc nên cằm/miệng từng nằm trong lưới thân. Nay cắt theo mặt phẳng ngang tại mép dưới vùng da trên texture, nên mặt, cổ, mũ áo và đỉnh vai nằm trong lưới chỉ đổ bóng. Bóng đổ vẫn đủ hình.
- `Tools/Tripo/trellis2_gen.py` (TRELLIS.2 — bản mới, texture PBR 4096) đã sẵn sàng. Lần chạy đầu hết hạn mức GPU miễn phí của khách (ZeroGPU), cần token Hugging Face (đặt ngoài repo) để tạo lại model chi tiết hơn.
- Kiểm chứng:
  - Biên dịch 0 lỗi, converter dựng lại `BW_Main`.
  - Trong Play với Alex: cúi 75° chỉ thấy bụng áo nỉ, giày, tay cầm đèn pin; hết cục vai lấn góc màn hình. Bóng đổ đủ người.
  - Chơi thử tự động Alex 48/48 và Evelyn 44/44, 0 lỗi Console, 0 lần chết.
  - Ảnh: `Temp/Blackwood/alexfp2_down.png`, `alex3p2_*.png`.

## Blackwood T — Alex dựng lại bằng TRELLIS.2 (2026-11-18)
- Model Alex tạo lại bằng **TRELLIS.2** (Microsoft, MIT; Space `microsoft/TRELLIS.2`, độ phân giải 1536, 20 bước lấy mẫu, texture PBR 4096) với token Hugging Face miễn phí của người dùng (lưu ngoài repo).
  - Chi tiết hơn hẳn bản TRELLIS 1: mặt rõ, tóc xoăn, dây rút áo, ba lô, giày buộc dây, nếp quần jean.
  - Không còn tấm nền dưới chân.
- `alex_body.py`:
  - Giảm 400k → 70k tam giác.
  - Lấy đúng ảnh nối vào Base Color (model PBR có nhiều ảnh).
  - Chỉ cắt tấm nền khi có.
  - Tràn màu texture ra nền đen giữa các mảnh UV (hết đường nứt đen khi mipmap).
  - Unity nhập texture 4096.
- Sửa: `BlackwoodAudioSynth.WriteStereo` ghi qua `WriteBytesIfChanged`. Converter từng dừng vì Windows khóa `sfx_thunder_02.wav` (IOException 1224).
- Kiểm chứng:
  - Converter dựng lại `BW_Main`.
  - Trong Play với Alex: góc nhìn thứ nhất sạch, nhìn từ ngoài rõ chi tiết, không còn đường nứt.
  - Chơi thử tự động Alex 48/48. Evelyn lần đầu hỏng 3 bước kiểm tra pin đèn pin (Unity không focus, đèn chưa kịp sáng), chạy lại 44/44. 0 lỗi Console.

## Blackwood U — Dọn cây bụi và đá ngoài rừng (2026-11-19)
- Vấn đề: nhóm `Dense_Outer_Horror_Forest` của map gốc rải ngẫu nhiên 153 đoạn hàng rào cắt tỉa (`DecoBush_A/B/C`) và khoảng 120 tảng đá (`CobbleRock_*`): 86 cặp chồng nhau quá 10% hình chiếu, 7 tảng đá lơ lửng, 1 tảng lún. Hàng rào kiểu vườn xoay lung tung giữa rừng hoang trông như tường xanh.
- `Editor/BlackwoodVegetationTidy.cs` (converter gọi ngay sau `TrimPlayArea`; menu `Blackwood/Build/2c. Tidy Outer Vegetation (open scene)`, mỗi scene chỉ chạy một lần):
  - Hàng rào cách sân ≤ 25 m là vườn cũ: tỉ lệ 0,95–1,1, xoay về bội 90° quanh tâm, gỡ chồng bằng cách dời ≤ 3 m, tránh tường/rào. Hai đoạn nằm trong sân giữ nguyên dáng để không đổi NavMesh.
  - Hàng rào trong rừng (138 đoạn): thay bằng bụi rậm `TreeCreator_Bush_A` trải theo dải cũ, khoảng 15% là cây non `TreeCreator_Small_A`; không đặt trên nước, bậc thềm hay trong sân.
  - Đá: đặt sát đất (chìm 15% chiều cao), dời ≤ 2 m nếu chồng; đá lẻ ngoài sân được thêm 1–2 tảng nhỏ để thành cụm.
  - Toàn bộ vật mới nằm dưới `BW_Conversion/BW_Vegetation`. Bộ sinh ngẫu nhiên có seed cố định.
- `Editor/FootprintGrid.cs`: lưới chiếm chỗ nhìn từ trên xuống (ô 0,5 m), so độ chồng theo vật nhỏ hơn trong từng cặp. Có 6 test EditMode (`FootprintGridTests`).
- BW_Main: chạy công cụ trên scene đang mở rồi lưu (không chạy lại cả converter).
- Kiểm chứng:
  - `Vegetation Overlap Report`: 0 cặp chồng quá 10%, 0 đá lơ lửng hay lún. Còn 15 đoạn hàng rào, 252 tảng đá, 332 bụi, 66 cây non.
  - NavMesh sân giống hệt bản gốc: 1425 tam giác, 43/968 điểm không tới được như trước. Không cần bake lại.
  - EditMode 59/59. Audit không báo vật nào thuộc cây hay đá. Console 0 lỗi.
  - Ảnh Scene view: rừng là các khóm bụi tách nhau, hàng rào vườn không còn chồng.

## Bản B ngắn — 2 ngày, Ollie + Toby (2026-12-02 → nay)
Quy trình: Claude Opus lập kế hoạch, Gemini (Antigravity) làm trong Unity, Sonnet chấm độc lập, cổng tự động `Tools/Orchestration/orch_gate.py`. Chi tiết từng vòng: `Docs/Blackwood/Orchestration/<vòng>_plan.md`, `_gemini_report.md`, `_review.md`.
- **R2–R2c:** đoạn hầm sập của Toby (ván, đất, bàn tay xương, xẻng) — ngõ cụt có chủ đích.
- **R3a / L1:** khảo sát hệ thống còn thiếu; logic cốt truyện thuần (`Tools/StoryLogic`, test dotnet).
- **R4:** cấu hình chiến dịch `BW_StoryCampaign_B` (2 ngày, Ollie + Toby), `StoryLoopState` (lượt vật gọi hồn, đồ đã nhặt, giải thoát), 92 test EditMode.
- **B1:** model Blender thuyền gỗ, viên bi đất nung, bản đồ phấn (+ vật liệu `M_BW_Terracotta`).
- **R5a:** Ván mới vào thẳng Nhà Hale cạnh giường; chết ban đêm mất 2 giờ, hồi sinh ở giường; lưu/nạp đồ và manh mối.
- **UI1:** giao diện thống nhất `UIKit`: HUD ngày/giờ + chấm giai đoạn từng em, mục tiêu theo bản B, lịch giấy sáp màu, màn chết, menu tạm dừng.
- **R5b:** chuỗi Ollie trọn vẹn (gọi tên → đất → thuyền ở đáy bể → bức vẽ → giải thoát, hiệu ứng 2,6 s); nhập model B1.
- **R6:** chuỗi Toby trọn vẹn (manh mối hầm + Phòng Tám Người, hộp nhạc tầng 2 → 40 s, viên bi trong bàn tay xương, bản đồ phấn → đồng hồ lớn tầng 2); đốm sáng dùng chung một component; Bà Peake có thêm 2 điểm tuần tra tầng 2; HUD hiện lượt vật gọi hồn chung một lần ở dòng đầu; đốm sáng dừng khi tạm dừng game. 96 test EditMode.
- **R7:** vòng 2 ngày chạy liền hoàn chỉnh — ngày mở đốm sáng cấu hình trong `BW_StoryCampaign_B.asset` (`childUnlockDays`: `ollie=1`, `toby=2`) cùng hàm thuần `StoryLoopState.IsChildAvailableTonight(key)` (đốm sáng Toby chỉ hiện từ đêm 2, em chưa giải thoát vẫn hiện đêm sau); thẻ chuyển ngày toàn màn `"NGÀY 2 / 2"` mờ dần 2,5 s (không chặn input, chữ vi+en trong `BW_TextTable`); lịch ngày 2 đánh dấu X ô 1, ô 2 "Hôm nay", mở bằng phím `L`; sự kiện tĩnh `StoryEvents.CampaignEnded(bool won)` bắn đúng 1 lần (kể cả khi nạp lại save đã kết thúc), dừng gameplay/Bà Peake/tương tác và hiện toast + thẻ chữ tạm khi bình minh sau đêm 2 (`campaignLost`) hoặc giải thoát đủ (`curseBroken`); `BlackwoodM0Playtest.StartTwoDays()` trên slot 2 (`12/12 OK`, `PLAYTEST TWO DAYS LOST`). 100 test EditMode (`StoryCampaignBTests`).
- **R8:** hai kết thúc bản B + danh sách người làm dùng chung — thêm `EndingId.PlanBFreed = 3` (`end.b_free`) và `EndingId.PlanBDawnLost = 4` (`end.b_lost`) ở cuối enum trong `EndingDirector.cs`, nối `StoryEvents.CampaignEnded(won)` → `EndingDirector.Play(ResolvePlanBEnding(won))` (chỉ ở bản B, đúng 1 lần, timeout `Guard` 20 s); hai cảnh ngắn ≤ 12 s trong `EndingCutscenes.cs` (`PlanBFreed`: hai đốm sáng xanh lam + vàng đất bay lên tan vào bình minh ấm trước dinh thự, nhạc hộp nhạc `mus_menu_musicbox_loop`; `PlanBDawnLost`: trời sáng xám qua cửa sổ hành lang tầng 2, đèn tắt dần, tiếng khóc xa `sfx_radio_cry_loop` + `mus_dread_drone_loop`, bóng Bà Peake cuối hành lang); màn chữ **SIÊU THOÁT** / **BÌNH MINH KHÔNG ĐẾN** kèm thống kê `Đã giải thoát X/2 em` (`end.stats_freed`); tách `UI/CreditsRoll.cs` dùng chung cho Menu chính và sau hai kết thúc bản B (khóa `ui.credits_b`, phím bất kỳ bỏ qua), sửa lỗi `LoadingScreen` đặt tên canvas `"Canvas"` làm lộ thanh đồ khi về menu chính, xóa đúng save slot 2 và trả về menu; `BlackwoodM0Playtest.StartEnding(bool won)` trên slot 2 (`10/10 OK` đường thắng, `8/8 OK` đường thua, 0 Console errors). Cập nhật `BW_TextTable.asset` (8 khóa vi+en mới) và `BW_Main.unity`. 102 test EditMode (`Blackwood.Tests`).
- **N1:** nền tảng co-op 2 người (`com.unity.netcode.gameobjects` 2.14.0, `com.unity.transport` 2.7.4, `com.unity.multiplayer.playmode` 2.0.2) — `Blackwood.Net` (`CoopRules`, `CoopSessionManager`, `NetPlayerProxy`, `CoopLobbyUI`) và công cụ `Editor/BlackwoodNetBuilder.cs` (menu `Blackwood/Build/Net Setup`) dựng `BW_NetworkManager` (UDP 7777, ConnectionApproval tối đa 2 người, `EnableSceneManagement = false`) trong `BW_Main.unity` cùng prefab mạng `Prefabs/Net/BW_NetPlayerProxy.prefab` (NetworkObject + NetworkTransform owner authority, tái dùng thân Evelyn/Alex + Animator `PlayerAnim`, đèn Spot riêng phản ánh đèn pin chỉ-đọc từ `FlashlightItem`, ẩn proxy trên máy chủ sở hữu). Thêm nút **Chơi cùng bạn** trên menu chính mở sảnh co-op (`UIKit`, 21 khóa chữ vi+en trong `BW_TextTable.asset`): Host = Evelyn, Client = Alex, dùng riêng slot 2; rời phòng hoặc mất kết nối tự trả về menu chính kèm toast lý do, không treo. Kiểm chứng 2 phiên thật song song bằng Multiplayer Play Mode (`NET TWO PLAYERS CONNECTED`), hồi quy đơn `BlackwoodM0Playtest` (`12/12 OK`, `PLAYTEST OLLIE FREED`), 109 test EditMode (`Blackwood.Tests`, +7 `CoopNetTests`), 0 lỗi Console.
- **RL1:** môi trường huấn luyện học tăng cường PPO + LSTM cho Bà Peake (`com.unity.ml-agents` 4.2.0, `com.unity.ai.inference` 2.6.1 giữ nguyên; Python 3.10 venv riêng `Tools/ML/.venv-rl` với `mlagents==1.1.0`, `torch==2.5.1+cpu`, `onnx==1.15.0`) — giữ nguyên Bà Peake FSM cũ làm mặc định và không sửa `GhostAI.cs` hay `BW_Main.unity`. Thêm `Blackwood.AI.RL` (`RLConfig`, `RunnerPolicy`, `PeakeReward`, `PeakeObservationEncoder`, `RLDoor`, `RunnerBot`, `PeakeAgent`, `RLArenaDebugOverlay`) và `Editor/BlackwoodRLArenaBuilder.cs` (menu `Blackwood/ML/Build RL Arena`) trích xuất từ `BW_Main` sang `Assets/BlackwoodManor/Scenes/BW_RLArena.unity` (1 121 collider tĩnh, 27 cửa, 6 chỗ trốn, vùng an toàn Nhà Hale, NavMesh 2 098 tam giác phủ cả Nhà Hale, 32 điểm mốc tầng trệt + tầng 2 lưu tại `Data/Configs/BW_RLConfig.asset`, 0 renderer/đèn/âm thanh/hạt/UI). `Editor/BlackwoodBuildTools.cs` build thành công bản headless Windows (`Builds/RLArena/BW_RLArena.exe`, 142,4 MB) và Linux Dedicated Server (`Builds/RLArenaLinux/BW_RLArena.x86_64`, 141,8 MB), đóng gói `Temp/Blackwood/kaggle/bw_rl_env.zip` (48,83 MB, đã giả lập kiểm tra tìm file theo `rl_kaggle.py`). Cấu hình curriculum 3 giai đoạn (`Tools/ML/rl/peake_ppo.yaml`, `max_steps=10 000 000`, `num_envs=4`, LSTM `memory_size=128`) + script tự chạy không cần Editor (`Tools/ML/rl/train_peake.ps1`, `run_train.py`, `requirements.txt`). Huấn luyện thử 30 phút (`peake_smoke`): 924 000 bước (~500,5 bước/s, RAM tối đa 76,4 MB/môi trường), phần thưởng tăng từ 0,4758 → 0,6536 (đỉnh 0,8326), vượt đủ 3 giai đoạn curriculum, xuất `Tools/ML/rl/out/BW_PeakePolicy.onnx` + biểu đồ. 115 test EditMode (`Blackwood.Tests`, +6 `PeakeRLTests`), 0 lỗi Console.
- **MAP:** thu gọn vùng chơi bản B cho vừa 1 kẻ săn (`BlackwoodVillaConverter.ApplyMapTrimToOpenScene`) + Bà Peake tuần ngoài sân ban đêm (`HousekeeperAI`, `HousekeeperCourtyardRules`, `HousekeeperConfig`, `BlackwoodM0Builder`):
  - Giữ nguyên toàn bộ vật thể map gốc, thêm hàng rào sắt + cổng khóa `[E] Khóa rồi` (`prompt.locked_gate`) + ván gỗ + bụi cây/đá dọc mép sân `x [70, 96.5]`, khóa 4 cửa ngoài vùng dùng (`Villa1_Door_B_3`, 3 cửa hậu dinh thự), thu `farClipPlane` `170 → 125 m`, `fogDensity` `0,017 → 0,019`; bake lại NavMesh gọn (`5 219,05 m² → 3 641,74 m²`, phủ thông suốt từ dinh thự qua đoạn sân tới Nhà Hale).
  - Thêm 4 điểm tuần ngoài sân (`WP_Courtyard_Porch/NorthGate/Well/SouthGate`, tỉ lệ ~25% thời gian tuần ban đêm qua `CourtyardPatrolScheduler`) và vùng cấm Nhà Hale + bán kính đệm `3 m` quanh cửa Nhà Hale (`HousekeeperCourtyardRules.IsInHaleForbiddenZone` — Bà Peake quay lại khi tới mép kể cả khi đang đuổi). Cửa chính dinh thự không tự đóng khóa trong bản B (`StoryTrigger.cs`).
  - Dựng lại `BW_RLArena.unity` & `BW_RLConfig.asset` có đoạn sân + 4 điểm mốc ngoài sân + vùng cấm Nhà Hale, build lại Windows (`142,5 MB`) & Linux (`141,7 MB`), đóng gói lại `Temp/Blackwood/kaggle/bw_rl_env.zip` (`48,76 MB`). Lượt 10 phút trên bản arena trước sửa (`peake_map_smoke`, `232 000` bước, thưởng `0,1482 → 0,4465`) có lỗi khởi tạo agent thiếu NavMesh và cảnh báo ghi timers. Playtest Ollie (`12/12`), Ending Freed Ollie+Toby (`10/10`), AutoWalker (`10/10` qua sân & tầng 2 + `3/3` tuyến Toby), 118 test EditMode (`+3` `HousekeeperCourtyardTests`), 0 lỗi Console.
  - Sửa trigger lần đầu vào dinh thự để ghi tiến trình và giữ cửa chính mở trong bản B. Bà Peake mở cửa khi cánh cửa chắn ngay trên đoạn đường bà đang đi. Chạy thử bản arena Windows cuối với một tiến trình trong 10 phút, đạt 76.000 bước, ghi timers thành công và không gặp lỗi khởi tạo NavMesh. Qua 122 test EditMode.
- Hướng dẫn chơi cho người chơi: `Docs/Blackwood/HUONG_DAN_CHOI.md`.
- **RL1b:** sửa arena huấn luyện Bà Peake. `RunnerBot.cs` ghi nhận tầm nhìn trước khi bot vào chỗ trốn để nhánh Inspect hoạt động. `PeakeAgent.cs` thử tối đa 5 điểm mốc khác nếu điểm sinh đầu thất bại, kết thúc tập khi vẫn không đặt được agent hoặc khi mất NavMesh liên tục quá 2 giây, và tiếp tục đếm thời gian tập khi agent rời NavMesh. `PeakeRLTests.cs` bổ sung 6 ca hồi quy, nâng tổng số EditMode lên **128/128 đạt**. Build lại arena Windows và Linux Dedicated Server, đóng gói `Temp/Blackwood/kaggle/bw_rl_env.zip` (51.131.940 byte).
  - Smoke Windows 10 phút (`peake_rl1b_smoke`): 184.000 bước, 2 tập Peake thấy bot chui vào chỗ trốn, Console Editor 0 lỗi. Trainer phải dừng cưỡng bức sau hạn giờ. Checkpoint ONNX đã lưu trong lượt chạy vẫn dùng được để xuất kết quả thử.
  - Sửa theo bản chấm RL1b. Chỉ ghi nhận bot chui vào chỗ trốn khi Bà Peake còn tỉnh. Trainer tự dừng sau 600 giây huấn luyện và chờ các Player đóng sạch. Lượt `peake_rl1b_fix_smoke` thoát mã 0, đạt 236.000 bước ở mốc TensorBoard cuối và ghi nhận 2 tập Peake thấy bot vào chỗ trốn. EditMode đạt 129/129.
- **YL1 — Dữ liệu nhận diện vật thể.** Thêm menu `Blackwood/ML/Capture YOLO Data` (`Editor/BlackwoodYoloDataTool.cs`) và bộ gắn nhãn tự động `Scripts/Debug/YoloDataCapture.cs` chỉ dùng trong Editor. Thu 12.000 ảnh JPG 640 × 360, phủ 22 khu vực trong mỗi lượt Evelyn/Alex ngày/đêm. Có 3.240 ảnh Bà Peake, 2.178 ảnh đốm sáng và 1.178 ảnh nền. Kiểm tay 50 ảnh ngẫu nhiên, phát hiện khung cửa sai rõ trong 2 ảnh.
  - `Tools/ML/yolo/` có công cụ chia tập theo lượt chơi và phòng, vẽ khung, script huấn luyện và notebook, cùng giấy phép YOLOv8n AGPL-3.0. Kiểm thử Unity `Blackwood.Tests` đạt **129/129**, 0 lỗi Console sau khi dừng Play. Đã khôi phục Editor PlayerPrefs và save slot 2.
  - Gói Kaggle `Temp/Blackwood/kaggle/bw_yolo_dataset.zip` có 9.584 ảnh train, 1.213 validation và 1.203 test. Lượt thử CUDA 3 epoch thoát mã 0, đạt mAP50 0,582 trên test và xuất ONNX 640/320 đã chạy qua ONNX Runtime. Đặt mặc định huấn luyện cục bộ 185 epoch theo tốc độ trung bình 155,72 giây/epoch.
- **N2 — Co-op có thẩm quyền server.** `NetStorySync` gửi `StoryLoopState` (JSON) từ server tới client khi đổi và mỗi 1 s; client bấm E gửi `InteractRpc` kèm định danh `SceneInteractionId`, server kiểm tầm với rồi gọi `Interact()`; túi đồ dùng chung. `NetPeake` (server điều khiển Bà Peake, client chỉ hiển thị), chết/hồi sinh từng người (`NetPlayerProxy.TryCatch`, `RequestRespawn`), trừ 2 giờ một lần cho nhóm, ngủ cần cả hai, kết thúc do server quyết định.
  - Sửa theo bản chấm: xương `head` của Bà Peake bị cull animator (`CullUpdateTransforms`) nên trên Host mọi phép nhìn thấy/đèn pin tính sai (Peake đứng sát người chơi vẫn không săn). `NetPeake.OnNetworkSpawn` đặt `AlwaysAnimate` trên server (`Scripts/Net/NetPeake.cs:34-39`).
  - Kiểm thử Host (Editor) + Client (Multiplayer Play Mode): log `NET STORY SYNC OK`, `NET OLLIE FREED BOTH`, `PLAYTEST OLLIE FREED` (12/12), EditMode `Blackwood.Tests` 130/130, Console 0 lỗi. Ảnh `Temp/Blackwood/n2/` (5 ảnh).
  - Sau bản chấm độc lập N2, server chỉ xử lý tương tác co-op trong trạng thái Playing và tự gửi lại lệnh hồi sinh mỗi 2 giây khi vị trí cạnh giường Nhà Hale chưa được xác nhận.
  - Kiểm lại trên Host và Virtual Player. Phiếu ngủ đầu tiên hiện thông báo chờ, phiếu thứ hai chuyển thời gian trên cả hai máy. Cả hai kết thúc R8 chạy cảnh kết, màn chữ và danh sách người làm trước khi về menu riêng.
- **N3 — Máy chủ Linux Dedicated trong Docker.** `ServerBootstrap.cs` khởi động bản B qua `NetworkManager.StartServer()`, lấy cổng từ `BW_PORT` và chờ đủ hai người mới chạy đồng hồ. `CoopSessionManager.cs` phân vai theo thứ tự kết nối và mở phiên mới sau khi người chơi rời ván. `CoopRules.cs` và `CoopLobbyUI.cs` nhận IPv4 kèm cổng tùy chọn.
  - Tắt camera, UI, hậu kỳ và âm thanh phía máy chủ. `SanitySystem.cs` giữ phép tính lý trí và bỏ phần ảo ảnh, ảo thanh khi chạy headless. `BlackwoodHUD.cs` bỏ khởi tạo HUD trên máy chủ. `AmbientScares.cs` bỏ tạo nguồn âm thanh 2D phía máy chủ.
  - `BlackwoodBuildTools.cs` thêm menu Linux Server và Windows, dùng scene đang bật trong Build Settings. `Docker/` bổ sung quyền ghi telemetry, thư viện GTK, ánh xạ `BW_PORT` và hướng dẫn chơi LAN. Bản Linux 152.534.088 byte, bản Windows 1.162.378.747 byte, image Docker 552.290.511 byte.
  - Kiểm thử `Blackwood.exe` và Editor cùng vào Docker qua UDP 7777, thấy nhau và nhận vị trí Bà Peake đang tuần tra đầu đêm. Lượt cuối ghi 0 ngoại lệ C# trong log máy chủ. EditMode `Blackwood.Tests` đạt **130/130**, Console Editor 0 lỗi sau khi dừng Play. Ba ảnh kiểm tra ở `Temp/Blackwood/n3/`.
- **N3 sau bản chấm:** máy chủ từ chối khách mới cho đến khi người cuối rời phiên cũ. Máy chủ headless bỏ khởi tạo âm thanh và hiệu ứng trình bày tại nguồn, vẫn nhận tiếng động gameplay cho Bà Peake.
  - Sửa lỗi tương tác cửa trên máy chủ headless. Cửa bỏ phát âm thanh khi thiếu nguồn phát và vẫn xử lý mở, đóng, vật cản và đồng bộ trạng thái.

## M1 — Điều khiển và đồ họa Android (2026-12-04)

- `Scripts/Mobile/` bổ sung cần di chuyển, vùng vuốt góc nhìn và nút UIKit cho tương tác, dùng đồ, đổi đồ, chạy, nín thở, tạm dừng, sổ tay, lịch và thay pin. Các nút ẩn khi mở giao diện chặn điều khiển. Bộ điều khiển đi qua các thao tác gameplay hiện có.
- `UIFactory.cs` co giãn UI theo chiều cao và chừa vùng an toàn trên mobile. HUD mobile giữ mục tiêu hiện hành và bỏ thẻ phím PC. Sảnh co-op cấu hình bàn phím Android cho ô IP.
- Cấu hình URP Mobile ở `Settings/URP/Mobile_RPAsset.asset` dùng tỉ lệ render 0,7, bóng 25 m và tầm nhìn camera 95 m. Mobile bỏ sương thể tích, motion blur, film grain và depth of field.
- `Editor/BlackwoodBuildTools.cs` bổ sung menu Android xuất `Builds/Android/Blackwood.apk`. Cài đặt Player giới hạn xoay ngang và yêu cầu quyền Internet cho co-op.
- Kiểm thử PC trên slot 2 đạt **12/12** bước và ghi `PLAYTEST OLLIE FREED`.
- Bộ kiểm tra có 3 ảnh Device Simulator và 1 ảnh Game View desktop, đều 1920×1080. Simulator đo **55,82 FPS** trong 10 giây ở cảnh đêm trên máy phát triển. Ở 2400×1080, các nút nằm trong vùng an toàn và HUD cảm ứng ẩn khi mở lịch hoặc menu tạm dừng. Sảnh Simulator kết nối thành công với Docker qua địa chỉ LAN.
- APK ARM64 **941.835.136 byte**, build 0 lỗi. Kiểm chữ ký APK v2 đạt. EditMode `Blackwood.Tests` **130/130**, Console Editor 0 lỗi ở lượt đọc cuối.
- Sửa theo bản chấm M1. Sổ tay, Sơ đồ trinh thám, bàn thờ và két sắt có nút Đóng dành cho cảm ứng. Két có nút Xác nhận và Evelyn mở Sơ đồ từ HUD. Đổi đồ bằng chạm bỏ qua ô trống và chờ chuyển đồ xong. Nhãn cảm ứng lấy từ `BW_TextTable`.

### A1 — Trò chuyện với hồn trẻ em và đạo diễn AI (2026-12-04)

- `Scripts/Story/`, `Scripts/Interaction/PlayerInteractor.cs` và `Scripts/Net/NetPlayerProxy.Conversation.cs` thêm ô hỏi ở đốm sáng sau bước gọi tên. Trả lời qua phụ đề từ Ollama cục bộ hoặc dùng câu thoại dự phòng khi dịch vụ không sẵn sàng.
- `Scripts/AI/HorrorDirector.cs` và `HousekeeperAI` chỉnh nhịp tuần Bà Peake theo căng thẳng, pin đèn và số người còn sống. Máy chủ dùng thêm hệ số co-op và ưu tiên mục tiêu tách nhóm hoặc gây tiếng động.
- `Data/Configs/BW_AIConfig.asset`, `BlackwoodM0Builder` và `BW_Main.unity` nối cấu hình, giao diện hỏi và bảng F3. `Docs/Blackwood/AI_REPORT.md` mô tả máy trạng thái, đạo diễn, Ollama và công cụ AI dùng làm game.
- `HorrorDirectorTests.cs` bổ sung 6 ca EditMode cho nhịp tuần, co-op, dựng prompt và giới hạn câu trả lời.
- EditMode `Blackwood.Tests` đạt **136/136**, Console Editor cuối 0 lỗi. Ollama trả ba câu thử trong 1.436–6.808 ms, câu dự phòng hiện sau 2.055 ms khi dịch vụ dừng. Lượt Host và Virtual Player ghi tốc độ 1,15, bán kính nghe 1,3 và chọn mục tiêu tách nhóm.

### RL2 — Chính sách học tăng cường của Bà Peake (2026-12-04)

- Kaggle hoàn thành 10.000.000 bước trong 10,82 giờ. Thưởng trung bình ở mốc đầu và cuối lần lượt 0,483 và 0,798. `ML/BW_PeakePolicy.onnx` thêm đầu ra xác suất phục vụ bảng F3. ONNX Runtime kiểm hai lần suy luận liên tiếp, đầu ra hành động và bộ nhớ khớp mô hình nguồn.
- `BW_Main.unity` gắn model và `PeakeAgent` tắt mặc định trên `BW_Housekeeper`. Cài đặt Hiển thị có Cổ điển và Học máy bằng tiếng Việt và tiếng Anh. `HousekeeperAI` khởi tạo NavMeshPath trong Awake.
- `BlackwoodRLEval` ghi 600 tập ghép cặp vào `eval.json`. Tỉ lệ bắt của FSM, PPO và ngẫu nhiên lần lượt là 75,5%, 74,5% và 33,0%. Bảng theo tính cách và biểu đồ nằm trong báo cáo AI.
- Lượt đêm 1 có hình ghi 5 lần đuổi và 1 khoảng Bà Peake đứng yên hơn 10 giây. Lượt chẩn đoán 180 giây hoàn tất 9 vòng tầng trệt với 0 lần đứng yên quá ngưỡng và không phát sinh truy đuổi. Cổ điển đi tuần sau khi tắt RL.
- EditMode Blackwood.Tests đạt **136/136**, Console sau khi dừng Play có 0 lỗi. Đã khôi phục Editor PlayerPrefs, slot 2 và các font SDF Unity tự ghi.
- Sửa theo bản chấm RL2. Cổ điển tiếp quản đường đi khi tắt Học máy hoặc khi đường RL bị từ chối. Các nhãn RL trong F3 đọc bản dịch từ `BW_TextTable`. Cổng RL2 PASS 34/34.

## YL2 — Ống kính AI cho Alex (2026-12-04)

- Gắn YOLOv8n đã huấn luyện trên Kaggle. `BW_YOLO.onnx` (640, GPUCompute trên PC) và `BW_YOLO_320.onnx` (320, CPU trên Android) trong `Assets/BlackwoodManor/ML/`. Tập test đạt mAP50 0,880 và mAP50–95 0,736. Cả hai ONNX khớp kết quả Ultralytics trên 20 ảnh test sau NMS, IoU thấp nhất 0,999994.
- `Scripts/AI/Vision/` và `BW_VisionConfig.asset` đọc ảnh camera đã render, dùng letterbox, lọc khung theo độ tin cậy và NMS, tối đa 4 lần/giây. Bật khi Alex cầm máy quay nhìn đêm còn pin. Thêm khung viền và nhãn cho năm lớp, mắt đỏ cảnh báo Bà Peake ở xa, số khung, ms/lần và FPS bật/tắt trên F3.
- `BlackwoodVisionBuilder.cs` đồng bộ `BW_Main.unity`, `BW_TextTable.asset` và công cụ dựng dữ liệu/cảnh. `YoloPostprocessTests.cs` thêm năm ca kiểm giải mã, NMS và ánh xạ ngược letterbox. `AI_REPORT.md` cập nhật dữ liệu, biểu đồ, chỉ số và cách huấn luyện lại.
- Chơi thử slot 2 trên Windows Editor tại 1920 × 1080 nhận diện được Bà Peake, Ollie và một vật phẩm. 100 lần suy luận trong nhà đạt trung bình 45,71 ms/lần, 59,09 FPS khi bật và 59,70 FPS khi tắt.
- Windows Development, GPUCompute trên RTX 3050 Ti Laptop, đo 100 lần ở 1920 × 1080 đạt 48,38 ms/lần, 55,18 FPS khi bật và 58,58 FPS khi tắt bộ dò.
- Dựng lại APK Android ARM64, 967.286.016 byte, kiểm chữ ký APK v2 đạt. Chưa đo độ trễ Android vì ADB không có thiết bị. EditMode `Blackwood.Tests` đạt **141/141**, Console sau kiểm thử có **0 lỗi**. PlayerPrefs và save slot 2 đã khôi phục.

## Q1 — Sửa hồi quy co-op và lưu game (2026-12-04)

- Điều khiển sau hồi sinh co-op chỉ mở lại khi máy chủ đã nhận ACK và thấy proxy đến giường. Ô lưu có giai đoạn linh hồn ngoài miền hợp lệ bị từ chối khi đọc.
- `Scripts/Net/` đặt điểm hồi sinh theo vai Evelyn và Alex, xác nhận hồi sinh từ máy người chơi, kiểm trạng thái Playing ở máy chủ và giới hạn nhịp gửi snapshot. `HousekeeperAI.cs` chuyển lời nhắc rọi đèn sang đúng người bị săn và chặn phát tiếng trên dedicated.
- `LoadingScreen.cs` dọn màn tải khi yêu cầu nạp cảnh thất bại. `DoorInteractable.cs` cập nhật khóa, vật cản và trạng thái mạng trước khi phát clip. `ViewModelRoot.cs` bỏ dựng tay và đèn của người chơi cục bộ trên dedicated.
- `SaveSystem.cs` ghi tệp tạm cùng thư mục rồi thay thế ô lưu. `SaveData.cs`, `StoryLoopModel.cs` và `M0SliceController.cs` kiểm JSON truyện trước khi khôi phục và quy đổi thời gian trấn an theo đồng hồ phiên mới.
- `Docker/docker-compose.yml` và `Docker/README.md` thêm kiểm tra cổng UDP, xoay log và cấu hình dùng lời thoại có sẵn khi tắt Ollama.
- EditMode `Blackwood.Tests` trước thay đổi đạt **141/141**. Q1 thêm 16 ca kiểm quyền RPC, phiếu ngủ, đồng hồ truyện cũ và ghi ô lưu.

## Q1R — Khôi phục menu và hiện màn chết trễ trong co-op (2026-12-05)

- `CoopSessionManager.cs` và `LoadingScreen.cs` dừng ván khi phiên co-op đóng. Nếu hai lượt tải menu thất bại, màn khôi phục giữ lý do rời phòng và cho bấm **Thử lại**.
- `NetStorySync.cs`, `NetPlayerProxy.cs` và `DeathScreenManager.cs` giữ thông báo bị bắt đến khi màn chết trên máy người chơi sẵn sàng. Máy chủ tính một lượt phạt và xác nhận hồi sinh tại điểm cạnh giường của từng vai.
- Chơi thử Host và Player 2 bằng ô lưu số 3. Nút **Thử lại** mở được menu sau khi bỏ lỗi tải cảnh. Màn chết trễ hiện đúng một lần, hai người hồi sinh cách nhau **2,200 m**. EditMode `Blackwood.Tests` đạt **165/165**, **0 thất bại**. Console cuối lượt có **0 lỗi** trên cả hai Editor.

## Q1S — Khôi phục màn chết khi hiệu ứng bị gián đoạn (2026-12-05)

- `NetStorySync.cs`, `NetPlayerProxy.cs` và `DeathScreenManager.cs` cho màn chết hiện lại khi giao diện sẵn sàng. Một lần bị bắt chỉ tính một lượt phạt. Máy chủ vẫn kiểm ACK và vị trí tại giường trước khi cho người chơi điều khiển lại.
- Nếu lớp màn chết hoặc canvas bị hủy giữa hiệu ứng co-op, hay nút **Hồi sinh** bị tắt hoặc mất tương tác, manager đang hoạt động dựng lại giao diện cho cùng lần bị bắt.
- Màn chết co-op cũng tự dựng lại nếu bộ nhận bấm chuột của canvas bị tắt hoặc bị hủy khi hai nút vẫn hiện.
- Khi màn chết co-op đang chờ thao tác, game mở khóa và hiện lại con trỏ nếu con trỏ bị khóa hoặc ẩn.
- Khi module nhập liệu không gửi click, đường dự phòng nhận bấm hoặc chạm nếu raycast trên cùng trỏ tới **Hồi sinh** hoặc **Thoát game**. Máy chủ vẫn xác nhận hồi sinh tại giường.
- Khôi phục màn chết co-op tiếp tục hiệu ứng từ thời điểm đang chạy. Nếu hiệu ứng đã hết, hai nút hiện lại ngay. Tiếng hét chỉ được kích hoạt ở đầu lượt bị bắt.
- Nếu lớp jumpscare hoặc thành phần ảnh đang dùng bị tắt hay hủy giữa hiệu ứng, game dựng lại phần hình đang chạy. Nút **Thoát game** được kiểm tra và khôi phục như nút **Hồi sinh**.
- Nếu `CanvasGroup` tổ tiên hoặc thành phần hiển thị của **Hồi sinh** / **Thoát game** mất khả năng nhận raycast, màn chết tự dựng lại; các lớp phủ hợp lệ che nút vẫn được tôn trọng.
- `CoopSessionManager.cs` lấy thông báo lỗi tải menu và nhãn **Thử lại** từ `BW_TextTable.asset`, có bản dịch Việt và Anh. Lượt tải đầu và lượt bấm **Thử lại** đều giữ lý do rời phòng và ô lưu hiện hành.
- Chơi thử Host và Player 2 qua sảnh co-op, dùng ô lưu số 3. EditMode `Blackwood.Tests` đạt **165/165**, **0 thất bại**. Console cuối lượt có **0 lỗi** trên cả hai Editor.

## F — Chơi thử cuối: Đơn, Co-op Docker + Ollama, ML/Ống kính AI, Android & Gói nộp (2026-12-06)

- **Sửa lỗi di chuyển Co-op & kiểm thử tự động:**
  - `Scripts/Debug/BlackwoodAutoWalker.cs`: dùng `Time.fixedDeltaTime`, trọng lực `-2f`/`-9.8f` và `WaitForFixedUpdate` trong vòng lặp `CharacterController.Move`, khắc phục kẹt dốc `SouthGate_Ramp` khi FPS cao.
  - `Scripts/Net/CoopSessionManager.cs`: vòng `WALK` đặt tốc độ `4.8f`, giãn cách mở cửa `1.5s`, ghi log từng chặng vào `.done`.
  - `Editor/BlackwoodM0Playtest.cs`: thêm `StartF_AndroidSmoke()` kiểm chứng Device Simulator Android (`2340×1080`), thêm độ trễ global `0.9s` giữa hai lần mở cửa đôi Co-op (`Villa1_Door_B`), kiểm tra raycast không xuyên tường và tự hồi sinh/chống chói trong Step 17–21.
- **Kết quả kiểm thử:**
  - `BlackwoodAudit.Run()`: `338` key trong code, `574` key trong `BW_TextTable`, `0` thiếu EN / rỗng VI.
  - Đơn Thắng (`PLAYTEST FULL WIN`, `28/28` OK, `0` lỗi Console): FPS PC `1920×1080` đạt **51,0 FPS** (Bếp ban đêm), **68,3 FPS** (Sân), **79,6 FPS** (Hầm sập đêm 2).
  - Đơn Thua (`PLAYTEST FULL LOSE`, `16/16` OK, `0` lỗi Console) + ML 3 phút đêm 1 & Ống kính AI (`F ML OK`, `5/5` OK, `chaseCount=10, stuck=0`, `conf=0.87`, `55.6 ms`).
  - Co-op Docker Linux Server (`BlackwoodServer.x86_64`) + `Blackwood.exe` + Editor (`NET COOP OLLIE FREED`, `LLM OK`, `22/22` OK, `0` lỗi Console): cả 2 client nhìn thấy nhau tại Nhà Hale, mở cửa qua server, ngủ đồng thuận, 1 người bị bắt hồi sinh mất 2 giờ, hỏi Ollie nhận đáp tiếng Việt thật từ Ollama `qwen2.5:1.5b` (`latency=4792 ms`), server log `NET OLLIE FREED BOTH (owners=2, day=1)`.
  - Build APK Android mới `Builds/Android/Blackwood.apk` (`966.835.484` byte, `0` lỗi) và smoke trên Android Device Simulator `2340×1080` (`ANDROID SMOKE OK`, `7/7` OK, **45,5 FPS**, `BW_MobileControls` bật nút cảm ứng, nhặt Túi đất mộ, kiểm tra `YoloDetector`, mở Lịch ngày 2).
  - Đóng gói `Builds/Submit/` (`Blackwood-Windows.zip` `1.047.708.586` byte, `Blackwood.apk`, `HOW_TO_RUN.md`, `Screenshots/`).
  - Khôi phục `PlayerPrefs`, slot 2, các font SDF mới bẩn trong lượt chạy; EditMode `Blackwood.Tests` đạt **165/165**, `Failed = 0`, Console **0 lỗi**.

## R10 — Sửa góp ý chơi thử U2: vách cầu thang hầm & cửa phòng khu hầm (2026-12-08)

- **Bịt kín cầu thang xuống hầm (`BW_Main.unity` & `Editor/BlackwoodOldBasement.cs`):** thêm vách đứng `Villa2_StairwellEastBulkhead` (`y = 4.78..10.50`, vật liệu `M_BW_M0_WoodDark.mat`) cùng `Villa2_MainDoorHeaderSeal`, `Villa2_MainDoorJambS`, `Villa2_MainDoorJambN` bịt kín hoàn toàn khoảng hở phía trên trần tiền sảnh và khe quanh `MainDoor`, hết nhìn xuyên sang phòng `Surgery`/`HallUpstair`.
- **Nâng toàn bộ 19 cửa phòng đơn `Door_V*` khu hầm (`MapDuoiLongDat`):** nâng chiều cao khung & cánh cửa từ `2.10 m` lên **`2.52 m`** (`1.20×`), đồng thời nâng cao đỉnh lỗ cửa trên `21` mesh tường sao chép riêng vào `Assets/BlackwoodManor/Meshes/AsylumDoorways/*_TallDoor.asset` (cập nhật cả `MeshCollider`, không sửa `Assets/ThirdParty/**`).
- **Kiểm chứng:** đã kiểm mắt ảnh PlayMode (`Temp/Blackwood/r10/r10_stairs_fixed.png`, `r10_doors_fixed.png`), chạy đi bộ khứ hồi 2 chiều xuống hầm → qua `MainDoor` → vào/ra `OfficeA` → leo lên lại (`WALK_ROUNDTRIP success=True`, `15.2s`, `0` kẹt, `0` lỗi Console).
