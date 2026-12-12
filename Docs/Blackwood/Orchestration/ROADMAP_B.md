# Lộ trình B — game ngắn trọn vẹn trong 2 ngày (chốt 2026-12-02)

**Mục tiêu:** chơi được từ đầu tới cuối và có kết thúc thật.
Menu → mở đầu → **2 ngày / 2 đêm** → **Ollie** (tầng trệt) + **Toby** (tầng hầm / Đường Hầm Thợ Xây) → **1 quái: Bà Peake** → kết **Siêu Thoát** (giải thoát cả 2 em trước bình minh đêm 2) hoặc **thua** (hết đêm 2) → danh sách người làm.

**Tạm bỏ (để bản mở rộng):** con quỷ, Annie/Rosie/Henry, ngày 3–5, Ác Mộng, băng Julian, co-op, lồng tiếng, NavMesh ngoài trời. Dữ liệu kịch bản v11 giữ nguyên đủ 5 em/5 ngày; bản B chỉ **cấu hình** số ngày và danh sách em đang bật (không xóa dữ liệu).

**Tận dụng:** menu/lưu game/AI Bà Peake/đèn pin/sổ tay/`BlackwoodPlaytest` của bản trước; M0 đã dựng (`BlackwoodM0Builder`, `Scripts/Story/*`: `M0SliceController`, `M0OllieWisp`, giường, lịch, manh mối, bể nước, `StorySpecAsset`, `StorySpecValidator`); đạo cụ R1/R2.

## Các vòng

| Vòng | Việc | Người làm | Người chấm | Kết quả cần có |
|---|---|---|---|---|
| R2b | ✓ sửa đường hầm (R2b → R2c, commit 470c203) | Gemini High/Medium | cổng + Sonnet | đạt → commit |
| C0 | ✓ (d2587f9, 7e757f7, 470c203; hook converter + `BW_Main` vẫn treo) Commit phần đang treo theo nhóm: bộ model v11, M0 builder + `Scripts/Story`, hook converter, `BW_Main` | Opus | — | cây git an toàn |
| R3 | ✓ R3a (đọc code, song song) + L1 (logic thuần). R3b (Play) gộp vào R4 (test) và R5 (Play). **Kiểm kê M0** (không sửa): chạy thử vòng ngày/đêm M0 bằng Play + playtest, lập bảng "chạy / hỏng / thiếu" cho từng mục của mốc M0 và mục tiêu B | Gemini Medium | cổng | `R3_gemini_report.md` = danh sách việc thật |
| R4 | **M0b**: công cụ đọc `story_data_v11.json` → ScriptableObject; `StorySpecValidator` thành EditMode test; cấu hình bản B (2 ngày, em bật: ollie, toby) | Gemini Medium | cổng | test đạt hết |
| R5 | **Vòng Ollie trọn vẹn**: sửa mọi mục hỏng/thiếu của R3 cho Ollie; ngày → đêm → giường lưu → tỉnh dậy → lịch; Bà Peake săn tầng trệt; Ollie đủ 4 giai đoạn tới giải thoát | Gemini High | cổng + Sonnet | Ollie giải thoát được |
| UI1 | **Làm đẹp giao diện trong game** (người dùng yêu cầu 2026-12-02): HUD bản B, mục tiêu, lịch, màn chết, menu tạm dừng theo một phong cách `UIKit` | Gemini High | cổng + Sonnet | ảnh trước/sau đạt |
| U1 | ✗ BỎ (người dùng 2026-12-02: chạy thử để cuối, gộp vào U2) — **Bạn chơi thử lần 1** (≈15 phút) — ghi cảm nhận, chỗ kẹt | Người dùng | — | danh sách góp ý |
| R6 | **Toby**: đốm sáng Toby ở tầng hầm, di vật bàn tay xương nhặt được, vật gọi hồn hộp nhạc (tầng 2), nguyện vọng; NavMesh cho tầng hầm nếu Bà Peake cần vào | Gemini High | cổng + Sonnet | Toby giải thoát được |
| R7 | **Vòng 2 ngày**: lịch 2 ô, chuyển ngày, điều kiện thua ở bình minh sau đêm 2, lưu/nạp giữa các ngày | Gemini Medium | cổng | 2 ngày chạy liền |
| R8 | **Kết thúc**: màn Siêu Thoát + màn thua + danh sách người làm; chữ trong ScriptableObject | Gemini Medium | cổng + Sonnet | 2 kết thúc hiện đúng |
| R9 | **Chơi thử tự động từ đầu tới cuối** (`BlackwoodPlaytest` thắng + thua), sửa mọi chỗ kẹt | Gemini High | cổng + Sonnet | playtest thắng & thua đều qua |
| U2 | **Bạn chơi thử bản cuối** | Người dùng | — | duyệt / góp ý |
| R10 | Sửa theo U2 (nếu có) | Gemini Medium/Low | cổng | bản hoàn chỉnh B |

## Luật cho lộ trình B
- Mỗi vòng có `<vòng>_plan.md` + `<vòng>_gate.json`; Gemini tự chạy cổng tới khi PASS (README).
- Sonnet chỉ chấm các vòng gameplay quan trọng (R5, R6, R8, R9). Vòng khác chỉ qua cổng.
- **Cắt lỗ:** một vòng trượt 2 lần, hoặc một lỗi ngốn > 3 giờ → cắt phạm vi tiếp (thứ tự cắt: Toby → ngày 2 → giữ Ollie 1 đêm + kết thúc) để vẫn có bản trọn vẹn.
- Luồng song song: khi Unity đang bận, logic thuần (luật ngày/đêm, điều kiện kết thúc, cấu hình bản B) viết kèm test trước để vòng Unity sau chỉ còn nối dây.
- Không đổi hướng lớn mà không hỏi người dùng.

> **2026-12-03:** kế hoạch R7–R10 + cổng đã viết sẵn. Khi không có Opus: làm theo `RUNBOOK.md` (`orch_run.py` → `orch_gate.py` → `orch_run.py review` → `orch_commit.py`).

> **2026-12-03 (người dùng chốt):** hoàn thiện bậc 1 (2 ngày) **và** 4 yêu cầu của giáo viên. Sau R8 chạy N1 → N2 → N3 → M1 → A1 → F (F thay R9) → U2 → R10 — xem `ROADMAP_REQ.md`.
