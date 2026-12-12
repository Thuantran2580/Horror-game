# ROADMAP REQ — Yêu cầu của giáo viên: AI · Multiplayer · Mobile + PC · Docker

Viết: 2026-12-03 bởi Claude Opus 5.5 · Hạn: 8/12/2026. Lựa chọn của người dùng (2026-12-03):
- **AI:** cả hai — AI kẻ thù có sẵn (Bà Peake: FSM, NavMesh, nghe tiếng động, sợ đèn pin) **nâng thêm** "đạo diễn AI" + **một tính năng LLM** (hồn trẻ em trả lời câu hỏi, Ollama cục bộ trong Docker, không khoá API).
- **Multiplayer:** **co-op 2 người tối thiểu** (Evelyn + Alex), Netcode for GameObjects.
- **Mobile + PC:** **Android .apk chơi được** (nút cảm ứng, đồ hoạ nhẹ) + Windows .exe.
- **Docker:** **server multiplayer** Linux headless trong Docker (+ dịch vụ Ollama trong cùng docker-compose).

## Kiến trúc (chốt)
```
 [PC client .exe] ─┐                       docker-compose
 [Android .apk] ───┼── UDP 7777 ──► [game-server: Unity Linux Dedicated Server, headless]
                   │                     │  HTTP (mạng nội bộ compose)
                   │                     └──► [ollama: model nhỏ, vd qwen2.5:1.5b]
 Chơi LAN nhanh: 1 máy làm Host (server + client), không cần Docker; LLM khi đó gọi Ollama ở localhost hoặc dùng câu thoại dự phòng.
```
- **Server có thẩm quyền:** logic cốt truyện (`StoryLoopState`, `M0SliceController`), thời gian ngày/đêm, Bà Peake chỉ chạy trên server. Client gửi tương tác bằng ServerRpc, nhận trạng thái.
- **Không biến Player hiện có thành prefab mạng** (rig + IK phức tạp, đèn pin cấm sửa): mỗi máy giữ Player cục bộ của mình; một **`NetPlayerProxy`** (NetworkObject + NetworkTransform) bám theo Player cục bộ và hiện **hình người kia** (thân Alex/Evelyn có sẵn) trên máy còn lại. Trạng thái đèn pin của người kia: proxy đọc `FlashlightItem` (chỉ đọc) rồi bật một đèn spot riêng trên proxy.
- **Bà Peake:** NetworkObject đặt sẵn trong scene + NetworkTransform + đồng bộ Animator; trên client tắt `HousekeeperAI`/NavMeshAgent. Bà săn người chơi gần nhất / nghe tiếng của cả hai.
- Chế độ một người chơi (bản B) **vẫn chơi được** khi không bật mạng — mọi code mạng chỉ chạy khi `NetworkManager` đang chạy.

## Thứ tự & ngân sách hạn mức
Hạn mức Gemini tuần còn ~42% (đo 3/12 00:56, đặt lại 9/12 14:00) ≈ 6–7 vòng. Toàn bộ dưới đây ≈ 10–11 vòng ⇒ **không đủ nếu chỉ dùng Gemini**. Cách bù:
1. Phần **không cần Unity** (Dockerfile, docker-compose, tài liệu AI, kịch bản build) Claude/Codex viết sẵn → Gemini chỉ build và kiểm.
2. Gộp/bỏ: R9 (chơi thử bản đơn) gộp vào vòng cuối **F** (chơi thử đơn + co-op + Android + Docker).
3. Nếu vẫn thiếu: nâng gói Gemini/Antigravity, hoặc Codex viết code C# trước rồi Gemini chỉ biên dịch/sửa/kiểm (vòng ngắn, Medium).

| # | Vòng | Model | Nội dung | Ghi chú |
|---|---|---|---|---|
| 1 | R6 | High | Toby (đang chạy) | |
| 2 | R7 | Medium | 2 ngày + thua lúc bình minh | |
| 3 | R8 | Medium | 2 kết thúc + credits | |
| 4 | **N1** | High | Netcode: gói, NetworkManager, sảnh Host/Join, `NetPlayerProxy`, 2 người thấy nhau | cần đồng ý thêm gói (đã đồng ý qua lựa chọn multiplayer) |
| 5 | **N2** | High | Server có thẩm quyền: cốt truyện, Bà Peake, tương tác qua RPC, chết/hồi sinh từng người, HUD client | |
| 6 | **N3** | Medium | Build Linux Dedicated Server + chạy trong Docker (file Docker viết sẵn) + PC client kết nối | **người dùng cài module "Linux Dedicated Server Build Support" trước** |
| 7 | **M1** | High | Android: nút cảm ứng, chất lượng mobile, UI co giãn, build .apk, kết nối server | kiểm Android SDK/JDK của Unity |
| 8 | **A1** | Medium | LLM hồn trẻ em (qua server → Ollama, dự phòng câu thoại có sẵn) + đạo diễn AI cho Bà Peake + tài liệu AI | |
| 9 | **F** | High | Chơi thử cuối: đơn (thắng/thua), co-op 2 client qua Docker, Android build chạy, đo FPS | thay R9 |
| 10 | U2 | người dùng | chơi thử | |
| 11 | R10 | Medium | sửa theo góp ý + gói nộp (exe, apk, docker) | |

## Việc người dùng phải làm (không agent nào làm thay được)
1. **Unity Hub → Installs → 6000.3.21f1 → Add modules:** "Linux Dedicated Server Build Support" (và "Linux Build Support (Mono)" nếu Hub yêu cầu). Kiểm "Android Build Support" có kèm **OpenJDK** và **Android SDK & NDK Tools**.
2. Docker Desktop đang chạy (đã cài).
3. Ollama: không cần cài trên Windows — chạy trong Docker. Lần đầu tải model ~1 GB.
4. Điện thoại Android (tuỳ chọn): bật "Gỡ lỗi USB" nếu muốn cài thử .apk; không có máy thật thì kiểm bằng Device Simulator của Unity.
