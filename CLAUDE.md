@GEMINI.md

# Luật dự án "Lời Nguyền Khóa Hồn" (Claude Code và mọi agent)

Tài liệu gốc: `Docs/Blackwood/GDD_Blackwood_v2.md` (cốt truyện), `PROMPT_ClaudeCode_Blackwood.md` (kỹ thuật), `PLAN.md`. Quy trình MCP: `.agents/skills/unity-mcp-workflow/SKILL.md`. Ưu tiên: yêu cầu trong chat → `GEMINI.md` + skill → PROMPT → GDD (cốt truyện theo GDD, số liệu theo PROMPT).

## Quy trình
- Mỗi vòng/Phase: commit, cập nhật `Docs/Blackwood/CHANGELOG.md` + `HUONG_DAN_CHOI.md`, báo cáo, dừng chờ duyệt (trừ khi chạy chuỗi tự động).
- Xem ảnh: tool **Read** mở PNG. Ảnh kiểm tra để ở `Temp/Blackwood/` (không commit).
- Chụp ảnh: không Play → `manage_camera` `screenshot` (`view_position`/`view_target`); đang Play → `MCPVisionCapture.Capture(...)`; ở menu (`BW_MenuCamera`) → `ScreenCapture.CaptureScreenshot(...)`. Chuỗi ảnh theo thời gian: đăng ký `EditorApplication.update` trong `execute_code`. Không chụp toàn bản đồ từ trên xuống, không `Camera.Render` trong `execute_code` (Unity crash).
- Kiểm font/UI không đụng scene: `EditorSceneManager.NewPreviewScene()`.

## Không được làm
- Sửa scene gốc `Assets/BlackwoodManor/Scenes/Source/` hoặc scene demo của asset pack; **lưu** MapKinhDi (kể cả khi dirty).
- Sửa `Scripts/Ghost/GhostAI.cs`, IK/pose/offset/light của Slot 1 (đèn pin), `FlashlightItem.cs`, `PlayerArmIK.cs`.
- Sửa file trong `Assets/ThirdParty/`, `Assets/TextMesh Pro`, `Assets/Plugins` → cần biến thể thì tạo Prefab Variant/material trong `Assets/BlackwoodManor/`. `HasCharacters(..., true)` hoặc LiberationSans với ký tự lạ làm Unity ghi `LiberationSans SDF - Fallback.asset` → `git checkout` lại.
- Đổi Asset Serialization, render pipeline, phiên bản package, Input System khi chưa hỏi. Xoá asset, push, merge.

## Thư mục & code
- `Assets/` gồm `BlackwoodManor/` (mọi code + asset game), `ThirdParty/`, `Plugins/`, `TextMesh Pro/`, `Resources/DOTweenSettings.asset`. Asset tiền tố `BW_`; namespace `Blackwood.<Folder>` (script cũ `PlayerController`, `GhostAI` ở global). Giữ khoá PlayerPrefs `kh_*`, file lưu `khoahon_save_*.json`.
- Di chuyển/đổi tên asset: `AssetDatabase.MoveAsset`/`RenameAsset` (giữ GUID), khoá reload bằng `EditorApplication.LockReloadAssemblies()` khi sửa code đi kèm.
- Code gameplay ở Assembly-CSharp (không asmdef). Tên tiếng Anh; comment/tooltip tiếng Việt. Mỗi MonoBehaviour/ScriptableObject một file cùng tên.
- Logic thuần (StoryFlags, SafeCode, FSM…) viết thành class C# không phụ thuộc MonoBehaviour. Test EditMode ở `Assets/BlackwoodManor/Tests/Editor/`, chạy `run_tests` mode `EditMode`, `group_names: ["Blackwood.Tests"]`.
- Tạo/xoá `.cs` từ ngoài Unity: `AssetDatabase.ImportAsset(path, ForceUpdate)` + `CompilationPipeline.RequestScriptCompilation()`. Lỗi `CS2001` (Unity nhớ file đã xoá) → tạo lại file trống rồi `AssetDatabase.DeleteAsset`; kiểm bằng `CompilationPipeline.GetAssemblies(...).sourceFiles`.
- Text cho người chơi ở ScriptableObject trong `Data/`; tham số cân chỉnh ở `Data/Configs/`. `ItemType` mới chỉ thêm cuối enum.
- `GameFlow.State` Boot → Menu → Intro → Playing ⇄ Paused; hệ thống gameplay tự dừng khi `!GameFlow.IsPlaying`. Bảng Cài đặt/xác nhận/tạm dừng trên `UIKit.TopLayer` (sort 95).
- Font: UI `Fonts/BeVietnamPro-Regular|SemiBold SDF.asset`; tài liệu/bùa `NotoSerif-Regular|Bold SDF.asset` (Dynamic SDF, OFL). Không LiberationSans cho tiếng Việt. Không có ký tự `▮ ■ █ ● → □` → vẽ bằng `Image`, mũi tên viết `>`.

