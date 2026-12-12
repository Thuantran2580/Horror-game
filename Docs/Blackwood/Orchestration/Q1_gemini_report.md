# Q1 — Sửa lỗi tồn đọng và kiểm thử hồi quy

Người làm: Codex GPT‑6.

## Việc đã làm theo từng mục của kế hoạch

1. Đối chiếu audit S4 với mã hiện tại và bản chấm N2, N3, M1, A1, RL2, YL2. Bảng dưới ghi riêng kết quả sửa mã và phần kiểm thử còn thiếu.
2. Sửa đường nạp cảnh khi rời phiên, ghi và đọc save, chốt quyền và trạng thái cho tương tác/hồi sinh, lời nhắc đèn pin, âm thanh headless, cập nhật trạng thái cửa và nhịp gửi snapshot. Cả hai vai dùng điểm hồi sinh ban đầu của co-op. Máy chủ chỉ bỏ trạng thái bị hạ sau khi nhận ACK đúng số thứ tự và thấy proxy cách điểm hồi sinh được gán tối đa 0,5 m.
3. Thêm ca EditMode trong `CoopNetTests.cs` và `StoryCampaignBTests.cs`. Điểm hồi sinh dùng cùng hàm thuần với điểm vào ván, đã có test kiểm khoảng cách 2,2 m và hướng nhìn.
4. Nạp save cũ thật từ nút **Tải trò chơi** trong Editor, chọn ô 3 (slot 2). Lượt Docker kiểm được khởi động và trạng thái cổng UDP của image có sẵn. Kết quả build và các tình huống mạng ở mục Kiểm thử.
5. Compose có healthcheck tiến trình và cổng UDP, giới hạn mỗi tệp log 10 MB và giữ tối đa ba tệp. Thêm `BW_OLLAMA_ENABLED=0` để dùng lời thoại có sẵn ngay và ghi một dòng khi khởi động. Khi Ollama được bật nhưng yêu cầu thất bại hoặc hết hạn, trò chuyện dùng lời thoại có sẵn và ghi một dòng cho lần lỗi đầu tiên. Đã bổ sung mục **Sự cố thường gặp** trong Docker README.
6. Kiểm GUID của scene và prefab đang dùng, đối chiếu baseline Git, thống kê dung lượng build. Chưa có cặp build sạch trước/sau cho PC và Android để đo shader stripping. Các ứng viên mã cũ trong audit còn tham chiếu hoặc chưa thể loại trừ tham chiếu asset và builder.
7. Xem đánh giá vận hành và nợ còn lại ở cuối báo cáo. Đã cập nhật changelog và hướng dẫn chơi Q1.

Đường dẫn `Scripts/`, `Tests/`, `Editor/` dưới đây tính từ `Assets/BlackwoodManor/`. ĐÃ SỬA ghi nhận thay đổi trong mã. Kiểm thử tích hợp được nêu riêng theo từng dòng.

