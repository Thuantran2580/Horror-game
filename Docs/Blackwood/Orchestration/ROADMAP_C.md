# ROADMAP C — Mở rộng sau bản B (khi không còn Opus)

Viết sẵn: 2026-12-03 bởi Claude Opus 5.5. Dùng **sau khi bản B xong** (R10 đã commit).
Ai lập kế hoạch chi tiết: **Codex** (hoặc Claude nếu còn gói) — biến mỗi dòng "E…" dưới đây thành `E?_plan.md` + `E?_gate.json` theo `PLAN_TEMPLATE.md`, rồi chạy như `RUNBOOK.md` (Gemini làm, người khác chấm, `orch_commit.py`).

## Nguyên tắc
- Dữ liệu kịch bản v11 **đã đủ** 5 em / 5 ngày (`Data/Story/BW_StorySpec_v11.asset`, `Data/Story/Children/Child_*.asset`). Mở rộng = **bật thêm em/ngày trong cấu hình** + làm gameplay cho em đó, không viết lại cốt truyện.
- Tạo cấu hình mới `Data/Configs/BW_StoryCampaign_C.asset` (chép từ `_B`), **không sửa `_B`** — bản B ngắn vẫn chơi được.
- Mẫu cho một em: **R6** (Toby) là mẫu chuẩn — `R6_plan.md`, `R6_gemini_report.md`, component đốm sáng tổng quát. Mỗi em mới = một vòng giống R6.
- Mỗi vòng ≤ 6 việc. Vòng lớn tách a/b. Một lúc chỉ một vòng dùng Unity.

