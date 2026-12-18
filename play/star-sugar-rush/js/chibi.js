// 星糖飞车 · Q 版角色与卡丁车手绘（全部由 Canvas 矢量路径绘制，无外部图片）
// drawKartRear：车尾视角的卡丁车 + 车手（比赛内使用）
// drawChibiFront：正面 Q 版半身像（车库 / 主菜单 / 结算使用）

const OL = '#241a3b';

function rr(ctx, x, y, w, h, r) {
  const rad = Math.min(r, Math.abs(w) / 2, Math.abs(h) / 2);
  ctx.beginPath();
  ctx.moveTo(x + rad, y);
  ctx.arcTo(x + w, y, x + w, y + h, rad);
  ctx.arcTo(x + w, y + h, x, y + h, rad);
  ctx.arcTo(x, y + h, x, y, rad);
  ctx.arcTo(x, y, x + w, y, rad);
  ctx.closePath();
}

function fs(ctx, fill, stroke = OL, lw = 6) {
  if (fill) { ctx.fillStyle = fill; ctx.fill(); }
  if (stroke) { ctx.strokeStyle = stroke; ctx.lineWidth = lw; ctx.lineJoin = 'round'; ctx.lineCap = 'round'; ctx.stroke(); }
}

function ls(ctx, stroke, lw, cap = 'round') {
  ctx.strokeStyle = stroke; ctx.lineWidth = lw; ctx.lineCap = cap; ctx.lineJoin = 'round'; ctx.stroke();
}

function star(ctx, cx, cy, outer, inner, points = 5, rot = -Math.PI / 2) {
  ctx.beginPath();
  for (let i = 0; i < points * 2; i++) {
    const r = i % 2 === 0 ? outer : inner;
    const a = rot + (i * Math.PI) / points;
    const x = cx + Math.cos(a) * r, y = cy + Math.sin(a) * r;
    if (i === 0) ctx.moveTo(x, y); else ctx.lineTo(x, y);
  }
  ctx.closePath();
}

function heart(ctx, cx, cy, s) {
  ctx.beginPath();
  ctx.moveTo(cx, cy + s * 0.85);
  ctx.bezierCurveTo(cx - s * 1.35, cy + s * 0.05, cx - s * 0.85, cy - s * 0.95, cx, cy - s * 0.28);
  ctx.bezierCurveTo(cx + s * 0.85, cy - s * 0.95, cx + s * 1.35, cy + s * 0.05, cx, cy + s * 0.85);
  ctx.closePath();
}

function bow(ctx, x, y, s, color, rot = 0) {
  ctx.save();
  ctx.translate(x, y); ctx.rotate(rot);
  // 左右结
  ctx.beginPath(); ctx.moveTo(0, 0); ctx.quadraticCurveTo(-s * 1.15, -s * 0.75, -s * 1.05, 0); ctx.quadraticCurveTo(-s * 1.15, s * 0.75, 0, 0); ctx.closePath();
  fs(ctx, color, OL, 5);
  ctx.beginPath(); ctx.moveTo(0, 0); ctx.quadraticCurveTo(s * 1.15, -s * 0.75, s * 1.05, 0); ctx.quadraticCurveTo(s * 1.15, s * 0.75, 0, 0); ctx.closePath();
  fs(ctx, color, OL, 5);
  ctx.beginPath(); ctx.arc(0, 0, s * 0.32, 0, Math.PI * 2); fs(ctx, color, OL, 5);
  ctx.restore();
}

// =====================================================================
// 1. 车尾视角卡丁车
// =====================================================================

export function drawKartRear(ctx, char, opts = {}) {
  const time = opts.time || 0;
  const steer = opts.steer || 0;
  const boost = opts.boost || 0; // 0..1
  const nitro = !!opts.nitro;
  const shadow = opts.shadow !== false;
  const driftTier = opts.driftTier || 0;

  ctx.save();
  ctx.lineJoin = 'round';
  ctx.lineCap = 'round';

  // 地面阴影
  if (shadow) {
    ctx.save();
    ctx.fillStyle = 'rgba(10, 7, 28, 0.34)';
    ctx.beginPath(); ctx.ellipse(0, 0, 156, 24, 0, 0, Math.PI * 2); ctx.fill();
    ctx.restore();
  }

  // 前轮（从后方露出一点）
  for (const s of [-1, 1]) {
    rr(ctx, s * 146 - 20, -118, 40, 56, 15);
    fs(ctx, '#17132c', OL, 6);
    ctx.beginPath(); ctx.moveTo(s * 146 - 8, -108); ctx.lineTo(s * 146 - 8, -82); ls(ctx, 'rgba(255,255,255,0.12)', 5);
  }

  // 后轮
  for (const s of [-1, 1]) {
    const tx = s * 112;
    rr(ctx, tx - 37, -100, 74, 92, 20);
    fs(ctx, '#1c1733', OL, 7);
    // 胎身高光
    rr(ctx, tx - 25, -90, 11, 62, 6);
    fs(ctx, 'rgba(255,255,255,0.10)', null);
    // 轮毂盖
    ctx.beginPath(); ctx.arc(tx, -54, 23, 0, Math.PI * 2); fs(ctx, char.color2, OL, 5);
    ctx.beginPath(); ctx.arc(tx, -54, 10, 0, Math.PI * 2); fs(ctx, char.colorDark, OL, 4);
    // 轮眉
    ctx.beginPath(); ctx.moveTo(tx - 38, -92); ctx.quadraticCurveTo(tx, -112, tx + 38, -92); ls(ctx, char.colorDark, 13);
    ctx.beginPath(); ctx.moveTo(tx - 38, -92); ctx.quadraticCurveTo(tx, -112, tx + 38, -92); ls(ctx, OL, 3);
  }

  // 车尾底部扩散器
  rr(ctx, -92, -44, 184, 30, 12);
  fs(ctx, '#282344', OL, 6);

  // 车身主体
  const bodyGrad = ctx.createLinearGradient(0, -140, 0, -36);
  bodyGrad.addColorStop(0, char.color);
  bodyGrad.addColorStop(1, char.colorDark);
  ctx.beginPath();
  ctx.moveTo(-94, -42);
  ctx.quadraticCurveTo(-102, -52, -92, -62);
  ctx.lineTo(-80, -118);
  ctx.quadraticCurveTo(-76, -136, -56, -136);
  ctx.lineTo(56, -136);
  ctx.quadraticCurveTo(76, -136, 80, -118);
  ctx.lineTo(92, -62);
  ctx.quadraticCurveTo(102, -52, 94, -42);
  ctx.closePath();
  fs(ctx, bodyGrad, OL, 7);

  // 车身侧高光
  ctx.beginPath(); ctx.moveTo(-70, -118); ctx.quadraticCurveTo(-64, -128, -48, -128); ls(ctx, 'rgba(255,255,255,0.35)', 7);
  // 中央撞色条
  rr(ctx, -34, -132, 68, 20, 9); fs(ctx, char.color2, OL, 5);
  ctx.beginPath(); ctx.moveTo(-20, -122); ctx.lineTo(20, -122); ls(ctx, 'rgba(255,255,255,0.45)', 4);

  // 后保险杠
  rr(ctx, -102, -48, 204, 28, 13); fs(ctx, '#3a3560', OL, 6);
  for (const x of [-80, 80]) { ctx.beginPath(); ctx.arc(x, -34, 4, 0, Math.PI * 2); fs(ctx, '#8f97bd', OL, 3); }

  // 车牌
  rr(ctx, -28, -44, 56, 21, 7); fs(ctx, '#fff6e6', OL, 4);
  star(ctx, -15, -33.5, 7, 3.2); fs(ctx, char.color, OL, 2.5);
  ctx.fillStyle = char.colorDark; ctx.font = '900 13px "Arial Black", Arial, sans-serif'; ctx.textAlign = 'left'; ctx.textBaseline = 'middle';
  ctx.fillText(char.en.slice(0, 4), -4, -32.5);

  // 排气管
  for (const s of [-1, 1]) {
    const ex = s * 44;
    rr(ctx, ex - 14, -33, 28, 20, 8); fs(ctx, '#c6d0e8', OL, 5);
    ctx.beginPath(); ctx.ellipse(ex, -23, 8, 5, 0, 0, Math.PI * 2); fs(ctx, '#241d3c', null);
  }

  // 尾翼
  for (const s of [-1, 1]) { rr(ctx, s * 62 - 7, -166, 14, 38, 5); fs(ctx, '#2f2a50', OL, 5); }
  rr(ctx, -124, -184, 248, 26, 13); fs(ctx, char.color2, OL, 7);
  ctx.beginPath(); ctx.moveTo(-100, -176); ctx.lineTo(100, -176); ls(ctx, 'rgba(255,255,255,0.55)', 5);
  for (const s of [-1, 1]) {
    rr(ctx, s * 136 - 12, -192, 24, 50, 9); fs(ctx, char.color, OL, 6);
    ctx.beginPath(); ctx.arc(s * 136, -166, 4.5, 0, Math.PI * 2); fs(ctx, char.color2, OL, 3);
  }

  // 飘动的围巾（车手身后）
  drawScarfRear(ctx, char, time, steer);
  // 尾焰
  if (boost > 0) drawExhaustFlames(ctx, time, boost, nitro, driftTier);

  // 车手身体
  const torsoGrad = ctx.createLinearGradient(0, -172, 0, -118);
  torsoGrad.addColorStop(0, char.outfit);
  torsoGrad.addColorStop(1, char.colorDark);
  ctx.beginPath();
  ctx.moveTo(-46, -116);
  ctx.quadraticCurveTo(-48, -158, -36, -170);
  ctx.lineTo(36, -170);
  ctx.quadraticCurveTo(48, -158, 46, -116);
  ctx.closePath();
  fs(ctx, torsoGrad, OL, 7);
  // 背部撞色条
  rr(ctx, -12, -160, 24, 40, 8); fs(ctx, char.outfit2, OL, 4);
  star(ctx, 0, -140, 8, 3.6); fs(ctx, char.color, OL, 2.5);

  // 手臂（握着方向盘两侧）
  for (const s of [-1, 1]) {
    ctx.beginPath(); ctx.moveTo(s * 34, -152); ctx.quadraticCurveTo(s * 52, -146, s * 64, -160);
    ls(ctx, OL, 26); ctx.beginPath(); ctx.moveTo(s * 34, -152); ctx.quadraticCurveTo(s * 52, -146, s * 64, -160); ls(ctx, char.outfit, 15);
    ctx.beginPath(); ctx.arc(s * 64, -161, 12, 0, Math.PI * 2); fs(ctx, '#fff2e2', OL, 5);
    // 手套上的小色块
    ctx.beginPath(); ctx.arc(s * 64, -161, 4.5, 0, Math.PI * 2); fs(ctx, char.color2, null);
  }

  // 头部
  drawRearHead(ctx, char, time, steer, opts);

  ctx.restore();
}