| Mã | File:dòng và mục rà soát | Trạng thái | Bằng chứng |
|---|---|---|---|
| Q1-01 | `Scripts/UI/LoadingScreen.cs:23–94`. N2 và YL2 ghi lỗi khi rời/chuyển cảnh. | ĐÃ SỬA | Kiểm tra scene có thể nạp và operation rỗng, dọn màn tải khi lỗi hoặc hủy đối tượng. Save cũ qua đường nạp cảnh thật. Chưa tái hiện lỗi rời phiên Netcode ở N2/YL2 để xác định cùng gốc. |
| Q1-02 | `Scripts/Story/StoryLoopModel.cs:103`, `M0SliceController.cs:308,1303`. Hạn trấn an theo đồng hồ cũ. | ĐÃ SỬA | Save mới lưu mốc đồng hồ. Snapshot và nạp file cùng tính lại thời gian còn lại. Save cũ thiếu mốc cấp lại thời lượng trấn an chuẩn cho linh hồn ở mức Nhận ra trong ban đêm nếu save còn ghi hạn của lượt đã tiêu. Lượt nạp v1 qua slot 2 xác nhận Ollie có 30 giây và số lượt vẫn là 0. |
| Q1-03 | `Scripts/Net/CoopSessionManager.cs:432–477`. N2 ghi đầy hàng đợi nhận. | ĐÃ SỬA | Gom các yêu cầu gửi trong cùng khoảng 0,1 giây, giữ nhịp cập nhật đều 1 giây khi ổn định. Có log số lượt và byte JSON UTF‑8 trong bản debug/dedicated. Chưa xác định snapshot là nguồn duy nhất của lỗi hàng đợi. |
| Q1-04 | `Scripts/Net/NetStorySync.cs:73–83`. Phạt giờ khi hai người lần lượt bị bắt. | HOÃN (kế hoạch chưa chốt quy tắc khác) | Luồng hiện hành áp hai giờ đồng hồ chung cho từng lần bắt. Hướng dẫn chơi ghi rõ hành vi này. Chưa đổi mức/phạm vi phạt. |
| Q1-05 | `Scripts/Interaction/StoryTrigger.cs:31–43`. Trigger có thể đổi cờ ở replica hoặc ngoài Playing. | ĐÃ SỬA | Chốt trước khi đổi cờ và stage. Nhánh bản B vẫn giữ phần tiến độ trước chốt khóa cửa. |
| Q1-06 | `Scripts/AI/HousekeeperAI.cs:263`. N2 ghi đứng yên khi lệch NavMesh. | HOÃN (P2, cần tái hiện trong ván mới) | Container cũ có cảnh báo tạo agent lúc khởi tạo. Log đó chưa cho biết có kẹt trong ván. |
| Q1-07 | `Scripts/Net/CoopSessionManager.cs:527–639`. N1 ghi CLI thử nằm trong Player. | HOÃN (P2, CLI còn là điểm vào của chuỗi kiểm thử) | Rà các tham số tự host/join/thoát. |
| Q1-08 | `Scripts/Items/RecorderItem.cs:44–74`, `Scripts/Inventory/HotbarInventory.cs:521`. Listener gọi lặp khi chết. | HOÃN (P2, cần đo tác dụng lên thiết bị) | Hai điểm đăng ký có gỡ listener, chưa có lỗi tiến trình tương ứng. |
| Q1-09 | `Editor/BlackwoodBuildTools.cs:22–75`, cache ML‑Agents và AI Inference. Trùng Protobuf trên cache sạch. | HOÃN (cần dựng từ cache sạch, giới hạn dung lượng và quy định giữ package) | Rà cache thấy hai bản `Google.Protobuf_Packed.dll`, bản AI Inference dưới thư mục Editor. Bản vá cache từng làm ở RL1 chưa được xác nhận tái lập ở bản sạch. |
| Q1-10 | `Scripts/AI/RL/RunnerBot.cs:378,436,449`, `PeakeAgent.cs:165–198`. Tập arena lỗi vị trí. | ĐÃ CÓ TỪ TRƯỚC | RL1b đã thêm thử lại NavMesh theo tầng và chặn tập treo. Trường hợp mọi điểm thử đều hỏng vẫn là nợ huấn luyện P2. |
| Q1-11 | `Scripts/Debug/YoloDataCapture.cs:312–328`, `Tools/ML/yolo/out/dataset_stats.json`. Nhãn cửa mép và chia mẫu wisp. | HOÃN (P2, sửa bộ dữ liệu cần sinh và đánh giá lại mẫu) | YL2 cũng ghi nhận một số nhận diện sai ở mép và một nhóm đêm hạn chế. |
| Q1-12 | `Scripts/Narrative/EndingDirector.cs:202`, `Scripts/Sequences/EndingCutscenes.cs:284`. Chuỗi dự phòng bản dịch. | HOÃN (P2, cần kiểm hai kết thúc và hai ngôn ngữ) | Bản chấm R8 ghi các khóa chính có trong bảng chữ. |
| Q1-13 | `Scripts/Core/SaveSystem.cs:34–69`, `GameManager.cs:138–142`. Ghi đè save trực tiếp. | ĐÃ SỬA | Tệp tạm duy nhất cùng thư mục, xả dữ liệu trước khi đổi tên/thay thế. Test ghi mới, lỗi trong bước ghi giữ file cũ, sau đó ghi đè thành công. Toast lưu chỉ hiện khi ghi thành công. |
| Q1-14 | `Scripts/Core/SaveSystem.cs:75–84`, `SaveData.cs:47–65`, `Scripts/Story/StoryLoopModel.cs:74–100`, `M0SliceController.cs:1298`. JSON truyện hỏng hoặc cũ. | ĐÃ SỬA | Kiểm JSON lồng và từng khóa linh hồn bắt buộc theo cấu hình trước khi nạp và khôi phục. Bản B chỉ có Ollie bị từ chối tại đường đọc slot 2. Ca cũ đủ Ollie và Toby vẫn hợp lệ. |
| Q1-15 | `Scripts/Net/NetStorySync.cs:97–162`, `CoopRules.cs:104`. Hồi sinh cùng điểm hoặc xác nhận sớm. | ĐÃ SỬA | Vai do server gán, mục tiêu cách 2,2 m; yêu cầu cần Playing. Máy chủ kiểm ACK đúng số thứ tự và vị trí proxy. Hai proxy đã hồi sinh cách nhau 2,2 m trong lượt Host + Player 2. Ảnh và log ở mục sửa cuối. |
| Q1-16 | `Scripts/AI/HousekeeperAI.cs:519–526,625–651`, `Scripts/Net/NetPlayerProxy.Peake.cs:80–92`. Nhắc rọi đèn sai máy. | ĐÃ SỬA | Trong Hunt, server gửi RPC tới owner đang bị săn và đang bật đèn. Giữ giới hạn hai lời nhắc theo PlayerPrefs của máy nhận. Chưa kiểm bằng hai máy. |
| Q1-17 | `Scripts/Net/CoopSessionManager.cs:291–326,390–424`, `NetStorySync.cs:40–46`. Thiếu singleton khi vào và lặp chờ shutdown. | ĐÃ SỬA | Kiểm manager/truyện/menu, dừng chờ shutdown server sau 10 giây và thoát lỗi để Docker khởi động lại. |
| Q1-18 | `Scripts/Net/CoopSessionManager.cs:432–477`. Kích cỡ snapshot tăng. | ĐÃ SỬA | Đếm đúng số lượt gửi tới từng owner và kích thước UTF‑8 trước khi gửi. Dữ liệu nội dung đầy đủ vẫn dùng để đồng bộ. Chưa đo tải giữa ván bản Q1 với hai client. |
| Q1-23 | `Scripts/Net/NetPlayerProxy.Gameplay.cs:37–47`, `NetPlayerProxy.Peake.cs:62–72`, `NetStorySync.cs:64–70,98–144`. N2 ghi thiếu chốt server Playing. | ĐÃ SỬA | Interact, tiếng động, xác nhận giải thoát và hồi sinh kiểm vai, spawn và Playing tại server. Test 4 tổ hợp hợp lệ và bị từ chối. N2 đã có chốt Playing cho Interact. |
| Q1-24 | `Scripts/AI/HousekeeperAI.cs:620–623,942,1003,1025`; `ViewModelRoot.cs:49–81`. N3 còn tiếng Peake và dựng tay cục bộ trên headless. | ĐÃ SỬA | Chặn các lệnh phát clip và dựng viewmodel tại nguồn. Giữ xử lý tín hiệu tiếng động để AI săn. |
| Q1-25 | `Scripts/Net/ServerBootstrap.cs:30–57`. N3 ghi `Built-in Resource Error`. | HOÃN (chưa truy được component) | Đã tái hiện lỗi trên image cũ, log không có stack gắn component. Chặn thêm viewmodel cục bộ là thay đổi riêng có thể kiểm bằng mã. |
| Q1-26 | `Scripts/Interaction/DoorInteractable.cs:98–201`. N3 ghi trạng thái cửa dở khi thiếu AudioSource. | ĐÃ SỬA | N3 có chốt null. Q1 đồng bộ khóa, vật cản, góc mở và trạng thái mạng trước âm thanh, dùng finally khi truyền sang cánh đôi. |
| Q1-27 | `Scripts/Net/NetPlayerProxy.Gameplay.cs:106–143`. Phiếu ngủ và yêu cầu N2/N3 kiểm trên dedicated. | ĐÃ SỬA | Mỗi proxy giữ một phiếu. Cùng giường, còn trong tầm, đủ hai vai đang chơi. Phiếu hết hiệu lực khi ra xa, đổi ngày/đêm, bị hạ hoặc đang trốn. Có test quy tắc; chưa đủ bằng chứng luồng tương tác hai client. |
| Q1-28 | `Scripts/Net/CoopSessionManager.cs:238–254,327–348`. Phiên cũ nhận khách khi còn người xem màn kết. | ĐÃ CÓ TỪ TRƯỚC | N3 chặn nhận khách khi phiên đã vào ván và chờ client cuối rời màn kết. |
| Q1-29 | `N3_review.md:5–6,23`, `N2_review.md:43–46`. Windows vào thủ công, đèn đồng đội, Ollie, hồi sinh, ngủ và restart Docker. | HOÃN (thiếu lượt dedicated đủ hai client) | N2 có Host + Virtual Player; kiểm thử tích hợp Q1 chưa đủ. |
| Q1-30 | `Scripts/Puzzles/SafeKeypad.cs`, `Scripts/Inventory/HotbarInventory.cs:255`, `Scripts/Core/ModalUI.cs`. M1 ghi chữ báo mã sai, chuột trên thiết bị lai và vòng đóng modal. | HOÃN (P2, cần kiểm trên Android và thiết bị lai) | M1 có nút Đóng cho Sổ tay/Sơ đồ/két/bàn thờ. Thiết bị ADB chưa kết nối. |
| Q1-31 | `M1_review.md`, `A1_review.md`. Bàn phím ảo, đa điểm, FPS Android, hình F3 và nhập Q. | HOÃN (thiếu thiết bị và lượt đo tự nhiên) | Thử save trong Game View với HUD cảm ứng không đại diện cho bàn phím ảo hay FPS trên điện thoại. |
| Q1-32 | `Scripts/Story/ChildConversationUI.cs:43–108`, `ChildConversation.cs:48–57,146–156`. A1 ghi chữ cứng, Q có thể vào ô nhập, câu trả lời rơi khi Pause và giọng chưa tự nhiên. | HOÃN (chưa xác nhận trên bàn phím thật và chưa kiểm dịch Việt/Anh) | Giữ phạm vi sửa Q1 ở vận hành Ollama và lời thoại dự phòng. Lỗi chữ “va li” thuộc dữ liệu cũ. |
| Q1-33 | `Scripts/AI/HousekeeperAI.cs:397–456`, `Scripts/AI/RL/PeakeAgent.Navigation.cs`. RL2 ghi FSM giữ đích RL và đường đã kiểm khác đường thực. | ĐÃ CÓ TỪ TRƯỚC | Đã có `RestoreFsmDestination` và dùng đường kiểm được khi gán mục tiêu. |
| Q1-34 | `RL2_gemini_report.md:107`, `HousekeeperAI.cs:405–432`, `PeakeAgent.Navigation.cs:94–96`. Marker RL và chi phí CalculatePath. | HOÃN (mục hiệu năng cần profiler và lượt săn thật) | Không dùng cụm chữ trong kế hoạch làm bằng chứng playtest. Các nhãn F3 cũ và tên waypoint thô còn trong bảng debug. |
| Q1-35 | `Scripts/AI/Vision/YoloDetector.cs:103–116`, `YL2_review.md`. Tác dụng phụ hao pin, detector khóa sau lỗi, ms F3, khung nhận diện nhầm. | HOÃN (P2, cần giữ hành vi pin và đo riêng lỗi mô hình) | Giữ số đo chuẩn YL2 làm lịch sử. Các ảnh thử F3 bị khựng không dùng để suy ra chi phí thật. |
| Q1-36 | `Docker/docker-compose.yml`, `Scripts/Story/ChildConversation.cs`. Giám sát và chạy khi Ollama vắng. | ĐÃ SỬA | Thêm probe, giới hạn log và công tắc tắt Ollama. Image cũ đã lên được khi chỉ chạy game-server; kiểm thay đổi mã bằng build Q1. |
| Q1-37 | `N2_review.md`, `N3_review.md`, `M1_review.md`, `RL2_review.md`, `YL2_review.md`. Diff lẫn file vòng cũ, font và sai khác số đo trong báo cáo trước. | ĐÃ CÓ TỪ TRƯỚC | Đã lưu baseline Git Q1 và dùng cổng so với snapshot. Giữ ba font đã sửa trước Q1. Không quy số đo và ảnh cũ cho Q1. |

