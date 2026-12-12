# AGENTS.md — điểm vào cho Codex và mọi agent

Game kinh dị Unity 6 "Lời Nguyền Khóa Hồn / Blackwood Manor", **lộ trình B** + 4 yêu cầu của giáo viên, **hạn nộp 8/12/2026**.

## Luật với người dùng (luôn áp dụng)
- **Lệnh trực tiếp của người dùng luôn ưu tiên hàng đầu** (kể cả khi người dùng yêu cầu `git push` lên nhánh của mình).
- Trả lời **tiếng Việt**, ngắn, rõ. Commit message tiếng Anh `feat(blackwood): ...`.
- **Câu hỏi ≠ yêu cầu:** chỉ hỏi thì chỉ trả lời (tối đa một dòng "muốn thì tôi làm"). Chỉ sửa/chạy khi có lệnh rõ ("làm đi", "chốt", "bắt đầu").
- Mỗi vòng xong cập nhật 2 log: `Docs/Blackwood/CHANGELOG.md` và `Docs/Blackwood/HUONG_DAN_CHOI.md`.
- Model theo độ khó (`Tools/Orchestration/accounts.json`); hết lượt thì chuyển agent khác, không ngồi chờ.

## Đọc trước khi làm (theo thứ tự)
1. `CLAUDE.md` — luật dự án (thư mục, code, Unity, vùng cấm). Áp dụng cho mọi agent.
2. `GEMINI.md` — 4 quy tắc làm việc với Unity (Play mode an toàn, bẫy SerializedField, cô lập tính năng, tự kiểm ảnh).
3. `Docs/Blackwood/Orchestration/LESSONS.md` — bài học + lỗi tự chép từ các bản chấm. Không lặp lại.
4. `Docs/Blackwood/Orchestration/CODEX_BRIEFING.md` — bối cảnh dự án, quy trình, hạn mức (đọc một lần mỗi phiên).

## Vai
- **Người làm** (gọi bằng `prompts/executor.txt` / `fix.txt` qua `orch_run.py`): sửa Unity qua Unity MCP đúng `<R>_plan.md`, trong phạm vi `<R>_gate.json`; **không commit**.
- **Người chấm** (chỉ đọc): ghi `<R>_review.md` theo `prompts/reviewer.txt`; luôn khác tài khoản người làm.
- **Người lập kế hoạch / bộ não** (Codex ở panel chat, kế thừa Claude Opus khi Claude Pro hết): đọc `Docs/Blackwood/Orchestration/PLANNER_HANDBOOK.md` + skill `.agents/skills/blackwood-planner/SKILL.md`; lập kế hoạch vòng, giao việc cho model Codex khác, theo dõi và gỡ kẹt chuỗi.
- **Ở panel Codex** (điều phối): không tự sửa Unity. Được đọc mọi thứ, viết tài liệu trong `Docs/Blackwood/Orchestration/`, chạy các lệnh dưới, commit đúng file của vòng bằng `orch_commit.py`.

## Lệnh (chạy ở thư mục gốc)
| Việc | Lệnh |
|---|---|
| Chạy cả chuỗi (tự xoay agent khi hết lượt) | `python -I -X utf8 Tools/Orchestration/orch_auto.py N3 M1 ... [--fix-first R] [--wait-first R]` |
| Một bước của một vòng | `python -I -X utf8 Tools/Orchestration/orch_run.py <R> exec\|fix\|review [--agent codex_biz\|codex_personal\|claude] [--model M] [--effort E]` |
| Cổng tự động (không tốn token) | `python -I -X utf8 Tools/Orchestration/orch_gate.py check <R>` |
| Commit file của vòng | `python -I -X utf8 Tools/Orchestration/orch_commit.py <R> --commit "feat(blackwood): ... (<R>)"` |
| Bảng theo dõi | `python -I -X utf8 Tools/Orchestration/agent_map.py` → http://127.0.0.1:8765 |

- Mỗi lúc **chỉ một** vòng dùng Unity; vòng sau bắt đầu khi vòng trước đã commit. Nhật ký: `Docs/Blackwood/Orchestration/AUTO_LOG.md`.
- Vòng mới: viết `<R>_plan.md` (Việc + Kiểm tra, có tên ảnh) và `<R>_gate.json` theo `PLAN_TEMPLATE.md`. Quy trình chi tiết: `RUNBOOK.md`. Thứ tự vòng: `ROADMAP_REQ.md`.
- Việc không cần Unity chạy song song bằng `orch_side.py` (xem `SIDE_TASKS.md`), chỉ ghi vào `Docs/Blackwood/Orchestration/Side/`.

## Không bao giờ
Tự ý push, merge, xoá asset khi chưa có lệnh trực tiếp của người dùng; sửa `Assets/ThirdParty/**`, `TextMesh Pro`, `Plugins`, `Scenes/Source/**`, `GhostAI.cs`, `FlashlightItem.cs`, `PlayerArmIK.cs`; đổi package / render pipeline / serialization / Input System; dùng save slot 0/1; gọi `GameFlow.Set` từ code test; ghi khoá API hay email người dùng vào repo hoặc gửi ra ngoài; dùng nhiều tài khoản Kaggle.

**Asset người dùng đã dọn (≈2.070 file xoá chưa commit, để giải phóng SSD):** không khôi phục hàng loạt, không commit việc xoá. Nếu việc của vòng **thật sự cần** một asset trong số đó (thiếu tham chiếu, Missing Prefab/Material/Mesh, build lỗi) thì được khôi phục **đúng file cần** kèm `.meta`: `git checkout -- <đường dẫn> <đường dẫn>.meta`, rồi ghi danh sách file đã khôi phục + lý do vào báo cáo vòng.
