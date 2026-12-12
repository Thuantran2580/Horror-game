# L1 — Logic thuần bản B, test bằng dotnet ngoài Unity (luồng song song)

Người lập: Claude Opus 5.5 · Người làm: **Gemini 4 Neon Medium** · Ngày: 2026-12-02
Chạy **song song** với agent đang giữ Unity. Vì vậy:
- **KHÔNG gọi tool `unityMCP`**, không vào Play, **không tạo/sửa/xóa file trong `Assets/`** (Unity sẽ tự biên dịch lại và phá phiên của agent kia). Code mới viết ở `Tools/StoryLogic/` — vòng R4 (có Unity) sẽ chuyển vào `Assets/BlackwoodManor/Scripts/Story/`.
- Được **đọc** mọi file trong `Assets/` và có thể tham chiếu chỉ-đọc (`<Compile Include="..\..\Assets\...\X.cs" Link=...>`) file thuần C# có sẵn nếu nó không dùng `UnityEngine`.

## Bối cảnh
`ROADMAP_B.md` (2 ngày, Ollie + Toby, chỉ Bà Peake, kết Siêu Thoát / thua). Luật gốc: `Docs/Blackwood/story_data_v11.json` (`RULES`, `DAY_TIMELINE`, `CHILDREN`). Đã có `Assets/BlackwoodManor/Scripts/Story/StoryLoopModel.cs`, `StorySpecTypes.cs`, `StorySpecValidator.cs` — **đọc trước**, mở rộng/tái dùng, không viết trùng.

## Việc
1. `Tools/StoryLogic/StoryLogic.csproj` (net8.0 hoặc netstandard2.1 — chọn cái build được với SDK có trên máy; C# ≤ 9 để Unity dùng lại được) + `Tools/StoryLogic.Tests/` (NUnit, `dotnet test`).
2. Lớp thuần, namespace `Blackwood.Story`, **không** `using UnityEngine`:
   - `BuildConfig`: số ngày (B = 2), danh sách em đang bật (B = ollie, toby), các hằng từ `RULES` (counter 3 lần/đêm, nạp lại lúc bình minh, chết mất 2 giờ, quái không săn ban ngày, không vào Nhà Hale).
   - `GameClock`: giờ trong game, 5 khung giờ theo `DAY_TIMELINE`, chuyển ngày/đêm, ngủ ở giường → sáng hôm sau, chết → +2 giờ (không bỏ đêm).
   - `ChildRelease`: máy trạng thái 4 giai đoạn của một em → giải thoát (manh mối ★ đủ, vật gọi hồn đã dùng, di vật đặt vào đốm sáng, chỉ ban đêm…) theo dữ liệu em (`clues`, `counter`, `relic`, `action`).
   - `CounterUses`: số lần dùng vật gọi hồn mỗi đêm (3), nạp lại lúc bình minh.
   - `Outcome`: thắng khi mọi em đang bật đã giải thoát trước bình minh sau đêm cuối; thua khi tới bình minh sau đêm cuối (B: sau đêm 2).
   (Nếu `StoryLoopModel` đã có phần nào, mở rộng nó — có thể bằng cách sao chép vào `Tools/StoryLogic/` với tên lớp mới và ghi rõ trong báo cáo vòng R4 cần thay thế file nào.)
3. Test NUnit phủ: chuyển 5 khung giờ; ngủ → sáng; chết +2h không bỏ đêm; counter 3 lần + nạp lại; Ollie đi đủ 4 giai đoạn → giải thoát; thiếu điều kiện thì không giải thoát; thắng khi cả 2 em giải thoát trong đêm 2; thua lúc bình minh sau đêm 2; cấu hình 5 ngày vẫn chạy đúng (không hard-code 2).
4. `dotnet test` xanh hết. Ghi `Docs/Blackwood/Orchestration/L1_gemini_report.md`: file đã tạo, API công khai, bảng test (tên, đạt), chỗ đọc từ `story_data_v11.json`, những gì R4 cần làm để đưa vào Unity.

Đọc `Docs/Blackwood/Orchestration/LESSONS.md` trước. Chạy `python -I -X utf8 Tools/Orchestration/orch_gate.py check L1` trước khi kết thúc, tới khi PASS. Dán kết quả `dotnet test` vào báo cáo.
