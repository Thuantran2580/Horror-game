# Tổng hợp & Hướng dẫn Đọc / Review Code — Blackwood Manor (Lời Nguyền Khóa Hồn)

> Tự động trích xuất trực tiếp từ mã nguồn dự án ngày 2026-12-06. Tổng cộng **290 tệp mã nguồn / cấu hình** (**66,869 dòng**).

## 1. Kiến trúc tổng thể

```mermaid
flowchart LR
    UI["UI & Menu (MainMenu, Settings, HUD, DeathScreen)"] --> Core["Core (GameFlow, GameManager, SaveSystem, Localization)"]
    Core --> Story["Story Bản B (M0SliceController, StoryLoopModel, Ollie/Toby)"]
    Story --> Ending["EndingDirector & EndingCutscenes"]
    Core --> Mobile["Mobile Android (MobileControls, SafeArea, TouchLook)"]
    Story <--> Net["Co-op Netcode (CoopSessionManager, NetPlayerProxy, NetStorySync)"]
    Net <--> Docker["Docker Linux Dedicated Server (ServerBootstrap)"]
    Docker <--> Ollama["Docker Ollama LLM (qwen2.5:1.5b)"]
    Story --> AI["Bà Peake AI (HousekeeperAI, HousekeeperBrain, HorrorDirector)"]
    AI --> RL["Học tăng cường PPO (PeakeAgent, BW_PeakePolicy.onnx)"]
    Core --> Vision["Ống kính AI Alex (YoloDetector, BW_YOLO / BW_YOLO_320)"]
```

## 2. Thống kê nhanh theo khu vực

| Khu vực | Mô tả | Số file | Tổng dòng |
|---|---|---:|---:|
| `Assets/BlackwoodManor/Scripts` | Runtime Scripts (Game Core, AI, Netcode, Story, UI, Mobile) | 201 | 35,745 |
| `Assets/BlackwoodManor/Tests` | EditMode Unit Tests (165 ca Blackwood.Tests) | 19 | 3,185 |
| `Docker` | Docker Dedicated Server & Ollama Compose | 3 | 89 |
| `Tools/ML` | Huấn luyện & xuất mô hình AI (PPO RL & YOLOv8n) | 11 | 1,638 |
| `Assets/BlackwoodManor/Editor` | Unity Editor Tools, Builders & Playtest Automation | 56 | 26,212 |

## 3. Lộ trình đọc code theo 6 luồng trọng tâm (dùng để review & bảo vệ đồ án)

### Luồng 1 — Vòng lặp cốt truyện 2 ngày (Lộ trình B)
1. [GameFlow.cs](../../Assets/BlackwoodManor/Scripts/Core/GameFlow.cs): Máy trạng thái cấp ứng dụng (`Menu`, `Playing`, `Paused`, `Ending`), chọn nhân vật & chế độ chơi.
2. [M0SliceController.cs](../../Assets/BlackwoodManor/Scripts/Story/M0SliceController.cs): Bộ điều phối trung tâm của bản B (ngày/đêm, vật phẩm, HUD mục tiêu, cuốn lịch, kích hoạt kết thúc).
3. [StoryLoopModel.cs](../../Assets/BlackwoodManor/Scripts/Story/StoryLoopModel.cs): Logic thuần C# (test được không cần Unity) cho vòng 2 ngày, tiến trình 5 bước của Ollie & Toby (`LacLoi → NhanRa → CamOn → GiaiThoat`), thời gian trấn an.
4. [StoryChildWisp.cs](../../Assets/BlackwoodManor/Scripts/Story/StoryChildWisp.cs), [M0OllieWisp.cs](../../Assets/BlackwoodManor/Scripts/Story/M0OllieWisp.cs), [M0TobyWisp.cs](../../Assets/BlackwoodManor/Scripts/Story/M0TobyWisp.cs): Đốm sáng linh hồn, tuần tra, ẩn khi Bà Peake đến gần, nhận gọi tên / vật gọi hồn / di vật / nguyện vọng.
5. [EndingDirector.cs](../../Assets/BlackwoodManor/Scripts/Narrative/EndingDirector.cs) & [EndingCutscenes.cs](../../Assets/BlackwoodManor/Scripts/Sequences/EndingCutscenes.cs): Cắt cảnh & màn kết **SIÊU THOÁT** / **BÌNH MINH KHÔNG ĐẾN**, xóa ô lưu khi xong và chạy Credits.

### Luồng 2 — Co-op 2 người (Netcode for GameObjects) & Docker Dedicated Server
1. [ServerBootstrap.cs](../../Assets/BlackwoodManor/Scripts/Net/ServerBootstrap.cs): Khởi động chế độ Linux Dedicated Server headless (`-batchmode -nographics`, đọc `BW_PORT`, in `SERVER READY`).
2. [CoopSessionManager.cs](../../Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs) & [CoopRules.cs](../../Assets/BlackwoodManor/Scripts/Net/CoopRules.cs): Quản lý phòng tối đa 2 người (Evelyn/Alex), phê duyệt kết nối, ngắt kết nối an toàn, phiếu ngủ đồng thuận 2/2.
3. [NetPlayerProxy.cs](../../Assets/BlackwoodManor/Scripts/Net/NetPlayerProxy.cs), [NetPlayerProxy.Gameplay.cs](../../Assets/BlackwoodManor/Scripts/Net/NetPlayerProxy.Gameplay.cs), [NetPlayerProxy.Peake.cs](../../Assets/BlackwoodManor/Scripts/Net/NetPlayerProxy.Peake.cs), [NetPlayerProxy.Conversation.cs](../../Assets/BlackwoodManor/Scripts/Net/NetPlayerProxy.Conversation.cs): Proxy đồng bộ vị trí/đèn pin/tương tác RPC có kiểm tra tầm với & raycast phía server, đồng bộ câu hỏi LLM.
4. [NetStorySync.cs](../../Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs) & [NetPeake.cs](../../Assets/BlackwoodManor/Scripts/Net/NetPeake.cs): Đồng bộ snapshot cốt truyện, trạng thái bị bắt/hồi sinh (ACK vị trí giường) và vị trí/trạng thái Bà Peake từ server.
5. [docker-compose.yml](../../Docker/docker-compose.yml) & [Dockerfile.server](../../Docker/Dockerfile.server): Đóng gói `game-server` (healthcheck cổng UDP) nối mạng nội bộ với container `ollama`.

### Luồng 3 — Hệ thống AI 3 tầng (FSM + Đạo diễn + Học tăng cường PPO + YOLO + Ollama LLM)
1. **FSM + Đạo diễn:** [HousekeeperAI.cs](../../Assets/BlackwoodManor/Scripts/AI/HousekeeperAI.cs), [HousekeeperBrain.cs](../../Assets/BlackwoodManor/Scripts/AI/HousekeeperBrain.cs), [HorrorDirector.cs](../../Assets/BlackwoodManor/Scripts/AI/HorrorDirector.cs), [LightExposure.cs](../../Assets/BlackwoodManor/Scripts/AI/LightExposure.cs), [HousekeeperCourtyardRules.cs](../../Assets/BlackwoodManor/Scripts/AI/HousekeeperCourtyardRules.cs).
2. **Học tăng cường (RL / PPO + LSTM):** [PeakeAgent.cs](../../Assets/BlackwoodManor/Scripts/AI/RL/PeakeAgent.cs), [PeakeObservationEncoder.cs](../../Assets/BlackwoodManor/Scripts/AI/RL/PeakeObservationEncoder.cs), [PeakeReward.cs](../../Assets/BlackwoodManor/Scripts/AI/RL/PeakeReward.cs), [PeakePolicyInference.cs](../../Assets/BlackwoodManor/Scripts/AI/RL/PeakePolicyInference.cs), cùng script huấn luyện [Tools/ML/rl/run_train.py](../../Tools/ML/rl/run_train.py).
3. **Thị giác máy tính (Ống kính AI YOLOv8n):** [YoloDetector.cs](../../Assets/BlackwoodManor/Scripts/AI/Vision/YoloDetector.cs) (PC dùng `BW_YOLO.onnx` 640 GPUCompute; Android dùng `BW_YOLO_320.onnx` 320 CPU), [YoloPostprocess.cs](../../Assets/BlackwoodManor/Scripts/AI/Vision/YoloPostprocess.cs), [YoloOverlay.cs](../../Assets/BlackwoodManor/Scripts/AI/Vision/YoloOverlay.cs), cùng [Tools/ML/yolo/run_train.py](../../Tools/ML/yolo/run_train.py).
4. **LLM hội thoại (Ollama cục bộ):** [ChildConversation.cs](../../Assets/BlackwoodManor/Scripts/Story/ChildConversation.cs), [ChildConversationPrompt.cs](../../Assets/BlackwoodManor/Scripts/Story/ChildConversationPrompt.cs), [ChildConversationUI.cs](../../Assets/BlackwoodManor/Scripts/Story/ChildConversationUI.cs) (gọi `qwen2.5:1.5b` không dùng API key, tự fallback an toàn khi mất mạng).

### Luồng 4 — Mobile Android & Giao diện thích ứng
1. [MobileControls.cs](../../Assets/BlackwoodManor/Scripts/Mobile/MobileControls.cs): Tự bật khi `UnityEngine.Device.Application.isMobilePlatform == true`, dựng cần gạt & nút cảm ứng qua Input System `OnScreenStick` / `OnScreenButton`.
2. [MobileSafeArea.cs](../../Assets/BlackwoodManor/Scripts/Mobile/MobileSafeArea.cs) & [TouchLookArea.cs](../../Assets/BlackwoodManor/Scripts/Mobile/TouchLookArea.cs): Tự tránh tai thỏ/đục lỗ (`Screen.safeArea`) và vuốt nửa phải màn hình để xoay camera.

### Luồng 5 — Lưu/Tải, Đa ngôn ngữ & Hồi phục màn chết
1. [SaveSystem.cs](../../Assets/BlackwoodManor/Scripts/Core/SaveSystem.cs) & [SaveData.cs](../../Assets/BlackwoodManor/Scripts/Core/SaveData.cs): Ghi nguyên tử (tệp tạm → thay thế), kiểm tra JSON hợp lệ, nâng cấp save v1 → v2, tách ô lưu 1–2 (đơn) và ô 3 (co-op).
2. [Localization.cs](../../Assets/BlackwoodManor/Scripts/Core/Localization.cs) & [TextTable.cs](../../Assets/BlackwoodManor/Scripts/Core/TextTable.cs): Song ngữ Việt/Anh (`BW_TextTable.asset`, 574 khóa, 0 thiếu EN / rỗng VI).
3. [DeathScreenManager.cs](../../Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs): Màn chết, hồi sinh trừ 2 giờ, cơ chế tự khôi phục UI/raycast/con trỏ trong Co-op (Q1R/Q1S) và chặn kích hoạt sau khi đã vào Ending (F).

### Luồng 6 — Hai nhân vật, Đồ họa URP & Đóng gói/Kiểm thử
1. **Nhân vật:** [CharacterLoadout.cs](../../Assets/BlackwoodManor/Scripts/Characters/CharacterLoadout.cs) (Evelyn: [RecorderItem.cs](../../Assets/BlackwoodManor/Scripts/Items/RecorderItem.cs) + [DetectiveMindMap.cs](../../Assets/BlackwoodManor/Scripts/Characters/DetectiveMindMap.cs); Alex: [PhoneItem.cs](../../Assets/BlackwoodManor/Scripts/Characters/PhoneItem.cs) + [LivestreamChat.cs](../../Assets/BlackwoodManor/Scripts/Characters/LivestreamChat.cs) + [NightVisionItem.cs](../../Assets/BlackwoodManor/Scripts/Characters/NightVisionItem.cs)).
2. **Đồ họa URP:** [BWVolumetricFogFeature.cs](../../Assets/BlackwoodManor/Scripts/Rendering/BWVolumetricFogFeature.cs) (sương thể tích Render Graph), [HorrorPostFX.cs](../../Assets/BlackwoodManor/Scripts/Horror/HorrorPostFX.cs), [ShadowBudget.cs](../../Assets/BlackwoodManor/Scripts/Rendering/ShadowBudget.cs).
3. **Build & Playtest tự động:** [BlackwoodBuildTools.cs](../../Assets/BlackwoodManor/Editor/BlackwoodBuildTools.cs) (Build Windows / Linux Dedicated Server / Android APK / RL Arena) và [BlackwoodM0Playtest.cs](../../Assets/BlackwoodManor/Editor/BlackwoodM0Playtest.cs) (chơi thử tự động đơn thắng/thua, ML/YOLO, Co-op Docker + Ollama, Android Device Simulator).

## 4. Danh mục đầy đủ toàn bộ file mã nguồn

### `Assets/BlackwoodManor/Scripts` — Runtime Scripts (Game Core, AI, Netcode, Story, UI, Mobile) (201 files, 35,745 dòng)