## Ảnh

- `Temp/Blackwood/q1/q1_save_compat.png` (1920 × 1080, đã mở). Góc nhìn Evelyn ở cạnh giường sọc trong phòng Nhà Hale, tường hoa văn xanh, bên trái là cửa sổ và dưới phải là tay cầm đèn pin. HUD cảm ứng hiện; bảng góc trên phải đọc được **NGÀY 1/2 · Chập tối**, Ollie **Đã giải thoát**, Toby một chấm tiến độ và túi 2/3. Mục tiêu yêu cầu xuống đoạn hầm sập tìm Toby.

## Kiểm thử

- Trước thay đổi, `run_tests` EditMode nhóm `Blackwood.Tests`: Passed **141**, Failed **0**. Kết quả cuối ghi dưới đây.
- Lượt Play ở Editor chọn đúng nút ô 3 từ danh sách tải, với save có từ trước Q1. Game vào Playing và giữ Evelyn, ngày 1, năm ID đã thu thập và tiến độ Ollie. Log `save-playtest.txt`:

  ```text
  Q1 SAVE COMPAT OK slot=2 day=1 Ollie=SanSangSieuThoat character=Evelyn collected=5 legacyClock=True resolution=1920x1080
  ```

- Docker bản có sẵn trước Q1 chạy riêng `game-server`, không cần chạy Ollama. Log có `SERVER READY port=7777` và có cả lỗi Built-in Resource. Nguyên văn `docker ps` qua Compose tại phút 10:

  ```text
  NAME                      IMAGE                          COMMAND                  SERVICE       CREATED          STATUS                    PORTS
  blackwood-game-server-1   blackwood/game-server:latest   "./BlackwoodServer.x…"   game-server   10 minutes ago   Up 10 minutes (healthy)   0.0.0.0:7777->7777/udp, [::]:7777->7777/udp
  ```

## Giới hạn / việc chưa làm

- Chưa xác nhận chuỗi Ollie, hồi sinh và hai phiếu ngủ qua Docker trên bản Q1. Chưa xác nhận mạng rớt giữa ván, kết nối lại và client về sảnh khi container restart trên bản Q1. Chưa có ba ảnh nghiệm thu bắt buộc. Lượt nạp save cũ đã chạy trong Editor.
- Chưa có lần dựng sạch trước/sau PC và Android để đo thời gian lọc shader. Không thay cấu hình URP và chưa xóa mã ứng viên khi chưa kiểm đủ tham chiếu. Không có thiết bị Android trong ADB.
- Chưa có kết quả chạy lâu nhiều ván Q1 đủ hai client, đo RSS sau mỗi lần về menu hoặc lưu bằng chứng Netcode queue trên bản mới.
- Không thay scene hoặc builder cảnh trong Q1 vì các bản sửa dùng đường runtime hiện có. Không khôi phục asset đã dọn.
- Tạm chuyển APK có sẵn sang thư mục tạm trên ổ C để Unity vượt hộp thoại dung lượng thấp trong lúc biên dịch và xác minh. Kết quả dọn môi trường ghi trong mục Kiểm thử cuối.

## Đánh giá khả năng vận hành

| Thành phần | Bằng chứng Q1 |
|---|---|
| Server | Compose kiểm được tiến trình và cổng UDP. Image baseline lên healthy, khoảng 197,5 MiB RAM ở sảnh chờ, còn ghi lỗi Built-in Resource, shader và kết nối tới Unity Analytics. Một lần chụp mẫu tài nguyên không thay cho soak test. |
| Client PC | Đã nạp tiến độ cũ trong Editor, ở Game View 1920 × 1080. Chưa có kết quả hai Windows Player được build và kiểm đầu cuối cùng revision Q1. |
| Android | Editor đang target Android nên ảnh nạp save có HUD cảm ứng. ADB không liệt kê thiết bị. Chưa đo FPS, RAM, thao tác đa điểm, bàn phím gốc và khôi phục sau ngắt mạng. |
| Chạy lâu | Container baseline giữ trạng thái healthy hơn 10 phút ở sảnh. Chưa đo xu hướng RAM/log khi vào và ra nhiều ván. |

## Nợ còn lại sau Q1

- Truy lỗi Built-in Resource đến component bằng log của build mới, tái thử vị trí Peake và đèn đồng đội, đo snapshot khi có hai client.
- Xác nhận quy tắc phạt giờ chung, xây lại PC/Android từ cache sạch và kiểm Protobuf; đo biến thể shader và thời gian build với hai lượt sạch tương đương.
- Nợ P2 từ audit gồm truy vấn mỗi khung và phân bổ GC (Q1-19), coroutine CLI và vòng đời proxy khi đổi cảnh (Q1-20), ngưỡng tương tác gắn cứng (Q1-21), đường dẫn báo cáo huấn luyện và chữ động (Q1-22), cùng các mục hoãn trong bảng trên.

### Thay đổi ngoài vòng tại thời điểm bắt đầu

| Quyết định | Nhóm từ `git status` |
|---|---|
| Nên commit theo vòng sở hữu khi đã đối chiếu | Các bản sửa đã có trong `BlackwoodContentSequences.cs`, `BlackwoodVegetationTidy.cs`, `GateLoopSequence.cs`, `JumpscareFX.cs`, `ModalUI.cs` và `AUTO_LOG.md`. `SaveData.cs` có phần khai báo cũ từ trước Q1, cần tách khi bàn giao. |
| Nên bỏ khỏi commit sản phẩm | Build, log/ảnh tạm, báo cáo benchmark hoặc đầu ra huấn luyện phát sinh, file máy cá nhân. Cần xác định đầu ra nào đã dùng cho báo cáo trước khi dọn. |
| Cần người dùng quyết | 2.071 mục xóa trước vòng, chủ yếu asset/.meta đã dọn SSD. Các sửa sẵn trên font, controller Peake, prefab vật phẩm, LightingData và các tệp chưa theo dõi. Danh sách trạng thái gốc ở `Temp/Blackwood/q1-status-before.txt`. |

### Tham chiếu bị thiếu do dọn asset

Đối chiếu GUID trong YAML của `BW_Main` và các phụ thuộc do AssetDatabase trả về, với GUID trong `.meta` đã xóa ở Git. Số dòng từng lần tham chiếu nằm trong `Temp/Blackwood/q1/missing-references.tsv`. Kết quả dưới đây là đối chiếu GUID của tài sản đã xóa, không bao gồm GUID vốn thiếu trước Git hoặc dữ liệu nhị phân.