function drawScarfRear(ctx, char, time, steer) {
  const sway = Math.sin(time * 8);
  const sway2 = Math.sin(time * 8 + 1.3);
  for (const s of [-1, 1]) {
    const len = 88 + (s > 0 ? 18 : 0);
    const lift = 6 + (steer * s > 0 ? steer * s * 14 : 0);
    const tipX = s * (58 + len * 0.62) + sway * 10 * s;
    const tipY = -150 - lift + sway2 * 12;
    ctx.beginPath();
    ctx.moveTo(s * 28, -168);
    ctx.quadraticCurveTo(s * 66, -176 + sway * 5, tipX, tipY);
    ctx.quadraticCurveTo(s * 74, -146 + sway2 * 6, s * 34, -152);
    ctx.closePath();
    fs(ctx, char.accent, OL, 6);
    ctx.beginPath(); ctx.moveTo(s * 44, -162); ctx.quadraticCurveTo(s * 70, -164, tipX - s * 16, tipY + 2); ls(ctx, 'rgba(255,255,255,0.45)', 4);
  }
}

function drawExhaustFlames(ctx, time, boost, nitro, tier) {
  const pipes = [-44, 44];
  ctx.save();
  ctx.globalCompositeOperation = 'lighter';
  for (let pi = 0; pi < pipes.length; pi++) {
    const x = pipes[pi];
    const flick = 0.78 + 0.22 * Math.sin(time * 42 + pi * 2.1);
    const len = (48 + 54 * boost) * flick;
    const outer = nitro ? 'rgba(70, 200, 255, 0.85)' : tier >= 2 ? 'rgba(255, 110, 210, 0.85)' : 'rgba(255, 130, 40, 0.85)';
    const mid = nitro ? 'rgba(180, 245, 255, 0.95)' : 'rgba(255, 214, 70, 0.95)';
    // 外层
    const g = ctx.createRadialGradient(x, -20, 2, x, -18, len);
    g.addColorStop(0, 'rgba(255,255,255,0.95)');
    g.addColorStop(0.35, mid);
    g.addColorStop(1, outer.replace(/0\.85\)/, '0)'));
    ctx.fillStyle = g;
    ctx.beginPath();
    ctx.moveTo(x - 11, -22);
    ctx.quadraticCurveTo(x - 22, -22 + len * 0.5, x - 3, -18 + len);
    ctx.quadraticCurveTo(x + 4, -18 + len * 0.62, x + 12, -22 + len * 0.9);
    ctx.quadraticCurveTo(x + 22, -22 + len * 0.45, x + 11, -22);
    ctx.closePath(); ctx.fill();
    // 内焰
    ctx.fillStyle = 'rgba(255,255,255,0.9)';
    ctx.beginPath();
    ctx.moveTo(x - 5, -21);
    ctx.quadraticCurveTo(x - 8, -18 + len * 0.3, x, -18 + len * 0.55);
    ctx.quadraticCurveTo(x + 8, -18 + len * 0.3, x + 5, -21);
    ctx.closePath(); ctx.fill();
  }
  ctx.restore();
}

