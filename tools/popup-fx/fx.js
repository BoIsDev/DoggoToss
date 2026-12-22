// DoggoToss popup effects gallery (v2). Part A: one open, one close and one backdrop shared by every popup.
// Part B: each of the game's 8 popups picks its own inside effects. Ids are what Claude ports to Unity (Feel/PopIn.cs …).
"use strict";
const $ = (s, r = document) => r.querySelector(s);
const $$ = (s, r = document) => [...r.querySelectorAll(s)];
let SLOW = 1, KIND = "victory";
const STORE = "doggo-popup-fx-v2";
let picks = Object.assign({ open: "o-spring", close: null, dim: "d-fade", pop: {} }, JSON.parse(localStorage.getItem(STORE) || "{}"));

const css = (id) => (c) => c.add(c.inner, id);
const persp = (id) => (c) => { c.add(c.popup, "persp"); c.add(c.inner, id); };
const each = (els, cls, gap, d0 = 380) => (c) => els(c).forEach((e, i) => { e.style.opacity = 0; c.at(d0 + i * gap, () => { e.style.opacity = ""; c.add(e, cls); }); });
const ring = (c) => { const p = document.createElement("i"); p.className = "pulse"; c.primary.append(p); };

// ---------- shared (part A) ----------
const SHARED = [
  { id: "open", name: "Mở popup", desc: "Cách mọi popup xuất hiện. Hiện game dùng \"Bật nảy\"." },
  { id: "close", name: "Đóng popup", desc: "Cách mọi popup biến mất khi bấm nút. Hiện game tắt ngay, không có hiệu ứng." },
  { id: "dim", name: "Nền tối phía sau", desc: "Lớp phủ che màn chơi khi popup mở." },
];
const FX = [
  { id: "o-spring", cat: "open", name: "Bật nảy (đang dùng)", desc: "Từ 85% bật lên 100%, nhanh và gọn.", run: css("o-spring"), current: true },
  { id: "o-bigpop", cat: "open", name: "Bật mạnh", desc: "Từ nhỏ xíu phóng to quá đà rồi nảy lại. Vui, nhiều năng lượng.", run: css("o-bigpop") },
  { id: "o-drop", cat: "open", name: "Rơi từ trên xuống", desc: "Rơi xuống, nảy 2 lần như đồ gỗ đặt mạnh xuống bàn.", run: css("o-drop") },
  { id: "o-rise", cat: "open", name: "Trồi từ dưới lên", desc: "Phóng lên từ đáy màn hình, vượt quá rồi dừng.", run: css("o-rise") },
  { id: "o-jelly", cat: "open", name: "Thạch rung", desc: "Bẹp ngang, dài dọc rồi lắc lư như slime.", run: css("o-jelly") },
  { id: "o-swing", cat: "open", name: "Bảng gỗ treo đung đưa", desc: "Như biển gỗ treo dây rơi xuống, lắc qua lại rồi đứng yên.", run: css("o-swing") },
  { id: "o-stamp", cat: "open", name: "Đóng dấu chân chó", desc: "Đập mạnh xuống, màn hình rung, để lại dấu chân chó mờ.", run: (c) => { c.add(c.inner, "o-stamp"); c.add(c.phone, "shake"); c.at(300, () => pawPrints(c, 4)); } },
  { id: "o-flipy", cat: "open", name: "Lật thẻ", desc: "Lật từ cạnh như lật một lá bài.", run: persp("o-flipy") },
  { id: "o-lid", cat: "open", name: "Nắp hộp đồ chơi", desc: "Bật từ dưới lên như mở nắp hộp đồ chơi.", run: persp("o-lid") },
  { id: "o-pancake", cat: "open", name: "Lật bánh", desc: "Úp từ trên xuống có chiều sâu, rồi nảy nhẹ.", run: persp("o-pancake") },
  { id: "o-unroll", cat: "open", name: "Cuộn giấy mở ra", desc: "Hiện dần từ trên xuống như mở cuộn giấy.", run: css("o-unroll") },
  { id: "o-fold", cat: "open", name: "Mở gấp", desc: "Một vạch ngang dãn ra, rồi bung theo chiều dọc.", run: css("o-fold") },
  { id: "o-twist", cat: "open", name: "Xoáy vào", desc: "Xoay vòng từ nhỏ ra lớn.", run: css("o-twist") },
  { id: "o-whip", cat: "open", name: "Quất ngang", desc: "Lao từ trái sang, nghiêng như có gió rồi bật thẳng lại.", run: css("o-whip") },
  { id: "o-wobble", cat: "open", name: "Lắc lư cao su", desc: "Phóng to rồi lắc trái phải như đồ chơi cao su.", run: css("o-wobble") },
  { id: "o-fromtap", cat: "open", name: "Phóng ra từ nút bấm", desc: "Mọc ra từ chỗ người chơi vừa bấm (góc dưới phải).", run: css("o-fromtap") },
  { id: "o-iris", cat: "open", name: "Vòng tròn mở", desc: "Hiện ra từ một vòng tròn lan rộng ở giữa.", run: css("o-iris") },
  { id: "o-blur", cat: "open", name: "Hiện mờ dần", desc: "Từ mờ nhòe thành rõ, nhẹ nhàng, êm.", run: css("o-blur") },
  { id: "o-ball", cat: "open", name: "Quả bóng nảy", desc: "Rơi như quả bóng tennis: nảy 3 lần, bẹp khi chạm đất.", run: css("o-ball") },
  { id: "o-heart", cat: "open", name: "Nhịp tim", desc: "Đập 2 nhịp như tim đập, dễ thương.", run: css("o-heart") },
  { id: "o-tilt", cat: "open", name: "Rơi nghiêng", desc: "Rơi xuống nghiêng một góc, chạm rồi lắc về thẳng.", run: css("o-tilt") },
  { id: "o-zigzag", cat: "open", name: "Bay zig-zag", desc: "Bay vòng vèo vào như bị ném (giống ném đồ chơi trong game).", run: css("o-zigzag") },

  { id: "c-shrink", cat: "close", name: "Thu nhỏ", desc: "Phồng nhẹ rồi thu nhỏ biến mất. Nhanh, an toàn.", run: css("c-shrink") },
  { id: "c-poof", cat: "close", name: "Bụp thành khói", desc: "Phồng sáng lên rồi bụp, tỏa khói trắng.", run: (c) => { c.add(c.inner, "c-poof"); c.at(180, () => puffs(c)); } },
  { id: "c-fall", cat: "close", name: "Rớt khỏi màn hình", desc: "Một góc tuột ra, rơi nghiêng xuống dưới.", run: css("c-fall") },
  { id: "c-down", cat: "close", name: "Trượt xuống", desc: "Lấy đà lên một chút rồi trượt nhanh xuống.", run: css("c-down") },
  { id: "c-up", cat: "close", name: "Bay lên", desc: "Lấy đà xuống rồi bay vụt lên trên.", run: css("c-up") },
  { id: "c-swing", cat: "close", name: "Kéo dây lên", desc: "Biển gỗ bị kéo dây lên trên, lắc nhẹ.", run: css("c-swing") },
  { id: "c-flip", cat: "close", name: "Lật đi", desc: "Lật nghiêng như lá bài rồi mất.", run: persp("c-flip") },
  { id: "c-fold", cat: "close", name: "Gấp lại", desc: "Ép dẹt thành một vạch rồi biến mất.", run: css("c-fold") },
  { id: "c-twist", cat: "close", name: "Xoáy đi", desc: "Xoay vòng thu nhỏ.", run: css("c-twist") },
  { id: "c-whip", cat: "close", name: "Quất sang phải", desc: "Lấy đà sang trái rồi vụt sang phải.", run: css("c-whip") },
  { id: "c-blur", cat: "close", name: "Mờ tan", desc: "Nhòe dần rồi tan biến, êm nhẹ.", run: css("c-blur") },
  { id: "c-suck", cat: "close", name: "Hút về nút", desc: "Bị hút về góc nơi nút mở popup.", run: css("c-suck") },

  { id: "d-fade", cat: "dim", name: "Tối dần (đang dùng)", desc: "Lớp tối hiện dần.", run: (c) => c.add(c.dim, "d-fade"), current: true },
  { id: "d-blur", cat: "dim", name: "Làm mờ phía sau", desc: "Màn chơi phía sau bị làm mờ, popup nổi bật hơn.", run: (c) => c.add(c.dim, "d-blur") },
  { id: "d-vignette", cat: "dim", name: "Tối viền", desc: "Giữa sáng, bốn góc tối: như đèn chiếu vào popup.", run: (c) => c.add(c.dim, "d-vignette") },
  { id: "d-paws", cat: "dim", name: "Họa tiết chân chó trôi", desc: "Nền nâu có dấu chân chó trôi chậm chéo.", run: (c) => c.add(c.dim, "d-paws") },
  { id: "d-warm", cat: "dim", name: "Ấm áp", desc: "Lớp phủ nâu cam ấm, hợp tông gỗ của game.", run: (c) => c.add(c.dim, "d-warm") },
  { id: "d-wipe", cat: "dim", name: "Quét ngang", desc: "Lớp tối quét từ trái sang phải.", run: (c) => c.add(c.dim, "d-wipe") },
  { id: "d-circle", cat: "dim", name: "Lan tròn", desc: "Lớp tối lan ra từ giữa thành vòng tròn.", run: (c) => c.add(c.dim, "d-circle") },
];