Phát hiện **1783** tham chiếu tới **55** tài sản trong **8** nguồn: `BW_Housekeeper.prefab` (19), `BW_Crowbar.prefab` (17), `BW_FilmCamera.prefab` (14), `BW_NightVision.prefab` (19), `BW_Phone.prefab` (19), `BW_Recorder.prefab` (16), `BW_NetPlayerProxy.prefab` (6), `BW_Main.unity` (1673).

| Đường dẫn gốc trong Git | Lượt tham chiếu |
|---|---:|
| `Assets/BlackwoodManor/Models/Housekeeper/HK_Hair.asset` | 1 |
| `Assets/BlackwoodManor/Models/Housekeeper/HK_Shawl.asset` | 1 |
| `Assets/BlackwoodManor/Models/Housekeeper/HK_Skirt.asset` | 1 |
| `Assets/BlackwoodManor/Models/Player/PL_Alex_Body.asset` | 2 |
| `Assets/BlackwoodManor/Models/Player/PL_Alex_Head.asset` | 2 |
| `Assets/BlackwoodManor/Models/Player/PL_Glove_hand_left.asset` | 2 |
| `Assets/BlackwoodManor/Models/Player/PL_Glove_hand_right.asset` | 2 |
| `Assets/BlackwoodManor/Models/Player/PL_Sleeve_hand_left.asset` | 2 |
| `Assets/BlackwoodManor/Models/Player/PL_Sleeve_hand_right.asset` | 2 |
| `Assets/BlackwoodManor/Models/Props/BW_Backpack.fbx` | 16 |
| `Assets/BlackwoodManor/Models/Props/BW_Battery.fbx` | 48 |
| `Assets/BlackwoodManor/Models/Props/BW_BatteryAA.fbx` | 48 |
| `Assets/BlackwoodManor/Models/Props/BW_Bua.fbx` | 17 |
| `Assets/BlackwoodManor/Models/Props/BW_BupBe.fbx` | 17 |
| `Assets/BlackwoodManor/Models/Props/BW_CamPack.fbx` | 48 |
| `Assets/BlackwoodManor/Models/Props/BW_Camcorder.fbx` | 18 |
| `Assets/BlackwoodManor/Models/Props/BW_CandleStand.fbx` | 85 |
| `Assets/BlackwoodManor/Models/Props/BW_Cassette.fbx` | 32 |
| `Assets/BlackwoodManor/Models/Props/BW_ChumChiaKhoa.fbx` | 16 |
| `Assets/BlackwoodManor/Models/Props/BW_DongXuong.fbx` | 128 |
| `Assets/BlackwoodManor/Models/Props/BW_FilmRoll.fbx` | 16 |
| `Assets/BlackwoodManor/Models/Props/BW_GieMau.fbx` | 39 |
| `Assets/BlackwoodManor/Models/Props/BW_HaiTheu.fbx` | 17 |
| `Assets/BlackwoodManor/Models/Props/BW_KetSat.fbx` | 17 |
| `Assets/BlackwoodManor/Models/Props/BW_LongNguc.fbx` | 39 |
| `Assets/BlackwoodManor/Models/Props/BW_LordGhost.fbx` | 18 |
| `Assets/BlackwoodManor/Models/Props/BW_Luoc.fbx` | 17 |
| `Assets/BlackwoodManor/Models/Props/BW_MayAnh.fbx` | 14 |
| `Assets/BlackwoodManor/Models/Props/BW_MayGhiAm.fbx` | 16 |
| `Assets/BlackwoodManor/Models/Props/BW_MocTreo.fbx` | 128 |
| `Assets/BlackwoodManor/Models/Props/BW_NapHam.fbx` | 28 |
| `Assets/BlackwoodManor/Models/Props/BW_Nen.fbx` | 171 |
| `Assets/BlackwoodManor/Models/Props/BW_Newspaper.fbx` | 16 |
| `Assets/BlackwoodManor/Models/Props/BW_Phone.fbx` | 18 |
| `Assets/BlackwoodManor/Models/Props/BW_Plaque.fbx` | 128 |
| `Assets/BlackwoodManor/Models/Props/BW_Plaque_Eye.fbx` | 80 |
| `Assets/BlackwoodManor/Models/Props/BW_PowerBank.fbx` | 32 |
| `Assets/BlackwoodManor/Models/Props/BW_Relic.fbx` | 14 |
| `Assets/BlackwoodManor/Models/Props/BW_Sedan.fbx` | 2 |
| `Assets/BlackwoodManor/Models/Props/BW_Signpost.fbx` | 1 |
| `Assets/BlackwoodManor/Models/Props/BW_SoNguoi.fbx` | 192 |
| `Assets/BlackwoodManor/Models/Props/BW_VacMau.fbx` | 15 |
| `Assets/BlackwoodManor/Models/Props/BW_XaBeng.fbx` | 17 |
| `Assets/BlackwoodManor/Models/Props/BW_XacQuan.fbx` | 21 |
| `Assets/BlackwoodManor/Models/Props/BW_Xich.fbx` | 65 |
| `Assets/BlackwoodManor/Models/Props/BW_XuongDui.fbx` | 128 |
| `Assets/BlackwoodManor/Models/Props/Materials/M_BW_CamScreen.mat` | 1 |
| `Assets/BlackwoodManor/Models/Props/Materials/M_BW_Oak.mat` | 2 |
| `Assets/BlackwoodManor/Models/Props/Materials/M_BW_PhoneScreen.mat` | 1 |
| `Assets/BlackwoodManor/Models/Props/Materials/M_Bronze.mat` | 1 |
| `Assets/BlackwoodManor/Models/Props/Materials/M_ClothBeige.mat` | 1 |
| `Assets/BlackwoodManor/Models/Props/Materials/M_ClothRed.mat` | 1 |
| `Assets/BlackwoodManor/Models/Props/Materials/M_PaperOld.mat` | 1 |
| `Assets/BlackwoodManor/Models/Props/Materials/M_Rust.mat` | 9 |
| `Assets/BlackwoodManor/Models/Props/Materials/M_WoodDark.mat` | 29 |

## Bàn giao lượt sửa Q1

- **Bổ sung sau bản chấm 23:19.** Giữ snapshot Q1 và các bằng chứng đã có. Xác nhận rồi xử lý hai ca trong `Q1_review.md`: save bản B thiếu một linh hồn bắt buộc theo cấu hình và cánh cửa chưa chạy `Awake` lúc cánh liên kết đổi trạng thái. Kiểm ca hợp lệ vẫn nạp được và ca mở rồi đóng cánh sau lần kích hoạt đầu. Cập nhật Q1-02, Q1-14 theo kết quả thật và chụp lại ảnh hồi sinh nếu có thể để thấy cả chân nhân vật và sàn. Không dựng lại các bản lớn nếu lượt sửa không cần build. Ổ D còn dưới 1 GB khi bàn giao.
- Tiến trình điều phối cũ dừng khi Unity đang build Linux Server. Kiểm `Temp/Blackwood/q1/server-build-result.txt` và `Editor.log` trước khi thao tác với Editor. Nếu build còn tiến triển, chờ kết quả và dùng build đó nếu thành công.
- Ưu tiên xác minh co-op, hồi sinh, hai phiếu ngủ, ngắt/kết nối lại và khởi động lại server trên bản Q1 qua Docker. Chụp và mở đủ ba ảnh theo gate. Chỉ ghi dấu đạt khi đã kiểm đúng luồng chơi.
- Bốn file `Assets/Resources/PerformanceTestRun*.json` và `.meta` là đầu ra test phát sinh. Đối chiếu snapshot và log trước khi chuyển chúng khỏi `Assets/` vào thư mục bằng chứng tạm, giữ cả cặp `.meta`. Kiểm lại sau lượt test cuối.
- Lúc bàn giao, C và D mỗi ổ còn khoảng 1,3 GB. Kiểm dung lượng trước khi tạo thêm build hoặc image. Giữ các bản build và bản sao lưu sẵn có. Kiểm lại vị trí APK đã tạm chuyển như báo cáo nêu trên.

