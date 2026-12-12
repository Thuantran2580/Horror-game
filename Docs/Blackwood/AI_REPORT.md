# AI trong Blackwood Manor

## Bà Peake

Bà Peake dùng máy trạng thái hữu hạn (`HousekeeperBrain`) và `NavMeshAgent`. `HousekeeperAI` lấy dữ liệu cảm nhận, chọn điểm tới và điều khiển hoạt ảnh. Thanh tìm kiếm khi mất dấu thuộc trạng thái `Suspicious`. Sáu trạng thái trong mã nguồn được nối như sau.

```mermaid
stateDiagram-v2
    [*] --> Patrol
    Patrol --> Suspicious: Nghe tiếng động hoặc thấy đèn rọi
    Patrol --> Hunt: Thấy người có thể tiếp cận
    Patrol --> Inspect: Thấy người vào chỗ trốn
    Suspicious --> Patrol: Hết thời gian tìm kiếm
    Suspicious --> Hunt: Thấy lại người chơi
    Suspicious --> Inspect: Thấy người vào chỗ trốn
    Hunt --> Suspicious: Mất dấu hoặc không thể tiếp cận
    Hunt --> Inspect: Thấy người vào chỗ trốn
    Hunt --> Kill: Thấy mục tiêu trong tầm bắt
    Inspect --> Hunt: Người chơi rời chỗ trốn và bị nhìn thấy
    Inspect --> Suspicious: Người chơi rời chỗ trốn và mất dấu
    Inspect --> Kill: Nín thở thất bại
    Inspect --> Patrol: Kiểm tra xong
    Hunt --> Stunned: Đèn pin, flash hoặc lược
    Patrol --> Stunned: Đèn pin, flash hoặc lược
    Stunned --> Suspicious: Hết choáng do đèn pin
    Stunned --> Hunt: Hết choáng do flash
    Stunned --> Patrol: Hết choáng do lược
    Kill --> Patrol: Đặt lại sau khi bắt
```

Bà lần theo lộ trình trên NavMesh, kiểm góc nhìn, khoảng cách và vật cản trước khi đuổi. Sự kiện tiếng động đưa vị trí và bán kính nghe vào vòng cảm nhận. Bà chỉ kiểm tra điểm đi tới được, với Nhà Hale và vùng đệm là khu vực cấm. `LightExposure` tích lũy độ chói khi đèn pin rọi đúng mặt và giảm khi tắt đèn hoặc quay đi. Bà chậm lại khi bị rọi, choáng khi thanh đầy rồi tạm thời nhờn đèn.

## Đạo diễn AI

`HorrorDirector` là lớp C# thuần. Nó điều chỉnh căng thẳng dựa trên những lần người chơi suýt bị bắt, thời gian từ lúc gặp gần nhất, số người còn sống và mức pin đèn. Căng thẳng cao làm giảm tốc tuần và tăng thời gian nghỉ. Khi lâu mất dấu và nhịp căng thẳng thấp, bà có thể ưu tiên điểm tuần gần người chơi trong cùng nhóm điểm tuần. Tham số cấu hình giới hạn thay đổi tốc tuần ở ±15%.

Khi có hai kết nối, máy chủ dùng các hệ số mặc định 1,15 cho tốc tuần và đuổi, 1,3 cho bán kính nghe, 1,1 cho tầm nhìn, 0,7 cho nghỉ và 0,8 cho thời gian choáng do đèn pin. Điều chỉnh nhịp tuần áp cùng hệ số co-op. Trong các mục tiêu nhìn thấy và tiếp cận được, bà ưu tiên người cách đồng đội hơn 12 m, rồi người gây tiếng động mạnh hơn, rồi người gần hơn. Bản Development và Editor có bảng F3 để xem trạng thái FSM, nhịp, hệ số và thời gian trả lời gần nhất.

## Hồn trẻ em và Ollama

Sau khi người chơi gọi đúng tên, nhắm vào đốm sáng và bấm Q hoặc chạm **Hỏi em…**. Client co-op gửi yêu cầu bằng RPC có quyền chủ nhân. Máy chủ kiểm tiến trình, tầm tương tác, vật cản và nhịp gửi rồi gọi Ollama. Chơi đơn gọi Ollama từ tiến trình game. Kết quả gửi riêng về người hỏi và hiện qua phụ đề. Docker dùng `http://ollama:11434`, còn Host và chơi đơn mặc định dùng `http://127.0.0.1:11434`.