// ---------- own effects (part B) ----------
const OWN = {
  // stars & rewards
  "i-starpop": { g: "Sao", name: "Sao nổ từng ngôi", desc: "Từng sao bật ra kèm tia lấp lánh.", run: (c) => stars(c, "st-pop", true) },
  "i-starfly": { g: "Sao", name: "Sao bay vào", desc: "Sao xoay vòng bay từ ngoài vào.", run: (c) => stars(c, "st-fly", true) },
  "i-starslam": { g: "Sao", name: "Sao đập mạnh", desc: "Sao to đập xuống, rung nhẹ, vòng sáng lan ra.", run: (c) => stars(c, "st-slam", true, true) },
  "i-starglow": { g: "Sao", name: "Sao tỏa sáng", desc: "Sao phát sáng nhấp nháy liên tục.", run: (c) => c.stars.forEach((s) => c.add(s, "h-glow")) },
  "i-count": { g: "Thưởng", name: "Đếm xu tăng dần", desc: "Số chạy từ 0 lên, mỗi bước nảy nhẹ.", run: (c) => countUp(c) },
  "i-coinfly": { g: "Thưởng", name: "Xu bay về ví", desc: "Xu bay lên ví góc trên, số trong ví tăng.", run: (c) => coinFly(c) },
  "i-cascade": { g: "Nội dung", name: "Từng dòng trượt vào", desc: "Các dòng nội dung trượt vào lần lượt.", run: each((c) => $$(".in", c.phone), "rw-in", 170) },
  "i-confetti": { g: "Không khí", name: "Pháo giấy", desc: "Pháo giấy màu rơi khắp màn hình.", run: (c) => confetti(c) },
  "i-rays": { g: "Không khí", name: "Tia nắng xoay phía sau", desc: "Tia sáng vàng xoay sau popup.", run: (c) => { const r = pt(c.fxback, "ray"); r.style.top = c.pos.hdr.cy + "px"; } },
  "i-sparkle": { g: "Không khí", name: "Lấp lánh quanh khung", desc: "Ngôi sao nhỏ chớp tắt quanh popup.", run: (c) => sparkles(c) },
  "i-flash": { g: "Không khí", name: "Chớp sáng + vòng sóng", desc: "Chớp trắng nhẹ lúc mở và một vòng sáng lan ra.", run: (c) => { pt(c.fx, "flash"); const r = pt(c.fx, "ring"); r.style.top = c.pos.pop.cy + "px"; } },
  // header
  "h-bob": { g: "Tiêu đề", name: "Tiêu đề nhún nhảy", desc: "Nhún nhẹ liên tục, như chú chó đang vui.", run: (c) => c.add(c.hdr, "h-bob") },
  "h-unfurl": { g: "Tiêu đề", name: "Tiêu đề bung ra", desc: "Dãn ra từ giữa sang hai bên.", run: (c) => c.add(c.hdr, "h-unfurl") },
  "h-drop": { g: "Tiêu đề", name: "Tiêu đề rơi xuống", desc: "Rơi từ trên xuống, nảy trên thân popup.", run: (c) => c.add(c.hdr, "h-drop") },
  "h-squash": { g: "Tiêu đề", name: "Tiêu đề bật lên", desc: "Mọc lên từ thân popup, bẹp rồi nảy.", run: (c) => c.add(c.hdr, "h-squash") },
  "h-glow": { g: "Tiêu đề", name: "Tiêu đề tỏa sáng", desc: "Viền vàng phát sáng nhấp nháy.", run: (c) => c.add(c.hdr, "h-glow") },
  "q-swing": { g: "Tiêu đề", name: "Biển gỗ đung đưa nhẹ", desc: "Tấm biển tiêu đề lắc nhẹ liên tục như treo dây.", run: (c) => c.add(c.hdr, "q-swing") },
  // buttons
  "b-breathe": { g: "Nút", name: "Nút thở", desc: "Nút chính phồng xẹp nhẹ liên tục.", run: (c) => c.add(c.primary, "b-breathe") },
  "b-shine": { g: "Nút", name: "Vệt sáng lướt", desc: "Vệt sáng chạy ngang nút chính mỗi 1,6 giây.", run: (c) => c.add(c.primary, "shine") },
  "b-wiggle": { g: "Nút", name: "Nút lắc gọi", desc: "Cứ vài giây nút lắc một cái như gọi bấm.", run: (c) => c.add(c.primary, "b-wiggle") },
  "b-bounce": { g: "Nút", name: "Nút nhảy", desc: "Nút nảy lên như quả bóng rồi nghỉ.", run: (c) => c.add(c.primary, "b-bounce") },
  "b-pulse": { g: "Nút", name: "Vòng sáng tỏa", desc: "Vòng sáng vàng tỏa ra từ nút chính.", run: ring },
  "b-pop": { g: "Nút", name: "Nút bật ra lần lượt", desc: "Các nút bật ra lần lượt sau khi popup mở.", run: each((c) => c.btns, "b-pop", 160, 450) },
  "x-spin": { g: "Nút", name: "Nút ✕ xoay vào", desc: "Nút đóng xoay vòng xuất hiện sau cùng.", run: (c) => c.add($(".x", c.phone), "x-spin") },
  // defeat
  "m-droop": { g: "Cảm xúc", name: "Tiêu đề rũ xuống", desc: "Header tụt xuống và nghiêng buồn.", run: (c) => c.add(c.hdr, "h-droop") },
  "m-grey": { g: "Cảm xúc", name: "Nhạt màu rồi hồi lại", desc: "Header xám rồi màu quay lại: \"chưa hết hy vọng\".", run: (c) => c.add(c.hdr, "h-grey") },
  "m-shake": { g: "Cảm xúc", name: "Rung lắc", desc: "Popup rung như bị đánh trúng.", run: (c) => c.add(c.phone, "d-shake") },
  "m-tears": { g: "Cảm xúc", name: "Giọt nước mắt", desc: "Nước mắt rơi từ mắt chú chó.", run: (c) => tears(c) },
  "m-rain": { g: "Cảm xúc", name: "Mây mưa phía sau", desc: "Đám mây xám và mưa lất phất.", run: (c) => { pt(c.fxback, "cloud"); for (let i = 0; i < 26; i++) { const r = pt(c.fxback, "rain"); r.style.left = Math.random() * 100 + "%"; r.style.top = "0"; r.style.setProperty("--d", -Math.random() * .7 + "s"); } } },
  "m-cold": { g: "Cảm xúc", name: "Nền lạnh xanh tím", desc: "Riêng popup thua: nền tối chuyển tông xanh tím buồn.", run: (c) => c.add(c.dim, "d-cold") },
  "rv-glow": { g: "Hồi sinh (QC)", name: "Nút xem QC tỏa sáng", desc: "Nút \"xem quảng cáo hồi sinh\" phát sáng và phồng nhẹ.", run: (c) => c.add($(".rv", c.phone), "rv-glow") },
  "rv-shine": { g: "Hồi sinh (QC)", name: "Vệt sáng trên nút QC", desc: "Vệt sáng lướt qua nút xem quảng cáo.", run: (c) => c.add($(".rv", c.phone), "shine") },
  "rv-timer": { g: "Hồi sinh (QC)", name: "Đếm ngược 5 giây", desc: "Vòng đếm 5→1 trên nút: tạo cảm giác \"nhanh lên\".", run: (c) => { const rv = $(".rv", c.phone), d = document.createElement("i"); d.className = "cd"; rv.append(d); for (let k = 0; k < 5; k++) c.at(400 + k * 1000, () => { d.textContent = 5 - k; c.add(d, "n-bump"); }); } },
  // win set
  "m-win": { g: "Bộ gợi ý", name: "Trọn bộ ăn mừng", desc: "Tia nắng + sao nổ + pháo giấy + xu bay + nút thở.", run: (c) => { pt(c.fxback, "ray").style.top = c.pos.hdr.cy + "px"; stars(c, "st-pop", true); c.at(900, () => confetti(c)); c.at(1300, () => coinFly(c)); c.add(c.primary, "b-breathe"); c.add(c.hdr, "h-bob"); } },
  // settings
  "s-toggle": { g: "Nội dung", name: "Công tắc bật lần lượt", desc: "Các công tắc lật vào chỗ lần lượt.", run: each((c) => $$(".tg", c.phone), "s-toggle", 140, 420) },
  // kit
  "k-deal": { g: "Thẻ bộ đồ", name: "Chia thẻ", desc: "3 thẻ bộ đồ được chia ra lần lượt như chia bài.", run: each((c) => $$(".kc", c.phone), "k-deal", 160) },
  "k-flip": { g: "Thẻ bộ đồ", name: "Lật thẻ", desc: "3 thẻ lật ngửa lần lượt.", run: each((c) => $$(".kc", c.phone), "k-flip", 200) },
  "k-bob": { g: "Thẻ bộ đồ", name: "Thẻ lơ lửng", desc: "Thẻ trôi lên xuống lệch nhịp, mời chạm chọn.", run: (c) => $$(".kc", c.phone).forEach((k, i) => { k.style.animationDelay = i * .3 + "s"; c.add(k, "k-bob"); }) },
  "k-shine": { g: "Thẻ bộ đồ", name: "Vệt sáng trên thẻ", desc: "Vệt sáng lướt qua từng thẻ.", run: (c) => $$(".kc", c.phone).forEach((k) => c.add(k, "shine")) },
  // wave
  "w-slots": { g: "Quái", name: "Ô quái bật ra lần lượt", desc: "Từng ô quái của wave bật ra theo thứ tự.", run: each((c) => $$(".slot", c.phone), "w-pop", 150) },
  "w-hop": { g: "Quái", name: "Quái nhún nhảy", desc: "Quái trong ô nhún nhảy liên tục, lệch nhịp.", run: (c) => $$(".slot img.e", c.phone).forEach((e, i) => { e.style.animationDelay = i * .17 + "s"; c.add(e, "w-hop"); }) },
  "w-new": { g: "Quái", name: "Đóng dấu NEW", desc: "Nhãn NEW đập xuống quái mới.", run: (c) => { const t = $(".tag", c.phone); t.style.opacity = 0; c.at(1000, () => { t.style.opacity = ""; c.add(t, "w-new"); c.add(c.phone, "shake"); }); } },
  "w-dog": { g: "Quái", name: "Chó ló ra", desc: "Chú chó nhỏ ló ra từ góc trái.", run: (c) => c.add($(".dog", c.phone), "w-dog") },
  "w-blink": { g: "Nội dung", name: "\"Chạm để tiếp tục\" nhấp nháy", desc: "Dòng chữ hướng dẫn mờ tỏ liên tục.", run: (c) => c.add($(".tap", c.phone), "w-blink") },
  // item / monster
  "it-spin": { g: "Hình", name: "Hình xoay vào", desc: "Hình món đồ xoay vòng xuất hiện.", run: (c) => c.add($(".icon img, .mon img", c.phone), "it-spin") },
  "it-bob": { g: "Hình", name: "Hình lơ lửng", desc: "Hình món đồ trôi lên xuống, lắc nhẹ.", run: (c) => c.add($(".icon img, .mon img", c.phone), "it-bob") },
  "it-shine": { g: "Hình", name: "Vệt sáng trên hình", desc: "Vệt sáng lướt qua khung hình.", run: (c) => c.add($(".icon, .mon", c.phone), "shine") },
  "mo-drop": { g: "Hình", name: "Quái rơi xuống", desc: "Quái rơi vào khung, nảy như vừa đáp đất.", run: (c) => c.add($(".mon img", c.phone), "mo-drop") },
  "mo-hop": { g: "Hình", name: "Quái nhún nhảy", desc: "Quái nhún nhảy tại chỗ liên tục.", run: (c) => c.add($(".mon img", c.phone), "mo-hop") },
  "g-wobble": { g: "Nội dung", name: "Lắc lư cả popup", desc: "Sau khi mở, popup lắc nhẹ một nhịp.", run: (c) => c.add($(".body", c.phone), "g-wobble") },
};

