# NshmCalculator 2.1 PvE — Bản Việt hóa Chuẩn VNG

## 1. Giới thiệu & Phạm vi

Đây là bản tách nhánh (fork) độc lập từ kho mã nguồn mở [`dellbeat/NshmCalculator`](https://github.com/dellbeat/NshmCalculator) (mốc tag `V1.4.1`), được tinh gọn chuyên biệt cho **PvE mùa 2.1 (v2.1.2)** và Việt hóa đồng bộ theo hệ thuật ngữ *Nghịch Thủy Hàn* VNG.

- **Mô hình ứng dụng:** Blazor WebAssembly (`.NET 8.0`, MudBlazor + Blazor-ApexCharts) — chạy hoàn toàn phía trình duyệt, không cần backend.
- **Phạm vi PvE 2.1:** Mở web vào thẳng **Máy Tính Hiệu Quả Chỉ Số PvE 2.1** (`/`), chỉ giữ lại 2 cọc gỗ mùa 2.1 (`Cọc Thường 2.1` và `Cọc Anh Hùng 2.1`) cùng các công cụ PvE phụ (`/ki`, `/damagerate`). Toàn bộ mô-đun ngoài PvE (Tố Vấn Trị Liệu, PvP, Thân Phận/Kiếm Đồng, cọc gỗ 2.2, script thống kê bên thứ 3) đã được gỡ sạch.
- **Tính minh bạch dữ liệu:**
  - **Đã đối chiếu thực tế (v2.1.2):** Hệ số Cọc Thường 2.1 (`Hit=2746 → 99.71%`, `Crit=5035 → 73.13% / 72.92%`), Cọc Anh Hùng 2.1 (`Hit=3388 → 96.54%`, `Crit=4816 → 54.10% / 52.22%`), Khiên Khí PvE `= 0`, trần Phá Phòng / Chính Xác / Xuyên Kháng `= 100%`, và hệ số quy đổi Ngũ Duy 2.1 (`Sức Mạnh: 14/3 Công + 2 Phá Phòng`, `Thân Pháp: 5/6 Chính Xác + 1.6 Chí Mạng + 0.6 Toái Mộng`).
  - **Tham khảo cộng đồng bản Trung:** Hệ số cơ sở kỹ năng mẫu (`rate1 = 468`, `rate2 = 0.35`) và danh mục tên riêng trong từ điển mở rộng `vi_VN.json` (có thể đối chiếu thêm tại [docs/GLOSSARY_REVIEW_VNG.md](docs/GLOSSARY_REVIEW_VNG.md)).

---

## 2. Các lỗi công thức & dữ liệu đã vá so với bản gốc 2.1

1. **Vá lỗi `+ DefenseCoe` phá hỏng sát thương nội/ngoại công:** Gỡ phép cộng nhầm `+ enemyInfo.DefenseCoe` trong `CalculatorUtility.cs` và khóa `DefenseLimitRate = 0.0` cho PvE 2.1 (đạt đúng `100%` Xuyên Giáp khi `Phá Phòng >= Phòng Ngự`).
2. **Làm sạch Khiên Khí PvE 2.1 (`AirShield = 0`):** Đưa Khiên Khí của cả 2 cọc gỗ 2.1 từ `1800` về `0`, trả ngay `0.0` khi `targetAirShield <= 0`, ẩn ô Khiên Khí / Phá Khiên trên giao diện PvE và tự làm sạch cache cũ.
3. **Kẹp chặt `[0, 1]` ở Chính Xác & Chí Mạng:** Bảo vệ mẫu số `<= 0` trả `0.0` và kẹp `Math.Clamp(..., 0.0, 1.0)` trước khi nhân vào kỳ vọng sát thương.
4. **Chống chia `0` & đổi dấu ở Kháng Nguyên Tố:** Kẹp `remainAntiElement = Math.Max(targetAntiElement - ignoreAntiElement, 0)` trước khi chia, không bao giờ sinh `NaN` / `Infinity`.
5. **Vá biểu đồ hiệu quả (`DrawChart`) & lỗi giao diện/binding:** Sửa lỗi thiếu `+ IncreaseHit` / `+ IncreaseCriticalRate` / `+ IncreaseCriticalHits`, thay hàm `CalculateCriticalDamageWithNonHit` sai công thức, bảo vệ chia `0` ở cả 7 đường, cho phép nhập số âm khi so sánh đổi đồ, sửa lỗi trùng key dialog `/ki` và bổ sung `AppJsonContext` + `TrimmerRootAssembly` chống IL Trimmer cắt mất kiểu JSON khi publish `Release`.

---

## 3. Cách chạy cục bộ trên Windows

- **Yêu cầu:** Cài sẵn **.NET 8.0 SDK** ([tải tại đây](https://dotnet.microsoft.com/download/dotnet/8.0) hoặc chạy `winget install Microsoft.DotNet.SDK.8`).
- **Cách 1 — Chạy 1 chạm (khuyên dùng):** Nhấp đúp tệp **`start_local.bat`** ở thư mục gốc. Script tự kiểm tra `.NET 8.0 SDK`, khởi chạy ứng dụng ở chế độ `Release` và mở trình duyệt tới `http://localhost:5218`.
- **Cách 2 — Chạy bằng PowerShell:**
  ```powershell
  dotnet run -c Release --project .\NshmCalculator.MudClient\NshmCalculator.MudClient.csproj
  ```
- **Chạy kiểm thử tự động:**
  ```powershell
  dotnet test -c Release .\NshmCalculator.sln
  ```

---

## 4. Cách tự cập nhật tên chuẩn VNG

Toàn bộ văn bản hiển thị và từ điển thuật ngữ nằm tập trung trong một tệp duy nhất:
- **`NshmCalculator.MudClient/wwwroot/Localization/vi_VN.json`** (lưu mã hóa **UTF-8**).

**Cách chỉnh sửa an toàn:**
1. Mở `docs/GLOSSARY_REVIEW_VNG.md` để xem nhanh danh sách 60 tên riêng cần rà soát theo server VNG.
2. Mở `NshmCalculator.MudClient/wwwroot/Localization/vi_VN.json` và **chỉ sửa phần chuỗi tiếng Việt bên phải dấu `:`**.
3. **TUYỆT ĐỐI KHÔNG sửa phần khóa (key) bên trái dấu `:`** (ví dụ `"2.1英雄团本木桩"`, `"气海力量"`, `"会心"`, `"attr.header"`...) để không làm gãy liên kết với logic C# và `gameData.json`.
4. Lưu file và tải lại trình duyệt (`Ctrl + F5`).

---

## 5. Cách đóng gói & đưa lên Web (Static Hosting)

Dự án là **Blazor WebAssembly thuần tĩnh**, sau khi publish không cần máy chủ `.NET`:

```powershell
dotnet publish .\NshmCalculator.MudClient\NshmCalculator.MudClient.csproj -c Release -o .\publish_out
```

Thư mục triển khai là **`publish_out/wwwroot/`** (đã bao gồm đầy đủ `_framework/`, `Localization/vi_VN.json`, `data/gameData.json`, `data/tipsContent.json`, `data/updatelog.json`).

### Triển khai lên Vercel (khuyên dùng)
- Tệp `vercel.json` ở thư mục gốc đã cấu hình sẵn SPA rewrite (`/(.*) → /index.html`) để không bị lỗi `404` khi nhấn `F5` tại `/ki`, `/damagerate`, `/home`, `/settings`.
- Copy `vercel.json` vào `publish_out/wwwroot/` (hoặc cấu hình Build Command trên Vercel chạy `dotnet publish` và đặt Output Directory là `publish_out/wwwroot`).

### Triển khai lên GitHub Pages
1. Trong `NshmCalculator.MudClient/wwwroot/index.html`, đổi `<base href="/" />` thành `<base href="/<ten-repo>/" />`.
2. Tạo bản sao `publish_out/wwwroot/index.html` thành `publish_out/wwwroot/404.html` (để hỗ trợ SPA fallback khi `F5`) và thêm tệp trống `.nojekyll` trong `publish_out/wwwroot/` để GitHub Pages không bỏ qua thư mục `_framework/`.
