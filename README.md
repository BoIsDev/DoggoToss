# Doggo Toss

Game mobile dọc thể loại auto-battler xếp ba lô (Unity 6000.0.71f1, URP 2D).
Game Design: https://zoo-shoot-game-docs.vercel.app/gd.html

**Bắt đầu một phiên làm việc:** đọc `docs/DoggoToss_BuildPrompt.md` mục 0 (bảng trạng thái), spec và plan mới nhất
trong `docs/superpowers/`, rồi `git log -10`.

## Công cụ cho agent (mỗi máy cài 1 lần)
- Danh tính git **chỉ cho repo này** (không đổi global): `git config --local user.name "Nguyễn Quốc Bảo" && git config --local user.email baodev183@gmail.com`.
- Plugin Superpowers: `/plugin marketplace add obra/superpowers-marketplace` → `/plugin install superpowers@superpowers-marketplace`.
- CodeGraph (giảm token khi agent đọc code): `curl -fsSL https://raw.githubusercontent.com/colbymchenry/codegraph/main/install.sh | sh`, rồi `codegraph install`, rồi `codegraph init` trong thư mục này.

## Mở & chạy
- Mở thư mục này bằng Unity Hub (6000.0.71f1), mở `Assets/_Game/Scenes/Prepare.unity`, bấm Play: xếp đồ → **Battle** → Doggo tự ném → hết wave nhận xu → wave 2 → Victory/Defeat. Dev build: HUD có nút tốc độ 1×/2×/4×.
- Menu `DoggoToss/`: *Data/Rebuild v1 from GD* (sinh lại data asset), *Build Prepare Scene*, *Setup/Apply Project Settings*.

## Test (đóng Unity Editor trước)
Chạy được trên macOS và Windows (Git Bash). Script tự lấy phiên bản Unity trong `ProjectSettings/ProjectVersion.txt` và tìm nó trong thư mục Unity Hub mặc định; cài chỗ khác thì đặt `UNITY=/đường/dẫn/Unity`. Cổng 0 GC trong player: `PLATFORM=StandaloneOSX` (Mac) hoặc `PLATFORM=StandaloneWindows64` (Windows).
```bash
tools/run-tests.sh                      # EditMode: core, data, layout
PLATFORM=PlayMode tools/run-tests.sh    # PlayMode: kéo-thả trong Prepare.unity
PLATFORM=PlayMode tools/run-tests.sh DoggoToss.Tests.PlayMode.FullRunPlaytest   # bot: dựng bag qua UI, xem đủ 5 wave
PLATFORM=PlayMode tools/run-tests.sh DoggoToss.Tests.PlayMode.ShopRunPlaytest   # bot: chơi trọn run chỉ bằng shop
```
Bot chơi thử ghi ảnh + log vào `docs/superpowers/evidence/playtest/`.

## Cấu trúc
```
Assets/_Game/Scripts/Core/          C# thuần (không UnityEngine): Def, GdV1 (số liệu GD), inventory, combat sim, RunFlow
Assets/_Game/Scripts/Data/          ScriptableObject bọc Def (BalanceConfig_v1)
Assets/_Game/Scripts/Presentation/  màn Prepare uGUI (dựng UI bằng code), kéo-thả
Assets/_Game/Scripts/Editor/        project setup, data importer, scene builder, screenshot capture
Assets/_Game/Data/v1/               asset sinh từ GdV1 — không sửa tay, sửa GdV1.cs rồi Rebuild
Assets/_Game/Tests/                 EditMode + PlayMode
docs/superpowers/                   spec, plan, bằng chứng
```