// ---------- the game's popups ----------
const BTN = (cls, t) => `<div class="btn ${cls}">${t}</div>`;
const POPS = [
  { id: "victory", name: "Thắng (Victory)", sub: "Sau khi thắng màn: sao, xu thưởng, Next.",
    own: ["m-win", "i-starpop", "i-starfly", "i-starslam", "i-starglow", "i-count", "i-coinfly", "i-cascade", "i-confetti", "i-rays", "i-sparkle", "i-flash", "h-bob", "h-unfurl", "h-drop", "h-squash", "h-glow", "b-breathe", "b-shine", "b-wiggle", "b-bounce", "b-pulse", "b-pop"],
    html: () => `<img class="hdr" src="img/header-victory.png"><div class="body"><div class="stars">${'<img src="img/star.png">'.repeat(3)}</div>
      <div class="rws"><span class="rw in"><img src="img/reward-coins.png"><span class="num" data-v="48">+48</span></span><span class="rw in"><img src="img/reward-trophy.png"><span class="num" data-v="1">+1</span></span></div>
      <div class="btns">${BTN("o", "HOME")}${BTN("g", "NEXT")}</div></div>` },
  { id: "defeat", name: "Thua (Defeat) + hồi sinh bằng quảng cáo", sub: "Sau khi thua: nút xem QC hồi sinh, chơi lại.",
    own: ["rv-glow", "rv-shine", "rv-timer", "m-droop", "m-grey", "m-shake", "m-tears", "m-rain", "m-cold", "i-count", "i-cascade", "h-drop", "b-breathe", "b-shine", "b-wiggle", "b-bounce", "b-pulse", "b-pop"],
    html: () => `<img class="hdr" src="img/header-defeat.png"><div class="body"><div class="stars">${'<img src="img/star-empty.png">'.repeat(3)}</div>
      <div class="rws"><span class="rw in"><img src="img/reward-coins.png"><span class="num" data-v="12">+12</span></span></div>
      <div class="btn o rv in">▶ WATCH AD · REVIVE</div>
      <div class="btns">${BTN("o", "HOME")}${BTN("r", "RETRY")}</div></div>` },
  { id: "settings", name: "Tạm dừng / Cài đặt", sub: "Nút pause trong trận và Settings ở Home.",
    own: ["s-toggle", "i-cascade", "x-spin", "h-bob", "h-drop", "h-squash", "h-glow", "b-breathe", "b-shine", "b-pop", "g-wobble"],
    html: () => `<img class="hdr" src="img/header-settings.png" style="width:80%;margin:0 10% -12%"><div class="body"><div class="rows">
      <div class="row in"><span><img class="ic" src="img/icon-music.png">Nhạc</span><img class="tg" src="img/toggle-on.png"></div>
      <div class="row in"><span><img class="ic" src="img/icon-vibration.png">Rung</span><img class="tg" src="img/toggle-off.png"></div></div>
      <div class="btns">${BTN("o", "HOME")}${BTN("g", "RESUME")}</div></div><img class="x" src="img/close.png">` },
  { id: "quit", name: "Thoát game (Quit)", sub: "Hỏi lại trước khi thoát: nút STAY là nút chính.",
    own: ["q-swing", "h-drop", "h-glow", "i-cascade", "m-shake", "g-wobble", "b-breathe", "b-shine", "b-wiggle", "b-bounce", "b-pulse", "b-pop"],
    html: () => `<div class="hdr plaque"><img src="img/map-plaque.png"><span>QUIT GAME?</span></div><div class="body">
      <p class="msg in">Rời game bây giờ?<br>Tiến độ màn này sẽ mất.</p><div class="btns">${BTN("r", "QUIT")}${BTN("g", "STAY")}</div></div>` },
  { id: "kit", name: "Chọn bộ khởi đầu (Kit)", sub: "Đầu mỗi lượt chơi từ level 2: chạm một trong 3 thẻ.",
    own: ["k-deal", "k-flip", "k-bob", "k-shine", "q-swing", "h-drop", "h-glow", "i-sparkle", "i-flash"],
    html: () => `<div class="hdr plaque"><img src="img/map-plaque.png"><span>CHOOSE YOUR KIT</span></div><div class="body"><div class="kits">
      <div class="kc"><img src="img/frisbee.png"><img src="img/tennis-ball.png"><b>Bầu trời</b></div>
      <div class="kc"><img src="img/fish-toy.png"><img src="img/bone-biscuit.png"><b>Sát thương</b></div>
      <div class="kc"><img src="img/water-balloon.png"><img src="img/kibble-bag.png"><b>Khống chế</b></div></div>
      <div class="foot">Chạm một thẻ để chọn</div></div>` },
  { id: "wave", name: "Xem trước wave", sub: "Trước mỗi trận: quái sắp ra, quái mới có nhãn NEW.",
    own: ["w-slots", "w-hop", "w-new", "w-dog", "w-blink", "h-drop", "h-squash", "i-flash"],
    html: () => `<div class="hdr wave-hdr"><img src="img/wave-plaque.png"><span>WAVE 3</span></div><div class="wave">
      <div class="slot"><img class="e" src="img/slime-blue.png"></div><div class="slot"><img class="e" src="img/slime-red.png"></div>
      <div class="slot"><img class="e" src="img/monkey.png"></div><div class="slot"><img class="e" src="img/bat.png"><img class="tag" src="img/tag-new.png"></div>
      <img class="dog" src="img/wave-dog.png"></div><div class="tap">TAP TO CONTINUE</div>` },
  { id: "item", name: "Chi tiết món đồ (cửa hàng)", sub: "Chạm một món trong cửa hàng: chỉ số và nút mua.",
    own: ["it-spin", "it-bob", "it-shine", "i-cascade", "h-unfurl", "h-drop", "x-spin", "b-breathe", "b-shine", "b-pulse", "b-pop", "i-sparkle"],
    html: () => `<div class="hdr pilltitle"><span>FRISBEE</span></div><div class="body"><div class="icon"><img src="img/frisbee.png"></div>
      <div class="rows small"><div class="row in"><span>Sát thương</span><b>16</b></div><div class="row in"><span>Hồi chiêu</span><b>2.4s</b></div><div class="row in"><span>Bắn quái bay</span><b>✔</b></div></div>
      <div class="btns one">${BTN("g", "BUY 10")}</div></div><img class="x" src="img/close.png" style="top:6%">` },
  { id: "monster", name: "Chi tiết quái (Bộ sưu tập)", sub: "Chạm một con quái trong Collection.",
    own: ["mo-drop", "mo-hop", "it-spin", "it-shine", "i-cascade", "h-unfurl", "h-drop", "x-spin", "i-sparkle"],
    html: () => `<div class="hdr pilltitle"><span>BAT</span></div><div class="body"><div class="mon"><img src="img/bat.png"></div>
      <div class="rows small"><div class="row in"><span>Máu</span><b>Thấp</b></div><div class="row in"><span>Bay</span><b>Đĩa bay, túi hạt</b></div><div class="row in"><span>Kỹ năng</span><b>Lao nhanh</b></div></div></div>
      <img class="x" src="img/close.png" style="top:6%">` },
];
const popById = (id) => POPS.find((p) => p.id === id);

