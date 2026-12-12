# RUNBOOK — Chạy tiếp lộ trình B khi không có Claude (Opus)

Viết sẵn: 2026-12-03 bởi Claude Opus 5.5. Hạn hoàn thành: **8/12/2026**.
Kế hoạch đã viết sẵn: `R7_plan.md`, `R8_plan.md`, `R9_plan.md`, `R10_plan.md` (+ `R?_gate.json`). Không cần ai lập kế hoạch thêm.

## Vai
| Vai | Ai | Ghi chú |
|---|---|---|
| Người thực hiện | Gemini qua `agy` (Medium/High theo bảng dưới) | Đã có Unity MCP, đọc sẵn skill + LESSONS |
| Người chấm | Gemini thứ hai qua `agy` chế độ chỉ đọc (`orch_run.py … review`) — **hoặc** ChatGPT (xem mục cuối) | Không để người thực hiện tự chấm bài mình |
| Cổng tự động | `Tools/Orchestration/orch_gate.py` | Không tốn hạn mức |
| Commit | Bạn (1 lệnh `orch_commit.py`) | Gemini không bao giờ commit |
| Duyệt cuối | Bạn (chơi thử U2) | |

## Codex trong chuỗi (2026-12-03)
- **Chấm:** vòng Gemini làm thì Codex chấm trước (chỉ đọc, `gpt-6.2-sol`, tắt Unity MCP), dự phòng Claude Sonnet rồi Gemini. Vòng Codex làm thì Claude chấm, dự phòng Gemini.
- **Làm thay Gemini:** `orch_auto` tự giao vòng cho Codex (`gpt-6.2-astra`, có Unity MCP) khi hạn mức TUẦN của Gemini < 4 %. Muốn chỉ định thì thêm `--codex N3,A1`.
- Codex CLI lấy từ extension VS Code `openai.chatgpt-*`, đăng nhập ChatGPT dùng chung `~/.codex`.

## Thứ tự (chốt 2026-12-03: bậc 1 + 4 yêu cầu của giáo viên — xem `ROADMAP_REQ.md`)
`R6` → `R7` → `R8` → `N1` (co-op) → `RL1` → `MAP` (thu hẹp bản đồ, bà ra sân) → `YL1` → **KAGGLE_NOTIFY** (bạn huấn luyện Kaggle song song) → `N2` (server có thẩm quyền) → `N3` (Docker) → `M1` (Android) → `A1` (AI/LLM) → **KAGGLE_WAIT** (chờ bạn giải nén kết quả vào `Tools/ML/*/out/`) → `RL2` → `YL2` → `F` (chơi thử cuối, thay R9) → **U2 (bạn chơi thử)** → `R10`.
Trước N3: cài module **Linux Dedicated Server Build Support** trong Unity Hub. `R9_plan.md` vẫn giữ để tham khảo (F dùng lại phần chơi thử đơn).
Mỗi vòng chỉ bắt đầu sau khi vòng trước đã commit. Mỗi lúc chỉ chạy **một** vòng (chung một Unity).

| Vòng | Model mặc định | Nội dung |
|---|---|---|
| R7 | gemini-4-neon-medium | 2 ngày chạy liền, thua lúc bình minh sau đêm 2 |
| R8 | gemini-4-hydrogen-high | 2 màn kết thúc + credits |
| N1 | gemini-4-neon-high | co-op: Netcode, sảnh Host/Join, 2 người thấy nhau |
| N2 | gemini-4-neon-high | server có thẩm quyền: cốt truyện, Bà Peake, tương tác RPC |
| N3 | gemini-4-hydrogen-high | server Linux headless trong Docker (`Docker/` viết sẵn) |
| M1 | gemini-4-neon-high | Android .apk, nút cảm ứng, đồ hoạ mobile |
| A1 | gemini-4-hydrogen-high | LLM hồn trẻ em (Ollama), đạo diễn AI, `AI_REPORT.md` |
| RL1 | gemini-4-neon-high | ML-Agents: arena, bot 4 tính cách, agent PPO, huấn luyện thử 30 phút |
| YL1 | gemini-4-neon-high | YOLO: bot chụp ảnh tự gắn nhãn ≥ 20k, huấn luyện thử 3 epoch |
| TRAIN | (không) | `orch_auto` chạy `train_peake.ps1` (CPU) + `train_yolo.ps1` (GPU) song song ~9–10 giờ; log `orch_baseline/TRAIN_*.txt` |
| RL2 | gemini-4-neon-high | gắn chính sách RL vào Bà Peake (Cài đặt Cổ điển/Học máy), đánh giá 200 tập so FSM |
| YL2 | gemini-4-neon-high | Ống kính AI (YOLO trong game), mAP, đo ms/FPS |
| F | gemini-4-neon-high | chơi thử cuối: đơn + co-op Docker + Android + gói nộp |
| R10 | gemini-4-hydrogen-high | sửa theo góp ý U2 (+ build nếu muốn) |

