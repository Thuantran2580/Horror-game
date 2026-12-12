# A1 — Kết quả kiểm tra độc lập

Unity MCP từ chối quyền `read_console` trong phiên này, nên mục 4 chưa kiểm được. Bốn ảnh, các file code và `git diff` đã được đọc đầy đủ.

| Mục | Kết quả | Bằng chứng |
|---|---|---|
| 1. Phủ kế hoạch | ĐẠT (có điểm yếu ở việc 2 và 5) | Việc 1 đã làm: `ChildConversation.cs`, `ChildConversationUI.cs:43-47` (phím Q), `:52` (nút cảm ứng), `ChildConversationPrompt.cs:14-30` (prompt từ dữ liệu em và manh mối đã đọc), `:41-57` (lọc lời giải), `:63-76` (lọc ký tự), `ChildConversation.cs:94-96` (dự phòng), `NetPlayerProxy.Conversation.cs:24-47` (RPC có kiểm tầm với và `IsPlaying`). Việc 2 phần lớn đã làm: `HorrorDirector.cs` (logic thuần, có `ForParty`, `Reason`, `Prefer`), `HousekeeperAI.Director.cs` và các hệ số trong `HousekeeperAI.cs` (tốc đi tuần/đuổi, nghe, tầm nhìn, nghỉ, chói), `BW_AIConfig.asset` nối qua `WireA1`. Việc 3 đã làm: `HorrorDirectorDebugUI.cs` (F3, chỉ Editor/Development). Việc 4 đã làm (`AI_REPORT.md`, CHANGELOG và HUONG_DAN_CHOI có đổi theo gate). Việc 5 có ba câu hỏi với thời gian và một lượt dự phòng trong báo cáo. |
| 2. Review code | ĐẠT (không có soft-lock) | Dialog đóng được bằng Esc, nút Đóng và `ModalUI.CloseAllRequested`. `OnDisable` huỷ nút cảm ứng. Các lần đăng ký sự kiện đều có gỡ đăng ký tương ứng. Đường trả lời có chốt `GameFlow.IsPlaying`, `IsCampaignEnded` và `IsChildFreed`. Đổi `waitUntil` sang đếm ngược (`HousekeeperAI.cs:384-385`) vẫn nhất quán với hai chỗ đặt lại `-1` ở dòng 481 và 725. Không đổi `GhostAI.cs` hay đèn pin. Còn vài điểm nhỏ, xem "Ghi chú". |
| 3. Ảnh | ĐẠT một phần | Ba ảnh Ollie đạt. Ảnh F3 chỉ chứng minh bảng hiển thị, không chứng minh director đang hoạt động (xem phần Ảnh). |
| 4. Console | BỎ QUA | Unity MCP từ chối quyền `read_console` (không có dữ liệu để chấm). Báo cáo tự ghi 0 lỗi sau EditMode, nhưng tôi chưa tự xác nhận được. |
| 5. Trung thực | ĐẠT | Báo cáo nêu rõ các giới hạn: chưa thử bàn phím ảo thật, chưa bấm F3 vật lý, vị trí co-op đặt qua MCP, một lượt co-op không đồ họa bị ngắt. Không có tuyên bố nào trái với bằng chứng tôi thấy. Số "Passed 136" chưa kiểm lại vì không chạy test. |

## Ảnh
- `a1_ask_ollie.png`: hộp "Hỏi Ollie" ở giữa màn hình, câu hỏi hiển thị rõ, hai nút Đóng và Gửi. Đốm sáng xanh nằm ngay sau hộp. HUD ghi Ngày 1/2 và Ollie đang ở giai đoạn 2/5. Chữ đọc được, đạt.
- `a1_llm_answer.png`: phụ đề "Tôi đang sợ nước." nằm dưới nút "Hỏi em…". Dòng nhắc "Cần Túi đất mộ mẹ ở va li Tiền Sảnh" nằm riêng bên dưới, không đè lên nhau. Đạt.
- `a1_fallback.png`: phụ đề "Anh/chị biết tên tớ à? Trốn đi, bà ấy tới đấy!" hiện đủ, dấu tiếng Việt đầy đủ. Đạt.
- `a1_ai_debug.png`: màn hình rất tối, bóng Bà Peake mờ ở giữa khung hình. Bảng góc trái ghi Hunt, Tension 0.00, Target Isolated, Co-op 1.15/1.30/1.10, Rest 0.70, Blind 0.80. Ảnh chỉ chứng minh hệ số hiển thị, chưa chứng minh director chạy tự nhiên. Tension 0.00 khi đang ở trạng thái Hunt cho thấy cảnh này được dựng bằng MCP.

## Lỗi cần sửa
Không có lỗi chặn. Các điểm dưới đây nên xử lý ở vòng sau.

## Ghi chú
- `ChildConversationUI.cs:52,81,91,105,108`, `PlayerInteractor.cs` (`ShowPrompt`) và `ChildConversation.cs:129,133-134`: chữ hiển thị viết thẳng trong code bằng `Loc.Pick` hoặc chuỗi cứng, không đi qua `BW_TextTable`. Chưa vi phạm luật cứng nhưng lệch quy ước "text cho người chơi ở Data/".
- `ChildConversationUI.cs:43-47`: phím Q mở ô nhập rồi gọi `ActivateInputField` trong cùng frame, có thể làm ký tự "q" lọt vào ô. Ảnh chụp dùng nút UI nên chưa kiểm được phím thật.
- Việc 2: `DIRECTOR COOP` lấy từ vị trí đặt bằng MCP (95,56 m giữa hai proxy), không phải một tình huống chơi tự nhiên. Đủ để chứng minh hệ số và logic chọn mục tiêu, chưa đủ cho nhịp căng thẳng trong ván thật.
- Mô hình trả lời bằng đại từ "tôi", chưa đúng giọng trẻ con. Báo cáo đã tự ghi nhận điểm này.
- Câu trả lời đến lúc game đang Paused sẽ bị bỏ lặng lẽ (`ChildConversation.cs:48-50`), không báo gì cho người chơi.
- Cụm "va li" ở dòng phụ đề nhắc việc là lỗi dữ liệu có từ trước, ngoài phạm vi vòng này.
- Báo cáo ghi "Người làm: Codex" trong khi kế hoạch giao Gemini. Chỉ là chênh lệch hành chính.
- Các file `Fonts/*SDF.asset` bị sửa là do Unity tự ghi khi Play. Báo cáo đã ghi nhận.

KẾT LUẬN: ĐẠT