// ---------- mock + play ----------
function build(phone, kind) {
  phone.innerHTML = "";
  phone.append($("#mock").content.cloneNode(true));
  $(".inner", phone).innerHTML = popById(kind).html();
  phone.dataset.kind = kind;
}
function rel(phone, el) {
  if (!el) return null;
  const p = phone.getBoundingClientRect(), r = el.getBoundingClientRect();
  return { x: r.left - p.left, y: r.top - p.top, w: r.width, h: r.height, cx: r.left - p.left + r.width / 2, cy: r.top - p.top + r.height / 2 };
}
// cfg: { kind, open, dim, own: [ids], close, closeAt }
function play(phone, cfg) {
  (phone._timers || []).forEach(clearTimeout);
  build(phone, cfg.kind);
  const c = {
    phone, kind: cfg.kind, popup: $(".popup", phone), inner: $(".inner", phone), dim: $(".dim", phone), hdr: $(".hdr", phone),
    fx: $(".fx", phone), fxback: $(".fxback", phone), stars: $$(".stars img", phone), rws: $$(".rw", phone),
    btns: $$(".btns .btn", phone), wallet: $(".wallet", phone),
  };
  c.primary = c.btns[c.btns.length - 1] || $(".kc", phone) || c.hdr;
  phone._timers = [];
  c.at = (ms, fn) => phone._timers.push(setTimeout(() => { fn(); slow(phone); }, ms * SLOW));
  c.add = (el, cls) => { if (!el) return; el.classList.remove(cls); void el.offsetWidth; el.classList.add(cls); slow(phone); };
  void phone.offsetWidth;
  c.pos = { pop: rel(phone, c.inner), hdr: rel(phone, c.hdr), stars: c.stars.map((s) => rel(phone, s)), coin: rel(phone, c.rws[0]), wallet: rel(phone, c.wallet) };
  if (cfg.dim) fx(cfg.dim).run(c);
  if (cfg.open) fx(cfg.open).run(c);
  (cfg.own || []).forEach((id) => OWN[id].run(c));
  if (cfg.close) c.at(cfg.closeAt || 700, () => {
    FX.filter((f) => f.cat === "open").forEach((f) => c.inner.classList.remove(f.id));
    fx(cfg.close).run(c);
    c.at(150, () => c.add(c.dim, "out"));
  });
  slow(phone);
}
const fx = (id) => FX.find((f) => f.id === id);
function slow(phone) { requestAnimationFrame(() => phone.getAnimations({ subtree: true }).forEach((a) => (a.playbackRate = 1 / SLOW))); }

