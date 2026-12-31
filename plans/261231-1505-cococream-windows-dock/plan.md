# Cococream Dock — dock phong cảnh cho Windows

Viết mới hoàn toàn (không dịch mã Dock Studio). Hình: Fluent Emoji (MIT).

## Quyết định
- C# .NET 10 (LTS), WPF. Dựng được trên macOS nhờ `EnableWindowsTargeting`, CI dựng thật trên `windows-latest`.
- `CococreamDock.Core` (net10.0, không phụ thuộc Windows): âm lịch, thú nuôi, theme, thời tiết, cấu hình → test chạy được trên mọi máy.
- `CococreamDock` (WPF): cửa sổ dock, ẩn taskbar, AppBar chừa chỗ, widget, thú.
- Cài từ mã nguồn: `install.ps1` (publish + shortcut Start menu). CI xuất `.exe` tự chứa.

## Phase
| # | Việc | Trạng thái |
|---|------|-----------|
| 1 | Khung solution, Core (âm lịch Hồ Ngọc Đức UTC+7, thú, theme, thời tiết, config) + test | Xong |
| 2 | Interop: liệt kê cửa sổ, icon shell, mở/chuyển/thu nhỏ, ẩn taskbar, AppBar | Xong (chưa chạy thử trên Windows) |
| 3 | Dock UI: phong cảnh vẽ bằng OnRender + chuyển động, icon app, menu chuột phải, kéo thả ghim | Xong (chưa chạy thử trên Windows) |
| 4 | Widget: đồng hồ + âm lịch, thời tiết (Open-Meteo), nhạc (GSMTC), CPU/RAM | Xong (chưa chạy thử trên Windows) |
| 5 | Thú nuôi: đi lại, cho ăn/chơi/vuốt ve/ngủ, lưu trạng thái | Xong (chưa chạy thử trên Windows) |
| 6 | Cài đặt, khay hệ thống, chạy cùng Windows, CI, README, review | Xong (chưa chạy thử trên Windows) |

## Rủi ro
- Không chạy thử được trên Windows từ máy dựng → chủ repo thử trên máy Windows thật.
- Ẩn taskbar: luôn khôi phục khi thoát, khi văng, và qua `--restore-taskbar`.
- Cửa sổ trong suốt (layered) tốn CPU nếu vẽ lại liên tục → giới hạn 30 fps, tắt được chuyển động.

## Review
- `reports/code-review-initial.md`: đã sửa 4 lỗi High, 9 Medium, phần lớn Low. Còn chờ thử trên Windows: menu chuột phải tự đóng, Start/phím Win khi ẩn taskbar.
