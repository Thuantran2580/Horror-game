Người làm: Codex (GPT-6)

# N3 — Máy chủ Linux Dedicated trong Docker

## Việc đã làm theo từng mục của kế hoạch

0. Unity 6000.3.21f1 trả `true` cho `BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneLinux64)`. `BW_Main` là cảnh bật trong Build Settings.
1. `Scripts/Net/ServerBootstrap.cs` nhận bản `UNITY_SERVER` hoặc Player chạy với `-batchmode -nographics`, bỏ menu và mở `NetworkManager.StartServer()` trên UDP `BW_PORT` (mặc định 7777). Máy chủ nạp `BW_StoryCampaign_B` khi khởi động, rồi `CoopSessionManager.cs` bắt đầu đồng hồ khi đủ hai người. Người vào trước là Evelyn, người vào sau là Alex. Lượt ban đầu xác nhận máy chủ mở lại phòng sau khi hai máy khách đã ngắt kết nối.
2. Máy chủ tắt camera, Canvas, EventSystem, HUD, hậu kỳ và các nguồn âm thanh trong cảnh. `AmbientScares` và `TensionMusic` được tắt trên máy chủ. `SanitySystem.cs` giữ phép tính lý trí và bỏ tạo ảo ảnh, ảo thanh headless. Vật lý và NavMesh tiếp tục phục vụ tuần tra và tương tác.
3. `Editor/BlackwoodBuildTools.cs` bổ sung hai menu và hai hàm tĩnh `BuildLinuxServer()`, `BuildWindows()`. Bản Linux dùng subtarget Dedicated Server. Cả hai lấy danh sách cảnh bật từ Build Settings. Công cụ báo lỗi nếu Unity ghi lỗi trong kết quả build, kể cả khi Unity trả trạng thái `Succeeded`.
4. Đã chạy lệnh Compose dưới đây. `Dockerfile.server` bổ sung GTK cho thư viện Unity App UI và thư mục telemetry có quyền ghi của user `blackwood`. Compose dùng cùng `BW_PORT` cho cổng trên máy chủ và cổng trong container. N3 chạy được dịch vụ game riêng, Ollama có thể khởi động riêng. Image cuối `blackwood/game-server:latest` có kích thước **552.290.511 byte** theo `docker image inspect`.
5. Hai máy khách cùng vào một phiên qua `127.0.0.1:7777`. `Blackwood.exe` dùng cờ kiểm thử có sẵn `-bw-autojoin 127.0.0.1`, nhận Evelyn (ID 1). Trong Editor, đã mở **Chơi cùng bạn**, nhập `127.0.0.1` và kích hoạt **Vào phòng**, nhận Alex (ID 2). Hai góc nhìn đều thấy nhân vật còn lại. Máy chủ chuyển tự nhiên từ Sáng sang Chập tối và gửi các vị trí tuần tra của Bà Peake cho máy khách.
6. `Docker/README.md` có cách build từ menu và dòng lệnh, chạy, xem log, dừng, đổi cổng và vào phòng qua LAN. Hai log dự án đã được cập nhật. Hướng dẫn chơi mô tả cách cả hai vào máy chủ Docker và đã bỏ Docker khỏi mục “Chưa có”.

```powershell
docker compose -f Docker/docker-compose.yml up -d --build game-server
docker logs blackwood-game-server-1
```

```text
SERVER READY port=7777
```

Lệnh Compose được chạy lại sau khi sửa headless. Kiểm thử cổng tùy chỉnh bằng cấu hình Compose và một container riêng ghi `SERVER READY port=7800` ở lượt trước khi sửa hiệu ứng. Dịch vụ chính vẫn chạy ở UDP 7777.

## Ảnh

Đã mở và xem từng ảnh trong `Temp/Blackwood/n3/`. Cả ba file đều ở 1920×1080.

