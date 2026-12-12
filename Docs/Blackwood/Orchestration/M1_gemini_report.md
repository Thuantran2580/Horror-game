Người làm: Codex (GPT-6)

# M1 — Android

## Việc đã làm theo từng mục của kế hoạch

1. Unity 6000.3.21f1 nhận Android Build Support. External Tools trỏ tới SDK, NDK r27c và OpenJDK 17.0.18 đi kèm Editor. Cả ba đường dẫn tồn tại và BuildPipeline xác nhận hỗ trợ Android.
2. `Scripts/Mobile/` tạo HUD khi `BW_Main` chạy trên Android hoặc trong Simulator. Cần trái và nút dùng Input System On-Screen Stick/Button. Vuốt nửa phải đổi góc nhìn. Tương tác, nấp, nín thở, dùng đèn hoặc dụng cụ đang cầm, đổi đồ, chạy, tạm dừng, sổ tay, lịch và thay pin dùng các thao tác gameplay hiện có. Nút hiển thị rộng 122–170 px, cao 120 px tại 1080p. Màn hình kết thúc nhận chạm để tiếp tục.
3. Android tự chọn mức Mobile hiện có. `Mobile_RPAsset.asset` dùng render scale 0,7 và bóng 25 m. Camera Mobile giới hạn 95 m. Đã tắt sương thể tích, motion blur, film grain, depth of field và hạt bụi trên Mobile.
4. `UIFactory.cs` căn UI mobile theo chiều cao và đưa nội dung vào vùng an toàn. Chữ tạo qua UIFactory tối thiểu 18 px ở chiều cao tham chiếu 1080 px. HUD Mobile giữ mục tiêu và ẩn thẻ phím PC. Kiểm trong Simulator ở 1920×1080 và 2400×1080. Ở 2400×1080, vùng an toàn là x=139, rộng 2261 px, và không nút nào nằm ngoài vùng đó.
5. Ô IP sảnh co-op dùng `TMP_InputField` với bàn phím số và dấu câu trên Android. Simulator kiểm được lấy tiêu điểm ô IP và dùng sảnh kết nối Docker qua IPv4 LAN, UDP 7777. Sảnh hiện “Đã kết nối! Đang vào dinh thự Blackwood...”. Log máy chủ xác nhận yêu cầu được duyệt.
6. `BlackwoodBuildTools.BuildAndroid()` xuất APK từ các cảnh đang bật trong Build Settings. Player Settings bật quyền Internet và giới hạn xoay ngang.

`ANDROID BUILD OK | 941835136 bytes | Builds/Android/Blackwood.apk`

Unity báo `Succeeded` sau 1.484,7 giây, 0 lỗi và 1.275 cảnh báo. `aapt` xác nhận ARM64, min SDK 25, target SDK 36 và quyền `android.permission.INTERNET`. `apksigner verify` xác nhận chữ ký APK v2.

## Ảnh — mô tả từng ảnh

Đã mở cả bốn ảnh dưới `Temp/Blackwood/m1/` và kiểm kích thước PNG 1920×1080.

- `m1_touch_hud.png` — Nhà Hale, buổi Sáng ngày 1. Giường sọc sáng ở giữa, tay cầm đèn ở bên phải. Cần tròn màu vàng ở dưới trái, các nút tối có viền ở bên phải. Ô mục tiêu, bảng ngày, thanh đồ và pin vẫn đọc được. Hai cụm nút tránh các bảng HUD.
- `m1_mobile_quality.png` — Nhà Hale, Chập tối ngày 1. Đèn pin chiếu một mảng sáng lên giấy dán tường, sàn và cửa sổ ở rìa vẫn tối. Cần trái, các nút phải và bộ đếm Ollie/Toby vẫn hiện.
- `m1_lobby_android.png` — Bảng “CHƠI CÙNG BẠN” trên nền mặt tiền dinh thự, có ô IP, dòng đã kết nối và nút Hủy. Bàn phím gốc Android không xuất hiện trong ảnh.
- `m1_pc_unchanged.png` — Game View desktop ở cùng góc Nhà Hale. Thấy giường sọc, tay cầm đèn, bảng tiến trình và thanh đồ. Không có cần tròn hay nút cảm ứng. Đây là ảnh chụp lại trên Editor đang ở target Android, với thiết bị mô phỏng đã tắt. Lượt hồi quy trên target Windows trong Editor được chạy riêng.

