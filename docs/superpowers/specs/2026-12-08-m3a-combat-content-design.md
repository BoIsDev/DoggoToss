# M3a — Combat Content · Design

- **Ngày:** 2026-12-08
- **Nguồn:** GD mục 4.1–4.2 (vũ khí), 6.2–6.4 (đường bay, hiệu ứng, thứ tự), 7.1–7.2 (quái, sinh thêm), 8 (wave), 5.1 (gấu mèo) — https://zoo-shoot-game-docs.vercel.app/gd.html; `docs/DoggoToss_BuildPrompt.md` mục 5–7.
- **Trạng thái:** Claude tự quyết theo quy tắc prompt (người dùng giao "auto"). Chỗ GD không nói rõ đánh dấu **[Claude]**, số nằm trong `GdV1`/`CombatDef`.
- **M3 được chia đôi:** M3a (tài liệu này) = toàn bộ nội dung chiến đấu + 5 wave. **M3b** (sau) = shop, reroll, pool theo wave, bảo đảm anti-air, cảnh báo thiếu anti-air, giới thiệu mối đe dọa mới. Lý do: shop cần quái bay/5 wave chạy đúng để kiểm cân bằng; hai khối không chung code.

---

## 1. Mục đích

Sau M3a, một run đi đủ **5 wave** với đủ **12 vũ khí** và **12 quái + boss**, đúng luật GD. Người chơi (qua debug panel, chờ shop M3b) xếp bất kỳ món nào và thấy nó hoạt động đúng kỹ năng.

## 2. Goals / Non-goals / Anti-goals

**Goals**
1. 6 vũ khí mới đúng GD 4.2: **Fish, Banana, Chicken, Kibble, Mud, Rope** (Biscuit/Jar đã có ở M1, Jar áp cả bẫy và DoT).
2. Hệ trạng thái đúng GD 6.4: slow (có), **root/stun, đẩy/kéo, suy yếu (weaken), dính bẩn (DoT)**, miễn nhiễm, boss giảm nửa.
3. 9 quái mới đúng GD 7: **Gà, Gấu mèo, Dơi, Rùa, Heo rừng, Cá nhảy, Slime tím, Cục băng, Vua khỉ (boss)** + quái sinh thêm (slime con, khỉ được gọi).
4. Wave 3–5 theo lịch GD 8; `RunWaveCount = 5`.
5. Gấu mèo lọt: −3 xu thưởng của wave đó (tối thiểu 0) — GD 5.1.
6. Màn Battle thô hiển thị được mọi thứ mới (bẫy, hạt Kibble, trạng thái, quái bay/nhảy, boss).
7. Trả 2 nợ từ M2 cần cho M3: thời gian sim theo **bộ đếm tick nguyên**; **tràn pool 64** phải báo lỗi rõ thay vì im lặng.
8. Test EditMode cho từng luật; balance smoke theo mục tiêu GD 8; bot chơi thử chạy đủ 5 wave.

**Non-goals:** shop/kinh tế (M3b); art/VFX/âm thanh/tutorial (M4); tối ưu GC phần hiển thị (M5).

**Anti-goals:** wave có thể kẹt không kết thúc (bẫy, quái con, boss gọi đệ); quái "bất tử" do khống chế; cấp phát trong `CombatSim.Tick`; luật hiệu ứng rải rác khắp nơi thay vì một chỗ.

## 3. Ràng buộc

Giữ kiến trúc M2: sim pure C#, mảng cấp sẵn, 0 GC/tick (test `Is.Not.AllocatingGCMemory`), deterministic theo seed, event buffer cho View.

## 4. Approaches

| | Cách | Được | Mất |
|---|---|---|---|
| **A ✅** | Mở rộng sim M2: thêm **StatusState** vào `EnemyState` + một `StatusSystem` duy nhất áp/hết hạn hiệu ứng; vũ khí mới là các `ProjectileKind` mới; quái đặc biệt là cờ `EnemySkill` + tham số trong `EnemyDef` | Tận dụng toàn bộ test/khung M2; luật hiệu ứng ở một chỗ | `CombatSim` lớn thêm (chia thêm file partial) |
| B | Viết lại theo kiểu component/strategy cho từng vũ khí/quái (interface `IWeaponBehaviour`) | Dễ thêm món về sau | Cấp phát/virtual call dễ phá 0 GC; viết lại phần đang chạy tốt |
| C | Data-driven hoàn toàn (mô tả kỹ năng bằng dữ liệu) | Designer tự thêm món | Quá sớm khi mới 12 món; GD còn baseline † chưa chốt |