// ---------- particles ----------
function pt(parent, cls) { const e = document.createElement(cls === "coin" || cls === "paw" ? "img" : "div"); e.className = "pt " + cls; parent.append(e); return e; }
function stars(c, cls, burst, slam) {
  c.stars.forEach((s, i) => {
    s.style.opacity = 0;
    if (cls === "st-fly") s.style.setProperty("--fx", (i - 1) * 160 + "%");
    if (i === 1) s.style.setProperty("--y", "-8%");
    c.at(380 + i * 280, () => {
      s.style.opacity = "";
      if (c.kind === "victory") s.src = "img/star.png";
      c.add(s, cls);
      if (burst && c.kind === "victory") c.at(slam ? 260 : 120, () => sparkBurst(c, c.pos.stars[i]));
      if (slam) c.at(260, () => { c.add(c.phone, "shake"); const r = pt(c.fx, "ring"); r.style.left = c.pos.stars[i].cx + "px"; r.style.top = c.pos.stars[i].cy + "px"; });
    });
  });
}
function sparkBurst(c, p) {
  const cols = ["#ffe066", "#fff", "#ffb703", "#ff8fab"];
  for (let k = 0; k < 10; k++) {
    const e = pt(c.fx, "burst"), a = (k / 10) * Math.PI * 2, d = 26 + Math.random() * 14;
    e.style.left = p.cx + "px"; e.style.top = p.cy + "px"; e.style.background = cols[k % 4];
    e.style.setProperty("--dx", Math.cos(a) * d + "px"); e.style.setProperty("--dy", Math.sin(a) * d + "px");
  }
}
function confetti(c) {
  const cols = ["#f7c948", "#e2513b", "#5bc0eb", "#6cbf3c", "#ffffff", "#ff8fab"];
  for (let i = 0; i < 60; i++) {
    const e = pt(c.fx, "conf");
    e.style.left = Math.random() * 100 + "%"; e.style.top = -8 - Math.random() * 30 + "%"; e.style.background = cols[i % cols.length];
    e.style.setProperty("--dx", (Math.random() - .5) * 120 + "px"); e.style.setProperty("--r", Math.random() * 900 - 450 + "deg");
    e.style.setProperty("--t", 1.6 + Math.random() * 1.4 + "s"); e.style.setProperty("--d", .3 + Math.random() * .6 + "s");
    e.style.height = c.phone.clientHeight * 0 + 11 + "px";
  }
}
function coinFly(c) {
  if (!c.pos.coin) return;
  const from = c.pos.coin, to = c.pos.wallet, start = +c.wallet.textContent, add = 48;
  for (let i = 0; i < 9; i++) {
    c.at(500 + i * 70, () => {
      const e = pt(c.fx, "coin"); e.src = "img/painted-pawcoin.png";
      e.style.left = from.x + 4 + "px"; e.style.top = from.y + "px";
      e.style.setProperty("--jx", (Math.random() - .5) * 40 + "px");
      e.style.setProperty("--dx", to.x - from.x + "px"); e.style.setProperty("--dy", to.y - from.y + "px");
      c.at(700, () => { e.remove(); c.wallet.textContent = start + Math.round((add * (i + 1)) / 9); c.add(c.wallet, "n-bump"); });
    });
  }
}
function countUp(c) {
  $$(".num", c.phone).forEach((n) => {
    const v = +n.dataset.v; n.textContent = "+0";
    for (let k = 1; k <= 12; k++) c.at(420 + k * 60, () => { n.textContent = "+" + Math.round((v * k) / 12); c.add(n, "n-bump"); });
  });
}
function sparkles(c) {
  const p = c.pos.pop;
  for (let i = 0; i < 14; i++) {
    const e = pt(c.fx, "twinkle"); e.textContent = "✦";
    const side = i % 4, t = Math.random();
    const x = side < 2 ? p.x + t * p.w : side === 2 ? p.x - 6 : p.x + p.w - 6;
    const y = side === 0 ? p.y + p.h * .25 : side === 1 ? p.y + p.h + 30 : p.y + p.h * (.3 + t * .7);
    e.style.left = x + "px"; e.style.top = y + "px"; e.style.setProperty("--d", Math.random() * 1.6 + "s");
  }
}
function puffs(c) {
  const p = c.pos.pop;
  for (let i = 0; i < 12; i++) {
    const e = pt(c.fx, "puff"), a = (i / 12) * Math.PI * 2;
    e.style.left = p.cx + "px"; e.style.top = p.cy + "px";
    e.style.setProperty("--dx", Math.cos(a) * p.w * .55 + "px"); e.style.setProperty("--dy", Math.sin(a) * p.h * .45 + "px");
  }
}
function tears(c) {
  const h = c.pos.hdr;
  for (let i = 0; i < 6; i++) {
    c.at(600 + i * 420, () => {
      const e = pt(c.fx, "tear");
      e.style.left = h.x + h.w * (i % 2 ? .62 : .37) + "px"; e.style.top = h.y + h.h * .3 + "px";
    });
  }
}
function pawPrints(c, n) {
  const p = c.pos.pop;
  for (let i = 0; i < n; i++) {
    const e = pt(c.fxback, "paw"); e.src = "img/paw-marker.png";
    e.style.left = p.x + (i % 2 ? p.w * .85 : -p.w * .05) + "px"; e.style.top = p.y + p.h * (.15 + i * .2) + "px";
    e.style.setProperty("--r", (i % 2 ? 25 : -25) + "deg"); e.style.setProperty("--d", i * .08 + "s");
  }
}