Prompt dùng tên, tuổi, tính cách, cái chết, nguyện vọng và tối đa năm câu thoại của em. Manh mối đưa vào prompt là những mục đã đọc trong tiến trình. Prompt yêu cầu giọng trẻ con sợ hãi, theo ngôn ngữ game, tối đa hai câu. Trước khi hiện phụ đề, game cắt độ dài, lọc ký tự theo font và loại các câu chứa mã hoặc cụm lời giải trong dữ liệu. Những ràng buộc này giảm nguy cơ lộ lời giải, vì mô hình vẫn có thể diễn đạt lại một manh mối bằng từ khác.

`BW_AIConfig` lưu địa chỉ, model `qwen2.5:1.5b`, thời hạn mặc định 8 giây, giới hạn 80 token và nhiệt độ. Game dùng câu thoại có sẵn khi dịch vụ dừng, lỗi, hết hạn hoặc câu trả lời bị lọc. Địa chỉ được giới hạn ở Ollama trong compose hoặc loopback. Yêu cầu chỉ đưa câu hỏi và ngữ cảnh cốt truyện sang dịch vụ cục bộ. Tính năng không cần khóa API.

## AI dùng trong quá trình làm game

Claude, Gemini và Codex tham gia quy trình lập kế hoạch, thực hiện và chấm độc lập. Kế hoạch, kết quả và bài học lưu tại [Docs/Blackwood/Orchestration](Orchestration/README.md).

Tripo và TRELLIS hỗ trợ dựng mô hình 3D. ElevenLabs hỗ trợ tạo thoại, sau đó nhóm tích hợp và kiểm tra trong Unity.

## Học tăng cường: Bà Peake học săn

Trong arena, Bà Peake quyết định điểm đến mỗi 0,5 giây game. Vector quan sát gồm 55 giá trị về vị trí và hướng của bà, bot đang thấy hoặc nơi thấy lần cuối, tiếng động, ánh đèn, choáng và độ mới của 32 điểm mốc. Cảm biến 13 tia bổ sung 26 giá trị về chướng ngại. Mô hình có 35 hành động rời rạc gồm 32 điểm mốc, vị trí thấy lần cuối, vị trí có tiếng động và đuổi thẳng bot khi nhìn thấy. Mặt nạ khóa hành động thiếu dữ liệu hoặc bị giới hạn theo tầng. Bắt được bot thưởng +1, mỗi quyết định phạt 0,0005, một lần bị chói phạt 0,2 và lần đầu đến nguồn tiếng động mới thưởng 0,02. Tập kết thúc khi bắt được bot, bot ở Nhà Hale đủ 20 giây hoặc hết 180 giây.

Arena giữ sàn, tường, cửa, chỗ trốn, đoạn sân và vùng an toàn Nhà Hale để chạy NavMesh. Explorer khám phá phòng, Hider tìm chỗ trốn, Sprinter chạy về vùng an toàn và Flashlighter rọi đèn vào mặt Bà Peake. Lịch huấn luyện bắt đầu với Explorer chậm ở tầng trệt (0,65×), mở hai tầng và đủ bốn tính cách (1,0×), rồi tăng tốc bot (1,12×) và xác suất Flashlighter từ 25% lên 45%. Ngưỡng thưởng chuyển giai đoạn theo YAML là 0,65 và 0,55.

Cấu hình Kaggle dùng PPO với hai lớp 128 nút và LSTM (bộ nhớ 128, độ dài chuỗi 64), batch 256, buffer 4.096, horizon 128, gamma 0,99, lambda 0,95, epsilon 0,2, beta 0,005, ba epoch mỗi lượt cập nhật và tốc độ học 0,0003 giảm tuyến tính. Bốn môi trường chạy trên Kaggle CPU x4, hệ số thời gian 20. Lượt thực tế đạt **10.000.000 bước trong 10,82 giờ**, phần thưởng đầu 0,483, cuối 0,798 và đỉnh 0,979. Trung bình trượt dao động ban đầu, tăng đến khoảng 0,8 sau khoảng 4 triệu bước và kết thúc quanh 0,84. [Đường cong phần thưởng](../../Tools/ML/rl/out/reward_curve.png)

`BlackwoodRLEval` chạy 200 tập cho mỗi chính sách với cùng 200 seed bot, 50 tập mỗi tính cách. FSM dùng heuristic của arena. Thời gian trung bình chỉ tính các tập bắt được. [Dữ liệu từng tập](../../Tools/ML/rl/out/eval.json) · [Biểu đồ](../../Tools/ML/rl/out/eval_bars.png)