function drawRearHead(ctx, char, time, steer, opts) {
  const tilt = steer * 0.07;
  ctx.save();
  ctx.translate(steer * 5, 0);
  ctx.rotate(tilt);

  const cx = 0, cy = -228;

  // 耳朵（露出一点）
  if (char.style !== 'panda' && char.style !== 'cool') {
    for (const s of [-1, 1]) {
      ctx.beginPath(); ctx.arc(s * 69, cy + 6, 15, 0, Math.PI * 2); fs(ctx, char.skin, OL, 6);
      ctx.beginPath(); ctx.arc(s * 69, cy + 6, 6, 0, Math.PI * 2); fs(ctx, char.skinShade, null);
    }
  }

  // 基础头型
  const headG = ctx.createRadialGradient(-22, cy - 28, 10, 0, cy, 86);
  headG.addColorStop(0, char.hair);
  headG.addColorStop(1, char.hair2);
  ctx.beginPath(); ctx.arc(cx, cy, 72, 0, Math.PI * 2); fs(ctx, headG, OL, 7);

  if (char.style === 'flame') {
    // 火焰般的刺猬头
    const spikes = [
      { x: 0, y: -84, dx: 0, w: 34, len: 40 },
      { x: -46, y: -72, dx: -28, w: 30, len: 34 },
      { x: 46, y: -72, dx: 28, w: 30, len: 34 },
      { x: -70, y: -30, dx: -24, w: 24, len: 26 },
      { x: 70, y: -30, dx: 24, w: 24, len: 26 },
    ];
    for (const sp of spikes) {
      ctx.beginPath();
      ctx.moveTo(cx + sp.x - sp.w / 2, cy + sp.y + 12);
      ctx.quadraticCurveTo(cx + sp.x + sp.dx * 0.4 - 4, cy + sp.y + sp.dx * 0 - 10, cx + sp.x + sp.dx, cy + sp.y - sp.len);
      ctx.quadraticCurveTo(cx + sp.x + sp.dx * 0.4 + sp.w * 0.5, cy + sp.y + 4, cx + sp.x + sp.w / 2, cy + sp.y + 12);
      ctx.closePath(); fs(ctx, char.hair, OL, 6);
    }
    // 发梢挑染
    ctx.beginPath(); ctx.arc(-22, cy - 18, 46, -2.4, -1.2); ls(ctx, char.hair2, 12);
    ctx.beginPath(); ctx.arc(-22, cy - 18, 46, -2.4, -1.2); ls(ctx, 'rgba(255,255,255,0.35)', 4);
    // 护目镜带
    rr(ctx, -68, -254, 136, 22, 10); fs(ctx, '#332c56', OL, 6);
    rr(ctx, -14, -254, 28, 22, 8); fs(ctx, char.color2, OL, 5);
    ctx.beginPath(); ctx.arc(-45, -243, 3.5, 0, Math.PI * 2); fs(ctx, '#fff', null);
    // 顶部火焰呆毛
    const wav = Math.sin(time * 7) * 5;
    ctx.beginPath();
    ctx.moveTo(-18, cy - 64);
    ctx.quadraticCurveTo(-22, cy - 104, 6 + wav, cy - 108);
    ctx.quadraticCurveTo(10, cy - 92, 22, cy - 96);
    ctx.quadraticCurveTo(18, cy - 70, 12, cy - 62);
    ctx.closePath(); fs(ctx, char.hair2, OL, 6);
    ctx.beginPath(); ctx.moveTo(-6, cy - 72); ctx.quadraticCurveTo(-2, cy - 94, 8 + wav, cy - 98); ls(ctx, char.hair, 7);
  } else if (char.style === 'mint') {
    // 双马尾
    const sw = Math.sin(time * 9) * 0.12;
    for (const s of [-1, 1]) {
      ctx.save();
      ctx.translate(s * 70, cy - 38);
      ctx.rotate(s * (0.38 + sw + steer * 0.08));
      ctx.beginPath();
      ctx.moveTo(0, 0);
      ctx.quadraticCurveTo(s * 44, 6, s * 42, 54);
      ctx.quadraticCurveTo(s * 36, 96, s * 12, 112);
      ctx.quadraticCurveTo(s * 12, 70, -s * 8, 34);
      ctx.quadraticCurveTo(-s * 18, 10, 0, 0);
      ctx.closePath(); fs(ctx, char.hair, OL, 6);
      ctx.beginPath(); ctx.moveTo(s * 14, 24); ctx.quadraticCurveTo(s * 30, 50, s * 22, 86); ls(ctx, 'rgba(255,255,255,0.42)', 6);
      ctx.restore();
      bow(ctx, s * 68, cy - 42, 21, char.color2, s * 0.45);
    }
    // 后脑发丝高光
    ctx.beginPath(); ctx.arc(-6, cy - 8, 48, -2.5, -0.8); ls(ctx, char.hair2, 10);
    ctx.beginPath(); ctx.arc(-6, cy - 8, 48, -2.5, -0.8); ls(ctx, 'rgba(255,255,255,0.4)', 4);
    // 小叶子发饰
    ctx.save(); ctx.translate(34, cy - 62); ctx.rotate(0.5);
    ctx.beginPath(); ctx.moveTo(0, 0); ctx.quadraticCurveTo(16, -20, 34, -8); ctx.quadraticCurveTo(18, 10, 0, 0); ctx.closePath(); fs(ctx, '#eaffd9', OL, 5);
    ctx.restore();
    // 发尾
    ctx.beginPath(); ctx.moveTo(-64, cy + 34); ctx.quadraticCurveTo(-50, cy + 80, -34, cy + 76); ctx.quadraticCurveTo(-42, cy + 58, -44, cy + 42); ctx.closePath(); fs(ctx, char.hair, OL, 6);
    ctx.beginPath(); ctx.moveTo(64, cy + 34); ctx.quadraticCurveTo(50, cy + 80, 34, cy + 76); ctx.quadraticCurveTo(42, cy + 58, 44, cy + 42); ctx.closePath(); fs(ctx, char.hair, OL, 6);
  } else if (char.style === 'star') {
    // 星夜睡帽 / 兜帽
    ctx.save();
    ctx.beginPath();
    ctx.moveTo(-66, cy - 30);
    ctx.quadraticCurveTo(-70, cy - 92, -8, cy - 92);
    ctx.quadraticCurveTo(52, cy - 96, 76, cy - 48);
    ctx.quadraticCurveTo(92, cy - 28, 98, cy - 44);
    ctx.quadraticCurveTo(106, cy + 6, 62, cy + 12);
    ctx.lineTo(56, cy - 20);
    ctx.quadraticCurveTo(0, cy - 52, -54, cy - 18);
    ctx.closePath();
    fs(ctx, '#2c2070', OL, 7);
    // 帽檐
    ctx.beginPath(); ctx.moveTo(-58, cy - 22); ctx.quadraticCurveTo(0, cy - 54, 58, cy - 22); ls(ctx, char.color2, 12);
    ctx.beginPath(); ctx.moveTo(-58, cy - 22); ctx.quadraticCurveTo(0, cy - 54, 58, cy - 22); ls(ctx, OL, 3);
    // 星星与月牙装饰
    star(ctx, -22, cy - 54, 13, 5.5, 5, -Math.PI / 2 + 0.2); fs(ctx, '#ffe36b', OL, 4);
    star(ctx, 22, cy - 66, 9, 4, 5, -Math.PI / 2 - 0.2); fs(ctx, '#ffe36b', OL, 3.5);
    ctx.beginPath(); ctx.arc(-2, cy - 78, 5, 0, Math.PI * 2); fs(ctx, '#9fe8ff', null);
    ctx.beginPath(); ctx.arc(38, cy - 44, 3.5, 0, Math.PI * 2); fs(ctx, '#ff9fd6', null);
    // 帽尖星星
    star(ctx, 106, cy - 54, 19, 8, 5, -0.4 + Math.sin(time * 4) * 0.08); fs(ctx, char.color2, OL, 6);
    ctx.restore();
    // 后发
    ctx.beginPath(); ctx.moveTo(-66, cy + 30); ctx.quadraticCurveTo(-52, cy + 82, -32, cy + 74); ctx.quadraticCurveTo(-44, cy + 54, -46, cy + 38); ctx.closePath(); fs(ctx, char.hair, OL, 6);
    ctx.beginPath(); ctx.moveTo(66, cy + 30); ctx.quadraticCurveTo(52, cy + 82, 32, cy + 74); ctx.quadraticCurveTo(44, cy + 54, 46, cy + 38); ctx.closePath(); fs(ctx, char.hair, OL, 6);
    // 星形发夹
    star(ctx, -62, cy + 6, 11, 4.8); fs(ctx, char.color2, OL, 4);
  } else if (char.style === 'panda') {
    // 白色熊猫兜帽
    ctx.beginPath(); ctx.arc(cx, cy, 78, 0, Math.PI * 2); fs(ctx, '#fff8ee', OL, 8);
    // 黑耳朵
    for (const s of [-1, 1]) { ctx.beginPath(); ctx.arc(s * 58, cy - 68, 29, 0, Math.PI * 2); fs(ctx, '#2b2645', OL, 7); ctx.beginPath(); ctx.arc(s * 58, cy - 68, 13, 0, Math.PI * 2); fs(ctx, '#4a436c', null); }
    // 兜帽背面熊猫脸
    for (const s of [-1, 1]) {
      ctx.save(); ctx.translate(s * 27, cy - 12); ctx.rotate(s * 0.5);
      ctx.beginPath(); ctx.ellipse(0, 0, 17, 22, 0, 0, Math.PI * 2); fs(ctx, '#2b2645', null);
      ctx.beginPath(); ctx.arc(-3 * s, -6, 5, 0, Math.PI * 2); fs(ctx, '#fff', null);
      ctx.restore();
    }
    // 小鼻子 + 腮红
    ctx.beginPath(); ctx.ellipse(0, cy + 12, 9, 6, 0, 0, Math.PI * 2); fs(ctx, '#2b2645', null);
    for (const s of [-1, 1]) { ctx.beginPath(); ctx.ellipse(s * 52, cy + 14, 12, 8, 0, 0, Math.PI * 2); fs(ctx, 'rgba(255,130,170,0.65)', null); }
    // 兜帽下摆小波浪
    ctx.beginPath(); ctx.moveTo(-58, cy + 50); ctx.quadraticCurveTo(-30, cy + 74, 0, cy + 64); ctx.quadraticCurveTo(30, cy + 74, 58, cy + 50); ls(ctx, '#e7dccb', 7);
    // 粉色蝴蝶结
    bow(ctx, 36, cy - 76, 24, char.color2, 0.35);
  } else if (char.style === 'cool') {
    // 黑色短发 + 银色挑染
    for (const s of [-1, 1]) {
      ctx.beginPath(); ctx.moveTo(s * 62, cy + 18); ctx.quadraticCurveTo(s * 84, cy + 46, s * 58, cy + 74); ctx.quadraticCurveTo(s * 56, cy + 44, s * 44, cy + 34); ctx.closePath(); fs(ctx, char.hair, OL, 6);
    }
    ctx.beginPath(); ctx.arc(-18, cy - 8, 52, -2.5, -1.0); ls(ctx, char.hair2, 11);
    ctx.beginPath(); ctx.arc(-18, cy - 8, 52, -2.5, -1.0); ls(ctx, 'rgba(255,255,255,0.4)', 4);
    // 耳机
    ctx.beginPath(); ctx.arc(cx, cy, 78, Math.PI * 1.08, Math.PI * 1.92); ls(ctx, OL, 20);
    ctx.beginPath(); ctx.arc(cx, cy, 78, Math.PI * 1.08, Math.PI * 1.92); ls(ctx, '#d7e0ff', 12);
    for (const s of [-1, 1]) {
      ctx.beginPath(); ctx.arc(s * 74, cy + 8, 22, 0, Math.PI * 2); fs(ctx, '#cbd5ff', OL, 6);
      ctx.beginPath(); ctx.arc(s * 74, cy + 8, 10, 0, Math.PI * 2); fs(ctx, char.colorDark, OL, 4);
      ctx.beginPath(); ctx.arc(s * 74, cy + 8, 3.5, 0, Math.PI * 2); fs(ctx, char.color2, null);
    }
    // 光环
    ctx.save();
    ctx.shadowColor = '#ffe36b'; ctx.shadowBlur = 18;
    ctx.beginPath(); ctx.ellipse(0, cy - 98 + Math.sin(time * 3) * 3, 42, 10, 0, 0, Math.PI * 2); ls(ctx, '#ffe36b', 8);
    ctx.restore();
    ctx.beginPath(); ctx.ellipse(0, cy - 98 + Math.sin(time * 3) * 3, 42, 10, 0, 0, Math.PI * 2); ls(ctx, '#fff6c9', 3);
  } else if (char.style === 'peach') {
    // 粉色丸子头 + 汽水蝴蝶结
    const sw = Math.sin(time * 8) * 0.1;
    for (const s of [-1, 1]) {
      ctx.save(); ctx.translate(s * 66, cy - 46); ctx.rotate(s * (0.55 + sw));
      ctx.beginPath(); ctx.ellipse(s * 22, 34, 20, 48, 0, 0, Math.PI * 2); fs(ctx, char.hair, OL, 6);
      ctx.beginPath(); ctx.ellipse(s * 26, 22, 7, 24, 0, 0, Math.PI * 2); fs(ctx, 'rgba(255,255,255,0.4)', null);
      ctx.restore();
      bow(ctx, s * 66, cy - 46, 20, char.color2, s * 0.4);
    }
    // 顶部大丸子
    ctx.beginPath(); ctx.arc(0, cy - 84, 34, 0, Math.PI * 2); fs(ctx, char.hair, OL, 7);
    ctx.beginPath(); ctx.arc(-10, cy - 94, 18, -2.6, -1.0); ls(ctx, 'rgba(255,255,255,0.45)', 6);
    bow(ctx, 0, cy - 62, 26, char.color2, 0);
    // 后脑高光
    ctx.beginPath(); ctx.arc(-10, cy - 6, 46, -2.5, -0.9); ls(ctx, char.hair2, 10);
    ctx.beginPath(); ctx.arc(-10, cy - 6, 46, -2.5, -0.9); ls(ctx, 'rgba(255,255,255,0.42)', 4);
  }

  // 头顶轮廓高光
  ctx.beginPath(); ctx.arc(cx, cy, 64, -2.45, -1.75); ls(ctx, 'rgba(255,255,255,0.3)', 6);

  ctx.restore();
}

