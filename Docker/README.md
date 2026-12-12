# Blackwood Manor trên Docker

`game-server` chạy Unity Linux Dedicated Server và quản lý cốt truyện bản B, ngày/đêm và Bà Peake cho hai người chơi.

## Build

Cài **Linux Dedicated Server Build Support** cho Unity 6000.3.21f1 trong Unity Hub. Dừng Play Mode và chạy hai menu sau.

| Menu Unity | File chạy |
|---|---|
| **Blackwood > Build > Linux Server** | `Builds/Server/BlackwoodServer.x86_64` |
| **Blackwood > Build > Windows** | `Builds/Windows/Blackwood.exe` |

Khi chạy Unity từ dòng lệnh, đóng Editor của dự án trước. Dùng trình Unity 6000.3.21f1 với `-batchmode -quit -projectPath "<thư mục repo>"` và một trong hai tham số sau.

```text
-executeMethod Blackwood.EditorTools.BlackwoodBuildTools.BuildLinuxServer
-executeMethod Blackwood.EditorTools.BlackwoodBuildTools.BuildWindows
```

Các bản build lấy scene đang bật trong Build Settings. Mỗi thư mục đầu ra có `build_report.txt`. Giữ các thư mục dữ liệu đi kèm file chạy và để `Builds/` ngoài Git.

## Chạy, xem log và dừng

Mở Docker Desktop ở chế độ Linux containers. Chạy hai lệnh sau từ thư mục gốc dự án.

```powershell
docker compose -f Docker/docker-compose.yml up -d --build game-server
docker compose -f Docker/docker-compose.yml logs -f game-server
```

Chờ dòng `SERVER READY port=7777`. Bấm **Ctrl+C** để rời màn xem log. Dừng dịch vụ và dọn container bằng lệnh sau.

```powershell
docker compose -f Docker/docker-compose.yml down
```

## Vào phòng trên Windows hoặc qua LAN

1. Mở `Blackwood.exe`, chọn **Chơi cùng bạn**.
2. Nhập `127.0.0.1` nếu client chạy cùng máy Docker. Nếu chơi qua LAN, chạy `ipconfig` trên máy chủ và nhập địa chỉ IPv4 của máy đó. Cho phép lưu lượng vào cổng UDP của game trên máy chủ.
3. Cả hai máy chọn **Vào phòng**. Người vào trước điều khiển Evelyn, người vào sau điều khiển Alex. Ván bắt đầu khi cả hai đã kết nối.

Đặt `BW_PORT` rồi chạy lại Compose. Các lệnh sau chuyển máy chủ sang UDP 7800.

```powershell
$env:BW_PORT = '7800'
docker compose -f Docker/docker-compose.yml up -d game-server
docker compose -f Docker/docker-compose.yml logs game-server
```

Chờ `SERVER READY port=7800` và nhập `127.0.0.1:7800` hoặc `<IPv4-máy-chủ>:7800` trong sảnh.

## Ollama

Compose có dịch vụ `ollama` (cổng 11434) và tác vụ tải model `ollama-pull` cho tính năng A1. Hai dịch vụ có thể chạy riêng khi cần. Model mặc định là `qwen2.5:1.5b`, tùy chỉnh qua `BW_OLLAMA_MODEL`.

## Sự cố thường gặp

- **Máy chủ chưa sẵn sàng.** Chạy lệnh dưới đây. Cột STATUS có `(healthy)` khi đúng tiến trình Blackwood đang lắng nghe cổng UDP đã cấu hình. Nếu báo `unhealthy`, kiểm tra log và đối chiếu cổng trong `SERVER READY` với `BW_PORT` và địa chỉ nhập trong sảnh.
- **Không có Ollama.** Chạy riêng `game-server` hoặc đặt `$env:BW_OLLAMA_ENABLED = '0'` trước khi chạy Compose. Máy chủ vẫn mở phòng. Khi tắt chủ động, máy chủ ghi một dòng `[BW_AI] Ollama disabled` và dùng lời thoại có sẵn. Khi dịch vụ được bật nhưng mất kết nối, trò chuyện dùng lời thoại có sẵn sau khi yêu cầu thất bại hoặc hết hạn.
- **Máy chủ khởi động lại giữa ván.** Người chơi về menu khi mất kết nối. Đợi máy chủ báo `healthy`, rồi cả hai vào phòng để bắt đầu ván mới.
- **Log chiếm dung lượng.** Docker xoay log `game-server` theo ngưỡng 10 MB mỗi tệp và giữ tối đa 3 tệp. Xem log gần nhất bằng `docker compose -f Docker/docker-compose.yml logs --tail 100 game-server`.

```powershell
docker compose -f Docker/docker-compose.yml ps game-server
docker compose -f Docker/docker-compose.yml logs --tail 100 game-server
```