| Bot | Chính sách | Bắt được | Thời gian khi bắt (s) | Bị chói |
|---|---|---:|---:|---:|
| Explorer | FSM | 46/50 (92.0%) | 71.24 | 0 |
| Explorer | PPO + LSTM | 40/50 (80.0%) | 41.57 | 0 |
| Explorer | Ngẫu nhiên | 7/50 (14.0%) | 27.43 | 0 |
| Hider | FSM | 40/50 (80.0%) | 36.24 | 0 |
| Hider | PPO + LSTM | 50/50 (100.0%) | 30.68 | 0 |
| Hider | Ngẫu nhiên | 30/50 (60.0%) | 88.97 | 0 |
| Sprinter | FSM | 16/50 (32.0%) | 14.57 | 0 |
| Sprinter | PPO + LSTM | 17/50 (34.0%) | 15.34 | 0 |
| Sprinter | Ngẫu nhiên | 19/50 (38.0%) | 35.11 | 0 |
| Flashlighter | FSM | 49/50 (98.0%) | 58.35 | 1 |
| Flashlighter | PPO + LSTM | 42/50 (84.0%) | 44.88 | 4 |
| Flashlighter | Ngẫu nhiên | 10/50 (20.0%) | 43.54 | 29 |
| Tổng | FSM | 151/200 (75.5%) | 51.78 | 1 |
| Tổng | PPO + LSTM | 149/200 (74.5%) | 35.86 | 4 |
| Tổng | Ngẫu nhiên | 66/200 (33.0%) | 60.06 | 29 |

PPO bắt được ít hơn FSM 2/200 tập. Trong các tập bắt được, PPO nhanh hơn trung bình 15,92 giây. Chênh lệch phụ thuộc tính cách. PPO bắt toàn bộ Hider, còn FSM bắt nhiều Explorer và Flashlighter hơn. Sprinter có tỉ lệ bị bắt thấp nhất trong nhóm PPO. Ngẫu nhiên vượt PPO 2 tập với Sprinter nhưng thấp hơn 83 tập khi gộp cả bốn tính cách.

Trong `BW_Main`, FSM vẫn xử lý choáng, kiểm tra chỗ trốn và bắt người. PPO dùng cảm nhận từ người chơi thực để chọn đích di chuyển. Arena có ít đồ vật hơn và dùng bot theo bốn kịch bản cố định. Kết quả đo này mô tả các seed và cấu hình đã chạy.

Trong lượt thử đêm 1 của `BW_Main`, F3 ghi trạng thái Hunt và hành động Chase. Hai khung F3 ghi 2,79 ms khi tuần và 2,98 ms khi đuổi. Lượt đi bộ chẩn đoán 180 giây hoàn tất chín vòng tầng trệt và không có khoảng Bà Peake đứng yên quá 10 giây. Lượt đó không phát sinh truy đuổi. Số đo độ trễ là hai lần suy luận quan sát được trong Editor.

Để huấn luyện lại cục bộ, dùng `Tools/ML/rl/train_peake.ps1`. Thêm `-Resume -Minutes 240` khi tiếp tục từ checkpoint. Sau khi có ONNX, chạy `Tools/ML/.venv-rl/Scripts/python.exe Tools/ML/rl/rl2_artifacts.py model` để tạo bản cho Unity có thêm đầu ra xác suất. Sau khi công cụ Unity ghi `eval.json`, chạy cùng script với đối số `plot` để vẽ `eval_bars.png`.

## Thị giác máy tính: YOLO phát hiện vật thể

Ống kính AI dùng YOLOv8n của Ultralytics để đánh dấu Bà Peake, đốm sáng linh hồn, vật phẩm, chỗ trốn và cửa trên khung hình của Alex. Trọng số ban đầu `yolov8n.pt` được huấn luyện trên COCO rồi tinh chỉnh với dữ liệu Blackwood Manor.

Unity chiếu tám góc hộp 3D lên ảnh, cắt khung ở mép ảnh và mặt phẳng gần, bỏ khung dưới 8 px và giữ nhãn khi nhìn thấy ít nhất 3/9 điểm kiểm che khuất. Có 12.000 ảnh từ bốn lượt ngày/đêm của Alex và Evelyn, trong đó 1.178 ảnh nền (9,82%). Chia theo nhóm lượt chơi và phòng được 9.584 ảnh train, 1.213 validation và 1.203 test. Kiểm tay 50 ảnh ngẫu nhiên thấy 2 ảnh có nhãn cửa lệch ở mép ảnh. [Thống kê tập](../../Tools/ML/yolo/out/dataset_stats.json) · [Kiểm nhãn YL1](Orchestration/YL1_gemini_report.md)