## Thứ tự đề xuất (rẻ → đắt)
| Vòng | Nội dung | Model | Phụ thuộc / rủi ro |
|---|---|---|---|
| **E0** | **Dọn cây làm việc**: hiện có ~2.500 file đổi chưa commit từ đợt tái cấu trúc cũ (xoá Gore/Models cũ, đổi converter…). Người dùng quyết: commit cả đợt (1 commit "restructure") hay hoàn tác từng nhóm. Không làm vòng E nào trước khi xong. | người dùng + Codex | **Bắt buộc trước**, vì `orch_commit.py` không tách được thay đổi cũ trong cùng file |
| **E1** | **Henry** (Kim, tầng 2, quái = Bà Peake) + **ngày 3**. Bật lại luật nguyện vọng Toby → Henry (`requireNextChildForWish=true` trong cấu hình C), đồng hồ lớn tầng 2 là chỗ của Henry. | High | Không cần quái mới. Waypoint tầng 2 của Peake đã có từ R6 |
| **E2** | **NavMesh mở rộng**: (a) tầng hầm `MapDuoiLongDat` cho Bà Peake (R3a mục #11, rủi ro #1 — bake `NavMeshSurface` riêng cho hầm, kiểm ~34 cửa); (b) sân/vùng sương ngoài trời cho quái mới. Nhớ `Physics.SyncTransforms()` trước `BuildNavMesh()`. | High | Bake lâu; kiểm Peake không vào Nhà Hale |
| **E3** | **Con quỷ** (quái thứ 2 cho Annie/Rosie): AI mới trong `Scripts/AI/` (không sửa `GhostAI.cs`), tái dùng `HousekeeperAI`/`LightExposure` làm mẫu; ngoại hình bằng model có sẵn trong `Assets/ThirdParty` qua Prefab Variant (không sửa gốc); âm thanh qua `BlackwoodAudioSynth.Load`. Chỉ ra ngoài trời / vùng sương ban đêm. | High (tách E3a AI, E3b ngoại hình + âm thanh) | Cân bằng độ khó với Peake |
| **E4** | **Annie** (Mộc, vùng sương, quái = con quỷ) + **ngày 4**; nguyện vọng Ollie → Annie bật lại. | High | Cần E2b + E3 |
| **E5** | **Rosie** (Hỏa, ngoài trời, quái = con quỷ) + **ngày 5**; nguyện vọng Rosie → Annie. | High | Cần E2b + E3 |
| **E6** | **Kết thúc đầy đủ**: Tân Chủ Nhân (`EndingId.NewMaster`), Kẻ Hèn Nhát (`Coward`), Siêu Thoát 5 em; nghi thức cuối theo GDD (`RitualSequence`, giọng Lord ở `Audio/EL/lord_*`). Lịch 5 ô. | High | Đọc GDD mục kết thúc |
| **E7** | **Băng Julian** (`Narrative/TapePlayer`) rải theo ngày + **chế độ Ác Mộng** (hệ số `Core/Difficulty`). | Medium | — |
| **E8** | **Chơi thử tự động bản C** từ đầu tới cuối (mở rộng `BlackwoodM0Playtest.StartFull`) + sửa kẹt + đo FPS. | High | Sau E1–E7 |
| E9 | (tuỳ chọn) Lồng tiếng các em — ElevenLabs cần gói trả phí (tài khoản miễn phí bị khoá 2026-11-18). Co-op: **không làm** (quá lớn). | — | Chi phí |

Ước lượng: E1, E4, E5 mỗi vòng ~1 phiên Gemini High (40–60 phút) + chấm; E2, E3 có thể 2–3 phiên. Tổng ~8–12 phiên Gemini → 3–5 ngày theo hạn mức hiện tại (Gemini 5 giờ ~2–3 vòng; tuần ~10–14 vòng).

## Cách Codex lập một vòng E (ví dụ E1)
1. Đọc: `ROADMAP_C.md` (dòng E1), `R6_plan.md` + `R6_gemini_report.md` + `R6_review.md` (mẫu một em), `Child_henry.asset` (manh mối, di vật, vật gọi hồn, nguyện vọng, câu thoại), `LESSONS.md`, `CLAUDE.md`.
2. Viết `Docs/Blackwood/Orchestration/E1_plan.md` theo `PLAN_TEMPLATE.md`: vị trí thật trong scene (tra bằng `git grep` trong `Editor/BlackwoodV11Placement.cs`, `BlackwoodM0Builder.cs`), quyết định đã chốt, việc đánh số, ảnh cần chụp (tên file), dòng `PLAYTEST ...` cần in.
3. Viết `E1_gate.json` (chép `R9_gate.json`, sửa `allowed`/`must_change`/`images`/`must_contain`; đường dẫn `forbidden` phải tồn tại — `git ls-files`).
4. Thêm `"E1": "gemini-4-neon-high"` vào bảng `MODELS` trong `Tools/Orchestration/orch_run.py`.
5. Chạy theo `RUNBOOK.md`: `orch_run.py E1 exec` → `orch_gate.py check E1` → `orch_run.py E1 review` (hoặc Codex tự chấm) → `orch_commit.py E1 --commit "..."`.
6. Ghi điểm + bài học vào `LESSONS.md`; cập nhật bảng trên (✓).

## Đổi số ngày (3, 4, 5 hay nhiều hơn)
Số ngày = trường `totalDays` trong cấu hình chiến dịch (`StoryCampaignConfig.EffectiveTotalDays`); lịch (`TotalDays` ô), mốc thua (bình minh sau đêm cuối, `StoryLoopState.AdvanceDawn`), lưu/nạp đều đọc từ đó.
- **Thêm ngày, không thêm em** (vòng nhỏ, Gemini Medium — gọi là `D1`): tạo `Data/Configs/BW_StoryCampaign_C.asset` chép từ `_B` (không sửa `_B`), đặt `totalDays`; trỏ `M0SliceController.campaignConfig` tới cấu hình mới qua `BlackwoodM0Builder` + chỉnh hẹp `BW_Main` (hoặc thêm lựa chọn ở menu Ván mới). Kiểm: lịch đủ ô, ngày mở của từng em (`childUnlockDay`, từ R7) hợp lý, thua đúng sau đêm cuối, tìm và sửa test viết cứng "2". Cân bằng: tuỳ chọn tăng tốc độ/tầm nghe Bà Peake theo ngày, hoặc giảm lượt vật gọi hồn mỗi đêm — để trong config, không hardcode.
- **Thêm ngày + em mới**: theo bảng E1/E4/E5 ở trên (mỗi em một vòng kiểu R6), đặt `childUnlockDay` của em = ngày mới.
- **Trên 5 ngày**: kịch bản v11 chỉ có 5 em. Hoặc thêm ngày dự phòng như `D1`, hoặc viết em/nội dung mới — phải viết cốt truyện vào GDD + dữ liệu `StoryChildAsset` mới (người dùng duyệt) **trước**, rồi mới làm vòng gameplay.
- **Lịch từ 6 ô trở lên**: đổi bố cục lịch (`M0SliceController` phần lịch, `UIKit`) từ một hàng sang lưới (vd. 4 cột), chụp ảnh kiểm chữ không tràn.
