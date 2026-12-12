# BRIEFING — bối cảnh dự án cho agent mới (cập nhật 2026-12-03)

Luật làm việc: `AGENTS.md`. Bài học kỹ thuật: `LESSONS.md`. File này chỉ giữ bối cảnh. Mâu thuẫn với lời người dùng → theo người dùng.

## Người dùng
- Tiếng Việt, ngắn. Câu hỏi ≠ yêu cầu. Muốn tối ưu **thời gian** (xoay agent khi hết lượt) và model theo độ khó.
- Tài khoản: Claude Pro (hết hạn 4/12), Google AI Pro (Gemini còn ~4 % tuần, đặt lại 9/12), ChatGPT **Business** (`~/.codex`) và **Plus** (`~/.codex-personal`), Kaggle `trnlongthun`.
- Không: push/merge/xoá asset, nhiều tài khoản Kaggle, tài khoản Antigravity thứ hai, ghi khoá API/email vào repo (khoá ở `%USERPROFILE%/.blackwood/`, `~/.kaggle/access_token`), sửa `~/.gemini/config/mcp_config.json`.

## Dự án
- Unity 6 URP, nhánh `feature/kich-ban-v10`. Cây làm việc còn ~2500 file cũ chưa commit → chỉ commit đúng file của vòng (`orch_commit.py`).
- **Lộ trình B:** 2 ngày/2 đêm, Ollie (tầng trệt) + Toby (hầm), Bà Peake là kẻ săn duy nhất, kết thúc "Siêu Thoát" hoặc thua lúc bình minh đêm 2.
- **4 yêu cầu của giáo viên:**
  1. **AI:** FSM `HousekeeperAI` + AI director co-op + LLM cục bộ Ollama (A1) + mô hình tự huấn luyện: RL (ML-Agents PPO, LSTM, curriculum; Peake vs bot) và YOLOv8n ("Ống kính AI").
  2. **Co-op 2 người:** Netcode for GameObjects 2.14, server có thẩm quyền, `NetPlayerProxy`; thử bằng Multiplayer Play Mode, UDP 127.0.0.1:7777 (N2).
  3. **Android .apk + PC** (M1).
  4. **Server Linux trong Docker** (N3; file ở `Docker/`, compose có ollama; cần module "Linux Dedicated Server Build Support").
- Bản đồ: Nhà Hale + 3 m quanh cửa là vùng an toàn; Peake tuần cả sân ban đêm.

## Quy trình
- Vòng: plan + gate → người làm → cổng máy → người chấm (khác tài khoản) → sửa ≤ 2 lần → commit → vòng sau.
- Thứ tự còn lại (2026-12-04 18:30): RL2 (đang chấm) → YL2 → Q1 (sửa lỗi tồn đọng, test hồi quy, vận hành, nợ kỹ thuật) → F → U2 (người dùng chơi thử) → R10. N2, N3, M1, A1, KAGGLE đã xong.
- **Claude hết gói → Codex làm người lập kế hoạch:** xem `PLANNER_HANDBOOK.md`.
- Người làm xoay vòng khi hết lượt: Codex Business → Codex Plus → Claude Sonnet (có Unity MCP qua `--mcp-config`) → Gemini Hydrogen; ai hết lượt tự quay lại đúng giờ đặt lại của mình. Mặc định Sol medium (lượt sửa 2 và F: Sol high).
- Chấm vòng Codex làm: Claude (Opus cho N2/F, Sonnet còn lại), dự phòng Codex Plus. Claude luôn chừa 10 % hạn mức cho người dùng.

## Huấn luyện (Kaggle, tài khoản `trnlongthun`, CLI `kaggle` 2.x trên Python 3.13)
- Dataset riêng tư `bw-rl-env`, `bw-yolo-dataset`; notebook `bw-rl-train` (CPU, ~11 giờ), `bw-yolo-train` (GPU T4 x2, ~8,5 giờ; đẩy bằng `--accelerator NvidiaTeslaT4`, P100 đã ngừng). Xem hạn mức: `kaggle quota`.
- RL cần ghim `torch==2.5.1` (torch mới cần `onnxscript` để xuất ONNX → ML-Agents đổ vỡ).
- Kết quả giải nén vào `Tools/ML/rl/out/` và `Tools/ML/yolo/out/` → chuỗi tự chạy RL2/YL2.

## Khi được hỏi "tới đâu rồi"
Đọc dòng cuối `AUTO_LOG.md`, `Temp/Blackwood/orch_baseline/<R>_gate.txt`, `<R>_review.md`, `kaggle kernels status trnlongthun/bw-rl-train` / `bw-yolo-train`. Trả lời: vòng nào xong/đang chạy/đang chờ gì, người dùng cần làm gì.
