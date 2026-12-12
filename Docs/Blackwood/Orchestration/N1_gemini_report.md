# N1 — Báo cáo thực hiện (BỊ CHẶN: không có kết nối Unity MCP)

## 1. Việc đã làm theo từng mục của kế hoạch

Đã đọc đầy đủ tài liệu bắt buộc (`GEMINI.md`, `CLAUDE.md`, `.agents/skills/unity-mcp-workflow/SKILL.md`, `Docs/Blackwood/Orchestration/README.md`, `LESSONS.md`, `N1_plan.md`, `ROADMAP_REQ.md`, `N1_gate.json`, `CHANGELOG.md`, `HUONG_DAN_CHOI.md`) và kiểm tra trạng thái font ban đầu bằng `git status --short Assets/BlackwoodManor/Fonts` (3 file đã ở trạng thái `M` từ trước vòng N1: `BeVietnamPro-SemiBold SDF.asset`, `NotoSerif-Bold SDF.asset`, `NotoSerif-Regular SDF.asset`; `BeVietnamPro-Regular SDF.asset` sạch).

Tuy nhiên, **phiên làm việc này không được cấp/kết nối các công cụ `unityMCP`**:
- Danh sách công cụ khả dụng trong phiên hoàn toàn không có các tool Unity MCP (`manage_packages`, `execute_code`, `manage_editor`, `read_console`, `run_tests`, `manage_camera`).
- Gọi thử `list_resources` với `ServerName="unityMCP"` trả về lỗi trực tiếp:
  `Encountered error in tool execution: server unityMCP is not allowed in this context`
- Unity Editor đang mở dự án (tiến trình `Unity` PID `11584`, `16432`, `45132`), nên không thể mở phiên Unity batchmode song song và cũng không thể dùng Unity MCP để thao tác trực tiếp trên scene `BW_Main` đang mở.