// ---------- page ----------
function save() { localStorage.setItem(STORE, JSON.stringify(picks)); marks(); }
const own = (pid) => (picks.pop[pid] = picks.pop[pid] || []);

function partA() {
  $("#kinds").innerHTML = POPS.map((p) => `<button class="pill ${p.id === KIND ? "on" : ""}" data-k="${p.id}">${p.name.split(" (")[0]}</button>`).join(" ");
  $$("[data-k]").forEach((b) => (b.onclick = () => { KIND = b.dataset.k; partA(); }));
  const root = $("#catsA");
  root.innerHTML = "";
  SHARED.forEach((cat) => {
    root.insertAdjacentHTML("beforeend", `<h2 class="cat">${cat.name}</h2><p class="catd">${cat.desc}</p><div class="grid" id="g-${cat.id}"></div>`);
    FX.filter((f) => f.cat === cat.id).forEach((f) => {
      const card = document.createElement("div");
      card.className = "card"; card.dataset.id = f.id; card.dataset.cat = cat.id;
      card.innerHTML = `${f.current ? '<span class="badge">Đang dùng trong game</span>' : ""}<div class="phone"></div>
        <div class="meta"><div><b>${f.name}</b><small>${f.desc}</small><span class="id">${f.id}</span></div></div>
        <div class="acts"><button class="pill rp">▶ Xem lại</button><button class="pill pk">Dùng kiểu này</button></div>`;
      const phone = $(".phone", card);
      const cfg = () => cat.id === "open" ? { open: f.id, dim: picks.dim } : cat.id === "dim" ? { open: picks.open, dim: f.id } : { open: null, dim: picks.dim, close: f.id };
      card._go = () => play(phone, { kind: KIND, ...cfg() });
      phone.onclick = card._go; $(".rp", card).onclick = card._go;
      $(".pk", card).onclick = () => { picks[cat.id] = picks[cat.id] === f.id && cat.id === "close" ? null : f.id; save(); };
      $(`#g-${cat.id}`).append(card);
      build(phone, KIND);
      io.observe(card);
    });
  });
  marks();
}