- `n3_docker_logs.png` — cửa sổ xterm nền xám đậm hiển thị trích xuất từ lệnh Docker thật. Ở góc trên trái có `SERVER READY port=7777`, địa chỉ UDP `0.0.0.0:7777` và `[::]:7777`, tên image cùng số byte.
- `n3_client_connected.png` — khung hình của `Blackwood.exe` từ góc nhìn Evelyn. Alex mặc áo tối đứng giữa ảnh, trước tường hoa văn và cạnh lối mở ở Nhà Hale. Bàn tay cầm đèn pin ở bên phải, thanh đồ ở dưới. HUD ở góc trên phải hiện **NGÀY 1/2 · Sáng**, Ollie, Toby và 3/3 lượt.
- `n3_two_clients.png` — Game View của Editor từ góc nhìn Alex. Evelyn tóc đen, áo tối đứng đối diện trước cửa sổ Nhà Hale. Tay đeo găng cầm đèn pin ở bên phải, khung LIVE ở góc dưới trái. HUD ngày và hai em khớp với ảnh Windows.

## Kiểm thử

| Bản build cuối | Kích thước | Kết quả Unity |
| --- | ---: | --- |
| `Builds/Server/BlackwoodServer.x86_64` và dữ liệu đi kèm | 152.534.088 byte | Succeeded, 0 lỗi, 924 cảnh báo |
| `Builds/Windows/Blackwood.exe` và dữ liệu đi kèm | 1.162.378.747 byte | Succeeded, 0 lỗi, 490 cảnh báo |

- `run_tests` EditMode, nhóm `["Blackwood.Tests"]`, job `9a62d24e5b854061b7b704a07495013b`. **Passed: 130**, **Failed: 0**, bỏ qua 0.
- `read_console` lượt cuối trả 0 lỗi trong Play, sau khi dừng Play và sau khi chạy EditMode. `Blackwood.exe` đã thoát. Docker báo `running`, 0 lần tự khởi động lại ở cấp container. Sau khi hai client ngắt kết nối, game server ghi lại `SERVER READY port=7777` trong cùng container.
- Hai client thử trên slot 2. Registry Editor, registry bản Windows và file lưu slot 2 đã đối chiếu trùng từng byte với bản sao trước thử. Đã khôi phục bản sửa có sẵn của `BeVietnamPro-SemiBold SDF.asset`, `NotoSerif-Bold SDF.asset` và `NotoSerif-Regular SDF.asset`. Trạng thái font sau thử chỉ còn ba thay đổi đã có từ đầu.

Log ghi nhận các dòng sau trong phiên cuối.

```text
[BW_Net] Approval client=1 current=0 approved=True reason=''
[BW_Net] Approval client=2 current=1 approved=True reason=''
NET TWO PLAYERS CONNECTED (Client, proxies=2)
NET STORY SYNC OK (client=1, day=1, period=Sang)
NET STORY SYNC OK (client=2, day=1, period=Sang)
PLAYTEST N3 PEAKE sample=1 night=0.01s state=Patrol pos=(90.700, 18.036, 25.500) delta=0.000m clientAgent=False proxies=2
PLAYTEST N3 PEAKE sample=2 night=5.15s state=Patrol pos=(86.793, 11.000, 12.718) delta=15.104m clientAgent=False proxies=2
PLAYTEST N3 PEAKE sample=3 night=10.17s state=Patrol pos=(81.436, 11.000, 11.780) delta=5.438m clientAgent=False proxies=2
PLAYTEST N3 PEAKE sample=4 night=14.19s state=Patrol pos=(81.115, 11.000, 5.307) delta=6.481m clientAgent=False proxies=2
PLAYTEST N3 PEAKE sample=5 night=19.20s state=Patrol pos=(80.995, 11.000, 3.143) delta=2.167m clientAgent=False proxies=2
```

Mẫu đầu được ghi ngay lúc chuyển đoạn và còn mang vị trí ban ngày. Từ mẫu 2 đến 5, ba đoạn di chuyển dài 5,438 m, 6,481 m và 2,167 m. Máy khách có `NavMeshAgent` tắt khi nhận các vị trí đó. Telemetry máy chủ ghi `Day=1/2 Period=ChapToi` và **46,3 giây đầu đêm**. Log toàn lượt cuối ghi **0 ngoại lệ C#**.

## Giới hạn / việc chưa làm

