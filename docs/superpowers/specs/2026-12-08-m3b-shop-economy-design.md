# M3b — Shop & Economy · Design

- **Ngày:** 2026-12-08
- **Nguồn:** GD mục 5.1–5.2 (shop, reroll, pool, bảo đảm anti-air), 8 (mục tiêu cân bằng), 9.1–9.2 (xem trước wave, cảnh báo, giới thiệu mối đe dọa) — https://zoo-shoot-game-docs.vercel.app/gd.html
- **Trạng thái:** Claude tự quyết theo quy tắc prompt. Chỗ GD không nói đánh dấu **[Claude]**; số liệu trong `GdV1`.

---

## 1. Mục đích

Sau M3b, một run là **game thật hoàn chỉnh**: bắt đầu 18 xu → mua đồ ở shop → xếp/ghép → đánh → nhận thưởng → shop mới → … → 5 wave. Panel debug thôi là nguồn đồ chính (chỉ còn cho dev). Lần đầu kiểm được mục tiêu cân bằng GD 8 với kinh tế thật.

## 2. Goals / Non-goals / Anti-goals

**Goals**
1. Shop 3 thẻ, chỉ cấp 1, đúng GD 5.1: mua thành công → thẻ **SOLD** tới lần làm mới, món vào stash; thiếu xu / stash đầy / đã SOLD → **từ chối nguyên giao dịch, không trừ xu**; mua không tự ghép/trang bị.
2. Shop đầu tiên cố định **Tennis / Bone Biscuit / Frisbee**.
3. **Reroll** phí `2 + số lần đã đổi trong lượt chuẩn bị này` (2, 3, 4…), reset mỗi wave.
4. **Pool mở theo wave** (GD 5.2): chuẩn bị wave 1 = Tennis, Bone, Frisbee, Fish, Water, Banana, Biscuit; wave 2 thêm Chicken, Kibble, Rope; wave 3–5 thêm Mud, Jar. Mỗi thẻ chọn đều, độc lập, cho phép trùng.
5. **Seed shop tách seed combat** (crit không làm đổi hàng reroll sau).
6. **Bảo đảm anti-air:** khi mở shop chuẩn bị wave 3, nếu bag + stash chưa có Frisbee hoặc Kibble → thẻ thứ 3 là Frisbee (vẫn giá 10).
7. **Cảnh báo thiếu anti-air** cạnh nút Battle khi wave sắp tới có quái bay mà **bag** chưa có món đánh được bay; không chặn Battle, không popup.
8. **Xem trước wave + mối đe dọa mới** (GD 9.1–9.2): danh sách quái wave tới; lần đầu một loại quái xuất hiện trong run, hiện **một dòng giải thích** (né / bay / giáp / …).
9. **Tóm tắt wave vừa xong** trên màn Prepare: "+14 xu" (và "−3 gấu mèo" nếu có) — dùng số **thật** đã cộng (trả nợ M3a: không hiển thị phạt danh nghĩa).
10. Balance harness: bot mua đồ headless chạy nhiều seed để báo cáo mục tiêu GD 8 với kinh tế thật.
11. Bot chơi thử UI: mua bằng shop thật, chơi tới khi kết thúc run.

**Non-goals:** art/VFX/tutorial 3 bước (M4), bàn phím/screen reader (M4), lưu run giữa phiên (chưa có trong GD), meta/upgrade (GD loại trừ).

**Anti-goals:** mua lỗi vẫn trừ xu; hàng shop đổi khi chỉ vì crit khác; người chơi bị chặn Battle vì thiếu anti-air; shop chiếm chỗ làm ba lô bị che/cắt.

## 3. Ràng buộc

Kiến trúc như M1–M3a: logic shop pure C# trong Core, có test; UI chỉ gọi service. Màn dọc 1080×1920 → 9:19.5 và tablet 3:4 không chồng lấn (test layout như M2).

## 4. Approaches

Chỉ một cách hợp lý: `ShopService` (Core) gắn vào `RunFlow` (mở shop khi vào Prepare), `ShopView` (Presentation) gọi service. Cân nhắc và loại:
- *Mua bằng kéo thẻ vào ba lô* — tiện nhưng GD ghi "món vào stash", "mua không tự trang bị" → loại.
- *Shop ở màn riêng* — GD bố cục shop chung màn với ba lô/stash → loại.

## 5. Thiết kế

### 5.1 Dữ liệu (`GdV1` → `ShopDef`, asset như các Def khác)

`FirstShop = [tennis-ball, bone-biscuit, frisbee]`, `UnlockWave` cho từng món (1: tennis, bone, frisbee, fish, water, banana, biscuit; 2: chicken, kibble, rope; 3: mud, jar), `CardCount = 3`, `AntiAirGuaranteeWave = 3`, `AntiAirGuaranteeItem = frisbee`, `AntiAirGuaranteeSlot = 2` (thẻ thứ 3). `RerollBase = 2` đã có trong Economy. "Anti-air" = món có `Targets == GroundAndAir` (Frisbee, Kibble).

### 5.2 Core — `ShopService`

