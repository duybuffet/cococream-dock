# Cococream Dock 🥥

Dock có phong cảnh, tiện ích và thú nuôi cho Windows 10/11. Thay taskbar bằng một thanh dock xinh xắn: đồng quê, phố lồng đèn, biển, thảo nguyên, khủng long, không gian, Tết.

## Có gì

- **7 bộ phong cảnh** có chuyển động: diều bay, thuyền nhấp nhô, xe máy chạy ngang, sao lấp lánh, hoa đào rơi.
- **Dock**: ghim app, chấm báo app đang chạy, bấm để mở / chuyển / thu nhỏ, chuột phải để ghim, dời chỗ, đóng. Kéo thả tệp `.exe` hoặc shortcut vào dock để ghim.
- **Tiện ích**: nhạc đang phát (Spotify, trình duyệt, Media Player… kèm nút phát/dừng, bài tiếp), đồng hồ kèm **âm lịch Việt Nam**, thời tiết, CPU/RAM.
- **Thú nuôi**: tối đa 3 bạn (mèo, cún, thỏ, cánh cụt, nhím, gà con…) đi lại trên dock. Bấm vào để cho ăn, chơi, vuốt ve, cho ngủ.
- Ẩn taskbar Windows và chừa chỗ để cửa sổ phóng to không đè lên dock. Tự nhường chỗ khi xem phim hoặc chơi game toàn màn hình.

## Cài từ mã nguồn

Cần [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (`winget install Microsoft.DotNet.SDK.10`) và Git.

```powershell
git clone https://github.com/duybuffet/cococream-dock
cd cococream-dock
powershell -ExecutionPolicy Bypass -File install.ps1
```

App được cài vào `%LOCALAPPDATA%\Programs\CococreamDock` và thêm vào Start menu. Chạy lại lệnh trên để cập nhật, thêm `-Uninstall` để gỡ.

Không muốn cài .NET: tải `CococreamDock-win-x64.zip` ở mục **Actions** (bản dựng mới nhất) hoặc **Releases**, giải nén rồi chạy `CococreamDock.exe`.

## Dùng

- **Chuột phải vào thân dock**: Cài đặt, ẩn/hiện thú, thoát.
- **Khi taskbar đang ẩn**: khay hệ thống cũng ẩn theo. Dùng `Win + A` (Wi-Fi, âm lượng), `Win + N` (thông báo, lịch), hoặc tắt mục *Ẩn taskbar* trong Cài đặt.
- **Taskbar không hiện lại** (hiếm, khi app văng): mở lại app rồi thoát, hoặc chạy
  ```powershell
  & "$env:LOCALAPPDATA\Programs\CococreamDock\CococreamDock.exe" --restore-taskbar
  ```

## Dữ liệu và mạng

Không tài khoản, không quảng cáo, không thu thập dữ liệu. App chỉ gọi mạng tới [Open-Meteo](https://open-meteo.com) để lấy thời tiết (gửi toạ độ thành phố bạn chọn). Cấu hình nằm ở `%APPDATA%\CococreamDock\config.json`, nhật ký lỗi ở `%LOCALAPPDATA%\CococreamDock\log.txt`.

## Phát triển

```
src/CococreamDock.Core   logic thuần, chạy mọi nền tảng: âm lịch, thú nuôi, phong cảnh, thời tiết, cấu hình
src/CococreamDock        app WPF: cửa sổ dock, vẽ phong cảnh, Win32 interop, cài đặt
tests/                   test cho Core (dotnet test)
assets/fluent            hình Fluent Emoji (128 px)
```

Dựng được cả trên macOS/Linux để kiểm tra biên dịch (`dotnet build`), nhưng chạy thì cần Windows. CI dựng và test trên `windows-latest`, xuất bản x64 và ARM64. Đẩy tag `v*` để tạo Release.

## Bản quyền

Mã nguồn: MIT. Hình: [Fluent Emoji](https://github.com/microsoft/fluentui-emoji) của Microsoft, giấy phép MIT. Âm lịch tính theo thuật toán công bố của Hồ Ngọc Đức.

Ý tưởng lấy cảm hứng từ [Dock Studio](https://github.com/kiichingo/dock-studio) cho macOS; mã nguồn và hình ảnh của Cococream Dock được làm mới hoàn toàn.
