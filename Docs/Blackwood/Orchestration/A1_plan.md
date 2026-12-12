# A1 — AI: hồn trẻ em trò chuyện bằng LLM + đạo diễn AI cho Bà Peake + tài liệu AI

Người lập: Claude Opus 5.5 (viết sẵn 2026-12-03) · Người làm: **Gemini 4 Neon Medium** · Chạy sau M1 đã commit (hoặc sau N3 nếu bỏ M1).
Đầu vào: `ROADMAP_REQ.md`, `Docker/docker-compose.yml` (dịch vụ `ollama` viết sẵn), `Child_*.asset` (chỉ đọc — tính cách, câu thoại, cái chết của từng em), `LESSONS.md`.

## Quyết định đã chốt
- LLM chạy **cục bộ** bằng Ollama (trong Docker), model nhỏ (mặc định `qwen2.5:1.5b`, đổi được bằng config). **Không** dùng khoá API trả phí, không gửi dữ liệu người dùng ra ngoài.
- Đường gọi: client → **server game** (ServerRpc) → Ollama (`http://ollama:11434` trong compose; `http://127.0.0.1:11434` khi chơi Host/đơn) → trả lời về client. Một người chơi không có Ollama ⇒ **câu thoại dự phòng** lấy từ `Child_*.asset`/`BW_TextTable` — game không bao giờ kẹt vì LLM.
- Tham số (URL, model, timeout 8 s, số token tối đa ~80, nhiệt độ) trong ScriptableObject `Data/Configs/BW_AIConfig.asset`.

## Việc
1. **Trò chuyện với hồn trẻ em:** khi đốm sáng của em ở giai đoạn ≥ NhanRa (đã gọi đúng tên), có thêm lựa chọn `[Q] Hỏi em…` → ô nhập câu hỏi (bàn phím/ bàn phím ảo trên Android) → trả lời hiện như phụ đề thoại của em. Prompt hệ thống dựng từ dữ liệu em (tên, tuổi, tính cách, cái chết, nguyện vọng, 5 câu thoại mẫu), yêu cầu trả lời tiếng Việt (hoặc theo ngôn ngữ game), ≤ 2 câu, giọng trẻ con sợ hãi, **không** tiết lộ lời giải ngoài manh mối người chơi đã có (truyền danh sách manh mối đã đọc). Lọc đầu ra: cắt dài, bỏ ký tự font thiếu.
2. **Đạo diễn AI (AI Director)** cho Bà Peake — logic thuần `AI/HorrorDirector.cs` (có test): theo dõi căng thẳng (số lần suýt bị bắt, thời gian từ lần gặp cuối, số người chơi còn sống, pin đèn) → điều chỉnh tham số tuần tra của bà trong giới hạn config (tốc độ ±15 %, tần suất đi qua phòng người chơi, thời gian nghỉ). Không sửa `GhostAI.cs`; `HousekeeperAI` chỉ đọc tham số từ director. Trên server khi co-op.
   - **Tăng độ khó theo số người chơi (người dùng chốt 2026-12-03):** khi co-op 2 người, director nhân hệ số cho Bà Peake — tốc độ đi tuần/đuổi ×1,15, bán kính nghe ×1,3, tầm nhìn ×1,1, thời gian nghỉ giữa các điểm tuần ×0,7, thời gian bị chói đèn ×0,8; mục tiêu ưu tiên = người chơi **ở một mình** (xa người kia > 12 m) hoặc ồn hơn. Các hệ số nằm trong `BW_AIConfig` (nhóm "Co-op"), có thể chỉnh; chơi đơn = hệ số 1. Áp ngay khi số người đổi (người thứ 2 vào/thoát). Logic thuần, có test (1 người → 1,0; 2 người → đúng hệ số; chọn mục tiêu ở một mình).
3. **Bảng gỡ lỗi AI** (phím F3, chỉ bản Development): trạng thái FSM của Bà Peake, mức căng thẳng, tham số director, thời gian trả lời LLM gần nhất.
4. **Tài liệu `Docs/Blackwood/AI_REPORT.md`** (tiếng Việt, cho giáo viên): (a) AI kẻ thù — sơ đồ FSM Bà Peake (Patrol/Suspicious/Hunt/Search/Stunned…, lấy đúng tên trạng thái trong code), NavMesh, nghe tiếng động, phản ứng đèn pin (`LightExposure`); (b) đạo diễn AI; (c) LLM hồn trẻ em — kiến trúc, prompt, dự phòng, bảo mật; (d) AI dùng trong quá trình làm game (Claude/Gemini/Codex điều phối 3 vai, Tripo/TRELLIS dựng model 3D, ElevenLabs giọng nói) — tham chiếu `Docs/Blackwood/Orchestration/`.
5. Kiểm với Ollama thật: `docker compose -f Docker/docker-compose.yml up -d ollama` rồi `docker exec` kéo model; hỏi 3 câu với Ollie, ghi nguyên văn câu hỏi/trả lời + thời gian vào báo cáo. Tắt Ollama, hỏi lại ⇒ câu dự phòng.

## Kiểm tra (slot 2)
- Ảnh `Temp/Blackwood/a1/`: `a1_ask_ollie.png` (ô hỏi), `a1_llm_answer.png` (câu trả lời LLM hiện như phụ đề), `a1_fallback.png` (không có Ollama → câu dự phòng), `a1_ai_debug.png` (bảng F3).
- Báo cáo có dòng `LLM OK` (kèm thời gian ms) và `LLM FALLBACK OK`; EditMode test cho `HorrorDirector` (cả hệ số co-op) + dựng prompt. Báo cáo có dòng `DIRECTOR COOP speed=<hệ số> hearing=<hệ số> target=<lý do>` lấy từ một lượt Host + Virtual Player (Multiplayer Play Mode) thật. Failed = 0; Console 0 lỗi.
- Báo cáo `A1_gemini_report.md`; cổng `orch_gate.py check A1` PASS.
