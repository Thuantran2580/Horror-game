# N1 — Co-op nền tảng: Netcode, sảnh Host/Join, hai người thấy nhau

Người lập: Claude Opus 5.5 (viết sẵn 2026-12-03) · Người làm: **Gemini 4 Neon High** · Chạy sau R8 đã commit.
Đầu vào: `ROADMAP_REQ.md` (mục Kiến trúc — **làm đúng kiến trúc đó**), `LESSONS.md`, `CLAUDE.md`.

## Quyết định đã chốt
- Gói: `com.unity.netcode.gameobjects` (bản 2.x tương thích Unity 6000.3) + `com.unity.transport`. Người dùng đã đồng ý thêm gói mạng (2026-12-03). **Không** đổi phiên bản gói khác, không đổi render pipeline / Input System.
- Không biến Player hiện có thành NetworkObject. Dùng `NetPlayerProxy` bám theo Player cục bộ (xem ROADMAP_REQ).
- Code mạng trong `Assets/BlackwoodManor/Scripts/Net/` (namespace `Blackwood.Net`). Chế độ một người khi không bật mạng phải chạy y như trước.

## Việc
1. Thêm 2 gói qua Package Manager (MCP `manage_packages` hoặc sửa `Packages/manifest.json` rồi resolve); ghi phiên bản vào báo cáo.
2. `BW_NetworkManager` trong `BW_Main` (NetworkManager + UnityTransport, cổng 7777, ConnectionApproval tối đa 2 người); dựng bằng một công cụ Editor mới `Editor/BlackwoodNetBuilder.cs` (menu `Blackwood/Build/Net Setup`) + áp lên `BW_Main` đang mở.
3. **Sảnh co-op** từ menu chính: nút "Chơi cùng bạn" → bảng: "Tạo phòng (Host)", "Vào phòng" (ô nhập IP, mặc định 127.0.0.1), trạng thái kết nối, "Huỷ". Phong cách `UIKit`, chữ trong `BW_TextTable` vi+en. Host = Evelyn, người vào = Alex (`PlayerCharacter`). Vào phòng xong cả hai vào game bản B (slot save riêng cho co-op: **không ghi slot 0/1**; dùng slot 2 khi test).
4. `NetPlayerProxy` (prefab mạng ở `Prefabs/Net/`): NetworkObject + NetworkTransform (owner authority) bám vị trí/hướng camera Player cục bộ; trên máy người kia hiện thân nhân vật (tái dùng model Alex/Evelyn có sẵn, không sửa asset gốc) + đèn spot riêng phản ánh trạng thái bật đèn pin của chủ (đọc `FlashlightItem` chỉ đọc) + animation đi/đứng đơn giản. Trên máy chủ sở hữu: ẩn proxy của chính mình.
5. Rời phòng / mất kết nối: về menu chính, toast lý do; không treo.
6. Kiểm 2 người trên 1 máy: dùng **Multiplayer Play Mode** (gói `com.unity.multiplayer.playmode` nếu cần thêm — ghi rõ) hoặc build Windows phụ chạy song song Editor. Ghi cách làm vào báo cáo.

## Kiểm tra (slot 2, không `GameFlow.Set` từ code test)
- Ảnh `Temp/Blackwood/n1/`: `n1_lobby.png` (bảng sảnh), `n1_host_sees_client.png` (góc nhìn host thấy thân Alex), `n1_client_sees_host.png` (góc nhìn client thấy Evelyn, có đèn pin của host), `n1_disconnect.png` (về menu + toast).
- Chế độ một người: Ván mới vẫn vào game, `BlackwoodM0Playtest` đường Ollie vẫn in `PLAYTEST OLLIE FREED`.
- EditMode `Blackwood.Tests` Failed = 0; Console 0 lỗi; hoàn tác font SDF.
- Báo cáo `N1_gemini_report.md` (in dòng `NET TWO PLAYERS CONNECTED` lấy từ log thật); cổng `orch_gate.py check N1` PASS.
