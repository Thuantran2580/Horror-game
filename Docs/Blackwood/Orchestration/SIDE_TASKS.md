# Việc song song không cần Unity (chạy bằng `orch_side.py`)

Mỗi việc ghi đúng **một** file trong `Docs/Blackwood/Orchestration/Side/` (thư mục của người lập, cổng các vòng không tính).
Không mở Unity, không sửa file nào khác. Viết tiếng Việt, rõ, ngắn; chỗ nào chưa có dữ liệu ghi `CHƯA CÓ — chờ vòng <R>`.
Nguồn đọc: `Docs/Blackwood/Orchestration/*_gemini_report.md`, `*_review.md`, `ROADMAP_REQ.md`, `Docs/Blackwood/CHANGELOG.md`,
`Docs/Blackwood/HUONG_DAN_CHOI.md`, `Docs/Blackwood/AI_REPORT.md` (nếu có), `Docker/`, `Tools/ML/`.

## S1 → Side/BAO_CAO_DO_AN.md
Khung báo cáo đồ án nộp giáo viên: giới thiệu game; kiến trúc; một mục cho **mỗi yêu cầu** (AI: FSM + director + Ollama + RL + YOLO; co-op 2 người; Android + PC; server Linux Docker) gồm cách làm, bằng chứng (đường dẫn ảnh/log/báo cáo vòng), kết quả, giới hạn; kết luận. Điền phần đã xong từ báo cáo các vòng, phần chưa xong đánh dấu.

## S2 → Side/DEMO_VA_NOP_BAI.md
Kịch bản demo 7–10 phút (từng bước, nói gì, bấm gì, cho thấy yêu cầu nào) + checklist nộp bài (file .apk, bản PC, docker compose, video, báo cáo, mã nguồn) + cách chạy server Docker và co-op 2 máy.

## S3 → Side/SLIDES_OUTLINE.md
Dàn ý 12–15 slide (tiêu đề, 3–5 gạch đầu dòng, ảnh/biểu đồ nên đặt — lấy từ `Temp/Blackwood/` hoặc kết quả huấn luyện) cho buổi bảo vệ.

## S4 → Side/TECH_DEBT_AUDIT.md
Rà soát kỹ thuật **chỉ đọc** (không chạy Unity, không sửa code) để vòng Q1 sửa theo. Đọc code `Assets/BlackwoodManor/Scripts/` (ưu tiên `Net/`, `Core/`, `AI/`, `Narrative/`, `Interaction/`, `Items/`, `UI/`, save/load), `Docker/`, `Tools/ML/`, `Editor/BlackwoodBuildTools.cs`, cùng mọi mục "Lỗi cần sửa" và "Ghi chú" trong `N1_review.md`…`N3_review.md`, `R*_review.md`, `LESSONS.md`. Viết:
1. **Bảng lỗi đã biết còn mở** (từ các bản chấm, chưa ai sửa): mỗi dòng có file:dòng, mô tả, hậu quả với người chơi, mức P0 (crash/kẹt tiến trình/mất save) · P1 (sai đồng bộ, sai logic dễ gặp) · P2 (khó gặp/thẩm mỹ).
2. **Rủi ro tương lai tìm được khi đọc code** (cùng định dạng): thiếu kiểm null, thiếu kiểm `GameFlow.IsPlaying`/server-authority trong RPC, đăng ký sự kiện không huỷ, code chạy trên headless mà cần âm thanh/UI/camera, gói snapshot mạng lớn dần, save cũ không nạp được khi đổi dữ liệu, `Find`/`GetComponent` mỗi frame, coroutine không dừng khi đổi scene, giá trị hardcode thay vì ScriptableObject, đường dẫn tuyệt đối, chuỗi tiếng Việt hardcode, ký tự font không có.
3. **Nợ kỹ thuật**: file quá dài / trùng lặp, code chết, script cũ không dùng, test còn thiếu cho logic thuần, thay đổi chưa commit ngoài các vòng (`git status`), cảnh báo build, thời gian build (biến thể shader URP ~3.456 làm build PC mất ~2 giờ — đề xuất lọc biến thể), dung lượng repo.
4. **Khả năng vận hành**: server Docker (healthcheck, restart, log, cổng, server sập giữa ván thì client thế nào, Ollama không có/chậm thì sao), Android (bộ nhớ, FPS), chạy lâu (rò bộ nhớ), cài đặt cho người chấm.
5. **Kế hoạch kiểm thử**: danh sách test cần thêm (EditMode cho logic thuần; kịch bản chơi thử/co-op qua Docker cho hồi sinh, ngủ 2 người, giải thoát Ollie, nạp save cũ, server tắt đột ngột, client rớt mạng giữa ván).
6. **Danh sách việc cho Q1** xếp theo ưu tiên (P0 trước), mỗi việc ước lượng nhỏ/vừa/lớn. Đánh dấu rõ cái gì KHÔNG nên sửa trước hạn nộp 8/12 (rủi ro cao).
Mọi khẳng định phải kèm file:dòng đã đọc; không đoán.

## S5 → Side/Q1_PHAM_VI_BAN_TICH_HOP.md
Đối chiếu phạm vi tích hợp Q1 trước F. Snapshot Q1 gốc bị thiếu, không dựng lại snapshot. Dùng `Temp/Blackwood/q1-status-before.txt`, `Temp/Blackwood/orch_baseline/Q1R_snap.json`, `Temp/Blackwood/orch_baseline/Q1S_snap.json`, `Q1_DOI_CHIEU.md`, báo cáo Q1/Q1R/Q1S và diff hiện tại. Q1S có người sửa đồng thời, nên chỉ xét hai snapshot cố định và thay đổi Q1/Q1R; xem Q1S như dữ liệu chưa chốt.

1. Liệt kê chính xác các đường dẫn có cơ sở là thay đổi Q1/Q1R qua danh sách trước Q1 và báo cáo, phân biệt tệp sạch trước Q1 với tệp vốn đã sửa. Chỉ tính tệp còn tồn tại, bỏ mọi asset người dùng đã dọn. Không coi các đường dẫn mới so với status là đã được chấm nội dung.
2. Chỉ ra phụ thuộc tối thiểu cần để bản Windows/Android/Docker chạy đúng, đặc biệt `SaveData.m0StateJson`, các kiểm tra save và helper co-op. Chỉ rõ hunk nào là có sẵn trước Q1 và hunk nào có bằng chứng do Q1 sửa. Đánh dấu chỗ không đủ bằng chứng.
3. Đề xuất cách tích hợp và kiểm tách bạch nhất theo AGENTS.md, giữ nguyên cây làm việc, tài sản bị xóa và snapshot. Không sửa cơ chế kiểm tra, không stage, không commit, không tạo worktree, không build. Ghi bằng chứng và giới hạn thực tế.