function partB() {
  const root = $("#pops");
  root.innerHTML = "";
  POPS.forEach((p) => {
    const box = document.createElement("div");
    box.className = "pp"; box.dataset.pop = p.id;
    box.innerHTML = `<div><div class="phone"></div><div class="ctl"><button class="pill on pl">▶ Xem</button><button class="pill cl">Thử đóng</button></div></div>
      <div><h3>${p.name}</h3><div class="sub">${p.sub}</div><div class="chips"></div></div>`;
    const phone = $(".phone", box);
    const go = (ownIds, close) => play(phone, { kind: p.id, open: picks.open, dim: picks.dim, own: ownIds, close: close ? picks.close || "c-shrink" : null, closeAt: 400 });
    box._go = () => go(own(p.id));
    $(".pl", box).onclick = box._go; phone.onclick = box._go;
    $(".cl", box).onclick = () => go([], true);
    const chips = $(".chips", box);
    p.own.forEach((id) => {
      const e = OWN[id], ch = document.createElement("div");
      ch.className = "chip"; ch.dataset.id = id;
      ch.innerHTML = `<span class="ck">✔</span><span><span class="grp">${e.g}</span><b>${e.name}</b><small>${e.desc}</small></span><button class="solo" title="Xem riêng">▶</button>`;
      ch.onclick = () => { const l = own(p.id); picks.pop[p.id] = l.includes(id) ? l.filter((x) => x !== id) : [...l, id]; save(); box._go(); };
      $(".solo", ch).onclick = (ev) => { ev.stopPropagation(); go([id]); };
      chips.append(ch);
    });
    root.append(box);
    build(phone, p.id);
    io.observe(box);
  });
  marks();
}
const io = new IntersectionObserver((es) => es.forEach((e) => { if (e.isIntersecting && !e.target._seen) { e.target._seen = 1; e.target._go(); } }), { threshold: .4 });

