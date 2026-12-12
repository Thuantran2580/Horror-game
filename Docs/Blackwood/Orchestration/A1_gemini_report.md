Người làm: Codex

# A1 — Hỏi hồn trẻ em và đạo diễn Bà Peake

## Việc đã làm theo từng mục của kế hoạch

1. Sau bước Nhận ra, đốm sáng thêm lựa chọn Q trên PC và nút **Hỏi em…** trên Android. Ô hỏi dùng TMP, giới hạn 160 ký tự. Bản chơi đơn gọi Ollama cục bộ. Co-op gửi RPC có quyền chủ nhân, máy chủ kiểm tầm với, vật cản và tiến trình, rồi trả riêng qua phụ đề. Prompt dùng dữ liệu nhân vật, năm câu mẫu và danh sách manh mối đã đọc. Game giới hạn câu trả lời, lọc ký tự theo font và dùng thoại dự phòng khi Ollama lỗi.
2. `HorrorDirector` tính căng thẳng và điều chỉnh nhịp tuần. `HousekeeperAI` áp hệ số máy chủ cho tốc tuần và đuổi, bán kính nghe, tầm nhìn, nghỉ và choáng do đèn. Mục tiêu ưu tiên xét khoảng cách đồng đội và tiếng động gần đây. `BW_AIConfig.asset` lưu thông số và được nối qua `BlackwoodM0Builder.WireA1` vào `BW_Main` bằng lệnh Edit Mode hẹp.
3. Bảng F3 trong Editor và bản Development hiện FSM, căng thẳng, hệ số director và thời gian LLM.
4. Bổ sung phần A1 vào `Docs/Blackwood/AI_REPORT.md` và cập nhật changelog cùng hướng dẫn chơi.
5. Chạy dịch vụ Ollama từ Compose với `qwen2.5:1.5b`, hỏi ba câu trong game rồi dừng dịch vụ và hỏi lại. Docker Hub ngắt kết nối tải ảnh, nên dùng cùng ảnh Ollama qua mirror rồi chạy dịch vụ Compose đã có sẵn.

## Ảnh

Bốn ảnh Game View 1920 × 1080 trong `Temp/Blackwood/a1/`, đã mở để tự kiểm.

- `a1_ask_ollie.png` hiện hộp “Hỏi Ollie”, câu hỏi đã nhập, hai nút **Đóng** và **Gửi** trên nền đốm sáng xanh lam cạnh bàn. HUD ghi Ngày 1/2, Chập tối.
- `a1_llm_answer.png` hiện phụ đề “Tôi đang sợ nước.” bên dưới nút **Hỏi em…**. Dòng cần túi đất nằm thấp hơn, tách khỏi phụ đề.
- `a1_fallback.png` hiện đầy đủ “Anh/chị biết tên tớ à? Trốn đi, bà ấy tới đấy!” sau khi dừng Ollama. Nút **Hỏi em…** nằm phía trên và không che chữ.
- `a1_ai_debug.png` cho thấy bảng góc trái ở lượt Host, trạng thái `Hunt`, `Tension 0.00` và `Target: Isolated`. Các hệ số co-op lần lượt hiển thị 1.15, 1.30, 1.10, 0.70 và 0.80. Dòng thời gian LLM là dấu gạch ngang vì ván co-op này chưa hỏi Ollie. Bóng Bà Peake đứng gần giữa khung cảnh rất tối.

## Kiểm thử

- `run_tests` EditMode nhóm `Blackwood.Tests`. **Passed 136**, **Failed 0**, bỏ qua 0. Sáu ca A1 kiểm nhịp tuần, ba tình huống ưu tiên và hệ số co-op, dữ liệu prompt và giới hạn câu trả lời.
- `read_console` trả 0 lỗi sau khi dừng Play và xóa Console, rồi vẫn trả 0 lỗi sau EditMode. Trong Play, Host ghi một lỗi hàng đợi nhận Unity Transport đầy. Virtual Player không đồ họa ghi lỗi thiếu thiết bị đồ họa và cảnh báo được ghi ở mức lỗi về Asset Database chỉ đọc.
- Chơi thử slot 2, vào từ menu bằng luồng nạp Lộ trình B. Dùng API cốt truyện của game để mở đêm 1, đọc manh mối và đặt Ollie ở Nhận ra. Đặt hướng camera vào đốm sáng để gửi qua nút UI.