- Lượt đối chiếu dùng hai tiến trình trên cùng máy qua loopback. Phần LAN qua máy vật lý khác và các kết thúc bản B chưa được chạy trong lượt này.
- Log khởi tạo Unity còn cảnh báo về shader đã bị lược, một agent chưa có NavMesh lúc tạo và lỗi kết nối Unity Services. Peake trong ván đã tuần tra theo các mẫu ở trên.
- Lượt Docker ban đầu thiếu GTK và quyền ghi telemetry. Sau khi phục hồi khởi động, lượt chơi đầu phát hiện năm `ArgumentNullException` từ `SanitySystem.BuildPhantom`. Đã thêm chốt headless và chạy lại qua đầu đêm trên hai máy khách.
- Một lượt xuất Windows báo lỗi tạo kho dữ liệu khi ổ D còn ít chỗ. Cache phát sinh và bản xuất lỗi đã được chuyển sang `%LOCALAPPDATA%/Temp/Blackwood-N3-build-recovery-20261204/`. Bản phát hành cuối tại `Builds/Windows/` có 0 lỗi build. Virtual Player phụ đã được đóng để giải phóng bộ nhớ trong lúc build dài. Tệp cấu hình tự vào phòng của Virtual Player đã được trả về vị trí cũ.

## Kết quả cổng

```text
GATE N3: PASS  (21/21 mục đạt, 08:35:27)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/N3_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Editor/BlackwoodBuildTools.cs
  [PASS] có thay đổi: Docker/README.md
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/N3_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] ảnh Temp/Blackwood/n3/*.png ≥ 3
  [PASS] ảnh chụp mới trong vòng: n3_docker_logs.png
  [PASS] ảnh chụp mới trong vòng: n3_client_connected.png
  [PASS] ảnh chụp mới trong vòng: n3_two_clients.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/N3_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: SERVER READY
  [PASS] báo cáo có mục/chữ: docker compose
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```

## Sửa theo bản chấm