- `Open(int wave, bool firstShop)` khi vào Prepare của wave đó: reset `RerollCount = 0`, sinh 3 thẻ (shop đầu: FirstShop; còn lại: ngẫu nhiên đều từ pool `UnlockWave ≤ wave`), áp bảo đảm anti-air nếu `wave == 3` và bag+stash chưa có Frisbee/Kibble.
- `Buy(int card) → ShopResult { Ok, NotEnoughCoins, StashFull, AlreadySold }` — validate rồi mới trừ xu + `InventoryService.AddToStash`.
- `Reroll() → bool` — đủ xu thì trừ `RerollCost`, tăng `RerollCount`, sinh 3 thẻ mới (bỏ SOLD; **không** áp lại bảo đảm — GD chỉ bảo đảm "khi mở shop") **[Claude]**.
- RNG: `XorShift(runSeed ^ 0x5348_4F50)` riêng, chỉ shop dùng.
- `RunFlow`: tạo shop lúc tạo run (mở wave 1, firstShop), và sau mỗi WaveCleared chuyển Prepare → `Open(wave)`. `Inventory.AddToStash` (hiện "debug, không trừ xu") giữ nguyên; tiền do shop trừ.

### 5.3 Cảnh báo & xem trước

- `RunFlow.NeedsAntiAirWarning` = wave tới có quái `Flying` và bag không có món tấn công `GroundAndAir`.
- `RunFlow.NewThreats` = loại quái (không tính quái sinh thêm) lần đầu xuất hiện ở wave tới trong run này.
- Câu giải thích (Presentation, `EnemyHints`): M "dodges the first hit", A "flying — only Frisbee/Kibble hit it", T "armor 3 — Fish ignores armor", I "immune to slow/root/push", O "charges at mid-field", F "jumps — can't be hit mid-air", P "splits in two on death", Q "steals 3 coins if it gets through", C "fast", K "boss — calls monkeys at 60% and 30% HP", R "speeds up below half HP". **[Claude]** câu chữ tiếng Anh như nhãn gameplay GD.

### 5.4 Màn Prepare (thô)

```
┌──────────────────────────────┐
│ HP 100/100   Wave 2/5   🪙 23 │
│ Wave 1 cleared: +14           │  tóm tắt (ẩn ở wave 1)
│ ┌──────┐┌──────┐┌──────┐┌───┐│
│ │Tennis││Biscuit│Frisbee││ ↻ ││  3 thẻ + Reroll (gần vuông, hiện phí)
│ │  6   ││  7   ││ 10   ││ 2 ││
│ └──────┘└──────┘└──────┘└───┘│
│ Next: Blue ×4, Red ×3, Monkey ×3 │
│ New: Monkey — dodges the first hit │
│        [ ba lô 4×4 ]          │
│ [stash 5]                     │
│ [Supplies      ] [Battle ⚠]   │  ⚠ "No anti-air!" khi cần
└──────────────────────────────┘
```
- Chạm thẻ → panel chi tiết (như chạm món) + nút **Buy N** to; mua xong thẻ hiện SOLD. Thẻ không đủ xu: giá đỏ. Chạm Buy khi lỗi → lắc nhẹ thẻ + lý do ngắn tại chỗ ("Not enough coins" / "Stash full"), không toast.
- Panel debug **[Claude]**: thu gọn sau nút "DEV" ở HUD (chỉ dev build), mặc định đóng — nhường chỗ cho shop.
- Layout: `LayoutMath.Compute` thêm hàng shop (cao ~ 1 thẻ vuông nhỏ + giá), tóm tắt, mối đe dọa; vẫn chừa chỗ không chồng lấn, ô ba lô tự thu nhỏ khi màn thấp.

### 5.5 Balance harness (EditMode, headless)

Bot mua đồ "hợp lý" **[Claude]**: mỗi Prepare mua thẻ ưu tiên (anti-air nếu wave tới có bay và bag thiếu; ghép được với món đang có; món tấn công rẻ nhất đặt vừa), đặt vào ô trống đầu tiên vừa, ghép khi được, reroll tối đa 1 lần nếu còn ≥ 12 xu sau reroll. Chạy 20 seed, báo cáo tỉ lệ thắng, HP mỗi wave. Kiểm (fail nếu sai):
- Không mua gì (starter): thắng 0/20 (GD: "thiếu sức ở đợt 2").
- Bot hợp lý: thắng ≥ 1/20 (GD: "mua hợp lý có thể thắng").
- Tiền mặt tổng trước wave 5 = 86 xu khi không reroll/không gấu mèo (ví dụ GD 5.1).

### 5.6 Test

Shop: shop đầu cố định; pool theo wave (không bao giờ ra Mud/Jar trước wave 3, Chicken/Kibble/Rope trước wave 2); cho phép trùng; mua thành công/thiếu xu/stash đầy/SOLD (không trừ xu khi lỗi); reroll 2→3→4, reset khi sang wave, thiếu xu không đổi; seed shop độc lập seed combat (cùng runSeed, khác kết quả crit → hàng như nhau); bảo đảm anti-air đúng điều kiện (có Frisbee/Kibble ở stash cũng tính là có); cảnh báo anti-air chỉ xét bag; NewThreats đúng thứ tự wave; tóm tắt dùng thưởng thật. Layout: shop/preview/tóm tắt không chồng ba lô ở 5 kích thước màn. PlayMode: mua bằng chạm thẻ + Buy, SOLD, reroll, cảnh báo xuất hiện/biến mất khi đặt Kibble vào bag. Bot chơi thử: chỉ dùng shop (không debug panel, không nâng HP), chơi tới hết run, chụp ảnh.

## 6. Để lại cho người thực thi

Tên class, chính sách chi tiết của bot mua (giữ đơn giản, deterministic), màu/cỡ chữ thẻ.

## 7. Tiêu chí xong M3b

Run hoàn chỉnh chơi được chỉ bằng shop; mọi test xanh; balance harness báo cáo + 3 kiểm GD 8 đạt (hoặc ghi rõ là phát hiện cân bằng, không tự sửa số GD); bot UI chơi hết run; ledger + Nhật ký; merge `main`.
