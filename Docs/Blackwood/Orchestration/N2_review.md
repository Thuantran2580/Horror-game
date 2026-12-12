# N2 — Kết quả kiểm tra độc lập

| Mục | Kết quả | Bằng chứng |
|---|---|---|
| 1. Độ phủ kế hoạch | ĐẠT | **Việc 1 (đồng bộ cốt truyện) — xong.** Server gửi JSON `StorySnapshot` khi `NetworkRevision` đổi và mỗi 1 s (`CoopSessionManager.cs` `SendStoryIfNeeded`). Client nhận qua `ReceiveStoryRpc` → `ApplyNetworkSnapshot` (`NetStorySync.cs:43-53`, `M0SliceController.cs` `ApplyNetworkSnapshot`), có log `NET STORY SYNC OK`. **Việc 2 (tương tác) — xong.** Có `InteractRpc` dùng định danh `SceneInteractionId`, kiểm tầm với và vật chắn (`NetPlayerProxy.Gameplay.cs:37-104`). Server có chốt `GameFlow.IsPlaying` (`:41`). Túi đồ chung qua `Loop.MarkCollected` và `Pickup.SyncFromCoop`. **Việc 3 (Bà Peake) — phần lớn xong.** Client tắt AI/NavMeshAgent (`NetPeake.cs:42-45`). Server săn người gần nhất (`HousekeeperAI` `SenseNetworkPlayers`), nghe tiếng qua `ReportNoiseRpc` (`NetPlayerProxy.Peake.cs:42-49`) và bị chói theo đèn của từng proxy (`UpdateLightExposure`). Chưa ai thử "đèn của Host làm chói Peake khi bà săn Client"; báo cáo dòng 34 có tự nhận. **Việc 4 (chết/hồi sinh) — xong.** `TryCatch` → `ShowDeathRpc` → `RequestRespawnRpc` → `RespawnAtBedRpc`, server thử gửi lại nếu chưa tới giường (`NetStorySync.cs:66-135`). **Việc 5 (ngủ) — xong.** Cần đủ hai phiếu (`AcceptSleepVote`, `:106-139`), có toast lấy từ `net.sleep.waiting`; lượt sửa đã thử thật bằng phím E. **Việc 6 (kết thúc) — xong.** `showEnding` đi trong gói tin, có `BeginEndingPresentation`, client không xóa save (`EndingDirector.cs:74-77, 91, 170`); cả hai nhánh thắng và thua đều có ảnh. |
| 2. Soát mã | ĐẠT | **Không thấy kẹt game.** Thoát chỗ trốn chạy cục bộ (`HidingSpot.cs:95-96`) nên không bị chặn bởi chốt `IsHidingFromPeake` trong `InteractRpc`. Phiếu ngủ bị hủy khi người chơi đi xa, bị bắt hoặc chuyển giai đoạn. Hồi sinh có thử lại từ server. **Không đăng ký sự kiện trùng.** `NoiseEmitted` được gỡ trong `OnNetworkDespawn`; `CloseAllRequested` gỡ trước rồi mới gắn lại. **Không chạy khi chưa Playing:** RPC tiếng ồn, tương tác và bắt người đều kiểm `GameFlow.IsPlaying`. **Chữ hiển thị** lấy từ `T.Get(...)`. Không thấy các ký tự ▮ ■ █ ● → □ trong chữ mới. **Chơi một người vẫn chạy:** nhánh mạng đều được rào bằng `IsListening`, và `PLAYTEST OLLIE FREED` vẫn in. Vài điểm nhỏ ghi ở mục Ghi chú. |
| 3. Ảnh | ĐẠT | 27 ảnh, đã mở hết. Ảnh xác nhận đúng: HUD client, cảnh rượt, màn chết chỉ ở Client trong khi Host vẫn chơi, hồi sinh, chờ ngủ, chuyển đêm/ngày ở cả hai máy, và hai kết thúc R8 ở cả hai máy. Còn yếu ở hai ảnh: `n2_freed_both` không thấy hiệu ứng bay lên, và `n2_client_pickup` chỉ có góc nhìn một máy. |
| 4. Console | BỎ QUA | Lệnh `read_console` bị từ chối quyền nên không đọc được, và mục này không tính là KHÔNG ĐẠT. Theo báo cáo, sau khi dừng Play và xóa Console thì cả hai máy còn 0 lỗi; tôi chưa tự kiểm được. |
| 5. Trung thực | ĐẠT | Báo cáo tự ghi rõ các giới hạn: đi tắt khi kiểm, không thấy hiệu ứng trong `n2_freed_both`, phần đèn Host chưa thử, Client có lỗi đầy hàng đợi nhận khi đang Play, và `NullReferenceException` ở `LoadingScreen.cs:61` lúc rời phiên. Câu sai cũ ở dòng 71 đã được đính chính ở dòng 111. Tôi không thấy câu nào khẳng định quá bằng chứng. |

