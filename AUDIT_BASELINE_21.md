# AUDIT_BASELINE_21 — Khảo sát kỹ thuật nền NshmCalculator 2.1

> Tài liệu lập ở **Bước 1** trên mã nguồn sạch xuất từ `D:\nshm_formula_ref\repo_src\` tại tag **`V1.4.1`** (commit `7885ed3`).  
> Mọi số dòng dưới đây đã được xác minh trực tiếp trên cây mã nguồn tại `D:\nshm_calc_21_vi\`.

---

## 0. Quyết định chọn Commit/Tag nền 2.1 & Môi trường Build

### 0.1. Lịch sử Git quanh mốc chuyển giao 2.1 → 2.2 (tại `repo_src`)
| Commit | Ngày | Tag | Tóm tắt thay đổi |
|---|---|---|---|
| `87be046` | 2024-08-01 | `V1.2.0` | Bản 2.1 thuần đầu tiên (2 cọc gỗ 2.1 trong `enemyData.json`, chưa có lỗi `+ DefenseCoe`, chưa có cache-busting `?t=ticks` & try-catch LocalStorage). |
| `535aac6` | 2024-11-08 | *(1.2.1)* | Thêm `2.2普通团本木桩`, thêm field `DefenseLimitRate` vào `EnemyInfo.cs` (chưa dùng), **phát sinh lỗi gõ nhầm `+ enemyInfo.DefenseCoe`**, thêm `?t=ticks` và `loading-tip`. |
| `1f24577` | 2024-11-10 | *(1.3.0)* | Gộp dữ liệu vào `wwwroot/data/gameData.json`, nâng cấp `SyTreatConfig` (2.2.1.4). |
| `5ebf3db` | 2024-11-11 | *(1.3.1)* | Thêm `try/catch` chống crash LocalStorage cho `AttributeCalculator` & `SyTreatCalculator`. |
| **`7885ed3`** | **2024-11-21** | **`V1.4.1`** | **Tag phát hành cuối cùng còn giữ trọn vẹn bộ công cụ PvE 2.1 (`AttributeCalculator`, `DamageRateCalculator`, `KICalculator`, `CalculatorUtility.cs`) và đủ 2 cọc gỗ 2.1.** |
| `986a80f` | 2024-11-29 | *(1.4.4)* | Commit cuối trước khi gỡ máy tính cũ; **không có diff nào** ở toàn bộ code/data PvE so với `V1.4.1` (chỉ sửa thêm Tố Vấn PvP & Thân Phận). |
| `a2607c8` | 2024-12-11 | *(trước `V1.4.5`)* | Gỡ `AttributeCalculator`, `DamageRateCalculator`, `KICalculator`, `TreatCalcuator` khỏi `NavMenu.razor` và **xóa `gameData.json`** (mất dữ liệu cọc gỗ 2.1). |
| `122d703` | 2025-01-08 | *(trước `V2.0.1`)* | **Xóa toàn bộ engine C# 2.1**, thay bằng `PveCalculator` + `config_pve.json` (v3.5.1.3) thuộc **mùa 2.2** (`2.2团本`, `2.2英雄外林`, `2.2英雄深林`, cơ chế `-0.1` `DefenseLimitRate`). |

**Điểm tách đã chọn:** **`V1.4.1` (`7885ed3`)**
- **Lý do:** Là **tag phát hành cuối cùng** vẫn giữ nguyên vẹn toàn bộ mã nguồn/công thức PvE mùa 2.1 và đủ cả 2 cọc gỗ mùa 2.1 (`2.1普通团本木桩`, `2.1英雄团本木桩`), đồng thời đã có các bản vá hạ tầng cần thiết (`WebAssembly 8.0.11`, cache-busting `?t=ticks`, `LocalStorage` try-catch, `loading-tip`, cấu trúc gom `gameData.json`), chưa bị chuyển sang engine 2.2 ở `a2607c8` / `122d703`, và không kéo theo các commit phụ chỉ dành cho Thân Phận/PvP Tố Vấn ở `1.4.2–1.4.4`.
- **Ghi chú cần dọn ở Bước 2:** Xóa 1 mục cọc gỗ `2.2普通团本木桩` (được chèn thêm ở `535aac6`) trong `gameData.json` và trường `DefenseLimitRate` dư thừa trong `EnemyInfo.cs`.

### 0.2. Tình trạng môi trường Build
- **TargetFramework yêu cầu của cả 3 project (`Shared`, `MudClient`, `Test`):** `net8.0` (`Microsoft.AspNetCore.Components.WebAssembly` `8.0.11`).
- **Máy hiện tại:** Chỉ cài `.NET Runtime` (`6.0`, `8.0`, `9.0`), **CHƯA cài `.NET SDK`** (`dotnet --list-sdks` rỗng) → chưa chạy được `dotnet restore` / `dotnet build`.
- **Node.js:** `v22.14.0` (dự án Blazor WASM + MudBlazor này không dùng pipeline build Node/npm).
- **Cần cài:** **.NET 8.0 SDK (x64, LTS)** — kiểm tra lại bằng `dotnet --list-sdks`, sau đó chạy `dotnet restore NshmCalculator.sln` và `dotnet build NshmCalculator.sln`.
- **Lưu ý build Test project:** `NshmCalculator.Test/NshmCalculator.Test.csproj:23-25` dùng PreBuild `xcopy "$(SolutionDir)NshmCalculator.MudClient\wwwroot\data\" "$(ProjectDir)$(OutDir)data\" /Y` nên phải build từ `NshmCalculator.sln` (không build rời `.csproj` test khi thiếu `SolutionDir`).

