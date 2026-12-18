// 星糖飞车 · 场景美术（全部程序化 Canvas 绘制）
// 包含：四种主题的路边道具、起终点龙门架、星糖金币、远景/中景视差条带

import { PROP_SIZE } from './tracks.js';

const OL = '#241a3b';
const RES = 2;
const BG_RES = 1.5;
const BG_W = 1800, BG_H = 360;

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
function glow(ctx, x, y, r, rgb, a = 0.7) {
  const g = ctx.createRadialGradient(x, y, 0, x, y, r);
  g.addColorStop(0, `rgba(${rgb},${a})`);
  g.addColorStop(0.45, `rgba(${rgb},${a * 0.4})`);
  g.addColorStop(1, `rgba(${rgb},0)`);
  ctx.fillStyle = g;
  ctx.beginPath(); ctx.arc(x, y, r, 0, Math.PI * 2); ctx.fill();
}
function rngFrom(seed) {
  let a = seed >>> 0;
  return () => { a |= 0; a = (a + 0x6d2b79f5) | 0; let t = Math.imul(a ^ (a >>> 15), 1 | a); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
}
function poly(ctx, pts) {
  ctx.beginPath();
  pts.forEach(([x, y], i) => (i ? ctx.lineTo(x, y) : ctx.moveTo(x, y)));
  ctx.closePath();
}

// =====================================================================
// 道具绘制：每种道具使用逻辑宽度 w，高度由宽高比决定
// =====================================================================

const PROPS = {
  // ------------------------- 霓虹环城 -------------------------
  neon_lamp: {
    aspect: 2.5,
    draw(ctx, w, h) {
      glow(ctx, 148, 136, 86, '80,230,255', 0.5);
      // 底座
      poly(ctx, [[78, h - 4], [122, h - 4], [112, h - 36], [88, h - 36]]); fs(ctx, '#2b2456', OL, 6);
      // 灯杆
      rr(ctx, 90, 140, 20, h - 170, 8); fs(ctx, '#352d66', OL, 6);
      rr(ctx, 97, 160, 6, h - 210, 3); fs(ctx, '#55efff', null);
      // 弯臂
      ctx.beginPath(); ctx.moveTo(100, 152); ctx.quadraticCurveTo(104, 104, 152, 112); ls(ctx, OL, 17); ctx.beginPath(); ctx.moveTo(100, 152); ctx.quadraticCurveTo(104, 104, 152, 112); ls(ctx, '#4a3f86', 9);
      // 灯头
      rr(ctx, 128, 108, 60, 30, 14); fs(ctx, '#43387c', OL, 6);
      rr(ctx, 136, 132, 44, 12, 6); fs(ctx, '#baf7ff', OL, 5);
      ctx.save(); ctx.globalCompositeOperation = 'lighter';
      const g = ctx.createRadialGradient(158, 144, 4, 158, 160, 80);
      g.addColorStop(0, 'rgba(120,240,255,0.55)'); g.addColorStop(1, 'rgba(120,240,255,0)');
      ctx.fillStyle = g; poly(ctx, [[136, 142], [180, 142], [214, 250], [102, 250]]); ctx.fill();
      ctx.restore();
      // 灯杆发光环
      rr(ctx, 84, 330, 32, 10, 5); fs(ctx, '#ff5fa2', OL, 4);
      rr(ctx, 84, 240, 32, 10, 5); fs(ctx, '#55efff', OL, 4);
    },
  },
  neon_holoTree: {
    aspect: 1.9,
    draw(ctx, w, h) {
      // 树干
      ctx.beginPath(); ctx.moveTo(84, h - 4); ctx.quadraticCurveTo(92, h - 80, 96, 150); ctx.lineTo(110, 150); ctx.quadraticCurveTo(112, h - 80, 122, h - 4); ctx.closePath(); fs(ctx, '#3d2a70', OL, 7);
      for (const [y, c] of [[h - 44, '#ff5fa2'], [h - 86, '#3ee8ff'], [h - 128, '#ff5fa2']]) { rr(ctx, 88, y, 24, 9, 4); fs(ctx, c, OL, 4); }
      // 霓虹棕榈叶
      const leaves = [
        { tx: 42, ty: 76, cx: 56, cy: 118, c: '#3ee8ff', c2: '#2ab6e8' },
        { tx: 158, ty: 70, cx: 144, cy: 118, c: '#3ee8ff', c2: '#2ab6e8' },
        { tx: 72, ty: 24, cx: 84, cy: 108, c: '#ff6fb5', c2: '#d84190' },
        { tx: 132, ty: 28, cx: 118, cy: 108, c: '#a77bff', c2: '#744ee0' },
        { tx: 26, ty: 132, cx: 62, cy: 140, c: '#7b6cff', c2: '#5a4be0' },
        { tx: 174, ty: 134, cx: 138, cy: 140, c: '#7b6cff', c2: '#5a4be0' },
      ];
      for (const l of leaves) {
        ctx.beginPath(); ctx.moveTo(100, 152);
        ctx.quadraticCurveTo(l.cx, l.cy - 34, l.tx, l.ty);
        ctx.quadraticCurveTo((l.cx + l.tx) / 2 + (l.tx < 100 ? 10 : -10), (l.cy + l.ty) / 2 + 16, 100, 152);
        ctx.closePath(); fs(ctx, l.c, OL, 6);
        ctx.beginPath(); ctx.moveTo(100, 152); ctx.quadraticCurveTo(l.cx, l.cy - 20, l.tx, l.ty); ls(ctx, 'rgba(255,255,255,0.45)', 4);
      }
      ctx.beginPath(); ctx.arc(100, 146, 20, 0, Math.PI * 2); fs(ctx, '#fff1a8', OL, 6);
      glow(ctx, 100, 140, 44, '255,230,120', 0.55);
      for (const [x, y, r] of [[56, 46, 4], [144, 40, 3], [30, 104, 3], [172, 110, 4], [100, 12, 3]]) { ctx.beginPath(); ctx.arc(x, y, r, 0, Math.PI * 2); fs(ctx, '#fff7c9', null); }
    },
  },
  neon_billboard: {
    aspect: 0.86,
    draw(ctx, w, h) {
      glow(ctx, 100, 66, 110, '255,95,162', 0.35);
      for (const x of [42, 140]) { rr(ctx, x, 108, 18, h - 110, 5); fs(ctx, '#31285f', OL, 6); rr(ctx, x - 10, h - 16, 38, 12, 5); fs(ctx, '#3b3170', OL, 5); }
      rr(ctx, 8, 8, 184, 110, 16); fs(ctx, '#1a1244', OL, 8);
      rr(ctx, 18, 18, 164, 90, 10); ctx.strokeStyle = '#ff5fa2'; ctx.lineWidth = 5; ctx.stroke();
      ctx.save(); ctx.shadowColor = '#ff5fa2'; ctx.shadowBlur = 12;
      ctx.fillStyle = '#ffe36e'; ctx.font = '900 46px "PingFang SC", "Microsoft YaHei", sans-serif'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
      ctx.fillText('星糖', 78, 58);
      ctx.restore();
      star(ctx, 146, 58, 24, 10); fs(ctx, '#ffe36e', OL, 4);
      ctx.fillStyle = '#3ee8ff'; ctx.font = 'italic 900 22px "Arial Black", Arial, sans-serif'; ctx.textAlign = 'center'; ctx.fillText('RUSH!', 100, 94);
      for (let i = 0; i < 8; i++) { ctx.beginPath(); ctx.arc(26 + i * 21, 118, 4, 0, Math.PI * 2); fs(ctx, i % 2 ? '#3ee8ff' : '#ffe36e', OL, 2.5); }
    },
  },
  neon_starSign: {
    aspect: 1.7,
    draw(ctx, w, h) {
      glow(ctx, 100, 88, 100, '255,220,90', 0.45);
      rr(ctx, 88, 120, 24, h - 140, 8); fs(ctx, '#342b66', OL, 7);
      rr(ctx, 74, h - 18, 52, 16, 8); fs(ctx, '#42367a', OL, 6);
      ctx.beginPath(); ctx.arc(100, 86, 66, 0, Math.PI * 2); fs(ctx, '#241a52', OL, 7);
      ctx.beginPath(); ctx.arc(100, 86, 55, 0, Math.PI * 2); ls(ctx, '#3ee8ff', 6);
      const sg = ctx.createLinearGradient(60, 40, 140, 130);
      sg.addColorStop(0, '#fff3a0'); sg.addColorStop(1, '#ffb52e');
      star(ctx, 100, 88, 52, 23, 5, -Math.PI / 2 + 0.08); fs(ctx, sg, OL, 7);
      star(ctx, 100, 88, 28, 12, 5, -Math.PI / 2 + 0.08); fs(ctx, 'rgba(255,255,255,0.4)', null);
      rr(ctx, 72, 162, 56, 26, 8); fs(ctx, '#ff5fa2', OL, 5);
      ctx.fillStyle = '#fff'; ctx.font = '900 17px "Arial Black", Arial'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.fillText('GO!', 100, 176);
    },
  },
  neon_buildingA: {
    aspect: 1.72,
    draw(ctx, w, h) {
      const rng = rngFrom(311);
      glow(ctx, 100, h - 30, 120, '120,200,255', 0.22);
      // 塔尖
      poly(ctx, [[96, 16], [104, 16], [105, 70], [95, 70]]); fs(ctx, '#463784', OL, 5);
      ctx.beginPath(); ctx.arc(100, 12, 5, 0, Math.PI * 2); fs(ctx, '#ff5fa2', OL, 3);
      rr(ctx, 62, 64, 76, 24, 6); fs(ctx, '#3a2d76', OL, 6);
      // 主体
      const g = ctx.createLinearGradient(0, 76, 0, h);
      g.addColorStop(0, '#33216f'); g.addColorStop(1, '#1c1148');
      rr(ctx, 36, 84, 128, h - 86, 8); fs(ctx, g, OL, 8);
      rr(ctx, 36, 84, 14, h - 86, 6); fs(ctx, '#4a379a', null);
      // 窗户
      for (let r = 0; r < 9; r++) for (let c = 0; c < 4; c++) {
        const lit = rng() > 0.38; const x = 60 + c * 27, y = 106 + r * 33;
        rr(ctx, x, y, 18, 21, 4); fs(ctx, lit ? (rng() > 0.5 ? '#ffe36e' : '#6ee9ff') : '#241a55', OL, 3);
      }
      // 侧面霓虹招牌
      rr(ctx, 40, 246, 26, 72, 7); fs(ctx, '#ff5fa2', OL, 5);
      ctx.fillStyle = '#fff'; ctx.font = '900 20px "PingFang SC", "Microsoft YaHei", sans-serif'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
      ctx.fillText('糖', 53, 268); ctx.fillText('果', 53, 294);
      // 底部光带
      rr(ctx, 40, h - 34, 120, 9, 4); fs(ctx, '#3ee8ff', OL, 4);
      rr(ctx, 40, h - 18, 120, 8, 4); fs(ctx, '#ff5fa2', OL, 4);
    },
  },
  neon_buildingB: {
    aspect: 2.0,
    draw(ctx, w, h) {
      const rng = rngFrom(977);
      glow(ctx, 100, 100, 110, '62,232,255', 0.3);
      poly(ctx, [[92, 10], [106, 10], [102, 88], [98, 88]]); fs(ctx, '#4a3c8c', OL, 5);
      rr(ctx, 40, 62, 120, 40, 10); fs(ctx, '#3b2b7e', OL, 7);
      // 霓虹环标志
      ctx.beginPath(); ctx.arc(100, 118, 36, 0, Math.PI * 2); fs(ctx, '#1a1046', OL, 7);
      ctx.beginPath(); ctx.arc(100, 118, 27, 0, Math.PI * 2); ls(ctx, '#3ee8ff', 8);
      ctx.beginPath(); ctx.arc(100, 118, 15, 0, Math.PI * 2); ls(ctx, '#ff5fa2', 6);
      // 主体
      const g = ctx.createLinearGradient(0, 150, 0, h);
      g.addColorStop(0, '#2c1b66'); g.addColorStop(1, '#1a0f45');
      rr(ctx, 26, 156, 148, h - 158, 8); fs(ctx, g, OL, 8);
      for (let r = 0; r < 10; r++) for (let c = 0; c < 5; c++) {
        const x = 40 + c * 26, y = 176 + r * 34; const lit = rng() > 0.42;
        rr(ctx, x, y, 18, 22, 4); fs(ctx, lit ? (rng() > 0.45 ? '#ffdf72' : '#ff7ec2') : '#20164f', OL, 3);
      }
      rr(ctx, 30, 158, 6, h - 170, 3); fs(ctx, '#ff5fa2', null);
      rr(ctx, 164, 158, 6, h - 170, 3); fs(ctx, '#3ee8ff', null);
    },
  },
  neon_buildingC: {
    aspect: 1.36,
    draw(ctx, w, h) {
      glow(ctx, 100, h - 24, 120, '255,95,162', 0.25);
      // 屋顶花园
      rr(ctx, 62, 36, 76, 46, 12); fs(ctx, '#3b2d78', OL, 7);
      rr(ctx, 84, 52, 32, 18, 6); fs(ctx, '#ffe36e', OL, 4);
      ctx.beginPath(); ctx.arc(165, 68, 22, 0, Math.PI * 2); fs(ctx, '#1e6e8f', OL, 6);
      ctx.beginPath(); ctx.arc(165, 68, 22, Math.PI * 1.05, Math.PI * 1.95); ls(ctx, '#3ee8ff', 5);
      // 主楼
      const g = ctx.createLinearGradient(0, 80, 0, h);
      g.addColorStop(0, '#2a1a63'); g.addColorStop(1, '#1a1045');
      rr(ctx, 12, 84, 176, h - 86, 16); fs(ctx, g, OL, 8);
      // 遮阳棚 + 门面
      for (let i = 0; i < 7; i++) { rr(ctx, 22 + i * 23, h - 66, 21, 22, 4); fs(ctx, i % 2 ? '#ffe36e' : '#ff5fa2', OL, 4); }
      rr(ctx, 24, h - 52, 150, 44, 8); fs(ctx, '#120b38', OL, 6);
      rr(ctx, 36, h - 44, 130, 28, 6); fs(ctx, '#3ee8ff', OL, 4);
      ctx.fillStyle = '#0f1f4e'; ctx.font = '900 20px "Arial Black", Arial'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.fillText('24H', 101, h - 29);
      // 二楼窗
      for (let i = 0; i < 4; i++) { rr(ctx, 34 + i * 37, 108, 28, 40, 8); fs(ctx, i % 2 ? '#ffdf72' : '#ff8fc8', OL, 4); rr(ctx, 40 + i * 37, 114, 8, 16, 3); fs(ctx, 'rgba(255,255,255,0.55)', null); }
      rr(ctx, 20, 168, 160, 10, 5); fs(ctx, '#ff5fa2', OL, 4);
      rr(ctx, 44, 186, 112, 44, 8); fs(ctx, '#231752', OL, 5);
      ctx.fillStyle = '#3ee8ff'; ctx.font = '900 25px "PingFang SC", "Microsoft YaHei", sans-serif'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.fillText('霓虹便利店', 100, 209);
    },
  },

  // ------------------------- 蜜糖森林 -------------------------
  candy_tree1: { aspect: 1.5, draw: (ctx, w, h) => drawCandyTree(ctx, w, h, '#ff8fb8', '#ff6f9f', '#ffd3e2') },
  candy_tree2: { aspect: 1.55, draw: (ctx, w, h) => drawCandyTree(ctx, w, h, '#6fe0c4', '#3cc6ab', '#c8f7e8') },
  candy_tree3: { aspect: 1.45, draw: (ctx, w, h) => drawCandyTree(ctx, w, h, '#ffd166', '#f5b23a', '#fff0bf') },
  candy_lollipop: {
    aspect: 2.4,
    draw(ctx, w, h) {
      // 糖棍
      rr(ctx, 91, 200, 18, h - 206, 9); fs(ctx, '#fff4dc', OL, 7);
      for (let i = 0; i < 6; i++) { const y = 232 + i * 44; poly(ctx, [[93, y], [107, y - 16], [107, y], [93, y + 16]]); fs(ctx, '#ff8fb8', null); }
      // 糖球
      const cx = 100, cy = 126, r = 96;
      glow(ctx, cx, cy, 100, '255,255,255', 0.18);
      ctx.beginPath(); ctx.arc(cx, cy, r, 0, Math.PI * 2); fs(ctx, '#fff6e8', OL, 8);
      ctx.save();
      ctx.beginPath(); ctx.arc(cx, cy, r - 5, 0, Math.PI * 2); ctx.clip();
      // 螺旋纹
      ctx.beginPath();
      for (let a = 0; a < Math.PI * 7; a += 0.12) {
        const rad = 6 + a * 4.6;
        const x = cx + Math.cos(a) * rad, y = cy + Math.sin(a) * rad;
        if (a === 0) ctx.moveTo(x, y); else ctx.lineTo(x, y);
      }
      ls(ctx, '#ff7aa8', 22);
      ctx.beginPath();
      for (let a = Math.PI; a < Math.PI * 7; a += 0.12) {
        const rad = 6 + (a - Math.PI) * 4.6;
        const x = cx + Math.cos(a) * rad, y = cy + Math.sin(a) * rad;
        if (a === Math.PI) ctx.moveTo(x, y); else ctx.lineTo(x, y);
      }
      ls(ctx, '#5fd8ff', 18);
      ctx.restore();
      ctx.beginPath(); ctx.arc(cx, cy, r, 0, Math.PI * 2); ls(ctx, OL, 8);
      // 高光
      ctx.beginPath(); ctx.arc(cx, cy, r - 17, Math.PI * 1.1, Math.PI * 1.48); ls(ctx, 'rgba(255,255,255,0.75)', 10);
      // 蝴蝶结
      for (const s of [-1, 1]) { poly(ctx, [[100, 214], [100 + s * 36, 196], [100 + s * 34, 230]]); fs(ctx, '#ff6f9f', OL, 5); }
      ctx.beginPath(); ctx.arc(100, 214, 9, 0, Math.PI * 2); fs(ctx, '#ffd166', OL, 5);
    },
  },
  candy_mushroom: {
    aspect: 1.16,
    draw(ctx, w, h) {
      // 菌柄
      ctx.beginPath(); ctx.moveTo(64, 130); ctx.quadraticCurveTo(50, 190, 58, h - 6); ctx.lineTo(142, h - 6); ctx.quadraticCurveTo(150, 190, 136, 130); ctx.closePath(); fs(ctx, '#fff2dc', OL, 8);
      // 表情
      for (const s of [-1, 1]) { ctx.beginPath(); ctx.ellipse(100 + s * 22, 176, 8, 11, 0, 0, Math.PI * 2); fs(ctx, '#2b2342', null); ctx.beginPath(); ctx.arc(100 + s * 22 - 2.5, 172, 3, 0, Math.PI * 2); fs(ctx, '#fff', null); }
      for (const s of [-1, 1]) { ctx.beginPath(); ctx.ellipse(100 + s * 42, 192, 10, 6, 0, 0, Math.PI * 2); fs(ctx, 'rgba(255,120,150,0.55)', null); }
      ctx.beginPath(); ctx.arc(100, 192, 9, 0.15 * Math.PI, 0.85 * Math.PI); ls(ctx, OL, 5);
      // 菌盖
      ctx.beginPath(); ctx.moveTo(8, 132); ctx.quadraticCurveTo(10, 24, 100, 18); ctx.quadraticCurveTo(190, 24, 192, 132); ctx.quadraticCurveTo(150, 150, 100, 140); ctx.quadraticCurveTo(50, 150, 8, 132); ctx.closePath();
      const g = ctx.createLinearGradient(0, 20, 0, 140); g.addColorStop(0, '#ff7da6'); g.addColorStop(1, '#ee4d7d');
      fs(ctx, g, OL, 8);
      // 斑点
      for (const [x, y, rx, ry, rot] of [[54, 78, 20, 15, -0.2], [118, 52, 26, 18, 0.1], [150, 102, 17, 13, 0.3], [88, 112, 13, 10, 0], [36, 118, 10, 8, -0.3]]) {
        ctx.beginPath(); ctx.ellipse(x, y, rx, ry, rot, 0, Math.PI * 2); fs(ctx, '#fff4e4', OL, 5);
      }
      ctx.beginPath(); ctx.arc(74, 46, 22, Math.PI * 1.1, Math.PI * 1.55); ls(ctx, 'rgba(255,255,255,0.5)', 8);
    },
  },
  candy_donut: {
    aspect: 0.88,
    draw(ctx, w, h) {
      drawDonut(ctx, 100, h - 62, 86, 54, 28, 16, '#f2b568', '#ff85b3', 0.2);
      drawDonut(ctx, 92, 86, 78, 50, 25, 14, '#f2b568', '#7a4a3a', 0);
      drawDonut(ctx, 128, h - 120, 62, 40, 20, 11, '#f2b568', '#ffd166', 0);
    },
  },
  candy_icecream: {
    aspect: 2.35,
    draw(ctx, w, h) {
      // 蛋筒
      poly(ctx, [[64, 232], [136, 232], [108, h - 12], [92, h - 12]]); fs(ctx, '#f2b866', OL, 8);
      ctx.save(); poly(ctx, [[64, 232], [136, 232], [108, h - 12], [92, h - 12]]); ctx.clip();
      for (let i = 0; i < 7; i++) {
        ctx.beginPath(); ctx.moveTo(50, 252 + i * 36); ctx.lineTo(150, 216 + i * 36); ls(ctx, '#c98a3c', 5);
        ctx.beginPath(); ctx.moveTo(150, 252 + i * 36); ctx.lineTo(50, 216 + i * 36); ls(ctx, '#c98a3c', 5);
      }
      ctx.restore();
      poly(ctx, [[64, 232], [136, 232], [108, h - 12], [92, h - 12]]); ls(ctx, OL, 8);
      // 冰淇淋球
      ctx.beginPath(); ctx.arc(70, 196, 46, 0, Math.PI * 2); fs(ctx, '#ff8fb8', OL, 8);
      ctx.beginPath(); ctx.arc(130, 190, 44, 0, Math.PI * 2); fs(ctx, '#ffe08a', OL, 8);
      ctx.beginPath(); ctx.arc(100, 136, 56, 0, Math.PI * 2); fs(ctx, '#8fe9d0', OL, 8);
      // 融化的奶油边
      ctx.beginPath(); ctx.moveTo(50, 150); ctx.quadraticCurveTo(66, 176, 84, 160); ctx.quadraticCurveTo(100, 186, 118, 162); ctx.quadraticCurveTo(140, 178, 150, 148); ls(ctx, '#8fe9d0', 15);
      ctx.beginPath(); ctx.arc(100, 136, 44, Math.PI * 1.05, Math.PI * 1.4); ls(ctx, 'rgba(255,255,255,0.55)', 8);
      // 樱桃
      ctx.beginPath(); ctx.moveTo(100, 82); ctx.quadraticCurveTo(104, 54, 124, 44); ls(ctx, '#7a4a3a', 6);
      ctx.beginPath(); ctx.arc(98, 86, 22, 0, Math.PI * 2); fs(ctx, '#ff4d6d', OL, 7);
      ctx.beginPath(); ctx.arc(91, 78, 7, 0, Math.PI * 2); fs(ctx, 'rgba(255,255,255,0.7)', null);
      // 彩针
      for (const [x, y, c] of [[72, 126, '#ff5f8f'], [128, 120, '#ff8a3c'], [108, 160, '#7d7bff'], [84, 152, '#ffd23f'], [138, 150, '#ff5f8f']]) { rr(ctx, x, y, 13, 5, 2.5); fs(ctx, c, OL, 3); }
    },
  },
  candy_cupcake: {
    aspect: 1.26,
    draw(ctx, w, h) {
      // 蛋糕纸杯
      poly(ctx, [[36, 140], [164, 140], [148, h - 12], [52, h - 12]]); fs(ctx, '#ffe4c4', OL, 8);
      ctx.save(); poly(ctx, [[36, 140], [164, 140], [148, h - 12], [52, h - 12]]); ctx.clip();
      for (let i = 0; i < 8; i++) { ctx.fillStyle = i % 2 ? '#ff9dc0' : '#ffd3e2'; ctx.fillRect(26 + i * 22, 130, 20, h); if (i % 2) { ctx.fillStyle = '#ff6f9f'; ctx.fillRect(26 + i * 22, 130, 20, h); } }
      ctx.restore();
      poly(ctx, [[36, 140], [164, 140], [148, h - 12], [52, h - 12]]); ls(ctx, OL, 8);
      // 门与小窗
      ctx.beginPath(); ctx.moveTo(84, h - 12); ctx.lineTo(84, 196); ctx.quadraticCurveTo(100, 176, 116, 196); ctx.lineTo(116, h - 12); ctx.closePath(); fs(ctx, '#8a5a44', OL, 6);
      ctx.beginPath(); ctx.arc(110, h - 48, 4, 0, Math.PI * 2); fs(ctx, '#ffe36e', OL, 2.5);
      // 奶油顶
      ctx.beginPath(); ctx.arc(60, 118, 46, 0, Math.PI * 2); fs(ctx, '#fff3e0', OL, 8);
      ctx.beginPath(); ctx.arc(140, 118, 46, 0, Math.PI * 2); fs(ctx, '#fff3e0', OL, 8);
      ctx.beginPath(); ctx.arc(100, 94, 58, 0, Math.PI * 2); fs(ctx, '#ffb3cf', OL, 8);
      ctx.beginPath(); ctx.arc(100, 66, 42, 0, Math.PI * 2); fs(ctx, '#ff8fb8', OL, 8);
      // 奶油旋纹与彩针
      ctx.beginPath(); ctx.arc(100, 66, 30, Math.PI * 1.1, Math.PI * 1.55); ls(ctx, 'rgba(255,255,255,0.65)', 8);
      ctx.beginPath(); ctx.arc(62, 100, 26, Math.PI * 1.1, Math.PI * 1.5); ls(ctx, 'rgba(255,255,255,0.5)', 6);
      for (const [x, y, c] of [[80, 84, '#ffe36e'], [122, 92, '#5fd8ff'], [100, 112, '#8fe9d0'], [132, 118, '#ffe36e'], [68, 122, '#5fd8ff']]) { rr(ctx, x, y, 14, 5, 2.5); fs(ctx, c, OL, 3); }
      // 樱桃
      ctx.beginPath(); ctx.moveTo(100, 26); ctx.quadraticCurveTo(104, 8, 118, 6); ls(ctx, '#7a4a3a', 5);
      ctx.beginPath(); ctx.arc(98, 26, 19, 0, Math.PI * 2); fs(ctx, '#ff4d6d', OL, 6);
      ctx.beginPath(); ctx.arc(92, 20, 6, 0, Math.PI * 2); fs(ctx, 'rgba(255,255,255,0.75)', null);
      glow(ctx, 100, 60, 100, '255,220,200', 0.16);
    },
  },

  // ------------------------- 云上灯会 -------------------------
  lantern_pole: {
    aspect: 2.55,
    draw(ctx, w, h) {
      glow(ctx, 136, 160, 100, '255,150,70', 0.42);
      rr(ctx, 74, h - 20, 52, 16, 6); fs(ctx, '#3a2545', OL, 7);
      rr(ctx, 90, 128, 20, h - 144, 8); fs(ctx, '#6e2438', OL, 7);
      for (const y of [h - 64, h - 140]) { rr(ctx, 86, y, 28, 9, 4); fs(ctx, '#ffcf6b', OL, 4); }
      // 挑臂
      ctx.beginPath(); ctx.moveTo(100, 132); ctx.quadraticCurveTo(100, 84, 142, 96); ls(ctx, OL, 16); ctx.beginPath(); ctx.moveTo(100, 132); ctx.quadraticCurveTo(100, 84, 142, 96); ls(ctx, '#6e2438', 8);
      // 大灯笼
      drawLantern(ctx, 142, 158, 32, 38, '#ff5a45', '#ffb347');
      ctx.beginPath(); ctx.moveTo(142, 112); ctx.lineTo(142, 120); ls(ctx, '#ffcf6b', 4);
      // 小灯笼（左侧）
      ctx.beginPath(); ctx.moveTo(100, 150); ctx.quadraticCurveTo(100, 124, 62, 134); ls(ctx, OL, 12); ctx.beginPath(); ctx.moveTo(100, 150); ctx.quadraticCurveTo(100, 124, 62, 134); ls(ctx, '#6e2438', 6);
      drawLantern(ctx, 60, 184, 23, 28, '#ff6a4a', '#ffd36b');
      // 顶饰
      ctx.beginPath(); ctx.arc(100, 124, 9, 0, Math.PI * 2); fs(ctx, '#ffcf6b', OL, 5);
    },
  },
  lantern_stoneLantern: {
    aspect: 1.55,
    draw(ctx, w, h) {
      glow(ctx, 100, 150, 86, '255,190,90', 0.42);
      rr(ctx, 62, h - 26, 76, 24, 8); fs(ctx, '#4a4668', OL, 7);
      rr(ctx, 88, 210, 24, h - 232, 6); fs(ctx, '#55517a', OL, 6);
      // 灯室
      rr(ctx, 56, 142, 88, 76, 10); fs(ctx, '#514d74', OL, 8);
      rr(ctx, 72, 158, 56, 46, 8); fs(ctx, '#ffd36b', OL, 6);
      star(ctx, 100, 181, 16, 7); fs(ctx, '#fff6cf', '#c97a2a', 3);
      // 屋顶
      ctx.beginPath(); ctx.moveTo(24, 138); ctx.quadraticCurveTo(44, 130, 64, 96); ctx.lineTo(136, 96); ctx.quadraticCurveTo(156, 130, 176, 138); ctx.quadraticCurveTo(140, 132, 100, 132); ctx.quadraticCurveTo(60, 132, 24, 138); ctx.closePath(); fs(ctx, '#3e3a60', OL, 8);
      ctx.beginPath(); ctx.arc(100, 84, 14, 0, Math.PI * 2); fs(ctx, '#ffcf6b', OL, 6);
    },
  },
  lantern_blossomTree: {
    aspect: 1.5,
    draw(ctx, w, h) {
      // 树干
      ctx.beginPath(); ctx.moveTo(84, h - 4); ctx.quadraticCurveTo(100, h - 90, 88, 170); ctx.lineTo(112, 168); ctx.quadraticCurveTo(126, h - 90, 122, h - 4); ctx.closePath(); fs(ctx, '#5a2a45', OL, 8);
      ctx.beginPath(); ctx.moveTo(96, 210); ctx.quadraticCurveTo(64, 170, 44, 150); ls(ctx, OL, 16); ctx.beginPath(); ctx.moveTo(96, 210); ctx.quadraticCurveTo(64, 170, 44, 150); ls(ctx, '#5a2a45', 8);
      ctx.beginPath(); ctx.moveTo(106, 196); ctx.quadraticCurveTo(140, 160, 160, 142); ls(ctx, OL, 16); ctx.beginPath(); ctx.moveTo(106, 196); ctx.quadraticCurveTo(140, 160, 160, 142); ls(ctx, '#5a2a45', 8);
      // 花团
      const blobs = [[100, 84, 64, '#ff8fb2'], [50, 124, 46, '#ffa9c5'], [150, 116, 50, '#ff7ca8'], [80, 46, 40, '#ffc0d6'], [132, 58, 38, '#ffa0c0'], [36, 82, 30, '#ffc0d6'], [168, 84, 28, '#ffa9c5'], [104, 128, 42, '#ff9abd']];
      for (const [x, y, r, c] of blobs) { ctx.beginPath(); ctx.arc(x, y, r, 0, Math.PI * 2); fs(ctx, c, OL, 8); }
      for (const [x, y, r, c] of blobs) { ctx.beginPath(); ctx.arc(x - r * 0.26, y - r * 0.3, r * 0.42, Math.PI * 1.05, Math.PI * 1.5); ls(ctx, 'rgba(255,255,255,0.45)', 6); }
      // 花瓣点缀
      const rng = rngFrom(512);
      for (let i = 0; i < 12; i++) { const x = 30 + rng() * 140, y = 30 + rng() * 110; star(ctx, x, y, 7, 3, 5, rng() * 2); fs(ctx, rng() > 0.5 ? '#fff0f6' : '#ffd3e2', OL, 2.5); }
      // 红丝带
      ctx.beginPath(); ctx.moveTo(66, 168); ctx.quadraticCurveTo(60, 196, 68, 224); ls(ctx, '#e8413f', 7);
      ctx.beginPath(); ctx.moveTo(72, 168); ctx.quadraticCurveTo(78, 190, 70, 208); ls(ctx, '#ffd36b', 4);
    },
  },
  lantern_pagodaA: {
    aspect: 1.86,
    draw(ctx, w, h) {
      // 台基
      rr(ctx, 24, h - 30, 152, 26, 8); fs(ctx, '#3b2a52', OL, 8);
      rr(ctx, 38, h - 48, 124, 22, 6); fs(ctx, '#4a3564', OL, 7);
      drawPagodaTier(ctx, 100, h - 48, 56, 74, '#7a2438', '#2f6b74', 3);
      drawPagodaTier(ctx, 100, h - 122, 48, 68, '#84283e', '#2f6b74', 3);
      drawPagodaTier(ctx, 100, h - 190, 40, 64, '#8f2c44', '#356f7a', 2);
      // 塔顶
      rr(ctx, 88, h - 268, 24, 22, 6); fs(ctx, '#ffcf6b', OL, 6);
      ctx.beginPath(); ctx.moveTo(100, 22); ctx.lineTo(100, h - 266); ls(ctx, OL, 9); ctx.beginPath(); ctx.moveTo(100, 24); ctx.lineTo(100, h - 266); ls(ctx, '#ffcf6b', 4);
      ctx.beginPath(); ctx.arc(100, 36, 12, 0, Math.PI * 2); fs(ctx, '#ffcf6b', OL, 6);
      ctx.beginPath(); ctx.arc(100, 58, 7, 0, Math.PI * 2); fs(ctx, '#ffe9a8', OL, 4);
      glow(ctx, 100, 150, 130, '255,170,90', 0.16);
    },
  },
  lantern_pagodaB: {
    aspect: 1.64,
    draw(ctx, w, h) {
      rr(ctx, 36, h - 26, 128, 22, 8); fs(ctx, '#3b2a52', OL, 8);
      drawPagodaTier(ctx, 100, h - 26, 44, 56, '#74263c', '#7a3454', 3);
      drawPagodaTier(ctx, 100, h - 82, 38, 52, '#7f2a44', '#7a3454', 3);
      drawPagodaTier(ctx, 100, h - 134, 32, 48, '#8a2f4b', '#7a3454', 2);
      drawPagodaTier(ctx, 100, h - 182, 26, 46, '#943551', '#843a5c', 2);
      poly(ctx, [[94, 36], [106, 36], [104, h - 228], [96, h - 228]]); fs(ctx, '#ffcf6b', OL, 6);
      ctx.beginPath(); ctx.arc(100, 34, 10, 0, Math.PI * 2); fs(ctx, '#ffe08a', OL, 5);
      glow(ctx, 100, 140, 120, '255,170,90', 0.18);
    },
  },
  lantern_paifang: {
    aspect: 1.18,
    draw(ctx, w, h) {
      glow(ctx, 100, 120, 110, '255,170,80', 0.22);
      for (const x of [30, 146]) {
        rr(ctx, x, 86, 26, h - 100, 6); fs(ctx, '#c7343d', OL, 8);
        rr(ctx, x - 8, h - 24, 42, 22, 7); fs(ctx, '#4a3b62', OL, 7);
        rr(ctx, x + 4, 120, 6, h - 160, 3); fs(ctx, 'rgba(255,220,150,0.5)', null);
      }
      rr(ctx, 12, 88, 176, 26, 8); fs(ctx, '#d83c44', OL, 8);
      rr(ctx, 60, 56, 80, 40, 8); fs(ctx, '#2b2444', OL, 8);
      rr(ctx, 68, 63, 64, 26, 5); fs(ctx, '#ffcf6b', OL, 4);
      ctx.fillStyle = '#5a1f2d'; ctx.font = '900 21px "PingFang SC", "Microsoft YaHei", sans-serif'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.fillText('星糖', 100, 77);
      // 屋顶
      ctx.beginPath(); ctx.moveTo(0, 58); ctx.quadraticCurveTo(34, 56, 58, 34); ctx.lineTo(142, 34); ctx.quadraticCurveTo(166, 56, 200, 58); ctx.quadraticCurveTo(160, 64, 100, 64); ctx.quadraticCurveTo(40, 64, 0, 58); ctx.closePath(); fs(ctx, '#2f6b74', OL, 8);
      ctx.beginPath(); ctx.moveTo(24, 56); ctx.quadraticCurveTo(50, 52, 66, 38); ls(ctx, '#ffcf6b', 4);
      ctx.beginPath(); ctx.moveTo(176, 56); ctx.quadraticCurveTo(150, 52, 134, 38); ls(ctx, '#ffcf6b', 4);
      drawLantern(ctx, 40, 152, 19, 24, '#ff5a45', '#ffb347');
      drawLantern(ctx, 160, 152, 19, 24, '#ff5a45', '#ffb347');
    },
  },
  lantern_drum: {
    aspect: 0.98,
    draw(ctx, w, h) {
      // 鼓架
      for (const s of [-1, 1]) {
        ctx.beginPath(); ctx.moveTo(100 + s * 62, h - 4); ctx.lineTo(100 + s * 40, 96); ls(ctx, OL, 20); ctx.beginPath(); ctx.moveTo(100 + s * 62, h - 4); ctx.lineTo(100 + s * 40, 96); ls(ctx, '#7a2438', 11);
        rr(ctx, 100 + s * 62 - 22, h - 18, 44, 14, 6); fs(ctx, '#5a1f32', OL, 6);
      }
      rr(ctx, 28, 132, 144, 16, 8); fs(ctx, '#7a2438', OL, 7);
      // 鼓身
      rr(ctx, 22, 62, 156, 92, 26); fs(ctx, '#d83a3a', OL, 9);
      const g = ctx.createLinearGradient(0, 62, 0, 154); g.addColorStop(0, 'rgba(255,255,255,0.28)'); g.addColorStop(0.4, 'rgba(255,255,255,0)'); g.addColorStop(1, 'rgba(70,10,20,0.35)');
      rr(ctx, 22, 62, 156, 92, 26); fs(ctx, g, null);
      // 铆钉
      for (let i = 0; i < 9; i++) { const x = 30 + i * 18; ctx.beginPath(); ctx.arc(x, 76, 5, 0, Math.PI * 2); fs(ctx, '#ffd36b', OL, 2.5); ctx.beginPath(); ctx.arc(x, 140, 5, 0, Math.PI * 2); fs(ctx, '#ffd36b', OL, 2.5); }
      // 鼓面
      ctx.beginPath(); ctx.ellipse(100, 62, 76, 24, 0, 0, Math.PI * 2); fs(ctx, '#fff0d0', OL, 8);
      ctx.beginPath(); ctx.ellipse(100, 62, 58, 16, 0, 0, Math.PI * 2); ls(ctx, '#d83a3a', 5);
      star(ctx, 100, 62, 22, 10, 5, -Math.PI / 2); fs(ctx, '#ffcf6b', OL, 4);
      // 鼓槌
      ctx.beginPath(); ctx.moveTo(150, 52); ctx.lineTo(196, 20); ls(ctx, OL, 11); ctx.beginPath(); ctx.moveTo(150, 52); ctx.lineTo(196, 20); ls(ctx, '#c98a56', 6);
      ctx.beginPath(); ctx.arc(154, 52, 13, 0, Math.PI * 2); fs(ctx, '#ff5a45', OL, 5);
    },
  },

  // ------------------------- 极光冰原 -------------------------
  aurora_pineA: { aspect: 1.9, draw: (ctx, w, h) => drawSnowPine(ctx, w, h, '#1e5568', '#2c7488', 3, 1) },
  aurora_pineB: { aspect: 2.1, draw: (ctx, w, h) => drawSnowPine(ctx, w, h, '#214a70', '#346895', 4, 0.88) },
  aurora_crystal: {
    aspect: 1.5,
    draw(ctx, w, h) {
      glow(ctx, 100, 150, 124, '100,230,255', 0.42);
      const shards = [
        { pts: [[60, h - 10], [36, h - 98], [52, 120], [82, h - 70]], c1: '#8ff5ff', c2: '#4b8dff' },
        { pts: [[128, h - 10], [156, h - 110], [150, 100], [112, h - 84]], c1: '#a6eaff', c2: '#6a7cff' },
        { pts: [[92, h - 8], [82, 120], [102, 34], [120, 132], [116, h - 8]], c1: '#d8fbff', c2: '#5cb4ff' },
        { pts: [[22, h - 8], [10, h - 58], [28, h - 96], [52, h - 42], [50, h - 8]], c1: '#b8f6ff', c2: '#7a6cff' },
        { pts: [[148, h - 8], [162, h - 52], [178, h - 84], [188, h - 36], [182, h - 8]], c1: '#b8f6ff', c2: '#6f8cff' },
      ];
      for (const s of shards) {
        const g = ctx.createLinearGradient(0, 40, 0, h); g.addColorStop(0, s.c1); g.addColorStop(1, s.c2);
        poly(ctx, s.pts); fs(ctx, g, OL, 7);
      }
      // 高光切面
      ctx.beginPath(); ctx.moveTo(102, 42); ctx.lineTo(106, 130); ctx.lineTo(118, h - 24); ls(ctx, 'rgba(255,255,255,0.72)', 6);
      ctx.beginPath(); ctx.moveTo(52, 130); ctx.lineTo(60, 200); ls(ctx, 'rgba(255,255,255,0.5)', 5);
      for (const [x, y, r] of [[36, 92, 6], [170, 74, 5], [70, 48, 4], [150, 150, 4]]) { star(ctx, x, y, r * 2, r * 0.7, 4, 0.4); fs(ctx, '#fff', null); }
      ctx.beginPath(); ctx.ellipse(100, h - 8, 82, 14, 0, 0, Math.PI * 2); fs(ctx, 'rgba(250,253,255,0.95)', null);
    },
  },
  aurora_snowman: {
    aspect: 1.46,
    draw(ctx, w, h) {
      // 树枝手臂
      for (const s of [-1, 1]) { ctx.beginPath(); ctx.moveTo(100 + s * 46, 178); ctx.lineTo(100 + s * 92, 138); ls(ctx, OL, 11); ctx.beginPath(); ctx.moveTo(100 + s * 46, 178); ctx.lineTo(100 + s * 92, 138); ls(ctx, '#8a5a44', 5); ctx.beginPath(); ctx.moveTo(100 + s * 80, 148); ctx.lineTo(100 + s * 88, 162); ls(ctx, OL, 8); ctx.beginPath(); ctx.moveTo(100 + s * 80, 148); ctx.lineTo(100 + s * 88, 162); ls(ctx, '#8a5a44', 4); }
      // 身体
      const sg = ctx.createRadialGradient(82, 210, 10, 100, 220, 100); sg.addColorStop(0, '#ffffff'); sg.addColorStop(1, '#b7d9ef');
      ctx.beginPath(); ctx.arc(100, 228, 62, 0, Math.PI * 2); fs(ctx, sg, OL, 8);
      ctx.beginPath(); ctx.arc(100, 150, 46, 0, Math.PI * 2); fs(ctx, sg, OL, 8);
      ctx.beginPath(); ctx.arc(100, 86, 38, 0, Math.PI * 2); fs(ctx, sg, OL, 8);
      // 纽扣
      for (const y of [204, 232, 260]) { ctx.beginPath(); ctx.arc(100, y, 5, 0, Math.PI * 2); fs(ctx, '#2c3458', OL, 2.5); }
      // 围巾
      rr(ctx, 62, 116, 76, 20, 10); fs(ctx, '#4fd0ff', OL, 6);
      poly(ctx, [[128, 130], [148, 134], [140, 178], [122, 170]]); fs(ctx, '#4fd0ff', OL, 6);
      for (const x of [132, 142]) { ctx.beginPath(); ctx.moveTo(x, 172); ctx.lineTo(x, 184); ls(ctx, '#ffd36b', 4); }
      // 脸
      for (const s of [-1, 1]) { ctx.beginPath(); ctx.arc(100 + s * 14, 80, 5.5, 0, Math.PI * 2); fs(ctx, '#2b2342', null); ctx.beginPath(); ctx.arc(100 + s * 14 - 2, 78, 2, 0, Math.PI * 2); fs(ctx, '#fff', null); }
      poly(ctx, [[100, 86], [126, 94], [100, 100]]); fs(ctx, '#ff9a3c', OL, 4);
      for (const x of [90, 100, 110]) { ctx.beginPath(); ctx.arc(x, 104 + Math.abs(x - 100) * -0.25, 3, 0, Math.PI * 2); fs(ctx, '#2b2342', null); }
      for (const s of [-1, 1]) { ctx.beginPath(); ctx.ellipse(100 + s * 23, 96, 8, 5, 0, 0, Math.PI * 2); fs(ctx, 'rgba(255,130,170,0.65)', null); }
      // 帽子
      ctx.beginPath(); ctx.arc(100, 54, 34, Math.PI, 0); ctx.closePath(); fs(ctx, '#ff6f9f', OL, 7);
      rr(ctx, 58, 48, 84, 16, 8); fs(ctx, '#fff4e4', OL, 7);
      ctx.beginPath(); ctx.arc(100, 20, 13, 0, Math.PI * 2); fs(ctx, '#fff4e4', OL, 6);
    },
  },
  aurora_igloo: {
    aspect: 0.82,
    draw(ctx, w, h) {
      glow(ctx, 100, 132, 92, '255,215,130', 0.4);
      // 圆顶
      ctx.beginPath(); ctx.moveTo(10, h - 6); ctx.quadraticCurveTo(8, 54, 100, 44); ctx.quadraticCurveTo(192, 54, 190, h - 6); ctx.closePath();
      const g = ctx.createLinearGradient(0, 40, 0, h); g.addColorStop(0, '#f4fbff'); g.addColorStop(1, '#a3d2ee');
      fs(ctx, g, OL, 8);
      // 冰块线
      ctx.save(); ctx.beginPath(); ctx.moveTo(10, h - 6); ctx.quadraticCurveTo(8, 54, 100, 44); ctx.quadraticCurveTo(192, 54, 190, h - 6); ctx.closePath(); ctx.clip();
      for (let i = 0; i < 4; i++) { ctx.beginPath(); ctx.ellipse(100, 64 + i * 36, 100, 34, 0, 0, Math.PI); ls(ctx, '#7fb3d4', 4); }
      for (let i = -3; i <= 3; i++) { ctx.beginPath(); ctx.moveTo(100 + i * 34, 44); ctx.lineTo(100 + i * 40, h); ls(ctx, '#7fb3d4', 4); }
      ctx.restore();
      // 门洞
      ctx.beginPath(); ctx.moveTo(66, h - 6); ctx.lineTo(66, 126); ctx.quadraticCurveTo(100, 84, 134, 126); ctx.lineTo(134, h - 6); ctx.closePath(); fs(ctx, '#163a5c', OL, 8);
      ctx.beginPath(); ctx.moveTo(76, h - 8); ctx.lineTo(76, 136); ctx.quadraticCurveTo(100, 108, 124, 136); ctx.lineTo(124, h - 8); ctx.closePath(); fs(ctx, '#ffcf6b', null);
      // 顶部小旗
      ctx.beginPath(); ctx.moveTo(100, 44); ctx.lineTo(100, 16); ls(ctx, OL, 7);
      poly(ctx, [[100, 16], [138, 26], [100, 38]]); fs(ctx, '#4fd0ff', OL, 5);
      star(ctx, 113, 26, 9, 4, 5, 0); fs(ctx, '#fff', null);
    },
  },
  aurora_iceLamp: {
    aspect: 2.15,
    draw(ctx, w, h) {
      glow(ctx, 100, 102, 100, '110,235,255', 0.5);
      rr(ctx, 76, h - 26, 48, 20, 8); fs(ctx, '#dff4ff', OL, 7);
      // 冰柱灯杆
      poly(ctx, [[88, 150], [94, h - 24], [106, h - 24], [112, 150]]); fs(ctx, '#9fe3ff', OL, 7);
      poly(ctx, [[96, 158], [99, h - 30], [103, h - 30], [104, 158]]); fs(ctx, 'rgba(255,255,255,0.65)', null);
      // 发光晶球
      rr(ctx, 82, 140, 36, 16, 6); fs(ctx, '#6fb7e0', OL, 6);
      const g = ctx.createRadialGradient(90, 92, 4, 100, 102, 38); g.addColorStop(0, '#ffffff'); g.addColorStop(0.45, '#9af3ff'); g.addColorStop(1, '#5b9dff');
      ctx.beginPath(); ctx.arc(100, 102, 36, 0, Math.PI * 2); fs(ctx, g, OL, 7);
      ctx.beginPath(); ctx.arc(88, 90, 11, 0, Math.PI * 2); fs(ctx, 'rgba(255,255,255,0.8)', null);
      // 冰凌
      poly(ctx, [[68, 140], [76, 140], [72, 168]]); fs(ctx, '#c8f4ff', OL, 4);
      poly(ctx, [[126, 140], [134, 140], [130, 162]]); fs(ctx, '#c8f4ff', OL, 4);
    },
  },
  aurora_iceStar: {
    aspect: 1.8,
    draw(ctx, w, h) {
      glow(ctx, 100, 108, 122, '110,235,255', 0.45);
      rr(ctx, 48, h - 44, 104, 40, 10); fs(ctx, '#cfeeff', OL, 8);
      rr(ctx, 64, h - 76, 72, 34, 9); fs(ctx, '#a8dcfa', OL, 7);
      const g = ctx.createLinearGradient(40, 40, 160, 190); g.addColorStop(0, '#e9fdff'); g.addColorStop(0.5, '#7fe8ff'); g.addColorStop(1, '#6a8cff');
      star(ctx, 100, 108, 76, 34, 5, -Math.PI / 2); fs(ctx, g, OL, 8);
      star(ctx, 100, 108, 40, 18, 5, -Math.PI / 2); fs(ctx, 'rgba(255,255,255,0.4)', null);
      ctx.beginPath(); ctx.moveTo(100, 36); ctx.lineTo(100, 106); ctx.lineTo(156, 138); ls(ctx, 'rgba(255,255,255,0.6)', 5);
      for (const [x, y, r] of [[34, 70, 5], [172, 62, 6], [156, 190, 4]]) { star(ctx, x, y, r * 2, r * 0.7, 4, 0.3); fs(ctx, '#fff', null); }
    },
  },

  // ------------------------- 起终点龙门架 -------------------------
  gantry_neon: {
    w: 400, aspect: 0.7,
    draw(ctx, w, h) { drawGantryNeon(ctx, w, h); },
  },
  gantry_candy: {
    w: 400, aspect: 0.75,
    draw(ctx, w, h) {
      // 糖果拐杖立柱
      for (const x of [28, 336]) {
        rr(ctx, x, 80, 38, h - 94, 19); fs(ctx, '#fff6ea', OL, 8);
        ctx.save(); rr(ctx, x, 80, 38, h - 94, 19); ctx.clip();
        for (let i = 0; i < 9; i++) { ctx.fillStyle = '#ff6f9f'; ctx.beginPath(); ctx.moveTo(x, 96 + i * 40); ctx.lineTo(x + 38, 74 + i * 40); ctx.lineTo(x + 38, 92 + i * 40); ctx.lineTo(x, 114 + i * 40); ctx.closePath(); ctx.fill(); }
        ctx.restore();
        rr(ctx, x, 80, 38, h - 94, 19); ls(ctx, OL, 8);
        rr(ctx, x - 10, h - 34, 58, 26, 10); fs(ctx, '#ffd166', OL, 8);
      }
      // 横幅
      rr(ctx, 10, 40, 380, 98, 26); fs(ctx, '#ff8fb8', OL, 10);
      rr(ctx, 24, 54, 352, 70, 16); ctx.setLineDash([12, 9]); ls(ctx, '#fff4e4', 5); ctx.setLineDash([]);
      ctx.fillStyle = '#fff8ec'; ctx.strokeStyle = OL; ctx.lineWidth = 8; ctx.font = '900 48px "PingFang SC", "Microsoft YaHei", sans-serif'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
      ctx.strokeText('蜜糖森林', 200, 92); ctx.fillText('蜜糖森林', 200, 92);
      // 顶部装饰
      drawSwirlCandy(ctx, 54, 28, 30, '#ffd166', '#fff4e4');
      drawSwirlCandy(ctx, 346, 28, 30, '#7fe8d0', '#fff4e4');
      ctx.beginPath(); ctx.moveTo(200, 40); ctx.quadraticCurveTo(200, 10, 224, 8); ls(ctx, '#7a4a3a', 7);
      ctx.beginPath(); ctx.arc(196, 24, 18, 0, Math.PI * 2); fs(ctx, '#ff4d6d', OL, 6);
      for (const s of [-1, 1]) { star(ctx, 200 + s * 92, 92, 15, 7); fs(ctx, '#fff3a8', OL, 4); }
      glow(ctx, 200, 90, 210, '255,220,170', 0.2);
    },
  },
  gantry_lantern: {
    w: 400, aspect: 0.82,
    draw(ctx, w, h) {
      glow(ctx, 200, 100, 220, '255,150,80', 0.24);
      // 立柱
      for (const x of [24, 332]) {
        rr(ctx, x, 92, 44, h - 116, 8); fs(ctx, '#b62e3a', OL, 9);
        rr(ctx, x + 8, 100, 8, h - 132, 4); fs(ctx, 'rgba(255,220,160,0.45)', null);
        rr(ctx, x - 12, h - 46, 68, 34, 9); fs(ctx, '#43355c', OL, 8);
        rr(ctx, x - 4, 122, 52, 14, 6); fs(ctx, '#ffcf6b', OL, 5);
        rr(ctx, x + 132, 122, 52, 14, 6); fs(ctx, '#ffcf6b', OL, 5);
        drawLantern(ctx, x + 22, 218, 25, 30, '#ff5a45', '#ffb347');
      }
      // 横梁
      rr(ctx, 8, 96, 384, 58, 12); fs(ctx, '#a82a36', OL, 9);
      rr(ctx, 20, 106, 360, 10, 5); fs(ctx, '#ffcf6b', OL, 4);
      // 匾额
      rr(ctx, 112, 88, 176, 62, 12); fs(ctx, '#2b1a40', OL, 8);
      rr(ctx, 120, 96, 160, 46, 8); ls(ctx, '#ffcf6b', 4);
      ctx.fillStyle = '#ffd97a'; ctx.font = '900 38px "PingFang SC", "Microsoft YaHei", sans-serif'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
      ctx.fillText('星糖灯会', 200, 120);
      // 屋顶
      ctx.beginPath(); ctx.moveTo(-6, 78); ctx.quadraticCurveTo(40, 78, 72, 42); ctx.lineTo(328, 42); ctx.quadraticCurveTo(360, 78, 406, 78); ctx.quadraticCurveTo(350, 90, 200, 90); ctx.quadraticCurveTo(50, 90, -6, 78); ctx.closePath(); fs(ctx, '#2f6b74', OL, 10);
      ctx.beginPath(); ctx.moveTo(34, 72); ctx.quadraticCurveTo(78, 66, 96, 48); ls(ctx, '#ffcf6b', 5);
      ctx.beginPath(); ctx.moveTo(366, 72); ctx.quadraticCurveTo(322, 66, 304, 48); ls(ctx, '#ffcf6b', 5);
      rr(ctx, 170, 34, 60, 16, 8); fs(ctx, '#ffcf6b', OL, 6);
      ctx.beginPath(); ctx.arc(200, 24, 13, 0, Math.PI * 2); fs(ctx, '#ffd97a', OL, 6);
      // 顶部小灯笼串
      for (let i = 0; i < 7; i++) { const x = 68 + i * 44; ctx.beginPath(); ctx.arc(x, 96 + Math.sin(i) * 2, 6, 0, Math.PI * 2); fs(ctx, i % 2 ? '#ffe36e' : '#ff7a5c', OL, 3); }
    },
  },
  gantry_aurora: {
    w: 400, aspect: 0.78,
    draw(ctx, w, h) {
      glow(ctx, 200, 100, 220, '110,235,255', 0.32);
      // 冰晶立柱
      for (const x of [20, 328]) {
        const g = ctx.createLinearGradient(x, 60, x + 52, h); g.addColorStop(0, '#e9fdff'); g.addColorStop(0.5, '#8fe8ff'); g.addColorStop(1, '#5b8dff');
        poly(ctx, [[x, h - 22], [x + 10, 88], [x + 26, 58], [x + 44, 92], [x + 52, h - 22]]); fs(ctx, g, OL, 9);
        ctx.beginPath(); ctx.moveTo(x + 26, 66); ctx.lineTo(x + 28, h - 44); ls(ctx, 'rgba(255,255,255,0.7)', 7);
        ctx.beginPath(); ctx.ellipse(x + 26, h - 16, 44, 16, 0, 0, Math.PI * 2); fs(ctx, '#f4fbff', OL, 7);
      }
      // 冰拱横幅
      const g = ctx.createLinearGradient(0, 36, 0, 136); g.addColorStop(0, '#f0fdff'); g.addColorStop(0.55, '#9fe6ff'); g.addColorStop(1, '#77b8f5');
      rr(ctx, 6, 42, 388, 92, 30); fs(ctx, g, OL, 10);
      rr(ctx, 22, 56, 356, 62, 20); ls(ctx, '#ffffff', 5);
      ctx.fillStyle = '#12395e'; ctx.strokeStyle = '#ffffff'; ctx.lineWidth = 4; ctx.font = '900 46px "PingFang SC", "Microsoft YaHei", sans-serif'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
      ctx.strokeText('极光冰原', 200, 88); ctx.fillText('极光冰原', 200, 88);
      for (const s of [-1, 1]) { star(ctx, 200 + s * 105, 88, 16, 7); fs(ctx, '#ffe36e', OL, 4); }
      // 冰凌
      for (let i = 0; i < 9; i++) { const x = 38 + i * 40; const len = 16 + ((i * 37) % 22); poly(ctx, [[x - 9, 132], [x + 9, 132], [x, 132 + len]]); fs(ctx, '#d7f7ff', OL, 4); }
      // 顶部雪花
      for (const [x, y, r] of [[72, 28, 15], [328, 28, 15], [200, 24, 12]]) { star(ctx, x, y, r, r * 0.42, 6, 0); fs(ctx, '#fff', '#6fc6f0', 4); }
    },
  },
};

// ------------------------- 道具绘制辅助函数 -------------------------
function drawCandyTree(ctx, w, h, c1, c2, c3) {
  // 树干
  ctx.beginPath(); ctx.moveTo(78, h - 4); ctx.quadraticCurveTo(98, h - 60, 92, 160); ctx.lineTo(110, 160); ctx.quadraticCurveTo(108, h - 70, 128, h - 4); ctx.closePath(); fs(ctx, '#a86848', OL, 8);
  ctx.beginPath(); ctx.moveTo(96, h - 28); ctx.quadraticCurveTo(100, 240, 100, 190); ls(ctx, 'rgba(255,220,180,0.45)', 6);
  // 树冠
  const blobs = [[56, 132, 48], [148, 124, 46], [100, 104, 62], [76, 62, 42], [130, 66, 36], [100, 146, 48]];
  for (const [x, y, r] of blobs) { ctx.beginPath(); ctx.arc(x, y, r, 0, Math.PI * 2); fs(ctx, c1, OL, 8); }
  // 阴影/高光
  ctx.beginPath(); ctx.arc(100, 104, 44, Math.PI * 1.08, Math.PI * 1.48); ls(ctx, c3, 12);
  ctx.beginPath(); ctx.arc(56, 132, 30, Math.PI * 1.05, Math.PI * 1.45); ls(ctx, c3, 8);
  ctx.beginPath(); ctx.arc(100, 138, 28, Math.PI * 0.2, Math.PI * 0.62); ls(ctx, c2, 7);
  // 糖果彩针
  const rng = rngFrom(77 + Math.round(c1.charCodeAt(1)) + Math.round(c1.charCodeAt(4)));
  const cols = ['#fff6e6', '#ffd166', '#7fe8d0', '#7aa8ff', '#ff6f9f'];
  for (let i = 0; i < 16; i++) {
    const a = rng() * Math.PI * 2, rad = 14 + rng() * 56;
    const x = 100 + Math.cos(a) * rad, y = 100 + Math.sin(a) * rad * 0.8;
    ctx.save(); ctx.translate(x, y); ctx.rotate(rng() * 3);
    rr(ctx, -8, -3, 16, 6, 3); fs(ctx, cols[i % cols.length], OL, 2.5);
    ctx.restore();
  }
  // 小爱心糖
  for (const [x, y] of [[48, 150], [156, 144]]) { ctx.beginPath(); ctx.arc(x, y, 9, 0, Math.PI * 2); fs(ctx, c3, OL, 4); }
  glow(ctx, 100, 100, 120, '255,255,255', 0.14);
}

function drawDonut(ctx, cx, cy, rx, ry, irx, iry, dough, icing, rot) {
  ctx.save(); ctx.translate(cx, cy); ctx.rotate(rot);
  // 面团
  ctx.beginPath();
  ctx.ellipse(0, 0, rx, ry, 0, 0, Math.PI * 2, false);
  ctx.ellipse(0, 0, irx, iry, 0, 0, Math.PI * 2, true);
  ctx.fillStyle = dough; ctx.fill('evenodd');
  ctx.strokeStyle = OL; ctx.lineWidth = 8; ctx.lineJoin = 'round';
  ctx.beginPath(); ctx.ellipse(0, 0, rx, ry, 0, 0, Math.PI * 2); ctx.stroke();
  ctx.beginPath(); ctx.ellipse(0, 0, irx, iry, 0, 0, Math.PI * 2); ctx.stroke();
  // 糖霜（留出中间孔）
  ctx.beginPath();
  ctx.ellipse(0, -ry * 0.16, rx * 0.9, ry * 0.8, 0, 0, Math.PI * 2, false);
  ctx.ellipse(0, -ry * 0.16, irx * 1.12, iry * 1.2, 0, 0, Math.PI * 2, true);
  ctx.fillStyle = icing; ctx.fill('evenodd');
  // 糖霜下沿波浪
  ctx.beginPath();
  for (let i = 0; i <= 12; i++) {
    const a = (i / 12) * Math.PI * 2;
    const r = 1 + 0.08 * Math.sin(i * 2.4);
    const x = Math.cos(a) * rx * 0.9 * r, y = (-ry * 0.16) + Math.sin(a) * ry * 0.8 * r;
    if (i === 0) ctx.moveTo(x, y); else ctx.lineTo(x, y);
  }
  ls(ctx, OL, 5);
  // 彩针
  const cols = ['#fff6e6', '#ffe36e', '#7fe8d0', '#7aa8ff', '#ff6f9f'];
  const rng = rngFrom(300 + Math.round(rx));
  for (let i = 0; i < 14; i++) {
    const a = rng() * Math.PI * 2, rr0 = irx * 1.35 + rng() * (rx * 0.85 - irx * 1.35);
    const x = Math.cos(a) * rr0, y = -ry * 0.16 + Math.sin(a) * rr0 * 0.72;
    ctx.save(); ctx.translate(x, y); ctx.rotate(rng() * 3);
    rr(ctx, -7, -2.5, 14, 5, 2.5); fs(ctx, cols[i % cols.length], OL, 2.2);
    ctx.restore();
  }
  // 高光
  ctx.beginPath(); ctx.ellipse(-rx * 0.34, -ry * 0.46, rx * 0.26, ry * 0.13, -0.35, 0, Math.PI * 2); fs(ctx, 'rgba(255,255,255,0.45)', null);
  ctx.restore();
}

function drawSwirlCandy(ctx, cx, cy, r, c1, c2) {
  glow(ctx, cx, cy, r * 1.5, '255,220,160', 0.3);
  ctx.beginPath(); ctx.arc(cx, cy, r, 0, Math.PI * 2); fs(ctx, c2, OL, 7);
  ctx.save(); ctx.beginPath(); ctx.arc(cx, cy, r - 4, 0, Math.PI * 2); ctx.clip();
  ctx.beginPath();
  for (let a = 0; a < Math.PI * 6; a += 0.15) { const rad = 2 + a * (r / 22); const x = cx + Math.cos(a) * rad, y = cy + Math.sin(a) * rad; if (a === 0) ctx.moveTo(x, y); else ctx.lineTo(x, y); }
  ls(ctx, c1, r * 0.22);
  ctx.restore();
  ctx.beginPath(); ctx.arc(cx, cy, r, 0, Math.PI * 2); ls(ctx, OL, 7);
  ctx.beginPath(); ctx.arc(cx, cy, r - 6, Math.PI * 1.1, Math.PI * 1.4); ls(ctx, 'rgba(255,255,255,0.7)', 4);
}

function drawLantern(ctx, cx, cy, rx, ry, c1, c2) {
  glow(ctx, cx, cy + ry * 0.1, rx * 2.1, '255,160,80', 0.55);
  rr(ctx, cx - rx * 0.42, cy - ry - 7, rx * 0.84, 11, 4); fs(ctx, '#ffcf6b', OL, 5);
  const g = ctx.createRadialGradient(cx - rx * 0.3, cy - ry * 0.3, 2, cx, cy, ry * 1.1);
  g.addColorStop(0, '#ffe08a'); g.addColorStop(0.35, c1); g.addColorStop(1, '#c92b3a');
  ctx.beginPath(); ctx.ellipse(cx, cy, rx, ry, 0, 0, Math.PI * 2); fs(ctx, g, OL, 6);
  // 灯笼骨
  ctx.beginPath(); ctx.ellipse(cx, cy, rx * 0.45, ry, 0, 0, Math.PI * 2); ls(ctx, 'rgba(120,25,35,0.45)', 3.5);
  ctx.beginPath(); ctx.moveTo(cx, cy - ry); ctx.lineTo(cx, cy + ry); ls(ctx, 'rgba(120,25,35,0.35)', 3);
  ctx.beginPath(); ctx.ellipse(cx - rx * 0.38, cy - ry * 0.3, rx * 0.2, ry * 0.34, 0.2, 0, Math.PI * 2); fs(ctx, 'rgba(255,255,255,0.45)', null);
  rr(ctx, cx - rx * 0.36, cy + ry - 4, rx * 0.72, 10, 4); fs(ctx, '#ffcf6b', OL, 5);
  for (const dx of [-0.22, 0, 0.22]) { ctx.beginPath(); ctx.moveTo(cx + dx * rx, cy + ry + 6); ctx.quadraticCurveTo(cx + dx * rx * 1.5, cy + ry + 28, cx + dx * rx * 0.7, cy + ry + 46); ls(ctx, OL, 6); ctx.beginPath(); ctx.moveTo(cx + dx * rx, cy + ry + 6); ctx.quadraticCurveTo(cx + dx * rx * 1.5, cy + ry + 28, cx + dx * rx * 0.7, cy + ry + 46); ls(ctx, '#ffcf6b', 3); }
}

function drawPagodaTier(ctx, cx, baseY, halfW, height, bodyColor, roofColor, windowCount) {
  // 塔身
  rr(ctx, cx - halfW * 0.72, baseY - height, halfW * 1.44, height, 4); fs(ctx, bodyColor, OL, 8);
  // 窗
  for (let i = 0; i < windowCount; i++) {
    const ww = halfW * 0.34, x = cx - halfW * 0.72 + (halfW * 1.44 - windowCount * ww) / 2 + i * ww + ww * 0.12;
    const y = baseY - height * 0.62;
    rr(ctx, x, y, ww * 0.76, height * 0.34, 4); fs(ctx, '#ffd36b', OL, 4);
    ctx.beginPath(); ctx.moveTo(x + ww * 0.38, y + 3); ctx.lineTo(x + ww * 0.38, y + height * 0.34 - 3); ls(ctx, 'rgba(120,60,20,0.45)', 2.5);
  }
  // 红柱
  for (const s of [-1, 1]) { rr(ctx, cx + s * halfW * 0.63 - 6, baseY - height, 12, height, 3); fs(ctx, '#b8323f', OL, 5); }
  // 飞檐
  const ry = baseY - height;
  const half = halfW + 20;
  ctx.beginPath();
  ctx.moveTo(cx - half - 14, ry + 10);
  ctx.quadraticCurveTo(cx - half * 0.72, ry + 6, cx - half * 0.42, ry - 22);
  ctx.lineTo(cx + half * 0.42, ry - 22);
  ctx.quadraticCurveTo(cx + half * 0.72, ry + 6, cx + half + 14, ry + 10);
  ctx.quadraticCurveTo(cx + half * 0.62, ry + 20, cx, ry + 20);
  ctx.quadraticCurveTo(cx - half * 0.62, ry + 20, cx - half - 14, ry + 10);
  ctx.closePath(); fs(ctx, roofColor, OL, 8);
  // 金色屋脊
  ctx.beginPath(); ctx.moveTo(cx - half * 0.5, ry - 4); ctx.quadraticCurveTo(cx, ry + 4, cx + half * 0.5, ry - 4); ls(ctx, '#ffcf6b', 5);
  for (const s of [-1, 1]) {
    ctx.beginPath(); ctx.moveTo(cx + s * half * 0.82, ry + 4); ctx.quadraticCurveTo(cx + s * (half + 4), ry + 2, cx + s * (half + 12), ry + 8); ls(ctx, '#ffcf6b', 4);
    // 檐角小灯笼
    ctx.beginPath(); ctx.arc(cx + s * (half + 6), ry + 22, 7, 0, Math.PI * 2); fs(ctx, '#ff6a4a', OL, 3.5);
  }
}

function drawSnowPine(ctx, w, h, c1, c2, tiers, slim) {
  const cx = 100;
  // 树干
  rr(ctx, cx - 11, h - 72, 22, 68, 6); fs(ctx, '#5a3e4a', OL, 7);
  // 雪地底座
  ctx.beginPath(); ctx.ellipse(cx, h - 6, 62 * slim, 12, 0, 0, Math.PI * 2); fs(ctx, '#eef9ff', OL, 5);
  const topY = 26;
  for (let i = 0; i < tiers; i++) {
    const t = i / (tiers - 1 || 1);
    const tierTop = topY + i * ((h - 110 - topY) / tiers);
    const tierBottom = tierTop + (h - 88 - topY) / tiers * 1.55;
    const half = (24 + t * 62) * slim;
    // 树叶
    poly(ctx, [[cx, tierTop], [cx + half, tierBottom], [cx + half * 0.5, tierBottom - 12], [cx, tierBottom + 2], [cx - half * 0.5, tierBottom - 12], [cx - half, tierBottom]]);
    const g = ctx.createLinearGradient(0, tierTop, 0, tierBottom); g.addColorStop(0, c2); g.addColorStop(1, c1);
    fs(ctx, g, OL, 8);
    // 积雪
    ctx.beginPath();
    ctx.moveTo(cx, tierTop);
    ctx.lineTo(cx - half * 0.48, tierTop + (tierBottom - tierTop) * 0.42);
    ctx.quadraticCurveTo(cx - half * 0.2, tierTop + (tierBottom - tierTop) * 0.34, cx - half * 0.1, tierTop + (tierBottom - tierTop) * 0.48);
    ctx.quadraticCurveTo(cx + half * 0.08, tierTop + (tierBottom - tierTop) * 0.34, cx + half * 0.2, tierTop + (tierBottom - tierTop) * 0.44);
    ctx.quadraticCurveTo(cx + half * 0.34, tierTop + (tierBottom - tierTop) * 0.38, cx + half * 0.5, tierTop + (tierBottom - tierTop) * 0.44);
    ctx.closePath(); fs(ctx, '#f6fcff', OL, 5);
  }
  // 顶端星星 / 雪帽
  poly(ctx, [[cx, 4], [cx + 17, 34], [cx, 46], [cx - 17, 34]]); fs(ctx, '#f6fcff', OL, 6);
  for (const [x, y, r] of [[42, 190, 4], [158, 150, 5], [60, 268, 4], [150, 292, 5]]) { ctx.beginPath(); ctx.arc(x, y, r, 0, Math.PI * 2); fs(ctx, '#ffffff', null); }
}

function drawGantryNeon(ctx, w, h) {
  glow(ctx, 200, 90, 230, '255,95,162', 0.3);
  // 立柱
  for (const x of [22, 336]) {
    const g = ctx.createLinearGradient(x, 0, x + 42, 0); g.addColorStop(0, '#453788'); g.addColorStop(0.5, '#2c2162'); g.addColorStop(1, '#1d1548');
    rr(ctx, x, 84, 42, h - 106, 10); fs(ctx, g, OL, 9);
    rr(ctx, x + 15, 100, 12, h - 150, 5); fs(ctx, '#3ee8ff', null);
    rr(ctx, x - 8, 130, 58, 12, 5); fs(ctx, '#ff5fa2', OL, 5);
    rr(ctx, x - 12, h - 36, 66, 28, 9); fs(ctx, '#3a2d72', OL, 8);
  }
  // 横梁
  const bg = ctx.createLinearGradient(0, 30, 0, 142); bg.addColorStop(0, '#3d2b82'); bg.addColorStop(1, '#1c124b');
  rr(ctx, 4, 34, 392, 104, 24); fs(ctx, bg, OL, 10);
  rr(ctx, 16, 46, 368, 80, 18); ls(ctx, '#ff5fa2', 5);
  ctx.save(); ctx.shadowColor = '#ff5fa2'; ctx.shadowBlur = 14;
  ctx.fillStyle = '#fff4d6'; ctx.strokeStyle = OL; ctx.lineWidth = 8; ctx.font = '900 54px "PingFang SC", "Microsoft YaHei", sans-serif'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
  ctx.strokeText('星糖飞车', 200, 86); ctx.fillText('星糖飞车', 200, 86);
  ctx.restore();
  star(ctx, 58, 86, 22, 10); fs(ctx, '#ffe36e', OL, 5);
  star(ctx, 342, 86, 22, 10); fs(ctx, '#ffe36e', OL, 5);
  ctx.fillStyle = '#3ee8ff'; ctx.font = 'italic 900 22px "Arial Black", Arial'; ctx.textAlign = 'center'; ctx.fillText('NEON LOOP', 200, 126);
  for (let i = 0; i < 10; i++) { ctx.beginPath(); ctx.arc(34 + i * 37, 142, 5, 0, Math.PI * 2); fs(ctx, i % 2 ? '#3ee8ff' : '#ffe36e', OL, 3); }
}

// =====================================================================
// 金币 / 星星糖
// =====================================================================
const coinCache = {};
export function getCoinSprite(starKind) {
  const key = starKind ? 'star' : 'coin';
  if (coinCache[key]) return coinCache[key];
  const W = 160, H = 160;
  const cv = document.createElement('canvas'); cv.width = W * RES; cv.height = H * RES;
  const ctx = cv.getContext('2d'); ctx.scale(RES, RES);
  ctx.translate(80, 80);
  if (starKind) {
    glow(ctx, 0, 0, 72, '255,220,90', 0.6);
    const g = ctx.createLinearGradient(-40, -50, 40, 50); g.addColorStop(0, '#fff7b8'); g.addColorStop(0.5, '#ffd23f'); g.addColorStop(1, '#ff9d2e');
    star(ctx, 0, 2, 52, 23, 5, -Math.PI / 2); fs(ctx, g, OL, 8);
    star(ctx, -2, 0, 28, 12, 5, -Math.PI / 2); fs(ctx, 'rgba(255,255,255,0.45)', null);
    ctx.beginPath(); ctx.arc(-17, -14, 7, 0, Math.PI * 2); fs(ctx, '#fff', null);
    for (const [x, y, r] of [[44, -38, 6], [-42, 30, 5], [36, 42, 4]]) { star(ctx, x, y, r * 2, r * 0.7, 4, 0.3); fs(ctx, '#fff8cf', null); }
  } else {
    glow(ctx, 0, 0, 64, '255,220,90', 0.5);
    const g = ctx.createLinearGradient(-40, -44, 40, 44); g.addColorStop(0, '#fff3a0'); g.addColorStop(0.55, '#ffd23f'); g.addColorStop(1, '#ff9d2e');
    ctx.beginPath(); ctx.arc(0, 0, 44, 0, Math.PI * 2); fs(ctx, g, OL, 8);
    ctx.beginPath(); ctx.arc(0, 0, 34, 0, Math.PI * 2); ls(ctx, '#fff3b8', 5);
    star(ctx, 0, 1, 23, 10, 5, -Math.PI / 2); fs(ctx, '#fff8cf', '#b86a1c', 4);
    ctx.beginPath(); ctx.arc(0, 0, 37, Math.PI * 1.1, Math.PI * 1.42); ls(ctx, 'rgba(255,255,255,0.8)', 6);
    ctx.beginPath(); ctx.arc(17, 20, 5, 0, Math.PI); ls(ctx, 'rgba(255,255,255,0.6)', 4);
  }
  coinCache[key] = { canvas: cv, w: W, h: H, aspect: 1, anchorX: 80, anchorY: 80 };
  return coinCache[key];
}

// =====================================================================
// 视差远景条带
// =====================================================================
const bgCache = {};

export function getBackdrop(themeId) {
  if (bgCache[themeId]) return bgCache[themeId];
  const make = (drawer) => {
    const cv = document.createElement('canvas'); cv.width = BG_W * BG_RES; cv.height = BG_H * BG_RES;
    const ctx = cv.getContext('2d'); ctx.scale(BG_RES, BG_RES);
    drawer(ctx, BG_W, BG_H);
    return { canvas: cv, w: BG_W, h: BG_H };
  };
  let farDraw, midDraw;
  if (themeId === 'neon') { farDraw = drawNeonFar; midDraw = drawNeonMid; }
  else if (themeId === 'candy') { farDraw = drawCandyFar; midDraw = drawCandyMid; }
  else if (themeId === 'lantern') { farDraw = drawLanternFar; midDraw = drawLanternMid; }
  else { farDraw = drawAuroraFar; midDraw = drawAuroraMid; }
  bgCache[themeId] = { far: make(farDraw), mid: make(midDraw) };
  return bgCache[themeId];
}

function skyline(ctx, W, H, count, seed, opts) {
  const rng = rngFrom(seed);
  const cell = W / count;
  for (let i = 0; i < count; i++) {
    const cx = (i + 0.5) * cell + (rng() - 0.5) * cell * 0.34;
    const bw = cell * (0.62 + rng() * 0.34);
    const bh = opts.minH + rng() * (opts.maxH - opts.minH);
    const x = cx - bw / 2, y = H - bh;
    const g = ctx.createLinearGradient(0, y, 0, H); g.addColorStop(0, opts.top); g.addColorStop(1, opts.bottom);
    ctx.fillStyle = g; ctx.fillRect(x, y, bw, bh);
    // 顶部造型
    if (rng() < 0.38) {
      ctx.fillStyle = opts.top; ctx.fillRect(cx - bw * 0.22, y - 18 - rng() * 16, bw * 0.44, 26);
      ctx.fillStyle = opts.bottom; ctx.fillRect(cx - 2.5, y - 52, 5, 34);
    } else if (rng() < 0.3) {
      poly(ctx, [[x, y], [x + bw, y], [cx, y - 26 - rng() * 18]]); ctx.fillStyle = opts.bottom; ctx.fill();
    }
    // 窗户
    const cols = Math.max(2, Math.floor(bw / 16));
    const rows = Math.floor(bh / 20);
    for (let r = 0; r < rows; r++) for (let c = 0; c < cols; c++) {
      if (rng() < (opts.litChance ?? 0.42)) {
        const lit = opts.lights[Math.floor(rng() * opts.lights.length)];
        ctx.globalAlpha = opts.winAlpha ?? 0.9;
        ctx.fillStyle = lit;
        ctx.fillRect(x + 7 + c * ((bw - 10) / cols), y + 12 + r * 19, Math.max(4, (bw - 10) / cols - 6), 8);
        ctx.globalAlpha = 1;
      }
    }
    // 霓虹描边
    if (opts.neon) {
      ctx.strokeStyle = opts.neon[i % opts.neon.length]; ctx.lineWidth = opts.neonW || 3;
      ctx.beginPath(); ctx.moveTo(x + 2, y + 4); ctx.lineTo(x + 2, H); ctx.stroke();
    }
  }
}

function drawNeonFar(ctx, W, H) {
  // 地平线暖雾
  let haze = ctx.createLinearGradient(0, H * 0.35, 0, H);
  haze.addColorStop(0, 'rgba(255,110,150,0)'); haze.addColorStop(1, 'rgba(255,125,120,0.62)');
  ctx.fillStyle = haze; ctx.fillRect(0, 0, W, H);
  // 摩天轮剪影
  const fc = { x: W * 0.72, y: H * 0.44 }, fr = 118;
  ctx.strokeStyle = 'rgba(57,25,104,0.85)'; ctx.lineWidth = 5;
  ctx.beginPath(); ctx.arc(fc.x, fc.y, fr, 0, Math.PI * 2); ctx.stroke();
  ctx.lineWidth = 2.5; ctx.beginPath(); ctx.arc(fc.x, fc.y, fr - 16, 0, Math.PI * 2); ctx.stroke();
  for (let i = 0; i < 16; i++) {
    const a = (i / 16) * Math.PI * 2;
    ctx.beginPath(); ctx.moveTo(fc.x, fc.y); ctx.lineTo(fc.x + Math.cos(a) * fr, fc.y + Math.sin(a) * fr); ctx.lineWidth = 2; ctx.stroke();
    ctx.fillStyle = 'rgba(255,220,140,0.75)'; ctx.beginPath(); ctx.arc(fc.x + Math.cos(a) * fr, fc.y + Math.sin(a) * fr, 4.5, 0, Math.PI * 2); ctx.fill();
  }
  ctx.strokeStyle = 'rgba(45,20,88,0.9)'; ctx.lineWidth = 6;
  ctx.beginPath(); ctx.moveTo(fc.x - 46, H); ctx.lineTo(fc.x, fc.y); ctx.lineTo(fc.x + 46, H); ctx.stroke();
  skyline(ctx, W, H, 22, 401, { minH: 62, maxH: 220, top: '#341769', bottom: '#5a2485', lights: ['#ffd98a', '#ff9ecb', '#9fe8ff'], winAlpha: 0.55, litChance: 0.34 });
  haze = ctx.createLinearGradient(0, H - 70, 0, H);
  haze.addColorStop(0, 'rgba(255,130,150,0)'); haze.addColorStop(1, 'rgba(255,135,140,0.5)');
  ctx.fillStyle = haze; ctx.fillRect(0, 0, W, H);
}

function drawNeonMid(ctx, W, H) {
  skyline(ctx, W, H, 9, 813, {
    minH: 130, maxH: 292, top: '#1a1046', bottom: '#2a1658',
    lights: ['#ffe36e', '#6ee9ff', '#ff7ec2', '#fff3c4'], winAlpha: 0.95, litChance: 0.46,
    neon: ['#ff5fa2', '#3ee8ff', '#a77bff'], neonW: 4,
  });
  // 近景屋顶霓虹牌
  const signs = [[210, 66, 'RUSH', '#3ee8ff'], [880, 86, 'NEON', '#ff6fb5'], [1470, 60, '★', '#ffe36e']];
  for (const [x, y, txt, c] of signs) {
    ctx.save();
    ctx.shadowColor = c; ctx.shadowBlur = 16;
    ctx.fillStyle = c; ctx.font = `900 ${txt.length > 2 ? 30 : 46}px "Arial Black", "PingFang SC", sans-serif`; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
    ctx.fillText(txt, x, y);
    ctx.restore();
  }
  let haze = ctx.createLinearGradient(0, H - 60, 0, H);
  haze.addColorStop(0, 'rgba(255,120,150,0)'); haze.addColorStop(1, 'rgba(255,130,140,0.42)');
  ctx.fillStyle = haze; ctx.fillRect(0, 0, W, H);
  // 细闪灯点
  const rng = rngFrom(93);
  for (let i = 0; i < 70; i++) { ctx.fillStyle = rng() > 0.5 ? 'rgba(110,233,255,0.6)' : 'rgba(255,120,190,0.6)'; ctx.beginPath(); ctx.arc(rng() * W, H * 0.45 + rng() * H * 0.5, 1.5 + rng() * 2, 0, Math.PI * 2); ctx.fill(); }
}

function drawCloud(ctx, x, y, s, alpha = 1, color = '#ffffff') {
  ctx.save(); ctx.globalAlpha = alpha; ctx.fillStyle = color;
  for (const [dx, dy, r] of [[-52, 6, 30], [-18, -12, 40], [24, -4, 34], [58, 10, 24], [0, 14, 40]]) { ctx.beginPath(); ctx.arc(x + dx * s, y + dy * s, r * s, 0, Math.PI * 2); ctx.fill(); }
  ctx.restore();
}

function drawCandyFar(ctx, W, H) {
  // 远处棉花糖云
  for (const [x, y, s, a] of [[220, 90, 1.2, 0.85], [680, 56, 0.9, 0.7], [1120, 104, 1.3, 0.9], [1580, 64, 1.0, 0.8]]) drawCloud(ctx, x, y, s, a, '#fff9f2');
  // 薄荷巧克力山
  ctx.fillStyle = '#9fe7d7';
  ctx.beginPath(); ctx.moveTo(0, H);
  for (let x = 0; x <= W; x += 20) { const y = H - 96 - Math.sin((x / W) * Math.PI * 2 * 2 + 0.4) * 30 - Math.sin((x / W) * Math.PI * 2 * 5 + 1.2) * 14; ctx.lineTo(x, y); }
  ctx.lineTo(W, H); ctx.closePath(); ctx.fill();
  // 中间奶油低丘
  ctx.fillStyle = '#c9f4e2';
  ctx.beginPath(); ctx.moveTo(0, H);
  for (let x = 0; x <= W; x += 20) { const y = H - 58 - Math.sin((x / W) * Math.PI * 2 * 3 + 2.0) * 24 - Math.sin((x / W) * Math.PI * 2 * 7) * 8; ctx.lineTo(x, y); }
  ctx.lineTo(W, H); ctx.closePath(); ctx.fill();
  // 山上的糖霜小树
  const rng = rngFrom(66);
  for (let i = 0; i < 18; i++) {
    const x = (i + 0.5) * (W / 18), y = H - 78 - Math.sin((x / W) * Math.PI * 2 * 2 + 0.4) * 24 - rng() * 14;
    ctx.fillStyle = ['#ff9dc0', '#ffd36b', '#8fe6d2', '#c6b3ff'][i % 4];
    ctx.beginPath(); ctx.arc(x, y, 7 + rng() * 5, 0, Math.PI * 2); ctx.fill();
    ctx.fillStyle = 'rgba(255,255,255,0.5)'; ctx.beginPath(); ctx.arc(x - 2, y - 2, 3, 0, Math.PI * 2); ctx.fill();
  }
  // 底部暖雾
  let haze = ctx.createLinearGradient(0, H - 80, 0, H); haze.addColorStop(0, 'rgba(255,230,190,0)'); haze.addColorStop(1, 'rgba(255,228,190,0.55)');
  ctx.fillStyle = haze; ctx.fillRect(0, 0, W, H);
}

function drawCandyMid(ctx, W, H) {
  // 前沿糖果草坡
  ctx.fillStyle = '#7ad8a0';
  ctx.beginPath(); ctx.moveTo(0, H);
  for (let x = 0; x <= W; x += 20) { const y = H - 34 - Math.sin((x / W) * Math.PI * 2 * 4 + 0.8) * 12; ctx.lineTo(x, y); }
  ctx.lineTo(W, H); ctx.closePath(); ctx.fill();
  const cell = W / 8;
  const kinds = ['lollipop', 'cake', 'donut', 'tree', 'icecream', 'cotton', 'lollipop', 'donut'];
  for (let i = 0; i < 8; i++) {
    const cx = (i + 0.5) * cell, base = H - 16;
    const kind = kinds[i];
    if (kind === 'lollipop') {
      rr(ctx, cx - 6, base - 150, 12, 150, 6); fs(ctx, '#fff4e0', '#6b4a7a', 4);
      drawSwirlCandy(ctx, cx, base - 184, 54, i % 2 ? '#ff7aa8' : '#5fd8ff', '#fff7ea');
    } else if (kind === 'cake') {
      rr(ctx, cx - 46, base - 86, 92, 86, 12); fs(ctx, '#ffe3c2', '#6b4a7a', 5);
      rr(ctx, cx - 46, base - 54, 92, 16, 6); fs(ctx, '#ff9dc0', '#6b4a7a', 4);
      ctx.beginPath(); ctx.arc(cx, base - 100, 42, 0, Math.PI * 2); fs(ctx, '#ffb6d2', '#6b4a7a', 6);
      ctx.beginPath(); ctx.arc(cx - 10, base - 112, 16, Math.PI * 1.05, Math.PI * 1.5); ls(ctx, 'rgba(255,255,255,0.65)', 5);
      ctx.beginPath(); ctx.arc(cx, base - 152, 14, 0, Math.PI * 2); fs(ctx, '#ff5577', '#6b4a7a', 4);
    } else if (kind === 'donut') {
      ctx.save(); ctx.translate(cx, base - 40); ctx.scale(1.05, 1); drawDonut(ctx, 0, 0, 72, 46, 24, 14, '#f0b66a', '#ff8fb8', 0.1); ctx.restore();
    } else if (kind === 'tree') {
      rr(ctx, cx - 9, base - 100, 18, 100, 6); fs(ctx, '#a86848', '#6b4a7a', 5);
      for (const [dx, dy, r, c] of [[0, -150, 54, '#8fe6d2'], [-38, -118, 36, '#8fe6d2'], [38, -122, 36, '#8fe6d2'], [0, -104, 34, '#8fe6d2']]) { ctx.beginPath(); ctx.arc(cx + dx, base + dy, r, 0, Math.PI * 2); fs(ctx, c, '#6b4a7a', 6); }
      for (let k = 0; k < 7; k++) { ctx.fillStyle = ['#fff', '#ffd166', '#ff7aa8'][k % 3]; ctx.beginPath(); ctx.arc(cx - 44 + k * 15, base - 130 - (k % 2) * 26, 5, 0, Math.PI * 2); ctx.fill(); }
    } else if (kind === 'icecream') {
      poly(ctx, [[cx - 24, base - 88], [cx + 24, base - 88], [cx, base]]); fs(ctx, '#f2b866', '#6b4a7a', 5);
      for (const [dx, dy, r, c] of [[-18, -102, 30, '#ff8fb8'], [18, -106, 30, '#ffe08a'], [0, -134, 36, '#8fe9d0']]) { ctx.beginPath(); ctx.arc(cx + dx, base + dy, r, 0, Math.PI * 2); fs(ctx, c, '#6b4a7a', 6); }
      ctx.beginPath(); ctx.arc(cx, base - 178, 13, 0, Math.PI * 2); fs(ctx, '#ff5577', '#6b4a7a', 4);
    } else {
      // 棉花糖树
      rr(ctx, cx - 7, base - 90, 14, 90, 6); fs(ctx, '#fff4e0', '#6b4a7a', 4);
      for (const [dx, dy, r, c] of [[-30, -130, 44, '#ffd0e4'], [28, -142, 42, '#c8e9ff'], [0, -174, 40, '#ffe6f2']]) { ctx.beginPath(); ctx.arc(cx + dx, base + dy, r, 0, Math.PI * 2); fs(ctx, c, '#6b4a7a', 5); }
    }
  }
  // 小花与圆点
  const rng = rngFrom(52);
  for (let i = 0; i < 36; i++) { const x = rng() * W, y = H - 30 + rng() * 28; ctx.fillStyle = ['#fff3c4', '#ff9dc0', '#ffffff'][i % 3]; ctx.beginPath(); ctx.arc(x, y, 3 + rng() * 3, 0, Math.PI * 2); ctx.fill(); }
  const haze = ctx.createLinearGradient(0, 0, 0, H); haze.addColorStop(0, 'rgba(255,225,190,0.0)'); haze.addColorStop(0.45, 'rgba(255,225,190,0.16)'); haze.addColorStop(1, 'rgba(255,225,190,0.0)');
  ctx.fillStyle = haze; ctx.fillRect(0, 0, W, H);
}

function drawLanternFar(ctx, W, H) {
  // 远山两层
  const layer = (baseY, amp, color, f1, f2, phase) => {
    ctx.fillStyle = color; ctx.beginPath(); ctx.moveTo(0, H);
    for (let x = 0; x <= W; x += 16) { const t = (x / W) * Math.PI * 2; const y = baseY - Math.sin(t * f1 + phase) * amp - Math.sin(t * f2 + phase * 1.7) * amp * 0.42 - Math.sin(t * (f1 * 2 + 1)) * amp * 0.16; ctx.lineTo(x, y); }
    ctx.lineTo(W, H); ctx.closePath(); ctx.fill();
  };
  layer(H - 126, 46, '#3b2358', 2, 5, 0.3);
  layer(H - 76, 34, '#4c2a63', 3, 7, 1.4);
  // 山脊上的小塔与亭子剪影
  for (const [x, y, s] of [[W * 0.16, H - 166, 0.62], [W * 0.52, H - 142, 0.5], [W * 0.84, H - 126, 0.42]]) {
    drawPagodaSilhouette(ctx, x, y, s, '#2c173f');
  }
  // 暖色雾霭
  let haze = ctx.createLinearGradient(0, H - 110, 0, H); haze.addColorStop(0, 'rgba(255,140,100,0)'); haze.addColorStop(1, 'rgba(255,145,100,0.5)');
  ctx.fillStyle = haze; ctx.fillRect(0, 0, W, H);
}

function drawPagodaSilhouette(ctx, x, baseY, s, color) {
  ctx.fillStyle = color;
  for (let i = 0; i < 4; i++) {
    const w = (34 - i * 7) * s, h = 26 * s, y = baseY - i * 32 * s;
    ctx.fillRect(x - w * 0.55, y - h, w * 1.1, h);
    ctx.beginPath(); ctx.moveTo(x - w - 10 * s, y - h); ctx.quadraticCurveTo(x - w * 0.6, y - h - 6 * s, x - w * 0.3, y - h - 16 * s); ctx.lineTo(x + w * 0.3, y - h - 16 * s); ctx.quadraticCurveTo(x + w * 0.6, y - h - 6 * s, x + w + 10 * s, y - h); ctx.quadraticCurveTo(x, y - h + 6 * s, x - w - 10 * s, y - h); ctx.fill();
    // 暖窗
    ctx.fillStyle = 'rgba(255,200,110,0.85)'; ctx.fillRect(x - 4 * s, y - h * 0.72, 8 * s, 10 * s); ctx.fillStyle = color;
  }
  ctx.fillRect(x - 2 * s, baseY - 142 * s, 4 * s, 22 * s);
}

function drawLanternMid(ctx, W, H) {
  const cell = W / 6;
  // 团云底座
  ctx.fillStyle = 'rgba(255,170,140,0.22)';
  ctx.beginPath(); ctx.moveTo(0, H);
  for (let x = 0; x <= W; x += 30) { const y = H - 30 - Math.sin((x / W) * Math.PI * 2 * 5 + 0.6) * 14; ctx.lineTo(x, y); }
  ctx.lineTo(W, H); ctx.closePath(); ctx.fill();
  for (let i = 0; i < 6; i++) {
    const cx = (i + 0.5) * cell;
    // 云团
    for (const [dx, dy, r] of [[-90, -12, 44], [-40, -30, 52], [24, -24, 46], [82, -8, 40]]) {
      ctx.fillStyle = '#6c3b72'; ctx.beginPath(); ctx.arc(cx + dx, H + dy, r, 0, Math.PI * 2); ctx.fill();
      ctx.fillStyle = 'rgba(255,180,160,0.25)'; ctx.beginPath(); ctx.arc(cx + dx - 8, H + dy - 12, r * 0.6, Math.PI, Math.PI * 1.7); ctx.fill();
    }
    if (i % 2 === 0) {
      // 楼阁 + 宝塔组合
      drawPagodaSilhouette(ctx, cx + 46, H - 40, 1.15, '#2a163f');
      drawRoofHouse(ctx, cx - 62, H - 44, 1.0, '#321a45');
      drawRoofHouse(ctx, cx - 10, H - 52, 0.72, '#3b2050');
    } else {
      drawPagodaSilhouette(ctx, cx - 54, H - 42, 0.95, '#2a163f');
      drawRoofHouse(ctx, cx + 46, H - 40, 1.25, '#321a45');
    }
    // 灯笼串
    ctx.strokeStyle = 'rgba(255,205,120,0.55)'; ctx.lineWidth = 4;
    ctx.beginPath(); ctx.moveTo(cx - cell / 2, H - 58); ctx.quadraticCurveTo(cx, H - 36, cx + cell / 2, H - 58); ctx.stroke();
    for (let k = 1; k < 6; k++) {
      const t = k / 6; const x = cx - cell / 2 + t * cell; const y = H - 58 + Math.sin(t * Math.PI) * 24 + 12;
      glow(ctx, x, y, 26, '255,170,80', 0.55);
      ctx.fillStyle = '#ff6a4a'; ctx.beginPath(); ctx.ellipse(x, y, 8, 10, 0, 0, Math.PI * 2); ctx.fill();
      ctx.fillStyle = '#ffe08a'; ctx.beginPath(); ctx.ellipse(x - 2, y - 2, 3, 4, 0, 0, Math.PI * 2); ctx.fill();
    }
  }
  let haze = ctx.createLinearGradient(0, H - 90, 0, H); haze.addColorStop(0, 'rgba(255,140,100,0)'); haze.addColorStop(1, 'rgba(255,140,100,0.28)');
  ctx.fillStyle = haze; ctx.fillRect(0, 0, W, H);
}

function drawRoofHouse(ctx, cx, baseY, s, color) {
  // 小屋 + 飞檐屋顶剪影
  ctx.fillStyle = color;
  ctx.fillRect(cx - 56 * s, baseY - 62 * s, 112 * s, 62 * s);
  ctx.beginPath();
  ctx.moveTo(cx - 86 * s, baseY - 62 * s);
  ctx.quadraticCurveTo(cx - 62 * s, baseY - 68 * s, cx - 42 * s, baseY - 96 * s);
  ctx.lineTo(cx + 42 * s, baseY - 96 * s);
  ctx.quadraticCurveTo(cx + 62 * s, baseY - 68 * s, cx + 86 * s, baseY - 62 * s);
  ctx.quadraticCurveTo(cx + 40 * s, baseY - 54 * s, cx, baseY - 56 * s);
  ctx.quadraticCurveTo(cx - 40 * s, baseY - 54 * s, cx - 86 * s, baseY - 62 * s);
  ctx.closePath(); ctx.fill();
  // 窗灯
  ctx.fillStyle = 'rgba(255,205,120,0.92)';
  for (let i = 0; i < 3; i++) ctx.fillRect(cx - 38 * s + i * 30 * s, baseY - 44 * s, 15 * s, 22 * s);
}

function drawAuroraFar(ctx, W, H) {
  // 远山 + 雪顶（多层尖峰）
  const peaks = (n, base, minH, maxH, color, snowColor, seed, offset = 0) => {
    const rng = rngFrom(seed); const cell = W / n;
    for (let i = 0; i < n; i++) {
      const cx = (i + 0.5 + offset) * cell + (rng() - 0.5) * cell * 0.25;
      const h = minH + rng() * (maxH - minH), half = cell * 0.62;
      const y = base - h;
      const g = ctx.createLinearGradient(0, y, 0, base); g.addColorStop(0, color[0]); g.addColorStop(1, color[1]);
      poly(ctx, [[cx - half, base], [cx, y], [cx + half, base]]); ctx.fillStyle = g; ctx.fill();
      // 阴影面
      poly(ctx, [[cx, y], [cx + half, base], [cx + half * 0.14, base], [cx + half * 0.08, y + h * 0.3]]); ctx.fillStyle = 'rgba(8,24,48,0.28)'; ctx.fill();
      // 雪帽
      if (snowColor) {
        const sy = y + h * 0.26;
        poly(ctx, [[cx, y], [cx + half * 0.26, sy], [cx + half * 0.12, sy - h * 0.05], [cx + half * 0.02, sy + h * 0.03], [cx - half * 0.08, sy - h * 0.04], [cx - half * 0.2, sy + h * 0.04], [cx - half * 0.26, sy]]);
        fs(ctx, snowColor, null);
      }
    }
  };
  peaks(8, H, 150, 260, ['#2c5680', '#3b6b96'], '#b9dcf4', 21);
  peaks(11, H, 90, 160, ['#1e4267', '#2b587f'], '#dff3ff', 44, 0.02);
  // 山脚冰雾
  let haze = ctx.createLinearGradient(0, H - 110, 0, H); haze.addColorStop(0, 'rgba(140,200,235,0)'); haze.addColorStop(1, 'rgba(150,200,235,0.5)');
  ctx.fillStyle = haze; ctx.fillRect(0, 0, W, H);
}

function drawAuroraMid(ctx, W, H) {
  // 雪丘
  ctx.fillStyle = '#cfe8f7';
  ctx.beginPath(); ctx.moveTo(0, H);
  for (let x = 0; x <= W; x += 24) { const y = H - 28 - Math.sin((x / W) * Math.PI * 2 * 3 + 0.5) * 12; ctx.lineTo(x, y); }
  ctx.lineTo(W, H); ctx.closePath(); ctx.fill();
  const cell = W / 9;
  for (let i = 0; i < 9; i++) {
    const cx = (i + 0.5) * cell, base = H - 18;
    if (i % 3 === 0) {
      // 冰峰冰屋
      poly(ctx, [[cx - 52, base], [cx - 20, base - 92], [cx - 4, base - 128], [cx + 16, base - 86], [cx + 50, base]]); fs(ctx, '#9bd4f2', 'rgba(20,52,84,0.55)', 4);
      poly(ctx, [[cx - 4, base - 128], [cx + 16, base - 86], [cx + 4, base]]); fs(ctx, 'rgba(255,255,255,0.4)', null);
      poly(ctx, [[cx - 20, base - 92], [cx - 4, base - 128], [cx + 6, base - 104], [cx - 8, base - 96]]); fs(ctx, '#f4fcff', null);
    } else if (i % 3 === 1) {
      // 雪松三棵
      for (const [dx, s] of [[-34, 0.72], [14, 1.0], [48, 0.6]]) {
        const x = cx + dx, top = base - 128 * s;
        for (let k = 0; k < 3; k++) {
          const ty = top + k * 34 * s, tw = (22 + k * 13) * s;
          poly(ctx, [[x, ty], [x + tw, ty + 46 * s], [x - tw, ty + 46 * s]]); fs(ctx, '#245a70', 'rgba(16,42,64,0.6)', 4);
          poly(ctx, [[x, ty], [x + tw * 0.56, ty + 22 * s], [x, ty + 28 * s], [x - tw * 0.56, ty + 22 * s]]); fs(ctx, '#e9f7ff', null);
        }
      }
    } else {
      // 雪堆 + 冰晶
      ctx.beginPath(); ctx.ellipse(cx, base, 76, 26, 0, Math.PI, 0); fs(ctx, '#e8f6ff', 'rgba(20,52,84,0.35)', 4);
      for (const [dx, hh, ww, c] of [[-18, 84, 16, '#8fe8ff'], [10, 112, 18, '#b7f4ff'], [34, 66, 12, '#7fb8ff']]) {
        poly(ctx, [[cx + dx - ww, base - 8], [cx + dx, base - hh], [cx + dx + ww, base - 8]]); fs(ctx, c, 'rgba(20,52,84,0.55)', 4);
      }
    }
  }
  // 飘雪闪光
  const rng = rngFrom(77);
  for (let i = 0; i < 36; i++) { ctx.fillStyle = 'rgba(255,255,255,0.8)'; ctx.beginPath(); ctx.arc(rng() * W, rng() * H * 0.8, 1.5 + rng() * 2, 0, Math.PI * 2); ctx.fill(); }
  let haze = ctx.createLinearGradient(0, H - 80, 0, H); haze.addColorStop(0, 'rgba(150,205,235,0)'); haze.addColorStop(1, 'rgba(160,205,235,0.35)');
  ctx.fillStyle = haze; ctx.fillRect(0, 0, W, H);
}

// =====================================================================
// 精灵缓存接口
// =====================================================================
const propCache = {};

export function getPropSpec(themeId, name) {
  const key = themeId + ':' + name;
  if (propCache[key]) return propCache[key];
  let base = name, lookup = `${themeId}_${name}`;
  if (name === 'gantry') lookup = `gantry_${themeId}`;
  if (PROPS[lookup]) base = lookup;
  else if (PROPS[`${themeId}_${name}`]) base = `${themeId}_${name}`;
  const spec = PROPS[base];
  if (!spec) return null;
  const w = spec.w || 200;
  const h = Math.round(w * spec.aspect);
  const cv = document.createElement('canvas'); cv.width = Math.round(w * RES); cv.height = Math.round(h * RES);
  const ctx = cv.getContext('2d'); ctx.scale(RES, RES);
  spec.draw(ctx, w, h);
  const out = { canvas: cv, w, h, aspect: h / w, size: PROP_SIZE[name] || 1.2 };
  propCache[key] = out;
  return out;
}

// 供调试或外部使用
export { PROPS, BG_W, BG_H };