// =====================================================================
// 2. 正面 Q 版半身像
// =====================================================================

export function drawChibiFront(ctx, char, opts = {}) {
  const time = opts.time || 0;
  const expr = opts.expression || 'happy';
  ctx.save();
  ctx.lineJoin = 'round';
  ctx.lineCap = 'round';

  // 背后飘动的围巾
  drawScarfFront(ctx, char, time);

  // 身体 / 赛车服
  const bodyG = ctx.createLinearGradient(0, -116, 0, 0);
  bodyG.addColorStop(0, char.outfit);
  bodyG.addColorStop(1, char.colorDark);
  ctx.beginPath();
  ctx.moveTo(-100, 2);
  ctx.lineTo(-92, -34);
  ctx.quadraticCurveTo(-82, -86, -46, -106);
  ctx.lineTo(-20, -122);
  ctx.lineTo(20, -122);
  ctx.lineTo(46, -106);
  ctx.quadraticCurveTo(82, -86, 92, -34);
  ctx.lineTo(100, 2);
  ctx.closePath(); fs(ctx, bodyG, OL, 7);

  // 衣服撞色拼接
  ctx.beginPath();
  ctx.moveTo(-30, -118); ctx.lineTo(-44, -70); ctx.lineTo(-62, -52); ctx.lineTo(-92, -34); ctx.lineTo(-100, 2); ctx.lineTo(-54, 2); ctx.lineTo(-40, -64); ctx.closePath();
  fs(ctx, char.outfit2, OL, 5);
  ctx.beginPath();
  ctx.moveTo(30, -118); ctx.lineTo(44, -70); ctx.lineTo(62, -52); ctx.lineTo(92, -34); ctx.lineTo(100, 2); ctx.lineTo(54, 2); ctx.lineTo(40, -64); ctx.closePath();
  fs(ctx, char.outfit2, OL, 5);
  // 拉链与胸口星星
  ctx.beginPath(); ctx.moveTo(0, -116); ctx.lineTo(0, 2); ls(ctx, OL, 4);
  for (let i = 0; i < 4; i++) { const y = -100 + i * 26; rr(ctx, -5, y, 10, 13, 3); fs(ctx, char.color2, OL, 2.5); }
  star(ctx, -26, -76, 14, 6); fs(ctx, char.accent, OL, 3.5);
  // 领口
  ctx.beginPath(); ctx.moveTo(-26, -120); ctx.quadraticCurveTo(0, -96, 26, -120); ls(ctx, OL, 7);
  ctx.beginPath(); ctx.moveTo(-22, -118); ctx.quadraticCurveTo(0, -100, 22, -118); ls(ctx, char.color2, 4);

  // 脖子
  rr(ctx, -18, -138, 36, 30, 12); fs(ctx, char.skinShade, OL, 6);

  // ---------- 头部 ----------
  const cy = -196;

  // 后层头发 / 兜帽
  drawBackHairFront(ctx, char, cy, time);

  // 耳朵
  if (char.style !== 'panda' && char.style !== 'cool') {
    for (const s of [-1, 1]) {
      ctx.beginPath(); ctx.arc(s * 86, cy + 8, 17, 0, Math.PI * 2); fs(ctx, char.skin, OL, 7);
      ctx.beginPath(); ctx.arc(s * 86, cy + 8, 7, 0, Math.PI * 2); fs(ctx, char.skinShade, null);
    }
  }

  // 脸
  const faceG = ctx.createRadialGradient(-24, cy - 32, 12, 0, cy, 102);
  faceG.addColorStop(0, '#fff3e6');
  faceG.addColorStop(0.55, char.skin);
  faceG.addColorStop(1, char.skinShade);
  ctx.beginPath();
  ctx.ellipse(0, cy, 88, 84, 0, 0, Math.PI * 2);
  fs(ctx, faceG, OL, 8);

  // 腮红
  for (const s of [-1, 1]) {
    ctx.beginPath(); ctx.ellipse(s * 60, cy + 28, 16, 9, s * 0.15, 0, Math.PI * 2);
    fs(ctx, 'rgba(255, 120, 155, 0.46)', null);
    ctx.beginPath(); ctx.moveTo(s * 54, cy + 28); ctx.lineTo(s * 58, cy + 22); ctx.moveTo(s * 62, cy + 30); ctx.lineTo(s * 66, cy + 24); ls(ctx, 'rgba(255,120,155,0.5)', 3);
  }

  // 眼睛
  drawFrontEyes(ctx, char, cy, expr, opts);

  // 鼻子与嘴巴
  ctx.beginPath(); ctx.arc(0, cy + 24, 2.4, 0, Math.PI * 2); fs(ctx, 'rgba(190,120,100,0.7)', null);
  drawMouth(ctx, char, cy + 44, expr);

  // 前层头发 / 头饰
  drawFrontHair(ctx, char, cy, time, expr);

  // 表情贴纸 / 汗滴
  if (expr === 'defeat') {
    ctx.save(); ctx.translate(80, cy - 56);
    ctx.beginPath(); ctx.moveTo(0, -14); ctx.quadraticCurveTo(12, 2, 0, 12); ctx.quadraticCurveTo(-12, 2, 0, -14); ctx.closePath(); fs(ctx, '#8fe3ff', OL, 4);
    ctx.beginPath(); ctx.arc(-3, 2, 2.5, 0, Math.PI * 2); fs(ctx, '#fff', null);
    ctx.restore();
  } else if (expr === 'happy') {
    // 小星星闪光
    const tw = 0.8 + 0.2 * Math.sin(time * 6);
    for (const [sx, sy, sz] of [[-94, cy - 78, 12], [96, cy - 36, 9], [-104, cy + 6, 6]]) {
      ctx.save(); ctx.globalAlpha = tw; star(ctx, sx, sy, sz, sz * 0.42, 4, 0.4); fs(ctx, '#fff3a8', char.accent, 2.5); ctx.restore();
    }
  }

  ctx.restore();
}