---

## 1. Phân tách PvE vs Ngoài PvE (Kế hoạch giữ / gỡ cho Bước 2)

### 1.1. Giữ lại (Thuộc PvE & Khung ứng dụng)
| Nhóm | Tệp | Route / Vai trò | Ghi chú cho Bước 2 |
|---|---|---|---|
| **PvE Chính (2.1)** | `NshmCalculator.MudClient/Pages/Calculators/AttributeCalculator.razor` (L1-485) | `/attribute` — Máy tính lợi ích thuộc tính PvE 2.1 + biểu đồ đường | **Trọng tâm giữ lại**, sửa công thức & lỗi vẽ biểu đồ. |
| **PvE Nội Công** | `NshmCalculator.MudClient/Pages/Calculators/KICalculator.razor` (L1-380) | `/ki` — Máy tính lợi ích Nội Công + lưu danh sách Nội Công | Hiện dùng công thức 1.x (`CalculateIncreaseRate`); quyết định ở Bước 2: nâng cấp sang công thức 2.1 hoặc đánh dấu/ẩn tạm. |
| **Component Nội Công** | `NshmCalculator.MudClient/Components/KIInfomationDialog.razor` (L1-157) | Dialog thêm/sửa/xóa Nội Công cho `/ki` | Giữ nếu giữ `/ki` (chú ý sửa link MudBlazor nhầm ở L61-65). |
| **PvE Tỷ lệ Tăng Sát Thương** | `NshmCalculator.MudClient/Pages/Calculators/DamageRateCalculator.razor` (L1-207) | `/damagerate` — Máy tính % tăng sát thương (đời 1.x) | Đang ở nhóm "已停更" và dùng công thức 1.x; cân nhắc gộp vào `/attribute` hoặc gỡ ở Bước 2. |
| **Khung ứng dụng** | `NshmCalculator.MudClient/Pages/Home.razor` (L1-254) | `/` — Trang chủ, nhật ký, ghi công | Giữ, rút gọn nội dung ngoài PvE & Việt hóa. |
| **Cài đặt** | `NshmCalculator.MudClient/Pages/Setting.razor` (L1-50) | `/settings` — Tự chuyển trang máy tính gần nhất | Giữ. |
| **Layout & Điều hướng** | `NshmCalculator.MudClient/Layout/MainLayout.razor` (L1-103), `NavMenu.razor` (L1-14), `App.razor` (L1-12), `Components/TipsDialog.razor` (L1-23) | Khung chính, menu trái, router, hộp thoại hướng dẫn | Giữ, gỡ link ngoài PvE trong `NavMenu.razor:4-5,9`. |
| **Core Shared PvE** | `NshmCalcuator/Shared/CalculatorUtility.cs` (L1-329) | Toàn bộ hàm tính sát thương / chính xác / chí mạng / khiên khí | Giữ & sửa toàn bộ lỗi công thức ở Mục 2. |
| **Model PvE** | `EnemyInfo.cs`, `PlayerBaseInfo.cs`, `GameData.cs`, `DeliveryData.cs`, `KIInfo.cs`, `AttributeCalculateInfo.cs`, `DamageRateCalculateInfo.cs`, `KICalculateInfo.cs`, `BaseAttributeImprove.cs`, `KiEarningRate.cs`, `AttributePageModel.cs`, `DamageRatePageModel.cs`, `KIPageModel.cs`, `DataPoint.cs`, `UpdateLog.cs`, `ICharacterAttributes.cs`, `Enums/*` | Mô hình dữ liệu PvE | Giữ, bỏ thuộc tính `SyTreatConfig` & `OccupationConfig` khỏi `GameData.cs:25-32`. |