| Câu hỏi nguyên văn | Phụ đề nguyên văn | Độ trễ |
|---|---|---:|
| Ollie, em đang sợ điều gì? | Tôi đang sợ nước. | 6.808 ms |
| Ollie, em có nhớ tên của mình không? | Tôi không nhớ tên mình, nhưng tôi nhớ một điều, đó là tôi đã cố gắng đẩy nắp lên. | 4.943 ms |
| Em cảm thấy thế nào lúc này? | Em cảm thấy lạnh và lo lắng vì nắp bể nước nặng quá. | 1.436 ms |

```text
LLM OK 6808 ms, 4943 ms, 1436 ms
LLM FALLBACK OK 2055 ms
DIRECTOR COOP speed=1.15 hearing=1.3 target=Isolated
```

Câu dự phòng đối chiếu với dòng thoại Ollie ở bước nhận tên. Host (Evelyn) và Virtual Player (Alex) kết nối qua `127.0.0.1:7777`. Máy chủ có hai người chơi, đo 95,56 m giữa hai proxy và chọn Host đang tách nhóm. Đặt vị trí thử qua MCP rồi gọi bước cảm nhận phía server để ghi kết quả. Tầm nhìn 1,1, nghỉ 0,7 và thời gian chói 0,8.

## Giới hạn / việc chưa làm

- Ollama mất khoảng 15,4 giây để nạp nguội trên máy này. Ba phép đo trong game dùng model đã được nạp. Câu thứ hai trả lời lệch tiến trình Nhận ra và hai câu đầu dùng đại từ “tôi”. Bộ lọc dựa trên dữ liệu lời giải và khả năng hiển thị của font. Mô hình vẫn có thể diễn đạt sai hoặc dùng từ khác để nhắc tới thông tin ngoài prompt.
- Game View dùng cấu hình Android trên Editor. Đã gửi câu hỏi qua nút giao diện trong Editor, chưa kiểm bàn phím ảo trên điện thoại thật.
- Lượt Virtual Player có đồ họa dừng khi Unity hết bộ nhớ cấp texture. Lượt không đồ họa đầu mất kết nối do Unity Transport hết hạn. Lượt thử lại kết nối và ghi được kết quả director. Phép thử co-op đo director, còn ba câu Ollama và câu dự phòng được chạy trong ván đơn. Bảng F3 được bật qua MCP để chụp ảnh. Chưa kiểm bấm phím F3 vật lý.
- Đã dừng Play, đóng Virtual Player, khôi phục Editor PlayerPrefs và ô lưu 2. Bản xuất registry sau khôi phục và save slot 2 đều trùng SHA-256 với bản sao đầu lượt. Unity ghi lại `BeVietnamPro-Regular SDF.asset`, đã checkout riêng file này. Ba font đã sửa từ đầu lượt được giữ lại (`BeVietnamPro-SemiBold`, `NotoSerif-Bold`, `NotoSerif-Regular`).

## Kết quả cổng

```text
GATE A1: PASS  (25/25 mục đạt, 11:53:59)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/A1_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/AI/HorrorDirector.cs
  [PASS] có thay đổi: Docs/Blackwood/AI_REPORT.md
  [PASS] có thay đổi: Assets/BlackwoodManor/Data/Configs/BW_AIConfig.asset
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/A1_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] ảnh Temp/Blackwood/a1/*.png ≥ 4
  [PASS] ảnh chụp mới trong vòng: a1_ask_ollie.png
  [PASS] ảnh chụp mới trong vòng: a1_llm_answer.png
  [PASS] ảnh chụp mới trong vòng: a1_fallback.png
  [PASS] ảnh chụp mới trong vòng: a1_ai_debug.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/A1_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: LLM OK
  [PASS] báo cáo có mục/chữ: LLM FALLBACK OK
  [PASS] báo cáo có mục/chữ: HorrorDirector
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo có mục/chữ: DIRECTOR COOP
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```