Lượt hồi quy Windows ban đầu còn sinh 5 ảnh phụ đã mở xem. Ảnh ban ngày cho thấy thuyền gỗ dưới đáy bể và lời nhắc lấy thuyền. Ba ảnh đêm lần lượt thấy đốm xanh cạnh bể, lời nhắc trao thuyền sau khi còn 2/3 lượt, và đốm Ollie sáng trắng kèm thông báo giải thoát. Ảnh cuối thấy phòng tối sau khi đốm đã tắt và hàng Ollie đã đủ chấm vàng. Các ảnh phụ ở thư mục tạm của lượt đầu không còn sau khi mở lại Editor.

## Kiểm thử

- Unity Editor target Windows, subtarget Player, slot 2. `BlackwoodM0Playtest.Start()` đạt **12/12 bước**, log lượt chơi ghi **0 Console errors** và in `PLAYTEST OLLIE FREED`. Lượt này thử cả lưu và nạp lại sau khi giải thoát Ollie.
- Trong Simulator, phát sự kiện con trỏ vào chính các thành phần On-Screen. Người chơi đi 1,329 m, đổi hướng nhìn 7,20°, có trạng thái chạy và đèn chuyển từ tắt sang bật. Mở lịch ngày 2 và menu tạm dừng đều làm HUD cảm ứng ẩn.
- **55,82 FPS** tại 1920×1080, cấu hình Mobile, cảnh Chập tối. Bỏ 2 giây đầu và đếm 559 frame game khác nhau trong 10,014 giây theo `Time.unscaledDeltaTime` trong Device Simulator, D3D11, RTX 3050 Ti Laptop. Lượt đo dùng giới hạn 60 FPS.
- Docker ghi `SERVER READY port=7777` và `Approval client=3 current=0 approved=True` ở lượt chụp sảnh. Hai lượt thử sảnh trước đó cũng được duyệt. Đã hủy kết nối sau khi chụp.

- `run_tests` EditMode, nhóm `["Blackwood.Tests"]`, job `45692229659f46b98e0733bebd031fc9`. **Passed: 130**, **Failed: 0**, bỏ qua 0. `read_console` trả 0 lỗi sau khi dừng Play, hoàn tất build và chạy test.

## Giới hạn / việc chưa làm

- ADB không thấy điện thoại. Chưa đo FPS trên điện thoại tầm trung, chưa kiểm IME Android gốc hoặc cử chỉ đa chạm bằng tay. Simulator và Docker chạy cùng máy, dùng địa chỉ IPv4 của giao diện LAN. Lượt này dừng ở kết nối sảnh và chưa chạy một ván hai thiết bị.
- Lượt Android đầu gặp lỗi GPU D3D12 khi vào Play. Mở lại Editor với `-force-d3d11` và khởi động lại cầu Unity MCP. Sau khi mở lại Editor, lượt chụp sảnh đầu báo lỗi vì mất thư mục đích. Đã tạo lại thư mục và chụp lại. Một truy vấn chẩn đoán ban đầu gặp nhãn TMP rỗng, và một truy vấn phản chiếu gặp overload trùng. Cả hai truy vấn đã sửa và chạy lại.
- Đã tìm lại bản PlayerPrefs xuất lúc 09:23 và snapshot cổng lúc 09:19. Đã nhập PlayerPrefs và đối chiếu lại trùng từng byte. Bản sao slot 2 trước lượt PC không còn. Slot 2 được đưa về đúng dữ liệu đã sao lưu sau lượt PC và trước lượt Simulator. Chỉ slot 2 được chọn trong các lượt thử.
- Để giải phóng ổ D, đầu ra Windows trước M1, các thư mục tạm `yl1_pilot`, `yolo_data`, `yolo_dataset` và cache build Android dùng junction sang `%LOCALAPPDATA%/Temp/Blackwood-M1-storage/`. Sau khi mở lại Editor, thư mục tạm `kaggle_upload` đã di chuyển không còn ở đường dẫn cũ và đích lưu trống. APK cuối đã được đưa về thư mục vật lý `Builds/Android/` trên D và kiểm lại chữ ký.

