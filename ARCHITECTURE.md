# Architecture

## Vấn đề

Windows chỉ hỗ trợ 1 slideshow hình nền chung cho mọi màn hình qua Settings UI. Không có
tuỳ chọn chính thức nào để mỗi màn hình chạy slideshow độc lập (folder ảnh khác nhau,
tốc độ chuyển ảnh khác nhau).

## Giải pháp: COM interface `IDesktopWallpaper`

Windows Shell có một COM interface nội bộ — `IDesktopWallpaper` (có từ Windows 8) — với
method `SetWallpaper(monitorID, imagePath)` cho phép set ảnh nền theo **đúng từng monitor**.
Đây chính là API mà Control Panel → Personalization dùng phía dưới; app này gọi trực tiếp
interface đó thay vì đi qua UI, nên có thể điều khiển từng màn hình tách biệt hoàn toàn.

> ⚠️ **Lưu ý:** `IDesktopWallpaper` là COM interface **không có tài liệu chính thức** từ
> Microsoft (undocumented nhưng đã ổn định từ Windows 8 đến Windows 11). Về lý thuyết
> Microsoft có thể thay đổi nó ở phiên bản Windows tương lai.

Vì .NET không có wrapper sẵn cho interface này, project tự khai báo qua `[ComImport]` với
đúng GUID (`CLSID_DesktopWallpaper`, `IID_IDesktopWallpaper`) và đúng **thứ tự method khớp
vtable COM gốc** (theo `ShObjIdl_core.h`). Sai thứ tự một method sẽ khiến runtime gọi nhầm
hàm trong vtable — dễ crash hoặc gây hành vi sai mà không có lỗi compile nào báo trước.

## Các lớp (layers)

```
TrayContext (UI/điều phối)
   │
   ├─ AppConfig (persistence: JSON ở %AppData%)
   │
   ├─ MonitorSlideshow #1  ─┐
   ├─ MonitorSlideshow #2  ─┤  (domain — mỗi instance = 1 màn hình)
   │                        │
   └────────────────────────┴──> IDesktopWallpaper (COM interop)
```

| Layer | File | Trách nhiệm | Phụ thuộc |
|---|---|---|---|
| Interop | `DesktopWallpaperInterop.cs` | Khai báo COM interface đúng vtable | Không phụ thuộc layer khác |
| Domain | `MonitorSlideshow.cs` | 1 instance/màn hình: giữ Timer + list ảnh riêng | Interop |
| Persistence | `AppConfig.cs` | Đọc/ghi `config.json` | Không phụ thuộc layer khác |
| UI + điều phối | `TrayContext.cs`, `SettingsForm.cs` | Gắn kết 3 layer trên, lắng nghe event hệ thống | Tất cả layer trên |

**Quyết định kiến trúc quan trọng nhất:** mỗi `MonitorSlideshow` sở hữu `System.Timers.Timer`
riêng của nó, không dùng 1 timer trung tâm chia sẻ giữa các màn hình. Nếu dùng timer chung,
đổi interval ở màn hình A sẽ vô tình ảnh hưởng tới màn hình B. Tách instance theo monitor
đảm bảo 2 slideshow hoàn toàn độc lập về cả dữ liệu (list ảnh) và thời gian (interval).

## Luồng chạy (runtime flow)

1. `Program.cs` khởi tạo `TrayContext` — không có `Form` chính nào hiện, chỉ `NotifyIcon`.
2. `TrayContext` gọi `GetMonitorDevicePathCount/At` qua COM để lấy ID thật của từng màn hình
   từ Windows (không phải index 0/1 tự đặt — đây là device path do hệ điều hành cấp).
3. Đọc `AppConfig` từ `config.json`; với mỗi `monitorId` có cấu hình → tạo 1
   `MonitorSlideshow` tương ứng.
4. Mỗi `MonitorSlideshow` tự load danh sách ảnh từ folder, tự chạy `Timer`, tự gọi
   `SetWallpaper(monitorId, ảnh hiện tại)` theo interval riêng — không giao tiếp với
   instance khác.
5. Khi người dùng cắm/rút màn hình hoặc đổi cấu hình hiển thị, Windows bắn event
   `SystemEvents.DisplaySettingsChanged`. `TrayContext` lắng nghe event này, refresh lại
   danh sách `monitorId`, dừng `MonitorSlideshow` của màn hình không còn tồn tại và tạo
   mới cho màn hình vừa thêm.
6. Khi người dùng mở Settings và lưu, `AppConfig` ghi lại JSON, `TrayContext` gọi `Apply()`
   trên từng `MonitorSlideshow` liên quan để áp dụng cấu hình mới ngay lập tức (không cần
   restart app).

## Icon

Icon tray được nhúng vào exe qua `EmbeddedResource` trong `.csproj` và load lúc runtime
qua `Assembly.GetManifestResourceStream`. Cách này đảm bảo icon hiển thị đúng dù file
`.exe` được copy/chạy từ bất kỳ đường dẫn nào, không phụ thuộc working directory.

## Giới hạn / chưa kiểm thử

- Chưa test trên cấu hình nhiều DPI khác nhau giữa các màn hình.
- Chưa test với màn hình ảo (RDP, remote desktop) hoặc dock/undock laptop liên tục.
- `monitorId` (device path) có thể đổi khi driver GPU update — code đã xử lý qua
  `DisplaySettingsChanged` nhưng chưa kiểm thử hết các trường hợp edge case.
- Self-contained publish (`dotnet publish ... --self-contained`) cho file `.exe` ~60-80MB
  vì gói cả .NET runtime; bản framework-dependent nhẹ hơn nhưng cần máy đích cài
  .NET 8 Desktop Runtime.

## Hướng phát triển có thể mở rộng

- Thêm transition effect (fade) khi đổi ảnh, thay vì đổi tức thì.
- Hỗ trợ chọn `DesktopWallpaperPosition` (Fill/Fit/Stretch/Span) riêng từng màn qua
  `SetPosition` (đã có sẵn trong interop, chưa expose ra UI).
- Auto-start cùng Windows qua registry `Run` key, thêm tuỳ chọn bật/tắt trong tray menu.
