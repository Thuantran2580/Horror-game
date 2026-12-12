# S5 — Phạm vi tích hợp Q1 trước F

## Căn cứ và mốc đối chiếu

`Temp/Blackwood/q1-status-before.txt` ghi trạng thái theo đường dẫn, không lưu nội dung. `Temp/Blackwood/orch_baseline/Q1R_snap.json` là mốc sau Q1, trước Q1R. `Temp/Blackwood/orch_baseline/Q1S_snap.json` là mốc sau Q1R, trước Q1S. Hai snapshot lưu SHA-1 nội dung thô của tệp đang đổi so với HEAD. Đối chiếu hai mốc với báo cáo, bản chấm và diff HEAD hiện tại. Snapshot Q1 gốc bị thiếu. Không thể khôi phục diff chính xác ở các tệp đã sửa từ trước chỉ bằng status và hash.

## Đường dẫn còn tồn tại

Trong danh sách dưới, `A/` là `Assets/BlackwoodManor/` và `O/` là `Docs/Blackwood/Orchestration/`.

**Q1 — 26 ứng viên sạch theo status trước Q1**, có ở mốc Q1R và thuộc phạm vi gate Q1. Báo cáo và diff hỗ trợ các nhóm sau. Danh sách đường dẫn tự nó không xác nhận từng hunk đã được chấm.

| Căn cứ nội dung | Đường dẫn |
|---|---|
| Q1-02, 13, 14 và lượt sửa save | `A/Scripts/Core/GameManager.cs`, `A/Scripts/Core/SaveSystem.cs`, `A/Scripts/Story/M0SliceController.cs`, `A/Scripts/Story/StoryLoopModel.cs`, `A/Scripts/UI/MainMenuController.cs`, `A/Tests/Editor/StoryCampaignBTests.cs` |
| Q1-01, 03, 05, 15, 17, 18, 23, 27 và lượt sửa co-op | `A/Scripts/Interaction/StoryTrigger.cs`, `A/Scripts/Net/CoopRules.cs`, `A/Scripts/Net/CoopSessionManager.cs`, `A/Scripts/Net/NetPlayerProxy.Gameplay.cs`, `A/Scripts/Net/NetPlayerProxy.Peake.cs`, `A/Scripts/Net/NetStorySync.cs`, `A/Scripts/UI/DeathScreenManager.cs`, `A/Scripts/UI/LoadingScreen.cs`, `A/Tests/Editor/CoopNetTests.cs` |
| Q1-16, 24, 26 và lượt sửa Analytics | `A/Editor/BlackwoodBuildTools.cs`, `A/Scripts/AI/HousekeeperAI.cs`, `A/Scripts/Interaction/DoorInteractable.cs`, `A/Scripts/Inventory/ViewModelRoot.cs` |
| Q1-36 và diff chỗ gọi fallback khi server khởi động | `A/Scripts/Net/ServerBootstrap.cs`, `A/Scripts/Story/ChildConversation.cs`, `Docker/docker-compose.yml`, `Docker/README.md` |
| Nhật ký và báo cáo Q1 | `Docs/Blackwood/CHANGELOG.md`, `Docs/Blackwood/HUONG_DAN_CHOI.md`, `O/Q1_gemini_report.md` |

Bốn đường dẫn cũng xuất hiện thêm tại mốc Q1R nhưng nằm ngoài 26 ứng viên trên: `O/LESSONS.md`, `O/Q1R_gate.json`, `O/Q1R_plan.md`, `O/Q1_review.md`. Đây là hồ sơ bài học, chuẩn bị và chấm vòng.

**Q1 — tệp đã sửa từ trước có hunk xác nhận được.** `A/Scripts/Core/SaveData.cs` có trạng thái ` M` trước Q1. Báo cáo Q1-02/14 và `Q1_DOI_CHIEU.md` xác nhận các hunk đồng hồ và kiểm save bên dưới. Trong phạm vi rộng của Q1 có 264 tệp đã bẩn từ trước, còn tồn tại tại mốc Q1R và lúc đối chiếu. Giữ chúng tại chỗ. Các tệp như `A/Scripts/Sequences/GateLoopSequence.cs`, `A/Scripts/Horror/JumpscareFX.cs` và `A/Scripts/Core/ModalUI.cs` đã được bản chấm nêu là thay đổi có sẵn. Báo cáo Q1 cũng ghi không sửa scene/builder cảnh. Phần quy nguồn từng hunk ngoài những chỗ có bằng chứng: **CHƯA CÓ — chờ vòng Q1**.

**Q1R — delta hai snapshot.** Cả năm tệp mã dưới đây đều sạch theo status trước Q1. Bốn tệp đầu đã đổi ở Q1 và đổi tiếp tại Q1R. Tệp cuối xuất hiện trong tập đường dẫn đang đổi lần đầu ở mốc đầu Q1S.

