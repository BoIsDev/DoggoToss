# Prompt ảnh nền cho Google Flow (M50)

Cùng nét vẽ với `home-bg`, `map-trail`, `meadow-map` hiện có: cartoon 2D, nét viền nâu mềm, màu pastel bão hoà nhẹ, mây kem, cỏ xanh tươi.
Mỗi chủ đề có 2 ảnh:
- **Bản đồ:** 1 trang = 5 level, có con đường mòn chữ S.
- **Sân đánh:** dùng cho battle, để trống ở giữa cho quái đi.

Quy ước chung:
- Khổ dọc 9:16, xuất 1080×1920 trở lên.
- Không chữ, không logo, không nhân vật, không con vật.

## Đoạn style dùng chung (dán vào đầu mỗi prompt)

```
Cute premium casual mobile game background, 2D cartoon illustration, soft rounded shapes, thick warm-brown outlines,
gently saturated pastel colours, clean flat shading with a soft gradient sky, cream fluffy clouds, readable and uncluttered,
same art style as a cozy dog-themed tower-defence game. Vertical 9:16 portrait, 1080x1920. No text, no letters, no logo,
no characters, no animals, no UI, no watermark.
```

## 1. Đồng cỏ nắng (level 1–5)

**Bản đồ**
```
[style] A sunny meadow seen from slightly above: a wide sandy dirt trail winds in a big S-curve from the bottom of the
image to the top, with five flat open clearings along it (spaced evenly) where level markers will sit. Daisies, round
bushes, a wooden fence and a few bones in the grass at the edges, rolling green hills and a blue sky at the top.
Keep the trail and its clearings empty and the middle third calm.
```
**Sân đánh**
```
[style] A flat sunny grass field for a battle, viewed from a low three-quarter angle: blue sky with clouds in the top 30%,
distant green hills on the horizon, then a wide open lawn that fills the lower 70% with very little detail so enemies
read clearly. Small daisies and tufts only along the far left and right edges. Even lighting, no shadows across the
middle, no path.
```

## 2. Rừng chạng vạng — dơi (level 6–10)

**Bản đồ**
```
[style] A twilight forest clearing: purple-orange dusk sky with a big soft moon and first stars at the top, tall cute
round pine trees framing both sides, glowing fireflies and mushrooms, a mossy dirt trail winding in an S-curve from
bottom to top with five open clearings along it. Friendly, not scary. Keep the trail and clearings empty.
```
**Sân đánh**
```
[style] A dusk forest meadow for a battle: violet-peach sky with a soft moon in the top 30%, silhouettes of round trees
on the horizon, a wide open mossy lawn filling the lower 70%, plain and readable, a few glowing mushrooms and fireflies
only at the far edges. Friendly cozy evening mood, not dark: the ground stays light enough for small sprites to read.
```

## 3. Bờ hồ băng — cá, đá băng, slime (level 11–15)

**Bản đồ**
```
[style] A cheerful lakeside in early winter: a sparkling blue lake with a few ice floes on one side, pebbly sand and
light snow patches on the grass, cattails and smooth round rocks, a sandy trail winding in an S-curve from bottom to
top with five open clearings along it. Pale blue sky with clouds. Keep the trail and clearings empty.
```
**Sân đánh**
```
[style] A lakeside battle field: pale blue sky in the top 30%, a calm lake and soft snowy hills on the horizon, a wide
open area of short grass mixed with light snow filling the lower 70%, smooth and plain so enemies read clearly. A few
pebbles, cattails and tiny ice chunks only along the far edges.
```

## 4. Núi đá của Vua Gorilla (level 16–20)

**Bản đồ**
```
[style] A warm jungle-mountain path leading to a stone gorilla-king fortress far away at the top (simple rounded stone
gate with a golden crown carving, no characters), big tropical leaves and vines framing both sides, warm golden sunset
sky, a stone-paved trail winding in an S-curve from bottom to top with five open clearings along it. Epic but cute.
Keep the trail and clearings empty.
```
**Sân đánh**
```
[style] A jungle plateau battle field: golden sunset sky in the top 30%, a distant stone fortress gate with a crown
carving on the horizon, a wide open flat earth-and-grass ground filling the lower 70%, plain and readable, tropical
leaves and a few stones only along the far edges. Warm, final-level feeling, still bright.
```

## 5. Sân đánh kiểu "đường chạy ngang" (M51, theo ảnh tham khảo của bạn)

Bố cục nhìn ngang, mặt đất phẳng như một làn đường để quái đi từ phải sang trái tiến về phía chú chó. Mép cỏ răng cưa chia sân với phần đất bên dưới, chỗ đặt balo. Tỉ lệ khớp với màn trận 1080×1920: trời ~0–23%, cỏ ~23–52% (quái đi ở đây), đất ~52–100% (sau balo).

```
Vertical 9:16 mobile game battle background, 1080x1920, flat side-view (camera at ground level, no perspective, no vanishing point).
Top 23%: bright clear cartoon sky, soft light-blue with a few simple puffy white clouds, a thin row of distant low green hills right on the horizon line.
Middle band from 23% to 52% of the height: a wide, perfectly flat, even lime-green grass field seen from the side, like a running lane stretching left to right. Keep it almost empty: only a few tiny pebbles and small grass tufts near its bottom edge, nothing tall, so characters walking across it from right to left read clearly.
At 52% height: a bold wavy, jagged grass edge with a thick dark outline, cutting into the soil like a cross-section of the ground.
Bottom 48%: warm orange-brown soil cross-section with a few soft horizontal darker earth stripes and tiny buried stones, smooth and calm (a game UI panel will sit on top of it).
Style: cute premium casual 2D cartoon, flat colours, thick clean dark outlines, simple shapes, high contrast between the green lane and the brown soil.
Empty scenery only: no characters, no animals, no weapons, no text, no UI, no logos.
```

Đổi theme (thay câu về trời và cỏ, giữ nguyên bố cục):
- Rừng chạng vạng (L6–10): `purple-orange dusk sky with a pale moon, dark pine silhouettes on the horizon; dusky teal-green grass lane; dark brown soil`
- Bờ hồ băng (L11–15): `pale icy-blue sky, snowy far hills; frosty mint grass lane with a few snow patches; blue-grey frozen soil with ice crystals`
- Núi đá Vua Gorilla (L16–20): `warm sunset sky, jungle cliffs and a stone temple silhouette far away; deep jungle-green grass lane; reddish rocky soil`

## Mẹo khi tạo

- Chạy mỗi prompt 4 biến thể, chọn ảnh có con đường và các khoảng trống rõ nhất.
- Nếu Flow vẽ nhân vật hoặc chữ vào, thêm vào cuối prompt: `Empty scenery only.`
- Ảnh sân đánh: phần đất ở giữa càng trơn càng tốt, vì quái, đồ ném và số sát thương đều nằm ở đó.
- Gửi ảnh đã chọn cho Claude. Claude sẽ cắt, chỉnh màu cho khớp và gắn vào bản đồ theo trang, sân đánh theo level.
