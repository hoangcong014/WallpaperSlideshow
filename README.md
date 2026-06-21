# Wallpaper Slideshow (per-monitor)

App tray icon cho Windows 10/11, cho phép đặt slideshow hình nền **riêng biệt cho từng màn
hình** — mỗi màn có folder ảnh riêng và tốc độ chuyển ảnh riêng, điều mà Windows Settings
mặc định không hỗ trợ. Xem chi tiết cách hoạt động ở [`ARCHITECTURE.md`](./ARCHITECTURE.md).

## Yêu cầu

- Windows 10 hoặc 11 (64-bit khuyến nghị).
- [Visual Studio 2022](https://visualstudio.microsoft.com/) trở lên, có cài workload
  **".NET desktop development"**.
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) — Visual Studio 2022 bản
  mới thường tự kèm sẵn; nếu chưa có, VS sẽ tự nhắc cài qua Visual Studio Installer khi mở
  project.

> Không có máy Windows cũng được nếu bạn dùng `dotnet` CLI trên Windows VM/khác — project
> không phụ thuộc gì đặc thù của Visual Studio, chỉ cần .NET SDK + WinForms.

## 1. Clone project

```bash
git clone https://github.com/<ten-ban>/WallpaperSlideshow.git
cd WallpaperSlideshow
```

## 2. Mở và build trong Visual Studio (cách nhanh nhất)

1. Mở Visual Studio → **File → Open → Folder...** → chọn thư mục `WallpaperSlideshow`
   (hoặc double-click `WallpaperSlideshow.csproj`).
2. Đợi Visual Studio restore NuGet/SDK xong (thanh trạng thái dưới cùng).
3. Chọn cấu hình build ở toolbar: **Debug** (để test) hoặc **Release** (để phát hành).
4. Nhấn **F5** (chạy kèm debugger) hoặc **Ctrl+F5** (chạy không debug).
5. App sẽ **không hiện cửa sổ nào** — chỉ xuất hiện icon ở system tray (khu vực gần đồng
   hồ; bấm mũi tên "^" nếu icon bị ẩn).

## 3. Hoặc build bằng dòng lệnh (`dotnet` CLI)

```bash
# Build Debug — file ra ở bin\Debug\net8.0-windows\
dotnet build

# Build Release — file ra ở bin\Release\net8.0-windows\
dotnet build -c Release

# Chạy trực tiếp không cần build riêng
dotnet run
```

Lưu ý: chạy theo cách build thường (Debug/Release) là kiểu **framework-dependent** — máy
chạy file `.exe` đó phải đã cài **.NET 8 Desktop Runtime**, và bạn phải copy **cả thư mục**
output (có rất nhiều `.dll` kèm theo), không chỉ riêng file `.exe`.

## 4. Đóng gói thành 1 file `.exe` duy nhất, chạy máy nào cũng được

Nếu muốn phát hành cho người khác dùng mà không cần họ cài .NET runtime, dùng
`dotnet publish` ở chế độ self-contained + single-file:

```bash
dotnet publish -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true
```

Kết quả nằm ở:

```
bin\Release\net8.0-windows\win-x64\publish\WallpaperSlideshow.exe
```

File này:
- Chạy được trên **bất kỳ máy Windows 10/11 64-bit** nào, không cần cài .NET runtime.
- Chỉ cần đúng 1 file `.exe`, copy đi đâu cũng chạy được (icon vẫn hiện đúng vì đã được
  nhúng làm embedded resource).
- Nặng hơn bản thường (~60–80MB vì gói cả runtime) và khởi động lần đầu chậm hơn một chút.

> Muốn build cho máy 32-bit (hiếm gặp) thì đổi `win-x64` thành `win-x86`.

## 5. Cách dùng

1. Click phải vào icon tray → **"Cài đặt..."** (hoặc double-click vào icon).
2. Mỗi màn hình hiện 1 khung riêng: chọn **folder chứa ảnh** (`.jpg/.jpeg/.png/.bmp`),
   chọn **thời gian đổi ảnh** (giây), tick **"Xáo trộn ảnh"** nếu muốn random thứ tự.
3. Bấm **Lưu** → slideshow áp dụng ngay lập tức, mỗi màn hình chạy độc lập theo cấu hình
   riêng — không cần restart app.
4. Config được lưu tại `%AppData%\WallpaperSlideshow\config.json`. Xoá file này nếu muốn
   reset toàn bộ cấu hình về mặc định.

## 6. Cho app tự khởi động cùng Windows (tuỳ chọn)

Sau khi có file `.exe` (từ bước build hoặc publish), chọn 1 trong 2 cách:

**Cách A — Startup folder (đơn giản nhất):**
1. Nhấn `Win + R`, gõ `shell:startup`, Enter.
2. Tạo shortcut tới `WallpaperSlideshow.exe`, thả vào folder vừa mở.

**Cách B — Registry Run key:**
```
HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run
```
Thêm String Value mới, tên tuỳ ý, value là đường dẫn đầy đủ tới `WallpaperSlideshow.exe`.

## Cấu trúc code

| File | Vai trò |
|---|---|
| `DesktopWallpaperInterop.cs` | COM interface `IDesktopWallpaper` (interop thủ công) |
| `MonitorSlideshow.cs` | 1 instance = 1 màn hình, timer + danh sách ảnh riêng |
| `AppConfig.cs` | Đọc/ghi config JSON |
| `SettingsForm.cs` | Form cấu hình khi click tray icon |
| `TrayContext.cs` | Vòng đời app, tray icon, theo dõi cắm/rút màn hình |
| `Program.cs` | Entry point |

Giải thích chi tiết luồng hoạt động và lý do thiết kế: xem [`ARCHITECTURE.md`](./ARCHITECTURE.md).

## Troubleshooting

| Vấn đề | Cách xử lý |
|---|---|
| VS báo thiếu .NET 8 SDK | Mở Visual Studio Installer → Modify → tick ".NET desktop development", hoặc cài SDK riêng từ trang dotnet.microsoft.com |
| Icon tray không hiện | Bấm mũi tên "^" cạnh đồng hồ để xem icon ẩn, hoặc kéo icon ra ngoài trong phần cài đặt taskbar |
| Đổi ảnh nhưng màn hình không cập nhật | Kiểm tra folder ảnh có đúng định dạng `.jpg/.jpeg/.png/.bmp`, và đường dẫn còn tồn tại |
| Build Release nhưng máy khác không chạy được | Đó là bản framework-dependent — dùng `dotnet publish` self-contained ở mục 4, hoặc cài .NET 8 Desktop Runtime trên máy đích |

## Giới hạn

- API `IDesktopWallpaper` là COM interface không có tài liệu chính thức từ Microsoft
  (undocumented), tuy đã ổn định từ Windows 8 đến Windows 11.
- Chưa test trên cấu hình nhiều DPI khác nhau giữa các màn hình, hoặc màn hình ảo (RDP).

## License

MIT — xem [`LICENSE`](./LICENSE).