- `A/Scripts/Net/CoopSessionManager.cs` và `A/Scripts/UI/LoadingScreen.cs` — rời Playing, dọn tải save đang chờ, xử lý lỗi tải kép và nút Thử lại, dọn lớp tải trước callback.
- `A/Scripts/Net/NetStorySync.cs` và `A/Scripts/UI/DeathScreenManager.cs` — giữ thông báo bị bắt khi UI vắng, khóa điều khiển, báo sẵn sàng, dọn thông báo khi rời ván hoặc kết thúc.
- `A/Scripts/Net/NetPlayerProxy.cs` — thử hiện thông báo từ Update và dọn khi despawn.

Delta còn có `Docs/Blackwood/CHANGELOG.md`, `Docs/Blackwood/HUONG_DAN_CHOI.md`, `O/Q1R_gemini_report.md` và `O/Q1R_review.md`. `O/AUTO_LOG.md` đã bẩn trước Q1, còn `O/Q1S_gate.json` và `O/Q1S_plan.md` là hồ sơ chuẩn bị Q1S. Không có bằng chứng coi ba tệp đó là bản vá Q1R. Danh sách bỏ tệp đã dọn và bốn đầu ra PerformanceTestRun đã vắng mặt.

Khi đọc diff hiện tại, SHA-1 của `SaveData.cs` và 20/26 ứng viên Q1 khớp cả hai mốc. `LoadingScreen.cs` khớp mốc đầu Q1S. Ba tệp mã còn lại đã đổi ở cả Q1 và Q1R, `NetPlayerProxy.cs` và hai nhật ký chung hiện khác mốc đầu Q1S. Dùng báo cáo/bản chấm để mô tả các hunk Q1R ở đó. Nội dung chính xác tại ranh giới Q1R ở chỗ hash đã lệch: **CHƯA CÓ — chờ vòng Q1S**. Báo cáo/chấm Q1S chỉ dùng để nhận diện rủi ro đang mở, bao gồm vòng đời lớp UI chết và hai khóa bảng chữ.

## Phụ thuộc cần mang cùng nhau

| Nhóm | Hunk có sẵn và hunk có bằng chứng |
|---|---|
| Khai báo và đường save | `SaveData.m0StateJson = ""` cùng dòng mô tả đã có trước Q1 theo log 04/12 21:33 được dẫn trong `Q1_DOI_CHIEU.md`. HEAD `1f92e1d` thiếu khai báo nhưng đã có nơi dùng ở `CheckpointManager`, `GameManager`, `MainMenuController`, `M0SliceController` và `BlackwoodM0Playtest`. Đây là phụ thuộc biên dịch và lưu trạng thái M0, cần ghi riêng quyền sở hữu. Q1 thêm `hasStoryClock`, `storyClockSeconds`, kiểm JSON lồng trong `SaveData.FromJson` và truyền `campaignConfig` ở lượt sửa 23:21. |
| Kiểm save và đồng hồ | Mang cùng `SaveSystem.ReadSlot` (tìm controller kể cả inactive, lấy `CampaignConfig`), `StoryLoopState.FromJson` (khóa linh hồn bắt buộc và miền `ChildStage`), kiểm trước chuyển cảnh trong `MainMenuController.Continue` và kiểm lại trong `M0SliceController.Restore`. Hunk ghi mốc trong `Capture` và `RebaseCalmTimers` dùng chung cho save và snapshot mạng. Giữ đường tương thích save cũ thiếu mốc, kể cả lượt trấn an cuối đã tiêu. Phải kiểm tương ứng `StoryCampaignBTests.cs` cho JSON lỗi, thiếu linh hồn, stage sai, save cũ hợp lệ và hết hạn trấn an. |
| Ghi save | Q1 đổi `SaveSystem.Write` sang trả bool, dùng `WriteAtomically` với tệp tạm cùng thư mục, flush rồi move/replace. Mang cùng hunk toast chỉ khi lưu thành công của `GameManager.SaveNow` và test ghi mới, giữ bản cũ khi ghi lỗi, ghi đè. Giữ chốt client-only đã có. |
| Helper co-op | `CoopRules.ComputeCoopSpawnPose` và ca khoảng cách 2,2 m đã ở HEAD. Q1 dùng lại helper đó trong hồi sinh theo vai, cùng hunk mới `CanActOnServer`, `IsSleepVoteValid`, `HasSleepConsensus` và ca mới trong `CoopNetTests.cs`. Đối chiếu các chỗ gọi ở `NetPlayerProxy.Gameplay.cs`, `NetPlayerProxy.Peake.cs`, `NetStorySync.cs`. Q1 tập trung hóa chốt Playing cho Interact đã có từ N2, bổ sung chốt cho các đường khác. Giữ cả cặp RPC đặt vị trí/ACK và xác nhận hoàn tất giữa server và owner, cùng đường UI rời phiên và hiện màn chết của Q1R. |
| Phụ thuộc ngoài Q1 trong cây bẩn | HEAD đã gọi `ModalUI.CloseAll`/đăng ký `CloseAllRequested` nhưng thiếu các khai báo đó, và đã gọi `GameFlow.VerticalSliceM0` trong khi khai báo nằm trong diff bẩn trước Q1. Q1R dùng lại đường đóng modal, Q1 dùng lại chế độ M0. Rà riêng các khai báo/call graph này khi lập bộ mã dựng. Quyền sở hữu chính xác từng hunk ngoài hai khai báo đã xác định: **CHƯA CÓ — chờ vòng Q1**. |
| Windows, Android, Docker | Hai client và server cần cùng phiên bản mã Netcode/RPC. Q1 từng gặp lỗi đọc buffer khi dùng exe cũ với server Q1. Giữ nền Android M1 và tài sản RL2/YL2 đã duyệt, gồm mô hình `BW_YOLO_320` nếu bật Ống kính AI trên Android. `Tools/ML/out` theo từng nhánh huấn luyện và `AI_REPORT.md` là nguồn đối chiếu kết quả, không có bằng chứng đưa đầu ra huấn luyện vào phạm vi Q1. Với Docker, `Docker/Dockerfile.server` đã có và lấy đủ `Builds/Server/`. Mang hunk dựng Dedicated Server tắt Analytics rồi khôi phục thiết lập, các chốt headless và thứ tự cập nhật cửa, Compose UDP/healthcheck/log rotation, cùng fallback `BW_OLLAMA_ENABLED` giữa Compose, `ChildConversation` và `ServerBootstrap`. Ollama và model cần cho ca LLM của F. |

