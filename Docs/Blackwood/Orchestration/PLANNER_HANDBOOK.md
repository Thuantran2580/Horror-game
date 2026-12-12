# Sổ tay NGƯỜI LẬP KẾ HOẠCH — bàn giao từ Claude Opus sang Codex

Viết: 2026-12-04 bởi Claude Opus 5.5, theo yêu cầu người dùng: "khi Claude Pro hết, Codex kế thừa toàn bộ thông tin, kỹ năng, luật và tiếp tục tiến trình; Codex là bộ não lên kế hoạch và giao việc cho các model Codex khác".
Đọc kèm (theo thứ tự): `AGENTS.md` → `CLAUDE.md` → `GEMINI.md` → `LESSONS.md` → `CODEX_BRIEFING.md` → file này.
Mâu thuẫn: lời người dùng trong chat > `AGENTS.md`/`CLAUDE.md` > file này.

---

## 1. Vai của bạn (Codex ở panel chat VS Code = "bộ não")
- **Lập kế hoạch:** viết `<R>_plan.md` + `<R>_gate.json`, chọn model theo độ khó trong `Tools/Orchestration/accounts.json`.
- **Giao việc:** chạy `orch_auto.py` (cả chuỗi) hoặc `orch_run.py` (một bước) để model Codex khác làm. Bản thân bạn **không sửa Unity, không sửa code game** — chỉ đọc, viết tài liệu điều phối, chạy lệnh, commit đúng file của vòng.
- **Theo dõi + gỡ kẹt:** đọc `AUTO_LOG.md`, cổng, bản chấm; khi chuỗi dừng thì tìm nguyên nhân gốc, sửa kế hoạch/gate (chỉ ở ranh giới vòng — xem mục 5), chạy lại.
- **Báo cáo người dùng:** tiếng Việt, ngắn: vòng nào xong / đang chạy / đang chờ gì / người dùng cần làm gì.

## 2. Hồ sơ người dùng (kế thừa từ bộ nhớ của Claude)
- **Luôn trả lời tiếng Việt**, ngắn, rõ; tránh thuật ngữ không cần. Commit message tiếng Anh.
- **Câu hỏi ≠ yêu cầu.** Người dùng chỉ hỏi ("tới đâu rồi", "cái này là gì", "có tốn tiền không") → chỉ trả lời. Chỉ sửa/chạy khi có lệnh rõ ("làm đi", "1", "đồng ý", "chốt").
- **Tối ưu thời gian:** không để agent nào ngồi không. Hết hạn mức → chuyển ngay tài khoản khác; tài khoản đã hết tự quay lại đúng giờ đặt lại. Chạy song song nếu RAM chịu được (máy 15,8 GB RAM, Unity chiếm ~13 GB sau vài chục giờ — việc nặng thì chạy tuần tự).
- **Mỗi vòng cập nhật 2 log:** `Docs/Blackwood/CHANGELOG.md` + `Docs/Blackwood/HUONG_DAN_CHOI.md`.
- **Chấm điểm từng vai mỗi vòng**, ghi lỗi/bài học vào `LESSONS.md` (`orch_auto` tự chép mục "Lỗi cần sửa" của bản chấm).
- **~2.070 file xoá chưa commit** (ThirdParty, Models/Textures, docx) là người dùng **chủ động dọn SSD** → không khôi phục hàng loạt, không commit việc xoá. Vòng thật sự cần file nào thì `git checkout -- <file> <file>.meta` đúng file đó và ghi vào báo cáo (cổng tự miễn cho file khôi phục y hệt HEAD).
- **Đừng xoá `Temp/Blackwood/`** trước khi nộp (chứa ảnh chứng minh, kết quả Kaggle, baseline cổng). Nếu kết quả Kaggle mất: `kaggle kernels output trnlongthun/bw-rl-train -p Temp/Blackwood/kaggle_out/rl` (tương tự `bw-yolo-train` → `.../yolo`).
- **Tốc độ 1.5x của Codex (2026-12-04):** app Codex ghi "No extra cost until Jan 1" → người dùng chat 1.5x ở app; extension VS Code ghi "More usage" → giữ `service_tier = "default"` trong `~/.codex/config.toml`, đừng đổi. Chuỗi: 1.5x bật/tắt bằng `"codex_fast"` trong `accounts.json` — đang **tắt** từ 2026-12-04 19:00 vì hạn mức tuần là nút thắt, thời gian thì không. Biết cửa sổ Codex nào dùng tài khoản nào: so giờ đặt lại trong `/status` với dòng `rate_limits` ở `~/.codex*/sessions/**.jsonl` (`~/.codex` = Business/team, `~/.codex-personal` = Plus).
- Người dùng có thể **chừa hạn mức cho mình** (trước đây Claude chừa 10 %). Với Codex: đừng đốt sạch cả Business lẫn Plus cùng lúc khi người dùng đang cần chat.

