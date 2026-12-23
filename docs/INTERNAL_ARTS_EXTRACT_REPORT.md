# Báo cáo Trích xuất Dữ liệu Nội Công PvE từ `repo_src` (`config_pve.json`)

> **Phương pháp:** Khảo sát CHỈ ĐỌC từ `D:\nshm_formula_ref\repo_src\` (`HEAD` commit `d831d87`, `config_pve.json` v`4.0.0.3` / `InternalVersion: 20250302001`) và đối chiếu khả năng tích hợp vào `D:\nshm_calc_21_vi\` (PvE mùa `2.1.2`). Không sửa bất kỳ tệp mã nguồn nào ở cả 2 repo.

---

## 1. Lịch sử Git của `config_pve.json` trong `D:\nshm_formula_ref\repo_src\`

Kết quả lệnh `git -C "D:\nshm_formula_ref\repo_src" log --all --stat --date=short -- "**/config_pve.json"`:

| Commit | Ngày | Nội dung | Phiên bản & Mục tiêu Boss |
| :--- | :--- | :--- | :--- |
| `122d703` | `2025-01-08` | Merge máy tính PVE động vào nhánh chính (commit tạo file đầu tiên) | **`v3.5.1.3`** — Boss: `2.2团本`, `2.2英雄外林`, `2.2英雄深林` |
| `787caa3` | `2025-01-10` | Cập nhật cấu hình & Readme | Mùa `2.2` |
| `fd1fb8f` | `2025-01-13` | Cập nhật dữ liệu & bố cục thu gọn | Mùa `2.2` |
| `063b29e` | `2025-02-05` | Cập nhật dữ liệu PVE | Mùa `2.2 / 2.3` |
| `1d412f2` | `2025-03-02` | Cập nhật dữ liệu **`v4.0.0.3`**, bổ sung `ShowIndex` | **`v4.0.0.3`** — thêm `2.3普通团本`, `2.3哨塔` |
| `a78f031` | `2025-03-29` | Nén lại 1 dòng JSON (dữ liệu `v4.0.0.3` giữ nguyên) | **`v4.0.0.3`** (`HEAD`) |

**Kết luận lịch sử Git:**
- `config_pve.json` **không có bất kỳ commit nào thuộc mùa `2.1`** — tệp được khởi tạo lần đầu ở **mùa `2.2` (`v3.5.1.3`, 08/01/2025)**.
- So sánh danh sách 18 viên trong `KG_020` giữa `122d703` (`v3.5.1.3`) và `HEAD` (`v4.0.0.3`):
  - **Bản `122d703` có thêm 5 tên cũ:** `撼海门`, `点明炉`, `撼金阙`, `销干戈`, `望惊川` (trong đó `FNG_008/011/015/018` và buff đồng đội `FB_018/019` vẫn còn trong `HEAD`).
  - **Bản `HEAD` thay bằng:** `灭阵` (nhóm Nội Công nhãn kỹ năng thay `点明炉`), `防御内功` (dùng lại công thức `FNG_011` của `销干戈`), và **3 viên mới mùa `2.3`**: `钧声`, `斩焰诀`, `灼锋净域`.

---

## 2. Danh sách Đầy đủ Toàn bộ Nội Công Trích xuất từ `config_pve.json`

Tổng cộng trích xuất được **22 mục Nội Công** (gồm **18 viên chính** trong 6 ô `KG_020..031` & biểu đồ `常用内功收益` ở `HEAD`, cộng **4 viên bổ sung/còn sót** từ `122d703` & `副本buff`) và **3 hiệu ứng Chu Thiên**.

### 2.1. 18 Viên Nội Công chính trong `KG_020..031` & `常用内功收益` (`HEAD v4.0.0.3`)

| # | Mã (`CODE`) & Tên gốc (CN) | Tên Việt đề xuất (chuẩn VNG) | Hệ (ước định) | Hiệu ứng Bản Thường (công thức `dellbeat`) | Hiệu ứng Linh Vận | Loại tác động & Giả định (`uptime` / tỉ trọng) | Nghi ngờ mùa 2.2 / 2.3? |
| :-: | :--- | :--- | :-: | :--- | :--- | :--- | :--- |
| 1 | `FNG_013` / `RF_NG_031..032`<br>**日月两仪** | **Nhật Nguyệt Lưỡng Nghi** | Hỏa / Kim | `+5.0%` tăng thương chung (cộng vào cả `FZJ_006` Nội/Ngoại & `FZJ_005` Nguyên Tố) | `+7.5%` tăng thương chung | `InCombat_DmgPct`<br>Giả định `uptime = 100%` (máu > 50% hoặc trung bình toàn trận) | **Có ở 2.1** (cốt lõi từ 1.x–2.1) |
| 2 | `FNG_005` / `RF_NG_009..010`<br>**破釜** | **Phá Phủ** | Hỏa | `+8.0%` Công Kích bảng (cộng vào cả `FZJ_002` `面板攻击%` và `FZJ_001` `最终攻击%`; tính bằng `FHX_008(0.08)`) | `+10.0%` Công Kích bảng | **`Panel`** (Đã cộng sẵn vào bảng nhân vật — khi tính Swap phải hoàn nguyên `ST_001 / FZJ_002`) | **Có ở 2.1** (cốt lõi từ 1.x–2.1) |
| 3 | `FNG_002` / `RF_NG_029..030`<br>**昆吾断玉** | **Côn Ngô Đoạn Ngọc** | Hỏa | `+14.0%` Sát Thương Chí Mạng (cộng vào `FZJ_003` `额外会伤`, tính bằng `FHX_009(0.14)`) | `+19.2%` Sát Thương Chí Mạng | `InCombat_Stat`<br>Con số `14% / 19.2%` là kỳ vọng đã quy đổi sẵn tần suất kích hoạt | **Có ở 2.1** (cốt lõi từ 1.x–2.1) |
| 4 | `FNG_001` / `RF_NG_017..018`<br>**凛风绝刃** | **Lẫm Phong Tuyệt Nhận** | Kim | `+400` Chí Mạng (`FHX_001(400)`) + sát thương proc phụ `SH_009 / (1 - SH_009)` | `+600` Chí Mạng + proc phụ `×1.5` (`1.5 * SH_009 / (1 - SH_009)`) | `InCombat_Stat` + `InCombat_ExtraProc`<br>Giả định mặc định `SH_009 = 1.7%` tổng DPS *(lưu ý: `FNG_001` chưa cộng vào `FZJ_014` tổng, chỉ dùng trong `RF_NG_017..018`)* | **Có ở 2.1** (cần kiểm tra lại trị số `400/600` ở bản 2.1.2 VNG) |
| 5 | `FNG_012` / `RF_NG_019..020`<br>**破重云** | **Phá Trùng Vân** | Mộc | `+3.75%` Khắc Chế Thủ Lĩnh% (`FZJ_009` & `FZJ_024`) + proc phụ `SH_010 / (1 - SH_010)` | `+4.5%` Khắc Chế Thủ Lĩnh% + proc phụ `×1.2` | `InCombat_DmgPct` + `InCombat_ExtraProc`<br>Giả định mặc định `SH_010 = 1.4%` tổng DPS | **Có ở 2.1** (cốt lõi 1.x–2.1) |
| 6 | `FNG_009` / `RF_NG_021..022`<br>**通微** | **Thông Vi** | Mộc | `+600` Khắc Chế Thủ Lĩnh (`FZJ_022`, nhân `FMB_035` chỉ áp dụng Thủ Lĩnh) + proc phụ `SH_012 / (1 - SH_012)` | `+750` Khắc Chế Thủ Lĩnh + proc phụ `×1.4` | `InCombat_Stat` + `InCombat_ExtraProc`<br>Giả định mặc định `SH_012 = 1.1%` tổng DPS | **Có ở 2.1** (cần kiểm tra lại `600/750` bản 2.1.2) |
| 7 | `FNG_010` / `RF_NG_013..014`<br>**焚秽** | **Phần Uế** | Hỏa | `+8%/3` (`≈ +2.667%`) Khắc Chế Thủ Lĩnh% (`FZJ_009`, `FZJ_024`) + proc phụ `SH_008 / (1 - SH_008)` | `+10%/3` (`≈ +3.333%`) Khắc Chế Thủ Lĩnh% + proc phụ `×1.2` | `InCombat_DmgPct` + `InCombat_ExtraProc`<br>Chia `/3` là uptime kỳ vọng `33.3%` + mặc định `SH_008 = 1.0%` | **Nghi ngờ 2.1.3 / 2.2** (cần người chơi xác nhận có mặt ở bản 2.1.2 VNG chưa) |
| 8 | `FNG_016` / `RF_NG_001..002`<br>**擒丹火** | **Cầm Đan Hỏa** | Hỏa | `+2.5%` Tăng thương Kỹ Năng (`FNG_016 / 30000` vào `FZJ_010`) + `+750` Kỹ Xảo Khắc Chế × `SH_005` (`FZJ_020`) | `+3.0%` Tăng thương Kỹ Năng + `+900` Kỹ Xảo Khắc Chế × `SH_005` | `InCombat_DmgPct` + `InCombat_SkillGroup`<br>Giả định `SH_005 = 90.1%` (tỉ trọng kỹ năng có nhãn) | **Nghi ngờ 2.2** (ra mắt giai đoạn 2.1.4 / 2.2) |
| 9 | `FNG_017` / `RF_NG_003..004`<br>**贯天穹** | **Quán Thiên Khung** | Kim | `+320` Chí Mạng (`FHX_001(320)`) + `+6.0%` ST Chí Mạng (`FHX_009(0.06)`). **Quy tắc đặc biệt ở `FZJ_003`:** khi mang viên này thì `IF([FNG_017]=0,1,0)` tắt phần ST Chí Mạng của Chu Thiên 2–3 Kim! | `+460` Chí Mạng + `+6.0%` ST Chí Mạng (vẫn loại trừ ST Chí Mạng của Chu Thiên Kim) | `InCombat_Stat`<br>Kỳ vọng tính sẵn ở `320 / 460` và `+6%` | **Có ở 2.1** (cần kiểm tra lại `320/460` bản 2.1.2 — tên đã xuất hiện trong ghi chú 2.1) |
| 10 | `FNG_006` / `RF_NG_007..008`<br>**灭阵 / 占比标签内功** *(v3.5 là `点明炉`)* | **Diệt Trận / Điểm Danh Lô / Đoạn Kim Qua** *(nhóm nhãn kỹ năng)* | Kim / Hỏa / Mộc | `+12.0%` Tăng thương nhóm kỹ năng theo nhãn (`([FNG_006]-1)*[SH_004]` vào `FZJ_010`) | `+15.0%` Tăng thương nhóm kỹ năng theo nhãn | `InCombat_SkillGroup`<br>Giả định mặc định `SH_004 = 48.7%` (tỉ trọng kỹ năng khớp nhãn: Bộc Phát / Duy Trì / Quần Thể / Đơn Thể) | **Có ở 2.1** (`灭阵`, `点名炉`, `断金戈` đều là Nội Công kinh điển 1.x–2.1) |
| 11 | `FNG_019` / `RF_NG_023..024`<br>**揽狂风** | **Lãm Cuồng Phong** | Kim | `+800` Khắc Chế chung × `SH_005` (`FZJ_020`) + proc phụ `SH_013 / (1 - SH_013)` *(Lưu ý: `RF_NG_023` gốc có bug gõ nhầm `[FNG_014]` thay cho `[FNG_019]`)* | `+960` Khắc Chế chung × `SH_005` + proc phụ `×7/6` | `InCombat_SkillGroup` + `InCombat_ExtraProc`<br>Giả định `SH_005 = 90.1%`, `SH_013 = 2.4%` | **Nghi ngờ 2.2** (ra mắt mùa 2.2) |
| 12 | `FNG_007` / `RF_NG_025..026`<br>**明佑** | **Minh Hựu** | Kim / Thổ | `FG_009 * 0.7 *` (`+600` Phá Phòng + `+480` Khắc Chế Thủ Lĩnh + `+360` Công Nguyên Tố) | `FG_009 * 0.7 *` (`+750` Phá Phòng + `+600` Khắc Chế Thủ Lĩnh + `+480` Công Nguyên Tố) | `InCombat_Stat`<br>Giả định `FG_009 = 85%` uptime × `0.7` hệ số tầng trung bình (`≈ 59.5%` hiệu lực) | **Nghi ngờ 2.1.3 / 2.2** (cần kiểm tra có ở 2.1.2 VNG chưa) |
| 13 | `FNG_014` / `RF_NG_033..034`<br>**燎野** | **Liêu Dã** | Hỏa | `+4.55%` tăng thương chung (cộng vào cả `FZJ_005` & `FZJ_006`) | `+5.6%` tăng thương chung | `InCombat_DmgPct`<br>Con số `4.55% / 5.6%` là kỳ vọng đã tính uptime tích tầng | **Nghi ngờ 2.1.4 / 2.2** (cần xác nhận bản 2.1.2 VNG) |
| 14 | `FNG_003` + `FNG_004` / `RF_NG_035..036`<br>**淬锋镝** | **Thối Phong Đích** | Kim | `+5.0%` tăng thương riêng luồng Nguyên Tố (`FZJ_005`) + `+210` Bỏ Qua Kháng Nguyên Tố (`FHX_003(210)`) | `+6.0%` tăng thương Nguyên Tố + `+280` Bỏ Qua Kháng Nguyên Tố | `InCombat_DmgPct` (luồng NT) + `InCombat_Stat`<br>Hiệu lực liên tục (`uptime = 100%`) | **Nghi ngờ 2.2** (ra mắt mùa 2.2) |
| 15 | `FNG_011` / `RF_NG_043..044`<br>**防御内功 / 销干戈** | **Tiêu Can Qua** *(đại diện Nội Công công/thủ)* | Kim / Thổ | `+6.4%` Khắc Chế Thủ Lĩnh% (`FZJ_009`) *(Lưu ý: `RF_NG_043` và `RF_NG_044` trong `config_pve.json` bị đảo vị trí giữa dòng Thường và Linh Vận!)* | `+8.0%` Khắc Chế Thủ Lĩnh% | `InCombat_DmgPct`<br>Đã quy đổi kỳ vọng `6.4% / 8.0%` (nhân `FMB_035` chỉ tính với Thủ Lĩnh) | **Nghi ngờ 2.1.4 / 2.2** (`销干戈` ra mắt cuối 2.1 / 2.2) |
| 16 | `FNG_020` / `RF_NG_037..038`<br>**钧声** | **Quân Thanh** | Kim | `+3.0%` tăng thương chung (`FZJ_005/006`, `FHX_020(0.03)`) + `+1000` Khắc Chế Thủ Lĩnh (`FHX_019(1000)`) | `+4.0%` tăng thương chung + `+1150` Khắc Chế Thủ Lĩnh | `InCombat_DmgPct` + `InCombat_Stat`<br>Hiệu lực toàn trận | **Chắc chắn Mùa 2.2 / 2.3** (mới thêm ở `v4.0.0.3`, không có ở `122d703`) |
| 17 | `FNG_021` / `RF_NG_039..040`<br>**斩焰诀** | **Trảm Diễm Quyết** | Hỏa | `+5.0%` Khắc Chế Thủ Lĩnh% (`FHX_018(0.05)`) + `+1200` Phá Phòng (`FZJ_015`, `FHX_004(1200)`) | `+6.5%` Khắc Chế Thủ Lĩnh% + `+1500` Phá Phòng | `InCombat_DmgPct` + `InCombat_Stat`<br>Hiệu lực toàn trận | **Chắc chắn Mùa 2.3** (mới thêm ở `v4.0.0.3`) |
| 18 | `FNG_022` / `RF_NG_041..042`<br>**灼锋净域** | **Chước Phong Tịnh Vực** | Kim / Hỏa | Chọn nhánh lợi hơn: `MAX(+1200 Công Kích, +750 Công NT)` (`FZJ_016`/`FZJ_017`) + proc phụ `SH_016 / (1 - SH_016)` | `MAX(+1800 Công Kích, +1125 Công NT)` + proc phụ `×1.5` | `InCombat_Stat` + `InCombat_ExtraProc`<br>Giả định `SH_016 = 3.6%` tổng DPS | **Chắc chắn Mùa 2.3** (mới thêm ở `v4.0.0.3`) |

### 2.2. 4 Viên Nội Công Bổ sung / Buff Tổ đội còn trong `InternalFormulas` & `副本buff`

| # | Mã (`CODE`) & Tên gốc | Tên Việt đề xuất | Hệ | Bản Thường | Linh Vận | Loại tác động | Nghi ngờ mùa |
| :-: | :--- | :--- | :-: | :--- | :--- | :--- | :--- |
| 19 | `FNG_018` & `FB_018` (`FZY_013`)<br>**撼海门** | **Hám Hải Môn** | Thổ | Bản thân: `+800` Khắc Chế Thủ Lĩnh (`FZJ_022`)<br>Đồng đội (`FB_018`): `+120` Khắc Chế | Bản thân: `+1000`<br>Đồng đội: `+150` | `InCombat_Stat` | **Mùa 2.2** (gỡ khỏi `KG_020` ở `v4.0.0.3`, còn ở `122d703` & `副本buff`) |
| 20 | `FNG_008` & `FB_019` (`FZY_014`)<br>**望惊川** | **Vọng Kinh Xuyên** | Thủy | Bản thân: `+1080` đơn / `+600` phó bản (`1080-480*[FZY_001]`)<br>Đồng đội (`FB_019`): `+160` Khắc Chế | Bản thân: `+1260` / `+700`<br>Đồng đội: `+200` | `InCombat_Stat` | **Mùa 2.2** (gỡ khỏi `KG_020` ở `v4.0.0.3`, còn ở `122d703` & `副本buff`) |
| 21 | `FNG_015`<br>**撼金阙** | **Hám Kim Khuyết** | Kim | `FNG_015 = 2` *(không còn công thức tiêu thụ ở `HEAD`)* | `2.5` | *(Ngừng dùng ở `HEAD`)* | **Mùa 2.2** (chỉ có trong `122d703`) |
| 22 | `FB_008` (`FZY_004`)<br>**灵犀** | **Linh Tê** *(buff tổ đội)* | Thủy / Mộc | `+4.0%` ST Chí Mạng toàn đội (`FZJ_003`) | `+5.0%` ST Chí Mạng | `InCombat_Stat` (Buff đồng đội) | **Nghi ngờ 2.1.4 / 2.2** |

### 2.3. Chu Thiên Nguyên Tố đi kèm (`KG_018`, `KG_019`, `FB_020`)
- **`KG_018` (`FMB_001` — Chu Thiên Kim):** `1 Kim` = `+3%` Chí Mạng; `2 Kim` = `+4%` Chí Mạng + `+7.5%` ST Chí Mạng; `3 Kim` = `+5%` Chí Mạng + `+10%` ST Chí Mạng *(phần ST Chí Mạng bị tắt nếu mang `贯天穹`)*.
- **`KG_019` (`FMB_002` — Chu Thiên 3 Hỏa):** `+7.727%` cộng vào `FZJ_001` (`最终攻击%`) để quy đổi sát thương thiêu đốt.
- **`FB_020` (`FZY_015` — Chu Thiên Thủy tổ đội):** cộng `10% + 20` Ngũ Duy với uptime `FG_003 = 20%`.

---

## 3. Kiểm tra Sơ bộ Khả năng Tích hợp vào `D:\nshm_calc_21_vi\`

Đối chiếu trực tiếp với `CalculatorUtility.cs`, `AttributeCalculateInfo.cs`, `AttributeCalculator.razor` và `UpdateCalculator.razor` (`/ki-update`) hiện có trong `D:\nshm_calc_21_vi\`:

### 3.1. Những gì ĐÃ có sẵn
- Trang PvE chính (`/attribute`) và `AttributeCalculateInfo` đã có sẵn các trường cộng thẳng cho toàn bộ nhóm **`InCombat_Stat`** và **`Khắc Chế Thủ Lĩnh%`**:
  - `IncreaseAttack`, `IncreaseBreakDefense`, `IncreaseElementAttack`, `IncreaseRestraint`, `IncreaseHit`, `IncreaseCriticalHits`, `IncreaseCriticalRate` (ST Chí Mạng%), `IncreaseZtCriticalHitsRate` (Tỉ lệ Chí Mạng%), `IncreaseIgnoreAntiElement`, `IncreaseRestrainedRate` (Khắc Chế Thủ Lĩnh%).
  - Nhóm Nội Công như `昆吾断玉`, `贯天穹` (cần thêm cờ loại trừ Chu Thiên Kim), `破重云` (phần Khắc Chế%), `通微` (phần Khắc Chế), `焚秽` (phần Khắc Chế%) có thể cộng trực tiếp vào các biến này.
- Trang `/ki-update` hiện tại chuyên tính **giá trị dòng phụ (substat rolls)** trên viên Nội Công, độc lập với **hiệu ứng đặc biệt (tính năng chính)** của viên Nội Công.

### 3.2. Các biến & hệ số CẦN bổ sung vào `CalculatorUtility.cs` để chọn từng viên Nội Công chính xác
Để tính chuẩn xác (không cộng nhầm các nhóm nhân độc lập và không nhân trùng chỉ số bảng), cần bổ sung **4 thành phần gọn** vào `AttributeCalculateInfo` / `CalculatorUtility.cs`:
1. **`PanelAttackPct` (Hoàn nguyên `%` Công bảng):** Bắt buộc có để tính chính xác **`破釜` (Phá Phủ `+8%` / `+10%`)** — vì `破釜` đã nằm sẵn trên bảng nhân vật (`BaseAttack`), khi tháo/lắp phải chia `BaseAttack / (1 + PanelAttackPct)` trước rồi mới nhân lại.
2. **Nhóm Tăng Thương Chung (`PhysDmgBonusPct` & `EleDmgBonusPct` — tương ứng `FZJ_006` / `FZJ_005`):** Bắt buộc có cho **`日月两仪`** (`+5%`/`+7.5%`), **`燎野`** (`+4.55%`/`+5.6%`) và **`淬锋镝`** (`+5%`/`+6%` riêng luồng Nguyên Tố) — vì nhóm này **nhân độc lập** với `BaseRestrainedRate` (Khắc Chế Thủ Lĩnh%), nếu cộng gộp vào Khắc Chế% sẽ gây sai số pha loãng.
3. **Nhóm Tăng Thương Kỹ Năng (`SkillDmgBonusPct` — `FZJ_010`) + Hệ số Tỉ trọng Nhóm Kỹ Năng:** Cần 2–3 tỉ trọng gọn (có mặc định an toàn, ẩn trong mục Nâng cao) để tính **`灭阵 / 点名炉 / 断金戈`** (tỉ trọng nhóm kỹ năng nhãn, mặc định `~48.7%`), **`擒丹火`** (`~90.1%`) và **`揽狂风`**.
4. **Hệ số Sát thương Proc phụ (`ExtraProcDpsShare` — `SH / (1 - SH)`):** Cần cho các viên gây hit phụ độc lập (**`凛风绝刃`** `~1.7%`, **`破重云`** `~1.4%`, **`通微`** `~1.1%`, **`焚秽`** `~1.0%`), cho phép người chơi giữ mặc định hoặc sửa theo `%` bảng tổng kết DPS thực chiến.