**Chọn A.**

## 5. Thiết kế

### 5.1 Hiệu ứng (GD 6.4) — `StatusSystem`

| Hiệu ứng | Luật | Miễn / giảm |
|---|---|---|
| Slow | mạnh nhất; cùng mức làm mới | Băng miễn; boss: thời gian ×0.5, giữ mức 50% |
| Root / Stun | khóa di chuyển + chặn bắt đầu nhảy + **dừng bộ đếm nhảy**; lấy **hạn kết thúc muộn nhất**, không cộng nối; hủy charge Heo, không charge lại | Băng miễn; boss thời gian ×0.5 |
| Đẩy / kéo | dịch `p` ngay (đẩy/kéo = **giảm** p, ra xa Doggo), kẹp 0..1 | Dơi, Băng miễn; boss ×0.5; Chicken lên quái có giáp ×0.5 (không nhân đôi giảm với boss) |
| Weaken | +x% sát thương nhận; một mức mạnh nhất; cùng mức làm mới 4 s; yếu hơn bị bỏ | không ai miễn |
| DoT (Mud) | một nguồn mạnh nhất; tick mỗi 1 s, bắt đầu 1 s sau hit, 4 tick; làm mới chỉ dời hạn, **không reset nhịp**; tick đúng lúc hết hạn vẫn tính (weaken hết cùng lúc vẫn áp cho tick đó) | không crit; vẫn trừ giáp; cá đang nhảy bỏ tick nhưng không kéo dài hạn |

Mức yếu hơn không được "xếp hàng" để tự quay lại. Tốc = gốc × hệ số quái × (enrage|charge) × slow; root/stun → 0.

### 5.2 Vũ khí mới

| Món | Bay | Kỹ năng (cấp 1/2/3/4) |
|---|---|---|
| Fish | arc 1 mục tiêu | **bỏ 100% giáp**; crit 15/20/25/30% |
| Banana | arc xuống chân mục tiêu → **bẫy** tại điểm rơi | bẫy sống 7 s, bán kính kích hoạt 0.09; quái **đất** đầu tiên giẫm: hit 8×M + root 1/1.2/1.4/1.6 s, bẫy biến mất; không hit lúc bay; Dơi không kích hoạt |
| Chicken | arc → vùng 0.12 | hit 8×M mỗi quái trong vùng, đẩy 0.04/0.05/0.06/0.07 p, stun 0.25 s |
| Kibble | 5/6/7/8 **hạt thẳng** chia đều quạt 30° quanh hướng mục tiêu, 1.4 u/s, tối đa 0.45 | mỗi hạt dừng ở quái hợp lệ **đầu tiên** (đất + bay), 6×M/hạt; crit/né tính từng hạt |
| Mud | arc 1 mục tiêu | hit 6×M → weaken 25/30/35/40% trong 4 s + DoT 4 tick × 2×M |
| Rope | arc 1 mục tiêu | hit 10×M → root 1.2/1.4/1.6/1.8 s + kéo lùi 0.03 p (boss ×0.5) |

Arc mất mục tiêu: Fish/Mud/Rope **không** tìm mục tiêu mới (rơi xuống điểm cuối, không hit); Chicken vẫn tác động vùng; Banana vẫn đặt bẫy (GD 6.2). Jar buff áp cả bẫy và DoT (snapshot lúc phóng).

### 5.3 Quái mới