function marks() {
  $$(".card[data-cat]").forEach((c) => { const on = picks[c.dataset.cat] === c.dataset.id; c.classList.toggle("sel", on); $(".pk", c).textContent = on ? "✔ Đang chọn" : "Dùng kiểu này"; });
  $$(".pp").forEach((b) => $$(".chip", b).forEach((ch) => ch.classList.toggle("on", own(b.dataset.pop).includes(ch.dataset.id))));
  const nm = (id) => (id ? fx(id).name : "giữ như hiện tại");
  const n = POPS.map((p) => own(p.id).length).reduce((a, b) => a + b, 0);
  $("#list").innerHTML = `<b>Chung:</b> mở = ${nm(picks.open)} · đóng = ${nm(picks.close)} · nền = ${nm(picks.dim)} &nbsp; <b>Riêng:</b> ${n} hiệu ứng / ${POPS.filter((p) => own(p.id).length).length} popup`;
}

$("#goA").onclick = () => $("#secA").scrollIntoView({ behavior: "smooth" });
$("#goB").onclick = () => $("#secB").scrollIntoView({ behavior: "smooth" });
$("#slow").onclick = () => { SLOW = SLOW === 1 ? 3 : 1; $("#slow").textContent = `🐢 Chậm ×3: ${SLOW === 3 ? "bật" : "tắt"}`; $("#slow").classList.toggle("on", SLOW === 3); };
$("#clear").onclick = () => { picks = { open: "o-spring", close: null, dim: "d-fade", pop: {} }; save(); };
$("#export").onclick = () => {
  const nm = (id) => (id ? `${id} — ${fx(id).name}` : "(giữ như hiện tại)");
  let s = "Hiệu ứng popup DoggoToss\n\nA. CHUNG (mọi popup):\n";
  s += `- Mở: ${nm(picks.open)}\n- Đóng: ${nm(picks.close)}\n- Nền tối: ${nm(picks.dim)}\n\nB. RIÊNG TỪNG POPUP:\n`;
  POPS.forEach((p) => { const l = own(p.id); s += `\n${p.name}:\n` + (l.length ? l.map((id) => `- ${id} — ${OWN[id].name}`).join("\n") : "- (không thêm)") + "\n"; });
  $("#out").value = s;
  $("#dlg").showModal();
};
$("#copy").onclick = () => { navigator.clipboard.writeText($("#out").value); $("#copy").textContent = "Đã copy ✔"; };
$("#closeDlg").onclick = () => $("#dlg").close();

partA();
partB();
