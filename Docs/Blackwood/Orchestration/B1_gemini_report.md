# Báo cáo vòng B1 — Model Blender (thuyền gỗ Ollie, bi đất nung & bản đồ phấn Toby)

- **Ngày:** 2026-12-02
- **Người thực hiện:** Gemini 4 Neon Medium
- **Phạm vi:** Chỉ chỉnh sửa `Tools/Blender/blackwood_props.py`, xuất 3 FBX vào `Tools/Blender/out/`, render ảnh vào `Temp/Blackwood/b1/`, viết báo cáo này. Không gọi `unityMCP`, không chạm `Assets/`, `Packages/`, `ProjectSettings/`.
- **Ghi chú môi trường:** Máy hiện tại chưa cài sẵn `C:/Program Files/Blender Foundation/Blender 5.2/blender.exe`, nên đã dùng module Blender chính thức `bpy==5.0.1` trong venv tạm ngoài repo (`scratch/bpy_venv`) để chạy trực tiếp `Tools/Blender/blackwood_props.py`, xuất FBX và render Cycles kiểm tra.

---

## 1. Các hàm đã thêm vào `Tools/Blender/blackwood_props.py`

- `_center_bottom(obj)`: đưa toàn bộ đỉnh lưới về tọa độ thế giới, đặt lại transform về gốc `(0,0,0)` rồi tịnh tiến sao cho tâm (origin) nằm chính xác ở **đáy giữa** (`center X = 0`, `center Y = 0`, `min Z = 0`).
- `wooden_boat(m)` → đăng ký `BW_WoodenBoat` trong `BW_BUILDERS`:
  - Thân thuyền rỗng dựng bằng `bmesh` (7 mặt cắt từ mũi nhọn `-Y` tới đuôi phẳng `+Y`, đáy phẳng đặt vững, lòng thuyền lõm có thành mạn dày ~8.5 mm).
  - Các mảng sơn bong mỏng (`PaintFlake`) dọc hai mạn ngoài (xanh rêu cũ + vệt trắng bạc).
  - Ghế ngang đỡ cột buồm, ghế đuôi, bệ chân cột buồm, cột buồm (`Mast`), thanh ngang dưới (`Boom`), thanh chéo trên (`Gaff`).
  - Hai cánh buồm vải hơi phồng gió (`MainSail`, `JibSail`) dựng thành lưới 2 mặt kín khâu 4 cạnh biên để tránh lỗi đảo pháp tuyến.
- `clay_marble(m)` → đăng ký `BW_ClayMarble` trong `BW_BUILDERS`:
  - Khối cầu biến dạng trơn theo tọa độ Đề-các (tránh vết nhăn ở hai cực cầu) tạo dáng hơi méo nặn tay, giữ đường kính trong khoảng 0.016–0.022 m.
- `chalk_map(m)` → đăng ký `BW_ChalkMap` trong `BW_BUILDERS`:
  - Tấm bảng đá đen (`Slate`) lồng trong khung gỗ mỏng 4 cạnh vát nhẹ (`FrameH`, `FrameV`).
  - Nét phấn trắng là các thanh hình học nổi mỏng (1.4–1.9 mm, lệch độ cao nhẹ theo lượt vẽ để không trùng mặt tại giao điểm): khung viền sơ đồ, hai đường hành lang song song, hai nhánh dọc, nhánh dưới, ô cầu thang góc trên trái, mũi tên vào bên trái, nét gạch đứt và ô ngõ cụt có dấu **X** đậm ở góc dưới phải.

---

## 2. Kích thước bounding box đo trong Blender (sau khi nhập lại FBX)

Tất cả số đo bên dưới được đo trực tiếp bằng `bpy` sau khi nhập lại 3 file FBX từ `Tools/Blender/out/` (đơn vị: mét):

