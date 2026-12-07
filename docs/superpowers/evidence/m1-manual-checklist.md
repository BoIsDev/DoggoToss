# M1 — Prepare screen checklist

Checked 2026-12-07 on Unity 6000.0.71f1 (macOS, batchmode). Kéo-thả được điều khiển bằng PlayMode test
`Assets/_Game/Tests/PlayMode/PrepareDragTests.cs`, dùng tọa độ màn hình thật trong `Prepare.unity`.
Ảnh chụp được render bằng `DoggoToss.Editor.PrepareCapture`.

| Kiểm tra | Kết quả | Bằng chứng |
|---|---|---|
| Bố cục khởi đầu: Bone (0,0) chừa ô khuyết L, Tennis (2,0), Water ở stash 0, 18 xu, HP 100/100 | ✅ | `m1-prepare-1080x1920.png`, `m1-prepare-1170x2532.png` |
| Không phần tử nào bị cắt ở 9:16 và 9:19.5 | ✅ | 2 ảnh trên |
| Kéo Water từ stash vào ô trống (kể cả hàng dưới cùng) | ✅ | `Drag_WaterFromStash_ToEmptyBagCell` |
| Kéo chồng lên món khác → bay về, state không đổi | ✅ | `Drag_OntoOtherItem_ReturnsAndKeepsState` |
| Thả Bone đúng chỗ cũ → không lỗi | ✅ | `Drag_BoneOntoOwnPosition_Stays` |
| Kéo vào Supplies → bán, xu tăng đúng (Tennis +4) | ✅ | `Drag_ToSupplies_Sells` |
| Kéo món cùng loại cùng cấp lên nhau → ghép Level 2 | ✅ | `Drag_SameItemOnto_Merges` |
| Kéo món trong bag vào ô stash trống | ✅ | `Drag_BagItem_IntoEmptyStashSlot` |
| Hủy giữa chừng (mất focus / pause / đổi kích thước) → không đổi gì | ✅ | `CancelMidDrag_ChangesNothing` |
| Ngón tay thứ hai bị bỏ qua khi đang kéo | ✅ | `SecondFinger_IsIgnoredWhileDragging` |
| Chạm mở/đóng panel chi tiết | ✅ | `Tap_OpensAndClosesDetail` |
| Biscuit cạnh Tennis → Tennis có viền vàng; panel ghi "Buffed: −20% cooldown"; L2 viền dày hơn | ✅ | `m1-prepare-buff-detail.png` |
| Preview màu xanh / đỏ / vàng khi đang kéo | ⚠️ đã có code, chưa nhìn tận mắt | cần thử tay trong Editor |
| Cảm giác kéo trên điện thoại thật (độ nổi 0.4 ô, ngón tay che) | ⏳ chưa thử | cần build Android/iOS |