function drawScarfFront(ctx, char, time) {
  const s1 = Math.sin(time * 6);
  const s2 = Math.sin(time * 6 + 1.4);
  for (const s of [-1, 1]) {
    ctx.beginPath();
    ctx.moveTo(s * 26, -116);
    ctx.quadraticCurveTo(s * 70, -122 + s1 * 4, s * 112, -94 + s2 * 8);
    ctx.quadraticCurveTo(s * 88, -94 + s2 * 6, s * 84, -70 + s1 * 4);
    ctx.quadraticCurveTo(s * 62, -96, s * 28, -98);
    ctx.closePath(); fs(ctx, char.accent, OL, 6);
    ctx.beginPath(); ctx.moveTo(s * 40, -110); ctx.quadraticCurveTo(s * 74, -112, s * 102, -96 + s2 * 4); ls(ctx, 'rgba(255,255,255,0.45)', 4);
  }
}

function drawBackHairFront(ctx, char, cy, time) {
  if (char.style === 'flame') {
    // 脑后翘起的发簇
    const pts = [[-76, -34, -116, -52, -74, -4], [76, -34, 116, -52, 74, -4], [-62, -70, -96, -108, -42, -84], [62, -70, 96, -108, 42, -84]];
    for (const [x1, y1, x2, y2, x3, y3] of pts) {
      ctx.beginPath(); ctx.moveTo(x1, cy + y1); ctx.quadraticCurveTo(x2, cy + y2, x3, cy + y3); ctx.closePath(); fs(ctx, char.hair, OL, 7);
    }
  } else if (char.style === 'mint') {
    // 薄荷双马尾（在头两侧）
    const sw = Math.sin(time * 4) * 8;
    for (const s of [-1, 1]) {
      ctx.beginPath();
      ctx.moveTo(s * 68, cy - 34);
      ctx.quadraticCurveTo(s * 132, cy - 46 + sw * 0.3, s * 128 + sw * 0.4, cy + 42);
      ctx.quadraticCurveTo(s * 122, cy + 92, s * 86 + sw * 0.5, cy + 112);
      ctx.quadraticCurveTo(s * 100, cy + 70, s * 74, cy + 42);
      ctx.closePath(); fs(ctx, char.hair, OL, 7);
      ctx.beginPath(); ctx.moveTo(s * 100, cy - 10); ctx.quadraticCurveTo(s * 116, cy + 28, s * 100, cy + 78); ls(ctx, 'rgba(255,255,255,0.42)', 7);
    }
  } else if (char.style === 'star') {
    // 蓬松的后发
    ctx.beginPath(); ctx.ellipse(0, cy + 10, 104, 96, 0, 0, Math.PI * 2); fs(ctx, char.hair, OL, 8);
    for (const s of [-1, 1]) {
      ctx.beginPath(); ctx.moveTo(s * 86, cy + 20); ctx.quadraticCurveTo(s * 112, cy + 72, s * 72, cy + 104); ctx.quadraticCurveTo(s * 78, cy + 64, s * 66, cy + 48); ctx.closePath(); fs(ctx, char.hair, OL, 7);
    }
  } else if (char.style === 'panda') {
    // 熊猫兜帽
    for (const s of [-1, 1]) {
      ctx.beginPath(); ctx.arc(s * 74, cy - 74, 34, 0, Math.PI * 2); fs(ctx, '#2b2645', OL, 8);
      ctx.beginPath(); ctx.arc(s * 74, cy - 74, 15, 0, Math.PI * 2); fs(ctx, '#4a436c', null);
    }
    ctx.beginPath(); ctx.ellipse(0, cy, 106, 102, 0, 0, Math.PI * 2); fs(ctx, '#fff8ee', OL, 8);
    ctx.beginPath(); ctx.ellipse(0, cy + 6, 92, 88, 0, 0, Math.PI * 2); fs(ctx, '#f3e7d6', null);
  } else if (char.style === 'cool') {
    ctx.beginPath(); ctx.ellipse(0, cy + 4, 100, 94, 0, 0, Math.PI * 2); fs(ctx, char.hair, OL, 8);
  } else if (char.style === 'peach') {
    ctx.beginPath(); ctx.ellipse(0, cy + 8, 100, 94, 0, 0, Math.PI * 2); fs(ctx, char.hair, OL, 8);
    // 高丸子
    for (const s of [-1, 1]) {
      ctx.beginPath(); ctx.arc(s * 62, cy - 94, 34, 0, Math.PI * 2); fs(ctx, char.hair, OL, 8);
      ctx.beginPath(); ctx.arc(s * 62 - 10, cy - 104, 15, -2.6, -1.0); ls(ctx, 'rgba(255,255,255,0.45)', 6);
    }
    // 低位小马尾
    for (const s of [-1, 1]) {
      ctx.beginPath(); ctx.ellipse(s * 106, cy + 56, 26, 44, s * 0.3, 0, Math.PI * 2); fs(ctx, char.hair, OL, 7);
    }
  }
}

