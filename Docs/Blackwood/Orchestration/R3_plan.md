# R3 — Kiểm kê M0 cho lộ trình B (CHỈ KIỂM, KHÔNG SỬA)

Người lập: Claude Opus 5.5 · Người làm: **Gemini 4 Neon Medium** · Ngày: 2026-12-02
Bối cảnh: `ROADMAP_B.md` (game ngắn: 2 ngày, Ollie + Toby, chỉ Bà Peake, kết Siêu Thoát / thua). Vòng này lập danh sách việc thật cho R4–R9 bằng cách chạy thử những gì đã có.

## Phạm vi
- **Không sửa** bất kỳ file nào trong `Assets/`, `Packages/`, `ProjectSettings/`. Không lưu scene. Chỉ ghi `R3_gemini_report.md` và file trong `Temp/Blackwood/r3/`.
- Đọc code: `Scripts/Story/*` (M0SliceController, M0OllieWisp, M0SleepBedInteractable, M0CalendarInteractable, M0ClueInteractable, M0WaterTankInteractable, StoryLoopModel, StorySpecAsset/Types/Validator, StoryChildAsset), `Editor/BlackwoodM0Builder.cs`, `Data/Story/*`, và các hệ thống cũ liên quan (GameFlow, lưu game `SaveData`, AI Bà Peake `HousekeeperAI`, `HidingSpot`, đèn pin, `BlackwoodPlaytest`, menu chính, màn chết/kết thúc hiện có).
- Chạy thử trong Play (vào game bằng **nút Start / `BlackwoodPlaytest` trên slot 2** — KHÔNG dùng `GameFlow.Set`, KHÔNG dùng Continue trên slot người dùng). Dùng `BlackwoodAutoWalker`/execute_code để đi tới từng điểm và kích hoạt tương tác khi cần.

## Bảng phải lập (mỗi dòng: Trạng thái = CHẠY / HỎNG / THIẾU / MỘT PHẦN, bằng chứng: file:dòng, log, ảnh)
**A. Vòng chơi chung**
1. Menu → bắt đầu ván mới → mở đầu (intro) → vào Nhà Hale/dinh thự.
2. Đồng hồ trong game và 5 khung giờ (Sáng, Hoàng hôn, Chập tối, Nửa đêm, Gần sáng) — có chạy không, nhanh bao nhiêu (1 đêm mất bao nhiêu phút thật).
3. Ban ngày: quái nghỉ, giới hạn 2 khu/ngày (có hay chưa).
4. Giường Nhà Hale: ngủ → lưu → tỉnh dậy sáng hôm sau.
5. Cuốn lịch (ô ngày, xuất hiện sáng Ngày 2).
6. Chết: mất 2 giờ trong game, không bỏ đêm; hồi ở đâu.
7. Điều kiện thua theo ngày (hiện là đêm 5) — có cấu hình được số ngày không.
8. Màn kết thúc thắng/thua, danh sách người làm — có sẵn gì tái dùng được.
9. Lưu/nạp giữa các ngày (`khoahon_save_*.json`).
**B. Bà Peake (chỉ trong nhà + hầm)**
10. Đi tuần ban đêm tầng trệt; săn bằng tai; đèn pin làm khựng; không vào Nhà Hale.
11. Có NavMesh/đường đi xuống tầng hầm (`MapDuoiLongDat`) chưa — cần cho Toby.
**C. Ollie (đủ mạch giải thoát)**
12. Đốm sáng hiện ban đêm ở Bếp/Phòng Ăn/mép bể; tắt khi nghe chìa khóa Bà Peake.
13. 4 manh mối (nhật ký 18/12, vết cào nắp bể – chỉ đêm, va li, sổ nhận nuôi két 1924).
14. Vật gọi hồn: túi đất mộ mẹ → rắc đất → em hiện rõ, đứng yên 30 giây.
15. Di vật: **con thuyền gỗ** ở đáy bể (ban ngày nước rút). Ghi rõ model có hay chưa (theo checklist v11, thuyền chưa nhập) và đề xuất model tạm có sẵn trong project.
16. Hành động giải thoát: đặt thuyền vào đốm sáng → 4 giai đoạn → giải thoát.
17. Nguyện vọng: bức vẽ (gầm bàn Phòng Ăn) → hốc cây sồi mép sương.
**D. Toby (chưa có — liệt kê cần gì)**
18. Đốm sáng Toby ở đoạn hầm sập (đã có đạo cụ R2); di vật viên bi đất nung (lấy ở bàn tay xương); vật gọi hồn hộp nhạc (Phòng Trẻ Em, có prefab R1 #4); manh mối (nhật ký 21/12 hầm Nhà Hale, xẻng R2, bản nhạc ru, hình phấn); nguyện vọng bản đồ phấn → đồng hồ lớn tầng 2 (R1 #1). Ghi rõ: cái gì tái dùng được từ code Ollie (có tổng quát hóa được không), cái gì phải viết mới.
**E. Dữ liệu (M0b)**
19. `StorySpecAsset` có nạp từ `story_data_v11.json` chưa, bằng công cụ nào; `StorySpecValidator` đã thành EditMode test chưa; số test hiện có.
20. Có chỗ nào để cấu hình "số ngày = 2" và "em đang bật = ollie, toby" không.

## Cuối báo cáo
- **Danh sách việc cho R4–R9**, mỗi việc ước lượng nhỏ/vừa/lớn và vòng nên làm (theo ROADMAP_B).
- **Rủi ro lớn nhất** (tối đa 5) có thể làm trễ lộ trình B.
- Ảnh: ≥ 3 ảnh Play làm bằng chứng (`Temp/Blackwood/r3/*.png`), tự mở soi.
- Console sau khi dừng Play: xóa rồi đọc lại; ghi mọi lỗi (kể cả lỗi có sẵn — đó là thông tin kiểm kê).

## Tiêu chí (cổng tự động + Opus đọc)
- Không file nào ngoài `R3_gemini_report.md` thay đổi (cổng).
- Đủ 20 dòng bảng, mỗi dòng có trạng thái + bằng chứng cụ thể.
- Có danh sách việc R4–R9 và rủi ro.