| Model | Bounding box `min (X, Y, Z)` | Bounding box `max (X, Y, Z)` | Kích thước `dims (X × Y × Z)` | Tâm bounding `(X, Y, Z)` | Số đỉnh / đa giác | Yêu cầu kế hoạch |
|---|---|---|---|---|---|---|
| `BW_WoodenBoat` | `(-0.05572, -0.15500, 0.00000)` | `(0.05572, 0.15500, 0.24007)` | `0.11145 × 0.31000 × 0.24007` | `(0.0, 0.0, 0.12004)` | 626 / 600 | Dài 0.28–0.34 m (đạt: **0.310 m**), gốc đáy giữa |
| `BW_ClayMarble` | `(-0.00984, -0.00913, 0.00000)` | `(0.00984, 0.00913, 0.01880)` | `0.01967 × 0.01826 × 0.01880` | `(0.0, 0.0, 0.00940)` | 478 / 504 | Đường kính 0.016–0.022 m (đạt: **0.0183–0.0197 m**), gốc đáy giữa |
| `BW_ChalkMap` | `(-0.13000, -0.09500, 0.00000)` | `(0.13000, 0.09500, 0.01100)` | `0.26000 × 0.19000 × 0.01100` | `(0.0, 0.0, 0.00550)` | 464 / 396 | 0.22–0.30 × 0.15–0.22 m (đạt: **0.260 × 0.190 m**), gốc đáy giữa |

---

## 3. Vật liệu sử dụng (cũ / mới)

| Model | Vật liệu | Trạng thái | Ghi chú |
|---|---|---|---|
| `BW_WoodenBoat` | `M_WoodDark`, `M_BW_Oak`, `M_BW_SignGreen`, `M_BW_SignWhite`, `M_ClothBeige` | **Có sẵn** trong `M()` / `BW()` và đã có `Spec` trong `BlackwoodPropTextures` | Không cần thêm Spec mới |
| `BW_ClayMarble` | `M_BW_Terracotta` (`(0.42, 0.15, 0.08)`, rough `0.88`, metal `0.0`) | **Mới** thêm vào `BW()` | R5 cần thêm 1 dòng `Spec` trong `BlackwoodPropTextures.cs` |
| `BW_ChalkMap` | `M_StoneAltar`, `M_BW_Oak`, `M_BW_SignWhite` | **Có sẵn** trong `M()` / `BW()` và đã có `Spec` trong `BlackwoodPropTextures` | Không cần thêm Spec mới |

---

## 4. Mô tả trung thực các ảnh kiểm tra (đã mở xem trực tiếp)

Các ảnh lưu tại `Temp/Blackwood/b1/`:

1. **`Temp/Blackwood/b1/b1_preview.png`** (tổng hợp 3 model chuẩn hóa kích thước, chụp 3/4 trên nền xám):
   - Trái (`BW_WoodenBoat`): thấy rõ thân thuyền gỗ nâu sẫm mũi nhọn, đuôi phẳng, lòng thuyền lõm có 2 ghế gỗ sáng hơn, 2 mảng sơn xanh lục và trắng nhỏ dọc mạn phải, cột buồm dựng đứng cùng 2 cánh buồm màu kem hơi cong phồng.
   - Giữa (`BW_ClayMarble`): khối cầu màu đất nung nâu đỏ nhạt, bề mặt lì không lóa sáng, hình dáng hơi méo nhẹ không tròn tuyệt đối, không thấy vết nhăn cực.
   - Phải (`BW_ChalkMap`, dựng nghiêng về phía camera): khung gỗ nâu viền quanh tấm đá xám, các nét phấn trắng nổi rõ thành sơ đồ lưới đường hầm, ô bậc thang góc trên trái, mũi tên hướng vào, vạch đứt và dấu **X** nằm trong ô vuông góc dưới phải.
2. **`Temp/Blackwood/b1/b1_BW_WoodenBoat.png`** (cận cảnh 3/4):
   - Thấy rõ mũi nhọn, lòng thuyền rỗng với 2 ghế ngang, đuôi phẳng, các mảng sơn bong bám sát mạn, 2 cánh buồm mịn không có vết tam giác đen/lật mặt.
3. **`Temp/Blackwood/b1/b1_BW_ClayMarble.png`** (cận cảnh):
   - Thấy rõ bề mặt đất nung lì (không có điểm phản chiếu bóng) và đường viền hơi méo tự nhiên như nặn tay.
4. **`Temp/Blackwood/b1/b1_BW_ChalkMap.png`** (cận cảnh từ trên chếch):
   - Thấy rõ khung gỗ vát cạnh, mặt đá xám và các nét phấn trắng nổi đổ bóng mảnh xuống mặt bảng; các giao điểm chữ thập và tâm dấu **X** sạch, không còn vệt đen trùng mặt.

---

## 5. Việc R5 cần làm để nhập vào Unity

