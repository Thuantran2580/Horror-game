# Mẫu kế hoạch một vòng (cho Codex / người lập kế hoạch)

Chép khung dưới thành `Docs/Blackwood/Orchestration/<R>_plan.md`. Viết tiếng Việt, cụ thể tới tên file/đối tượng/toạ độ. Người thực hiện (Gemini) làm **đúng** kế hoạch — điều gì không ghi thì nó sẽ không làm, điều gì mơ hồ thì nó sẽ đoán.

```markdown
# <R> — <tên ngắn>

Người lập: <ai> · Người làm: **Gemini 4 Neon <Medium|High>** · Ngày: <YYYY-MM-DD> · Chạy sau <vòng trước> đã commit.
Đầu vào: <báo cáo/bản chấm vòng trước cần đọc>, `LESSONS.md`, <file dữ liệu chỉ đọc>.
Code chính: <file:hàm liên quan — tra bằng git grep trước khi viết>.

## Quyết định đã chốt (không bàn lại)
- <các lựa chọn thiết kế đã quyết, để Gemini không tự đổi>

## Việc
1. <việc 1 — đầu ra kiểm được>
2. ...
(≤ 6 việc. Mỗi việc nói rõ: sửa ở công cụ dựng (Builder) **và** áp lên BW_Main đang mở bằng chỉnh sửa hẹp; chữ hiển thị vào `BW_TextTable` vi+en; tham số vào ScriptableObject config.)
N. `BlackwoodM0Playtest`: đường chạy mới trên **slot 2**, in `PLAYTEST <X>`; các dòng PLAYTEST cũ vẫn phải in.
N+1. EditMode test cho phần logic thuần mới.

## Kiểm tra (Play, slot 2, không `GameFlow.Set` từ code test)
- Ảnh 1920×1080 trong `Temp/Blackwood/<r>/`: `<r>_a.png` (<phải thấy gì>), ...
- EditMode `Blackwood.Tests` Failed = 0; Console 0 lỗi; hoàn tác font SDF Unity tự ghi; `reg export/import` PlayerPrefs nếu chạy tới kết thúc.
- Báo cáo `<R>_gemini_report.md`; cổng `orch_gate.py check <R>` PASS.
```

## Gate (`<R>_gate.json`) — chép `R9_gate.json` rồi sửa
- `allowed`: thư mục/file được đổi (càng hẹp càng tốt) + `Docs/Blackwood/Orchestration/<R>_gemini_report.md`.
- `forbidden`: giữ nguyên danh sách cấm (ThirdParty, Scenes/Source, GhostAI, FlashlightItem, PlayerArmIK, Children data, StorySpec v11, Packages, ProjectSettings).
- `ignore`: giữ font SDF + bin/obj; thêm file của luồng khác nếu chạy song song.
- `must_change`: file chắc chắn phải đổi (vd. Builder, Playtest, báo cáo).
- `images`: `glob`, `min`, `fresh` = đúng tên ảnh trong kế hoạch.
- `report_md.must_contain`: các dòng `PLAYTEST ...`, tên model/asset chính, `run_tests`, `Passed`, `slot 2`; `must_not_match` giữ nguyên.

## Lỗi hay gặp (xem thêm LESSONS.md)
- Chép prompt/gate của vòng khác mà quên sửa luật riêng → mâu thuẫn. Luôn dùng `prompts/executor.txt` qua `orch_run.py`.
- Đường dẫn `forbidden` sai (file không tồn tại) → luật cấm vô tác dụng.
- Kế hoạch đòi "ảnh" mà không nói phải thấy gì → ảnh không chứng minh được gì.
- Vòng quá lớn (> 6 việc) → Gemini hết hạn mức giữa chừng; tách a/b.