- **Phiên cũ còn người xem phần kết.** `Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs:237` khóa nhận khách mới khi phiên dedicated đã vào trận hoặc đang khởi động lại. Kết nối bị từ chối qua mã `room_full` có sẵn. Sau khi kết thúc, điều kiện tại dòng 312 giữ phiên đến khi người cuối ngắt kết nối rồi nạp lại cảnh để mở phòng.
- **Âm thanh headless.** `Player/PlayerController.cs:50` bỏ tạo bộ âm thanh cục bộ. `Audio/PlayerFootsteps.cs:102`, `Audio/PlayerBreathing.cs:93`, `Audio/PlayerHeartbeat.cs:87`, `Horror/HousekeeperFootsteps.cs:29`, `Horror/PresenceFX.cs:36` và `Horror/StormDirector.cs:37` chặn khởi tạo ở component. `AI/HousekeeperAI.cs:214` và dòng 842 tách phần âm thanh khỏi AI. `Interaction/DoorInteractable.cs:63`, `Narrative/TapePlayer.cs:28` và `Story/StoryChildWisp.cs:205` bỏ tạo nguồn phát, giữ vật cản cửa, thời lượng băng và logic linh hồn. Luồng tiếng động cho Peake tiếp tục qua `AI/PlayerNoiseEmitter.cs:27` và `Net/NetPlayerProxy.Peake.cs:43`.
- **Hiệu ứng và UI headless.** `Net/ServerBootstrap.cs:48` dừng hệ hạt của cảnh và tắt tự phát. `Horror/DustMotes.cs:24`, `Horror/PresenceFX.cs:36`, `Horror/HorrorPostFX.cs:40`, `Story/StoryChildWisp.cs:197` và `Ghost/GhostMaterialFixer.cs:37` chặn tạo hiệu ứng, hậu kỳ và vật liệu dự phòng. `Net/NetPlayerProxy.cs:69`, `Inventory/HotbarInventory.cs:84` và `Inventory/ViewModelRoot.cs:76` bỏ phần dựng hình cho người chơi cục bộ và proxy, vẫn giữ dữ liệu mạng phục vụ gameplay. `UI/DeathScreenManager.cs:60`, `Notebook/NotebookUI.cs:41` và `Interaction/DocumentReaderUI.cs:39` chặn dựng UI. Trình đọc tài liệu vẫn ghi tiến trình và gửi tài liệu tới máy người tương tác ở dòng 84. Các đường dẫn rút gọn trong hai mục này tính từ `Assets/BlackwoodManor/Scripts/`.
- **Docker.** Bản Linux build thành công, 152.535.310 byte, 0 lỗi. Đã chạy lại `docker compose -f Docker/docker-compose.yml up -d --build game-server`. Image 552.295.275 byte. Hai tiến trình Windows vào qua UDP 7777 và cùng nhận Ngày 1, buổi Sáng. Máy chủ ghi lại `SERVER READY port=7777` sau khi cả hai rời. Log lượt này có 0 dòng khởi tạo `PlayerFootsteps` hoặc `Built-in Resource Error`. Unity vẫn ghi cảnh báo shader bị lược, NavMesh lúc khởi tạo và kết nối Unity Services. Bằng chứng nằm ở `Temp/Blackwood/n3/fix-docker-play.log`, `fix-docker-b.log` và `fix-docker-c.log`.
- **Ảnh chụp lại.** Đã mở `Temp/Blackwood/n3/n3_docker_logs.png`. Cửa sổ terminal hiện hai kết nối được duyệt, hai dòng `SERVER READY port=7777` trước và sau phiên, cổng UDP IPv4/IPv6, image 552.295.275 byte và số 0 cho hai thông báo headless cần sửa. Hai ảnh gameplay của lượt đầu vẫn minh họa góc nhìn máy khách vì phần sửa chỉ ảnh hưởng máy chủ.
- **Ca kết thúc.** Kiểm tra nhánh dedicated trong Editor trên UDP 7783. Dùng đường chuyển ngày của bản B để tới kết thúc thua trên slot 2. Trước phần kết, Peake đang trên NavMesh và nhận tín hiệu thử `Footstep` (`pendingNoise=True`). Hai máy Windows ban đầu hết thời gian chờ đồng bộ cảnh trong lượt Editor, nên phép thử dùng ngắt kết nối từ máy chủ và mô phỏng callback cuối khi danh sách đã rỗng. Một máy Windows mới thực sự nhận `room_full` khi log máy chủ ghi `current=1 approved=False`. Sau callback cuối, máy chủ ghi `SERVER READY port=7783`, trở về Ngày 1 và duyệt yêu cầu thử với `current=0 approved=True`. Lượt kiểm xác nhận nhánh máy chủ. Chưa xác nhận hai máy cùng xem danh sách người làm từ đầu đến cuối trên Docker. Bằng chứng nằm ở `Temp/Blackwood/n3/fix-ending-server.log` và `fix-ending-guest-one-left.log`.

- **Kiểm cuối.** Đã dừng Play. `read_console` trả 0 lỗi sau khi chạy test và 0 lỗi ở lượt đọc sau khi xóa Console. `run_tests` EditMode nhóm `Blackwood.Tests`, job `3a2762b8e58a46f39fb524b002b86859`: **Passed: 130**, **Failed: 0**, bỏ qua 0. Đã đối chiếu PlayerPrefs Editor, PlayerPrefs Windows và file slot 2 sau khôi phục theo từng byte. Font SDF đã được trả về đúng nội dung trước lượt sửa. Các tệp tạm PerformanceTestRun do Unity sinh trong lượt build lỗi đã biến mất sau lượt chạy test cuối.

### Kết quả cổng cuối

```text
GATE N3: PASS  (21/21 mục đạt, 09:02:48)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/N3_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Editor/BlackwoodBuildTools.cs
  [PASS] có thay đổi: Docker/README.md
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/N3_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] ảnh Temp/Blackwood/n3/*.png ≥ 3
  [PASS] ảnh chụp mới trong vòng: n3_docker_logs.png
  [PASS] ảnh chụp mới trong vòng: n3_client_connected.png
  [PASS] ảnh chụp mới trong vòng: n3_two_clients.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/N3_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: SERVER READY
  [PASS] báo cáo có mục/chữ: docker compose
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```