## Kết quả cổng

GATE_PENDING

## Sửa theo bản chấm

Lượt sửa căn cứ vào bảy dòng FAIL đã lưu trong `Temp/Blackwood/orch_baseline/Q1_gate.txt`. Workspace chưa có `Q1_review.md`. Bản Linux Server Q1 dựng xong với 0 lỗi build. Hai máy khách nghiệm thu là Editor chính và Multiplayer Play Mode Player 2 cùng mã nguồn Q1, dùng ô lưu 2.

- **Phạm vi file.** Bốn đầu ra `Assets/Resources/PerformanceTestRunInfo.json:1`, `Assets/Resources/PerformanceTestRunSettings.json:1` và hai tệp `.meta` tương ứng đã vắng mặt khi chạy lại gate đầu lượt sửa. Sau lượt EditMode cuối, cả bốn vẫn vắng mặt.
- **Q1 COOP REGRESSION OK.** Qua Docker, tại `Assets/BlackwoodManor/Scripts/Net/NetPlayerProxy.Gameplay.cs:106`, người thứ nhất bỏ phiếu ngủ và giờ vẫn là Sáng. Sau phiếu thứ hai, cả hai nhận Chập tối. Bà Peake bắt thật cả hai nhân vật. Hai máy gọi callback nút Hồi sinh, đi qua `Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs:99`. Cả hai proxy chuyển về `down=False` ở `(94.60, 10.60, -62.40)` và `(94.60, 10.60, -64.60)`, cách nhau **2,200 m**. Đến Ngày 2, thử các tương tác nhặt đồ, gọi tên, rắc đất, trao thuyền và trao bức vẽ qua RPC tương tác. Máy chủ ghi `NET OLLIE FREED BOTH (owners=2, day=2)` tại `Temp/Blackwood/q1/docker-q1-fix.log:247`, do `Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs:478` ghi. Harness chỉ dịch chuyển nhân vật tới tầm tương tác hoặc gần Peake để tái hiện nhanh.
- **Q1 RESILIENCE OK.** Chặn UDP của riêng một máy khách giữa ván qua relay loopback. Máy trở về menu, hết màn tải và hiện “Mất kết nối tới phòng co-op.” Mở lại relay, cả hai vào ván mới và Editor ghi `state=Playing slot=2 peers=2`. Chạy `docker restart blackwood-game-server-1` giữa ván mới. Editor trở về menu và hiện cùng thông báo sau khi màn tải tắt. Các đường xử lý tại `Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs:320` và `Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs:512`.
- **Số lượng, nội dung và độ mới của ảnh.** Đã mở cả ba ảnh mới. `Temp/Blackwood/q1/review3-before/q1_coop_respawn.png` lưu ảnh lượt Docker trước, với Alex đứng giữa khung hình đối diện Evelyn lúc Nửa đêm, với tay cầm đèn của Evelyn ở tiền cảnh. `Temp/Blackwood/q1/q1_server_restart.png` cho thấy menu chính với thông báo “Mất kết nối tới phòng co-op.” trên đầu màn hình. `Temp/Blackwood/q1/q1_docker_health.png` cho thấy Alex ở Nhà Hale trong phiên vừa kết nối lại, với HUD Ngày 1/2 · Sáng. Lệnh `docker compose ps` cùng phiên của healthcheck tại `Docker/docker-compose.yml:21` trả nguyên văn dưới đây.

```text
NAME                      IMAGE                          COMMAND                  SERVICE       CREATED          STATUS                    PORTS
blackwood-game-server-1   blackwood/game-server:latest   "./BlackwoodServer.x…"   game-server   20 minutes ago   Up 16 minutes (healthy)   0.0.0.0:7777->7777/udp, [::]:7777->7777/udp
```

- **Kiểm tra cuối.** Dừng Play và đóng Player 2. `run_tests` EditMode `Blackwood.Tests` đạt **159 Passed, 0 Failed, 0 Skipped**. Đã sao lưu trước khi Play và khôi phục PlayerPrefs Editor lẫn Windows, đối chiếu SHA-256 trùng bản sao. File lưu slot 2 cũng trùng bản sao. Kiểm tra SHA-256 các font SDF cho thấy trùng đầu lượt sửa, trong đó có ba font đã sửa sẵn. APK bản cũ còn ở thư mục giữ tạm trên ổ C.
- **Lỗi quan sát trong lượt chạy.** Bản Windows cũ thử ban đầu gây lỗi đọc bộ đệm Netcode với server Q1 tại `Temp/Blackwood/q1/docker-q1-fix.log:88`. Lượt nghiệm thu co-op sau đó dùng hai client Q1. Docker vẫn có một dòng `Built-in Resource Error` tại `Temp/Blackwood/q1/docker-q1-fix.log:76`. Console trong Play có ghi hàng đợi nhận đầy và một sự kiện tiến trình thoát. Kết quả Console cuối là lượt đọc riêng sau khi dừng Play.

- Sau khi dừng Play và trước lượt EditMode cuối, gọi `read_console` sau khi xóa Console và nhận **0 lỗi**. Lượt EditMode cuối có kết quả 159/159 trong `TestResults.xml` lúc 22:25:23. Sau lượt đó Unity hiện hộp thoại dung lượng thấp và lần đọc lại qua MCP hết thời gian chờ.

### Kết quả gate sau lượt sửa

```text
GATE Q1: PASS  (26/26 mục đạt, 22:30:23)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/Q1_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Docker/docker-compose.yml
  [PASS] có thay đổi: Docker/README.md
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/Q1_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] ảnh Temp/Blackwood/q1/*.png ≥ 3
  [PASS] ảnh chụp mới trong vòng: q1_coop_respawn.png
  [PASS] ảnh chụp mới trong vòng: q1_server_restart.png
  [PASS] ảnh chụp mới trong vòng: q1_docker_health.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/Q1_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: Q1 COOP REGRESSION OK
  [PASS] báo cáo có mục/chữ: Q1 RESILIENCE OK
  [PASS] báo cáo có mục/chữ: Q1 SAVE COMPAT OK
  [PASS] báo cáo có mục/chữ: healthy
  [PASS] báo cáo có mục/chữ: Q1-01
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: Đánh giá khả năng vận hành
  [PASS] báo cáo có mục/chữ: Nợ còn lại sau Q1
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```


## Sửa theo bản chấm

