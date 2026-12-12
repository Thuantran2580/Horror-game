# MAP — Thu hẹp vùng chơi cho vừa 1 kẻ săn + Bà Peake tuần thêm đoạn sân giữa Nhà Hale và dinh thự

Người lập: Claude Opus 5.5 (2026-12-03, người dùng chốt "cứ làm như bạn đã khuyên") · Người làm: **Gemini 4 Neon High** · Chạy ngay sau RL1 đã commit, **trước YL1** (ảnh YOLO phải chụp trên bản đồ mới; môi trường RL phải đóng gói lại có đoạn sân).
Đầu vào: `RL1_plan.md`, `RL1_gemini_report.md`, `HUONG_DAN_CHOI.md`, `Data/Configs/BW_StoryCampaign_B.asset`, dữ liệu Ollie/Toby (chỉ đọc), `Editor/BlackwoodVillaConverter.cs` (`VisibleArea`, `BuildExteriorBlockers`, `TrimPlayArea`), `Editor/BlackwoodHousekeeperBuilder.cs`, `Scripts/AI/HousekeeperAI.cs`.

## Mục tiêu
- Bản B chỉ có 1 kẻ săn (Bà Peake) nên vùng chơi phải **gọn**: chỉ những nơi cốt truyện bản B dùng tới.
- Đêm xuống, **chuyến đi giữa Nhà Hale và dinh thự cũng nguy hiểm**: Bà Peake có thể ra đoạn sân nối hai nhà. Nhà Hale vẫn là vùng an toàn, bà **không vào**.

## Việc
1. **Lập danh sách nơi bản B dùng tới** (đọc dữ liệu, không đoán): giường + lịch Nhà Hale, mọi manh mối/vật phẩm/đốm sáng/điểm nghi thức của Ollie và Toby (Bếp, bể nước, Phòng Ăn, Phòng Trẻ Em tầng 2, đồng hồ lớn tầng 2, Phòng Tám Người, hầm Nhà Hale, đoạn hầm sập…), chỗ trốn, pin, đường đi giữa chúng. Ghi bảng (tên, vị trí x/z, khu) vào báo cáo.
2. **Vùng chơi mới** = hình bao các nơi trên + đệm 8–12 m, gồm: Nhà Hale, đoạn sân/lối đi Nhà Hale ↔ dinh thự, dinh thự 2 tầng, đường xuống và đoạn hầm sập. Ghi `MAP AREA before=<m²> after=<m²>` (diện tích vùng người chơi đi được, tính từ NavMesh trước/sau).
3. **Chặn phần thừa** — sửa **trong công cụ** (`BlackwoodVillaConverter.BuildExteriorBlockers` và hằng số liên quan) **và** áp cùng thay đổi vào `BW_Main` đang mở bằng execute_code hẹp (không chạy converter đầy đủ), rồi lưu BW_Main:
   - Dời/thêm tường chặn vô hình `Bound_*` theo vùng mới; nơi người chơi nhìn thấy ranh giới thì đặt vật chắn **trông tự nhiên** (hàng rào sắt, cổng khóa có `[E] Khóa rồi`, đống gỗ đổ, bụi cây dày) dùng model/prefab đã có trong `Assets/BlackwoodManor` hoặc biến thể (không sửa ThirdParty).
   - Cửa trong dinh thự dẫn ra khu không dùng: khóa (thông báo "Cửa bị khóa" lấy text từ `BW_TextTable`).
   - **Không xóa** vật thể map gốc (chỉ chặn/khóa/ẩn bằng tắt renderer nếu thật cần cho hiệu năng — ghi rõ). Không sửa `Scenes/Source/*`.
   - Sương/khoảng nhìn: có thể giảm `far` camera người chơi hoặc tăng sương nhẹ nếu giúp che ranh giới — ghi số cũ/mới.
4. **Bà Peake ra sân** (sửa `BlackwoodHousekeeperBuilder`/config + áp vào BW_Main):
   - Bake lại NavMesh bao cả đoạn sân (gọi `Physics.SyncTransforms()` trước `BuildNavMesh()`); bảo đảm có đường nối qua cửa chính dinh thự.
   - Thêm 3–5 điểm tuần ngoài sân (giữa Nhà Hale và dinh thự) vào lộ trình tuần **ban đêm**; tỉ lệ ghé sân ~20–30 % thời gian tuần (tham số trong `HousekeeperConfig`, nhóm "Tuần ngoài sân").
   - Vùng cấm của bà: Nhà Hale + bán kính 3 m quanh cửa Nhà Hale (bà quay lại khi tới mép, kể cả khi đang đuổi — người chơi chạy về Nhà Hale vẫn an toàn như cũ).
   - Không sửa `GhostAI.cs`, không sửa đèn pin.
5. **Môi trường RL theo bản đồ mới**: chạy lại `Blackwood/ML/Build RL Arena` để `BW_RLArena` gồm cả đoạn sân + vùng cấm Nhà Hale (bot `Sprinter` chạy về Nhà Hale); thêm điểm mốc ngoài sân vào `BW_RLConfig`; build lại bản Linux và **đóng gói lại** `Temp/Blackwood/kaggle/bw_rl_env.zip` (cùng định dạng RL1). Chạy thử 10 phút (`train_peake.ps1 -Minutes 10 -RunId peake_map_smoke`) không lỗi.
6. **Kiểm hồi quy** (slot 2, `reg export`/`reg import` PlayerPrefs): chạy lại playtest có sẵn cho Ollie và Toby (`BlackwoodPlaytest`/`BlackwoodM0Playtest` — các dòng `PLAYTEST ...` như R6/R7) — vẫn qua; autowalker đi Nhà Hale → sân → dinh thự → tầng 2 → hầm không kẹt ở ranh giới mới. `BlackwoodAudit.Run()` không có lỗi mới.
7. **Hai log**; `HUONG_DAN_CHOI.md`: cập nhật mục Bà Peake ("ban đêm bà có thể ra đoạn sân giữa Nhà Hale và dinh thự — đi bộ, nhìn quanh trước khi băng qua") + vùng chơi đã gọn (cổng/hàng rào khóa là ranh giới).

## Kiểm tra
- Ảnh `Temp/Blackwood/map/`: `map_top_before.png`, `map_top_after.png` (nhìn từ trên, cùng góc, vẽ vùng NavMesh — chụp bằng `manage_camera screenshot`, mỗi lệnh một góc), `map_boundary.png` (góc nhìn người chơi tới một ranh giới — trông tự nhiên), `map_peake_courtyard.png` (đêm, Bà Peake đang tuần ngoài sân), `map_rl_arena.png` (arena mới có đoạn sân).
- Báo cáo có nguyên văn: `MAP AREA before=`, `after=`, `PEAKE COURTYARD OK` (bà ra sân trong ≤ 10 phút game ban đêm, không vào Nhà Hale), `PEAKE HALE BLOCKED OK` (đuổi người chơi tới cửa Nhà Hale thì quay lại), các dòng `PLAYTEST` của Ollie/Toby, `KAGGLE PACKAGE bw_rl_env.zip size=`.
- EditMode Failed = 0; Console 0 lỗi; PlayerPrefs đã khôi phục.
- Báo cáo `MAP_gemini_report.md`; cổng `orch_gate.py check MAP` PASS.
