# Đánh giá Kỹ thuật & Lộ trình Nâng cấp Khung `v4.0.0.3` về Chuẩn Mùa `2.1.2`

> **Phạm vi khảo sát (CHỈ ĐỌC):**
> - Nguồn mới nhất: `D:\nshm_formula_ref\repo_src\` (nhánh `dev`, commit `d831d87`, `config_pve.json` v`4.0.0.3` / `InternalVersion: 20250302001`).
> - Bản hiện hành: `D:\nshm_calc_21_vi\` (nền `V1.4.1` đã Việt hóa & vá chuẩn PvE mùa `2.1.2`).

---

## 1. Tính năng PvE mới ở `repo_src` HEAD mà `D:\nshm_calc_21_vi\` CHƯA có

Bản mới nhất đã chuyển hoàn toàn từ **công thức hardcode C# (`CalculatorUtility.cs`)** sang **kiến trúc động chạy biểu thức `NCalcSync 5.2.11` (`PveUtility.cs` + `wwwroot/data/config_pve.json`)**.

| Khu vực / Trang | Tính năng mới ở `repo_src` HEAD | Ghi chú thực tế |
| :--- | :--- | :--- |
| **`/pve` (`PveCalculator.razor`)** | **6 tab đầu vào chi tiết (163 tham số):**<br>• `手动输入` (15 ô: chỉ số bảng + 4 Ngũ Duy + Toàn Kỹ Năng Tăng Cường)<br>• `开关设置` (48 mục: 10 Môn phái, 6 Boss/Cọc, Cấp trang bị, Cấp kỹ năng, 13 Đặc Kỹ Vũ Khí Đỏ/Tím/Cam, 15 Đặc Kỹ Giày Đỏ/Tím/Cam, 9 Đại Đặc Chất + 5 Tiểu Đặc Chất, 14 Nội Công, 13 Kỹ năng/Trang bị, 3 Dược phẩm, 2 nút Thần Khí)<br>• `装备/灵气` (12 mục: Độc Trân/Bách Luyện 6 món + Linh Khí)<br>• `副本buff` (35 buff tổ đội/phụ bản/liên đấu: Hãn Giáp, Tề Tâm, Bích Huyết Kỳ, Trục Tinh Trận, Tâm Nhãn, Trường Ca...)<br>• `伤害占比` (16 ô tỉ trọng sát thương)<br>• `覆盖率` (10 ô uptime) | **Lưu ý quan trọng:** Ở `repo_src` HEAD (`NavMenu.razor`), tác giả đã xếp `/pve` vào nhóm **"已停更" (đã ngừng cập nhật từ `2025-03-02`)**. |
| **`/pve` — 9 Tab Kết quả (`PveResultGroupItem.razor`)** | **Biểu đồ ApexCharts (xuất PNG/CSV) + Chip tổng quan:**<br>1. `面板分析` (8 chỉ số thực chiến & mốc mãn)<br>2. `常用内功收益` (36 điểm so sánh Nội Công thường vs Linh Vận)<br>3. `鞋子打造收益` (45 điểm Đặc Kỹ Giày)<br>4. `武器打造收益` (36 điểm Đặc Kỹ Vũ Khí)<br>5. `特质收益` (19 điểm Đặc Chất)<br>6. `杂项收益计算` (15 điểm buff/kỹ năng hỗ trợ)<br>7. `神器每点收益` (28 điểm Thần Khí — mùa 2.1.3+/2.2)<br>8. `内功词条收益` (12 dòng hiệu quả 1 dòng Nội Công)<br>9. `自定义数值计算` (15 ô tự nhập delta qua `ParamSettingDialog`) | Trực quan hơn rất nhiều so với trang nhập tay đơn lẻ hiện tại, nhưng dữ liệu kèm theo phần lớn thuộc mùa `2.2 / 2.3`. |
| **`/KiUpdate` (`UpdateCalculator.razor`)** | Máy tính hiệu quả nâng cấp dòng phụ Nội Công + lưu/so sánh nhiều bản ghi (`KiUpdateRecordDialog`, `KiUpdateSaveDialog`) + **WebOCR chạy ONNX tại trình duyệt** (`WebOcrEngine.cs`, `det.onnx`, `rec.onnx`). | **Điểm nghẽn OCR:** Model ONNX tích hợp dùng bộ từ điển tiếng Trung (`wwwroot/ocr-models/dict.txt`), **không đọc được ảnh chụp game bản tiếng Việt VNG** nếu không thay model OCR hoặc tắt OCR để nhập tay. |
| **`/settings` (`Setting.razor`)** | Bố cục thu gọn (`DenseMode`), **Xuất/Nhập cấu hình `.json`**, **Tải lên/Đồng bộ cấu hình online**, xóa chọn lọc `LocalStorage` theo từng máy tính. | Tiện ích rất hữu dụng, dễ tái sử dụng. |

### Đối chiếu `.NET SDK`
- **Yêu cầu của `repo_src` HEAD:** `TargetFramework = net8.0` ở cả `NshmCalculator.MudClient.csproj` (`Microsoft.AspNetCore.Components.WebAssembly 8.0.11`, `MudBlazor 6.17.0`, `Blazor-ApexCharts 5.0.0`) và `NshmCalcuator.Shared.csproj` (`NCalcSync 5.2.11`).
- **Môi trường máy hiện tại (`dotnet --info`):**
  - Đã cài sẵn **`.NET SDK 8.0.428`** tại `C:\Users\Admin\AppData\Local\Microsoft\dotnet\dotnet.exe` → **Tương thích 100%, không cần cài thêm SDK**.
  - *(Lưu ý: `dotnet` trong `PATH` hệ thống ở `C:\Program Files\dotnet` chỉ có Runtime 6/8/9, không có SDK; khi build/test chỉ cần gọi `%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe`.)*

---

## 2. Bản đồ Sai khác Công thức (`v4.0.0.3` Mùa 2.2/2.3 vs Chuẩn Mùa 2.1.2)

Toàn bộ công thức PvE nằm trong **`NshmCalculator.MudClient/wwwroot/data/config_pve.json`** (thực thi qua **`NshmCalcuator/Shared/PveUtility.cs`** dòng `39–266`).

| Hạng mục | Vị trí trong `config_pve.json` | Công thức hiện tại (Mùa 2.2/2.3) | Sai khác & Cần sửa về Mùa 2.1.2 |
| :--- | :--- | :--- | :--- |
| **Xuyên Phòng Ngự (Trần 90%)** | `InternalFormulas`: `FBL_01` (L5), `FHX_004` (L8) | `[BO_06]/([BO_06]+MAX([BO_01]-[ST_004]-[FZJ_015],0))-0.1` | **Bắt buộc bỏ `-0.1`** ở `FBL_01` và cả 2 vế tử/mẫu của `FHX_004` (mùa 2.1 có `defenseLimitRate = 0.0`, trần xuyên giáp = `100%`). |
| **Hằng số Cọc gỗ / Boss** | `FrontParamInfoArray`: `KG_002.Rule.CustomDic` & `DefaultParamValues` (`BO_01..BO_12`) | 6 mục tiêu mùa 2.2/2.3 (`2.2团本`, `2.2英雄外林`, `2.2英雄深林`, `2.3普通团本`...) | Thay bằng 2 cọc chuẩn 2.1 đã kiểm chứng:<br>• **Cọc Thường 2.1:** `[12017,13900,2377,2315,2540,10743,2266,6045,1275,1540,0,1]`<br>• **Cọc Anh Hùng 2.1:** `[15635,16900,3039,3030,3303,13902,2605,7828,1230,1988,0,1]` |
| **Chính Xác & Mốc mãn** | `InternalFormulas`: `FBL_04` (L5), `FBL_07` (L4), `FHX_002` (L7), `FHX_016` (L7) | `MIN(0.95+1.43*(...-[BO_05])/(...-[BO_05]+[BO_08]),1)` và `[BO_05]+0.05/1.38*[BO_08]` | **Công thức gốc giống hệt 2.1.2.** Chỉ cần bọc `MAX(..., 0)` và chặn mẫu `<= 0` để tránh âm/chia `0` ở biên. |
| **Chí Mạng** | `InternalFormulas`: `FBL_03` (L6), `FHX_001` (L6), `FHX_015` (L6) | `MIN((115*(crit-[BO_04])-[BO_09])/(crit-[BO_04]+[BO_10])/100+0.05*[FMB_001],1)` | **Công thức gốc giống hệt 2.1.2**, nhưng **thiếu kẹp `MAX(crit-[BO_04], 0)` và kẹp sàn `>= 0`** (khi `crit < antiCrit` sẽ ra số âm). Ngoài ra chip `FBL_03` là tỉ lệ trên đòn trúng — cần hiển thị thêm hoặc chú thích rõ `Chí Mạng toàn trận = FBL_04 * FBL_03` để khớp Case 2 (`52.22%`). |
| **Xuyên Kháng Nguyên Tố** | `InternalFormulas`: `FBL_02` (L3), `FHX_003` (L8) | `[BO_07]/([BO_07]+MAX([BO_03]-[ST_006]-[FZJ_013],0))` | **Khớp 100% mùa 2.1.2**, đã có kẹp `MAX(..., 0)`. |
| **Khiên Khí / Phá Khiên** | *(Không có trong `config_pve.json`)* | Đã xóa hoàn toàn (0 tham số, 0 công thức) | **Khớp 100% chuẩn PvE 2.1.2 (`airShield = 0`).** |
| **Quy đổi Thuộc tính chính** | `InternalFormulas`: `FHX_010` (Thân Pháp), `FHX_011` (Sức Mạnh/Khí Hải) | `FHX_011`: `14/3` Công + `2` Phá Phòng<br>`FHX_010`: `1.6+0.6*[FTZ_016]` Chí Mạng, **`0.83`** Chính Xác, `1.07*[FTZ_014]` (Triều Quang) | `FHX_011` khớp 100%. Ở `FHX_010`: đổi `0.83` → `5/6` (`0.833333...`) và bỏ/khóa bằng `0` nhánh Triều Quang (`[FTZ_014]`). |
| **Luồng sát thương Nội/Ngoại** | `InternalFormulas`: `FSC_01` (L8) | Mô hình chuẩn hóa `100%倍率` (`skillFlat = 0`, `skillScale = 1`) | Lệch rất nhẹ tỉ trọng Công so với tham số tham khảo `468 / 0.35` ở `V1.4.1`, nhưng có thể giữ nguyên hoặc cộng `468 / 0.35` vào `FSC_01` nếu muốn khớp từng chữ số với `V1.4.1`. |

### Đánh giá mức độ dễ / khó khi thay lõi về `2.1.2`
- **Hạ phần lõi công thức (`FBL_*`, `FHX_*`, `BO_*`): DỄ (1–2 ngày).** Chỉ cần chỉnh ~10–15 công thức trong `config_pve.json` là đạt chính xác tuyệt đối **Case 1 (`99.71%`)**, **Case 2 (`96.54%` & `52.22%`)**, và **`airShield = 0`**.
- **Rủi ro kỹ thuật thực sự (rất quan trọng):** `config_pve.json` có **220 công thức trung gian + 206 công thức kết quả** phụ thuộc chéo cực dày (NCalc tra cứu theo tên mã `[CODE]`). Trong `PveUtility.cs:186` (`codeExp.Parameters[paramCode] = InternalValueDic[paramCode]`), **chỉ cần xóa 1 tham số UI mà còn sót 1 công thức tham chiếu đến nó là `PveUtility.Calculate` sẽ ném `KeyNotFoundException` và làm treo trang**. Mọi thao tác cắt bỏ mục `2.2/2.3` bắt buộc phải có unit test duyệt toàn bộ đồ thị phụ thuộc (`PveConfigTest.cs`).

---

## 3. Bản đồ Sai khác Dữ liệu & Khả năng Tái sử dụng `vi_VN.json`

### Tổ chức dữ liệu
- **100% dữ liệu động lưu trong JSON** (`wwwroot/data/config_pve.json` — 248.9 KB; `config_KiUpdate.json` — 3.2 KB; `version.json`), UI render tự động từ JSON (`PveFrontParamItem.razor` & `PveResultGroupItem.razor`).
- Tuy nhiên, **toàn bộ chuỗi UI trong `repo_src` đang hardcode tiếng Trung** trong cả `.razor` lẫn `config_pve.json` (`repo_src` **không có** `ILocalizationService`).

### Khả năng lọc bỏ dữ liệu `2.2 / 2.3` và khôi phục `2.1`
- **Lọc bỏ mục mùa sau (`Triều Quang`, `Cọc 2.2/2.3`, `Thần Khí`, `Độc Trân 125–131`):** **Làm được mà không vỡ UI**, vì giao diện sinh động theo `CategoryArray`, `FrontParamInfoArray`, `ResultGroups` — miễn là đồng thời dọn sạch hoặc gán hằng số `0` cho mọi mã `[CODE]` tương ứng trong `InternalFormulas` / `ResultFormulas` và chạy test kiểm tra `PveUtility.Calculate()`.
- **Điểm giới hạn thẳng thắn về số liệu mùa `2.1`:** Bản `V1.4.1` hiện tại (`gameData.json`) **KHÔNG có** cơ sở dữ liệu chi tiết về Độc Trân, Đặc Kỹ Vũ Khí/Giày, Đại Đặc Chất hay 35 Buff tổ đội của mùa `2.1`. Vì vậy:
  - **Không thể "khôi phục tự động" danh sách Độc Trân / Đặc Kỹ / Nội Công mùa `2.1` từ `V1.4.1`.**
  - Nếu dùng khung `v4.0.0.3`, bắt buộc phải **ẩn/bỏ toàn bộ mục đặc thù mùa 2.2/2.3** (Thần Khí `SQ_*`, Độc Trân 125–131 `LQ_*`, Đặc Kỹ/Nội Công mới ra ở 2.2/2.3) và **chỉ giữ những mục đã xác minh đúng thông số bản VNG 2.1.2** (tránh tuyệt đối việc để nguyên số liệu mùa 2.2/2.3 gây tính sai cho người chơi 2.1.2).

### Tỉ lệ tái sử dụng `Localization/vi_VN.json` hiện tại
Đo thực tế trên `D:\nshm_calc_21_vi\NshmCalculator.MudClient\wwwroot\Localization\vi_VN.json` (**313 key**) so với toàn bộ **456 nhãn tiếng Trung duy nhất** trong `config_pve.json` (gồm Category, Group, Param Name, Options, ResultGroup, ResultItem):
- **Khớp chính xác 100% key:** **46 / 456 = 10.1%** (chủ yếu chỉ số cơ bản, 9 môn phái cũ, vài Đặc Chất/Nội Công).
- **Khớp bộ phận / kế thừa được bảng thuật ngữ VNG:** thêm **66 nhãn** → tổng **112 / 456 ≈ 24.6%**.
- **Cần dịch mới hoàn toàn:** **~75% (khoảng 340–410 chuỗi mới)** cho riêng `config_pve.json`, cộng thêm giao diện `PveCalculator.razor`, `PveFrontParamItem.razor`, `PveResultGroupItem.razor`, `UpdateCalculator.razor`, `Setting.razor` và `config_KiUpdate.json`.

---

## 4. Kết luận Thẳng thắn & Lộ trình Đề xuất

### Đánh giá Khả thi
- **Về kỹ thuật & SDK:** **Hoàn toàn khả thi** (cùng `.NET 8.0`, cùng MudBlazor `6.17`, cùng GitHub Pages Blazor WASM, công thức lõi dễ hạ về `2.1.2`).
- **Về chi phí dữ liệu & Việt hóa:** **Khối lượng vừa–lớn** do phải (1) dọn sạch đồ thị công thức `2.2/2.3` trong `config_pve.json` mà không gãy `NCalc`, (2) xác minh thủ công số liệu Nội Công/Đặc Kỹ/Đặc Chất bản `2.1.2`, (3) port `ILocalizationService` và dịch thêm ~350–400 chuỗi chuẩn VNG, và (4) tắt/thay thế WebOCR tiếng Trung.
- **Hai hướng lựa chọn rõ ràng:**
  - **Phương án A (Nâng lên khung `v4.0.0.3` hạ về `2.1.2`):** Phù hợp nếu muốn nâng tầm công cụ sang dạng **chọn trực tiếp Đặc Kỹ, Nội Công, Đặc Chất, Buff tổ đội, biểu đồ so sánh 9 tab + Export/Import JSON** cho tất cả 9 môn phái mùa `2.1.2`.
  - **Phương án B (Giữ bản `2.1` hiện tại + chỉ port tính năng nhẹ từ `v4`):** Phù hợp nếu ưu tiên **gọn nhẹ, 0 rủi ro lẫn số liệu mùa 2.2/2.3** — chỉ port `Setting.razor` (Export/Import JSON + DenseMode) và trang `/KiUpdate` (nhập tay, không OCR CN) sang `D:\nshm_calc_21_vi\`.

### Lộ trình Thực thi An toàn (nếu chọn Phương án A)
Thực hiện hoàn toàn trên **nhánh mới `feat/v4-base-212`** (hoặc thư mục song song `D:\nshm_calc_21_v4\`), **giữ nguyên nhánh `main` hiện tại đang chạy ổn định trên GitHub Pages**:

1. **Bước 1 — Dựng khung sạch & Gỡ phần không thuộc PvE:**
   - Khởi tạo nhánh `feat/v4-base-212` từ `repo_src` HEAD; gỡ `/syTreat`, `/sf`, và tắt/gỡ bộ OCR tiếng Trung (`wwwroot/ocr-models/`, `wwwroot/ocr-ort/`, `WebOcrEngine.cs`) để giảm hàng chục MB dung lượng tải trang.
   - Đổi route mặc định `/` vào thẳng `/pve`; kiểm tra `dotnet build -c Release` sạch 0 lỗi.
2. **Bước 2 — Hạ lõi công thức `config_pve.json` về chuẩn `2.1.2` & Khóa bằng Unit Test:**
   - Sửa `FBL_01`, `FHX_004` (bỏ `-0.1`), `KG_002` (thay 6 Boss 2.2/2.3 bằng 2 Cọc `2.1`), `FBL_03`/`FBL_04` (kẹp `[0, 1]`), `FHX_010` (`5/6` Chính Xác, tắt Triều Quang).
   - Port toàn bộ bộ test kiểm chứng `Pve21FormulaVerificationTests` (Case 1 `99.71%`, Case 2 `96.54%` & `52.22%`, biên độ & `airShield = 0`) chạy trực tiếp qua `PveUtility.Calculate()`.
3. **Bước 3 — Lọc dữ liệu mùa `2.2 / 2.3` có kiểm soát:**
   - Loại bỏ `潮光`, tab `神器每点收益` (`SQ_*`), và các Độc Trân/Đặc Kỹ/Nội Công mùa 2.2/2.3 chưa có ở 2.1.2; viết test tự động kiểm tra 100% `[CODE]` trong `InternalFormulas` & `ResultFormulas` không thiếu tham số và không trả `NaN`/`Infinity`.
   - Cập nhật `config_KiUpdate.json` theo max/min roll chuẩn bản `2.1.2` đã xác minh.
4. **Bước 4 — Port `ILocalizationService` & Mở rộng `vi_VN.json` chuẩn VNG:**
   - Mang `ILocalizationService` + `LocalizationService` từ `D:\nshm_calc_21_vi\` sang; bọc `@L.T(...)` cho toàn bộ component động (`PveFrontParamItem`, `PveResultGroupItem`, `PveCalculator`, `UpdateCalculator`, `Setting`).
   - Kế thừa 313 key sẵn có và bổ sung ~350–400 key mới, bảo đảm test `LocalizationValues_AndActiveRazorPages_ContainZeroChineseAndZeroForbiddenTerms` PASS 100%.
5. **Bước 5 — Nghiệm thu, E2E & Phát hành:**
   - Chạy kiểm thử toàn diện (`dotnet build -c Release`, `dotnet test -c Release`), kiểm tra giao diện & Export/Import JSON thực tế trên trình duyệt, sau đó mới quyết định gộp vào `main` để GitHub Pages cập nhật.
