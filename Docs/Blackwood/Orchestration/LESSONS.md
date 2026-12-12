# Bài học — mọi vai đọc trước mỗi vòng

Bảng điểm từng vòng và bản đầy đủ cũ: `LESSONS_ARCHIVE.md`. File này chỉ giữ luật còn hiệu lực, gom theo vai.

## Người lập kế hoạch (Opus / Codex điều phối)
1. Soát tiêu chí khả thi trước khi giao (vùng NavMesh thật, vật nằm trong/trên vật khác). Miễn trừ ghi ngay trong kế hoạch.
2. Soát model trước khi giao đặt vật: số mảnh, kích thước thật.
3. Vật nhỏ quan trọng phải "nhận ra được ở 1 m dưới đèn pin", vật liệu không trắng chói. "Ngõ cụt" = không có lối ra phía sau trong 3 m, không chặn phòng nào.
4. Mỗi vòng có `<R>_plan.md` + `<R>_gate.json`. Đường dẫn trong `forbidden` phải tồn tại (`git ls-files`). Cổng tự chấp nhận `.meta` của file được phép.
5. Luồng song song: cổng của vòng có Play phải `ignore` `Assets/BlackwoodManor/Fonts/*SDF.asset` và phạm vi luồng kia; giao luồng mới thì thêm vào `ignore` của luồng cũ ngay.
6. Prompt lấy từ mẫu sạch `prompts/executor.txt` (qua `orch_run.py`), không chép prompt của vòng khác.
7. Model theo độ khó (`accounts.json`). Astra ultra đốt hết hạn mức Business trong ~7 phút → mặc định Sol medium. Claude làm vòng lớn rất đắt (1 vòng ≈ 100 % hạn mức 5 giờ).
8. Hết lượt thì chuyển người làm khác ngay, không ngồi chờ (`EXEC_CHAIN` trong `orch_auto.py`).
9. Luật cổng chỉ sửa ở ranh giới vòng (đặt ở `pending/`). RL2 kẹt 2 lượt sửa vì `allowed` thiếu `.meta` của thư mục mới — lỗi của người lập, người làm không sửa được → đọc kỹ dòng FAIL của cổng trước khi cho chạy sửa.
10. Không giải nén/ghi file vào phạm vi vòng đang chạy; không kill tiến trình theo chuỗi khớp tên trong script theo dõi (tự giết chính nó).

## Người làm (Codex, Claude, Gemini)
1. Không đi tắt: không `GameFlow.Set(...)`; vào game bằng nút Start / `BlackwoodPlaytest`; chỉ save slot 2; sao lưu PlayerPrefs trước khi chạy tới kết thúc.
2. Đi bộ kiểm thử đi hết đường trong CLAUDE.md. Đoạn không đi được thì nói rõ.
3. Console: dừng Play → xoá → đọc. Không ghi "0 lỗi" khi chưa đọc; lỗi do script thử của mình cũng ghi.
4. Ảnh phải chứng minh đúng điều kế hoạch yêu cầu. Mô tả chỉ điều thật sự thấy; không chắc thì ghi "không nhận ra được".
5. **Không chụp camera nhìn từ trên xuống cả bản đồ, không `Camera.Render` trong `execute_code`** — D3D12 treo, Unity crash. Ảnh tổng quan: xuất `NavMesh.CalculateTriangulation()` ra JSON rồi vẽ bằng matplotlib. Chụp camera: góc hẹp, một view mỗi lệnh. Lưu scene thường xuyên.
6. Code: đổi cờ trạng thái **sau** khi kiểm tra điều kiện phụ thuộc cờ đó (lỗi RL1 `IsHiding` trước `CanSeeBotNow`). Vòng lặp/tập không `return` trước bộ đếm thời gian.
7. Kiểm `EditorApplication.isPlaying` trước khi sửa/lưu; không lưu MapKinhDi; sửa scene trong công cụ builder.
8. Unity tự ghi `*SDF.asset` khi Play: trước vòng chưa sửa thì `git checkout` lại; đã sửa sẵn thì để nguyên và ghi vào báo cáo.
9. Không chặn lối vào phòng/cửa. Vật liệu đen/sai dưới URP → dùng vật liệu có sẵn trong `Materials/`.
10. Báo cáo luôn tên `<R>_gemini_report.md` (cả khi Codex/Claude làm), dòng đầu "Người làm: <agent> <model>". Mục "việc chưa làm được" liệt kê mọi tiêu chí chưa đạt. Không commit.