#### `AI` (12 files, 2,095 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [BlackwoodAIConfig.cs](../../Assets/BlackwoodManor/Scripts/AI/BlackwoodAIConfig.cs) | 28 | `BlackwoodAIConfig` | — |
| [BreathHold.cs](../../Assets/BlackwoodManor/Scripts/AI/BreathHold.cs) | 94 | `BreathHold` | Mini-game nín thở khi bà Quản Gia đứng sát chỗ trốn: giữ Space, thanh hơi cạn dần. Thả sớm hoặc cạn hơi → thất bại (bị lôi ra). Gi |
| [HidingSpot.cs](../../Assets/BlackwoodManor/Scripts/AI/HidingSpot.cs) | 140 | `HidingSpot, Kind` | Chỗ trốn: tủ áo hoặc gầm giường (port ý tưởng FpsHorrorKit.HidingSystem, viết lại cho PlayerController). E để vào/ra. Trong lúc tr |
| [HorrorDirector.cs](../../Assets/BlackwoodManor/Scripts/AI/HorrorDirector.cs) | 68 | `HorrorDirector, Coop, TargetReason` | Đo nhịp căng thẳng và trả hệ số, độc lập với Unity và mạng. |
| [HorrorDirectorDebugUI.cs](../../Assets/BlackwoodManor/Scripts/AI/HorrorDirectorDebugUI.cs) | 60 | `HorrorDirectorDebugUI` | — |
| [HousekeeperAI.Director.cs](../../Assets/BlackwoodManor/Scripts/AI/HousekeeperAI.Director.cs) | 107 | `HousekeeperAI` | — |
| [HousekeeperAI.cs](../../Assets/BlackwoodManor/Scripts/AI/HousekeeperAI.cs) | 1077 | `HousekeeperAI` | "Chấp Pháp Quản Gia" — AI săn đuổi tầng 2 (PROMPT 5.8). Viết mới, mượn ý tưởng LOS + jumpscare của GhostAI. Quyết định trạng thái  |
| [HousekeeperBrain.cs](../../Assets/BlackwoodManor/Scripts/AI/HousekeeperBrain.cs) | 159 | `HousekeeperState, StunCause, Perception, HousekeeperBrain` | Lý do vào trạng thái choáng (quyết định trạng thái sau khi hết choáng). |
| [HousekeeperConfig.cs](../../Assets/BlackwoodManor/Scripts/AI/HousekeeperConfig.cs) | 74 | `HousekeeperConfig` | Thông số "Chấp Pháp Quản Gia" (PROMPT 5.8). Chỉnh ở Inspector, không sửa code. |
| [HousekeeperCourtyardRules.cs](../../Assets/BlackwoodManor/Scripts/AI/HousekeeperCourtyardRules.cs) | 195 | `HousekeeperCourtyardRules, CourtyardPatrolScheduler` | Logic thuần (không phụ thuộc MonoBehaviour) cho tuần tra ngoài sân và vùng cấm Nhà Hale của Bà Peake. Được dùng chung bởi Housekee |
| [LightExposure.cs](../../Assets/BlackwoodManor/Scripts/AI/LightExposure.cs) | 62 | `LightExposure` | Mức "chói mắt" của Mrs. Peake khi bị rọi đèn pin thẳng vào mặt — C# thuần để test EditMode. Rọi liên tục: thanh đầy dần (đồng thời |
| [PlayerNoiseEmitter.cs](../../Assets/BlackwoodManor/Scripts/AI/PlayerNoiseEmitter.cs) | 31 | `PlayerNoiseEmitter` | Gắn lên Player: chạy (Shift) phát tiếng động bán kính 8 m mỗi 0.5 s, đi bộ 2 m (PROMPT 5.1). |