Lượt Kaggle dùng Tesla T4, ảnh 640 × 640 và batch 32. Script đặt seed 0, 4 workers, patience 50, cosine learning rate và ngân sách 8,5 giờ. `train_summary.json` ghi 322 epoch trong 7,03 giờ. Chỉ số test tổng hợp gồm **mAP50 0,880**, **mAP50–95 0,736**, precision 0,939 và recall 0,832. [Chỉ số test](../../Tools/ML/yolo/out/metrics.json) · [Tóm tắt lần chạy](../../Tools/ML/yolo/out/train_summary.json)

| Lớp | Ảnh có lớp | Khung | Precision test | Recall test | AP50 test | AP50–95 test |
|---|---:|---:|---:|---:|---:|---:|
| Bà Peake | 3.240 | 3.240 | 0,995 | 0,982 | 0,990 | 0,832 |
| Linh hồn | 2.178 | 2.178 | 0,991 | 0,986 | 0,989 | 0,911 |
| Vật phẩm | 2.566 | 3.165 | 0,894 | 0,581 | 0,689 | 0,462 |
| Chỗ trốn | 879 | 955 | 0,859 | 0,695 | 0,777 | 0,618 |
| Cửa | 6.478 | 9.145 | 0,956 | 0,915 | 0,952 | 0,854 |

Các đường loss huấn luyện giảm qua lượt chạy. Recall vật phẩm thấp nhất trong năm lớp. [Biểu đồ huấn luyện](../../Tools/ML/yolo/out/results.png) · [Ma trận nhầm lẫn test](../../Tools/ML/yolo/out/test_confusion_matrix.png) · [Đường precision–recall test](../../Tools/ML/yolo/out/test_BoxPR_curve.png) · [Dự đoán Bà Peake và cửa](../../Tools/ML/yolo/out/pred/bw_4803dbacc756_001430.jpg) · [Dự đoán đốm sáng](../../Tools/ML/yolo/out/pred/bw_8e8556f6c9ea_000891.jpg)

Unity Inference Engine dùng GPUCompute với ONNX opset 15 cỡ 640 trên PC và CPU với cỡ 320 trên Android. Bộ dò sao chép ảnh camera đã render vào RenderTexture nhỏ, đọc bất đồng bộ và đệm màu 114 quanh ảnh vừa thu nhỏ để giữ tỉ lệ. Sau khi chạy mô hình, bộ dò lọc điểm tin cậy từ 0,25, loại khung trùng trong cùng lớp bằng NMS ở IoU 0,45 và ánh xạ khung về ảnh camera. Giới hạn thu ảnh là 4 lần/giây. Hai bản ONNX khớp với Ultralytics trên cùng 20 ảnh test sau NMS (IoU thấp nhất 0,999994).

Tại cùng góc nhìn trong nhà ở 1920 × 1080, Windows Editor đo 100 lần bằng GPUCompute, trung bình **45,71 ms/lần**, **59,09 FPS khi bật** và **59,70 FPS khi tắt** Ống kính AI. Độ trễ gồm thời gian từ lúc giao việc suy luận đến khi đọc được kết quả. Lượt đêm ngoài sân có giật nặng trong Editor, chỉ hoàn tất hai mẫu đúng khoảng cách 5–20 m trong 10 giây. Một mẫu có khung khớp Bà Peake với mức tin cậy 0,885.

Bản Windows Development tại 1920 × 1080, Direct3D 11, GeForce RTX 3050 Ti Laptop GPU, đo trung bình **48,38 ms/lần** sau 100 lần suy luận. Trong cùng góc nhìn, FPS trung bình **55,18 khi bật** và **58,58 khi tắt** bộ dò.

APK Android ARM64 đã được dựng lại và kiểm chữ ký v2. Chưa đo thời gian chạy mô hình 320 trên thiết bị vì ADB không phát hiện máy Android.

Tập chỉ gồm hình trong game, ít nhóm đêm trong test và có nhãn cửa lệch ở mép. Kết quả còn phụ thuộc ánh sáng, vị trí và kích cỡ mục tiêu. Mô hình YOLOv8n dùng giấy phép AGPL-3.0. [Giấy phép](../../Tools/ML/yolo/LICENSES.md)

Để huấn luyện lại, dùng `Tools/ML/yolo/train_yolo.ps1` cục bộ hoặc `Tools/ML/kaggle/yolo_kaggle.py` với gói dữ liệu YL1 trên Kaggle. Đánh giá trên tập test và xuất lại cả hai bản ONNX trước khi chép vào `Assets/BlackwoodManor/ML/`. [Notebook huấn luyện](../../Tools/ML/yolo/train_yolo.ipynb)