- Ba font SDF đã có sửa đổi trước M1 là `BeVietnamPro-SemiBold`, `NotoSerif-Bold` và `NotoSerif-Regular`. Đây cũng là ba font đang hiện trong Git status. Unity đã ghi thêm lên cả ba và chưa tìm lại được bản byte trước thử để khôi phục. SHA-1 hiện khác snapshot đầu vòng.

## Kết quả cổng

```text
GATE M1: PASS  (23/23 mục đạt, 10:51:00)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/M1_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Mobile/*
  [PASS] có thay đổi: Assets/BlackwoodManor/Editor/BlackwoodBuildTools.cs
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/M1_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] ảnh Temp/Blackwood/m1/*.png ≥ 4
  [PASS] ảnh chụp mới trong vòng: m1_touch_hud.png
  [PASS] ảnh chụp mới trong vòng: m1_mobile_quality.png
  [PASS] ảnh chụp mới trong vòng: m1_lobby_android.png
  [PASS] ảnh chụp mới trong vòng: m1_pc_unchanged.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/M1_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: ANDROID BUILD OK
  [PASS] báo cáo có mục/chữ: FPS
  [PASS] báo cáo có mục/chữ: PLAYTEST OLLIE FREED
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```

## Sửa theo bản chấm

- **1. Sổ tay.** Nút **Đóng** gọi đường đóng hiện có, trả thời gian chơi và HUD cảm ứng về trạng thái trước khi mở. Ẩn gợi ý phím PC khi dùng cảm ứng. `Assets/BlackwoodManor/Scripts/Notebook/NotebookUI.cs:154`.
- **2. Sơ đồ, bàn thờ và két sắt.** Evelyn có nút **Sơ đồ** trên HUD và nút **Đóng** trên bảng. Sơ đồ tính đường nối theo kích thước bảng trên màn hình rộng. Bàn thờ có nút **Đóng** để hủy chọn trang. Két có nút **Đóng**, **Xác nhận** và các ô tăng giảm số lớn hơn trên mobile. `Assets/BlackwoodManor/Scripts/Characters/DetectiveMindMap.cs:43`, `Assets/BlackwoodManor/Scripts/Characters/DetectiveMindMap.cs:70`, `Assets/BlackwoodManor/Scripts/Puzzles/CandleAltar.cs:100`, `Assets/BlackwoodManor/Scripts/Puzzles/SafeKeypad.cs:95`.
- **3. Bản địa hóa.** Các nhãn HUD cảm ứng, gợi ý Nín thở và Lịch, tiêu đề Cài đặt mobile và nhãn Đóng dùng `BW_TextTable` với nội dung tiếng Việt và tiếng Anh. `Assets/BlackwoodManor/Data/Configs/BW_TextTable.asset:1950`, `Assets/BlackwoodManor/Scripts/Mobile/MobileControls.cs:77`, `Assets/BlackwoodManor/Scripts/Core/BlackwoodHUD.cs:188`, `Assets/BlackwoodManor/Scripts/Story/M0SliceController.cs:875`, `Assets/BlackwoodManor/Scripts/UI/SettingsMenuUI.cs:101`, `Assets/BlackwoodManor/Scripts/UI/SettingsMenuUI.cs:144`.
- **4. Đổi đồ.** Nút cảm ứng bỏ qua ô rỗng và bỏ qua lần chạm trong lúc vật phẩm đang chuyển. `Assets/BlackwoodManor/Scripts/Inventory/HotbarInventory.cs:249`.