### 1.2. Ngoài PvE — Cần gỡ / ẩn ở Bước 2
| Hạng mục | Tệp UI / Route | Tệp Shared & Test liên quan | Lý do gỡ |
|---|---|---|---|
| **Tố Vấn Trị Liệu (Mới, gồm tab PvP)** | `NshmCalculator.MudClient/Pages/Calculators/SyTreatCalculator.razor` (L1-366, route `/syTreat`), link tại `NavMenu.razor:5` | `TreatUtility.cs` (L1-54), `SyTreatConfig.cs`, `FieldInfo.cs`, `TreatInfo.cs`, `SyTreatPageModel.cs`, `TreatUtilityTest.cs`, `TreatUlitityTest_Data.cs`, trường `SyTreatConfig` trong `gameData.json`, khóa `"syTreat"` trong `tipsContent.json:6` | Tính hồi máu Tố Vấn + tab `pvp词条收益` (L131-175), dữ liệu hệ số 2.2.1.4, ngoài phạm vi PvE DPS. |
| **Tố Vấn Trị Liệu (Cũ — đã ngừng)** | `NshmCalculator.MudClient/Pages/Calculators/TreatCalcuator.razor` (L1-156, route `/treat`), link tại `NavMenu.razor:9` | `TreatPlayerInfo.cs`, khóa `"treat"` trong `tipsContent.json:2` | Tính hồi máu Tố Vấn đời 1.x, ngoài phạm vi PvE DPS. |
| **Thân Phận / Kiếm Đồng (Life-skill)** | `NshmCalculator.MudClient/Pages/Calculators/OccupationCalculator.razor` (L1-293, route `/sf`), link tại `NavMenu.razor:4` | `OccupationUtility.cs` (L1-38), `OccupationConfig.cs`, `OccupationFormulas.cs`, `OccupationGoods.cs`, `OccupationPageModel.cs`, package `NCalcSync` (`NshmCalcuator.Shared.csproj:13`), trường `OccupationConfig` trong `gameData.json`, khóa `"sf"` trong `tipsContent.json:7` | Tính lợi nhuận hoạt lực / buôn bán nghề phụ (nấu ăn, câu cá, chế tạo), không thuộc PvE chiến đấu. |
| **Dữ liệu Cọc gỗ mùa 2.2** | Khóa `"2.2普通团本木桩"` trong `wwwroot/data/gameData.json:1` | Trường `EnemyInfo.DefenseLimitRate` (`EnemyInfo.cs:74`) | Thuộc mùa 2.2, cần xóa để giữ thuần mùa 2.1. |
| **Script theo dõi bên thứ 3** | `wwwroot/index.html:32` (`js/visitor.js` trỏ `https://us.umami.is`), `wwwroot/js/visitor.js` | — | Analytics của tác giả gốc, cần gỡ bỏ. |

*(Lưu ý: Trong bản `V1.4.1` **không có** trang riêng cho PvP DPS hay Tiêu Tháp; yếu tố PvP duy nhất nằm trong tab `"pvp词条收益"` của `SyTreatCalculator.razor:131-175`.)*

---

## 2. Xác minh vị trí các lỗi Công thức & Dữ liệu (Bản `V1.4.1`)