#### `AI/RL` (12 files, 2,480 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [IPeakeNavigator.cs](../../Assets/BlackwoodManor/Scripts/AI/RL/IPeakeNavigator.cs) | 15 | `IPeakeNavigator` | — |
| [PeakeAgent.Evaluation.cs](../../Assets/BlackwoodManor/Scripts/AI/RL/PeakeAgent.Evaluation.cs) | 106 | `PeakeAgent, EvaluationEpisode` | — |
| [PeakeAgent.Navigation.cs](../../Assets/BlackwoodManor/Scripts/AI/RL/PeakeAgent.Navigation.cs) | 164 | `PeakeAgent` | — |
| [PeakeAgent.cs](../../Assets/BlackwoodManor/Scripts/AI/RL/PeakeAgent.cs) | 717 | `PeakeAgent` | Agent học tăng cường (PPO + LSTM) điều khiển phần CHỌN NƠI ĐI của Bà Peake trong BW_RLArena. Các trạng thái Stunned, Kill, Inspect |
| [PeakeObservationEncoder.cs](../../Assets/BlackwoodManor/Scripts/AI/RL/PeakeObservationEncoder.cs) | 218 | `PeakeObservationInput, PeakeObservationEncoder` | Mã hoá quan sát về [-1, 1] và tính action mask rời rạc cho PeakeAgent (thuần C#, test được bằng EditMode). Bố cục vector (tổng 23  |
| [PeakePolicyInference.cs](../../Assets/BlackwoodManor/Scripts/AI/RL/PeakePolicyInference.cs) | 62 | `PeakePolicyInference` | — |
| [PeakeReward.cs](../../Assets/BlackwoodManor/Scripts/AI/RL/PeakeReward.cs) | 62 | `EpisodeEndReason, PeakeRewardConfig, PeakeReward` | Hàm tính phần thưởng và điều kiện kết thúc tập thuần C# cho Bà Peake RL (test được bằng EditMode). |
| [RLArenaDebugOverlay.cs](../../Assets/BlackwoodManor/Scripts/AI/RL/RLArenaDebugOverlay.cs) | 266 | `RLArenaDebugOverlay` | Lớp vẽ sơ đồ debug từ trên xuống cho camera quan sát BW_RLArena (chỉ chạy khi KHÔNG phải batchmode/headless). Giúp giữ scene hoàn  |
| [RLConfig.cs](../../Assets/BlackwoodManor/Scripts/AI/RL/RLConfig.cs) | 117 | `RLWaypointEntry, RLHidingSpotEntry, RLConfig` | Cấu hình trung tâm cho môi trường huấn luyện học tăng cường Bà Peake (ML-Agents, PPO). Lưu tại Assets/BlackwoodManor/Data/Configs/ |
| [RLDoor.cs](../../Assets/BlackwoodManor/Scripts/AI/RL/RLDoor.cs) | 60 | `RLDoor` | Cửa rút gọn trong BW_RLArena: không âm thanh/renderer, giữ collider vật lý để che tầm nhìn khi đóng; khi Bà Peake hoặc RunnerBot t |
| [RunnerBot.cs](../../Assets/BlackwoodManor/Scripts/AI/RL/RunnerBot.cs) | 460 | `RunnerBot` | Bot người chơi giả lập trong BW_RLArena (NavMeshAgent, tốc độ đi/chạy giống PlayerController). Mỗi tập chọn ngẫu nhiên tính cách ( |
| [RunnerPolicy.cs](../../Assets/BlackwoodManor/Scripts/AI/RL/RunnerPolicy.cs) | 233 | `RunnerPersonality, RunnerIntent, RunnerPolicyParams, RunnerObservation` | Độ liều 0..1 (cao = ít sợ, chịu đứng gần hơn trước khi chạy/trốn). |

#### `AI/Vision` (4 files, 553 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [VisionConfig.cs](../../Assets/BlackwoodManor/Scripts/AI/Vision/VisionConfig.cs) | 15 | `VisionConfig` | — |
| [YoloDetector.cs](../../Assets/BlackwoodManor/Scripts/AI/Vision/YoloDetector.cs) | 273 | `YoloDetector` | — |
| [YoloOverlay.cs](../../Assets/BlackwoodManor/Scripts/AI/Vision/YoloOverlay.cs) | 166 | `YoloOverlay` | — |
| [YoloPostprocess.cs](../../Assets/BlackwoodManor/Scripts/AI/Vision/YoloPostprocess.cs) | 99 | `YoloPostprocess` | — |

#### `Audio` (5 files, 2,213 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [FootstepSurface.cs](../../Assets/BlackwoodManor/Scripts/Audio/FootstepSurface.cs) | 52 | `SurfaceType, FootstepSurface` | Đánh dấu loại bề mặt cho GameObject (Đất hoặc Gỗ) để hệ thống bước chân phát âm thanh tương ứng. |
| [FootstepZone.cs](../../Assets/BlackwoodManor/Scripts/Audio/FootstepZone.cs) | 169 | `FootstepZone` | Vùng nhận diện bề mặt bước chân ưu tiên cao nhất (FootstepZone). Tự đăng ký vào danh sách tĩnh khi kích hoạt, kiểm tra tọa độ chân |
| [PlayerBreathing.cs](../../Assets/BlackwoodManor/Scripts/Audio/PlayerBreathing.cs) | 445 | `PlayerBreathing` | Quản lý âm thanh thở hổn hển khi thể lực (stamina) cạn kiệt và tiếng hớp hơi hoảng loạn khi stamina vừa chạm 0. Có cơ chế Hysteres |
| [PlayerFootsteps.cs](../../Assets/BlackwoodManor/Scripts/Audio/PlayerFootsteps.cs) | 1166 | `PlayerFootsteps` | Quản lý âm thanh bước chân của người chơi: phân biệt Đất và Gỗ, đi bộ và chạy, tiếng ván gỗ cọt kẹt và tiếp đất. Hoạt động theo qu |
| [PlayerHeartbeat.cs](../../Assets/BlackwoodManor/Scripts/Audio/PlayerHeartbeat.cs) | 381 | `PlayerHeartbeat` | Quản lý tiếng tim đập hồi hộp, đập nhanh và to dần khi người chơi ở gần con ma (GhostAI). Nhận diện ma theo sqrMagnitude, làm mới  |

#### `Characters` (9 files, 826 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [CharacterLoadout.cs](../../Assets/BlackwoodManor/Scripts/Characters/CharacterLoadout.cs) | 72 | `CharacterLoadout` | Gán bộ công cụ theo nhân vật vào thanh đồ (slot 2–4; slot 1 luôn là đèn pin, không đụng). Chạy trước HotbarInventory.Awake vì than |
| [ChatDirector.cs](../../Assets/BlackwoodManor/Scripts/Characters/ChatDirector.cs) | 47 | `Threat, ChatDirector` | Mức đe dọa của Mrs. Peake đối với Alex (đầu vào của khung chat). |
| [DetectiveMindMap.cs](../../Assets/BlackwoodManor/Scripts/Characters/DetectiveMindMap.cs) | 161 | `DetectiveMindMap, Node, Link` | Sơ đồ trinh thám của Evelyn (phím M): bảng ghim các manh mối đã thu thập, sợi chỉ đỏ nối hai manh mối khi đã có đủ cả hai, kèm dòn |
| [FlashUtil.cs](../../Assets/BlackwoodManor/Scripts/Characters/FlashUtil.cs) | 51 | `FlashUtil` | Đèn flash dùng chung (máy ảnh film của Evelyn, điện thoại của Alex): chớp sáng ngắn, làm choáng Mrs. Peake nếu bà ở trong nón flas |
| [HiddenInk.cs](../../Assets/BlackwoodManor/Scripts/Characters/HiddenInk.cs) | 35 | `HiddenInk` | Dấu vết chỉ thấy qua kính nhìn đêm của Alex: dấu chân huỳnh quang, chữ máu trên tường, gợi ý mã két. Renderer con bị tắt mặc định; |
| [LivestreamChat.cs](../../Assets/BlackwoodManor/Scripts/Characters/LivestreamChat.cs) | 171 | `LivestreamChat` | Khung livestream của Alex (góc trái màn hình): nút LIVE, số người xem, luồng chat. Cầm điện thoại thì phóng to. Tài khoản ma (khôn |
| [NightVisionItem.cs](../../Assets/BlackwoodManor/Scripts/Characters/NightVisionItem.cs) | 110 | `NightVisionItem` | Máy quay nhìn đêm của Alex (slot 3). Chuột trái bật/tắt: khuếch đại sáng + tông xanh + nhiễu hạt, đèn hồng ngoại rọi trước mặt, hi |
| [PhoneItem.cs](../../Assets/BlackwoodManor/Scripts/Characters/PhoneItem.cs) | 90 | `PhoneItem` | Điện thoại livestream của Alex (slot 2). Cầm trên tay thì khung chat phóng to (); chuột trái bật đèn flash (tốn pin) làm choáng Mr |
| [PlayerLook.cs](../../Assets/BlackwoodManor/Scripts/Characters/PlayerLook.cs) | 89 | `PlayerLook` | Ngoại hình cơ thể người chơi theo nhân vật: Evelyn mặc áo khoác len dài tay, Alex áo nỉ xám than + găng tay da. Đổi vật liệu của l |

#### `Core` (21 files, 1,594 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [AchievementService.cs](../../Assets/BlackwoodManor/Scripts/Core/AchievementService.cs) | 81 | `IAchievementBackend, AchievementService` | Cổng thành tựu ngoài (Steamworks…). Gắn bằng khi có AppID. |
| [BlackwoodHUD.cs](../../Assets/BlackwoodManor/Scripts/Core/BlackwoodHUD.cs) | 296 | `BlackwoodHUD` | HUD tối giản: prompt tương tác (giữa-dưới), thông báo ngắn (trên), phụ đề (dưới). Tự dựng Canvas lúc chạy. Các UI khác (Sổ tay, đọ |
| [CharacterProfile.cs](../../Assets/BlackwoodManor/Scripts/Core/CharacterProfile.cs) | 38 | `PlayerCharacter, CharacterProfile` | Nhân vật người chơi chọn ở đầu game. Chỉ thêm giá trị mới ở cuối (lưu theo tên). |
| [Checkpoint.cs](../../Assets/BlackwoodManor/Scripts/Core/Checkpoint.cs) | 57 | `Checkpoint` | Điểm lưu. Vy đi vào vùng trigger → CheckpointManager ghi nhận và tự lưu. Hướng forward của Transform là hướng Vy nhìn khi hồi sinh |
| [CheckpointManager.cs](../../Assets/BlackwoodManor/Scripts/Core/CheckpointManager.cs) | 98 | `CheckpointManager` | Quản lý checkpoint. Dời Transform "SpawnPoint" (mà DeathScreenManager dùng để hồi sinh) tới checkpoint gần nhất, nên không cần sửa |
| [Difficulty.cs](../../Assets/BlackwoodManor/Scripts/Core/Difficulty.cs) | 23 | `Difficulty` | Độ khó (Cài đặt › Trò chơi): 0 = Dễ, 1 = Thường, 2 = Ác mộng. Chỉ là các hệ số nhân lên thông số trong HousekeeperConfig / ToolsCo |
| [FlagActivator.cs](../../Assets/BlackwoodManor/Scripts/Core/FlagActivator.cs) | 39 | `FlagActivator` | Bật/tắt các object theo một cờ cốt truyện (ví dụ: nắp hầm biến mất khi có CellarOpened). Tự đồng bộ cả sau khi nạp game. |
| [GameEvents.cs](../../Assets/BlackwoodManor/Scripts/Core/GameEvents.cs) | 39 | `NoiseType, GameEvents` | Sự kiện toàn cục (static C# events). Các hệ thống đăng ký trong OnEnable và hủy trong OnDisable. |
| [GameFlow.cs](../../Assets/BlackwoodManor/Scripts/Core/GameFlow.cs) | 41 | `FlowState, StartMode, GameFlow, AudioMix` | Luồng game (menu → intro → chơi → tạm dừng). AI và hù dọa chỉ chạy khi Playing. |
| [GameManager.cs](../../Assets/BlackwoodManor/Scripts/Core/GameManager.cs) | 194 | `ISaveParticipant, GameManager` | Thành phần có trạng thái cần lưu/nạp. |
| [Localization.cs](../../Assets/BlackwoodManor/Scripts/Core/Localization.cs) | 55 | `Language, Loc` | Ngôn ngữ hiển thị. Chỉ thêm giá trị mới ở cuối. |
| [ModalUI.cs](../../Assets/BlackwoodManor/Scripts/Core/ModalUI.cs) | 70 | `ModalUI` | Quản lý các UI chặn điều khiển (Sổ tay, đọc tài liệu, keypad, đối thoại). Khi có ít nhất 1 UI mở: tắt PlayerController, mở chuột.  |
| [PlayerState.cs](../../Assets/BlackwoodManor/Scripts/Core/PlayerState.cs) | 12 | `PlayerState` | Trạng thái người chơi dùng chung giữa các hệ thống (không phụ thuộc chéo namespace). |
| [RoomMarker.cs](../../Assets/BlackwoodManor/Scripts/Core/RoomMarker.cs) | 22 | `RoomMarker` | Đánh dấu một phòng (tên + khung) để dễ tìm trong Scene view. Không có logic runtime. |
| [SaveData.cs](../../Assets/BlackwoodManor/Scripts/Core/SaveData.cs) | 80 | `SaveData` | Dữ liệu lưu game (JSON). Không lưu pixel ảnh, chỉ lưu id manh mối. |
| [SaveSystem.cs](../../Assets/BlackwoodManor/Scripts/Core/SaveSystem.cs) | 120 | `SaveSystem` | 3 ô lưu ở Application.persistentDataPath/khoahon_save_{0..2}.json. Các hàm Exists/Read/Write/Delete làm việc trên ô hiện tại (, nh |
| [StoryFlag.cs](../../Assets/BlackwoodManor/Scripts/Core/StoryFlag.cs) | 76 | `StoryFlag, GameStage, Hanh, ChronoYear` | Cờ cốt truyện. Chỉ thêm giá trị mới ở cuối để không lệch dữ liệu đã lưu. |
| [StoryFlags.cs](../../Assets/BlackwoodManor/Scripts/Core/StoryFlags.cs) | 64 | `StoryFlags` | Tập cờ cốt truyện (C# thuần, test được ở EditMode). |
| [TextTable.cs](../../Assets/BlackwoodManor/Scripts/Core/TextTable.cs) | 83 | `TextTable, Entry, T` | Bảng chuỗi hiển thị (key → tiếng Việt / tiếng Anh). Mọi chuỗi UI chung đặt ở đây, không hardcode trong script. Trả về theo ; thiếu |
| [UIFactory.cs](../../Assets/BlackwoodManor/Scripts/Core/UIFactory.cs) | 79 | `UIFactory` | Hàm tiện ích dựng UI bằng code (uGUI + TMP) với font tiếng Việt. |
| [UIStyle.cs](../../Assets/BlackwoodManor/Scripts/Core/UIStyle.cs) | 27 | `UIStyle` | Font và màu dùng chung cho UI Khóa Hồn. |

#### `Debug` (3 files, 766 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [BlackwoodAutoWalker.cs](../../Assets/BlackwoodManor/Scripts/Debug/BlackwoodAutoWalker.cs) | 93 | `BlackwoodAutoWalker` | Công cụ kiểm thử (Editor/Dev): điều khiển CharacterController của Vy đi qua danh sách điểm, dùng đường NavMesh nếu có, nếu không t |
| [BlackwoodCheatPanel.cs](../../Assets/BlackwoodManor/Scripts/Debug/BlackwoodCheatPanel.cs) | 127 | `CheatSettings, BlackwoodCheatPanel` | Cờ debug dùng chung (AI đọc để tạm dừng). |
| [YoloDataCapture.cs](../../Assets/BlackwoodManor/Scripts/Debug/YoloDataCapture.cs) | 546 | `YoloDataCapture, YoloClass` | Bộ thu dữ liệu YOLO tự động gắn nhãn khi Play: chụp 640x360 JPG ở cuối khung hình, chiếu bounds 3D của 5 lớp (peake, wisp, pickup, |

#### `Ghost` (4 files, 1,225 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [GhostAI.cs](../../Assets/BlackwoodManor/Scripts/Ghost/GhostAI.cs) | 684 | `GhostAI, GhostState` | Máy trạng thái và trí tuệ nhân tạo (AI) cho con ma rượt đuổi người chơi. |
| [GhostAmbientSound.cs](../../Assets/BlackwoodManor/Scripts/Ghost/GhostAmbientSound.cs) | 374 | `GhostAmbientSound` | Phát âm thanh ghê rợn liên tục trên con ma. Càng gần người chơi, tiếng ma kêu rên rỉ và thở càng to dần, tạo cảm giác sợ hãi. Hỗ t |
| [GhostFloat.cs](../../Assets/BlackwoodManor/Scripts/Ghost/GhostFloat.cs) | 76 | `GhostFloat` | Hiệu ứng con ma bay lơ lửng bồng bềnh và nghiêng mình khi lướt đi. |
| [GhostMaterialFixer.cs](../../Assets/BlackwoodManor/Scripts/Ghost/GhostMaterialFixer.cs) | 91 | `GhostMaterialFixer` | Tự động sửa và áp dụng vật liệu URP chuẩn cho con ma, đảm bảo không bao giờ bị màu hồng. |

#### `Horror` (13 files, 1,245 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [AmbientScares.cs](../../Assets/BlackwoodManor/Scripts/Horror/AmbientScares.cs) | 73 | `AmbientScares` | Nền âm thanh nhà + hù dọa ngẫu nhiên quanh Vy (tiếng gõ, cót két, đập rầm, thì thầm sau lưng). Lý trí càng thấp hù càng dày. Sting |
| [AudioOcclusion.cs](../../Assets/BlackwoodManor/Scripts/Horror/AudioOcclusion.cs) | 71 | `AudioOcclusion` | Âm thanh bị tường che khuất: bắn tia từ nguồn tới tai người chơi, đếm số vật cản rồi hạ tần số cắt của AudioLowPassFilter (nghe đụ |
| [CameraShake.cs](../../Assets/BlackwoodManor/Scripts/Horror/CameraShake.cs) | 52 | `CameraShake` | Rung camera người chơi (nhà rung, xích đứt, va chạm). Tự tạo khi cần; dịch localPosition rồi trả về. |
| [DustMotes.cs](../../Assets/BlackwoodManor/Scripts/Horror/DustMotes.cs) | 69 | `DustMotes` | Bụi lơ lửng trong không khí quanh người chơi. Hạt dùng shader có nhận sáng nên chỉ hiện lên khi lọt vào luồng đèn pin / vệt trăng  |
| [GhostFloat.cs](../../Assets/BlackwoodManor/Scripts/Horror/GhostFloat.cs) | 43 | `GhostFloat` | Bóng ma lơ lửng: nhấp nhô chậm, nghiêng nhẹ như bị gió lạnh lay, độ sáng phập phồng (hệ số nhân của đèn hào quang). Chỉ đổi transf |
| [HorrorPostFX.cs](../../Assets/BlackwoodManor/Scripts/Horror/HorrorPostFX.cs) | 103 | `HorrorPostFX` | Hậu kỳ động: màu u ám, nhiễu phim, viền tối; khi bà Quản Gia lại gần → quang sai, méo ống kính, nhiễu dày; khi bị truy đuổi → ửng  |
| [HousekeeperBodyIK.cs](../../Assets/BlackwoodManor/Scripts/Horror/HousekeeperBodyIK.cs) | 84 | `HousekeeperBodyIK` | IK thân trên của Mrs. Peake (gắn cùng GameObject với Animator; layer 0 phải bật IK Pass): quay đầu dõi theo người chơi khi đã thấy |
| [HousekeeperCreep.cs](../../Assets/BlackwoodManor/Scripts/Horror/HousekeeperCreep.cs) | 175 | `HousekeeperCreep` | Lớp chuyển động thủ tục chồng lên Animator của Mrs. Peake (chạy ở LateUpdate, không cần clip riêng): dáng "sai" — đầu nghiêng lệch |
| [HousekeeperFootsteps.cs](../../Assets/BlackwoodManor/Scripts/Horror/HousekeeperFootsteps.cs) | 63 | `HousekeeperFootsteps` | Tiếng bước chân nặng của Mrs. Peake trên sàn gỗ: phát theo quãng đường đi được (khớp sải chân), 3D + bị tường che thì đục. Bước nh |
| [JumpscareFX.cs](../../Assets/BlackwoodManor/Scripts/Horror/JumpscareFX.cs) | 153 | `JumpscareFX` | Jumpscare khi bị bắt: chớp đỏ/đen + nhiễu + rung camera + tiếng thét; giữ khuôn mặt bà Quản Gia sát camera (ẩn ảnh jumpscare cũ củ |
| [PresenceFX.cs](../../Assets/BlackwoodManor/Scripts/Horror/PresenceFX.cs) | 129 | `PresenceFX` | "Hiện tượng" báo Mrs. Peake đang ở gần mà chưa thấy bạn: đèn pin nhiễu chập chờn kèm tiếng rè điện, hơi thở người chơi hóa khói lạ |
| [StormDirector.cs](../../Assets/BlackwoodManor/Scripts/Horror/StormDirector.cs) | 158 | `StormDirector` | Đêm giông: mưa trên mái + gió rít (stereo, đục đi khi ở trong nhà), thỉnh thoảng chớp lóe — ánh chớp dùng chính đèn trăng (đèn Dir |
| [TensionMusic.cs](../../Assets/BlackwoodManor/Scripts/Horror/TensionMusic.cs) | 72 | `TensionMusic` | Nhạc nền động theo mức nguy hiểm (không cắt bài đột ngột): drone trầm luôn thấp thoáng; cụm đàn dây nghịch tai dâng lên khi Mrs. P |

#### `Interaction` (12 files, 1,010 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [DocumentReaderUI.cs](../../Assets/BlackwoodManor/Scripts/Interaction/DocumentReaderUI.cs) | 143 | `DocumentReaderUI` | Màn hình đọc tài liệu: giấy cũ, chữ hiện dần, có nút đóng. Đọc lần đầu thì ghi vào Sổ tay. Cũng dùng để xem lại mục Sổ tay (không  |
| [DoorInteractable.cs](../../Assets/BlackwoodManor/Scripts/Interaction/DoorInteractable.cs) | 338 | `DoorInteractable` | Cửa bản lề (port ý tưởng từ FpsHorrorKit.DoorSystem). Có thể khóa bằng chìa (keyId) hoặc khóa cứng. Đặt component lên pivot bản lề |
| [IInteractable.cs](../../Assets/BlackwoodManor/Scripts/Interaction/IInteractable.cs) | 12 | `IInteractable` | Vật thể tương tác được bằng phím E. |
| [InfoInteractable.cs](../../Assets/BlackwoodManor/Scripts/Interaction/InfoInteractable.cs) | 22 | `InfoInteractable` | Vật chỉ để xem: hiện prompt (ví dụ "Bị khóa bằng 5 sợi xích") và phụ đề khi nhấn E. |
| [KeyRing.cs](../../Assets/BlackwoodManor/Scripts/Interaction/KeyRing.cs) | 29 | `KeyRing` | Chùm chìa khóa Vy đang giữ (theo id). |
| [NoisyProp.cs](../../Assets/BlackwoodManor/Scripts/Interaction/NoisyProp.cs) | 33 | `NoisyProp` | Đồ vật vật lý (chai, cốc, ấm, chậu…): va chạm đủ mạnh thì phát tiếng và gây tiếng động — Mrs. Peake nghe được và chuyển sang Nghi  |
| [Pickup.cs](../../Assets/BlackwoodManor/Scripts/Interaction/Pickup.cs) | 154 | `Pickup` | Vật nhặt được. Một lần nhặt có thể cho nhiều thứ: chìa khóa, pin, phim, cờ cốt truyện, mục Sổ tay (tài liệu/băng/kỷ vật). Nhặt xon |
| [PlayerInteractor.cs](../../Assets/BlackwoodManor/Scripts/Interaction/PlayerInteractor.cs) | 101 | `PlayerInteractor` | Gắn lên Player. Raycast từ camera 2.2 m, hiện prompt và gọi Interact() khi nhấn E. |
| [PlayerPushProps.cs](../../Assets/BlackwoodManor/Scripts/Interaction/PlayerPushProps.cs) | 26 | `PlayerPushProps` | Cho người chơi (CharacterController) xô ngã đồ vật có Rigidbody khi đi/chạy qua — chạy thì đẩy mạnh hơn. Gắn cùng GameObject với P |
| [ReadableDocument.cs](../../Assets/BlackwoodManor/Scripts/Interaction/ReadableDocument.cs) | 29 | `ReadableDocument` | Tài liệu đặt cố định trong nhà (bảng đồng, di thư, mẩu báo…). Đọc được nhiều lần, lần đầu đọc thì tự ghi vào Sổ tay. Port ý tưởng  |
| [SceneInteractionId.cs](../../Assets/BlackwoodManor/Scripts/Interaction/SceneInteractionId.cs) | 64 | `SceneInteractionId` | Đường dẫn theo tên và thứ tự giữa các đối tượng trùng tên, kể cả đối tượng đang ẩn. |
| [StoryTrigger.cs](../../Assets/BlackwoodManor/Scripts/Interaction/StoryTrigger.cs) | 59 | `StoryTrigger` | Vùng trigger kịch bản: khi Vy đi vào lần đầu → bật cờ, đổi giai đoạn, đóng + khóa cửa, hiện phụ đề. Ví dụ: cửa chính sập khóa sau  |

#### `Inventory` (16 files, 5,291 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [ArmIKVerificationSuite.cs](../../Assets/BlackwoodManor/Scripts/Inventory/ArmIKVerificationSuite.cs) | 334 | `ArmIKVerificationSuite` | Kịch bản kiểm thử toàn diện thu thập số liệu đa góc nhìn (Pitch 0°, +60°, -60°) cho 3 tình huống (Đèn pin, Radar, Ô trống) và kiểm |
| [FlashlightDebugOverlay.cs](../../Assets/BlackwoodManor/Scripts/Inventory/FlashlightDebugOverlay.cs) | 107 | `FlashlightDebugOverlay` | Bảng hiển thị thông số gỡ lỗi nhanh cho Flashlight và hệ thống Input (Bật/Tắt bằng phím F9) |
| [FlashlightItem.cs](../../Assets/BlackwoodManor/Scripts/Inventory/FlashlightItem.cs) | 266 | `FlashlightItem` | Điều khiển Đèn pin cầm tay (Bật/Tắt, SpotLight thật, Emission kính, tiếng click, giật model) |
| [HandPose.cs](../../Assets/BlackwoodManor/Scripts/Inventory/HandPose.cs) | 92 | `FingerPose, HandPose` | Lưu cấu hình tư thế các ngón tay cho vật phẩm cầm tay (Hand Pose) |
| [HandRig.cs](../../Assets/BlackwoodManor/Scripts/Inventory/HandRig.cs) | 410 | `HandRig, FingerJoints, SingleHand` | Điều khiển hệ thống bàn tay viewmodel của nhân vật Player (khớp ngón tay, tư thế HandPose, cử động ngón cái, bám điểm nắm Grip, Tw |
| [HeldItem.cs](../../Assets/BlackwoodManor/Scripts/Inventory/HeldItem.cs) | 86 | `HeldItem` | Lớp cơ sở cho các vật phẩm người chơi cầm trên tay (Viewmodel) |
| [HotbarInventory.cs](../../Assets/BlackwoodManor/Scripts/Inventory/HotbarInventory.cs) | 564 | `HotbarInventory` | Quản lý túi đồ 4 ô (Hotbar), chuyển đổi ô vật phẩm, chuyển động nâng/hạ vật phẩm cầm tay |
| [HotbarUI.cs](../../Assets/BlackwoodManor/Scripts/Inventory/HotbarUI.cs) | 246 | `HotbarUI, SlotUI` | Giao diện thanh Hotbar 4 ô ở giữa-dưới màn hình |
| [ItemData.cs](../../Assets/BlackwoodManor/Scripts/Inventory/ItemData.cs) | 129 | `ItemType, GripType, ItemData` | Định nghĩa thông tin một vật phẩm trong Hotbar và cách bàn tay cầm nó |
| [PlayerArmIK.cs](../../Assets/BlackwoodManor/Scripts/Inventory/PlayerArmIK.cs) | 1303 | `ArmIKAnimatorBridge, PlayerArmIK, FingerBoneChain, ArmChain` | Cầu nối nhận sự kiện OnAnimatorIK từ Unity Animator trên civilian_girl và chuyển tiếp tới PlayerArmIK. |
| [PlayerArmIKTuningUI.cs](../../Assets/BlackwoodManor/Scripts/Inventory/PlayerArmIKTuningUI.cs) | 374 | `PlayerArmIKTuningUI` | Bảng công cụ tinh chỉnh IK và vị trí vật phẩm trực tiếp trong Play Mode (Phím F12 để bật/tắt). Hỗ trợ tinh chỉnh: ikTargetLocalPos |
| [Radar3DScreen.cs](../../Assets/BlackwoodManor/Scripts/Inventory/Radar3DScreen.cs) | 278 | `Radar3DScreen` | Giao diện Radar 3D gắn trực tiếp lên màn hình máy Radar trong không gian thế giới (Diegetic World Space UI) Tự động tạo và điều kh |
| [RadarHUD.cs](../../Assets/BlackwoodManor/Scripts/Inventory/RadarHUD.cs) | 413 | `RadarHUD` | Giao diện Radar góc dưới phải màn hình (quét 360 độ, hiển thị vị trí ma tương đối, blip pool) |
| [RadarItem.cs](../../Assets/BlackwoodManor/Scripts/Inventory/RadarItem.cs) | 210 | `RadarItem` | Điều khiển thiết bị Radar cầm tay (kích hoạt quét sóng, điều khiển RadarHUD, emission màn hình) |
| [ViewModelRoot.cs](../../Assets/BlackwoodManor/Scripts/Inventory/ViewModelRoot.cs) | 233 | `ViewModelRoot` | Gốc Viewmodel chứa cả hai bàn tay và vật phẩm đang cầm. Mọi chuyển động (sway, bobbing, né tường, giật recoil, nâng/hạ) đều áp lên |
| [ViewModelSway.cs](../../Assets/BlackwoodManor/Scripts/Inventory/ViewModelSway.cs) | 246 | `ViewModelSway` | Điều khiển chuyển động mô hình cầm tay (Viewmodel Sway, Bobbing, Wall Avoidance) |

#### `Items` (11 files, 900 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [BatteryPool.cs](../../Assets/BlackwoodManor/Scripts/Items/BatteryPool.cs) | 143 | `BatteryPool` | Kho pin của người chơi: mỗi dụng cụ một loại pin riêng () — viên đang lắp + viên dự phòng. Đèn pin: pin đại (D) · Máy ghi âm: pin  |
| [BatteryReload.cs](../../Assets/BlackwoodManor/Scripts/Items/BatteryReload.cs) | 127 | `BatteryReload` | Thay pin cho dụng cụ đang cầm (phím R): tháo viên cũ (dụng cụ tắt ngay), sau giây lắp một viên dự phòng đầy. Hết dự phòng thì báo  |
| [CrowbarItem.cs](../../Assets/BlackwoodManor/Scripts/Items/CrowbarItem.cs) | 14 | `CrowbarItem` | Xà beng (Slot 4). Không dùng để đánh. Việc nạy (cửa sổ sảnh, thùng gỗ) do Interactable kiểm tra cờ HasCrowbar, nên chuột trái khôn |
| [FilmCameraItem.cs](../../Assets/BlackwoodManor/Scripts/Items/FilmCameraItem.cs) | 30 | `FilmCameraItem` | Máy ảnh film có flash (Evelyn, slot 3): mỗi lần chụp tốn 1 kiểu phim, có thời gian hồi. Flash trúng Mrs. Peake trong tầm → bà choá |
| [FilmStock.cs](../../Assets/BlackwoodManor/Scripts/Items/FilmStock.cs) | 45 | `FilmStock` | Số kiểu phim còn lại của máy ảnh. |
| [FlashlightBatteryDrain.cs](../../Assets/BlackwoodManor/Scripts/Items/FlashlightBatteryDrain.cs) | 73 | `FlashlightBatteryDrain` | Pin của đèn pin (Slot 1, pin đại D): trừ điện khi đèn sáng, cạn thì TẮT hẳn (bấm lại chỉ nghe tiếng công tắc), pin yếu thì chập ch |
| [HotbarGate.cs](../../Assets/BlackwoodManor/Scripts/Items/HotbarGate.cs) | 101 | `HotbarGate, GatedSlot` | Khóa ô hotbar cho tới khi có đồ (ô 4 xà beng mở khi có cờ HasCrowbar), không sửa HotbarInventory: ẩn icon bằng SetSlotData(null) v |
| [PowerCells.cs](../../Assets/BlackwoodManor/Scripts/Items/PowerCells.cs) | 85 | `CellType, PowerCells` | Loại pin. Chỉ thêm giá trị mới ở cuối (lưu theo chỉ số). |
| [RecorderItem.cs](../../Assets/BlackwoodManor/Scripts/Items/RecorderItem.cs) | 171 | `RecorderItem` | Máy ghi âm cassette định hướng của Evelyn (slot 2). Chuột trái bật/tắt nghe (LED, hao pin). Khi nghe: bắt tiếng chìa khóa/bước châ |
| [RelicInventory.cs](../../Assets/BlackwoodManor/Scripts/Items/RelicInventory.cs) | 60 | `RelicInventory` | 5 ô kỷ vật cố định theo Ngũ Hành, không vứt được. Nhặt kỷ vật = nhận luôn trang bùa của nó. Trạng thái được suy ra từ cờ Relic_* v |
| [ToolsConfig.cs](../../Assets/BlackwoodManor/Scripts/Items/ToolsConfig.cs) | 51 | `ToolsConfig` | Thông số pin, phim, cooldown — chỉnh ở Inspector, không cần sửa code. |

#### `Lighting` (2 files, 185 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [CandleFlicker.cs](../../Assets/BlackwoodManor/Scripts/Lighting/CandleFlicker.cs) | 38 | `CandleFlicker` | Ánh nến leo lét: dao động cường độ + dịch nhẹ vị trí (Perlin noise), rẻ, không cần animation. |
| [PeriodicFlickerLight.cs](../../Assets/BlackwoodManor/Scripts/Lighting/PeriodicFlickerLight.cs) | 147 | `PeriodicFlickerLight` | Periodic flicker effect for horror ambient lights (candles, old lamps). Every seconds, performs a short burst of rapid intensity f |

#### `Mobile` (3 files, 229 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [MobileControls.cs](../../Assets/BlackwoodManor/Scripts/Mobile/MobileControls.cs) | 145 | `MobileControls, Action` | — |
| [MobileSafeArea.cs](../../Assets/BlackwoodManor/Scripts/Mobile/MobileSafeArea.cs) | 46 | `MobileSafeArea` | — |
| [TouchLookArea.cs](../../Assets/BlackwoodManor/Scripts/Mobile/TouchLookArea.cs) | 38 | `TouchLookArea` | — |

#### `Narrative` (2 files, 301 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [EndingDirector.cs](../../Assets/BlackwoodManor/Scripts/Narrative/EndingDirector.cs) | 211 | `EndingId, EndingDirector` | Các kết thúc của Blackwood Manor (gồm bản gốc và bản B). Chỉ thêm giá trị mới ở cuối. |
| [TapePlayer.cs](../../Assets/BlackwoodManor/Scripts/Narrative/TapePlayer.cs) | 90 | `TapePlayer` | Phát băng cassette của Julian (qua máy ghi âm của Evelyn hoặc điện thoại của Alex): tiếng rè + clip lồng tiếng (nếu có) + phụ đề t |

#### `Net` (10 files, 2,371 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [CoopLobbyUI.cs](../../Assets/BlackwoodManor/Scripts/Net/CoopLobbyUI.cs) | 270 | `CoopLobbyUI` | Giao diện Sảnh Co-op (mở từ nút "Chơi cùng bạn" trên menu chính) và bảng Toast thông báo lý do ngắt kết nối. Tuân thủ hoàn toàn ph |
| [CoopRules.cs](../../Assets/BlackwoodManor/Scripts/Net/CoopRules.cs) | 140 | `CoopRules` | Luật thuần cho phiên co-op 2 người (không phụ thuộc MonoBehaviour để kiểm thử được trong EditMode): giới hạn 2 người, phân vai Eve |
| [CoopSessionManager.cs](../../Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs) | 852 | `CoopSessionManager` | Điều phối phiên co-op 2 người trên BW_NetworkManager (NetworkManager + UnityTransport, cổng 7777, ConnectionApproval tối đa 2 ngườ |
| [NetPeake.cs](../../Assets/BlackwoodManor/Scripts/Net/NetPeake.cs) | 75 | `NetPeake` | Server điều khiển Bà Peake. Máy khách chỉ phát hình ảnh và tư thế theo trạng thái nhận được. |
| [NetPlayerProxy.Conversation.cs](../../Assets/BlackwoodManor/Scripts/Net/NetPlayerProxy.Conversation.cs) | 56 | `NetPlayerProxy` | — |
| [NetPlayerProxy.Gameplay.cs](../../Assets/BlackwoodManor/Scripts/Net/NetPlayerProxy.Gameplay.cs) | 216 | `NetPlayerProxy` | Trả true khi phiên mạng sở hữu thao tác E, kể cả khi proxy chưa spawn. |
| [NetPlayerProxy.Peake.cs](../../Assets/BlackwoodManor/Scripts/Net/NetPlayerProxy.Peake.cs) | 99 | `NetPlayerProxy` | — |
| [NetPlayerProxy.cs](../../Assets/BlackwoodManor/Scripts/Net/NetPlayerProxy.cs) | 287 | `NetPlayerProxy` | Đại diện mạng của một người chơi co-op (NetworkObject + NetworkTransform owner authority). Trên máy chủ sở hữu: bám theo Player cụ |
| [NetStorySync.cs](../../Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs) | 273 | `NetStorySync, NetPlayerProxy` | — |
| [ServerBootstrap.cs](../../Assets/BlackwoodManor/Scripts/Net/ServerBootstrap.cs) | 103 | `ServerBootstrap` | — |

#### `Notebook` (4 files, 487 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [BlackwoodDatabase.cs](../../Assets/BlackwoodManor/Scripts/Notebook/BlackwoodDatabase.cs) | 30 | `BlackwoodDatabase` | Danh mục toàn bộ dữ liệu Sổ tay để tra id → dữ liệu khi nạp file lưu. |
| [NotebookManager.cs](../../Assets/BlackwoodManor/Scripts/Notebook/NotebookManager.cs) | 122 | `NotebookManager` | Nội dung Sổ tay điều tra: danh sách mục đã thu thập + trạng thái "đã xem". |
| [NotebookSource.cs](../../Assets/BlackwoodManor/Scripts/Notebook/NotebookSource.cs) | 54 | `NotebookTab, NotebookSource` | Lớp cơ sở cho mọi dữ liệu có thể xuất hiện trong Sổ tay (tài liệu, băng, bùa, kỷ vật, manh mối ảnh). |
| [NotebookUI.cs](../../Assets/BlackwoodManor/Scripts/Notebook/NotebookUI.cs) | 281 | `NotebookUI` | Sổ tay điều tra (Tab / J). 5 tab: Tài liệu · Băng ghi âm · Ảnh · Bùa chú · Kỷ vật. Bản đầu là danh sách theo mốc Biên niên sử. Mặc |

#### `Notebook/Data` (5 files, 104 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [DocumentData.cs](../../Assets/BlackwoodManor/Scripts/Notebook/Data/DocumentData.cs) | 17 | `DocumentData` | Tài liệu đọc được (thư, báo, bảng đồng, sổ…). |
| [PhotoClueData.cs](../../Assets/BlackwoodManor/Scripts/Notebook/Data/PhotoClueData.cs) | 16 | `PhotoClueData` | Manh mối chỉ thấy được qua ảnh chụp flash (Phase 3 dùng). |
| [RelicData.cs](../../Assets/BlackwoodManor/Scripts/Notebook/Data/RelicData.cs) | 21 | `RelicData` | Kỷ vật của một Mắt Trận. Nhặt kỷ vật = nhận luôn trang bùa đi kèm. |
| [TalismanData.cs](../../Assets/BlackwoodManor/Scripts/Notebook/Data/TalismanData.cs) | 21 | `TalismanData` | Trang bùa của một hành. Bài chú được Vy tự chép vào sổ. |
| [TapeData.cs](../../Assets/BlackwoodManor/Scripts/Notebook/Data/TapeData.cs) | 29 | `TapeData, Line` | Băng cassette của Quân: phụ đề theo thời gian + clip lồng tiếng (có thể trống). |

#### `Player` (2 files, 300 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [PlayerController.cs](../../Assets/BlackwoodManor/Scripts/Player/PlayerController.cs) | 265 | `PlayerController` | — |
| [RespawnManager.cs](../../Assets/BlackwoodManor/Scripts/Player/RespawnManager.cs) | 35 | `RespawnManager` | — |

#### `Puzzles` (5 files, 552 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [CandleAltar.cs](../../Assets/BlackwoodManor/Scripts/Puzzles/CandleAltar.cs) | 184 | `CandleAltar` | Bàn thờ gia tộc: 5 bệ nến + bảng chọn trang Vademecum. Đặt đúng → nến bùng sáng; sai → nến phụt tắt, mất lý trí và gây tiếng động  |
| [CandleStand.cs](../../Assets/BlackwoodManor/Scripts/Puzzles/CandleStand.cs) | 43 | `CandleStand` | Một trong 5 bệ nến ở Phòng Thờ, đặt dưới tấm bia khắc tên một Mắt Trận. Người chơi chọn trang Vademecum để đặt lên; kiểm tra đúng/ |
| [PryableWindow.cs](../../Assets/BlackwoodManor/Scripts/Puzzles/PryableWindow.cs) | 36 | `PryableWindow` | Cửa sổ sảnh trệt bị đóng đinh. Có xà beng (từ balo của Julian) thì nạy được và bỏ chạy → Kết ẩn "Kẻ Hèn Nhát". Hỏi xác nhận trước  |
| [PuzzleLogic.cs](../../Assets/BlackwoodManor/Scripts/Puzzles/PuzzleLogic.cs) | 74 | `SafeLock, AltarResult, AltarPuzzle` | Khóa số của két sắt (logic thuần, không phụ thuộc Unity). |
| [SafeKeypad.cs](../../Assets/BlackwoodManor/Scripts/Puzzles/SafeKeypad.cs) | 215 | `SafeKeypad` | Két sắt khóa số 4 vòng ở Phòng Làm Việc. Mã = năm khởi dựng dinh thự (1921, trên ảnh gia tộc). Mở được thì cửa két xoay ra; nhấn E |

#### `Rendering` (3 files, 293 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [BWVolumetricFog.cs](../../Assets/BlackwoodManor/Scripts/Rendering/BWVolumetricFog.cs) | 46 | `BWVolumetricFog` | Tham số sương thể tích (đặt trong Volume Profile). Renderer feature đọc component này mỗi frame; density = 0 thì tắt hẳn. |
| [BWVolumetricFogFeature.cs](../../Assets/BlackwoodManor/Scripts/Rendering/BWVolumetricFogFeature.cs) | 155 | `BWVolumetricFogFeature, Quality` | Sương thể tích cho URP (Render Graph): raymarch nửa độ phân giải trên depth, tán xạ ánh trăng có bóng đổ và đèn phụ (đèn pin, nến) |
| [ShadowBudget.cs](../../Assets/BlackwoodManor/Scripts/Rendering/ShadowBudget.cs) | 92 | `ShadowBudget` | Giới hạn số đèn điểm/đèn chiếu cùng đổ bóng: mỗi đèn điểm tốn 6 shadow map, 17 đèn bật bóng cùng lúc làm URP phải bóp độ phân giải |

#### `Sanity` (2 files, 221 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [SanityModel.cs](../../Assets/BlackwoodManor/Scripts/Sanity/SanityModel.cs) | 61 | `SanityInput, SanityModel` | Đầu vào một nhịp tính lý trí. |
| [SanitySystem.cs](../../Assets/BlackwoodManor/Scripts/Sanity/SanitySystem.cs) | 160 | `SanitySystem` | Lý trí ẩn: tính mỗi nhịp từ ánh sáng quanh người chơi, việc nhìn thẳng Mrs. Peake, bị truy đuổi, trốn. Giá trị lưu ở GameManager.S |

#### `Sequences` (5 files, 1,291 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [CutsceneKit.cs](../../Assets/BlackwoodManor/Scripts/Sequences/CutsceneKit.cs) | 169 | `CutsceneKit` | Bộ công cụ cutscene dựng bằng code (không cần Timeline): màn mờ đen/trắng, camera điện ảnh tạm thời (tắt camera + điều khiển người |
| [EndingCutscenes.cs](../../Assets/BlackwoodManor/Scripts/Sequences/EndingCutscenes.cs) | 488 | `EndingCutscenes` | Cutscene của các kết thúc (đăng ký vào EndingDirector.CutsceneHook), chạy trước màn chữ kết: I — Giải thoát; II — Tân Chủ Nhân; Ẩn |
| [GateLoopSequence.cs](../../Assets/BlackwoodManor/Scripts/Sequences/GateLoopSequence.cs) | 432 | `GateLoopSequence` | Giai đoạn 0 — "Chiếc bẫy không lối thoát": ngồi trong xe trước cổng dinh thự giữa đêm mưa, giữ W để lái đi. Lần 1: bóng phụ nữ giữ |
| [JulianBody.cs](../../Assets/BlackwoodManor/Scripts/Sequences/JulianBody.cs) | 41 | `JulianBody` | Thi thể Julian Vance trong xà lim hầm. Xem → dòng chữ cậu khắc trên sàn, nhận chiếc còi kỷ niệm, mất lý trí. Cờ FoundQuan + HasWhi |
| [RitualSequence.cs](../../Assets/BlackwoodManor/Scripts/Sequences/RitualSequence.cs) | 161 | `EndingRules, RitualSequence` | Điều kiện mở khóa lựa chọn ở Sảnh Tế (logic thuần, có test). |

#### `Story` (24 files, 5,953 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [BuildConfig.cs](../../Assets/BlackwoodManor/Scripts/Story/BuildConfig.cs) | 176 | `DayPeriod, BuildConfig` | 5 khung giờ trong một ngày theo DAY_TIMELINE của story_data_v11.json. Thứ tự giá trị khớp với DayPeriod trong StoryLoopModel.cs để |
| [ChildConversation.cs](../../Assets/BlackwoodManor/Scripts/Story/ChildConversation.cs) | 162 | `ChildConversation` | — |
| [ChildConversationPrompt.cs](../../Assets/BlackwoodManor/Scripts/Story/ChildConversationPrompt.cs) | 79 | `ChildConversationPrompt` | — |
| [ChildConversationUI.cs](../../Assets/BlackwoodManor/Scripts/Story/ChildConversationUI.cs) | 144 | `ChildConversationUI` | — |
| [ChildRelease.cs](../../Assets/BlackwoodManor/Scripts/Story/ChildRelease.cs) | 323 | `ReleaseStage, ChildDefinition, ChildRelease` | 4 giai đoạn giải thoát một em trong Lộ trình B (từ Lạc lối đến Giải thoát). |
| [CounterUses.cs](../../Assets/BlackwoodManor/Scripts/Story/CounterUses.cs) | 49 | `CounterUses` | Quản lý số lượt dùng vật gọi hồn trong mỗi đêm (mặc định 3 lượt) và tự nạp lại lúc bình minh. |
| [GameClock.cs](../../Assets/BlackwoodManor/Scripts/Story/GameClock.cs) | 220 | `GameClock` | Thông số một khung giờ trong DAY_TIMELINE: giờ bắt đầu, số giờ trong game, và thời lượng thực (giây). |
| [M0CalendarInteractable.cs](../../Assets/BlackwoodManor/Scripts/Story/M0CalendarInteractable.cs) | 43 | `M0CalendarInteractable` | Cuốn lịch vẽ bằng bút sáp trong Nhà Hale (hiện từ sáng Ngày 2). |
| [M0ClueInteractable.cs](../../Assets/BlackwoodManor/Scripts/Story/M0ClueInteractable.cs) | 136 | `M0NoteKind, M0ClueInteractable` | Manh mối / vật dụng thuộc mạch thử dọc M0 của Ollie ở tầng trệt. |
| [M0OllieWisp.cs](../../Assets/BlackwoodManor/Scripts/Story/M0OllieWisp.cs) | 36 | `M0OllieWisp` | Đốm sáng của Ollie: kế thừa StoryChildWisp, giữ nguyên tham chiếu serialize và API cũ. |
| [M0SleepBedInteractable.cs](../../Assets/BlackwoodManor/Scripts/Story/M0SleepBedInteractable.cs) | 31 | `M0SleepBedInteractable` | Giường ngủ tại Nhà Hale: lưu game, chuyển Sáng -> Đêm hoặc Đêm -> Bình minh ngày kế. |
| [M0SliceController.cs](../../Assets/BlackwoodManor/Scripts/Story/M0SliceController.cs) | 1325 | `M0SliceController` | Điều phối vòng Ngày/Đêm + Bà Peake + các em đang bật + Giường Nhà Hale + Cuốn Lịch + Telemetry. Hỗ trợ StoryCampaignConfig (bản B  |
| [M0WaterTankInteractable.cs](../../Assets/BlackwoodManor/Scripts/Story/M0WaterTankInteractable.cs) | 83 | `M0WaterTankInteractable` | Bể nước Nhà Bếp: nước rút ban ngày để lấy Con thuyền gỗ nhỏ, dâng lên ban đêm. |
| [Outcome.cs](../../Assets/BlackwoodManor/Scripts/Story/Outcome.cs) | 57 | `GameOutcome, Outcome` | Trạng thái kết thúc của một lượt chơi. |
| [StoryCampaignConfig.cs](../../Assets/BlackwoodManor/Scripts/Story/StoryCampaignConfig.cs) | 214 | `ChildCalmDurationEntry, ChildUnlockDayEntry, StoryCampaignConfig` | Thời gian đứng yên (bình tĩnh) của từng em khi dùng vật gọi hồn. |
| [StoryChildAsset.cs](../../Assets/BlackwoodManor/Scripts/Story/StoryChildAsset.cs) | 45 | `StoryChildAsset` | Dữ liệu kịch bản cho từng đứa trẻ (Ollie, Annie, Rosie, Toby, Henry) nhập từ story_data_v11.json. |
| [StoryChildWisp.cs](../../Assets/BlackwoodManor/Scripts/Story/StoryChildWisp.cs) | 668 | `StoryChildWisp` | Đốm sáng tổng quát dùng chung cho các em nhỏ (Ollie, Toby, ...): hiện ban đêm, tắt khi Bà Peake lại gần (nếu bật), lắng yên khi dù |
| [StoryClueInteractable.cs](../../Assets/BlackwoodManor/Scripts/Story/StoryClueInteractable.cs) | 248 | `StoryPickupKind, StoryClueInteractable` | Tương tác tổng quát cho manh mối, di vật, vật gọi hồn và vật nguyện vọng của bất kỳ em nhỏ nào (Toby, ...). Tự đồng bộ trạng thái  |
| [StoryEvents.cs](../../Assets/BlackwoodManor/Scripts/Story/StoryEvents.cs) | 17 | `StoryEvents` | Sự kiện tĩnh của chiến dịch cốt truyện (bản B / v11). R7 phát đúng một lần khi thắng hoặc thua; R8 nối màn kết thúc vào đây. |
| [StoryLoopModel.cs](../../Assets/BlackwoodManor/Scripts/Story/StoryLoopModel.cs) | 593 | `ChildStage, ChildProgressEntry, SessionTelemetryEntry, StoryLoopState` | 5 mức tiến trình đốm sáng của mỗi em (1..5 khớp KID_STAGE_NAMES). |
| [StorySpecAsset.cs](../../Assets/BlackwoodManor/Scripts/Story/StorySpecAsset.cs) | 128 | `StorySpecAsset` | Toàn bộ thông số kịch bản Blackwood Manor v11 được nhập từ Docs/Blackwood/story_data_v11.json. |
| [StorySpecTypes.cs](../../Assets/BlackwoodManor/Scripts/Story/StorySpecTypes.cs) | 359 | `StoryStringPair, StoryTextPair, StoryClueDef, StoryRelicDef` | — |
| [StorySpecValidator.cs](../../Assets/BlackwoodManor/Scripts/Story/StorySpecValidator.cs) | 528 | `StorySpecValidator` | Bộ kiểm tra toàn bộ quy tắc logic kịch bản v11 (chuyển từ Tools/Story/kb7..kb11_checks.py sang C# thuần). |
| [StoryWishTargetInteractable.cs](../../Assets/BlackwoodManor/Scripts/Story/StoryWishTargetInteractable.cs) | 289 | `StoryWishTargetInteractable` | Điểm trả vật nguyện vọng tách khỏi đốm sáng (vd. Đồng hồ lớn tầng 2 nhận Bản đồ phấn của Toby). Khi hoàn thành nguyện vọng, phát h |

#### `UI` (11 files, 3,195 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [BlackwoodSettings.cs](../../Assets/BlackwoodManor/Scripts/UI/BlackwoodSettings.cs) | 182 | `BlackwoodSettings` | Cài đặt người chơi (PlayerPrefs) + áp dụng vào game. |
| [ConfirmDialogKeys.cs](../../Assets/BlackwoodManor/Scripts/UI/ConfirmDialogKeys.cs) | 17 | `ConfirmDialogKeys` | Phím tắt cho hộp xác nhận (): Esc = Không. |
| [CreditsRoll.cs](../../Assets/BlackwoodManor/Scripts/UI/CreditsRoll.cs) | 89 | `CreditsRoll` | Cuộn danh sách người làm dùng chung cho Menu chính (Thông tin › Credits) và màn kết thúc bản B. Nhấn phím bất kỳ hoặc chuột trái s |
| [DeathScreenManager.cs](../../Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs) | 873 | `DeathScreenManager` | Quản lý Jumpscare ảnh ma 3 giây, tiếng hét nữ thất thanh cực lớn, và Màn hình BẠN ĐÃ CHẾT với 2 nút HỒI SINH / THOÁT GAME theo bộ  |
| [HudExtras.cs](../../Assets/BlackwoodManor/Scripts/UI/HudExtras.cs) | 125 | `HudExtras` | HUD tối giản kiểu game kinh dị: chấm tâm (phóng to khi nhắm vật tương tác), pin/phim kín đáo, bộ đếm FPS. |
| [LoadingScreen.cs](../../Assets/BlackwoodManor/Scripts/UI/LoadingScreen.cs) | 124 | `LoadingScreen` | Màn hình tải kiểu game thương mại: nền đen, tên dinh thự, mẹo chơi ngẫu nhiên, thanh tiến trình; nạp scene bất đồng bộ, giữ màn tả |
| [MainMenuController.cs](../../Assets/BlackwoodManor/Scripts/UI/MainMenuController.cs) | 633 | `MainMenuController` | Luồng vào game kiểu game thương mại: màn cảnh báo nội dung → chỉnh độ sáng (lần đầu) → menu chính (cảnh nền điện ảnh biệt thự tron |
| [ObjectiveTracker.cs](../../Assets/BlackwoodManor/Scripts/UI/ObjectiveTracker.cs) | 232 | `ObjectiveTracker` | Mục tiêu hiện tại (góc trên trái): tự hiện vài giây khi sang bước/chương mới hoặc khi bấm [O], rồi mờ đi để giữ màn hình sạch. Khi |
| [PauseMenu.cs](../../Assets/BlackwoodManor/Scripts/UI/PauseMenu.cs) | 122 | `PauseMenu` | Menu tạm dừng (Esc): Tiếp tục · Cài đặt · Tải lại điểm lưu · Về menu chính · Thoát. |
| [SettingsMenuUI.cs](../../Assets/BlackwoodManor/Scripts/UI/SettingsMenuUI.cs) | 190 | `SettingsMenuUI` | Màn Cài đặt 4 tab (Hình ảnh · Âm thanh · Điều khiển · Hiển thị), dùng chung cho menu chính và tạm dừng. |
| [UIKit.cs](../../Assets/BlackwoodManor/Scripts/UI/UIKit.cs) | 608 | `UIKit, BWButtonFX` | Bộ phong cách UI thống nhất cho Blackwood Manor: bảng màu, cỡ chữ, khoảng cách, panel bo góc mờ có viền, giấy vẽ sáp màu, biểu tượ |

#### `Utils` (1 files, 65 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [MCPVisionCapture.cs](../../Assets/BlackwoodManor/Scripts/Utils/MCPVisionCapture.cs) | 65 | `MCPVisionCapture` | — |

### `Assets/BlackwoodManor/Tests` — EditMode Unit Tests (165 ca Blackwood.Tests) (19 files, 3,185 dòng)

#### `Editor` (19 files, 3,185 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [BlackwoodCoreTests.cs](../../Assets/BlackwoodManor/Tests/Editor/BlackwoodCoreTests.cs) | 178 | `StoryFlagsTests, SaveDataTests, TextTableTests, NotebookTests` | EditMode test cho logic thuần của Phase 1. |
| [CharacterTests.cs](../../Assets/BlackwoodManor/Tests/Editor/CharacterTests.cs) | 36 | `ChatDirectorTests` | Livestream chat của Alex (Phase D — Blackwood). |
| [CoopNetTests.cs](../../Assets/BlackwoodManor/Tests/Editor/CoopNetTests.cs) | 204 | `CoopNetTests` | EditMode tests cho vòng N1 (Co-op nền tảng): CoopRules, khóa chữ vi+en trong BW_TextTable, cấu hình prefab BW_NetPlayerProxy (owne |
| [EndingRulesTests.cs](../../Assets/BlackwoodManor/Tests/Editor/EndingRulesTests.cs) | 32 | `EndingRulesTests` | Điều kiện lựa chọn ở Sảnh Tế (Phase F — Blackwood). |
| [FootprintGridTests.cs](../../Assets/BlackwoodManor/Tests/Editor/FootprintGridTests.cs) | 81 | `FootprintGridTests` | Lưới chiếm chỗ dùng để xếp cây bụi/đá ngoài rừng không chồng lên nhau. |
| [HorrorDirectorTests.cs](../../Assets/BlackwoodManor/Tests/Editor/HorrorDirectorTests.cs) | 92 | `HorrorDirectorTests` | — |
| [HousekeeperBrainTests.cs](../../Assets/BlackwoodManor/Tests/Editor/HousekeeperBrainTests.cs) | 133 | `HousekeeperBrainTests` | Bảng chuyển trạng thái "Chấp Pháp Quản Gia" (PROMPT 5.8). |
| [HousekeeperCourtyardTests.cs](../../Assets/BlackwoodManor/Tests/Editor/HousekeeperCourtyardTests.cs) | 181 | `HousekeeperCourtyardTests` | Kiểm thử logic thuần cho tuần tra ngoài sân ban đêm và vùng cấm Nhà Hale của Bà Peake (MAP). |
| [LightExposureTests.cs](../../Assets/BlackwoodManor/Tests/Editor/LightExposureTests.cs) | 97 | `LightExposureTests` | Cơ chế rọi đèn pin chống lại Mrs. Peake: thanh chói, chậm dần, choáng, nhờn đèn. |
| [LocalizationTests.cs](../../Assets/BlackwoodManor/Tests/Editor/LocalizationTests.cs) | 92 | `LocalizationTests` | Đa ngôn ngữ Việt/Anh và chuyển đổi file lưu v1 → v2 (Phase A — Blackwood). |
| [PeakeRLTests.cs](../../Assets/BlackwoodManor/Tests/Editor/PeakeRLTests.cs) | 273 | `PeakeRLTests` | — |
| [PowerCellsTests.cs](../../Assets/BlackwoodManor/Tests/Editor/PowerCellsTests.cs) | 77 | `PowerCellsTests` | — |
| [PuzzleTests.cs](../../Assets/BlackwoodManor/Tests/Editor/PuzzleTests.cs) | 60 | `SafeCodeTests, AltarPuzzleTests` | Két sắt 1921 và 5 bệ nến (Phase C — Blackwood). |
| [SanityModelTests.cs](../../Assets/BlackwoodManor/Tests/Editor/SanityModelTests.cs) | 50 | `SanityModelTests` | Lý trí ẩn (Phase E — Blackwood). |
| [StoryCampaignBTests.cs](../../Assets/BlackwoodManor/Tests/Editor/StoryCampaignBTests.cs) | 808 | `StoryCampaignBTests` | EditMode tests cho cấu hình bản B (2 ngày, 2 em: ollie + toby), StoryCampaignConfig, StoryLoopState nâng cấp, và bảng chữ không ha |
| [StoryLogicTests.cs](../../Assets/BlackwoodManor/Tests/Editor/StoryLogicTests.cs) | 401 | `StoryLogicTests` | Bộ 12 EditMode test chép từ L1 (Tools/StoryLogic.Tests/StoryLogicTests.cs) để kiểm chứng trực tiếp BuildConfig, GameClock, Counter |
| [StoryLoopModelTests.cs](../../Assets/BlackwoodManor/Tests/Editor/StoryLoopModelTests.cs) | 149 | `StoryLoopModelTests` | EditMode tests cho máy trạng thái vòng Ngày/Đêm 5 ngày & tiến trình Ollie (mốc M0). |
| [StorySpecV11Tests.cs](../../Assets/BlackwoodManor/Tests/Editor/StorySpecV11Tests.cs) | 179 | `StorySpecV11Tests` | Bộ kiểm tra EditMode cho kịch bản v11 (mốc M0b): kiểm định importer JSON -> ScriptableObject và toàn bộ quy tắc logic từ Tools/Sto |
| [YoloPostprocessTests.cs](../../Assets/BlackwoodManor/Tests/Editor/YoloPostprocessTests.cs) | 62 | `YoloPostprocessTests` | — |

### `Docker` — Docker Dedicated Server & Ollama Compose (3 files, 89 dòng)

#### `(root)` (3 files, 89 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [Dockerfile.server](../../Docker/Dockerfile.server) | 25 | — | — |
| [Dockerfile.server.dockerignore](../../Docker/Dockerfile.server.dockerignore) | 7 | — | — |
| [docker-compose.yml](../../Docker/docker-compose.yml) | 57 | — | — |

### `Tools/ML` — Huấn luyện & xuất mô hình AI (PPO RL & YOLOv8n) (11 files, 1,638 dòng)

#### `kaggle` (4 files, 599 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [rl_colab.py](../../Tools/ML/kaggle/rl_colab.py) | 164 | — | — |
| [rl_kaggle.py](../../Tools/ML/kaggle/rl_kaggle.py) | 151 | — | — |
| [yolo_colab.py](../../Tools/ML/kaggle/yolo_colab.py) | 147 | — | — |
| [yolo_kaggle.py](../../Tools/ML/kaggle/yolo_kaggle.py) | 137 | — | — |

#### `rl` (3 files, 561 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [peake_ppo.yaml](../../Tools/ML/rl/peake_ppo.yaml) | 115 | — | — |
| [rl2_artifacts.py](../../Tools/ML/rl/rl2_artifacts.py) | 84 | — | — |
| [run_train.py](../../Tools/ML/rl/run_train.py) | 362 | — | — |

#### `yolo` (4 files, 478 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [bw_dataset.yaml](../../Tools/ML/yolo/bw_dataset.yaml) | 11 | — | — |
| [draw_labels.py](../../Tools/ML/yolo/draw_labels.py) | 69 | — | — |
| [prepare_dataset.py](../../Tools/ML/yolo/prepare_dataset.py) | 200 | — | — |
| [run_train.py](../../Tools/ML/yolo/run_train.py) | 198 | — | — |

### `Assets/BlackwoodManor/Editor` — Unity Editor Tools, Builders & Playtest Automation (56 files, 26,212 dòng)

#### `(root)` (43 files, 21,389 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [BlackwoodAlexBody.cs](../../Assets/BlackwoodManor/Editor/BlackwoodAlexBody.cs) | 206 | `BlackwoodAlexBody` | Thân 3D riêng của Alex (áo nỉ có mũ, ba lô, quần jean, giày) — model AI (TRELLIS) đã gắn xương civilian_girl trong Blender (Tools/ |
| [BlackwoodAudioEL.cs](../../Assets/BlackwoodManor/Editor/BlackwoodAudioEL.cs) | 252 | `BlackwoodAudioSynth` | Âm thanh tạo bằng ElevenLabs (hiệu ứng, nhạc, giọng nói). File gốc (.mp3) để ở Audio/EL/Raw — không được game tham chiếu nên không |
| [BlackwoodAudioSynth.cs](../../Assets/BlackwoodManor/Editor/BlackwoodAudioSynth.cs) | 278 | `BlackwoodAudioSynth` | Tổng hợp âm thanh gốc (không bản quyền) cho bà Quản Gia: chùm chìa khóa kéo lê, hát ru ngân "ầu ơ" (giai điệu ngũ cung tự viết), n |
| [BlackwoodAudioSynthAtmos.cs](../../Assets/BlackwoodManor/Editor/BlackwoodAudioSynthAtmos.cs) | 246 | `BlackwoodAudioSynth` | Lớp không khí âm thanh STEREO (đeo tai nghe mới thấy rõ): mưa trên mái, gió rít qua khe cửa, sấm, cụm đàn dây nghịch tai tăng căng |
| [BlackwoodAudioSynthCombat.cs](../../Assets/BlackwoodManor/Editor/BlackwoodAudioSynthCombat.cs) | 127 | `BlackwoodAudioSynth` | Âm thanh cho cơ chế rọi đèn pin chống lại Mrs. Peake: tiếng rít xèo xèo khi bị rọi (loop), tiếng thét đau khi chói mắt đến choáng, |
| [BlackwoodAudioSynthHorror.cs](../../Assets/BlackwoodManor/Editor/BlackwoodAudioSynthHorror.cs) | 287 | `BlackwoodAudioSynth` | Bộ âm thanh kinh dị tự tổng hợp (không bản quyền): nền nhà, hơi thở khò khè, tiếng thét, stinger phát hiện, gõ cửa, cót két, thì t |
| [BlackwoodAudioSynthPuzzle.cs](../../Assets/BlackwoodManor/Editor/BlackwoodAudioSynthPuzzle.cs) | 312 | `BlackwoodAudioSynth` | Âm thanh tổng hợp cho lớp giải đố Blackwood: băng cassette, két sắt, bệ nến, xích hầm, rung nhà, nạy cửa sổ. |
| [BlackwoodAudit.cs](../../Assets/BlackwoodManor/Editor/BlackwoodAudit.cs) | 115 | `BlackwoodAudit` | Quét lỗi vặt không cần chơi: (1) khóa chữ dùng trong code nhưng thiếu trong TextTable hoặc thiếu bản tiếng Anh; (2) vật thể trong  |
| [BlackwoodBansheeTextures.cs](../../Assets/BlackwoodManor/Editor/BlackwoodBansheeTextures.cs) | 266 | `BlackwoodBansheeTextures` | Biến texture gốc của civilian_girl thành "xác chết hiện hồn" kiểu Banshee mà không sửa file của asset pack: đọc texture qua GPU (B |
| [BlackwoodBloodTextures.cs](../../Assets/BlackwoodManor/Editor/BlackwoodBloodTextures.cs) | 403 | `BlackwoodBloodTextures, Pair, Kind` | Texture máu thủ tục kiểu ảnh chụp cho URP Decal. Mỗi hình dựng một trường "độ dày" h(u,v): lõi đặc gần đen, màng mỏng đỏ trong ở m |
| [BlackwoodBuildTool.cs](../../Assets/BlackwoodManor/Editor/BlackwoodBuildTool.cs) | 43 | `BlackwoodBuildTool` | Build bản Windows 64-bit của Blackwood Manor: chỉ gồm BW_Main (menu nằm trong scene), xuất ra Builds/BlackwoodManor/ (thư mục đã b |
| [BlackwoodBuildTools.cs](../../Assets/BlackwoodManor/Editor/BlackwoodBuildTools.cs) | 224 | `BlackwoodBuildTools` | Công cụ build game và RL Arena từ menu hoặc dòng lệnh (-executeMethod). |
| [BlackwoodContent.cs](../../Assets/BlackwoodManor/Editor/BlackwoodContent.cs) | 446 | `BlackwoodContent, DocDef, TapeDef, RelicDef` | Toàn bộ nội dung chữ song ngữ (Việt / Anh) của "Blackwood Manor: The Soul-Lock Curse" theo kịch bản Kich_Ban_Game.docx. BlackwoodD |
| [BlackwoodContentCharacters.cs](../../Assets/BlackwoodManor/Editor/BlackwoodContentCharacters.cs) | 138 | `BlackwoodContent, MindNode, MindLink` | Nội dung song ngữ cho công cụ riêng của 2 nhân vật: livestream chat (Alex), EVP + sơ đồ trinh thám (Evelyn). Nhóm chat được đánh s |
| [BlackwoodContentSequences.cs](../../Assets/BlackwoodManor/Editor/BlackwoodContentSequences.cs) | 54 | `BlackwoodContent` | Chữ song ngữ cho cutscene: vòng lặp cổng, xà lim Julian, Sảnh Tế, 3 kết thúc. |
| [BlackwoodContentUI.cs](../../Assets/BlackwoodManor/Editor/BlackwoodContentUI.cs) | 108 | `BlackwoodContent` | Chữ song ngữ cho giao diện chuẩn Steam: ô lưu, chương, màn tải, thành tựu, cài đặt hỗ trợ, credits. |
| [BlackwoodDataBuilder.cs](../../Assets/BlackwoodManor/Editor/BlackwoodDataBuilder.cs) | 383 | `BlackwoodDataBuilder, Result` | Tạo/cập nhật toàn bộ dữ liệu ScriptableObject (văn bản song ngữ lấy từ BlackwoodContent — kịch bản Blackwood Manor), config, font  |
| [BlackwoodGraphicsBuilder.cs](../../Assets/BlackwoodManor/Editor/BlackwoodGraphicsBuilder.cs) | 206 | `BlackwoodGraphicsBuilder` | Nâng cấp đồ họa URP kiểu "UE5" cho Blackwood Manor mà KHÔNG sửa asset gốc trong Assets/Settings: - Renderer riêng BW_Renderer (For |
| [BlackwoodGreyboxBuilder.cs](../../Assets/BlackwoodManor/Editor/BlackwoodGreyboxBuilder.cs) | 875 | `BlackwoodGreyboxBuilder, Doors, Axis, Opening` | Dựng scene greybox BW_Main (Phase 1): sân + cổng + đường, biệt thự 2 tầng (10 phòng), hầm 2 khu, hệ thống game, Player sao chép từ |
| [BlackwoodHorrorBuilder.cs](../../Assets/BlackwoodManor/Editor/BlackwoodHorrorBuilder.cs) | 566 | `BlackwoodHorrorBuilder` | Lớp "kinh dị": texture máu sinh bằng thuật toán, rải máu/xương/xác theo cốt truyện từng phòng, máu nhỏ giọt, bà Quản Gia đẫm máu,  |
| [BlackwoodHousekeeperBuilder.cs](../../Assets/BlackwoodManor/Editor/BlackwoodHousekeeperBuilder.cs) | 365 | `BlackwoodHousekeeperBuilder` | Dựng "Chấp Pháp Quản Gia": model civilian_girl (rig Humanoid) mặc áo bà ba đen, da tái, tóc đen, đi/chạy bằng clip Mixamo có sẵn,  |
| [BlackwoodHousekeeperLook.cs](../../Assets/BlackwoodManor/Editor/BlackwoodHousekeeperLook.cs) | 457 | `BlackwoodHousekeeperLook` | Ngoại hình "bà quản gia thời Victoria đã chết" cho Mrs. Peake: • váy tang đen dài + khăn choàng + tóc đen dài rũ che mặt — lưới dự |
| [BlackwoodM0Builder.cs](../../Assets/BlackwoodManor/Editor/BlackwoodM0Builder.cs) | 1143 | `BlackwoodM0Builder` | Dựng cụm vật thể Mốc M0 (Bể nước Nhà Bếp, Ollie đốm sáng, manh mối tầng trệt, Giường & Lịch Nhà Hale, lộ trình Bà Peake tầng trệt) |
| [BlackwoodM0Playtest.cs](../../Assets/BlackwoodManor/Editor/BlackwoodM0Playtest.cs) | 3063 | `BlackwoodM0Playtest` | Chơi thử tự động chuỗi Ollie trọn vẹn trên slot 2 theo cấu hình B (1 ngày + 1 đêm tới giải thoát + nạp save kiểm chứng không hiện  |
| [BlackwoodMaterialUtil.cs](../../Assets/BlackwoodManor/Editor/BlackwoodMaterialUtil.cs) | 39 | `BlackwoodMaterialUtil` | Vật liệu URP tạo bằng script phải ở đúng trạng thái mà ShaderGUI của URP sẽ tính ra, nếu không Unity tự "kiểm tra lại" (khi nhập l |
| [BlackwoodNetBuilder.cs](../../Assets/BlackwoodManor/Editor/BlackwoodNetBuilder.cs) | 462 | `BlackwoodNetBuilder` | Công cụ dựng hạ tầng mạng Co-op N1 trên scene đang mở (BW_Main): 1) Ghi bổ sung các khóa chữ co-op (vi+en) vào BW_TextTable.asset. |
| [BlackwoodOldBasement.cs](../../Assets/BlackwoodManor/Editor/BlackwoodOldBasement.cs) | 324 | `BlackwoodOldBasement` | Lối xuống tầng hầm cũ của map gốc (Map/MapDuoiLongDat, dưới sân phía nam), dựng lại mỗi lần chạy converter. Trước đây phần này chỉ |
| [BlackwoodPeakePolicySetup.cs](../../Assets/BlackwoodManor/Editor/BlackwoodPeakePolicySetup.cs) | 51 | `BlackwoodPeakePolicySetup` | — |
| [BlackwoodPlayerGarments.cs](../../Assets/BlackwoodManor/Editor/BlackwoodPlayerGarments.cs) | 208 | `BlackwoodPlayerGarments` | Trang phục 3D cho cánh tay người chơi, dựng THẲNG từ lưới tay gốc của civilian_girl (không sửa asset pack, không qua Blender): ché |
| [BlackwoodPlayerLook.cs](../../Assets/BlackwoodManor/Editor/BlackwoodPlayerLook.cs) | 333 | `BlackwoodPlayerLook` | Ngoại hình cơ thể người chơi (model civilian_girl, không sửa file của asset pack): • normal chi tiết lặp dày cho da (lỗ chân lông, |
| [BlackwoodPlaytest.cs](../../Assets/BlackwoodManor/Editor/BlackwoodPlaytest.cs) | 628 | `BlackwoodPlaytest` | Chơi thử tự động từ menu tới màn kết thúc, đi qua đúng các tương tác thật (IInteractable.Interact, nút UI, két sắt, bàn thờ nến…)  |
| [BlackwoodPropTextures.cs](../../Assets/BlackwoodManor/Editor/BlackwoodPropTextures.cs) | 769 | `BlackwoodPropTextures` | Chất liệu PBR cho đạo cụ dựng bằng Blender (trước đây chỉ là màu phẳng): • mỗi "loại bề mặt" (sắt, đồng, gỗ, vải, xương…) có một b |
| [BlackwoodRLArenaBuilder.cs](../../Assets/BlackwoodManor/Editor/BlackwoodRLArenaBuilder.cs) | 774 | `BlackwoodRLArenaBuilder` | Dựng cảnh huấn luyện headless BW_RLArena.unity từ BW_Main.unity mà KHÔNG sửa BW_Main. Chỉ sao chép collider tĩnh, NavMesh (bake lạ |
| [BlackwoodRLEval.cs](../../Assets/BlackwoodManor/Editor/BlackwoodRLEval.cs) | 139 | `BlackwoodRLEval` | — |
| [BlackwoodSceneFixes.cs](../../Assets/BlackwoodManor/Editor/BlackwoodSceneFixes.cs) | 127 | `BlackwoodSceneFixes` | Các sửa lỗi vặt trên vật thể của map gốc MapKinhDi, dựng lại mỗi lần chạy converter (trước đây chỉ sửa tay trong BW_Main, Antigrav |
| [BlackwoodStoryImporter.cs](../../Assets/BlackwoodManor/Editor/BlackwoodStoryImporter.cs) | 641 | `BlackwoodStoryImporter` | Công cụ Editor đọc Docs/Blackwood/story_data_v11.json tạo ScriptableObject (mốc M0b). Chạy lại an toàn (idempotent, giữ nguyên GUI |
| [BlackwoodV11ModelSetup.cs](../../Assets/BlackwoodManor/Editor/BlackwoodV11ModelSetup.cs) | 586 | `BlackwoodV11ModelSetup` | Tạo vật liệu URP Lit & Prefab chuẩn kích thước (tâm đáy y = 0) trong Assets/BlackwoodManor/ cho toàn bộ 15 model bên thứ ba đã nhậ |
| [BlackwoodV11Placement.cs](../../Assets/BlackwoodManor/Editor/BlackwoodV11Placement.cs) | 2676 | `BlackwoodV11Placement` | Công cụ đặt toàn bộ đạo cụ v11 (R1/R1b: 14 đối tượng + bàn kê phụ trợ; R2: Đường Hầm Thợ Xây của Toby) vào scene BW_Main theo kịch |
| [BlackwoodVegetationTidy.cs](../../Assets/BlackwoodManor/Editor/BlackwoodVegetationTidy.cs) | 396 | `BlackwoodVegetationTidy` | Dọn cây bụi + đá ngoài rừng của map gốc (nhóm Dense_Outer_Horror_Forest rải ngẫu nhiên, chồng chéo): - Toàn bộ hàng rào cắt tỉa (D |
| [BlackwoodVillaConverter.cs](../../Assets/BlackwoodManor/Editor/BlackwoodVillaConverter.cs) | 1887 | `BlackwoodVillaConverter` | Hướng B: chuyển MapKinhDi_Ver1 thành BW_Main (bản sao, không sửa file gốc). Biệt thự Villa1: sàn tầng trệt y=11, tầng 2 y=18, khun |
| [BlackwoodVisionBuilder.cs](../../Assets/BlackwoodManor/Editor/BlackwoodVisionBuilder.cs) | 55 | `BlackwoodVisionBuilder` | — |
| [BlackwoodYoloDataTool.cs](../../Assets/BlackwoodManor/Editor/BlackwoodYoloDataTool.cs) | 589 | `BlackwoodYoloDataTool` | Thu ảnh Play Mode trên slot 2, theo phòng và điều kiện ngày/đêm. |
| [FootprintGrid.cs](../../Assets/BlackwoodManor/Editor/FootprintGrid.cs) | 142 | `FootprintGrid` | Lưới chiếm chỗ nhìn từ trên xuống (mặt phẳng XZ) để xếp cây bụi/đá không chồng lên nhau. Thuần C#, không phụ thuộc scene → test đư |

#### `Setup` (8 files, 2,812 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [AudioDiagnosticPhase0.cs](../../Assets/BlackwoodManor/Editor/Setup/AudioDiagnosticPhase0.cs) | 226 | `AudioDiagnosticPhase0` | — |
| [AudioProceduralGenerator.cs](../../Assets/BlackwoodManor/Editor/Setup/AudioProceduralGenerator.cs) | 903 | `ClipMetric, AudioProceduralGenerator` | Editor tool tự động tổng hợp âm thanh thủ tục (Procedural DSP) xuất ra file WAV chuẩn 16-bit PCM Mono 44.1kHz. Đảm bảo seed cố địn |
| [AudioTaskExecutor.cs](../../Assets/BlackwoodManor/Editor/Setup/AudioTaskExecutor.cs) | 59 | `AudioTaskExecutor` | — |
| [FixPinkMaterials.cs](../../Assets/BlackwoodManor/Editor/Setup/FixPinkMaterials.cs) | 35 | `FixPinkMaterials` | — |
| [FootstepZoneManagerEditor.cs](../../Assets/BlackwoodManor/Editor/Setup/FootstepZoneManagerEditor.cs) | 535 | `FootstepZoneManagerEditor` | Công cụ quản lý vùng bước chân FootstepZone và dọn dẹp các gán sai FootstepSurface. Cung cấp các chức năng Undo, tạo vùng theo Sel |
| [GhostSetupUtility.cs](../../Assets/BlackwoodManor/Editor/Setup/GhostSetupUtility.cs) | 287 | `GhostSetupUtility` | Menu công cụ tự động hóa thiết lập Model con ma, Sửa màu hồng URP, Prefab, Jumpscare 3s và UI Màn hình chết trong Unity Editor. |
| [PlayerAudioSetupEditor.cs](../../Assets/BlackwoodManor/Editor/Setup/PlayerAudioSetupEditor.cs) | 699 | `PlayerAudioSetupEditor` | Menu công cụ tự động hóa 1-click thiết lập toàn bộ hệ thống âm thanh cho Player trong Scene. Hỗ trợ Undo, chạy được nhiều lần mà k |
| [SnapToGroundTool.cs](../../Assets/BlackwoodManor/Editor/Setup/SnapToGroundTool.cs) | 68 | `SnapToGroundTool` | — |

#### `Setup/Inventory` (5 files, 2,011 dòng)

| Tệp | Dòng | Kiểu chính | Mô tả / Vai trò |
|---|---:|---|---|
| [GenerateItemSoundsEditor.cs](../../Assets/BlackwoodManor/Editor/Setup/Inventory/GenerateItemSoundsEditor.cs) | 241 | `GenerateItemSoundsEditor` | Tạo các file âm thanh WAV chất lượng 16-bit 44100Hz cho hệ thống vật phẩm (Flashlight, Radar, Hotbar) |
| [HandRigSetupEditor.cs](../../Assets/BlackwoodManor/Editor/Setup/Inventory/HandRigSetupEditor.cs) | 527 | `HandRigSetupEditor` | Công cụ dựng giàn khung cánh tay và bàn tay nhân vật Player (HandRig.prefab từ civilian_girl), tư thế HandPose, điểm nắm Grip trên |
| [HeldItemsValidatorEditor.cs](../../Assets/BlackwoodManor/Editor/Setup/Inventory/HeldItemsValidatorEditor.cs) | 137 | `HeldItemsValidatorEditor` | Công cụ kiểm tra hợp lệ toàn bộ vật phẩm cầm tay trong dự án. HƯỚNG DẪN CHO TÁC GIẢ THÊM VẬT PHẨM MỚI: =========================== |
| [InventoryAutoSetupEditor.cs](../../Assets/BlackwoodManor/Editor/Setup/Inventory/InventoryAutoSetupEditor.cs) | 1007 | `InventoryAutoSetupEditor` | Menu tự động thiết lập toàn bộ hệ thống Hotbar, Đèn pin, Radar (Texture, Prefab, ItemData, Scene wiring) |
| [PlayerArmIKSetupEditor.cs](../../Assets/BlackwoodManor/Editor/Setup/Inventory/PlayerArmIKSetupEditor.cs) | 99 | `PlayerArmIKSetupEditor` | — |

## 5. Checklist tự Review trước khi bảo vệ / nộp bài
- **Vùng cấm sửa (`CLAUDE.md`):** Không đụng `Assets/ThirdParty/**`, `Scenes/Source/**`, `GhostAI.cs`, `FlashlightItem.cs`, `PlayerArmIK.cs`; toàn bộ tính năng mới nằm gọn trong `Assets/BlackwoodManor/`.
- **Chất lượng kiểm thử tự động:** `Blackwood.Tests` EditMode đạt **165/165 Passed** (0 Failed, 0 Console errors) trải khắp 19 tệp test (`CoopNetTests`, `StoryCampaignBTests`, `PeakeRLTests`, `YoloPostprocessTests`, `HorrorDirectorTests`, `Save/Localization/Puzzle/Sanity`...).
- **Bằng chứng & tài liệu liên quan:**
  - Báo cáo kỹ thuật AI: [Docs/Blackwood/AI_REPORT.md](./AI_REPORT.md)
  - Nhật ký toàn bộ quá trình phát triển: [Docs/Blackwood/CHANGELOG.md](./CHANGELOG.md)
  - Báo cáo kiểm thử cuối vòng F: [Docs/Blackwood/Orchestration/F_gemini_report.md](./Orchestration/F_gemini_report.md)
  - Hướng dẫn chơi & gói nộp: [Docs/Blackwood/HUONG_DAN_CHOI.md](./HUONG_DAN_CHOI.md), [Builds/Submit/HOW_TO_RUN.md](../../Builds/Submit/HOW_TO_RUN.md)