**Kiểm tra sau sửa.** Vào M0 qua luồng menu sẵn có, dùng slot 2 trong Device Simulator 2658×960 và tắt thiết bị bàn phím của Input System. Kiểm vị trí chạm bằng raycast UI rồi phát sự kiện con trỏ lên nút. Đã mở và đóng Sổ tay khi `pauseGameWhenOpen` bật, xác nhận HUD và thời gian tiếp tục sau khi đóng. Đã mở và đóng Sơ đồ, kiểm đường nối bám đúng thẻ manh mối. Mở két và bàn thờ qua hàm tương tác của hai vật thể, thử mã sai bằng nút **Xác nhận** và hủy chọn trang bằng **Đóng**. Đổi đồ đi từ ô 3 về ô 1, bỏ qua ô 4 trống và giữ ô 3 khi đang chuyển đồ. Lượt cuối có 17 xác nhận đạt trong `Temp/Blackwood/m1_review_backup/play_checks_final.txt`.

Đã thoát Play. EditMode `Blackwood.Tests` có **Passed: 130**, **Failed: 0** và bỏ qua 0, job `11344c93ca184ee98b6cad06c7ad250e`. `read_console` trả 0 mục lỗi. Đã khôi phục PlayerPrefs Editor, save slot 2 và ba font SDF về đúng bản sao trước lượt sửa, kiểm bằng SHA-256. Các sửa đổi font có sẵn trước lượt này được giữ theo bản sao. APK trong báo cáo thuộc bản build trước lượt sửa. Lượt sửa được xác minh trong Device Simulator.

**Ảnh sau sửa.** Đã mở và xem sáu ảnh 2658×960 trong `Temp/Blackwood/m1/`.

- `m1_touch_hud.png` — Nhà Hale buổi sáng, cần tròn bên trái và nút **Sơ đồ** trong cụm nút bên phải. Bảng mục tiêu, bảng ngày và thanh đồ tách khỏi các nút.
- `m1_mobile_quality.png` — Chập tối ngày 1, đèn pin chiếu lên giường sọc và tường. Cần và nút **Sơ đồ** vẫn đọc được. Lượt thử ghi nhận mức chất lượng Mobile.
- `m1_notebook_touch.png` — Sổ tay nền giấy có năm tab và nút **Đóng** ở góc trên phải, nằm trên hàng tab. HUD cảm ứng đã ẩn.
- `m1_mindmap_touch.png` — Bảng ghim có thẻ “Bức ảnh cuối cùng của Julian”, các thẻ dấu hỏi và đường nối bám đúng thẻ. Nút **Đóng** ở góc dưới phải.
- `m1_safe_touch.png` — Két có bốn ô số, các nút cộng trừ phía trên và dưới, cùng nút **Đóng** và **Xác nhận** ở hàng cuối.
- `m1_altar_touch.png` — Bảng chọn trang cho bệ Isabella Blackwood có một mục Vademecum và nút **Đóng** nằm bên dưới.

**Kết quả gate sau sửa**

```text
GATE M1: PASS  (23/23 mục đạt, 11:12:01)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/M1_gate.json
  [PASS] không chạm vùng cấm
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Assets/BlackwoodManor/Scripts/Mobile/*
  [PASS] có thay đổi: Assets/BlackwoodManor/Editor/BlackwoodBuildTools.cs
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/M1_gemini_report.md
  [PASS] có thay đổi: Docs/Blackwood/CHANGELOG.md
  [PASS] có thay đổi: Docs/Blackwood/HUONG_DAN_CHOI.md
  [PASS] ảnh Temp/Blackwood/m1/*.png ≥ 4
  [PASS] ảnh chụp mới trong vòng: m1_touch_hud.png
  [PASS] ảnh chụp mới trong vòng: m1_mobile_quality.png
  [PASS] ảnh chụp mới trong vòng: m1_lobby_android.png
  [PASS] ảnh chụp mới trong vòng: m1_pc_unchanged.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/M1_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: ANDROID BUILD OK
  [PASS] báo cáo có mục/chữ: FPS
  [PASS] báo cáo có mục/chữ: PLAYTEST OLLIE FREED
  [PASS] báo cáo có mục/chữ: run_tests
  [PASS] báo cáo có mục/chữ: Passed
  [PASS] báo cáo không có câu: /Failed: [1-9]/
  [PASS] báo cáo không có câu: /GameFlow[.]Set[(]/
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```