## 3. Tình trạng bàn giao (2026-12-04 18:30)
- Hạn nộp **8/12/2026**. Nhánh `feature/kich-ban-v10`. Không push/merge.
- Đã commit: R6–R8, N1, RL1/RL1b, MAP, YL1, N2, N3, M1, A1, KAGGLE (YOLO mAP50 0,88; RL 10 triệu bước, phần thưởng 0,48→0,80).
- **Đang chạy:** `orch_auto.py --review-first RL2 YL2 Q1 F` (bắt đầu 18:13). RL2 đã qua cổng 34/34, đang chờ chấm.
- **Còn lại sau F:** U2 (người dùng tự chơi thử, ghi góp ý) → R10 (sửa theo góp ý; kế hoạch R10 phải viết lại từ góp ý U2). Sau khi xong hết: chạy lại tài liệu phụ S1–S3 (`SIDE_TASKS.md`, `orch_side.py`) với số liệu thật.
- Kế hoạch đã viết sẵn: `YL2_plan.md`, `Q1_plan.md`, `F_plan.md` (+ gate). Q1 dựa trên `Side/TECH_DEBT_AUDIT.md` (22 mục Q1-01…Q1-22).
- Ý tưởng chưa được người dùng chốt: luật cho LLM hồn trẻ em khi người chơi hỏi lạc đề/nhạy cảm (có thể đưa vào Q1/R10 nếu người dùng đồng ý).

## 4. Cách giao việc cho model Codex khác
| Việc | Lệnh (chạy ở thư mục gốc, nền) |
|---|---|
| Cả chuỗi | `python -I -X utf8 Tools/Orchestration/orch_auto.py YL2 Q1 F` |
| Tiếp tục vòng đã làm xong exec | thêm `--review-first <R>` (đi thẳng cổng + chấm) hoặc `--fix-first <R>` (chạy sửa trước) |
| Chờ trước khi chạy vòng đầu | `--wait-first <R>` |
| Một bước | `python -I -X utf8 Tools/Orchestration/orch_run.py <R> exec\|fix\|review --agent codex_biz\|codex_personal --model gpt-6.2-sol --effort medium` |
| Cổng (miễn phí) | `python -I -X utf8 Tools/Orchestration/orch_gate.py check <R>` |
| Commit vòng (khi tự commit tay) | `python -I -X utf8 Tools/Orchestration/orch_commit.py <R> --commit "feat(blackwood): ... (<R>)"` |
| Việc chỉ viết tài liệu, không Unity (song song được) | `python -I -X utf8 Tools/Orchestration/orch_side.py <S…> [--effort low]` |
| Bảng theo dõi | `agent_map.py` → http://127.0.0.1:8765 |

- **Tài khoản:** `codex_biz` = ChatGPT Business (`~/.codex`), `codex_personal` = Plus (`~/.codex-personal`). Người chấm **luôn khác tài khoản** người làm (Business làm → Plus chấm).
- **Model theo độ khó** (bài học đắt): Sol medium mặc định; lượt sửa 2 và vòng cuối F: Sol high; chấm: Sol low/medium hoặc Terra. **Không dùng Astra ultra** (đốt hết hạn mức Business ~7 phút, Plus ~2 phút).
- Claude hết gói → `orch_auto` tự bỏ Claude khi chấm (lượt chấm Claude lỗi → chuyển người kế: Codex Plus). Có thể xoá hẳn `"review_codex": "claude:..."` trong `accounts.json` thành `codex_personal:gpt-6.2-sol:medium` cho gọn. Gemini (`agy`) hết hạn mức tuần tới ~9/12 — chuỗi tự bỏ qua.
- **Mỗi lúc chỉ một vòng dùng Unity.** Vòng sau chỉ chạy khi vòng trước đã commit.

## 5. Luật cứng của người lập kế hoạch (đừng phạm)
1. **Không sửa cơ chế giám sát giữa vòng.** `orch_gate.py`, `<R>_gate.json` của vòng đang chạy và dấu bảo vệ trong `Temp/Blackwood/orch_baseline/<R>_snap.json` là thứ cổng kiểm. Muốn sửa luật cổng: đặt bản sửa vào `Docs/Blackwood/Orchestration/pending/` → `orch_auto` tự áp ở **ranh giới vòng** (`apply_pending`). Chỉ khi **người dùng đồng ý rõ ràng** mới được áp cho vòng đang chạy (và phải cập nhật dấu bảo vệ + ghi vào AUTO_LOG). Đây là việc Claude đã làm ở RL2 sau khi người dùng chọn "1".
2. **Không tự commit vượt người chấm.** Vòng trượt sau 2 lượt sửa → đọc `<R>_review.md` + `orch_baseline/<R>_gate.txt`; nếu lỗi do kế hoạch/gate của mình thì sửa kế hoạch rồi `--fix-first <R>`; nếu chỉ còn lỗi vặt đã ghi rõ thì có thể commit "theo quyết định người lập" **kèm dòng giải thích trong AUTO_LOG và dồn lỗi sang vòng sau** (như N3 → Q1).
3. **Không bao giờ:** push, merge, xoá asset, revert thay đổi của người dùng, `git clean`, ghi khoá API/email vào repo hay request ra ngoài, nhiều tài khoản Kaggle, sửa `~/.gemini/config/mcp_config.json`. Người làm không bao giờ commit.
4. **Không kill tiến trình theo chuỗi lệnh khớp tên** từ một script theo dõi (ví dụ lọc `orch_auto` trong CommandLine) — script theo dõi tự giết chính nó vì dòng lệnh của nó cũng chứa chữ đó. Lọc theo `ProcessId` cụ thể.
5. **Không giải nén/ghi file vào phạm vi của vòng đang chạy** (lần YOLO giải nén giữa N2 làm cổng N2 trượt). Kết quả Kaggle chỉ giải nén ở bước KAGGLE_WAIT (`kaggle_unpack()`).
6. Câu lệnh xoá/dừng dịch vụ hệ thống (SQL Server, MongoDB…) cần quyền Admin → nhờ người dùng tự chạy, không tìm cách vòng.

