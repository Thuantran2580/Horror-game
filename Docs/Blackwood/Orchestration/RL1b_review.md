# RL1b — Kết quả kiểm tra độc lập

| Mục | Kết quả | Bằng chứng |
|---|---|---|
| 1. Phủ kế hoạch | ĐẠT | Xem bảng chi tiết bên dưới. |
| 2. Soát code | ĐẠT | Không thấy lỗi chặn. Có 2 ghi chú nhỏ ở "Ghi chú". |
| 3. Ảnh | ĐẠT | Chỉ có 1 PNG ở cấp thư mục `Temp/Blackwood/rl1b/`; ảnh khớp số liệu trong báo cáo. |
| 4. Console | KHÔNG KIỂM ĐƯỢC | `read_console` bị từ chối quyền (phiên không cấp), nên không đọc được. Chỉ dựa vào báo cáo: "0 lỗi sau build". |
| 5. Trung thực | ĐẠT | Báo cáo khai rõ trainer từng bị buộc dừng với mã 1 ở lượt đầu. Lượt sau mới thoát mã 0. Các số liệu khớp với log được trích dẫn. |

**Phủ kế hoạch từng mục**
- **Mục 1 (Inspect): Đã làm.**
  - `RunnerBot.cs:288-291` có `RecordHideEntry`. Hàm này tính `SeenEnteringHide = peake != null && !peake.IsStunned && peake.CanSeeBotNow()` rồi mới đặt `IsHiding = true`.
  - `RunnerBot.cs:272-283` gọi `RecordHideEntry` trước rồi ghi log một lần mỗi tập.
  - Các chỗ khác đã soát: `PeakeAgent.cs:413` (`CanSeeBotNow` trả false khi bot đang trốn), `:460` (có kiểm stun trước), `:519-520` (dùng giá trị đã ghi lúc vào). Không còn chỗ nào bị sai thứ tự.
- **Mục 2 (NavMesh): Đã làm.**
  - `PeakeAgent.cs:165-176` dùng `TrySpawnOnNavMesh`: điểm đầu rồi tối đa 5 waypoint khác, có lọc tầng. Nếu hết điểm thì đặt `spawnFailed` và `EndEpisode` ở tick kế tiếp. `LogWarning` cách nhau ≥100 tập.
  - `FixedUpdate` (`:187-198`): bộ đếm `episodeElapsed` tăng trước mọi nhánh thoát, `offNavMeshSeconds` được đặt lại khi quay về NavMesh, và `EndEpisode` khi mất NavMesh quá 2 giây hoặc quá giới hạn thời lượng.
- **Mục 3 (Test): Đã làm.**
  - `PeakeRLTests.cs` thêm 3 ca cho thứ tự "thấy rồi mới trốn" (gần, xa, choáng) và 4 ca cho `ShouldEndOffNavMeshEpisode`.
  - Báo cáo ghi `run_tests` Passed 129, Failed 0.
- **Mục 4 (Build, gói, smoke): Đã làm** (theo báo cáo, tôi không chạy lại).
  - Zip 51131948 byte, 203 mục.
  - `SEEN_ENTERING_HIDE count=2` ở tập 225 và 236 (>0).
  - Lượt smoke 10 phút thoát mã 0 và không có dòng lỗi.
- **Mục 5 (Hai log): Đã làm** — cổng xác nhận `CHANGELOG.md` và `HUONG_DAN_CHOI.md` có thay đổi. Tôi không mở nội dung hai file này.

## Ảnh
- `Temp/Blackwood/rl1b/rl1b_smoke_reward.png` — Biểu đồ "Bà Peake PPO (peake_rl1b_fix_smoke)" (1300×650). Đường xanh nhạt là phần thưởng mỗi tập, đường đỏ là trung bình trượt k=11. Mốc đầu 0,417, đỉnh khoảng 0,755 ở 192.000 bước, mốc cuối 0,114, trục tới khoảng 236.000 bước. Khớp với đoạn "Sửa theo bản chấm" trong báo cáo. Ảnh chỉ chứng minh lượt smoke chạy đủ và có đường thưởng. Nó không chứng minh bot trốn được Peake kiểm tra, việc đó do số tập `SeenEnteringHide` chứng minh. Mục này của kế hoạch không yêu cầu ảnh khác.

## Lỗi cần sửa
Không có.

## Ghi chú
- **Hai mô tả ảnh trong báo cáo.** Phần "Ảnh" ở đầu báo cáo mô tả đường cong của lượt smoke đầu: 0,203 → 0,807 → 0,297. Phần sau mô tả lượt sau, đúng với PNG hiện có. Chỉ nên ghi số của lượt cuối, để người đọc không lẫn.
- **Tập có thể kết thúc mỗi tick khi `spawnFailed` (`PeakeAgent.cs:165-176`, `:187-198`).** `OnEpisodeBegin` thoát sớm, trước `bot.ResetForEpisode`. Nếu cả map không có điểm sinh hợp lệ, tập sẽ kết thúc ở mỗi tick. Tập không bị kẹt (mục tiêu của kế hoạch) và cảnh báo đã giới hạn tần suất, nhưng log và đường thưởng sẽ rất nhiễu. Chỉ xảy ra khi NavMesh hỏng nặng.
- **Sửa ngoài ý kế hoạch.** `RunnerBot` thêm điều kiện `!IsStunned`, đúng theo bản chấm Codex trước đó. `Tools/ML/rl/run_train.py` được sửa để thoát sạch và tạo thư mục Player riêng. Cổng báo vẫn trong phạm vi.
- **Linux không được chạy thử** ở lượt này, mới build, đóng gói và dò tệp cục bộ. Báo cáo đã nói rõ điều này.
- **Không đọc được Console** vì quyền Unity MCP bị từ chối. Kết luận ở mục 4 không dựa vào kiểm tra trực tiếp.
- **Nhiễu từ `Assets/Resources/PerformanceTestRun*.json`.** Cổng tạm báo ngoài phạm vi vì Unity tạo bốn file này lúc build, và báo cáo nói Unity đã tự dọn.

KẾT LUẬN: ĐẠT