> Model (2026-12-03): Hydrogen (rẻ ~1/2, nhanh) cho vòng làm theo kế hoạch rõ; Neon cho N1/N2/M1/F. Nếu Hydrogen trượt cổng/chấm 2 lần: `orch_run.py <R> fix --model gemini-4-neon-high`.

## Chạy tự động cả chuỗi (đang dùng từ 2026-12-03 01:52)
`python -I -X utf8 Tools/Orchestration/orch_auto.py N1 RL1 MAP YL1 KAGGLE_NOTIFY N2 N3 M1 A1 KAGGLE_WAIT RL2 YL2 F [--wait-first N1]` — tự exec → cổng → chấm (Claude Code, dự phòng Gemini) → sửa ≤ 2 lần → commit → vòng sau; tự chờ hạn mức. Nhật ký: `Docs/Blackwood/Orchestration/AUTO_LOG.md`. Dừng: `taskkill /PID <pid> /F` (pid trong Task Manager: python.exe chạy orch_auto.py). Nếu log ghi "DỪNG ở <vòng>": đọc `<vòng>_review.md` + `Temp/Blackwood/orch_baseline/<vòng>_gate.txt`, chạy `orch_run.py <vòng> fix --model gemini-4-neon-high`, rồi chạy lại orch_auto từ vòng đó.

## Các bước cho MỖI vòng (mở PowerShell ở thư mục dự án `D:\github\Fork\refactored-adventure`, Unity đang mở `BW_Main`, không ở Play)
```powershell
# 0) Kiểm tra hạn mức (Gemini 5 giờ nên còn ≥ 30% cho Medium, ≥ 45% cho High)
& "$env:LOCALAPPDATA\agy\bin\agy.exe" usage

# 1) Giao việc (tự chụp snapshot rồi chạy Gemini; 20–60 phút; cuối cùng tự in kết quả cổng)
python -I -X utf8 Tools/Orchestration/orch_run.py R7 exec

# 1b) Nếu báo "HẾT HẠN MỨC": chờ tới giờ đặt lại (xem agy usage) rồi
python -I -X utf8 Tools/Orchestration/orch_run.py R7 resume

# 2) Cổng tự động (phải PASS)
python -I -X utf8 Tools/Orchestration/orch_gate.py check R7

# 3) Chấm độc lập (chỉ đọc) -> Docs/Blackwood/Orchestration/R7_review.md
python -I -X utf8 Tools/Orchestration/orch_run.py R7 review

# 4) Nếu cổng FAIL hoặc review "KẾT LUẬN: KHÔNG ĐẠT": sửa, rồi quay lại bước 2–3 (tối đa 2 lần)
python -I -X utf8 Tools/Orchestration/orch_run.py R7 fix

# 5) Tự xem ảnh trong Temp\Blackwood\r7\ (mở bằng trình xem ảnh) — có đúng như kế hoạch mục "Kiểm tra" không?

# 6) Commit đúng file của vòng (chạy thử trước để xem danh sách, rồi commit thật)
python -I -X utf8 Tools/Orchestration/orch_commit.py R7
python -I -X utf8 Tools/Orchestration/orch_commit.py R7 --commit "feat(blackwood): two-day loop, day card, dawn loss event (R7)"
```
Message commit gợi ý:
- R7: `feat(blackwood): two-day loop, day card, dawn loss event (R7)`
- R8: `feat(blackwood): plan B endings - Sieu Thoat and dawn loss, credits roll (R8)`
- R9: `fix(blackwood): full playtest win and lose, stuck points fixed (R9)`
- R10: `fix(blackwood): U2 playtest feedback (R10)`

