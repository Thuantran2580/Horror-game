# RL2 — Kết quả kiểm tra độc lập

| Mục | Kết quả | Bằng chứng |
|---|---|---|
| 1. Phủ kế hoạch | ĐẠT (còn thiếu sót nhỏ) | Mục 0–6 đều có, chi tiết ở dưới. Riêng mục 4 chỉ đạt một phần: không có dòng `RL INGAME OK` đúng nguyên văn. |
| 2. Rà mã | ĐẠT | Không thấy soft-lock hay lỗi nặng. Có hai điểm cần lưu ý ở "Ghi chú". |
| 3. Ảnh | ĐẠT | Cả 5 ảnh đều mở được, thấy đúng nội dung (xem "## Ảnh"). |
| 4. Console | BỎ QUA | Phiên này không có Unity MCP. Báo cáo ghi 0 lỗi và `Passed: 136, Failed: 0` nhưng tôi không kiểm được. |
| 5. Trung thực | ĐẠT | Báo cáo nói thẳng RL (74,5%) không hơn FSM (75,5%). Dòng INGAME cũng ghi rõ `chase=0` ở lượt chẩn đoán. |

**Chi tiết mục 1:**
- **Mục 0 (đầu vào Kaggle):** `train_summary.json` ghi `train_steps=10000000`, `train_hours=10.82`, mã thoát 0. Báo cáo khớp số này.
- **Mục 1 (model):** model đã vào `Assets/BlackwoodManor/ML/`. Báo cáo ghi Unity xác nhận `ModelAsset` và `BW_Main.unity` đã gắn model. Tôi không tự kiểm lại được.
- **Mục 2 (gắn vào game):**
  - Builder gọi `BlackwoodPeakePolicySetup.Attach` (`BlackwoodHousekeeperBuilder.cs:174`).
  - `HousekeeperAI` đi qua `IPeakeNavigator` trong các trạng thái Patrol, Suspicious và Hunt (`HousekeeperAI.cs` quanh dòng 478–540).
  - Cài đặt "Bà Peake" lưu bằng `kh_peake_ai_mode` (`BlackwoodSettings.cs`, `SettingsMenuUI.cs:169`).
  - F3 có phần RL (`HorrorDirectorDebugUI.cs:43`).
  - Chạy trên server/host: `Update` tắt chính sách khi là replica hoặc `RemoteView`.
  - Không đụng `GhostAI.cs`.
- **Mục 3 (đánh giá):** 200 tập mỗi chính sách, cùng seed, đủ 4 tính cách. `eval.json` và `eval_bars.png` đều có. Số liệu trong `AI_REPORT.md:77-78` khớp báo cáo.
- **Mục 4 (chơi thử):** chỉ đạt một phần.
  - Lượt chẩn đoán 180 giây có `chase=0`.
  - Lượt cuối có 3 lần vào Hunt, 1 lần Peake đứng yên trên 10 giây (trong Kill, lúc chờ hồi sinh).
  - `RL CLASSIC OK switched=True` có đầy đủ.
- **Mục 5 (tài liệu):** `AI_REPORT.md:53` có mục "Học tăng cường: Bà Peake học săn".
- **Mục 6 (hai log):** đã cập nhật `CHANGELOG.md` và `HUONG_DAN_CHOI.md`.

## Ảnh
- `rl2_settings.png` — Tab Hiển thị, tiêu đề "Trò chơi" có hàng "Bà Peake" đang chọn "Học máy (AI)", chữ rõ, có nút Áp dụng.
- `rl2_f3_rl.png` — F3 hiện `Patrol`, "RL: Học máy (AI)", "Hành động: WP_14 | 1.13 ms", "3 lựa chọn cao nhất: WP 14 98 %…". Đọc được, dù cảnh rất tối.
- `rl2_ingame_chase.png` — Peake đứng giữa khung hình trong hành lang tối. F3 hiện `Hunt`, "Truy đuổi 100 %", 1.02 ms. Nhân vật mờ nhưng thấy được.
- `rl2_eval_bars.png` — Ba biểu đồ cột (tỉ lệ bắt, thời gian bắt, số lần chói) theo 4 tính cách và nhóm Tổng. Tổng: PPO 74,5%, FSM 75,5%, ngẫu nhiên 33%. Số lần chói: 4, 1 và 29.
- `rl2_reward_curve.png` — Phần thưởng trung bình trượt lõm xuống khoảng 0,18 lúc đầu rồi lên khoảng 0,84 ở 10 triệu bước. Khớp mô tả trong báo cáo.

## Lỗi cần sửa
Không có lỗi chặn. Hai điểm dưới đây nên xử lý ở vòng sau:
- `Docs/Blackwood/Orchestration/RL2_gemini_report.md:107`: dòng ghi là `RL INGAME chase=0 stuck=0`, không có chữ OK, nên không đúng yêu cầu `RL INGAME OK chase=<n> stuck=<n>` của kế hoạch. Cổng chỉ bắt được cụm "RL INGAME OK" vì báo cáo trích lại chính tên mục cổng ở dòng 145, 205 và 268. Vì vậy 34/34 của cổng chưa chứng minh được dòng này.
- `HousekeeperAI.cs` (`TryProjectPolicyDestination`) và `PeakeAgent.Navigation.cs:94-96`: mỗi chu kỳ quyết định gọi `CalculatePath` cho mọi điểm mốc hợp lệ (khoảng 40). Đây là việc nặng, chưa thấy báo cáo đo độ giật khung hình. Chỉ có độ trễ suy luận 1 ms, chưa tính phần này.

## Ghi chú
- Diff `Scripts/Editor` có nhiều file ngoài phạm vi RL2 (`GateLoopSequence`, `JumpscareFX`, `ModalUI`, `PhoneItem`, `BlackwoodVegetationTidy`…). Có vẻ là việc từ các vòng khác còn chưa commit. Tôi không chấm phần này.
- Các lỗi RL2 đã nêu ở `LESSONS.md` đều được xử lý:
  - FSM giữ đích do RL đặt: `RestoreFsmDestination`, `ReleasePolicyPath`.
  - Đường được kiểm khác đường được giao: `SetPath` đúng đường đã kiểm.
  - Chuỗi F3 ngoài `BW_TextTable`: có khóa `debug.peake.*` và `ui.peake_*` trong `BlackwoodContentUI.cs`.
- Trong `HorrorDirectorDebugUI.cs`, các nhãn F3 cũ như "Peake / FSM:" vẫn gắn cứng bằng tiếng Anh. Đây là mã có từ trước, không thuộc RL2.
- Ảnh F3 hiện tên điểm mốc thô (`WP_14`, `HidingSpot Cupboard`). Chấp nhận được cho bảng gỡ lỗi.
- Gameplay chỉ chạy khi `GameFlow.IsPlaying`: `SetPolicyEnabled(... && GameFlow.IsPlaying && !suspended ...)` tắt chính sách ngoài trạng thái Playing.
- Chưa thấy lỗi đăng ký sự kiện trùng: `OnDisable` gọi `SetPolicyEnabled(false)` và gỡ đủ các sự kiện.
- PPO chỉ ngang FSM, nhưng bắt nhanh hơn: 35,9 giây so với 51,8 giây. Chênh lệch này đã được báo cáo công khai.

KẾT LUẬN: ĐẠT