## Cách chốt trước F

1. Giữ nguyên hai snapshot, index, cây làm việc và danh sách asset đã dọn. Dùng đối chiếu chỉ đọc theo đường dẫn cụ thể: status tắt optional locks, SHA-1 tệp và `git diff HEAD -- <đường dẫn>`. Với tệp vừa có hunk cũ vừa có hunk Q1, người lập ghi phạm vi theo API/hunk và nguồn chứng minh. `orch_commit.py` lấy cả tệp theo snapshot/gate, nên chưa thể dùng để chọn hunk hoặc quy các phần khác hash hiện tại về Q1R. Gate Q1 cũng thiếu snapshot gốc, còn lệnh check ghi lại log cổng.
2. Chờ người đang làm Q1S bàn giao và bản chấm độc lập xác nhận trên phiên bản cố định. Chốt riêng phụ thuộc cũ cần để biên dịch và các hunk Q1/Q1R có bằng chứng. Chỉ giao tích hợp qua quy trình plan/gate và `orch_commit.py` của dự án khi phạm vi cả tệp đã được đối chiếu và được phép. Nếu còn tệp trộn chưa quy nguồn được, để người lập xử lý phạm vi ở ranh giới vòng. Bản chấm Q1, Q1R và Q1S đã đọc đều kết luận **KHÔNG ĐẠT** dù có gate PASS. Q1R còn khoảng hở UI chết và hai chuỗi viết trực tiếp. Bản chấm Q1S còn ca lớp UI con bị hủy khi manager vẫn giữ singleton. Bằng chứng chốt sau lượt đồng thời: **CHƯA CÓ — chờ vòng Q1S**.
3. Sau khi chốt đầu vào và được giao vòng F, chỉ một vòng dùng Unity. Kiểm dung lượng C/D, module đích và Docker Linux engine. Ghi đường dẫn và phiên bản của từng bản dựng. Chạy EditMode và save slot 2 với sao lưu/khôi phục PlayerPrefs và save, rồi kiểm riêng Windows thắng/thua, Android smoke/FPS và co-op Docker đủ hai client cùng bản. Ca Docker cần Ollie, phiếu ngủ, hồi sinh, rớt mạng/restart, healthcheck và LLM khi bật. Kiểm Protobuf từ cache sạch và ghi Console/log của đúng bản. Xử lý thiếu asset theo AGENTS.md nếu F có bằng chứng cần đúng asset và `.meta`.

Báo cáo Q1 có log Docker hai client từ lượt cũ và log Dedicated Server đã sửa Analytics cho thấy `SERVER READY`, healthy và hết lỗi Built-in Resource ở lần khởi động đó, còn cảnh báo NavMesh/TMP. Các lượt hồi sinh/sửa UI sau dùng hai Editor cùng máy và harness, Q1R kiểm bắt ban ngày. Kết quả báo cáo 165/165 EditMode chưa xác minh build Windows/Android/Docker từ cùng bộ mã cuối. Kết quả tích hợp đầy đủ: **CHƯA CÓ — chờ vòng F**. S5 chỉ đọc bằng chứng và ghi tài liệu này.