Sau khi commit: thêm 1 dòng điểm vào bảng điểm `LESSONS.md` (vòng | vai | điểm | điểm tốt | lỗi) nếu muốn; ghi lỗi lặp lại của Gemini vào mục "Gemini" để vòng sau tránh.

## Khi nào dừng và hỏi người
- Review KHÔNG ĐẠT sau 2 lần `fix`.
- Gemini báo cần sửa thứ bị cấm (GhostAI, đèn pin, ThirdParty, scene gốc, package, pipeline).
- `git status` thấy file bị **xoá** mà kế hoạch không nói tới.
- Console có lỗi đỏ mà Gemini không sửa được.

## U2 — Bạn chơi thử
1. Mở Unity, `BW_Main`, bấm Play → menu chính → **Ván mới** (dùng một slot bạn không cần giữ).
2. Làm theo "Hướng dẫn chơi thử" ở cuối `R9_gemini_report.md`.
3. Ghi góp ý vào `Docs/Blackwood/Orchestration/U2_feedback.md`, mỗi dòng một ý, đánh số. Thêm dòng `build: có` nếu muốn bản .exe.
4. Chạy R10 như các vòng khác.

## Dùng ChatGPT làm người chấm (thay bước 3)
Dán cho ChatGPT, theo thứ tự:
1. Nội dung `Docs/Blackwood/Orchestration/prompts/reviewer.txt` (thay `{R}` bằng tên vòng; bỏ phần nói về Unity MCP — ChatGPT không vào được Unity).
2. `R7_plan.md`, `R7_gemini_report.md`, `Temp/Blackwood/orch_baseline/R7_gate.txt`.
3. Kết quả `git diff -- Assets/BlackwoodManor/Scripts Assets/BlackwoodManor/Editor Assets/BlackwoodManor/Tests` (nếu quá dài: từng file).
4. Các ảnh trong `Temp/Blackwood/r7/`.
Lưu câu trả lời vào `Docs/Blackwood/Orchestration/R7_review.md`. ChatGPT **không** nên viết code để dán thẳng vào dự án — nếu nó chỉ ra lỗi, để Gemini sửa bằng bước `fix`.

## Không bao giờ
Push, merge, xoá asset, sửa `Assets/ThirdParty`, `Scenes/Source`, `GhostAI.cs`, `FlashlightItem.cs`, `PlayerArmIK.cs`, đổi package/render pipeline/serialization, chạy thử trên slot 0/1, commit thư mục PolyHaven/Sketchfab trùng lặp, ghi khoá API (Tripo, HF) vào repo.

## Huấn luyện mô hình — mặc định trên KAGGLE (người dùng chọn 2026-12-03); bước TRAIN cục bộ chỉ là dự phòng
- Để máy **cắm sạc, đặt trên mặt phẳng cứng/đế tản nhiệt**, chế độ hiệu năng. `orch_auto` chặn máy ngủ. Quạt sẽ kêu to, CPU/GPU nóng 80–90 °C là bình thường với laptop (máy tự hạ xung nếu quá nóng).
- Xem tiến độ: `Temp/Blackwood/orch_baseline/TRAIN_rl.txt`, `TRAIN_yolo.txt`; biểu đồ YOLO ở `Tools/ML/yolo/runs/…/results.png`.
- Dự phòng Kaggle/Colab nếu máy lỗi: mở `Tools/ML/yolo/train_yolo.ipynb`, tải lên dữ liệu nén, huấn luyện, tải `BW_YOLO.onnx` về đặt vào `Tools/ML/yolo/out/` rồi chạy `orch_auto.py YL2 F`.

## Tài khoản Antigravity (2026-12-03 11:15)
Đã đổi sang tài khoản chỉ có **Gemini Hydrogen** (không có Neon): mọi vòng dùng `gemini-4-hydrogen-high`, lần sửa cuối `gemini-4-hydrogen-xhigh`. Antigravity cài lại bản 2.37.0 (thư mục cũ đổi tên `Programs\Antigravity_old_20261203_1106`).