## Sửa theo bản chấm

- `Assets/BlackwoodManor/Scripts/Interaction/DoorInteractable.cs:108` — Khi thử cửa khóa, chỉ phát tiếng nếu có cả nguồn âm thanh và clip.
- `Assets/BlackwoodManor/Scripts/Interaction/DoorInteractable.cs:155` — Khi mở hoặc đóng cửa, bỏ qua tiếng nếu thiếu nguồn để hàm tiếp tục xoay cánh và gửi trạng thái.
- `Assets/BlackwoodManor/Scripts/Interaction/DoorInteractable.cs:176` — Khi áp dụng trạng thái nhận qua mạng, bỏ qua tiếng nếu thiếu nguồn và tiếp tục xoay cánh.
- **Hồi quy trong Play Mode.** Mô phỏng cửa headless trên slot 2 bằng ba clip lấy từ cửa `Door_Asy_81_-2_-102` của `BW_Main` và đặt nguồn phát rỗng. Đã thử tương tác cửa khóa, mở/đóng trực tiếp và áp dụng trạng thái mở/đóng nhận qua mạng ở cấp component. Kiểm tra cờ cửa, góc xoay và vật cản NavMesh đều đạt. Bằng chứng ở `Temp/Blackwood/n3/fix-door-regression.log`.
- **Docker.** Build Linux Dedicated Server thành công, 152.533.802 byte và 0 lỗi build. Đã chạy `docker compose -f Docker/docker-compose.yml up -d --build game-server`. Hai bản Windows chạy `-bw-autojoin` vào UDP 7777 và cùng nhận Ngày 1, buổi Sáng sau khi khởi động lần lượt. Máy chủ ghi lại `SERVER READY port=7777` khi cả hai rời. Log Docker có 0 `NullReferenceException` và 1 `Built-in Resource Error` khi khởi động, cùng các cảnh báo shader, NavMesh và kết nối Unity Services. Lượt Docker kiểm kết nối và đồng bộ ngày. Thao tác cửa được kiểm tại component trong Editor. Log ở `Temp/Blackwood/n3/fix-door-docker.log` và `fix-door-retry-{b,c}.log`.
- **Ảnh.** Đã chụp lại và mở `Temp/Blackwood/n3/n3_docker_logs.png`. Terminal hiển thị hai lượt duyệt kết nối, hai dòng `SERVER READY port=7777`, UDP IPv4 và IPv6, image 552.286.762 byte, hai kết quả đồng bộ Ngày 1 buổi Sáng, 0 `NullReferenceException` và 1 `Built-in Resource Error`. Hai ảnh gameplay gốc ghi cảnh hai nhân vật tại Nhà Hale, không có thao tác mở hoặc đóng cửa.
- **Kiểm cuối.** Đã dừng Play. `read_console` trả 0 lỗi sau Play, sau build và sau khi chạy test. `run_tests` EditMode nhóm `Blackwood.Tests`, job `d5bde56991bc4bae956ec9d7526b8f6b` → **Passed: 130**, **Failed: 0**, bỏ qua 0. PlayerPrefs Editor, PlayerPrefs Windows và file slot 2 đều trùng từng byte với bản sao. Đã khôi phục ba font SDF Unity ghi lại, đối chiếu cả năm tệp SDF với bản sao trước lượt sửa.

### Kết quả cổng cuối

```text
GATE N3: PASS  (21/21 mục đạt, 09:15:39)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/N3_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Editor/BlackwoodBuildTools.cs
  [PASS] có thay đổi: Docker/README.md
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/N3_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] ảnh Temp/Blackwood/n3/*.png ≥ 3
  [PASS] ảnh chụp mới trong vòng: n3_docker_logs.png
  [PASS] ảnh chụp mới trong vòng: n3_client_connected.png
  [PASS] ảnh chụp mới trong vòng: n3_two_clients.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/N3_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: SERVER READY
  [PASS] báo cáo có mục/chữ: docker compose
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```