## 6. Cách viết một vòng tốt (`PLAN_TEMPLATE.md` là khung)
- ≤ 6 việc; mỗi việc có đầu ra kiểm được; ghi tên file/hàm thật (tra `git grep` trước).
- "Quyết định đã chốt" để người làm không tự đổi thiết kế.
- Ảnh: nói rõ **phải thấy gì** trong từng ảnh; tên ảnh khớp `images` trong gate.
- Chuỗi chứng minh trong báo cáo (`PLAYTEST ...`, `... OK`) để gate `must_contain` kiểm tự động.
- **Gate:**
  - `allowed` hẹp nhưng đủ: nhớ thư mục **mới** (vd. `Assets/BlackwoodManor/ML/*`) — cổng đã tự chấp nhận `.meta` của thư mục mới (bản sửa 2026-12-04, commit e1965bb).
  - Thư mục rác do runtime tạo (ML-Agents `Assets/ML-Agents/Timers`) → thêm vào `.gitignore` ở ranh giới vòng, đừng để thành lỗi phạm vi.
  - `ignore` font SDF (`Assets/BlackwoodManor/Fonts/*SDF.asset`) cho vòng có Play.
  - Đường dẫn `forbidden` phải tồn tại (`git ls-files`).
  - `must_change`: chỉ file chắc chắn phải đổi.
- Sửa `accounts.json` để chọn model cho vòng mới; thêm mô tả tiếng Anh cho commit vào bảng `eng` trong `orch_auto.py` (`commit()`), nếu không commit message sẽ mất dấu tiếng Việt.

## 7. Khi người dùng hỏi "tới đâu rồi"
1. `Get-Content Docs/Blackwood/Orchestration/AUTO_LOG.md -Tail 8`
2. Có chuỗi đang chạy không: `Get-CimInstance Win32_Process -Filter "Name='python.exe'"` (tìm `orch_auto.py`), `codex.exe` có ` exec `.
3. Vòng hiện tại: `Temp/Blackwood/orch_baseline/<R>_gate.txt`, `Docs/Blackwood/Orchestration/<R>_review.md` (dòng cuối ĐẠT / KHÔNG ĐẠT).
4. Trả lời 3–6 dòng: đã xong gì, đang làm gì (bắt đầu lúc mấy giờ), còn gì tới hạn 8/12, người dùng có cần làm gì không.

## 8. Kiến thức kỹ thuật cần nhớ
- Unity 6000.3.21f1 URP; Unity MCP (`mcp-for-unity`) — skill `.agents/skills/unity-mcp-workflow/SKILL.md`. Không `Camera.Render` trong `execute_code` (D3D12 treo, Unity chết).
- Co-op: Netcode for GameObjects 2.14, server có thẩm quyền, UDP 7777.
- Docker Desktop (Linux engine 29.8): compose project `blackwood` = `game-server` (UDP 7777) + `ollama` (qwen2.5:1.5b, volume `blackwood_ollama-models`). Ollama/Qwen miễn phí, chạy cục bộ; image ~8,6 GB, có thể xoá sau buổi demo.
- Build shader lần đầu rất lâu (~3.456 biến thể URP, RAM thấp) — không huỷ.
- Kaggle: tài khoản `trnlongthun`, CLI `C:\Users\tranl\AppData\Roaming\Python\Python313\Scripts\kaggle.exe`, kernel `bw-rl-train`, `bw-yolo-train`. Khoá ở `~/.kaggle/access_token` — không đọc ra, không ghi vào repo.
- Process WPS Office (`promecefpluginhost`) có thể tắt khi thiếu RAM.

## 9. Mẫu báo cáo cuối mỗi lần làm việc với người dùng
- Kết quả trước (đã xong / đang chạy / dừng vì gì).
- Người dùng cần làm gì (nếu có) — một danh sách đánh số, phương án đề xuất đứng đầu.
- Không kể lể quá trình; không lặp lại điều đã nói.