### 2.1. Các lỗi trọng điểm đã xác nhận trong code
| # | Lỗi | Tệp & Số dòng | Chi tiết kỹ thuật thực tế |
|---|---|---|---|
| **1** | **Lỗi `+ DefenseCoe` phá hỏng hoàn toàn sát thương vật lý** | `NshmCalcuator/Shared/CalculatorUtility.cs:174` | `double defenseRemission = remainDefense * 1.0 / (remainDefense + enemyInfo.DefenseCoe) + enemyInfo.DefenseCoe;` → Cộng thẳng `DefenseCoe` (`10743` hoặc `13902`) vào tỷ lệ miễn giảm phòng ngự, làm `(1 - defenseRemission)` âm hàng chục nghìn → sát thương nội/ngoại công bị kẹp về `0` bởi `Math.Max(baseDamage, 0)` (L180). Phải bỏ `+ enemyInfo.DefenseCoe` (đúng 2.1: `remainDefense * 1.0 / (remainDefense + enemyInfo.DefenseCoe)`). |
| **2a** | **Thiếu kẹp `[0, 1]` ở Chí Mạng (2.1)** | `NshmCalcuator/Shared/CalculatorUtility.cs:239-244` | `criticalRate` tính ra **không kẹp `[0, 1]`**: có thể `< 0` (khi `remainCritical == 0` mà `CriticalHitLeftCoe > 0` & `extraCriticalRate == 0`) hoặc `> 1`. Dòng 241 chỉ kẹp `calCriticalRate = Math.Max(criticalRate, 0)` (chưa chặn trần `1`), và dòng 242 `criticalDamage` lại dùng biến `criticalRate` **chưa kẹp**! (UI ở `AttributeCalculator.razor:338` chỉ chặn trần `Math.Min(newRate, 1)` lúc hiển thị, không ảnh hưởng công thức sát thương). |
| **2b** | **Thiếu kẹp đáy `0` & chia `0` ở Chính Xác (2.1)** | `NshmCalcuator/Shared/CalculatorUtility.cs:301-305` | `CalculateHitRate(double hit, int block, int hitCoe)`: chỉ có `Math.Min(1, rate)`, thiếu kẹp đáy `>= 0` (`Math.Clamp(rate, 0, 1)`). Ngoài ra nếu `hit - block + hitCoe == 0` sẽ chia `0` (`Infinity`/`NaN`), hoặc nếu `< 0` thì phân số đổi dấu sai. |
| **2c** | **Thiếu kẹp `[0, 1]` ở Chính Xác / Chí Mạng bản 1.x** | `NshmCalcuator/Shared/CalculatorUtility.cs:40-47, 211-216, 281-293` | `CalculateIncreaseRate` (dùng cho `/damagerate`, `/ki`) không kẹp `b1`, `b3` vào `[0, 1]`; `CalculateCriticalDamage` bản 1.x (L211-216) không kẹp `hitRateOfPlayer >= 0` và không kẹp `criticalRate` vào `[0, 1]`. |
| **3** | **Nguy cơ chia `0` & đổi dấu ở Kháng Nguyên Tố** | `NshmCalcuator/Shared/CalculatorUtility.cs:168-171` | `Math.Max((enemyInfo.AntiElementAttack - ignoreAntiElement) * 1.0 / (enemyInfo.AntiElementAttack - ignoreAntiElement + enemyInfo.AntiElementCoe), 0)` — **Không kẹp `remainAntiElement = Math.Max(enemyInfo.AntiElementAttack - ignoreAntiElement, 0)` trước khi chia**. Khi `ignoreAntiElement == AntiElementAttack + AntiElementCoe` sẽ chia `0` (`NaN`); khi vượt ngưỡng đó thì tử âm / mẫu âm → kết quả **dương trở lại** (tăng kháng thay vì bằng `0`)! |
| **4** | **Cọc gỗ PvE 2.1 bị gán `AirShield = 1800`** | `NshmCalculator.MudClient/wwwroot/data/gameData.json:1` | Cả `"2.1普通团本木桩"` và `"2.1英雄团本木桩"` đều đang mang `"AirShield": 1800` (cọc gỗ PvE 2.1 cần đưa về `0`). Ngoài ra còn lẫn `"2.2普通团本木桩"` (`AirShield: 1800`, `DefenseLimitRate: 0.1`). |
| **5** | **Lỗi lệch biến đầu vào & công thức trong `DrawChart` (Biểu đồ lợi ích)** | `NshmCalculator.MudClient/Pages/Calculators/AttributeCalculator.razor:354-403` & `CalculatorUtility.cs:260-272` | • **Đường Chính Xác (L387):** truyền `calculateInfo.BaseHit + i * BaseIncreaseNum` (**thiếu `+ calculateInfo.IncreaseHit`**) và `(calculateInfo.BaseCriticalRate - 100) / 100.0` (**thiếu `+ calculateInfo.IncreaseCriticalRate`**).<br>• **Đường Chí Mạng (L362 & L391):** dùng `BaseDamageFunValue` thay vì `NonCriticalDamageFunValue`; thiếu `+ IncreaseCriticalRate`; `oldCriticalHit` thiếu `+ IncreaseCriticalHits`; L362 thiếu `+ IncreaseZtCriticalHitsRate` trong khi L391 có → tạo bước nhảy giả ở điểm `i=1`; gọi hàm `CalculateCriticalDamageWithNonHit` bị viết sai hoàn toàn (xem lỗi #6).<br>• **Nguy cơ chia `0` trên cả 7 đường (L373, 378, 383, 388, 392, 397, 402):** chia trực tiếp `/ oldAttack`, `/ oldElement`, ... không kiểm tra `== 0` (với lỗi #1 hiện tại làm `BaseDamageFunValue == 0`, biểu đồ sẽ trả toàn `NaN`). |

### 2.2. Các lỗi logic & validation phát hiện thêm khi đọc code
| # | Lỗi phát hiện thêm | Tệp & Số dòng | Chi tiết |
|---|---|---|---|
| **6** | **Hàm `CalculateCriticalDamageWithNonHit` hoán đổi nhầm biến Chí Mạng vào vị trí Chính Xác** | `NshmCalcuator/Shared/CalculatorUtility.cs:260-272` | Công thức ở L270-271 là `nonCriticalDamage * newCriticalHitRate * (1 + subCriticalDamageRate * oldCriticalHitRate) + 0.5 * nonCriticalDamage * (1 - newCriticalHitRate)` — lấy `newCriticalHitRate` thay cho `hitRate` và `oldCriticalHitRate` thay cho `criticalRate`! Đồng thời không kẹp `Math.Max(crit - AntiCriticalHits, 0)` và không kẹp `[0, 1]`. |
| **7** | **Ràng buộc `[Range]` bất hợp lý ở Model đầu vào** | `PlayerBaseInfo.cs:13,19,25,31,37,43`; `AttributeCalculateInfo.cs:61,68,75,82,89` | • `PlayerBaseInfo`: 6 chỉ số cơ bản đặt `[Range(1, 100000)]` → cấm nhập `0` (ví dụ Công Nguyên Tố = 0 bị chặn).<br>• `AttributeCalculateInfo`: `IncreaseBreakAirShield` đặt `[Range(0, 10000)]` nhưng thông báo lỗi ghi `100000` (L75); các trường `IncreaseCriticalRate` (trần chỉ `10%`), `IncreaseRestrainedRate`, `IncreaseBreakAirShield`, `IncreaseIgnoreAntiElement`, `IncreaseZtCriticalHitsRate` cấm nhập số âm (khác với Công/Phá Phòng/Hội Tâm cho phép `-100000..100000` khi so sánh đổi đồ giảm chỉ số). |
| **8** | **`async void DrawChart` nuốt ngoại lệ** | `AttributeCalculator.razor:354` | `DrawChart` khai báo `async void`, nếu ném exception sẽ không lọt vào `try/catch` của `Calculate()` (L321-346). |
| **9** | **Hàm `CalculateIncreaseRate` bị lệch tham số & giữ hằng số 1.x** | `CalculatorUtility.cs:20, 26-75`; `DamageRateCalculator.razor:99-101` | XML doc khai báo `<param name="breakAirShield">` (L20) nhưng chữ ký hàm không có tham số này; toàn bộ hệ số (`2860`, `940`, `90`, `920`, `3640`) là công thức mùa 1.x; `b9` không kiểm tra `<= 0` trước khi chia ở `b10`, `b12` (L62-67). |
| **10** | **Ghi đè Singleton `GameConfig.ImproveScore` & trùng key Dialog** | `KICalculator.razor:260-261, 310-316` | L260-261 gọi `_kiDialogParameter.Add` 2 lần cho cùng key `AttributeInfo` (rủi ro `ArgumentException` khi mở `/ki`!). L310-316 ghi trực tiếp kết quả tính vào singleton `GameConfig.ImproveScore`. |
| **11** | **Link nhầm trong hộp thoại xóa Nội Công** | `Components/KIInfomationDialog.razor:59-67` | Thẻ hiển thị `@Info.Name` dùng `HtmlTag="a"` trỏ tới `https://github.com/MudBlazor/MudBlazor`. |
| **12** | **Thiếu `try/catch` LocalStorage & Header HTTP sai chỗ** | `DamageRateCalculator.razor:167`, `KICalculator.razor:282`, `Program.cs:20` | `DamageRateCalculator` & `KICalculator` không bọc `try/catch` khi đọc LocalStorage; `Program.cs:20` gửi `Clear-Site-Data` trong **Request** headers (vốn là Response header). |

---

## 3. Bản đồ dữ liệu mùa 2.1 trong nền `V1.4.1`

> **Phát hiện quan trọng:** Khác với bản mùa 2.2 trở đi (`commit 122d703` dùng `config_pve.json` có sẵn danh sách Môn phái/Kỹ năng/Nội Công/Độc Trân/Đặc Kỹ/Đại Đặc Chất), nền **`V1.4.1`** là kiến trúc nhập chỉ số bảng trực tiếp (`AttributeCalculator` + `KICalculator` + `DamageRateCalculator`).

| Nhóm dữ liệu | Tệp nguồn | Số lượng mục hiện có | Chi tiết |
|---|---|---|---|
| **Cọc gỗ (EnemyData)** | `NshmCalculator.MudClient/wwwroot/data/gameData.json:1` (`$.EnemyData`) | **3** (2 mục mùa 2.1 + 1 mục mùa 2.2) | • `2.1普通团本木桩`: Def `12017`, Block `2540`, AntiRes `13900`, AntiCrit `2315`, AntiElem `2377`, AirShield `1800` *(sửa → 0)*, FullHitCoe `6045`, CritL `1275`, CritR `1540`, AntiElemCoe `2266`, DefCoe `10743`, FullHit `2760`.<br>• `2.1英雄团本木桩`: Def `15635`, Block `3303`, AntiRes `16900`, AntiCrit `3030`, AntiElem `3039`, AirShield `1800` *(sửa → 0)*, FullHitCoe `7828`, CritL `1230`, CritR `1988`, AntiElemCoe `2605`, DefCoe `13902`, FullHit `3587`.<br>• `2.2普通团本木桩`: *(gỡ ở Bước 2)*. |
| **Cấp phát chỉ số Nội Công (ImproveScore)** | `wwwroot/data/gameData.json:1` (`$.ImproveScore`) | **9** dòng chỉ số tối đa | `气海力量` (18), `身法` (18), `攻击` (112), `大小攻` (146), `属性攻击` (55), `首领克制` (83), `会心` (57), `破防` (164), `命中` (48). |
| **Hệ số phân bổ Nội Công (DeliveryData)** | `NshmCalcuator/Shared/Models/BaseModel/DeliveryData.cs:11-35` | **7** hằng số | `Attack=80`, `Restraint=60`, `ElementAttack=47`, `BreakDefense=117`, `Hit=34`, `CriticalHits=41`, `CriticalRate=1`. |
| **Thông số mặc định người chơi** | `AttributePageModel.cs:10-23`, `DamageRatePageModel.cs:10-27`, `KIPageModel.cs:10-30` | **3** bộ preset mặc định | Preset bảng nhân vật & mục tiêu khi mở trang lần đầu (`AttributePageModel` đã có preset chỉ số tầm 2.1: Attack 10000, Restraint 11000, Hit 2700, Crit 4200...). |
| **Môn phái / Kỹ năng / Nội Công preset / Độc Trân / Đặc Kỹ / Đại Đặc Chất** | *(Chưa có trong `V1.4.1`)* | **0** mục | Nền `V1.4.1` không chứa danh mục preset trang bị/kỹ năng/môn phái (chỉ có 11 tên Linh Vận Nội Công Tố Vấn trong `SyTreatConfig.SpecialScoreDictionary`, thuộc phần Tố Vấn sẽ gỡ). Nếu Bước 2/3 muốn thêm preset 2.1 sẽ phải thiết kế mới bộ JSON 2.1 sạch. |
| **Cấu hình Tố Vấn & Thân Phận *(gỡ Bước 2)*** | `wwwroot/data/gameData.json:1` (`$.SyTreatConfig`, `$.OccupationConfig`) | SyTreat: **3** bản (`2.2.1.4`, `2.2.1.2`, `2.1.2`, gồm 10+28 trường & 11 Linh Vận); Occupation: **58** vật phẩm, **47** công thức | Toàn bộ thuộc nhóm ngoài PvE, gỡ bỏ ở Bước 2. |
| **Hướng dẫn & Nhật ký** | `wwwroot/data/tipsContent.json:1-8`, `wwwroot/data/updatelog.json:1-98` | **6** khóa hướng dẫn (`attribute`, `damageRate`, `ki`, `treat`, `syTreat`, `sf`); **24** bản ghi changelog | Chỉ giữ và Việt hóa phần PvE. |

---

## 4. Bản đồ chuỗi hiển thị tiếng Trung cần Việt hóa (Cho Bước 3)

*(Chỉ liệt kê các tệp **giữ lại cho PvE** và dùng chung; các tệp sẽ gỡ ở Bước 2 như `SyTreat*`, `Treat*`, `Occupation*` không cần Việt hóa.)*

### 4.1. Giao diện Blazor (`.razor`) & Web tĩnh (`.html`, `.webmanifest`)
| Tệp | Phạm vi dòng có chữ Trung | Nội dung chính cần Việt hóa |
|---|---|---|
| `NshmCalculator.MudClient/Pages/Calculators/AttributeCalculator.razor` | L21-208, L221, L264, L275, L409, L467 (~59 dòng) | `<PageTitle>`, tiêu đề, nhãn 11 chỉ số cơ bản, 6 chỉ số mục tiêu, chọn Thủ Lĩnh, cảnh báo 2.1, 11 chỉ số cộng thêm, nút Tính/Hướng dẫn, 5 chip kết quả, 2 tab, mảng `LabelArray` (7 đường biểu đồ), tiêu đề biểu đồ `GetTitle()`. |
| `NshmCalculator.MudClient/Pages/Calculators/KICalculator.razor` | L20-217, L347, L354, L363 (~67 dòng) | Tiêu đề, nhãn chỉ số bảng & Nội Công, công tắc, bảng "最大基础词条加成参考", bảng danh sách Nội Công, phân trang `MudTablePager`, thông báo Snackbar. *(Chỉ dịch nếu giữ `/ki` ở Bước 2)* |
| `NshmCalculator.MudClient/Components/KIInfomationDialog.razor` | L15-73, L102-116 (~25 dòng) | Form thêm/sửa Nội Công, tiêu đề dialog, hộp thoại xác nhận xóa. *(Chỉ dịch nếu giữ `/ki`)* |
| `NshmCalculator.MudClient/Pages/Calculators/DamageRateCalculator.razor` | L16-127, L205 (~36 dòng) | Nhãn chỉ số & kết quả. *(Chỉ dịch nếu giữ `/damagerate`)* |
| `NshmCalculator.MudClient/Pages/Home.razor` | L5-228 (~54 dòng) | Tiêu đề trang chủ, Nhật ký cập nhật, Lịch sử cập nhật, Nguồn tham khảo & ghi công, Giới thiệu, Tính năng chính. |
| `NshmCalculator.MudClient/Pages/Setting.razor` | L6-13 (3 dòng) | Tiêu đề, công tắc tự chuyển trang, dòng giải thích. |
| `NshmCalculator.MudClient/Layout/MainLayout.razor` | L17-35 (7 dòng) | Tên ứng dụng trên AppBar, hộp thoại địa chỉ GitHub. |
| `NshmCalculator.MudClient/Layout/NavMenu.razor` | L2-13 (10 dòng) | Tên các mục menu điều hướng (sau khi cắt các mục ngoài PvE ở Bước 2). |
| `NshmCalculator.MudClient/Components/TipsDialog.razor` | L8 (1 dòng) | Nút đóng `"我明白了"`. |
| `NshmCalculator.MudClient/App.razor` | L7-9 (2 dòng) | Tiêu đề & thông báo trang 404 (`未找到`). |
| `NshmCalculator.MudClient/wwwroot/index.html` | L7-8, L43-54 (~14 dòng) | `<meta description>`, `<title>`, thông báo chờ tải lần đầu, nút làm mới cache, khung `#blazor-error-ui` (và nhớ đổi `lang="vi"` ở L2). |
| `NshmCalculator.MudClient/wwwroot/manifest.webmanifest` | L2-3 (2 dòng) | `name`, `short_name` PWA. |

### 4.2. Chuỗi hiển thị trong mã C# (`.cs`) — Validation & Hằng số UI
| Tệp | Phạm vi dòng có chữ hiển thị cho người dùng | Nội dung cần Việt hóa |
|---|---|---|
| `NshmCalculator.MudClient/Utilities/ConstText.cs` | L5-17 (7 hằng số) | Toàn bộ thông báo Snackbar (`ExceptionText`, `WarningText`, `SuccessText`, `LimitText`, `SelectionExceptionText`, `ConfigNotFoundText`) và `FooterText`. |
| `NshmCalcuator/Shared/Models/BaseModel/PlayerBaseInfo.cs` | L13, 19, 25, 31, 37, 43, 49, 55, 61, 67 | Chuỗi `ErrorMessage` của `[Range]` trên 10 thuộc tính cơ bản. |
| `NshmCalcuator/Shared/Models/BaseModel/EnemyInfo.cs` | L14, 21, 28, 35, 42, 48 | Chuỗi `ErrorMessage` của `[Range]` trên 6 thuộc tính mục tiêu. |
| `NshmCalcuator/Shared/Models/CalculatorModel/AttributeCalculateInfo.cs` | L14, 24, 31, 38, 45, 52, 59, 66, 73, 81, 88, 95 | Chuỗi `ErrorMessage` của `[Range]` trên 12 thuộc tính. |
| `NshmCalcuator/Shared/Models/CalculatorModel/DamageRateCalculateInfo.cs` | L17, 24, 31, 38, 45, 52, 59, 66 | Chuỗi `ErrorMessage` của `[Range]` *(nếu giữ `/damagerate`)*. |
| `NshmCalcuator/Shared/Models/CalculatorModel/KICalculateInfo.cs` | L15-66 | Chuỗi `ErrorMessage` của `[Range]` *(nếu giữ `/ki`)*. |
| `NshmCalcuator/Shared/Models/BaseModel/KIInfo.cs` | L21, L34-65, L98-108 (`_nameDic`), L200 (`"无数值"`) | Tên hiển thị thuộc tính trong `_nameDic` (chú ý phải khớp với `ImproveScore[].Name` trong `gameData.json`!), `ErrorMessage`, chuỗi `"无数值"`. |

### 4.3. Dữ liệu tĩnh JSON (`.json`)
| Tệp | Phạm vi | Nội dung cần Việt hóa |
|---|---|---|
| `NshmCalculator.MudClient/wwwroot/data/gameData.json` | L1 (minified) | Tên 2 cọc gỗ trong `EnemyData` (`2.1普通团本木桩`, `2.1英雄团本木桩` — lưu ý xóa `2.2普通团本木桩` ở Bước 2); 9 tên chỉ số trong `ImproveScore` (nếu giữ `/ki`, phải khớp 1-1 với `KIInfo._nameDic`). |
| `NshmCalculator.MudClient/wwwroot/data/tipsContent.json` | L2-7 (HTML escape `\uXXXX`) | Nội dung hướng dẫn cho khóa `"attribute"` (và `"ki"`, `"damageRate"` nếu giữ). |
| `NshmCalculator.MudClient/wwwroot/data/updatelog.json` | L1-98 | Nhật ký cập nhật hiển thị trên trang chủ (có thể viết lại nhật ký cho bản Việt hóa 2.1 PvE). |