## Ảnh
- `n2_client_hud.png`: góc nhìn Client, thấy nhân vật Host đứng trước cửa sổ, HUD "NGÀY 1/2 · Sáng" đúng, chữ đọc rõ.
- `n2_client_pickup.png`: ảnh mờ do chuyển động, thấy nhân vật áo hoodie và một hộp các-tông trên sàn, HUD có biểu tượng túi cạnh Ollie. Ảnh chỉ của một máy nên không chứng minh Host cũng có đồ.
- `n2_peake_chases_client.png`: Bà Peake đứng giữa hành lang trong chùm đèn của Client, có tủ đồng hồ và lan can, HUD "Gần sáng". Không thấy vật lơ lửng.
- `n2_client_dead.png`: màn "BẠN ĐÃ CHẾT", dòng chữ về giường Nhà Hale và trừ hai giờ, hai nút HỒI SINH / THOÁT GAME, chữ rõ.
- `n2_host_still_playing.png`: Host vẫn đang chơi, HUD "NGÀY 1/2 · Nửa đêm", tay cầm đèn pin.
- `n2_freed_both.png`: Client ở Ngày 2/2 · Nửa đêm, Ollie "Đã giải thoát", cảnh bàn ăn tối. Không thấy hiệu ứng.
- `n2_freed_host.png`: Host ở Ngày 2/2 · Chập tối, Ollie "Đã giải thoát", cảnh tối.
- `n2_client_respawn.png`: Client nhìn xuống giường sọc cạnh cửa sổ Nhà Hale, HUD "Sáng" đã hiện lại.
- `n2_sleep_client_waiting.png`: toast "Đang chờ người kia…", gợi ý [E] ở giường, HUD Ngày 1 · Chập tối.
- `n2_sleep_host_night.png`: toast "Đêm Ngày 1 bắt đầu…", bảng mục tiêu, HUD Chập tối.
- `n2_sleep_client_night.png`: Client cùng ở Chập tối Ngày 1, giường trong phòng tối.
- `n2_sleep_host_dawn.png`: thẻ "NGÀY 2 / 2" giữa màn hình, toast sáng Ngày 2, HUD Sáng.
- `n2_sleep_client_dawn.png`: Client ở Ngày 2/2 · Sáng, giường sáng trở lại.
- `n2_r8_freed_host_scene.png`: hai đốm sáng xanh lam và vàng trước dinh thự, phụ đề "Hai đốm sáng bay lên…".
- `n2_r8_freed_client_scene.png`: cùng cảnh đó trên máy Client, vị trí đốm sáng hơi khác.
- `n2_r8_freed_host_title.png`: chữ vàng "SIÊU THOÁT", "Đã giải thoát 2/2 em", số lần chết 11.
- `n2_r8_freed_client_title.png`: giống ảnh Host, thời gian chơi lệch 1 s.
- `n2_r8_freed_client_credits.png`: danh sách người làm trên nền đen, chữ rõ.
- `n2_r8_freed_host_menu.png`: menu chính, "Tiếp tục" bị mờ vì save đã bị xóa sau kết thúc.
- `n2_r8_freed_client_menu.png`: menu chính trên máy Client.
- `n2_r8_lost_host_scene.png`: Bà Peake trong hành lang xám, phụ đề "Trời sáng xám…".
- `n2_r8_lost_client_scene.png`: cùng cảnh đó trên máy Client.
- `n2_r8_lost_host_title.png`: chữ đỏ "BÌNH MINH KHÔNG ĐẾN", "0/2 em".
- `n2_r8_lost_client_title.png`: giống ảnh Host.
- `n2_r8_lost_client_credits.png`: danh sách người làm.
- `n2_r8_lost_host_menu.png`: menu chính.
- `n2_r8_lost_client_menu.png`: menu chính.

## Lỗi cần sửa

## Ghi chú
- **Mỗi lần bị bắt trừ 2 giờ một lần** (`NetStorySync.cs:72` gọi `ApplyCoopCatchPenalty` ở mỗi `TryCatch`). Nếu cả hai người lần lượt bị bắt thì đồng hồ chung mất 4 giờ. Câu "áp dụng 1 lần cho cả nhóm" trong kế hoạch có thể hiểu theo cách này, nhưng người lập kế hoạch nên chốt lại cho rõ.
- **Đổi hành vi cả khi chơi một người:** `HousekeeperAI.Update` giờ dừng hẳn khi `!agent.isOnNavMesh`. Nếu Peake bị đặt lệch khỏi NavMesh thì bà đứng im mãi, kể cả khi chơi một người. Lượt chơi thử một người vẫn đạt, nhưng nên để ý.
- **Lỗi đầy hàng đợi nhận Unity Transport** xuất hiện trên Client khi đang Play (báo cáo dòng 122). Server gửi cả JSON cốt truyện qua RPC tới từng proxy mỗi 1 s, cộng thêm mỗi lần revision đổi. Nên đo kích thước gói và tần suất gửi trước N3 (Dedicated Server).
- **Chưa thử:** đèn pin của Host làm chói Peake khi bà săn Client.
- **Ngoài phạm vi vòng:** `NullReferenceException` ở `LoadingScreen.cs:61` khi Client rời phiên.
- **Diff lẫn thay đổi của vòng trước:** working tree còn nhiều thay đổi chưa commit của các vòng trước (`GameFlow.VerticalSliceM0`, `BlackwoodVegetationTidy`…), nên diff không chỉ gồm việc của N2.

KẾT LUẬN: ĐẠT