- **Lỗi tài nguyên Dedicated Server.** Trace có symbol tái hiện lỗi ở `Temp/Blackwood/q1/docker-review2-native-trace.log:221`. Unity Analytics gọi `DeviceInfoEvent.CollectExtraInfo` rồi `SupportsMotionVectors` trong bản headless. `Assets/BlackwoodManor/Editor/BlackwoodBuildTools.cs:22` tắt gửi số liệu và khởi tạo Analytics khi dựng Linux Server, rồi khôi phục giá trị trong Editor và trên đĩa. Bản dựng Q1 được gắn vào container Compose có sẵn để kiểm khởi động và restart. Hai lượt trong `Temp/Blackwood/q1/docker-review2.log:75` và `:152` đều có `SERVER READY port=7777`, không có lỗi Built-in Resource hoặc ngoại lệ. Log còn cảnh báo NavMesh ban đầu và hai cảnh báo shader của TMP như ở bản gốc.
- **Save cũ đang dùng lượt trấn an cuối.** `Assets/BlackwoodManor/Scripts/Story/StoryLoopModel.cs:97` cho đốm sáng ở trạng thái Nhận ra dùng lại cửa sổ trấn an chuẩn của lượt đã tiêu nếu save ban đêm còn ghi hạn cũ nhưng thiếu mốc đồng hồ. Save có mốc giữ đúng thời gian còn lại. Test tại `Assets/BlackwoodManor/Tests/Editor/StoryCampaignBTests.cs:706` kiểm hết hạn, trao di vật trong hạn và giữ nguyên 0 lượt. Trong lượt Play nạp mẫu save v1 bằng nút ô 3 (slot 2), Ollie có cửa sổ 30 giây ở Ngày 2 · Gần sáng. Tương tác wisp chuyển Ollie từ Nhận ra sang Cảm ơn, số lượt vẫn là 0. Harness chỉ đưa người chơi đến gần Ollie và gọi tương tác. Kết quả ở `Temp/Blackwood/q1/save-review2.txt:1`.
- **Khóa cửa đôi lệch trạng thái.** `Assets/BlackwoodManor/Scripts/Interaction/DoorInteractable.cs:159` đồng bộ khóa, vật cản và trạng thái mạng của cánh liên kết khi cánh đó đã ở góc đích, đồng thời giữ nguyên góc. Ca Play dựng hai cánh thử, gọi `Interact()` khi thiếu và khi có chìa, rồi đọc dữ liệu từ `Capture()`. Cả hai cánh mở và hết khóa, góc cánh đã mở giữ nguyên, hai mã cửa đều có trong danh sách lưu. Kết quả ở `Temp/Blackwood/q1/door-review2.txt:1`.

### Ảnh đã mở và kiểm tra

- `Temp/Blackwood/q1/q1_save_compat_last_calm.png` cho thấy đốm sáng xanh của Ollie cạnh bàn. HUD hiển thị Ngày 2/2 · Gần sáng, còn 0/3 lượt và vẫn hiện lời nhắc đặt con thuyền gỗ.
- `Temp/Blackwood/q1/q1_save_compat_last_calm_delivered.png` cho thấy thông báo Ollie đã nhận thuyền, lời cảm ơn và lời nhắc đặt bức vẽ. Tiến độ Ollie tăng từ hai chấm lên ba, số lượt vẫn là 0/3.

### Kiểm tra cuối

- Build Linux Server cuối có 0 lỗi. Container lên `healthy` trong `Temp/Blackwood/q1/docker-ps-review2-verified.txt:2` và ghi `SERVER READY` trong `Temp/Blackwood/q1/docker-review2-verified.log:75`. Log này có 0 dòng lỗi Built-in Resource, 0 ngoại lệ và vẫn có cảnh báo NavMesh/TMP lúc khởi động. SHA-256 của cả hai tệp cấu hình Analytics khớp bản trước build.
- Dòng FAIL phát sinh về phạm vi đã được xử lý ở `Assets/BlackwoodManor/Settings/URP/UniversalRenderPipelineGlobalSettings.asset:75`. Đã đối chiếu baseline và hoàn nguyên ba dòng Unity tự thêm khi đổi chế độ dựng. Bốn tệp đầu ra PerformanceTestRun vẫn vắng mặt sau lượt test cuối.
- Đã dừng Play. `run_tests` EditMode nhóm `Blackwood.Tests` đạt **159 Passed, 0 Failed, 0 Skipped**. `read_console` sau lượt test trả **0 lỗi**. Đã khôi phục bản sao `Assets/BlackwoodManor/Fonts/NotoSerif-Bold SDF.asset` Unity đã ghi lại. SHA-256 của bốn font SDF, PlayerPrefs Editor và file save slot 2 đều khớp bản trước lượt sửa.

### Kết quả gate cuối

```text
GATE Q1: PASS  (26/26 mục đạt, 22:54:35)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/Q1_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Docker/docker-compose.yml
  [PASS] có thay đổi: Docker/README.md
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/Q1_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] ảnh Temp/Blackwood/q1/*.png ≥ 3
  [PASS] ảnh chụp mới trong vòng: q1_coop_respawn.png
  [PASS] ảnh chụp mới trong vòng: q1_server_restart.png
  [PASS] ảnh chụp mới trong vòng: q1_docker_health.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/Q1_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: Q1 COOP REGRESSION OK
  [PASS] báo cáo có mục/chữ: Q1 RESILIENCE OK
  [PASS] báo cáo có mục/chữ: Q1 SAVE COMPAT OK
  [PASS] báo cáo có mục/chữ: healthy
  [PASS] báo cáo có mục/chữ: Q1-01
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: Đánh giá khả năng vận hành
  [PASS] báo cáo có mục/chữ: Nợ còn lại sau Q1
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```

## Sửa theo bản chấm

- **Hồi sinh co-op.** `Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs:139` chỉ ghi nhận ACK đúng số thứ tự của lượt đang chờ. Tại `Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs:146`, server giữ trạng thái bị hạ đến khi có ACK và proxy vào bán kính 0,5 m quanh điểm hồi sinh theo vai. Server gửi lại yêu cầu sau 2 giây nếu còn thiếu một điều kiện (`NetStorySync.cs:113`).
- **Thứ tự đồng bộ.** Ca Play dùng harness để đổi thứ tự tín hiệu trên proxy của Host và gọi các hàm xác nhận thật. ACK cũ bị bỏ qua. ACK đúng khi proxy còn cách điểm đích 3 m giữ trạng thái bị hạ. Tọa độ đến trước ACK cũng giữ trạng thái bị hạ. Server hoàn tất hồi sinh khi đủ hai tín hiệu. Kết quả tại `Temp/Blackwood/q1/respawn-review3-order.txt:1`.
- **Hai người hồi sinh.** Lượt Host + Multiplayer Play Mode Player 2 dùng slot 2. Harness gọi đường xử lý bị bắt, đặt hai nhân vật ở sân rồi gọi callback của nút **Hồi sinh** trên từng máy. Cả hai proxy hết trạng thái bị hạ tại `(94.600, 10.600, -62.400)` và `(94.600, 10.600, -64.600)`, cách nhau 2,200 m. Kết quả tại `Temp/Blackwood/q1/respawn-review3-positions.txt:1`. Lượt này kiểm thay đổi cuối trong Editor và dùng log từ lượt trước cho các mục Docker.
- **Ảnh chụp lại.** Đã mở `Temp/Blackwood/q1/q1_coop_respawn.png`. Alex đứng chính diện trước Evelyn trong Nhà Hale, tay cầm đèn ở tiền cảnh và HUD ghi **Ngày 1/2 · Sáng**. Thanh đồ che một phần chân Alex. Khoảng cách 2,2 m lấy từ vị trí hai proxy trên server.
- **Kiểm tra cuối.** Hai Editor đã dừng Play. `run_tests` EditMode nhóm `Blackwood.Tests` đạt **159 Passed, 0 Failed, 0 Skipped**. `read_console` ở Editor chính trả **0 lỗi** sau lượt test. Player 2 ghi bốn dòng lỗi công cụ Editor về AssetDatabase chỉ đọc, kiểu asset shader và đường dẫn scene rỗng. Sau khi ghi nhận và xóa Console, lượt đọc lại trả 0 lỗi.
- **Khôi phục.** Đã nạp lại PlayerPrefs Editor. SHA-256 của bản xuất registry sau phục hồi, save slot 2 và bốn font SDF đều khớp bản sao đầu lượt. Ba thư mục build tạm chuyển để giải phóng dung lượng đã trở về `Builds/`.

