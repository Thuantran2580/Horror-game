# Unity 6 Horror Game — 4 quy tắc bắt buộc khi làm với Unity

## 1. Play mode an toàn
- Trước khi sửa Scene/Prefab/ScriptableObject/Inspector: kiểm `EditorApplication.isPlaying`.
- Đang Play thì `manage_editor` `stop` trước khi lưu (`EditorSceneManager.SaveScene`, `AssetDatabase.SaveAssets`), nếu không sẽ mất dữ liệu.

## 2. Bẫy SerializedField
- Giá trị đã serialize trong Scene/Prefab **luôn đè** giá trị mặc định trong `.cs`.
- Đổi giá trị mặc định thì: (a) sửa `SerializedProperty` qua `execute_code` ở Edit mode + `SetDirty` + `MarkSceneDirty` + lưu, hoặc (b) ép giá trị ở runtime (`Awake`/`Start`/cuối `LateUpdate`).

## 3. Cô lập tính năng
- Sửa một Slot/tính năng thì **không** đụng logic, Transform, IK, ánh sáng, góc xoay của slot khác (nhất là Slot 1 — đèn pin).
- Tách logic theo `ItemType`/component riêng; thay đổi dùng chung phải kiểm hồi quy các slot khác.

## 4. Tự kiểm bằng mắt (UI, camera, ánh sáng, vị trí vật, cầm đồ, animation)
1. `read_console`: 0 lỗi biên dịch, 0 ngoại lệ runtime.
2. Vào Play, chọn đúng slot/góc, đợi ≥ 1 frame, chụp `MCPVisionCapture.Capture("Temp/...png")`.
3. Mở ảnh xem (Claude: tool Read; Gemini: `view_file`). Chỉ báo xong khi chính mắt đã thấy đạt (mép tay, hướng vật, tỉ lệ, không lún/xuyên).