function drawFrontEyes(ctx, char, cy, expr, opts) {
  const ey = cy + 2;
  for (const s of [-1, 1]) {
    const ex = s * 36;
    ctx.save();
    ctx.translate(ex, ey);
    // 眼白
    ctx.beginPath(); ctx.ellipse(0, 0, 23, 28, 0, 0, Math.PI * 2); fs(ctx, '#fffaf2', OL, 5.5);
    // 虹膜
    const iris = ctx.createLinearGradient(0, -20, 0, 24);
    iris.addColorStop(0, char.eye);
    iris.addColorStop(0.65, char.color2);
    iris.addColorStop(1, '#fff0b8');
    ctx.beginPath(); ctx.ellipse(0, 3, 17, 23, 0, 0, Math.PI * 2); fs(ctx, iris, OL, 3.5);
    // 瞳孔
    ctx.beginPath(); ctx.ellipse(0, 5, 9, 13, 0, 0, Math.PI * 2); fs(ctx, '#23142f', null);
    // 高光
    ctx.beginPath(); ctx.arc(-6, -7, 6.5, 0, Math.PI * 2); fs(ctx, '#ffffff', null);
    ctx.beginPath(); ctx.arc(7, 12, 3.2, 0, Math.PI * 2); fs(ctx, 'rgba(255,255,255,0.9)', null);
    if (expr === 'happy') {
      ctx.save(); ctx.globalAlpha = 0.9; star(ctx, 5, -8, 5.5, 2.4, 4, 0.3); fs(ctx, '#fffbe0', null); ctx.restore();
    }
    // 上睫毛
    ctx.beginPath(); ctx.moveTo(-24, -12); ctx.quadraticCurveTo(-14, -32, 12, -29); ctx.quadraticCurveTo(22, -27, 25, -14); ls(ctx, OL, 7);
    // 外眼角睫毛
    ctx.beginPath(); ctx.moveTo(s * 22, -18); ctx.lineTo(s * 31, -25); ls(ctx, OL, 5);
    // 下眼线
    ctx.beginPath(); ctx.moveTo(-12, 25); ctx.quadraticCurveTo(0, 29, 12, 25); ls(ctx, OL, 3.5);
    // 眼皮（酷酷的 / 没精神）
    if (expr === 'defeat') {
      ctx.beginPath(); ctx.moveTo(-24, -15); ctx.lineTo(24, -18); ls(ctx, char.skin, 10);
      ctx.beginPath(); ctx.moveTo(-24, -18); ctx.lineTo(24, -21); ls(ctx, OL, 6);
    } else if (char.style === 'cool' || opts.expression === 'cool') {
      ctx.beginPath(); ctx.moveTo(-25, -16); ctx.lineTo(25, -11); ls(ctx, OL, 7);
    }
    ctx.restore();

    // 眉毛
    ctx.save();
    ctx.translate(s * 37, cy - 36);
    const tilt = expr === 'defeat' ? s * 0.22 : char.style === 'cool' ? -s * 0.28 : expr === 'happy' ? s * -0.05 : s * 0.12;
    ctx.rotate(tilt);
    ctx.beginPath(); ctx.moveTo(-15, 2); ctx.quadraticCurveTo(0, -5, 15, 1); ls(ctx, OL, 6);
    ctx.restore();
  }
}

function drawMouth(ctx, char, my, expr) {
  if (expr === 'defeat') {
    ctx.beginPath(); ctx.moveTo(-14, my); ctx.quadraticCurveTo(-7, my + 6, 0, my); ctx.quadraticCurveTo(7, my - 6, 14, my); ls(ctx, OL, 5.5);
    return;
  }
  if (char.style === 'cool' && expr !== 'happy') {
    ctx.beginPath(); ctx.moveTo(-13, my + 2); ctx.quadraticCurveTo(2, my + 10, 16, my - 2); ls(ctx, OL, 5.5);
    return;
  }
  if (expr === 'happy') {
    // 张嘴笑
    ctx.beginPath();
    ctx.moveTo(-17, my - 4);
    ctx.quadraticCurveTo(0, my - 1, 17, my - 4);
    ctx.quadraticCurveTo(15, my + 19, 0, my + 20);
    ctx.quadraticCurveTo(-15, my + 19, -17, my - 4);
    ctx.closePath(); fs(ctx, '#8e3143', OL, 5);
    ctx.beginPath(); ctx.ellipse(0, my + 13, 10, 6, 0, 0, Math.PI * 2); fs(ctx, '#ff8a9a', null);
    // 小虎牙
    ctx.beginPath(); ctx.moveTo(8, my + 0.5); ctx.lineTo(12, my + 6); ctx.lineTo(4, my + 4); ctx.closePath(); fs(ctx, '#fffaf2', OL, 2);
  } else {
    ctx.beginPath(); ctx.moveTo(-13, my); ctx.quadraticCurveTo(0, my + 11, 13, my); ls(ctx, OL, 5.5);
    ctx.beginPath(); ctx.moveTo(-8, my + 4); ctx.quadraticCurveTo(0, my + 8, 8, my + 4); ls(ctx, 'rgba(255,255,255,0.3)', 3);
  }
}