| Quái | Luật đặc biệt |
|---|---|
| Gà (C) | chỉ nhanh (dữ liệu có sẵn) |
| Gấu mèo (Q) | lọt → −3 xu thưởng wave đó, thưởng ≥ 0 (RunFlow đếm Leak có cờ `StealsReward`) |
| Dơi (A) | bay: chỉ Frisbee/Kibble đánh được; miễn đẩy/kéo/bẫy |
| Rùa (T) | giáp 3, lọt 40 (dữ liệu có sẵn) |
| Heo (O) | lần đầu p ≥ 0.32 → charge tốc ×2.5 trong 1.5 s; root/stun hủy charge, không charge lại |
| Cá nhảy (F) | bộ đếm 3 s từ lúc sinh; nhảy 0.4 s, +0.05 p tuyến tính, **không nhận hit mới kể cả splash**, không bị chọn làm mục tiêu; đếm lại khi đáp; root/stun dừng bộ đếm; nhảy tới p = 1 vẫn lọt |
| Slime tím (P) | chết → 2 slime con tại p/lane của mẹ (HP round(0.3H), tốc 1.2, giáp 0, lọt 10, không tách tiếp); mẹ lọt thì không tách |
| Cục băng (I) | miễn slow/root/stun/đẩy/kéo; giáp 1 |
| Vua khỉ (K) | 1450 HP; mỗi mốc **60%** và **30%** HP gọi 2 khỉ (HP round(0.5H), tốc 1.1, né hit đầu, lọt 20) tại p/lane boss, mỗi mốc 1 lần; một hit vượt cả 2 mốc mà không giết → gọi 4; đòn kết liễu không gọi; giảm nửa CC; lọt 60 |

Quái sinh thêm có **id mới**, tính vào điều kiện hết wave, không thưởng xu, Bone vẫn hồi máu khi giết (trong cap 10). Dữ liệu: thêm 2 `EnemyDef` không xuất hiện trong lịch — `slime-child` (code `p`) và `monkey-summon` (code `m`) — đánh dấu `IsSummon` **[Claude]** (để test "12 quái" vẫn đúng 12 quái lịch).

### 5.4 Lõi sim — thay đổi chung

- `Time = tick × Dt` (bộ đếm int) thay cho cộng dồn.
- Pool enemy/projectile/trap đầy → `CombatSim.Overflowed = true` + event `Overflow`; test bảo đảm 5 wave GD không bao giờ tràn.
- `HitMask` theo id%64 giữ nguyên + test bảo đảm id mỗi wave < 64 với lịch GD (kể cả tách/gọi tối đa).
- Thứ tự một tick (GD 6.4): timer/spawn → đòn tới/bẫy/DoT theo id → chết + sinh thêm → di chuyển/nhảy + lọt → kết quả.

### 5.5 Hiển thị (thô)

Màu + chữ cho 9 quái mới; Dơi vẽ cao hơn bóng một chút; cá đang nhảy nảy lên; boss to ×1.6 + thanh HP lớn; bẫy = chấm vàng dưới đất; hạt Kibble = chấm nâu nhỏ; trạng thái = viền màu trên quái (xanh dương slow, vàng root/stun, tím weaken, nâu bùn DoT). Số nổi dùng lại cơ chế gộp. "−3 coins" hiện khi gấu mèo lọt.

### 5.6 Test

- Mỗi hiệu ứng: áp/làm mới/mạnh nhất/hết hạn/miễn nhiễm/boss nửa (bảng 5.1).
- Mỗi vũ khí mới: đúng số liệu theo cấp + hành vi mất mục tiêu.
- Mỗi quái mới: kỹ năng + tương tác (Heo bị root hủy charge; cá nhảy né splash; tách/gọi đệ; boss vượt 2 mốc gọi 4; đòn kết liễu không gọi; gấu mèo trừ thưởng không âm).
- Wave 1–5: số quái lịch 8/10/12/14/16; wave luôn kết thúc (không kẹt) với bag mạnh trong ≤ 120 s sim.
- 0 GC/tick vẫn giữ; determinism vẫn giữ; không tràn pool ở wave 5 kể cả tách/gọi tối đa.
- **Balance smoke (GD 8, chỉ báo cáo trừ khi ghi rõ):** một món cấp 1 đơn lẻ không thắng cả run (fail nếu thắng); bag "chỉ xuyên" (Frisbee + Bone) gặp khó trước boss (báo cáo HP/lọt); bag tham chiếu mạnh thắng đủ 5 wave (fail nếu thua — để chắc không có wave không thể qua).
- Bot chơi thử: mở rộng chạy 5 wave với bag dựng qua debug panel.

## 6. Để lại cho người thực thi

Tên class, cách chia file partial, màu cụ thể, bố cục bag tham chiếu cho balance smoke.

## 7. Tiêu chí xong M3a

Đủ 12 vũ khí + 12 quái + boss chạy đúng test; run 5 wave chơi được trong Editor và bằng bot; 0 GC + determinism xanh; ledger + Nhật ký; merge `main`.