## Scene & bản đồ
- Scene chính `BW_Main` = bản sao MapKinhDi, dựng lại bằng menu `Blackwood/Build/3. Convert MapKinhDi → BW_Main (Hướng B)` (`BlackwoodVillaConverter`) — lệnh ghi đè scene, nên mọi sửa scene phải nằm trong công cụ builder. Dữ liệu: `Blackwood/Build/1. Data Assets`.
- Vùng map `VisibleArea` x −45..225, z −130..100; `Bound_*` chặn người chơi trong sân; sương exp² 0,017, camera far 170 m. Tầng hầm cũ `MapDuoiLongDat` giữ lại, lối xuống dựng trong `BlackwoodOldBasement.Build` (prefab instance: unpack trước khi đổi cha).
- Đường đi bộ kiểm thử: Sân (83.25, 10.05, -24) → cổng Nam → hiên Villa 2 → cửa `Villa1_Door_B_4` → dốc B_1/B_2 → `MainDoor_Hinge` → tầng hầm → Morgue → 2 cầu thang lên 2ndFloor. Tự đi: `Blackwood.DebugTools.BlackwoodAutoWalker.Begin(points, straight)`.
- Bake NavMesh ngay sau khi tạo collider: `Physics.SyncTransforms()` trước `BuildNavMesh()`. Đặt vật lên sàn: thêm tên vào `Settle` trong `FixPlacement`; đồ nhặt nhỏ dùng model thật qua `SwapModel`.
- Ghi nhiều thuộc tính bằng 2 `SerializedObject` trên cùng object: Apply cái thứ nhất trước. PNG làm Sprite: `spriteImportMode = Single`. Ghi file vào Assets: `BlackwoodDataBuilder.WriteBytesIfChanged`.
- Bóng đổ đèn do `Rendering/ShadowBudget` điều phối (atlas 4096, 16 ô).

## Test khi Play
- `PlayerController.mouseSensitivity = 0` ở runtime. Không `GameFlow.Set` từ code test.
- Chơi thử tự động (đang ở menu chính): `BlackwoodPlaytest.Start(...)` / menu `Blackwood/Test/...`, chạy slot 2, kết quả `PLAYTEST ...` + `Temp/Blackwood/playtest_report.txt`. Kết thúc game ghi PlayerPrefs registry `HKCU/Software/Unity/UnityEditor/DefaultCompany/Blackwood Manor` → sao lưu trước. Thử nạp save: chép sang slot trống rồi nạp; không thử trên save thật.
- Quét lỗi không cần Play: `BlackwoodAudit.Run()`.

## Hệ thống đặc thù (đọc khi đụng tới)
- **Đèn pin / pin:** tự vệ bằng đèn ở `AI/LightExposure` + `HousekeeperConfig`, hệ số độ khó `Core/Difficulty`; chỉ đọc hướng đèn Spot, không sửa đèn. Pin theo dụng cụ (`Items/PowerCells`): đèn pin D, máy ghi âm AA, điện thoại sạc dự phòng, kính đêm pin máy quay (`BatteryPool.CellFor`); thay pin phím R; `Pickup.SetCell`. Bật/tắt đèn qua `FlashlightItem.SetLightStateImmediate`, chập chờn qua `SetFlicker` (không gọi `SetLightStateImmediate(true)` để khôi phục). Hao pin ở `ToolsConfig`, ép lại trong `BlackwoodDataBuilder`.
- **Không khí / hậu kỳ:** hệ thống runtime gắn trong `BlackwoodHorrorBuilder.WireSystems`; máu/xương/xác dựng trong `BlackwoodHorrorBuilder` (nhuộm texture bằng `Soak`, không dán quad lên nhân vật).
- **Âm thanh:** tổng hợp qua `Write` → `Polish` → `Master`; clip stereo đăng ký ở `BlackwoodAudioSynth.StereoNames`; nạp clip qua `BlackwoodAudioSynth.Load(tên)` (ưu tiên bản ElevenLabs `Audio/EL/`). Nhập ElevenLabs: `.mp3` ở `Audio/EL/Raw/` → menu `Blackwood/Build/Audio (ElevenLabs import)`. Giọng Lord `Audio/EL/lord_*`, còn thiếu `lord_3_en`, `lord_3a_en`, `lord_3a_vi`.
- **Vật liệu URP bằng script:** phát sáng qua `BlackwoodMaterialUtil.Emissive`, cuối cùng gọi `BlackwoodMaterialUtil.Validate`.
- **Model 3D:** Blender `"C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" --background --factory-startup --python Tools/Blender/props_common.py -- "<repo>/Tools/Blender/out" [Tên...] [--preview|--icons]`; UV `props_common.box_uv`, texture `BlackwoodPropTextures.Specs` (vật liệu mới thêm một dòng). Nhập lại: `Blackwood/Build/2b. Import Blender Models`. Mrs. Peake: `Tools/Blender/housekeeper_garments.py` → `BlackwoodHousekeeperLook.Dress`, xem nhanh `Preview(true)`.
- **Ngoại hình người chơi:** `BlackwoodPlayerLook` + `Characters/PlayerLook`; tay áo/găng `BlackwoodPlayerGarments` (ngưỡng cắt trùng `ClothMask` 0,5; găng chỉ Alex); thân Alex 3D `BlackwoodAlexBody.Build` (TRELLIS.2 → `Tools/Blender/alex_body.py`, tư thế T làm bind). Không đụng `PlayerArmIK`.
- **Khoá API:** Tripo `%USERPROFILE%/.blackwood/tripo_key`, HF `.../hf_token`, Kaggle `~/.kaggle/access_token` — không bao giờ ghi vào repo.

## Git
- Nhánh hiện tại `feature/kich-ban-v10`. Commit nhỏ theo hệ thống, message tiếng Anh `feat(blackwood): ...`. Không push/merge.