function drawFrontHair(ctx, char, cy, time, expr) {
  if (char.style === 'flame') {
    // 刺猬刘海
    const hairG = ctx.createLinearGradient(0, cy - 100, 0, cy - 10);
    hairG.addColorStop(0, char.hair); hairG.addColorStop(1, char.hair2);
    ctx.beginPath();
    ctx.moveTo(-82, cy - 10);
    ctx.quadraticCurveTo(-106, cy - 62, -72, cy - 96);
    ctx.quadraticCurveTo(-52, cy - 122, -14, cy - 116);
    ctx.quadraticCurveTo(10, cy - 132, 38, cy - 114);
    ctx.quadraticCurveTo(76, cy - 116, 88, cy - 70);
    ctx.quadraticCurveTo(102, cy - 34, 82, cy - 10);
    ctx.quadraticCurveTo(74, cy - 56, 48, cy - 66);
    ctx.quadraticCurveTo(42, cy - 42, 24, cy - 30);
    ctx.quadraticCurveTo(22, cy - 58, 2, cy - 72);
    ctx.quadraticCurveTo(-8, cy - 44, -28, cy - 28);
    ctx.quadraticCurveTo(-28, cy - 56, -48, cy - 68);
    ctx.quadraticCurveTo(-58, cy - 44, -82, cy - 10);
    ctx.closePath(); fs(ctx, hairG, OL, 8);
    // 挑染火苗
    ctx.beginPath(); ctx.moveTo(-50, cy - 84); ctx.quadraticCurveTo(-20, cy - 108, 16, cy - 102); ls(ctx, char.hair2, 11);
    ctx.beginPath(); ctx.moveTo(48, cy - 90); ctx.quadraticCurveTo(64, cy - 78, 70, cy - 60); ls(ctx, char.hair2, 10);
    ctx.beginPath(); ctx.moveTo(-52, cy - 86); ctx.quadraticCurveTo(-24, cy - 106, 10, cy - 100); ls(ctx, 'rgba(255,255,255,0.4)', 4);
    // 额头护目镜
    rr(ctx, -86, cy - 118, 172, 22, 10); fs(ctx, '#332c56', OL, 6);
    for (const s of [-1, 1]) {
      ctx.beginPath(); ctx.arc(s * 34, cy - 108, 23, 0, Math.PI * 2); fs(ctx, char.color2, OL, 6);
      ctx.beginPath(); ctx.arc(s * 34, cy - 108, 14, 0, Math.PI * 2); fs(ctx, char.color, OL, 4);
      ctx.beginPath(); ctx.arc(s * 34 - 7, cy - 115, 6, 0, Math.PI * 2); fs(ctx, 'rgba(255,255,255,0.85)', null);
    }
    rr(ctx, -10, cy - 116, 20, 18, 6); fs(ctx, '#8a93b8', OL, 4);
    // 头顶火焰呆毛
    const wav = Math.sin(time * 5) * 4;
    ctx.beginPath();
    ctx.moveTo(-20, cy - 108);
    ctx.quadraticCurveTo(-30, cy - 148, 2 + wav, cy - 158);
    ctx.quadraticCurveTo(4, cy - 134, 22, cy - 140);
    ctx.quadraticCurveTo(26, cy - 116, 16, cy - 106);
    ctx.closePath(); fs(ctx, char.hair2, OL, 7);
    ctx.beginPath(); ctx.moveTo(-6, cy - 116); ctx.quadraticCurveTo(-2, cy - 140, 6 + wav, cy - 146); ls(ctx, char.hair, 7);
    // 侧边发簇
    for (const s of [-1, 1]) {
      ctx.beginPath(); ctx.moveTo(s * 76, cy - 20); ctx.quadraticCurveTo(s * 100, cy + 4, s * 88, cy + 34); ctx.quadraticCurveTo(s * 72, cy + 12, s * 68, cy - 4); ctx.closePath(); fs(ctx, char.hair, OL, 7);
    }
  } else if (char.style === 'mint') {
    const hairG = ctx.createLinearGradient(0, cy - 110, 0, cy - 20);
    hairG.addColorStop(0, char.hair); hairG.addColorStop(1, char.hair2);
    // 刘海主体
    ctx.beginPath();
    ctx.moveTo(-84, cy - 6);
    ctx.quadraticCurveTo(-106, cy - 64, -68, cy - 98);
    ctx.quadraticCurveTo(-30, cy - 130, 22, cy - 118);
    ctx.quadraticCurveTo(72, cy - 112, 88, cy - 66);
    ctx.quadraticCurveTo(102, cy - 34, 84, cy - 6);
    ctx.quadraticCurveTo(80, cy - 44, 62, cy - 58);
    ctx.quadraticCurveTo(46, cy - 36, 28, cy - 32);
    ctx.quadraticCurveTo(30, cy - 54, 14, cy - 70);
    ctx.quadraticCurveTo(-8, cy - 36, -30, cy - 30);
    ctx.quadraticCurveTo(-26, cy - 54, -46, cy - 68);
    ctx.quadraticCurveTo(-64, cy - 42, -84, cy - 6);
    ctx.closePath(); fs(ctx, hairG, OL, 8);
    // 高光
    ctx.beginPath(); ctx.moveTo(-46, cy - 88); ctx.quadraticCurveTo(-16, cy - 110, 18, cy - 104); ls(ctx, 'rgba(255,255,255,0.48)', 8);
    ctx.beginPath(); ctx.moveTo(42, cy - 92); ctx.quadraticCurveTo(58, cy - 82, 66, cy - 66); ls(ctx, char.hair2, 9);
    // 侧发
    for (const s of [-1, 1]) {
      ctx.beginPath(); ctx.moveTo(s * 78, cy - 24); ctx.quadraticCurveTo(s * 102, cy + 8, s * 86, cy + 48); ctx.quadraticCurveTo(s * 74, cy + 20, s * 68, cy - 2); ctx.closePath(); fs(ctx, char.hair, OL, 7);
    }
    // 双马尾蝴蝶结
    bow(ctx, -82, cy - 40, 26, char.color2, -0.3);
    bow(ctx, 82, cy - 40, 26, char.color2, 0.3);
    // 叶子发夹（别在侧发上）
    ctx.save(); ctx.translate(-64, cy - 66); ctx.rotate(-0.95);
    ctx.beginPath(); ctx.moveTo(0, 0); ctx.quadraticCurveTo(12, -16, 26, -5); ctx.quadraticCurveTo(14, 9, 0, 0); ctx.closePath(); fs(ctx, '#eaffd9', OL, 5);
    ctx.beginPath(); ctx.moveTo(2, 0); ctx.quadraticCurveTo(11, -5, 21, -5); ls(ctx, '#7fd6b0', 2.5);
    ctx.restore();
  } else if (char.style === 'star') {
    const hairG = ctx.createLinearGradient(0, cy - 112, 0, cy - 20);
    hairG.addColorStop(0, char.hair); hairG.addColorStop(1, char.hair2);
    // 斜刘海
    ctx.beginPath();
    ctx.moveTo(-84, cy + 2);
    ctx.quadraticCurveTo(-104, cy - 62, -66, cy - 98);
    ctx.quadraticCurveTo(-24, cy - 130, 28, cy - 118);
    ctx.quadraticCurveTo(74, cy - 108, 88, cy - 62);
    ctx.quadraticCurveTo(100, cy - 30, 84, cy + 2);
    ctx.quadraticCurveTo(78, cy - 48, 52, cy - 62);
    ctx.quadraticCurveTo(18, cy - 32, -16, cy - 26);
    ctx.quadraticCurveTo(-28, cy - 52, -48, cy - 72);
    ctx.quadraticCurveTo(-66, cy - 42, -84, cy + 2);
    ctx.closePath(); fs(ctx, hairG, OL, 8);
    ctx.beginPath(); ctx.moveTo(-48, cy - 92); ctx.quadraticCurveTo(-8, cy - 114, 30, cy - 102); ls(ctx, 'rgba(255,255,255,0.45)', 8);
    ctx.beginPath(); ctx.moveTo(46, cy - 92); ctx.quadraticCurveTo(64, cy - 78, 70, cy - 58); ls(ctx, char.hair2, 10);
    for (const s of [-1, 1]) {
      ctx.beginPath(); ctx.moveTo(s * 78, cy - 22); ctx.quadraticCurveTo(s * 104, cy + 14, s * 86, cy + 54); ctx.quadraticCurveTo(s * 74, cy + 24, s * 68, cy + 2); ctx.closePath(); fs(ctx, char.hair, OL, 7);
    }
    // 星空贝雷帽
    ctx.save();
    ctx.translate(26, cy - 96); ctx.rotate(0.2);
    ctx.beginPath(); ctx.ellipse(0, 0, 68, 34, 0, 0, Math.PI * 2); fs(ctx, '#2c2070', OL, 7);
    ctx.beginPath(); ctx.ellipse(0, -10, 44, 18, 0, 0, Math.PI * 2); fs(ctx, '#3a2b8c', null);
    ctx.beginPath(); ctx.ellipse(-14, -12, 26, 9, -0.2, -2.8, -1.0); ls(ctx, 'rgba(255,255,255,0.4)', 5);
    star(ctx, -30, 2, 12, 5); fs(ctx, '#ffe36b', OL, 3.5);
    star(ctx, 12, -8, 8, 3.5, 5, -1.2); fs(ctx, '#ffe36b', OL, 3);
    ctx.beginPath(); ctx.arc(34, 8, 4, 0, Math.PI * 2); fs(ctx, '#9fe8ff', null);
    // 帽顶小星星
    star(ctx, 44, -38, 14, 6, 5, 0.2); fs(ctx, char.color2, OL, 4.5);
    ctx.restore();
    // 星形发夹
    star(ctx, -60, cy - 50, 17, 7.2, 5, -1.3); fs(ctx, char.color2, OL, 5);
    star(ctx, 80, cy - 44, 11, 4.8, 5, -1.5); fs(ctx, '#ffe36b', OL, 4);
    // 脸颊小星星
    ctx.save(); ctx.globalAlpha = 0.85; star(ctx, 62, cy + 34, 7, 3, 5); fs(ctx, '#fff3a8', null); ctx.restore();
  } else if (char.style === 'panda') {
    // 兜帽边缘（在脸外围形成白色轮廓）
    ctx.save();
    ctx.beginPath(); ctx.arc(0, cy, 102, Math.PI * 0.96, Math.PI * 2.04);
    ls(ctx, OL, 34); ctx.beginPath(); ctx.arc(0, cy, 102, Math.PI * 0.96, Math.PI * 2.04); ls(ctx, '#fff8ee', 24);
    ctx.restore();
    // 兜帽上的小熊猫耳朵贴片
    for (const s of [-1, 1]) {
      ctx.save(); ctx.translate(s * 78, cy - 66); ctx.rotate(s * 0.5);
      ctx.beginPath(); ctx.ellipse(0, 0, 18, 22, 0, 0, Math.PI * 2); fs(ctx, '#2b2645', null);
      ctx.beginPath(); ctx.arc(-3 * s, -6, 5, 0, Math.PI * 2); fs(ctx, '#fff', null);
      ctx.restore();
    }
    // 金色刘海从兜帽里露出来
    const hairG = ctx.createLinearGradient(0, cy - 110, 0, cy - 40);
    hairG.addColorStop(0, char.hair); hairG.addColorStop(1, char.hair2);
    ctx.beginPath();
    ctx.moveTo(-62, cy - 68);
    ctx.quadraticCurveTo(-36, cy - 96, 0, cy - 94);
    ctx.quadraticCurveTo(38, cy - 96, 62, cy - 68);
    ctx.quadraticCurveTo(44, cy - 72, 30, cy - 54);
    ctx.quadraticCurveTo(18, cy - 74, 0, cy - 76);
    ctx.quadraticCurveTo(-18, cy - 74, -30, cy - 54);
    ctx.quadraticCurveTo(-44, cy - 72, -62, cy - 68);
    ctx.closePath(); fs(ctx, hairG, OL, 7);
    ctx.beginPath(); ctx.moveTo(-34, cy - 82); ctx.quadraticCurveTo(-10, cy - 92, 14, cy - 88); ls(ctx, 'rgba(255,255,255,0.5)', 6);
    // 蝴蝶结
    bow(ctx, 62, cy - 86, 24, char.color2, 0.35);
    // 兜帽抽绳小绒球
    for (const s of [-1, 1]) {
      ctx.beginPath(); ctx.moveTo(s * 56, cy + 62); ctx.lineTo(s * 60, cy + 92); ls(ctx, OL, 5);
      ctx.beginPath(); ctx.moveTo(s * 56, cy + 62); ctx.lineTo(s * 60, cy + 92); ls(ctx, char.color2, 3);
      ctx.beginPath(); ctx.arc(s * 60, cy + 96, 8, 0, Math.PI * 2); fs(ctx, char.color2, OL, 4);
    }
  } else if (char.style === 'cool') {
    const hairG = ctx.createLinearGradient(0, cy - 112, 0, cy - 10);
    hairG.addColorStop(0, '#3b3960'); hairG.addColorStop(1, char.hair);
    // 斜扫刘海
    ctx.beginPath();
    ctx.moveTo(-84, cy + 4);
    ctx.quadraticCurveTo(-102, cy - 60, -66, cy - 98);
    ctx.quadraticCurveTo(-26, cy - 128, 26, cy - 116);
    ctx.quadraticCurveTo(76, cy - 106, 90, cy - 54);
    ctx.quadraticCurveTo(98, cy - 24, 86, cy + 6);
    ctx.quadraticCurveTo(82, cy - 46, 58, cy - 66);
    ctx.quadraticCurveTo(34, cy - 34, -6, cy - 22);
    ctx.quadraticCurveTo(-34, cy - 40, -56, cy - 72);
    ctx.quadraticCurveTo(-68, cy - 40, -84, cy + 4);
    ctx.closePath(); fs(ctx, hairG, OL, 8);
    // 银色挑染
    ctx.beginPath(); ctx.moveTo(-20, cy - 106); ctx.quadraticCurveTo(34, cy - 100, 58, cy - 62); ls(ctx, char.hair2, 11);
    ctx.beginPath(); ctx.moveTo(-12, cy - 104); ctx.quadraticCurveTo(34, cy - 98, 56, cy - 66); ls(ctx, 'rgba(255,255,255,0.5)', 3.5);
    // 侧发
    for (const s of [-1, 1]) {
      ctx.beginPath(); ctx.moveTo(s * 78, cy - 20); ctx.quadraticCurveTo(s * 104, cy + 16, s * 82, cy + 54); ctx.quadraticCurveTo(s * 74, cy + 22, s * 68, cy + 2); ctx.closePath(); fs(ctx, char.hair, OL, 7);
    }
    // 耳机
    ctx.beginPath(); ctx.arc(0, cy - 2, 102, Math.PI * 1.08, Math.PI * 1.92); ls(ctx, OL, 22);
    ctx.beginPath(); ctx.arc(0, cy - 2, 102, Math.PI * 1.08, Math.PI * 1.92); ls(ctx, '#d7e0ff', 13);
    for (const s of [-1, 1]) {
      ctx.beginPath(); ctx.arc(s * 88, cy + 6, 25, 0, Math.PI * 2); fs(ctx, '#cbd5ff', OL, 7);
      ctx.beginPath(); ctx.arc(s * 88, cy + 6, 12, 0, Math.PI * 2); fs(ctx, char.colorDark, OL, 4);
      ctx.beginPath(); ctx.arc(s * 88, cy + 6, 4, 0, Math.PI * 2); fs(ctx, char.color2, null);
    }
    // 光环
    ctx.save();
    ctx.shadowColor = '#ffe36b'; ctx.shadowBlur = 20;
    ctx.beginPath(); ctx.ellipse(0, cy - 138 + Math.sin(time * 3) * 3, 52, 12, 0, 0, Math.PI * 2); ls(ctx, '#ffe36b', 9);
    ctx.restore();
    ctx.beginPath(); ctx.ellipse(0, cy - 138 + Math.sin(time * 3) * 3, 52, 12, 0, 0, Math.PI * 2); ls(ctx, '#fff8cf', 3.5);
  } else if (char.style === 'peach') {
    const hairG = ctx.createLinearGradient(0, cy - 112, 0, cy - 20);
    hairG.addColorStop(0, char.hair); hairG.addColorStop(1, char.hair2);
    // 空气刘海
    ctx.beginPath();
    ctx.moveTo(-84, cy + 2);
    ctx.quadraticCurveTo(-104, cy - 62, -64, cy - 96);
    ctx.quadraticCurveTo(-20, cy - 126, 30, cy - 114);
    ctx.quadraticCurveTo(76, cy - 104, 88, cy - 60);
    ctx.quadraticCurveTo(98, cy - 28, 84, cy + 2);
    ctx.quadraticCurveTo(80, cy - 46, 58, cy - 62);
    ctx.quadraticCurveTo(46, cy - 38, 26, cy - 30);
    ctx.quadraticCurveTo(24, cy - 56, 6, cy - 72);
    ctx.quadraticCurveTo(-12, cy - 40, -34, cy - 30);
    ctx.quadraticCurveTo(-34, cy - 56, -52, cy - 68);
    ctx.quadraticCurveTo(-66, cy - 40, -84, cy + 2);
    ctx.closePath(); fs(ctx, hairG, OL, 8);
    ctx.beginPath(); ctx.moveTo(-48, cy - 90); ctx.quadraticCurveTo(-12, cy - 110, 22, cy - 104); ls(ctx, 'rgba(255,255,255,0.5)', 8);
    ctx.beginPath(); ctx.moveTo(40, cy - 92); ctx.quadraticCurveTo(60, cy - 80, 68, cy - 58); ls(ctx, char.hair2, 9);
    for (const s of [-1, 1]) {
      ctx.beginPath(); ctx.moveTo(s * 78, cy - 22); ctx.quadraticCurveTo(s * 100, cy + 10, s * 86, cy + 44); ctx.quadraticCurveTo(s * 74, cy + 20, s * 68, cy + 0); ctx.closePath(); fs(ctx, char.hair, OL, 7);
      bow(ctx, s * 68, cy - 92, 22, char.color2, s * 0.35);
    }
    // 汽水糖发卡
    ctx.beginPath(); ctx.arc(-58, cy - 40, 14, 0, Math.PI * 2); fs(ctx, char.color2, OL, 5);
    ctx.beginPath(); ctx.arc(-62, cy - 44, 4.5, 0, Math.PI * 2); fs(ctx, '#fff', null);
  }
}

// =====================================================================
// 3. 离屏渲染辅助
// =====================================================================

export function getKartSprite(char) {
  const W = 380, H = 336, anchorX = 190, anchorY = 320, RES = 2;
  const cv = document.createElement('canvas');
  cv.width = W * RES; cv.height = H * RES;
  const ctx = cv.getContext('2d');
  ctx.scale(RES, RES);
  ctx.translate(anchorX, anchorY);
  drawKartRear(ctx, char, { shadow: true, time: 0, steer: 0, boost: 0 });
  return { canvas: cv, w: W, h: H, anchorX, anchorY };
}

export function paintPortrait(canvas, char, opts = {}) {
  const size = opts.size || 340;
  const res = opts.res || 2;
  canvas.width = size * res; canvas.height = size * res;
  const ctx = canvas.getContext('2d');
  ctx.setTransform(1, 0, 0, 1, 0, 0);
  ctx.clearRect(0, 0, canvas.width, canvas.height);
  const k = size / 340;
  ctx.scale(res * k, res * k);
  ctx.translate(170, 326);
  drawChibiFront(ctx, char, opts);
}

export { rr, fs, ls, star, heart, bow };