## Người chấm
1. Mở tất cả ảnh của vòng, mỗi ảnh một dòng nhận xét. Gom truy vấn Unity vào 1–2 lệnh `execute_code`.
2. Không có Unity MCP (phiên chấm Codex): mục Console ghi "BỎ QUA (không có Unity MCP)", không tính KHÔNG ĐẠT. Không chấm ĐẠT điều không kiểm được.
3. Lỗi ở file ngoài vòng ghi vào "Ghi chú", không vào "Lỗi cần sửa".
4. Nói thẳng hậu quả gameplay (chặn phòng, chặn đường, soft-lock), không chỉ ghi số đo. Dò kiểu lỗi "đổi cờ rồi mới kiểm tra".
5. Dòng cuối đúng `KẾT LUẬN: ĐẠT` hoặc `KẾT LUẬN: KHÔNG ĐẠT`.

## Lỗi đã gặp (tự động từ bản chấm — mọi người làm và người chấm đọc, không lặp lại)
<!-- orch_auto.py tự thêm dòng dưới đây khi một bản chấm có "## Lỗi cần sửa"; giữ 40 dòng mới nhất -->
- [N2 04/12 · chấm: claude] **Báo cáo dòng 71 mâu thuẫn với code** (`Docs/Blackwood/Orchestration/N2_gemini_report.md:71`). Trong co-op, menu tạm dừng không đổi `GameFlow` (`PauseMenu.cs:32`), nên câu "Host Paused qua menu tạm dừng" không thể đúng. Cần ghi lại đúng cách đã mô phỏng, hoặc
- [N3 04/12 · chấm: codex_personal] `Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs:305–309` — Khi ván kết thúc và còn một người xem danh sách người làm, máy chủ giữ phiên cũ. Callback duyệt kết nối ở dòng 238–245 vẫn nhận người mới theo số chỗ trống, trong khi dòng 383 chỉ gửi lệnh vào
- [N3 04/12 · chấm: codex_personal] `Assets/BlackwoodManor/Scripts/Net/ServerBootstrap.cs:30–53` — Việc tắt thành phần chỉ quét một lần trong `Awake`. Log Docker dòng 75–76 vẫn ghi `PlayerFootsteps` khởi tạo 45 clip và tiếp đó là `Built-in Resource Error`. Cần chặn khởi tạo âm thanh và hiệu ứng 
- [N3 04/12 · chấm: codex_personal] `Assets/BlackwoodManor/Scripts/Interaction/DoorInteractable.cs:63–64,108,149–162` — Trên headless, `Awake()` bỏ `SetupAudio()` nên `audioSource` chưa được gán. Cửa có clip được cấu hình trong `BW_Main.unity:9730–9732`. Khi clip khả dụng lúc chạy, thử cửa khóa 
- [N3 04/12 · chấm: codex_personal] `Assets/BlackwoodManor/Scripts/AI/HousekeeperAI.cs:214,842` — Chốt headless chỉ bao phủ khởi tạo và cập nhật âm thanh định kỳ. Các nhánh ở dòng 482–484 và 790 vẫn gọi `PlayOneShot` khi `voiceSource` được gán, kể cả sau khi bootstrap đã tắt nguồn phát. Chặn các
- [N3 04/12 · chấm: codex_personal] `Assets/BlackwoodManor/Scripts/Net/ServerBootstrap.cs:31–54` — Bản Docker cuối vẫn báo truy cập tài nguyên dựng sẵn quá sớm tại `Temp/Blackwood/n3/fix-door-docker.log:73`, ngay sau `SERVER READY`. Cần truy nguồn khởi tạo và kiểm lại log Docker. Log hiện có chư
- [M1 04/12 · chấm: claude] **`Assets/BlackwoodManor/Scripts/Notebook/NotebookUI.cs:84-92` — soft-lock trên Android.**
- [M1 04/12 · chấm: claude] Nút "Sổ tay" gọi `Open()`. Khi sổ mở, `ModalUI.IsAnyOpen` làm `MobileControls` ẩn toàn bộ nút. `Pressed(Notebook)` cũng trả false.
- [M1 04/12 · chấm: claude] Đường đóng duy nhất là `Tab`, `J` hoặc `Esc` (dòng 86-89). Grep không thấy nút Đóng nào trong file (chỉ có nút tab và nút entry ở dòng 161 và 235).
- [M1 04/12 · chấm: claude] Điện thoại không có bàn phím nên người chơi mở sổ tay là kẹt. Nếu `pauseGameWhenOpen` bật thì game còn bị đóng băng (`Time.timeScale = 0`).
- [M1 04/12 · chấm: claude] `DocumentReaderUI` thì có nút Đóng (dòng 67-68), nên không bị lỗi này. Cần thêm nút Đóng hoặc cho phép chạm đóng sổ tay.
- [M1 04/12 · chấm: claude] **`DetectiveMindMap.cs:47-55`, `CandleAltar.cs:114`, `SafeKeypad.cs:113`** — các modal này đóng bằng `M`, `Esc` hoặc `E` và đều thoát sớm khi `Keyboard.current == null`.
- [M1 04/12 · chấm: claude] `Scripts/Puzzles/SafeKeypad.cs` (dòng `status = UIKit.Label(... touch ? "" : ...)`): trên cảm ứng, dòng trạng thái bị để trống và `offsetMax` đặt là −572. Khi nhập sai mã sẽ không có phản hồi bằng chữ ngoài hiệu ứng rung. Nên thử trên màn hình thấp.
- [M1 04/12 · chấm: claude] `Scripts/Inventory/HotbarInventory.cs` (`HandlePrimaryActionInput`): khi `MobileControls.Enabled`, hàm `return` sớm và bỏ hết nhánh chuột trái. Nếu máy có chuột nhưng cảm ứng đang bật, người chơi sẽ không dùng được vật đang cầm bằng chuột. Chỉ ảnh hưởng thiết 
- [M1 04/12 · chấm: claude] `Scripts/Core/ModalUI.cs` (`CloseAll`): hàm gọi `open.Clear()` hai lần và `SetPlayerControl(true)` ngay cả khi game đang ở Menu hay đang trốn. Phần kiểm `!GameFlow.IsPlaying || PlayerState.IsHiding` bên trong đã chặn trường hợp này, nên không phải lỗi. Nhưng n
- [RL2 04/12 · chấm: codex_personal] **FSM giữ đích do RL đặt.** Khi tắt Học máy, `SetPolicyEnabled` chỉ tắt component và bỏ tham chiếu. Trong Patrol, FSM tiếp tục đi theo đường RL tới khi đến đích. Trong Suspicious, nhánh RL đã xóa `hasInvestigate`, nên khi RL mất đích hợp lệ, FSM có thể tiếp tụ
- [RL2 04/12 · chấm: codex_personal] **Đường đi được kiểm tra khác với đường được giao cho agent.** Bộ lọc kiểm tra đích đã chiếu lên NavMesh và đường dẫn tới đó. Sau đó hệ thống bỏ kết quả này, trả lại tọa độ thô rồi chiếu lần nữa bằng `SetDest`. `ApplyPolicyDestination` vẫn báo thành công khi a
- [RL2 04/12 · chấm: codex_personal] **F3 còn chuỗi hiển thị ngoài `BW_TextTable`.** `RL: server`, `Action`, `Top 3`, `Chase`, `Last seen` và `Noise` được gắn cứng, nên chuyển sang tiếng Việt vẫn hiện các nhãn tiếng Anh. HorrorDirectorDebugUI.cs, PeakeAgent.Navigation.cs
- [RL2 04/12 · chấm: claude] `Docs/Blackwood/Orchestration/RL2_gemini_report.md:107`: dòng ghi là `RL INGAME chase=0 stuck=0`, không có chữ OK, nên không đúng yêu cầu `RL INGAME OK chase=<n> stuck=<n>` của kế hoạch. Cổng chỉ bắt được cụm "RL INGAME OK" vì báo cáo trích lại chính tên mục c
- [RL2 04/12 · chấm: claude] `HousekeeperAI.cs` (`TryProjectPolicyDestination`) và `PeakeAgent.Navigation.cs:94-96`: mỗi chu kỳ quyết định gọi `CalculatePath` cho mọi điểm mốc hợp lệ (khoảng 40). Đây là việc nặng, chưa thấy báo cáo đo độ giật khung hình. Chỉ có độ trễ suy luận 1 ms, chưa 
- [Q1 04/12 · chấm: codex_biz] `Temp/Blackwood/q1/docker-q1-fix.log:76` — `Built-in Resource Error` vẫn xuất hiện trên bản Q1. Kế hoạch yêu cầu truy nguồn component và xác nhận log Docker sạch. Báo cáo vẫn để mục này ở trạng thái hoãn.
- [Q1 04/12 · chấm: codex_biz] `Assets/BlackwoodManor/Scripts/Story/StoryLoopModel.cs:101` — Khi nạp save cũ thiếu mốc đồng hồ, Q1 xóa lượt trấn an đang lưu nhưng giữ nguyên số lượt đã tiêu. Nếu đó là lượt cuối ở đêm cuối, người chơi mất cửa sổ trao di vật và `TryUseCounterOnChild` từ chối 
- [Q1 04/12 · chấm: codex_biz] `Assets/BlackwoodManor/Scripts/Interaction/DoorInteractable.cs:105` — Mở bằng chìa chỉ gỡ khóa cánh hiện tại. Cánh liên kết chỉ nhận trạng thái khóa khi cần đổi trạng thái mở (`:160`). Nếu hai cánh đã lệch trạng thái và cánh kia đang ở đúng góc đích nhưng vẫn 
- [Q1 04/12 · chấm: codex_biz] `Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs:136` và `:150` — Giữ xác nhận theo số thứ tự, đồng thời kiểm tra vị trí proxy trên server trước khi đặt `down.Value = false`. Q1 thay kiểm tra khoảng cách cũ bằng ACK, nên server có thể cho nhân vật hoạt động 
- [Q1 04/12 · chấm: codex_personal] `Assets/BlackwoodManor/Scripts/Story/StoryLoopModel.cs:87–89` — Bộ đọc chấp nhận bất kỳ danh sách `children` nào còn ít nhất một khóa. Save bản B chỉ còn Ollie vẫn nạp được, `Bind` giữ nguyên danh sách, còn tra cứu Toby trả `null`. Người chơi có thể mất đường 
- [Q1 04/12 · chấm: codex_personal] `Assets/BlackwoodManor/Scripts/Interaction/DoorInteractable.cs:205–211` — Nhánh cập nhật cánh chưa active ghi trực tiếp góc đích. Với cánh chưa chạy `Awake`, `closedRot` chưa được khởi tạo. Khi cánh bật lần đầu, `Awake` lấy chính góc vừa ghi làm góc đóng, khiế
- [Q1 04/12 · chấm: codex_biz] `Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs:126–134,154–156` — Client trả điều khiển ngay trong `RespawnAt` (`DeathScreenManager.cs:523–525`), trước khi server xác nhận hồi sinh. Nếu proxy đã đi ra ngoài bán kính 0,5 m trước lần kiểm tra có ACK, server 
- [Q1 04/12 · chấm: codex_biz] `Assets/BlackwoodManor/Scripts/Story/StoryLoopModel.cs:87–95,447–448` — Save có đủ khóa Ollie và Toby vẫn qua bộ đọc nếu một linh hồn chứa `stage` âm. Linh hồn đó vừa chưa được giải thoát, vừa không thỏa điều kiện `stage == LacLoi` để tiến triển khi gọi tên. C
- [Q1 05/12 · chấm: codex_biz] **Xác nhận hồi sinh có thể bị bỏ qua vĩnh viễn** — `Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs:151–171`. Server xóa `respawnPending` và `down` trước khi gửi xác nhận. Nếu owner nhận RPC khi chưa ở `Playing` hoặc `DeathScreenManager.Instance` vắng mặt, m
- [Q1 05/12 · chấm: codex_biz] **Tải cảnh thất bại có thể để client trong ván đã đóng** — `Assets/BlackwoodManor/Scripts/UI/LoadingScreen.cs:79–83`, gọi từ `Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs:512–528`. Đường rời phiên đặt `returningToMenu` và đóng kết nối trước khi tải.
- [Q1 05/12 · chấm: codex_biz] **Rời co-op có thể để người chơi trong ván đã mất mạng.** `Assets/BlackwoodManor/Scripts/Net/CoopSessionManager.cs:517–534` đóng phiên và đặt lại cờ, nhưng không chuyển `GameFlow` khỏi `Playing` trong lúc tải. Nếu cả hai lần tải lỗi, callback cuối chỉ nhả `ret
- [Q1 05/12 · chấm: codex_biz] **Hồi sinh có thể kẹt nếu UI vắng mặt ngay lúc bị bắt.** `Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs:80–97` đặt `down=true` rồi bỏ qua việc mở màn chết nếu singleton chưa có. Tại dòng 110–113 và 176–177, cơ chế thử lại chỉ chạy sau khi đã nhận yêu cầu h
- [Q1S 05/12 · chấm: codex_personal] DeathScreenManager.cs — `HasUsableCoopDeath` kiểm canvas, raycaster, nhóm và nút nhưng bỏ qua `Cursor.lockState` và `Cursor.visible`. Coroutine mở khóa chuột một lần ở dòng 524. Nếu con trỏ bị khóa lại sau đó, proxy vẫn coi màn chết là sẵn sàng ở `NetStorySync
- [Q1S 05/12 · chấm: codex_personal] `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs:91` và `Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs:118` — Điều kiện sẵn sàng kiểm tra canvas, raycaster, nhóm UI, nút và con trỏ, nhưng không kiểm tra EventSystem có thực sự chuyển click đến **Hồi 
- [Q1S 05/12 · chấm: codex_biz] `Assets/BlackwoodManor/Scripts/Net/NetStorySync.cs:125–132` và `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs:505–551` — Khi UI hỏng, proxy dựng lại canvas rồi gọi `BeginCoopDeath(false)`. Cờ `false` chỉ chặn `OnPlayerDied`, còn coroutine vẫn chạy lại
- [Q1S 05/12 · chấm: codex_personal] `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs:97` — Trong lúc coroutine còn chạy, `HasCoopDeathPresentation` coi giao diện là hợp lệ dù `JumpscareLayer` bị tắt hoặc bị hủy riêng. `NetStorySync.cs:121` vì thế tiếp tục giữ UI lỗi. Nếu ảnh jumpscare đan
- [Q1S 05/12 · chấm: codex_personal] `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs:103` — Tiêu chí sẵn sàng chỉ kiểm nút **Hồi sinh**. Nếu riêng **Thoát game** bị tắt, hủy hoặc mất tương tác, manager vẫn coi bảng là lành và không phục hồi nút. Người chơi mất đường thoát từ màn chết tron
- [Q1S 05/12 · chấm: codex_personal] `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs:71–75,99–104` — Trong pha jumpscare, điều kiện chỉ kiểm tra `RawImage` còn tồn tại và GameObject của lớp còn bật. Nếu `RawImage.enabled` bị tắt riêng sau khi hiệu ứng đã bắt đầu, manager vẫn báo trình chi
- [Q1S 05/12 · chấm: codex_personal] `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs:170–187` — Khi EventSystem xác định một giao diện khác đang nhận raycast, đường dự phòng vẫn chọn nút chết theo hình chữ nhật trên màn hình. Một lần bấm trên lớp phủ có thể đồng thời gửi yêu cầu hồi sinh 
- [Q1S 05/12 · chấm: codex_personal] **Màn chết có thể mắc kẹt khi UI mất khả năng nhận raycast.** `Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs:108–125` coi nút đang hoạt động và `IsInteractable()` là đủ để giữ nguyên UI. Nếu một `CanvasGroup` tổ tiên của cả hai nút trong chính màn chế
