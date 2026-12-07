# M4b — Tutorial & Settings · Design

- **Ngày:** 2026-12-07
- **Nguồn:** prompt mục 10 (Reduce Motion, haptic), mục 11 ("Tutorial 3 bước tại chỗ: Water vào bag → chạm shop xem giá → Battle, có Skip"), roadmap M4.
- **Trạng thái:** người dùng giao chạy tự động, không hỏi. Mọi lựa chọn là **[Claude]**.

## 1. Mục đích
Người chơi lần đầu hiểu được vòng chơi trong 3 thao tác, không bị chặn; ai cũng chỉnh được âm lượng và tắt chuyển động mạnh. Cài đặt được nhớ giữa các lần mở game.

## 2. Goals / Non-goals / Anti-goals
**Goals**
1. **Tutorial 3 bước tại chỗ** (chỉ lần chơi đầu tiên, nhớ bằng PlayerPrefs):
   1. "Drag the Water Balloon into your backpack" — bàn tay chỉ từ Water ở stash tới ô trống bag. Xong khi bag có `water-balloon` (kể cả khi người chơi tự làm trước).
   2. "Tap a shop card to see what it does" — viền sáng quanh hàng shop. Xong khi panel chi tiết mở từ một thẻ shop.
   3. "Ready? Press Battle!" — viền sáng nút Battle. Xong khi bắt đầu Battle.
   Có nút **Skip** luôn hiện; Skip hoặc xong → không hiện lại. Tutorial không chặn thao tác nào (không overlay bắt chạm), chỉ là bong bóng chữ + chỉ dẫn.
2. **Màn cài đặt** (nút ⚙ trên HUD, cả Prepare và Battle; mở trong Battle thì tự Pause): Music −/+ (0–100%, bước 10%), SFX −/+, **Reduce Motion** bật/tắt, "Replay tutorial", Close. Áp dụng ngay, lưu PlayerPrefs.
3. `Juice.ReduceMotion`, `AudioPlayer.SfxVolume/MusicVolume` lấy từ cài đặt lúc khởi động. Mặc định: Music 30%, SFX 70%, Reduce Motion tắt (hoặc theo hệ thống nếu đọc được — không có API Unity chung → tắt).
4. Bot chơi thử chạy lại; FullRun theo tutorial, ShopRun bấm Skip.

**Non-goals:** haptic (Unity chỉ có `Handheld.Vibrate` ~400 ms, không có light/medium; cần plugin native → **hoãn sang M5 khi làm build**, không có toggle giả); ngôn ngữ; tài khoản.
**Anti-goals:** tutorial chặn/khóa người chơi; tutorial hiện lại mỗi run; cài đặt mất sau khi tắt game; mở cài đặt giữa trận mà trận vẫn chạy.

## 3. Approaches
| | Cách | Được | Mất |
|---|---|---|---|
| **A ✅** | Logic pure (`GameSettings`, `TutorialFlow` trong Core, test EditMode) + view mỏng + store PlayerPrefs | test được, đúng kiến trúc M1–M4a | thêm vài file |
| B | Tutorial dạng overlay khóa màn, từng bước bắt chạm đúng chỗ | dẫn dắt chặt | trái prompt ("tại chỗ", có Skip), dễ kẹt |
| C | Lưu cài đặt bằng file JSON | linh hoạt | thừa cho 4 giá trị |

## 4. Thiết kế
- `Core/Meta/GameSettings`: `MusicVolume`, `SfxVolume` (clamp 0–1, làm tròn bước 0.1), `ReduceMotion`, `TutorialDone`; `Load(ISettingsStore)`, `Save(ISettingsStore)`; `ISettingsStore { float GetFloat(key, def); void SetFloat; int GetInt; void SetInt; }`.
- `Core/Meta/TutorialFlow`: `enum TutorialStep { DragWater, OpenShopCard, PressBattle, Done }`; `Step`, `Notify(bagHasWater, shopDetailOpen, battleStarted)` tiến nhiều bước nếu điều kiện đã đúng, `Skip()`, sự kiện `Finished`.
- Presentation: `PlayerPrefsStore`, `SettingsPanel` (modal, dựng bằng code), `TutorialOverlay` (bong bóng chữ + bàn tay/viền nháy, nút Skip), HUD thêm nút ⚙. Bootstrap tải settings một lần, áp dụng, truyền cho RunScreen.

## 5. Test
EditMode: clamp/bước volume, round-trip qua store giả, mặc định; TutorialFlow theo thứ tự, nhảy bước khi điều kiện đã đúng, Skip → Done, không lùi. PlayMode: tutorial hiện ở run đầu và đi đủ 3 bước bằng thao tác thật; Skip ẩn và không hiện ở run sau; mở ⚙ trong Battle → Pause; đổi volume/Reduce Motion áp dụng ngay và còn sau khi load lại scene. Bot: 2 playtest + ảnh.

## 6. Tiêu chí xong
Mọi test xanh, ảnh tutorial/cài đặt nhìn ổn ở 1080×1920 và tablet, review độc lập, merge `main`.
