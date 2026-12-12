# Kịch bản theo deadline — chọn phạm vi game theo thời gian còn lại

Viết: 2026-12-03 bởi Claude Opus 5.5. Hạn cuối của người dùng: **8/12/2026**.

## Nguyên tắc: mỗi mốc là một game TRỌN VẸN
Làm theo bậc thang. Hết mỗi bậc là có bản chơi được từ đầu tới kết thúc, đã chơi thử tự động và đã commit — **dừng ở bậc nào cũng có game hoàn chỉnh**. Chỉ bước lên bậc sau khi bậc hiện tại đã xong và còn thời gian + hạn mức.

## Giới hạn thật: hạn mức Gemini
- Tuần còn ~42% (đo 00:56 ngày 3/12), đặt lại **14:00 ngày 9/12** (sau deadline). Mỗi vòng ~5–7% tuần ⇒ trước 8/12 còn ~6–7 vòng, kể cả vòng sửa.
- 5 giờ: ~2–3 vòng mỗi khung (đặt lại mỗi 5 giờ).
- Muốn nhiều hơn: nâng gói Antigravity/Gemini, hoặc chấp nhận làm bậc cao sau 9/12.

## Các bậc
| Bậc | Game có gì | Vòng cần chạy | Số vòng | Xong sớm nhất (nếu chạy liên tục) |
|---|---|---|---|---|
| **1 — Bản B (2 ngày)** | 2 ngày/đêm, Ollie + Toby, Bà Peake, Siêu Thoát / thua, credits | R6 → R7 → R8 → R9 → (U2) → R10 | 5 | **3/12 tối – 4/12** |
| **2 — 3 ngày (+Henry)** | thêm Henry ở tầng 2, ngày 3, nguyện vọng Toby → Henry, lịch 3 ô | Bậc 1 + **E1** (Henry, ngày 3) + **F** (chơi thử tự động lại + sửa) | +2 | **5/12 – 6/12** |
| **3 — 3 ngày, đầy đủ hơn** | Bà Peake săn được dưới tầng hầm, chế độ Ác Mộng, băng Julian | Bậc 2 + **E2a** (NavMesh hầm) + **E7** + **F** | +3 | **7/12 – 8/12** (vừa sát hạn mức tuần) |
| **4 — 5 ngày (đủ 5 em)** | con quỷ, Annie (ngày 4), Rosie (ngày 5), kết thúc đầy đủ | Bậc 2 + E2b + E3a + E3b + E4 + E5 + E6 + E8 | +8 đến +10 | **sau 9/12** (cần hạn mức tuần mới) |
| 2′ — 3/4 ngày không thêm em | chỉ thêm ngày dự phòng cho Ollie + Toby, Bà Peake mạnh dần theo đêm | Bậc 1 + **D1** (xem ROADMAP_C "Đổi số ngày") | +1 | 4/12 – 5/12 |

**F** = vòng "chơi thử tự động lại + sửa kẹt" như R9 nhưng cho phạm vi mới — **bắt buộc** cuối mỗi bậc (chép `R9_plan.md`, đổi tên ảnh/dòng PLAYTEST).

## Đề xuất theo deadline
- **Deadline gấp (còn 1–2 ngày):** dừng ở **Bậc 1**. Chắc chắn nhất.
- **Còn 3–4 ngày:** **Bậc 2** (3 ngày, thêm Henry) — đáng nhất: thêm một em hoàn chỉnh, không cần quái mới. Nếu hạn mức thấp hơn dự kiến: chọn **2′** (chỉ thêm ngày).
- **Còn 5 ngày và hạn mức dư:** **Bậc 3**.
- **Muốn đủ 5 ngày / 5 em:** **Bậc 4** — không kịp 8/12 với hạn mức hiện tại; làm sau 9/12 hoặc nâng gói.

## Cách chuyển bậc (khi đang ở bậc thấp mà thấy còn dư thời gian)
1. Bậc hiện tại phải xong: vòng F (hoặc R9/R10) đã commit, chơi thử được.
2. Tạo nhánh/điểm đánh dấu để quay lại được: `git tag bac-1` (tag cục bộ, không push).
3. Bảo Codex: *"Lên bậc 2 theo DEADLINE_PLANS: lập kế hoạch E1 theo ROADMAP_C + PLAN_TEMPLATE, chạy theo RUNBOOK, rồi lập và chạy vòng F."*
4. Bậc mới dùng cấu hình riêng (`BW_StoryCampaign_C.asset`), bản 2 ngày vẫn còn nguyên. Nếu bậc mới hỏng hoặc hết giờ: chọn lại cấu hình B ở `M0SliceController.campaignConfig` (hoặc `git checkout bac-1`) — vẫn có game hoàn chỉnh để nộp.
5. Mỗi ngày kiểm `agy usage`: nếu hạn mức tuần < 15% thì **đừng mở bậc mới** — dồn hạn mức còn lại cho vòng F của bậc hiện tại.
