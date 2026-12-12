# N1 — Kết quả kiểm tra độc lập

| Mục | Kết quả | Bằng chứng |
|---|---|---|
| 1. Độ phủ kế hoạch | ĐẠT (có ghi chú) | Gói: `manifest.json` đã đổi, NGO 2.14.0, transport 2.7.4, thêm `multiplayer.playmode` 2.0.2. `BW_NetworkManager` do `Editor/BlackwoodNetBuilder.cs` dựng; `BW_Main.unity` và `Prefabs/Net/` có thay đổi. Sảnh co-op là `CoopLobbyUI`, nút `Btn_Coop` thêm ở `MainMenuController.cs`. Proxy là `NetPlayerProxy` (`IsOwner` ẩn thân, `!IsOwner` hiện thân và đèn). Rời phòng / mất kết nối xử lý ở `CoopSessionManager.HandleClientDisconnected`, `HandleTransportFailure`, `ReturnToMenuWithToast` và `PauseMenu.ToMenu`. Cách test 2 người là Multiplayer Play Mode, đã nêu trong báo cáo. Cả 6 mục đều làm. |
| 2. Rà soát mã | ĐẠT (có ghi chú) | Không thấy soft-lock hay đăng ký sự kiện đôi. `NetPlayerProxy` có cặp `+=`/`-=` ở `OnNetworkSpawn`/`OnNetworkDespawn`, và `GameManager.CharacterApplied` được `-=` trước khi `+=`. `CoopSessionManager` hook/unhook callback đối xứng. Chữ hiển thị đều qua `T.Get`; trong `Scripts/Net` chỉ thấy tiếng Việt ở comment/Header, không có glyph cấm. Chế độ một người không bị đổi: chỉ thêm hàm và nút mới, và `PauseMenu` chỉ rẽ nhánh khi `coop.IsListening` hoặc `coop.IsInCoopGame`. |
| 3. Ảnh | ĐẠT | Xem phần "Ảnh". |
| 4. Console | CHƯA KIỂM ĐƯỢC | Tool `read_console` bị từ chối quyền. Tôi chỉ có lời báo cáo "0 lỗi" và "109/109 test", chưa tự kiểm. |
| 5. Trung thực | ĐẠT (có ghi chú) | Log `NET TWO PLAYERS CONNECTED (Host, proxies=2)` và `OLLIE FREED 12/12` khớp với mã (`LogTwoPlayersConnectedOnce`) và với 2 ảnh có đủ 2 nhân vật. Cổng chạy lại cho kết quả PASS 25/25. Các nhận xét ảnh trong báo cáo khớp với ảnh. |

## Ảnh
- `n1_lobby.png`: Bảng "CHƠI CÙNG BẠN" với dòng phân vai Evelyn/Alex/Bản B, ô IP 127.0.0.1 và :7777, hai nút Tạo phòng và Vào phòng, ô trạng thái, nút Huỷ. Chữ tiếng Việt đọc rõ, không lỗi font.
- `n1_host_sees_client.png`: Góc nhìn host (Evelyn cầm đèn pin), thấy rõ thân Alex đứng cách khoảng 2 m, chân chạm sàn, không lún hay lơ lửng. Vai áo hơi nhô gai nhưng chấp nhận được.
- `n1_client_sees_host.png`: Góc nhìn client (tay găng Alex), thấy Evelyn trước cửa sổ, chân chạm sàn, đèn pin của host đang bật và có chùm sáng. Đây là bằng chứng đồng bộ đèn đúng yêu cầu.
- `n1_disconnect.png`: Menu chính có nút "Chơi cùng bạn" thẳng hàng với các nút khác, toast viền đỏ "Người chơi kia đã rời phòng." ở đầu màn hình. Menu không treo.

## Lỗi cần sửa
Không có lỗi chặn nào. Hai điểm cần theo dõi, không bắt buộc sửa trong N1:
- `CoopSessionManager.cs` (`TryStartCliAutomation`, `FindMppmRoleFile`): mã tự động host/join đọc tham số dòng lệnh (`-bw-autohost`, `-bw-autojoin`) và file `Temp/Blackwood/n1/mppm_role.txt`, và vẫn nằm trong bản build thật. Nên bọc bằng `#if UNITY_EDITOR || DEVELOPMENT_BUILD` ở vòng sau.
- `PauseMenu.ToMenu` (dòng ~107) và `M0SliceController.ActivateForCoop`: chưa có bằng chứng kiểm cho các tình huống co-op sau đây. Cần kiểm ở N2 hoặc N3.
  - Hồi sinh ở giường khi chết.
  - Lưu/nạp slot 2 khi đang co-op.
  - Peake (`HousekeeperAI`) chạy độc lập trên mỗi máy, chưa đồng bộ qua mạng.

## Ghi chú
- Đầu báo cáo vẫn còn dòng tiêu đề "BỊ CHẶN" và bảng cổng FAIL cũ từ lần chạy đầu. Phần "Sửa theo bản chấm" bên dưới đã thay thế chúng, nhưng dễ gây hiểu nhầm. Phần 6–7 còn nhắc "bản chấm N1_review.md không tồn tại" và đề nghị sửa cổng, trong khi cổng đã được sửa theo bài học Opus 14. Chỉ là rườm rà, không sai sự thật.
- `n1_lobby.png` chụp lúc 08:01, sớm hơn 3 ảnh còn lại (09:02–09:06). Nội dung vẫn đúng với mã hiện tại.
- Không thấy file font SDF nào bị sửa thêm so với trước vòng (theo `git status` trong báo cáo). Tôi chưa chạy lại để xác nhận.

KẾT LUẬN: ĐẠT
