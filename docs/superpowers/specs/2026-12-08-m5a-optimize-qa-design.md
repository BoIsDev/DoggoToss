# M5a — Optimize & QA (no device) · Design

- **Ngày:** 2026-12-08
- **Nguồn:** prompt §11 (hiệu năng), §13 (checklist GD 10.1), roadmap M5. Người dùng chọn cách A: M5a làm trọn trên máy này; M5b (máy thật, haptic native, FPS thật, iOS bằng Xcode) để sau.
- **Trạng thái:** đã duyệt hướng; chi tiết **[Claude]**.

## 1. Mục đích
Mọi thứ kiểm được mà không cần điện thoại đều xong và có bằng chứng: 0 B GC/frame trong trận (cả phần hiển thị), cấu hình build mobile đúng prompt, atlas + nén, file APK build được (dev + release), project Xcode xuất được, báo cáo cân bằng 30 seed, checklist 10.1 thành bảng test.

## 2. Goals / Non-goals / Anti-goals
**Goals**
1. **0 B GC/frame trong Battle** đo bằng PlayMode test (wave đông quái, 4×, nhiều hit/crit/đạn/hạt/số sát thương) — phần hiển thị không cấp phát mỗi frame. Số sát thương dùng chuỗi cache.
2. **Texture**: silhouette chớp trắng tạo sẵn lúc import (không còn texture đọc được/không nén); **Sprite Atlas** theo nhóm (Items, Enemies, Doggo, Gui; Map để riêng — ảnh nền một tấm, ground cần wrap Repeat); không mipmap; Android ASTC.
3. **Build config** (prompt §11): IL2CPP, ARM64, Managed Stripping Medium, `Application.targetFrameRate = 60`, app id `com.boisdev.doggotoss`, portrait.
4. **Build tool** batch: `BuildTool.AndroidDev` (development + profiler), `BuildTool.AndroidRelease`, `BuildTool.ExportIos` (project Xcode). Output `Builds/` (gitignore). Chạy thật, ghi kích thước APK.
5. **Báo cáo cân bằng 30 seed** (headless, kinh tế thật, bot mua hợp lý + không mua) ghi vào `docs/superpowers/evidence/m5-balance-report.md`; kiểm lại mục tiêu GD 8.
6. **Checklist 10.1**: bảng từng dòng → test chứng minh; dòng nào chưa có test thì viết test.
7. Báo cáo hiệu năng tham khảo trong Editor (ms/frame sim+view, wave 5) — không phải cổng.

**Non-goals (M5b)**: rung native, đo FPS trên máy thật, build iOS bằng Xcode/ký app, store.
**Anti-goals**: đổi gameplay/cân bằng; tối ưu làm sai hình ảnh; test GC "xanh giả" (đo phải bắt được cấp phát thật).

## 3. Approaches
| | Cách | Được | Mất |
|---|---|---|---|
| **A ✅** | Cổng 0-GC bằng `Recorder("GC.Alloc")` theo frame + sửa từng nguồn; atlas V2 + importer; build bằng batchmode | đo thật trong Editor, chạy lại được | Editor ≠ máy thật (để M5b) |
| B | Chỉ profiler thủ công | nhanh | không có cổng, dễ hồi quy |

## 4. Tiêu chí xong
Test 0-GC xanh (đã thấy đỏ trước khi sửa); APK dev + release build được; project Xcode xuất được; báo cáo cân bằng + checklist commit; review độc lập; merge `main`.
