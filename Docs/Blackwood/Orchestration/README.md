# Quy trình 3 vai — kịch bản v11

| Vai | Ai | Làm gì | Ghi ra |
|---|---|---|---|
| Lập kế hoạch | Claude Opus 5.5 (Claude Code) | Chia việc theo vòng, viết yêu cầu + tiêu chí nghiệm thu, đọc kết quả kiểm tra, quyết định vòng sau, commit khi đạt. Chỉ đọc báo cáo/review, không tự mở file lớn (để Gemini/Sonnet đọc) | `R<n>_plan.md` |
| Thực hiện | Gemini 4 Neon qua `agy` | Làm đúng `R<n>_plan.md` qua Unity MCP, tuân thủ `GEMINI.md`, `CLAUDE.md`, `.agents/skills/unity-mcp-workflow/SKILL.md`, tự kiểm thử | code/asset + `R<n>_gemini_report.md` + ảnh/JSON trong `Temp/Blackwood/v11/` |
| Kiểm tra độc lập | Claude Sonnet 5.5 qua `agy --mode plan` (chỉ đọc, có Unity MCP, không thấy suy luận của Opus/Gemini) | So kế hoạch với kết quả thật (git diff, code, ảnh, JSON, scene), chấm từng tiêu chí ĐẠT/KHÔNG ĐẠT, chỉ ra chỗ sai | `R<n>_review.md` (Opus ghi file từ kết quả in ra) |

## Chọn model theo chi phí (quyết định 2026-12-02)

Hạn mức Antigravity tách 2 nhóm: **Gemini** và **Claude/GPT** — cả hai không trừ token Claude Code. Xem còn bao nhiêu: `agy usage`.

**Chọn mức Gemini theo độ khó của việc** (Opus quyết định khi viết kế hoạch, ghi vào dòng "Người làm"):

| Mức | Model (`--model`) | Dùng khi |
|---|---|---|
| Low | `gemini-4-neon-low` | Chỉ chạy lại: menu dựng/`Report()`, test, chụp lại ảnh không đổi vật, hoàn tác file |
| Medium | `gemini-4-neon-medium` | Vòng sửa ≤ 3 mục cụ thể, khoanh vùng (đổi số, chụp lại, sửa vài dòng code); không cần phán đoán không gian mới |
| High | `gemini-4-neon-high` | Vòng mới có code/công cụ mới; đặt vật cần phán đoán không gian; vòng sửa phải ra quyết định (dời vị trí, chọn chỗ khác) |
| XHigh | `gemini-4-neon-xhigh` | Chỉ khi cùng một vòng đã trượt 2 lần, hoặc thuật toán khó |

| Việc khác | Model (`--model`) | Khi nào nâng |
|---|---|---|
| Kiểm tra độc lập | `claude-sonnet-5-5-medium` (`--mode plan`) | `claude-sonnet-5-5-high` nếu review mâu thuẫn với báo cáo mà chưa rõ ai đúng |
| Lập kế hoạch | Opus 5.5 trong Claude Code | — |
| Không dùng | Orchestrator (trùng vai lập kế hoạch), Carbon/Hydrogen (chưa đo chi phí và độ tuân thủ skill) | — |

**Dự phòng người chấm (người dùng cho phép 2026-12-02):** khi hạn mức Claude của Antigravity (5 giờ) dưới ~15% hoặc hết, Opus giao chấm cho **subagent Sonnet trong Claude Code** (Agent tool, `model: sonnet`) với cùng prompt chấm và cùng luật chỉ đọc. Subagent này không có Unity MCP: nó dựa vào kết quả cổng, file báo cáo, `git diff` và ảnh; tiêu chí cần đo trên scene thật thì ghi "chưa kiểm trực tiếp", hoặc Opus chạy một truy vấn Unity chỉ đọc bằng `agy` model Gemini Low rồi đưa kết quả cho nó. Cách này tốn token Claude Code, nên chỉ dùng khi hết hạn mức Antigravity.

Nếu hạn mức Gemini 5 giờ dưới ~15%: có thể chuyển người thực hiện sang **Claude Sonnet 5.5 qua `agy`** (có Unity MCP, cùng prompt + đoạn CONTEXT nói vòng đã làm dở) — **nhưng rất đắt**: đo 2026-12-02, một vòng R5a (Sonnet High, 13 phút) tiêu **100% hạn mức Claude 5 giờ và ~50% hạn mức tuần**. Vì vậy chỉ dùng cho **vòng ngắn, ≤ 3 mục**, mức **Medium**, và chỉ khi hạn mức Claude tuần > 40%; vòng lớn thì chờ Gemini đặt lại (`-r <conversation>`). Người chấm khi đó dùng subagent Sonnet trong Claude Code (không có Unity).

## Vòng lặp

plan + `<vòng>_gate.json` (tiêu chí máy đọc) → `orch_gate.py snapshot <vòng>` → Gemini làm, **tự chạy `orch_gate.py check <vòng>` tới khi PASS** rồi mới viết báo cáo → Opus chạy lại cổng (0 token LLM; FAIL thì trả thẳng về Gemini, không gọi Sonnet) → Sonnet chỉ chấm phần cần mắt/phán đoán (ảnh, cốt truyện, hậu quả gameplay) → Opus đọc review → **Opus chấm điểm từng vai + thêm bài học vào `LESSONS.md`** → (sửa: `R<n>b_plan.md`) hoặc (đạt: commit, sang vòng sau).

Mọi vai đọc `LESSONS.md` trước khi bắt đầu một vòng; không lặp lại lỗi đã ghi ở đó.

Gemini **không commit, không push**. Chỉ Opus commit, và chỉ các file thuộc vòng đó (cây làm việc còn nhiều thay đổi cũ chưa commit của người khác — không gộp vào). Sonnet không sửa file nào.