### Kết quả gate cuối

```text
GATE Q1: PASS  (26/26 mục đạt, 23:16:24)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/Q1_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Docker/docker-compose.yml
  [PASS] có thay đổi: Docker/README.md
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/Q1_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] ảnh Temp/Blackwood/q1/*.png ≥ 3
  [PASS] ảnh chụp mới trong vòng: q1_coop_respawn.png
  [PASS] ảnh chụp mới trong vòng: q1_server_restart.png
  [PASS] ảnh chụp mới trong vòng: q1_docker_health.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/Q1_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: Q1 COOP REGRESSION OK
  [PASS] báo cáo có mục/chữ: Q1 RESILIENCE OK
  [PASS] báo cáo có mục/chữ: Q1 SAVE COMPAT OK
  [PASS] báo cáo có mục/chữ: healthy
  [PASS] báo cáo có mục/chữ: Q1-01
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: Đánh giá khả năng vận hành
  [PASS] báo cáo có mục/chữ: Nợ còn lại sau Q1
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```

## Sửa theo bản chấm

- **Save thiếu linh hồn.** `Assets/BlackwoodManor/Scripts/Story/StoryLoopModel.cs:89` yêu cầu từng khóa bắt buộc từ cấu hình chiến dịch trước khi trả về trạng thái. `Assets/BlackwoodManor/Scripts/Core/SaveData.cs:47` và `Assets/BlackwoodManor/Scripts/Core/SaveSystem.cs:75` áp kiểm tra này ngay khi đọc ô lưu. `Assets/BlackwoodManor/Scripts/UI/MainMenuController.cs:547` chỉ chuyển cảnh khi đọc được save hợp lệ. `Assets/BlackwoodManor/Scripts/Story/M0SliceController.cs:1298` kiểm lại trước khi khôi phục trạng thái truyện. Trong scene BW_Main, `ReadSlot(2)` trả về null khi mẫu chỉ còn Ollie. Bản lưu cũ đủ hai khóa đã vào game qua nút **Tải trò chơi**, ô 3, giữ Ollie ở mức Sẵn sàng siêu thoát và Toby ở mức Lạc lối. Ba ca hồi quy mới nằm ở `Assets/BlackwoodManor/Tests/Editor/StoryCampaignBTests.cs:740`.
- **Cánh liên kết chưa chạy Awake.** `Assets/BlackwoodManor/Scripts/Interaction/DoorInteractable.cs:57` ghi góc đóng và khởi tạo bản lề trước khi áp góc mở đã nhận. `Assets/BlackwoodManor/Scripts/Interaction/DoorInteractable.cs:212` giữ nguyên góc gốc cho tới lúc bản lề sẵn sàng. Ca Play dùng cánh thử có góc đóng 17°, mở từ cánh liên kết trước khi kích hoạt, rồi đóng qua tương tác của cánh chính. Cả góc mở và góc đóng sau cùng đều sai lệch 0,000° so với góc dự kiến. Kết quả Play ở `Temp/Blackwood/q1/review4-runtime.txt:1`.
- **Ảnh đã mở.** `Temp/Blackwood/q1/q1_door_deferred_open.png` cho thấy hai cánh cam và xanh đã xoay sang hai bên, tạo khoảng trống trên sàn xám. `Temp/Blackwood/q1/q1_door_deferred_closed.png` cho thấy hai cánh xoay về giữa, cánh cam nghiêng theo góc đóng gốc. Đây là hai cánh dựng riêng trong Play. Ảnh hồi sinh là bằng chứng của lượt trước và vẫn che một phần chân.
- **Kiểm tra cuối.** Đã dừng Play. `run_tests` EditMode nhóm `Blackwood.Tests` đạt **162 Passed, 0 Failed, 0 Skipped**. `read_console` trả **0 lỗi** trong lượt Play và sau EditMode. PlayerPrefs Editor đã khôi phục. SHA-256 của PlayerPrefs, save slot 2 và năm font SDF đã đối chiếu đều khớp bản sao đầu lượt.
- **Dung lượng ổ đĩa.** Unity hiện hộp thoại khi ổ D còn dưới 1 GB. Đã chuyển tạm các build có sẵn để chạy kiểm thử. Đường dẫn cũ của Windows, RLArena, RLArenaLinux, Server và `Library/PlayerDataCache` hiện truy cập qua junction NTFS, với dữ liệu chuyển tạm ở ổ C. Bản sao `data.unity3d` lớn của Windows khớp SHA-256. Lớp phê duyệt lệnh tự động chặn việc xóa bản trùng đã đối chiếu trên ổ D, nên bố trí lưu trữ vật lý còn khác đầu lượt. Chưa chạy lại các bản dựng.

### Kết quả gate cuối

```text
GATE Q1: PASS  (26/26 mục đạt, 23:36:14)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/Q1_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Docker/docker-compose.yml
  [PASS] có thay đổi: Docker/README.md
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/Q1_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] ảnh Temp/Blackwood/q1/*.png ≥ 3
  [PASS] ảnh chụp mới trong vòng: q1_coop_respawn.png
  [PASS] ảnh chụp mới trong vòng: q1_server_restart.png
  [PASS] ảnh chụp mới trong vòng: q1_docker_health.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/Q1_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: Q1 COOP REGRESSION OK
  [PASS] báo cáo có mục/chữ: Q1 RESILIENCE OK
  [PASS] báo cáo có mục/chữ: Q1 SAVE COMPAT OK
  [PASS] báo cáo có mục/chữ: healthy
  [PASS] báo cáo có mục/chữ: Q1-01
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: Đánh giá khả năng vận hành
  [PASS] báo cáo có mục/chữ: Nợ còn lại sau Q1
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```

## Sửa theo bản chấm

- **Hồi sinh co-op.** `Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs:95` khóa điều khiển bằng modal sau khi chạy các callback của jumpscare. `NetStorySync.cs:124` đặt người chơi tại giường rồi gửi vị trí và ACK. `NetStorySync.cs:151` chỉ nhận xác nhận từ máy chủ cho đúng lượt. `NetStorySync.cs:159` chỉ bỏ trạng thái bị hạ và gửi xác nhận khi ACK hợp lệ và proxy đã vào bán kính 0,5 m. `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs:524` tách đặt vị trí khỏi hoàn tất hồi sinh ở dòng 537. Việc hoàn tất mới đóng màn chết, trả điều khiển và phát sự kiện hồi sinh.
- **Ca Play Host + Player 2, ô lưu 2.** Harness giữ bước kiểm tra đến đích của máy chủ để quan sát trạng thái sau khi cả hai người bấm Hồi sinh. Hai máy đều có modal mở và điều khiển tắt trong khi chờ. Đã nhận ACK thật từ hai owner, sau đó đặt lần lượt từng proxy lệch 0,75 m ngay trước khi gọi bước kiểm tra. Máy chủ vẫn giữ cả hai ở trạng thái bị hạ. Khi đưa proxy về đúng đích, máy chủ bỏ trạng thái bị hạ và cả hai máy mở lại điều khiển. Hai proxy cách nhau 2,200 m. Cả hai CharacterController báo `isGrounded=true` trên sàn Nhà Hale. Bằng chứng ở `Temp/Blackwood/q1/review5-runtime.json`.
- **Giai đoạn linh hồn trong save.** `Assets/BlackwoodManor/Scripts/Story/StoryLoopModel.cs:91` từ chối giá trị ngoài enum `ChildStage` trước khi khôi phục. `Assets/BlackwoodManor/Tests/Editor/StoryCampaignBTests.cs:758` kiểm các giá trị −1, 0 và 6 với mẫu có đủ Ollie và Toby qua cả bộ đọc trạng thái và bộ đọc save. Nhóm EditMode giữ các ca đọc save cũ hợp lệ.
- **Ảnh đã mở.** `Temp/Blackwood/q1/q1_coop_respawn.png` nhìn từ vị trí Evelyn về phía Alex, thấy toàn thân Alex và mặt sàn gỗ dưới chân. `Temp/Blackwood/q1/q1_coop_respawn_peer.png` nhìn từ phía Alex, thấy Evelyn cạnh giường, hai bàn chân và mặt sàn. Hai ảnh dùng góc nhìn hạ thấp và đèn phụ tạm trong Play để chân không bị HUD che. Đã đối chiếu tiếp xúc sàn bằng log.
- **Kiểm tra cuối.** Đã dừng Play của cả hai Editor. `run_tests` EditMode `Blackwood.Tests` đạt **165 Passed, 0 Failed, 0 Skipped**. `read_console` ở Editor chính trả 0 lỗi trong lượt Play cuối và sau EditMode. Player 2 ghi ba lỗi công cụ Editor về AssetDatabase chỉ đọc và một kiểu asset URP không khớp. Đã ghi ba dòng vào log, dừng Play, xóa Console của Player 2 và đọc lại 0 lỗi. PlayerPrefs Editor đã được khôi phục và so SHA-256. Save slot 2 và sáu font SDF có SHA-256 khớp bản đầu lượt, nên lượt này không có font cần chép trả.
- **Dung lượng ổ C.** Khi ổ C về 0 byte, Unity gián đoạn nạp lại mã vì không ghi được tệp overlay. Đã xử lý hộp thoại nạp lại và chạy lại ca Play. Hai crash dump Unity cũ được nén NTFS tại chỗ. `Unity.exe.53764.dmp` được chuyển sang `Temp/Blackwood/q1/review5-before/`, đối chiếu SHA-256 và nén NTFS. Tệp vẫn ở đó vì ổ C hết chỗ.

