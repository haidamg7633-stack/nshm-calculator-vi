# CHANGELOG_STEP2 — Gói gọn phạm vi PvE 2.1 & Vá toàn bộ lỗi công thức/logic

> Thực hiện ở **Bước 2** trên nền commit `e2c5543` (`V1.4.1`) tại `D:\nshm_calc_21_vi\`.  
> Giữ nguyên 100% bố cục UI, CSS và chuỗi tiếng Trung gốc (chưa Việt hóa — để dành riêng cho Bước 3).

---

## 1. Danh sách mục ngoài PvE & dữ liệu mùa 2.2 đã gỡ / ẩn

### 1.1. Tệp đã xóa hoàn toàn (17 tệp + 1 thư mục rỗng)
| Nhóm ngoài PvE | Tệp đã xóa |
|---|---|
| **Tố Vấn Trị Liệu (Mới, gồm tab `pvp词条收益`)** | `NshmCalculator.MudClient/Pages/Calculators/SyTreatCalculator.razor`<br>`NshmCalcuator/Shared/TreatUtility.cs`<br>`NshmCalcuator/Shared/Models/CalculatorModel/CalculatorConfig/SyTreatConfig.cs`<br>`NshmCalcuator/Shared/Models/CalculatorModel/FieldInfo.cs`<br>`NshmCalcuator/Shared/Models/CalculatorModel/TreatInfo.cs`<br>`NshmCalcuator/Shared/Models/PageModel/SyTreatPageModel.cs`<br>`NshmCalculator.Test/CalculatorUtility/TreatUtilityTest.cs`<br>`NshmCalculator.Test/CalculatorUtility/Data/TreatUlitityTest_Data.cs` |
| **Tố Vấn Trị Liệu (Cũ)** | `NshmCalculator.MudClient/Pages/Calculators/TreatCalcuator.razor`<br>`NshmCalcuator/Shared/Models/CalculatorModel/TreatPlayerInfo.cs` |
| **Thân Phận / Kiếm Đồng (Life-skill)** | `NshmCalculator.MudClient/Pages/Calculators/OccupationCalculator.razor`<br>`NshmCalcuator/Shared/OccupationUtility.cs`<br>`NshmCalcuator/Shared/Models/CalculatorModel/CalculatorConfig/OccupationConfig.cs`<br>`NshmCalcuator/Shared/Models/CalculatorModel/OccupationFormulas.cs`<br>`NshmCalcuator/Shared/Models/CalculatorModel/OccupationGoods.cs`<br>`NshmCalcuator/Shared/Models/PageModel/OccupationPageModel.cs`<br>*(+ gỡ package `NCalcSync` trong `NshmCalcuator/Shared/NshmCalcuator.Shared.csproj`)* |
| **Script thống kê bên thứ 3** | `NshmCalculator.MudClient/wwwroot/js/visitor.js` *(+ xóa thẻ `<script>` tại `wwwroot/index.html`)* |

### 1.2. Điều hướng, Route mặc định & Dữ liệu PvE 2.1 đã tinh gọn
| Tệp | Thay đổi |
|---|---|
| `NshmCalculator.MudClient/Pages/Calculators/AttributeCalculator.razor` | Thêm `@page "/"` song song `@page "/attribute"` để mở web là vào thẳng máy tính PvE 2.1; ẩn 3 ô `基础破盾` / `敌方气盾` / `新增破盾` và khóa bằng `0` trong `InitParameters`, `OnSelectionChanged`, `Calculate`. |
| `NshmCalculator.MudClient/Pages/Home.razor` | Đổi route từ `@page "/"` sang `@page "/home"`. |
| `NshmCalculator.MudClient/Layout/NavMenu.razor` | Gỡ link `/sf`, `/syTreat`, `/treat`; trỏ `属性收益计算` về `/` và `首页` về `/home`. |
| `NshmCalculator.MudClient/Layout/MainLayout.razor` | Whitelist route hợp lệ (`attribute`, `damagerate`, `ki`) trong `AutoJump()` để cache cũ chứa `/sf`, `/syTreat`, `/treat` không gây 404. |
| `NshmCalculator.MudClient/Pages/Calculators/DamageRateCalculator.razor`<br>`NshmCalculator.MudClient/Pages/Calculators/KICalculator.razor` | Ẩn ô `基础破盾` và `敌方气盾`, khóa giá trị về `0` khi tải/tính và bọc `try/catch` khi đọc `LocalStorage`. |
| `NshmCalculator.MudClient/wwwroot/data/gameData.json` | Xóa cọc gỗ `2.2普通团本木桩`, xóa khối `SyTreatConfig` và `OccupationConfig`; đặt `"AirShield": 0` cho cả `2.1普通团本木桩` và `2.1英雄团本木桩` (trước đây là `1800`). |
| `NshmCalculator.MudClient/wwwroot/data/tipsContent.json` | Xóa khóa `"treat"`, `"syTreat"`, `"sf"`; chỉ giữ `"attribute"`, `"damageRate"`, `"ki"`. |
| `NshmCalcuator/Shared/Models/BaseModel/GameData.cs` | Gỡ thuộc tính `SyTreatConfig`, `OccupationConfig`. |
| `NshmCalcuator/Shared/Models/BaseModel/EnemyInfo.cs` | Khóa `DefenseLimitRate => 0.0;` (read-only cho PvE 2.1). |
| `NshmCalcuator/Shared/Models/PageModel/AttributePageModel.cs` | Đặt mặc định `BaseBreakAirShield = 0` (trước đây là `800`). |
| `NshmCalculator.MudClient/Program.cs` | Gỡ request header sai `Clear-Site-Data`, thêm fallback `?? new GameData()` khi deserialize JSON. |

---

## 2. Bảng đối chiếu lỗi công thức & logic đã vá

| Vị trí tệp : dòng | Trước khi sửa | Sau khi sửa | Lý do |
|---|---|---|---|
| `NshmCalcuator/Shared/CalculatorUtility.cs` (L174 cũ → L240-265 mới) | `double defenseRemission = remainDefense * 1.0 / (remainDefense + enemyInfo.DefenseCoe) + enemyInfo.DefenseCoe;` | Tách hàm `CalculateDefenseRemission` / `CalculateDefensePenetration`, bỏ `+ enemyInfo.DefenseCoe`, khóa `Pve21DefenseLimitRate = 0.0`, bảo vệ mẫu `<= 0` và kẹp `[0, 1]`. | Lỗi cộng `DefenseCoe` (`10743`/`13902`) khiến `1 - defenseRemission` âm hàng chục nghìn, kéo sát thương vật lý về `0`. Khi `breakDefense >= Defense`, xuyên giáp đạt đúng `1.0`. |
| `NshmCalcuator/Shared/CalculatorUtility.cs` (L168-171 cũ → L267-291 mới) | `Math.Max((AntiElementAttack - ignoreAntiElement) * 1.0 / (AntiElementAttack - ignoreAntiElement + AntiElementCoe), 0)` | Tách `CalculateElementalResistanceRemission` / `CalculateElementalPenetration`: tính `remainAntiElement = Math.Max(safeAntiElement - safeIgnore, 0)` **trước khi chia**; nếu `== 0` trả về `0.0` (xuyên kháng `1.0`). | Tránh chia `0` (`NaN`) khi `ignore == AntiElement + AntiElementCoe` và tránh đảo dấu thành dương khi vượt ngưỡng. |
| `NshmCalcuator/Shared/CalculatorUtility.cs` (L301-305 cũ → L338-352 mới) | `CalculateHitRate`: `(95 + 143 * (hit - block) / (hit - block + hitCoe)) / 100`, chỉ `Math.Min(1, rate)`. | Kiểm tra `denominator = delta + safeHitCoe <= 0` trả `0.0`, và `Math.Clamp(rate, 0.0, 1.0)`. | Tránh chia `0`, tránh `HitRate < 0` hoặc `> 1`. |
| `NshmCalcuator/Shared/CalculatorUtility.cs` (L235-245 cũ → L206-219, L293-314 mới) | `criticalRate` không kẹp `[0, 1]` khi nhân vào `criticalDamage`; `calCriticalRate` chỉ `Math.Max(criticalRate, 0)`. | Tách `CalculateCriticalRate` (kẹp `remainCritical >= 0`, `baseRate >= 0`, tổng `+ extraCriticalRate` kẹp `[0, 1]`) & `CalculateOverallCriticalRate`; `CalculateCriticalDamage` dùng đúng `criticalRate` đã kẹp. | Ngăn tỉ lệ chí mạng âm hoặc vượt `100%` làm sai lệch kỳ vọng sát thương. |
| `NshmCalcuator/Shared/CalculatorUtility.cs` (L314-322 cũ → L357-370 mới) | `CalculateRemainAirShield` không chặn sớm khi `airShieldOfMonster <= 0`. | Nếu `airShieldOfMonster <= 0` trả ngay `0.0`; kẹp `safeBreak = Math.Max(breakAirShieldOfPlayer, 0)`. | Bảo đảm mục tiêu PvE 2.1 không bao giờ trừ công kích do khiên khí. |
| `NshmCalcuator/Shared/CalculatorUtility.cs` (L260-272 cũ → L224-232 mới) | `CalculateCriticalDamageWithNonHit` gắn nhầm `newCriticalHitRate` vào vị trí `hitRate` và `oldCriticalHitRate` vào vị trí `critRate`. | Sửa thành `safeNonCrit * (1.0 + safeSubCritRate * CalculateCriticalRate(...))` (kẹp `[0, 1]`). | Công thức cũ sai hoàn toàn bản chất toán học của sát thương chí mạng. |
| `NshmCalculator.MudClient/Pages/Calculators/AttributeCalculator.razor` (L321-403 cũ → L338-438 mới) | `DrawChart` là `async void`; đường Chính Xác thiếu `+ IncreaseHit` & `+ IncreaseCriticalRate`; đường Chí Mạng dùng nhầm `BaseDamageFunValue`, thiếu `+ IncreaseCriticalRate` / `+ IncreaseCriticalHits`, lệch `IncreaseZtCriticalHitsRate` giữa điểm đầu và vòng lặp; cả 7 đường chia `/ old*` không chặn `0`. | Chuyển sang `async Task DrawChart` được `await` trong `Calculate`; gom chung bộ tổng `total*` sau tăng cho cả 7 đường; đường Chí Mạng gọi trực tiếp `CalculateCriticalDamage`; bảo vệ mọi phép chia `old <= 0 ? 0 : ...`. | Khắc phục toàn bộ lệch biến đầu vào, bước nhảy giả ở `i=1` và lỗi `NaN` trên biểu đồ. |
| `NshmCalcuator/Shared/CalculatorUtility.cs` (L85-109 cũ → L125-153 mới) & `KICalculator.razor` (L296-299 cũ → L314-318 mới) | Sức Mạnh/Khí Hải dùng `* 5` Công; Thân Pháp dùng `* 0.8` Chính Xác. | Dùng hằng số chuẩn mùa 2.1: `StrengthToAverageAttack = 14.0 / 3.0`, `StrengthToBreakDefense = 2.0`, `LightnessToHit = 5.0 / 6.0`, `LightnessToBlock = 5.0 / 6.0`, `LightnessToCriticalHits = 1.6`, tùy chọn `SuiMengLightnessExtraCrit = 0.6` (`includeSuiMengExtraCrit`). | Khớp chính xác hệ số quy đổi thuộc tính chính 2.1 (tỉ lệ min/max 5:7 → `14/3`, Thân Pháp `5/6` Chính Xác & `1.6 + 0.6` Chí Mạng). |
| `NshmCalcuator/Shared/Models/BaseModel/PlayerBaseInfo.cs` (L13-55) & `AttributeCalculateInfo.cs` (L59-95) | 6 chỉ số cơ bản đặt `[Range(1, 100000)]` cấm `0`; các ô tăng `%` / `IgnoreAntiElement` cấm số âm và `IncreaseBreakAirShield` lệch trần `10000` vs thông báo `100000`. | Cho phép `0` ở chỉ số cơ bản; cho phép delta âm khi so sánh đổi đồ giảm chỉ số ở `AttributeCalculateInfo`. | Hỗ trợ đầy đủ bài toán đổi đồ (tăng/giảm chỉ số) và chỉ số bằng `0`. |
| `NshmCalculator.MudClient/Pages/Calculators/KICalculator.razor` (L260-261, L310-316 cũ) & `Components/KIInfomationDialog.razor` (L59-67 cũ) | Trùng key `_kiDialogParameter.Add(AttributeInfo)` gây crash khi mở `/ki`; ghi đè trực tiếp singleton `GameConfig.ImproveScore`; chia cho `baseRate.AttackAndRestraint` chưa chặn `0`; dialog xóa Nội Công đặt link nhầm tới repo MudBlazor. | Xóa dòng Add trùng; clone `_improveScores` theo trang; chặn chia `0`; đổi thẻ hiển thị tên Nội Công sang `<span>`. | Diệt lỗi crash mở `/ki`, tránh ô nhiễm singleton và sửa link rác. |

### Xác minh `%` bảng nhân vật (`+11%` Công, `+4%` Ốc Xu, `+6%` Đao Ý) & rà soát `@bind-Value`
- **Tỉ lệ `%` bảng nhân vật:** Ở kiến trúc `V1.4.1`, người dùng nhập trực tiếp chỉ số cuối trên bảng nhân vật (`BaseAttack`, `BaseHit`, `BaseCriticalHits`, ... vốn đã bao gồm `+11%` Công, `+4%` Ốc Xu, `+6%` Đao Ý). Mã nguồn **không nhân lặp lại** các hệ số `%` này → **xác nhận không có lỗi tính trùng**.
- **Rà soát toàn bộ `@bind-Value` trong các trang `.razor` giữ lại (`AttributeCalculator`, `DamageRateCalculator`, `KICalculator`):** Tất cả ô nhập chỉ số cơ bản, mục tiêu và delta đều khớp đúng tên biến Model và đơn vị (`%` chia `100.0` nhất quán).

---

## 3. Kết quả chạy kiểm thử tự động (`dotnet test`)

Project kiểm thử mới: `tests/NshmCalc.Tests/NshmCalc.Tests.csproj` (`xUnit`, đã thêm vào `NshmCalculator.sln`).

### 3.1. Kết quả đối chiếu số thực tế
| Nhóm kiểm thử | Đầu vào | Kết quả đo thực tế | Kỳ vọng | Trạng thái |
|---|---|---|---|---|
| **Case 1 — Cọc Thường 2.1** (`block=2540, hitConst=6045, antiCrit=2315, c1=1275, c2=1540`) | `Hit=2746`, `Crit=5035`, `extra=0%` | `HitRate = 99.7125%`<br>`CritOnHit = 73.1279%`<br>`CritOverall = 72.9177%` | `≈ 99.71%`<br>`≈ 73.13%`<br>`≈ 72.92%` | **PASS** (sai số `< 0.003%`) |
| **Case 2 — Cọc Anh Hùng 2.1** (`block=3303, hitConst=7828, antiCrit=3030, c1=1230, c2=1988`) | `Hit=3388`, `Crit=4816`, `extra=0%` | `HitRate = 96.5361%`<br>`CritOnHit = 54.0964%`<br>`CritOverall = 52.2226%` | `≈ 96.54%`<br>`≈ 54.10%`<br>`≈ 52.22%` | **PASS** (sai số `< 0.004%`) |
| **Cọc gỗ PvE 2.1 sạch Khiên Khí (`gameData.json`)** | Chỉ có 2 cọc 2.1; `Attack=10000, Res=11000, Ele=2500, BreakDef=5000, IgnoreEle=1300` | `2.1普通`: `AirShield=0`, `BaseDmg=2379.3707`<br>`2.1英雄`: `AirShield=0`, `BaseDmg=1602.9063`<br>(`breakShield=0` == `breakShield=1800`) | `AirShield == 0`, không trừ `1800`, khớp công thức chuẩn | **PASS** |
| **Chạm trần cứng (Hard Caps)** | `Hit >= 2760 / 3587`<br>`BreakDef >= 12017 / 15635`<br>`IgnoreEle >= 2377 / 3039` | `HitRate == 1.0`<br>`DefPen == 1.0`<br>`ElePen == 1.0` | Đạt đúng `1.0` | **PASS** |
| **Chống sập biên (Edge Cases)** | `IgnoreEle = target + const` (`4643` / `5644`) & vượt ngưỡng;<br>`Hit` làm mẫu `<= 0`;<br>Toàn bộ `0`, `-5000`, `999999` | `ElePen == 1.0`, `HitRate == 0.0`;<br>0 `NaN`, 0 `Infinity`, mọi tỉ lệ `∈ [0, 1]`, sát thương `>= 0` | Không crash, không `NaN`/`Infinity`, kẹp chặt `[0, 1]` | **PASS** |
| **Hệ số quy đổi thuộc tính chính 2.1** | `Strength`, `Lightness`, tùy chọn Toái Mộng `+0.6` | `14/3`, `2`, `5/6`, `1.6`, `2.2` | Khớp đúng đặc tả 2.1 | **PASS** |

### 3.2. Kết quả chạy các lệnh kiểm định bắt buộc
1. **`dotnet build NshmCalculator.sln`**: **0 Error(s)** (toàn bộ 4 project biên dịch thành công).
2. **`dotnet test NshmCalculator.sln`**: **50 / 50 PASS (100%)** (`NshmCalculator.Test`: 40/40 PASS; `NshmCalc.Tests`: 10/10 PASS).
3. **`dotnet run` kiểm tra khởi chạy cục bộ**: Server khởi chạy sạch trên `http://127.0.0.1:5218`, phản hồi `GET /` → **HTTP 200** (4457 bytes) và `GET /data/gameData.json` → **HTTP 200** (1232 bytes), **0 lỗi / 0 exception** trên stderr, đã dừng tiến trình gọn sau khi kiểm tra.