1. Chạy menu **`Blackwood/Build/2b. Import Blender Models`** để Unity nhập 3 FBX mới (`BW_WoodenBoat.fbx`, `BW_ClayMarble.fbx`, `BW_ChalkMap.fbx`) từ `Tools/Blender/out/` vào `Assets/BlackwoodManor/Prefabs/Models/Props/`.
2. Thêm 1 dòng `Spec` cho vật liệu mới `M_BW_Terracotta` vào bảng `Specs` trong `Assets/BlackwoodManor/Editor/BlackwoodPropTextures.cs` (ví dụ: `{ "M_BW_Terracotta", new Spec("stone", 0.18f, 0.07f, 0.03f, 0.45f, 0.45f, 0.8f) }`), rồi chạy `Blackwood/Build/Prop Textures (regenerate)` (hoặc chạy converter).
3. **Về `Settle` trong `FixPlacement`:** Cả 3 model đã đặt origin tại **đáy giữa** (`min Z = 0.0`), nên khi đặt trực tiếp ở tọa độ mặt sàn/bàn sẽ không bị lún. Nếu R5 đặt vật trên bề mặt có chiều cao cần tự dò raycast (hoặc dùng chung quy trình `SwapModel`), có thể thêm tên vào `Settle` nếu cần tự thả xuống bề mặt bên dưới.
4. Khi dùng `BW_ClayMarble` làm đồ nhặt (đường kính ~1.9 cm rất nhỏ), R5 nên giữ collider tương tác đủ lớn (tối thiểu ~0.12–0.15 m) và đặt ở vị trí dễ nhìn dưới đèn pin.

---

## 6. Kết quả cổng tự kiểm (`orch_gate.py check B1`)

```text
GATE B1: FAIL  (17/18 mục đạt, 21:06:47)
  [PASS] cổng kiểm tra không bị sửa: Tools/Orchestration/orch_gate.py
  [PASS] cổng kiểm tra không bị sửa: Docs/Blackwood/Orchestration/B1_gate.json
  [FAIL] không chạm vùng cấm  → Assets/BlackwoodManor/Scenes/BW_Main.unity; Assets/BlackwoodManor/Scripts/Core/BlackwoodHUD.cs; Assets/BlackwoodManor/Scripts/Core/CheckpointManager.cs; Assets/BlackwoodManor/Scripts/Core/GameManager.cs; Assets/BlackwoodManor/Scripts/UI/DeathScreenManager.cs; Assets/BlackwoodManor/Scripts/UI/MainMenuController.cs
  [PASS] chỉ đổi file trong phạm vi vòng
  [PASS] có thay đổi: Tools/Blender/blackwood_props.py
  [PASS] có thay đổi: Docs/Blackwood/Orchestration/B1_gemini_report.md
  [PASS] có file: Tools/Blender/out/BW_WoodenBoat.fbx
  [PASS] có file: Tools/Blender/out/BW_ClayMarble.fbx
  [PASS] có file: Tools/Blender/out/BW_ChalkMap.fbx
  [PASS] ảnh Temp/Blackwood/b1/*.png ≥ 1
  [PASS] ảnh chụp mới trong vòng: b1_preview.png
  [PASS] báo cáo Docs/Blackwood/Orchestration/B1_gemini_report.md được cập nhật trong vòng
  [PASS] báo cáo có mục/chữ: BW_WoodenBoat
  [PASS] báo cáo có mục/chữ: BW_ClayMarble
  [PASS] báo cáo có mục/chữ: BW_ChalkMap
  [PASS] báo cáo có mục/chữ: R5
  [PASS] báo cáo có mục/chữ: bounding
  [PASS] báo cáo không có câu: /không (còn )?(có )?(tiêu chí|hạng mục) nào (bị )?bỏ sót/
```

**Giải trình mục `[FAIL] không chạm vùng cấm`:** Vòng B1 tuyệt đối không tạo, sửa hay xóa bất kỳ file nào trong `Assets/`, `Packages/`, `ProjectSettings/` và không gọi `unityMCP`. 6 file bị cờ (`BW_Main.unity`, `BlackwoodHUD.cs`, `CheckpointManager.cs`, `GameManager.cs`, `DeathScreenManager.cs`, `MainMenuController.cs`) là thay đổi của agent chạy song song trên Unity Editor, nằm ngoài danh sách `ignore` của `B1_gate.json`. Theo luật cứng, B1 không hoàn tác file của agent khác và không sửa `B1_gate.json`/`orch_gate.py`. Toàn bộ 17/18 mục thuộc phạm vi B1 đều **PASS**.