### Kết quả gate cuối


```text
GATE Q1: PASS  (26/26 mục đạt, 23:56:39)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/Q1_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Docker/docker-compose.yml
  [PASS] có thay đổi: Docker/README.md
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/Q1_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] ảnh Temp/Blackwood/q1/*.png ≥ 3
  [PASS] ảnh chụp mới trong vòng: q1_coop_respawn.png
  [PASS] ảnh chụp mới trong vòng: q1_server_restart.png
  [PASS] ảnh chụp mới trong vòng: q1_docker_health.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/Q1_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: Q1 COOP REGRESSION OK
  [PASS] báo cáo có mục/chữ: Q1 RESILIENCE OK
  [PASS] báo cáo có mục/chữ: Q1 SAVE COMPAT OK
  [PASS] báo cáo có mục/chữ: healthy
  [PASS] báo cáo có mục/chữ: Q1-01
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: Đánh giá khả năng vận hành
  [PASS] báo cáo có mục/chữ: Nợ còn lại sau Q1
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```

## Sửa theo bản chấm

- **Xác nhận hồi sinh co-op.** `Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs:154` xác nhận đúng lượt và chờ máy người chơi sẵn sàng. `NetStorySync.cs:168` chỉ bỏ trạng thái bị hạ khi máy chủ nhận ACK hoàn tất cho lượt đã đến đúng giường. `NetStorySync.cs:176` và `NetStorySync.cs:204` gửi lại xác nhận tới khi có ACK, giữ nguyên vị trí đã xác thực. `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs:537` báo hoàn tất sau khi tìm được nhân vật, đóng màn chết và trả điều khiển.
- **Kiểm hồi sinh trong Play.** Host và Player 2 dùng slot 2 và bấm nút Hồi sinh. Harness đặt singleton màn chết của Player 2 thành null sau bước đặt vị trí. Máy chủ đã nhận ACK vị trí và xác thực đến giường, vẫn giữ Player 2 ở trạng thái bị hạ. Máy khách vẫn mở modal và tắt điều khiển. Khi gắn lại singleton, lần xác nhận kế tiếp trả điều khiển, đóng modal và đồng bộ trạng thái sống. Hai nhân vật cách 2,200 m, cả hai `isGrounded=true`. Log tại `Temp/Blackwood/q1/review6-respawn.json`.
- **Phục hồi khi tải cảnh lỗi.** `Assets/BlackwoodManor/Scripts/UI/LoadingScreen.cs:24`, `LoadingScreen.cs:78` và `LoadingScreen.cs:104` báo thất bại cho nơi gọi sau khi dọn lớp phủ. `Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs:529` và `CoopSessionManager.cs:532` thử tải `BW_Main` và nhả cờ chặn nếu lượt dự phòng cũng lỗi. Đã kiểm trong Play với cảnh tạm có đường dẫn rỗng. Hai lỗi được mô phỏng liên tiếp để kiểm cờ, sau đó gọi lại và để Unity tự xử lý lỗi đường dẫn rỗng. Kết quả cảnh `BW_Main`, trạng thái Menu, lớp tải tắt, phiên mạng đã đóng và toast khớp lý do ngắt kết nối. Log tại `Temp/Blackwood/q1/review6-loading.txt`.
- **Ảnh đã chụp lại và mở.** `Temp/Blackwood/q1/q1_coop_respawn.png` nhìn từ Evelyn, thấy toàn thân Alex và hai mép giày phía trên sàn gỗ Nhà Hale. Đèn phụ tạm trong Play làm rõ sàn. `Temp/Blackwood/q1/q1_menu_load_fallback.png` hiện menu chính và dòng “Mất kết nối tới phòng co-op.” ở phía trên, lớp tải đã biến mất. Ảnh restart Docker và ảnh phía Player 2 từ lượt trước giữ nguyên làm bằng chứng lịch sử.
- **Kiểm tra cuối.** Đã dừng Play. `run_tests` EditMode nhóm `Blackwood.Tests` đạt **165 Passed, 0 Failed, 0 Skipped**. `read_console` ở Editor chính trả **0 lỗi** sau Play và sau EditMode. Player 2 từng ghi ba lỗi công cụ về AssetDatabase chỉ đọc và kiểu asset URP khi nạp. PlayerPrefs Editor được khôi phục từ bản sao và SHA-256 khớp. Save slot 2 và sáu font SDF cũng khớp bản đầu lượt, nên không có font cần chép trả.
- **Môi trường kiểm thử.** Ổ C hết chỗ khi Unity ghi nhật ký. Đã khởi động lại Unity và lưu nhật ký cũ dưới dạng `Temp/Blackwood/q1/review6-editor.log.gz`, đối chiếu SHA-256 sau giải nén. APK và các crash dump tạm di chuyển đã về lại đường dẫn cũ. Hai ca sửa được kiểm trong Unity Editor.

### Kết quả gate cuối

```text
GATE Q1: PASS  (26/26 mục đạt, 00:19:26)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/Q1_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Docker/docker-compose.yml
  [PASS] có thay đổi: Docker/README.md
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/Q1_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] ảnh Temp/Blackwood/q1/*.png ≥ 3
  [PASS] ảnh chụp mới trong vòng: q1_coop_respawn.png
  [PASS] ảnh chụp mới trong vòng: q1_server_restart.png
  [PASS] ảnh chụp mới trong vòng: q1_docker_health.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/Q1_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: Q1 COOP REGRESSION OK
  [PASS] báo cáo có mục/chữ: Q1 RESILIENCE OK
  [PASS] báo cáo có mục/chữ: Q1 SAVE COMPAT OK
  [PASS] báo cáo có mục/chữ: healthy
  [PASS] báo cáo có mục/chữ: Q1-01
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: Đánh giá khả năng vận hành
  [PASS] báo cáo có mục/chữ: Nợ còn lại sau Q1
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```