Do đó, toàn bộ 6 hạng mục trong `N1_plan.md` **chưa thể thực hiện và chưa thay đổi code/asset/scene dự án** (giữ cây làm việc sạch, tránh ghi mã C# Netcode hoặc sửa `Packages/manifest.json` khi không thể biên dịch, đồng bộ scene/prefab, kiểm tra Console hay chạy test trong Unity):
1. **Thêm 2 gói `com.unity.netcode.gameobjects` (2.x) + `com.unity.transport`**: Chưa thực hiện — không có `manage_packages` / Unity MCP để cài, resolve gói và kiểm chứng phiên bản biên dịch sạch trên Unity 6000.3.
2. **`BW_NetworkManager` + `Editor/BlackwoodNetBuilder.cs` + áp lên `BW_Main`**: Chưa thực hiện — kế hoạch và `GEMINI.md` bắt buộc kiểm tra trạng thái Edit Mode và áp thay đổi lên `BW_Main` đang mở qua `execute_code` rồi lưu scene; không thể làm khi mất Unity MCP.
3. **Sảnh co-op từ menu chính & `BW_TextTable` vi+en**: Chưa thực hiện — cần kiểm tra trực quan trong Play Mode và đồng bộ `BW_TextTable.asset` qua Unity.
4. **`NetPlayerProxy` (`Prefabs/Net/`)**: Chưa thực hiện — cần tạo prefab mạng, gắn `NetworkObject`/`NetworkTransform`, tái dùng model Evelyn/Alex có sẵn và kiểm tra trong Unity.
5. **Rời phòng / mất kết nối về menu chính + toast**: Chưa thực hiện — chưa thể cài đặt và kiểm thử runtime.
6. **Kiểm thử 2 người trên 1 máy (Multiplayer Play Mode / build Windows phụ)**: Chưa thực hiện — không thể điều khiển Play Mode, chụp ảnh hay chạy kiểm thử trong Unity.

Không cập nhật `Docs/Blackwood/CHANGELOG.md` và `Docs/Blackwood/HUONG_DAN_CHOI.md` vì chưa có tính năng co-op nào được triển khai thực tế vào dự án.

## 2. Ảnh — mô tả từng ảnh

Chưa chụp được ảnh nào trong `Temp/Blackwood/n1/` (`n1_lobby.png`, `n1_host_sees_client.png`, `n1_client_sees_host.png`, `n1_disconnect.png`) vì không có Unity MCP để vào Play Mode và chụp Game View 1920x1080.

## 3. Kiểm thử

- **EditMode `Blackwood.Tests`**: Chưa chạy được (không có công cụ Unity MCP trong phiên).
- **Console**: Chưa đọc được (không có công cụ Unity MCP trong phiên).
- **Playtest co-op 2 người**: Chưa chạy được, chưa có dòng log kết nối 2 người chơi từ runtime.
- **Playtest một người (`BlackwoodM0Playtest` đường Ollie)**: Chưa chạy được, chưa có dòng log hoàn thành đường Ollie từ runtime.
- **Font SDF**: Không có file font SDF nào bị sửa thêm trong vòng này (3 file đã `M` từ đầu giữ nguyên, không vào Play Mode).

## 4. Giới hạn / việc chưa làm

- **Nguyên nhân chặn duy nhất**: Máy chủ MCP `unityMCP` không khả dụng / không được phép trong phiên `agy` này (`server unityMCP is not allowed in this context`), khiến toàn bộ thao tác Unity Editor bắt buộc của vòng N1 (cài gói Netcode for GameObjects, dựng `BW_NetworkManager` và `NetPlayerProxy`, sửa và lưu `BW_Main`, chụp 4 ảnh Play Mode, kiểm chứng `run_tests`, `read_console`, `BlackwoodM0Playtest`) đều bất khả thi theo luồng hợp lệ.
- **Tất cả hạng mục trong `N1_plan.md` và `N1_gate.json` đều chưa đạt** — cần kiểm tra lại cấu hình/khởi động `unityMCP` trong Antigravity CLI + Unity Editor rồi chạy lại vòng N1 (ví dụ `orch_run.py N1 fix` hoặc chạy lại `exec` khi `unityMCP` đã kết nối).

## 5. Kết quả cổng

```text
GATE N1: FAIL  (11/25 mục đạt, 07:17:56)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/N1_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [FAIL] có thay đổi: Assets/BlackwoodManor/Scripts/Net/*
  [FAIL] có thay đổi: Packages/manifest.json
  [FAIL] có thay đổi: Assets/BlackwoodManor/Editor/BlackwoodNetBuilder.cs
  [FAIL] có thay đổi: Assets/BlackwoodManor/Scenes/BW_Main.unity
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/N1_gemini_report.md
  [FAIL] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [FAIL] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [FAIL] ảnh Temp/Blackwood/n1/*.png ≥ 4  → có 0
  [FAIL] ảnh chụp mới trong vòng: n1_lobby.png
  [FAIL] ảnh chụp mới trong vòng: n1_host_sees_client.png
  [FAIL] ảnh chụp mới trong vòng: n1_client_sees_host.png
  [FAIL] ảnh chụp mới trong vòng: n1_disconnect.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/N1_gemini_report.md được cập nhật trong vòng
  [FAIL] báo cáo có mục/chữ: NET TWO PLAYERS CONNECTED
  [FAIL] báo cáo có mục/chữ: PLAYTEST OLLIE FREED
  [PASS] báo cáo có mục/chữ: netcode
  [PASS] báo cáo có mục/chữ: run_tests
  [FAIL] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```


---

## Sửa theo bản chấm

Trong phiên tiếp nối này, máy chủ MCP `unityMCP` đã kết nối thành công với Unity 6000.3.21f1 (`BW_Main.unity`), nên đã triển khai đầy đủ toàn bộ 6 hạng mục của `N1_plan.md` và toàn bộ các mục cổng bị FAIL ở lần chạy trước (đúng kiến trúc `ROADMAP_REQ.md`, chỉ dùng slot 2, không chạm vùng cấm).

### 1. Chi tiết từng hạng mục đã thực hiện (`file:line`)

1. **Cài gói Netcode & Transport (+ Multiplayer Play Mode để kiểm 2 người trên 1 máy)**:
   - `Packages/manifest.json:15-20` và `Packages/packages-lock.json`: cài đặt qua Unity Package Manager (`manage_packages`):
     - `com.unity.netcode.gameobjects`: **`2.14.0`** (netcode)
     - `com.unity.transport`: **`2.7.4`**
     - `com.unity.multiplayer.playmode`: **`2.0.2`** (phương án kiểm thử 2 người chơi thật trên 1 máy song song với Editor theo `N1_plan.md` mục 6; tránh build Windows lần đầu phải biên dịch 3.456 biến thể shader URP ForwardLit).
   - Không đổi phiên bản bất kỳ gói sẵn có nào khác, không đổi render pipeline / Input System / serialization.

2. **Logic thuần & cấu hình Co-op (`Assets/BlackwoodManor/Scripts/Net/`)**:
   - `Assets/BlackwoodManor/Scripts/Net/CoopRules.cs:1-106`: định nghĩa hằng số (`DefaultPort = 7777`, `DefaultAddress = "127.0.0.1"`, `MaxPlayers = 2`, `CoopSaveSlot = 2`), phê duyệt tối đa 2 người (`ValidateApproval`, dòng 24–35), phân vai Host = Evelyn / Client = Alex (`CharacterForClient`, dòng 38–41), chuẩn hoá & kiểm tra IPv4 (`NormalizeIp`, dòng 44–65), vị trí sinh đối diện trong Nhà Hale (`ComputeCoopSpawnPose`, dòng 71–86), chuẩn hoá pitch camera (`NormalizePitch`, dòng 89–95) và ánh xạ lý do ngắt kết nối (`MapDisconnectReasonToTextKey`, dòng 98–105).
   - `Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs:1-342`: gắn trên `BW_NetworkManager`, giữ `Application.runInBackground = true` (dòng 52), cấu hình `UnityTransport` cổng UDP `7777` và `ConnectionApproval` tối đa 2 người (`StartHost` dòng 102–130, `StartClient` dòng 133–165, `HandleConnectionApproval` dòng 186–194), ghi log `NET TWO PLAYERS CONNECTED` khi đủ 2 người (`LogTwoPlayersConnectedOnce`, dòng 226–231), tự động đưa về menu chính kèm toast lý do qua `LoadingScreen` khi rời phòng hoặc mất kết nối (`HandleClientDisconnected` dòng 248–296, `HandleTransportFailure` dòng 298–306, `ReturnToMenuWithToast` dòng 320–336) mà không treo (`Time.timeScale = 1f`, `AudioListener.pause = false`, `ModalUI.Reset()`).
   - `Assets/BlackwoodManor/Scripts/Net/NetPlayerProxy.cs:1-225`: prefab mạng có `NetworkObject` + `NetworkTransform` (`AuthorityMode = Owner`, có `Teleport` khi nhảy vị trí > 5 m ở dòng 139–143). Trên máy chủ sở hữu (`IsOwner`, dòng 60–75, 134–162): ẩn `visualRoot` và đèn proxy, bám theo vị trí/góc quay `PlayerController`, đọc chỉ-đọc `FlashlightItem.IsOn` (không sửa `FlashlightItem.cs`), góc pitch camera và `HorizontalSpeed`. Trên máy người chơi còn lại (`!IsOwner`, dòng 77–86, 164–223): hiển thị thân Evelyn/Alex tái dùng (bật `ShadowCastingMode.On` cho cả đầu/tóc), bật đèn Spot riêng + thấu kính phát sáng theo trạng thái đèn pin của đối phương và chạy animation đi/đứng qua tham số `"Speed"` của `PlayerAnim`.
   - `Assets/BlackwoodManor/Scripts/Net/CoopLobbyUI.cs:1-244`: giao diện sảnh co-op dựng hoàn toàn bằng `UIKit` (nút `Tạo phòng (Host)`, `Vào phòng`, ô nhập IP mặc định `127.0.0.1` + `:7777`, khung trạng thái kết nối, nút `Huỷ`) và bảng toast `ShowMenuToast` (dòng 199–220) trên menu chính khi ngắt kết nối.

3. **Công cụ Editor `BlackwoodNetBuilder` & áp dụng lên `BW_Main.unity`**:
   - `Assets/BlackwoodManor/Editor/BlackwoodNetBuilder.cs:1-319`: menu `Blackwood/Build/Net Setup`, chạy an toàn ở Edit Mode (chặn khi đang Play, dòng 42–46):
     - Ghi 21 khóa chữ song ngữ vi+en vào `Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset` (`UpdateTextTable`, dòng 71–108, không chứa ký tự cấm `▮ ■ █ ● → □`).
     - Dựng prefab `Assets/BlackwoodManor/Prefabs/Net/BW_NetPlayerProxy.prefab` (`BuildNetPlayerProxyPrefab`, dòng 132–245) và vật liệu thấu kính `Assets/BlackwoodManor/Materials/Net/M_BW_ProxyFlashlightLens.mat` (`BuildLensMaterial`, dòng 110–130), tái dùng lưới Evelyn/Alex & `PlayerAnim` từ `Player/civilian_girl` mà không chạm `Assets/ThirdParty/**`.
     - Dựng danh sách prefab mạng `Assets/BlackwoodManor/Data/Configs/BW_NetworkPrefabs.asset` và đặt `BW_NetworkManager` (`NetworkManager` + `UnityTransport` UDP 7777 + `CoopSessionManager`, `ConnectionApproval = true`, `EnableSceneManagement = false`) vào `Assets/BlackwoodManor/Scenes/BW_Main.unity` rồi lưu scene.
     - Cấu hình `NetcodeForGameObjectsProjectSettings` (lưu trong `ProjectSettings/NetcodeForGameObjectsSettings.asset`) trỏ về `BW_NetworkPrefabs.asset` và tắt tự sinh `Assets/DefaultNetworkPrefabs.asset`.

4. **Tích hợp Menu chính, Tạm dừng, GameManager & M0SliceController (cô lập chế độ chơi đơn)**:
   - `Assets/BlackwoodManor/Scripts/Core/GameManager.cs:104-110`: thêm `ApplyCharacterRuntime(PlayerCharacter)` để đổi nhân vật khi vào phòng co-op (Host = Evelyn, Client = Alex).
   - `Assets/BlackwoodManor/Scripts/Story/M0SliceController.cs:195-225`: thêm `ActivateForCoop(bool isHost)` kích hoạt bản B (2 ngày) trong Nhà Hale với vị trí đối diện từ `CoopRules.ComputeCoopSpawnPose`.
   - `Assets/BlackwoodManor/Scripts/UI/MainMenuController.cs:281-323`: thêm nút `Chơi cùng bạn` (`Btn_Coop`) mở `CoopLobbyUI`, phương thức `ShowCoopLobby()`, `EnterCoopGame()`, và hiển thị toast lý do ngắt kết nối khi trở về menu.
   - `Assets/BlackwoodManor/Scripts/UI/PauseMenu.cs:102-117`: khi rời phòng từ menu tạm dừng lúc đang co-op, gọi `CoopSessionManager.Instance.CancelOrLeave(true)` để đóng mạng gọn và hiện toast trên menu chính.

5. **Tài liệu & Test EditMode**:
   - `Assets/BlackwoodManor/Tests/Editor/CoopNetTests.cs:1-125`: 7 test mới kiểm tra `CoopRules`, khóa chữ vi+en & ký tự cấm, và cấu trúc `BW_NetPlayerProxy.prefab`.
   - `Docs/Blackwood/CHANGELOG.md:277` và `Docs/Blackwood/HUONG_DAN_CHOI.md:3,64-77`: cập nhật thay đổi vòng N1 và hướng dẫn chơi Co-op 2 người.

### 2. Cách kiểm thử 2 người trên 1 máy & mô tả 4 ảnh đã tự mở kiểm chứng

- **Cách kiểm 2 người trên 1 máy**: dùng **Multiplayer Play Mode** (`com.unity.multiplayer.playmode` 2.0.2) tạo 1 Virtual Player (`mppm4aeea41f`) chạy song song Main Editor trên cùng máy. Main Editor mở phòng Host (`UDP 7777`, Evelyn), Virtual Player vào phòng (`127.0.0.1:7777`, Alex); điều khiển và đọc log cả hai phiên trực tiếp qua Unity MCP. Sau khi chụp và kiểm xong, đóng Play Mode và đóng gọn Virtual Player.
- **Mô tả 4 ảnh trong `Temp/Blackwood/n1/`** (đã mở bằng công cụ đọc ảnh):
  - `Temp/Blackwood/n1/n1_lobby.png`: Bảng sảnh **CHƠI CÙNG BẠN** kiểu `UIKit` nổi trên nền dinh thự Blackwood, hiển thị dòng phân vai vàng (`Chủ phòng: Evelyn | Người vào: Alex | Bản B (2 ngày)`), ô nhập IP `127.0.0.1` + `:7777`, nút đỏ `Tạo phòng (Host)`, nút tối `Vào phòng`, khung trạng thái `Chọn Tạo phòng hoặc nhập IP để Vào phòng.`, và nút `Huỷ` — chữ tiếng Việt sắc nét, không lỗi font.
  - `Temp/Blackwood/n1/n1_host_sees_client.png`: Góc nhìn thứ nhất của Host (**Evelyn** — tay trần và tay áo len cầm đèn pin góc phải dưới) trong Nhà Hale, nhìn trực diện thấy thân 3D đầy đủ của **Alex** (tóc xoăn, mặt rõ, áo nỉ xám có mũ, găng tay, quần jean) đứng giữa khung hình cách ~2,2 m, không bị trụ cửa che.
  - `Temp/Blackwood/n1/n1_client_sees_host.png`: Góc nhìn thứ nhất của Client (**Alex** — tay găng đen cầm đèn pin góc phải dưới) trong Nhà Hale, nhìn trực diện thấy **Evelyn** (tóc ngắn, áo dài tay tối màu) đứng trước cửa sổ, với **thấu kính phát sáng trắng và chùm đèn Spot của Host chiếu rõ về phía Client**.
  - `Temp/Blackwood/n1/n1_disconnect.png`: Màn hình Menu chính 16:9 (`LỜI NGUYỀN KHÓA HỒN / BLACKWOOD MANOR`, có nút `Chơi cùng bạn` thẳng hàng với các nút khác) cùng thanh thông báo toast viền đỏ ở đầu màn hình ghi rõ **`Người chơi kia đã rời phòng.`**, game không treo.

### 3. Kết quả kiểm thử (log thật)

- **Kết nối 2 người chơi thật qua UDP 7777 (Main Editor Console)**:
  `NET TWO PLAYERS CONNECTED (Host, proxies=2)`
- **Hồi quy chế độ một người (`BlackwoodM0Playtest.Start()`, slot 2, `Temp/Blackwood/m0_playtest_report.txt`)**:
  `=== KẾT QUẢ (ollie): 12/12 OK, 0 Console errors`
  `PLAYTEST OLLIE FREED`
- **EditMode `run_tests` (`group_names: ["Blackwood.Tests"]`)**:
  `Total: 109, Passed: 109, Failed: 0, Skipped: 0 (ResultState: Passed, 2.47s)` (102 test cũ + 7 test mới `CoopNetTests`).
- **Unity Console sau khi dừng Play Mode (`read_console`, `types: ["error"]`)**: **0 lỗi**.
- **Font SDF (`git status --short Assets/BlackwoodManor/Fonts`)**: chỉ còn nguyên 3 file đã ở trạng thái `M` từ trước vòng N1 (`BeVietnamPro-SemiBold SDF.asset`, `NotoSerif-Bold SDF.asset`, `NotoSerif-Regular SDF.asset`); `BeVietnamPro-Regular SDF.asset` và `Assets/TextMesh Pro/**` sạch hoàn toàn.

### 4. Giới hạn còn lại của cổng tự động (vướng đặc tả `.meta` trong `N1_gate.json`)

- Mọi tiêu chí kỹ thuật, chức năng, ảnh, log, test và không chạm vùng cấm đều đã đạt **24/25**.
- Mục duy nhất báo FAIL ở cổng là `Assets/BlackwoodManor/Editor/BlackwoodNetBuilder.cs.meta` vì `Docs/Blackwood/Orchestration/N1_gate.json` liệt kê đích danh `"Assets/BlackwoodManor/Editor/BlackwoodNetBuilder.cs"` mà thiếu `"Assets/BlackwoodManor/Editor/BlackwoodNetBuilder.cs.meta"` (trong khi Unity bắt buộc tạo file `.meta` đi kèm mọi file `.cs` mới trong `Assets/`). Tuân thủ kỷ luật không tự sửa `N1_gate.json` (được bảo vệ hash) và không xoá gian lận file `.meta` của Unity; đề nghị người điều phối bổ sung mẫu `BlackwoodNetBuilder.cs.meta` vào `N1_gate.json` (hoặc ghi nhận miễn trừ khi chấm).

### 5. Kết quả cổng sau khi sửa

```text
GATE N1: FAIL  (24/25 mục đạt, 09:11:34)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/N1_gate.json
  [PASS] không chạm vùng cấm
  [FAIL] chỉ đổi file trong phạm vi vòng  → Assets/BlackwoodManor/Editor/BlackwoodNetBuilder.cs.meta
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Net/*
  [PASS] có thay đổi: Packages/manifest.json
  [PASS] có thay đổi: Assets/BlackwoodManor/Editor/BlackwoodNetBuilder.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Scenes/BW_Main.unity
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/N1_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] ảnh Temp/Blackwood/n1/*.png ≥ 4
  [PASS] ảnh chụp mới trong vòng: n1_lobby.png
  [PASS] ảnh chụp mới trong vòng: n1_host_sees_client.png
  [PASS] ảnh chụp mới trong vòng: n1_client_sees_host.png
  [PASS] ảnh chụp mới trong vòng: n1_disconnect.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/N1_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: NET TWO PLAYERS CONNECTED
  [PASS] báo cáo có mục/chữ: PLAYTEST OLLIE FREED
  [PASS] báo cáo có mục/chữ: netcode
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```

### 6. Xác minh bổ sung (phiên tiếp nối — xác nhận bị chặn bởi đặc tả `N1_gate.json`)

- **Bản chấm `Docs/Blackwood/Orchestration/N1_review.md`**: chưa tồn tại trong repo (không có mục "Lỗi cần sửa").
- **Trạng thái Unity Editor & kiểm thử**:
  - Editor đang ở Edit Mode (`manage_editor stop`: `Already stopped`), không sửa thêm scene/asset/code nào.
  - Unity Console (`read_console`, `types: ["error"]`): **0 lỗi**.
  - EditMode `run_tests` (`group_names: ["Blackwood.Tests"]`): **Total: 109, Passed: 109, Failed: 0, Skipped: 0 (2.54s)**.
  - Font SDF (`git status --short Assets/BlackwoodManor/Fonts`): giữ nguyên đúng 3 file đã `M` từ trước snapshot N1 (`BeVietnamPro-SemiBold SDF.asset`, `NotoSerif-Bold SDF.asset`, `NotoSerif-Regular SDF.asset`), không phát sinh file mới.
- **Nguyên nhân chặn duy nhất không thể vượt qua hợp lệ từ phía người thực hiện**:
  - `Docs/Blackwood/Orchestration/N1_gate.json:14` chỉ cho phép khớp chính xác `"Assets/BlackwoodManor/Editor/BlackwoodNetBuilder.cs"` (không có `.meta` hay hậu tố `*`), trong khi dòng 41 (`must_change`) bắt buộc tạo mới file này và Unity tự động tạo file đi kèm `Assets/BlackwoodManor/Editor/BlackwoodNetBuilder.cs.meta`.
  - Cả `Docs/Blackwood/Orchestration/N1_gate.json` lẫn `Tools/Orchestration/orch_gate.py` đều bị khóa SHA-1 trong `Temp/Blackwood/orch_baseline/N1_snap.json` (và người thực hiện không được phép sửa cổng/snapshot hay xóa `.meta` phá hỏng asset Unity).
  - Cần người điều phối (Codex/Opus) bổ sung `"Assets/BlackwoodManor/Editor/BlackwoodNetBuilder.cs.meta"` (hoặc `"Assets/BlackwoodManor/Editor/BlackwoodNetBuilder.cs*"`) vào `allowed` của `N1_gate.json` và cập nhật lại hash guard của snapshot (hoặc chấp nhận miễn trừ cho file `.meta` này).

```text
GATE N1: FAIL  (24/25 mục đạt, 09:16:58)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/N1_gate.json
  [PASS] không chạm vùng cấm
  [FAIL] chỉ đổi file trong phạm vi vòng  → Assets/BlackwoodManor/Editor/BlackwoodNetBuilder.cs.meta
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Net/*
  [PASS] có thay đổi: Packages/manifest.json
  [PASS] có thay đổi: Assets/BlackwoodManor/Editor/BlackwoodNetBuilder.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Scenes/BW_Main.unity
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/N1_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] ảnh Temp/Blackwood/n1/*.png ≥ 4
  [PASS] ảnh chụp mới trong vòng: n1_lobby.png
  [PASS] ảnh chụp mới trong vòng: n1_host_sees_client.png
  [PASS] ảnh chụp mới trong vòng: n1_client_sees_host.png
  [PASS] ảnh chụp mới trong vòng: n1_disconnect.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/N1_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: NET TWO PLAYERS CONNECTED
  [PASS] báo cáo có mục/chữ: PLAYTEST OLLIE FREED
  [PASS] báo cáo có mục/chữ: netcode
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```


### 7. Xác minh lại ở phiên fix tiếp theo (vẫn bị chặn bởi đặc tả `N1_gate.json`)

- **Bản chấm `Docs/Blackwood/Orchestration/N1_review.md`**: không tồn tại (không có mục "Lỗi cần sửa").
- **Tình trạng Unity & kiểm thử xác nhận lại**:
  - `manage_editor stop`: `Already stopped (not in play mode)`.
  - `read_console` (`types: ["error"]`): **0 lỗi**.
  - EditMode `run_tests` (`group_names: ["Blackwood.Tests"]`): **Total: 109, Passed: 109, Failed: 0, Skipped: 0 (2.54s)**.
  - Font SDF (`git status --short Assets/BlackwoodManor/Fonts "Assets/TextMesh Pro"`): giữ nguyên đúng 3 file đã ở trạng thái `M` từ trước vòng N1 (`BeVietnamPro-SemiBold SDF.asset`, `NotoSerif-Bold SDF.asset`, `NotoSerif-Regular SDF.asset`); không phát sinh thay đổi font mới.
  - Không thay đổi thêm code/scene/ảnh nên 4 ảnh trong `Temp/Blackwood/n1/` giữ nguyên như mục 2.
- **Lý do bị chặn (không thể tự sửa hợp lệ ở phía Executor)**:
  - Hai file `Tools/ML/kaggle/rl_kaggle.py` và `Tools/ML/kaggle/yolo_kaggle.py` từng xuất hiện trong `Temp/Blackwood/orch_baseline/N1_gate.txt` (09:18:39) đã được commit ở commit `35a5ab3` nên không còn bị cổng gắn cờ.
  - Mục FAIL duy nhất còn lại là `Assets/BlackwoodManor/Editor/BlackwoodNetBuilder.cs.meta` do `Docs/Blackwood/Orchestration/N1_gate.json:14` chỉ cho phép khớp chính xác `"Assets/BlackwoodManor/Editor/BlackwoodNetBuilder.cs"` mà thiếu file `.meta` bắt buộc của Unity đi kèm mọi script mới trong `Assets/`, trong khi `N1_gate.json` và `orch_gate.py` bị khóa SHA-1 trong `N1_snap.json` (Executor không được sửa cấu hình cổng/snapshot hay xóa `.meta` làm hỏng asset Unity).
  - Cần người điều phối thêm `"Assets/BlackwoodManor/Editor/BlackwoodNetBuilder.cs.meta"` (hoặc `"Assets/BlackwoodManor/Editor/BlackwoodNetBuilder.cs*"`) vào `allowed` của `N1_gate.json` và cập nhật lại guard hash trong `N1_snap.json` (hoặc miễn trừ).

```text
GATE N1: FAIL  (24/25 mục đạt, 09:20:50)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/N1_gate.json
  [PASS] không chạm vùng cấm
  [FAIL] chỉ đổi file trong phạm vi vòng  → Assets/BlackwoodManor/Editor/BlackwoodNetBuilder.cs.meta
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Net/*
  [PASS] có thay đổi: Packages/manifest.json
  [PASS] có thay đổi: Assets/BlackwoodManor/Editor/BlackwoodNetBuilder.cs
  [PASS] có thay đổi: Assets/BlackwoodManor/Scenes/BW_Main.unity
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/N1_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] ảnh Temp/Blackwood/n1/*.png ≥ 4
  [PASS] ảnh chụp mới trong vòng: n1_lobby.png
  [PASS] ảnh chụp mới trong vòng: n1_host_sees_client.png
  [PASS] ảnh chụp mới trong vòng: n1_client_sees_host.png
  [PASS] ảnh chụp mới trong vòng: n1_disconnect.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/N1_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: NET TWO PLAYERS CONNECTED
  [PASS] báo cáo có mục/chữ: PLAYTEST OLLIE FREED
  [PASS] báo cáo có mục/chữ: netcode
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```
