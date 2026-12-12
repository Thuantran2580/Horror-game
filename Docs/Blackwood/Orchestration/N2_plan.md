# N2 — Co-op có thẩm quyền server: cốt truyện, Bà Peake, tương tác, chết/hồi sinh

Người lập: Claude Opus 5.5 (viết sẵn 2026-12-03) · Người làm: **Gemini 4 Neon High** · Chạy sau N1 đã commit.
Đầu vào: `ROADMAP_REQ.md` (Kiến trúc), `N1_gemini_report.md`, `N1_review.md`, `LESSONS.md`.

## Quyết định đã chốt
- Server (hoặc Host) chạy duy nhất: `StoryLoopState` tick, `M0SliceController` logic, `HousekeeperAI`, hiệu ứng giải thoát. Client chỉ hiển thị.
- **Phải chạy được khi server không có người chơi cục bộ** (Dedicated Server ở N3): mọi chỗ đang tìm "Player" cục bộ trong logic server (khoảng cách tới đốm sáng, Bà Peake săn, ẩn đốm sáng khi Peake < 7.5 m…) phải dùng danh sách vị trí người chơi mạng (`NetPlayerProxy`).
- Không sửa `GhostAI.cs`, `FlashlightItem.cs`, `PlayerArmIK.cs`. Sửa `HousekeeperAI` chỉ ở phần chọn mục tiêu / nghe tiếng (nhiều người chơi).

## Việc
1. **Đồng bộ trạng thái cốt truyện:** server gửi JSON `StoryLoopState` (đã có `ToJson`/`FromJson`) tới client khi đổi + mỗi 1 s (RPC hoặc custom message — không dùng NetworkVariable chuỗi > 4 KB). Client `Bind` để HUD/lịch/mục tiêu/đốm sáng hiển thị đúng.
2. **Tương tác:** khi client bấm E vào `IInteractable`, gửi ServerRpc kèm định danh ổn định của đối tượng (đường dẫn scene / id), server gọi `Interact()` thay; kết quả (toast, đồ nhặt được, thoại) gửi lại. Đồ nhặt là **dùng chung** cho cả nhóm (túi đồ chung trong `StoryLoopState.ownedCounters/collectedIds`).
3. **Bà Peake:** NetworkObject đặt sẵn + NetworkTransform + NetworkAnimator; client tắt AI/NavMeshAgent. Server: săn người gần nhất, nghe tiếng của mọi người chơi (`GameEvents.NoiseEmitted` từ client → ServerRpc), bị đèn pin của bất kỳ ai làm khựng (dùng hướng đèn của proxy).
4. **Chết/hồi sinh từng người:** người bị bắt → màn chết trên máy người đó, hồi sinh ở giường Nhà Hale; luật trừ 2 giờ áp dụng 1 lần cho cả nhóm. Người còn lại vẫn chơi.
5. **Ngủ chuyển thời gian:** chỉ khi **cả hai** đứng gần giường và bấm (hoặc host xác nhận); hiện "Đang chờ người kia…".
6. **Kết thúc:** server quyết định thắng/thua → cả hai máy chạy màn kết thúc R8 → về menu.

## Kiểm tra (2 người: Multiplayer Play Mode hoặc Editor + build Windows; slot 2)
- Ảnh `Temp/Blackwood/n2/`: `n2_client_hud.png` (HUD client đúng ngày/giai đoạn), `n2_client_pickup.png` (client nhặt đồ → host cũng có), `n2_peake_chases_client.png`, `n2_client_dead.png` (chỉ client chết, host vẫn chơi), `n2_freed_both.png` (giải thoát Ollie, cả hai máy thấy hiệu ứng).
- Log thật có `NET STORY SYNC OK`, `NET OLLIE FREED BOTH` (in khi cả 2 máy thấy Ollie đã giải thoát).
- Chế độ một người: `PLAYTEST OLLIE FREED` vẫn in. EditMode Failed = 0; Console 0 lỗi.
- Báo cáo `N2_gemini_report.md`; cổng `orch_gate.py check N2` PASS.
