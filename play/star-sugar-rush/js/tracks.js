// 星糖飞车 · 赛道构建器
// 每条赛道由「直道 / 弯道 / 自定义弯」方块拼成，伪 3D 路段与迷你地图都由同一份数据生成。

import { GAME, SCENERY, THEMES } from './config.js';

const SL = GAME.SEG_LEN;

// 道具在画面上的基础宽度（单位为路面半宽），场景摆放与美术贴图共用这一份尺寸表
export const PROP_SIZE = {
  gantry: 3.0,
  // 霓虹
  lamp: 0.52, holoTree: 1.05, billboard: 1.45, buildingA: 2.1, buildingB: 2.3, buildingC: 2.0, starSign: 0.95,
  // 蜜糖
  candyTreeA: 1.3, candyTreeB: 1.35, candyTreeC: 1.2, lollipop: 0.82, mushroom: 0.95, donut: 1.2, icecream: 0.82, cupcake: 1.55,
  // 灯会
  lanternPole: 0.88, blossomTree: 1.45, stoneLantern: 0.55, drum: 0.82, pagodaA: 2.15, pagodaB: 1.95, paifang: 1.6,
  // 极光
  snowPineA: 1.3, snowPineB: 1.45, iceLamp: 0.55, snowman: 0.68, crystal: 1.1, iceStar: 0.9, igloo: 1.5,
};

// ------------------------- 数学 & 随机工具 -------------------------
function easeIn(a, b, p) { return a + (b - a) * p * p; }
function easeOut(a, b, p) { return a + (b - a) * (1 - Math.pow(1 - p, 2)); }
function easeInOut(a, b, p) { return a + (b - a) * (-Math.cos(p * Math.PI) / 2 + 0.5); }
function mulberry32(seed) {
  let a = seed >>> 0;
  return function () {
    a |= 0; a = (a + 0x6d2b79f5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}
function hashStr(str) {
  let h = 2166136261;
  for (let i = 0; i < str.length; i++) { h ^= str.charCodeAt(i); h = Math.imul(h, 16777619); }
  return h >>> 0;
}
function clamp(v, a, b) { return Math.max(a, Math.min(b, v)); }
export function mod(n, m) { return ((n % m) + m) % m; }

// ------------------------- 赛道定义 -------------------------
// 方块格式：
//   ['S', 直道长度, 坡度(±小数值)]
//   ['C', 总长度, 弯度(正=右弯), 坡度]
//   ['K', 入弯, 保持, 出弯, 弯度, 坡度]
const TRACK_DEFS = [
  {
    id: 'neon',
    theme: 'neon',
    seed: 1107,
    blocks: [
      ['S', 150, 6], ['C', 120, 2.6, 6], ['S', 80, 4], ['C', 110, -2.4, -4], ['C', 90, 2.8, 0],
      ['S', 90, -6], ['C', 130, 3.8, 0], ['S', 70, 0], ['C', 100, -3.0, 0], ['C', 100, 2.4, 0],
      ['S', 110, 6], ['C', 110, -2.6, 4], ['C', 130, 4.2, -4], ['S', 80, 0], ['C', 100, 2.8, 0],
      ['S', 70, 0], ['C', 110, -3.4, 0], ['C', 110, 2.6, 0], ['S', 140, -4], ['C', 100, 2.2, 0],
    ],
    pads: [
      { block: 2, at: 0.5, len: 12 }, { block: 5, at: 0.5, len: 12 }, { block: 10, at: 0.6, len: 12 },
      { block: 13, at: 0.45, len: 12 }, { block: 18, at: 0.55, len: 12 },
    ],
    coins: [
      { block: 0, at: 0.32, n: 6, gap: 8, x: -0.32, wave: 0.25 },
      { block: 1, at: 0.22, n: 6, gap: 8, x: 0.28, arc: 0.12 },
      { block: 3, at: 0.25, n: 6, gap: 8, x: -0.28, arc: -0.1 },
      { block: 5, at: 0.35, n: 6, gap: 8, x: 0, wave: 0.35 },
      { block: 6, at: 0.3, n: 7, gap: 8, x: 0.3, arc: 0.1 },
      { block: 8, at: 0.25, n: 6, gap: 8, x: -0.25, arc: -0.12 },
      { block: 10, at: 0.28, n: 7, gap: 8, x: 0.08, wave: 0.38 },
      { block: 12, at: 0.28, n: 7, gap: 8, x: 0.3, arc: 0.1 },
      { block: 14, at: 0.3, n: 6, gap: 8, x: 0.24, arc: 0.13 },
      { block: 17, at: 0.3, n: 6, gap: 8, x: 0.2, wave: 0.22 },
      { block: 18, at: 0.32, n: 7, gap: 8, x: -0.08, wave: 0.34 },
    ],
    stars: [
      { block: 2, at: 0.75, x: 0.45 }, { block: 7, at: 0.5, x: -0.42 }, { block: 13, at: 0.62, x: 0.1 },
    ],
  },
  {
    id: 'candy',
    theme: 'candy',
    seed: 2206,
    blocks: [
      ['S', 130, 8], ['C', 100, 3.0, 6], ['C', 90, -2.8, 0], ['S', 60, 0], ['C', 120, 3.6, -6],
      ['C', 80, -3.2, 0], ['S', 80, 4], ['C', 110, -2.4, -4], ['C', 100, 3.2, 0], ['S', 60, 0],
      ['C', 80, 2.6, 0], ['C', 80, -2.6, 0], ['S', 70, 0], ['C', 130, 4.0, 8], ['S', 90, 4],
      ['C', 90, -3.4, -4], ['C', 110, 2.8, -4], ['S', 80, 0], ['C', 100, -2.8, 0], ['C', 100, 3.0, 0],
      ['S', 120, 0], ['C', 100, 2.4, 0], ['S', 90, 0],
    ],
    pads: [
      { block: 3, at: 0.55, len: 12 }, { block: 6, at: 0.5, len: 12 }, { block: 12, at: 0.5, len: 12 },
      { block: 14, at: 0.45, len: 12 }, { block: 17, at: 0.5, len: 12 }, { block: 20, at: 0.55, len: 12 },
    ],
    coins: [
      { block: 0, at: 0.3, n: 6, gap: 8, x: -0.25, wave: 0.3 },
      { block: 1, at: 0.25, n: 6, gap: 7, x: 0.28, arc: 0.12 },
      { block: 3, at: 0.25, n: 6, gap: 7, x: 0, wave: 0.35 },
      { block: 5, at: 0.3, n: 5, gap: 7, x: -0.25, arc: -0.12 },
      { block: 6, at: 0.3, n: 6, gap: 7, x: 0.15, wave: 0.35 },
      { block: 8, at: 0.3, n: 6, gap: 7, x: 0.25, arc: 0.1 },
      { block: 10, at: 0.3, n: 5, gap: 7, x: 0.22, wave: 0.2 },
      { block: 11, at: 0.3, n: 5, gap: 7, x: -0.22, wave: 0.2 },
      { block: 13, at: 0.3, n: 7, gap: 7, x: 0.3, arc: 0.1 },
      { block: 15, at: 0.3, n: 6, gap: 7, x: -0.25, arc: -0.1 },
      { block: 18, at: 0.3, n: 6, gap: 7, x: -0.25, arc: -0.1 },
      { block: 20, at: 0.32, n: 7, gap: 7, x: 0, wave: 0.4 },
      { block: 22, at: 0.3, n: 5, gap: 7, x: 0.2, wave: 0.25 },
    ],
    stars: [
      { block: 3, at: 0.8, x: -0.42 }, { block: 12, at: 0.55, x: 0.42 }, { block: 20, at: 0.78, x: -0.1 },
    ],
  },
  {
    id: 'lantern',
    theme: 'lantern',
    seed: 3305,
    blocks: [
      ['S', 120, 10], ['C', 90, 3.4, 8], ['K', 25, 60, 30, 4.8, 0], ['S', 60, -6], ['C', 80, -3.6, 0],
      ['C', 60, 3.0, 0], ['C', 60, -3.0, 0], ['S', 70, 0], ['C', 110, 3.8, 8], ['C', 100, -3.8, 0],
      ['S', 80, 0], ['K', 22, 28, 20, 4.4, -10], ['C', 110, -2.8, -4], ['S', 60, 0], ['C', 80, 3.2, 0],
      ['C', 70, -3.6, 0], ['S', 70, 6], ['C', 100, 3.6, 6], ['C', 100, 2.6, 0], ['S', 80, 0],
      ['C', 120, -3.0, 0], ['S', 90, -4], ['C', 100, 3.2, 0], ['S', 100, 0], ['C', 100, 2.4, 0],
    ],
    pads: [
      { block: 3, at: 0.55, len: 12 }, { block: 7, at: 0.5, len: 12 }, { block: 10, at: 0.5, len: 12 },
      { block: 13, at: 0.5, len: 12 }, { block: 16, at: 0.45, len: 12 }, { block: 19, at: 0.45, len: 12 },
      { block: 23, at: 0.4, len: 12 },
    ],
    coins: [
      { block: 0, at: 0.3, n: 6, gap: 7, x: -0.3, wave: 0.3 },
      { block: 1, at: 0.25, n: 6, gap: 7, x: 0.28, arc: 0.1 },
      { block: 2, at: 0.38, n: 6, gap: 6, x: 0.36, arc: 0.06 },
      { block: 3, at: 0.25, n: 5, gap: 7, x: 0, wave: 0.3 },
      { block: 5, at: 0.3, n: 4, gap: 7, x: -0.18, wave: 0.2 },
      { block: 6, at: 0.3, n: 4, gap: 7, x: 0.18, wave: 0.2 },
      { block: 7, at: 0.3, n: 6, gap: 7, x: 0.08, wave: 0.3 },
      { block: 8, at: 0.3, n: 7, gap: 7, x: 0.3, arc: 0.1 },
      { block: 9, at: 0.3, n: 6, gap: 7, x: -0.3, arc: -0.1 },
      { block: 11, at: 0.35, n: 6, gap: 6, x: 0.36, arc: 0.05 },
      { block: 12, at: 0.3, n: 6, gap: 7, x: -0.25, arc: -0.1 },
      { block: 14, at: 0.3, n: 4, gap: 7, x: 0.2, wave: 0.2 },
      { block: 15, at: 0.3, n: 4, gap: 7, x: -0.2, wave: 0.2 },
      { block: 16, at: 0.3, n: 6, gap: 7, x: 0, wave: 0.3 },
      { block: 17, at: 0.3, n: 6, gap: 7, x: 0.28, arc: 0.1 },
      { block: 19, at: 0.35, n: 6, gap: 7, x: 0, wave: 0.35 },
      { block: 21, at: 0.3, n: 5, gap: 7, x: -0.15, wave: 0.3 },
      { block: 23, at: 0.35, n: 6, gap: 7, x: 0.15, wave: 0.35 },
    ],
    stars: [
      { block: 3, at: 0.78, x: -0.42 }, { block: 13, at: 0.55, x: 0.42 }, { block: 19, at: 0.78, x: -0.1 },
    ],
  },
  {
    id: 'aurora',
    theme: 'aurora',
    seed: 4404,
    blocks: [
      ['S', 160, 12], ['C', 120, 4.0, 10], ['S', 60, 6], ['C', 90, -3.8, 0], ['C', 90, 3.8, 0],
      ['S', 70, 0], ['C', 140, 4.6, -8], ['C', 100, -4.0, 0], ['S', 50, 0], ['C', 70, 3.0, 0],
      ['C', 70, -3.0, 0], ['S', 60, 0], ['C', 120, -3.2, 8], ['C', 120, 3.8, 4], ['S', 80, -8],
      ['C', 100, 4.2, -4], ['C', 80, -3.4, 0], ['S', 90, 0], ['C', 110, 3.2, 0], ['C', 80, -2.8, 0],
      ['S', 100, 0], ['C', 110, 4.0, 0], ['S', 100, 0],
    ],
    pads: [
      { block: 2, at: 0.5, len: 12 }, { block: 5, at: 0.5, len: 12 }, { block: 11, at: 0.5, len: 12 },
      { block: 14, at: 0.45, len: 12 }, { block: 17, at: 0.5, len: 12 }, { block: 20, at: 0.55, len: 12 },
      { block: 22, at: 0.45, len: 12 },
    ],
    coins: [
      { block: 0, at: 0.3, n: 7, gap: 8, x: 0, wave: 0.4 },
      { block: 1, at: 0.3, n: 7, gap: 7, x: 0.3, arc: 0.12 },
      { block: 2, at: 0.3, n: 6, gap: 7, x: 0.2, wave: 0.3 },
      { block: 3, at: 0.3, n: 5, gap: 7, x: -0.25, arc: -0.1 },
      { block: 4, at: 0.3, n: 5, gap: 7, x: 0.25, arc: 0.1 },
      { block: 5, at: 0.3, n: 5, gap: 7, x: 0, wave: 0.3 },
      { block: 6, at: 0.3, n: 7, gap: 8, x: 0.3, arc: 0.1 },
      { block: 7, at: 0.3, n: 6, gap: 7, x: -0.3, arc: -0.1 },
      { block: 9, at: 0.3, n: 4, gap: 7, x: 0.2, wave: 0.2 },
      { block: 10, at: 0.3, n: 4, gap: 7, x: -0.2, wave: 0.2 },
      { block: 11, at: 0.3, n: 6, gap: 7, x: 0.1, wave: 0.35 },
      { block: 12, at: 0.3, n: 6, gap: 7, x: -0.25, arc: -0.1 },
      { block: 13, at: 0.3, n: 7, gap: 8, x: 0.3, arc: 0.1 },
      { block: 15, at: 0.3, n: 5, gap: 7, x: 0.3, arc: 0.1 },
      { block: 16, at: 0.3, n: 4, gap: 7, x: -0.25, wave: 0.2 },
      { block: 17, at: 0.3, n: 6, gap: 7, x: 0, wave: 0.35 },
      { block: 18, at: 0.3, n: 6, gap: 7, x: 0.25, arc: 0.1 },
      { block: 19, at: 0.3, n: 5, gap: 7, x: -0.2, arc: -0.08 },
      { block: 20, at: 0.32, n: 7, gap: 8, x: 0, wave: 0.4 },
      { block: 22, at: 0.3, n: 6, gap: 7, x: 0, wave: 0.3 },
    ],
    stars: [
      { block: 2, at: 0.8, x: 0.42 }, { block: 8, at: 0.55, x: -0.32 }, { block: 17, at: 0.78, x: 0.0 }, { block: 20, at: 0.78, x: -0.25 },
    ],
  },
];

// ------------------------- 构建单条赛道 -------------------------
function buildTrack(def) {
  const theme = THEMES[def.theme];
  const segs = [];
  const sections = [];
  let currentY = 0;

  const pushSeg = (curve, y1, y2) => {
    const index = segs.length;
    segs.push({ index, curve, y1, y2, props: [], coins: [], pad: -1, finish: false });
  };

  function addRoad(enter, hold, leave, curve, hill) {
    const startY = currentY;
    const endY = startY + (hill || 0) * SL;
    const total = enter + hold + leave || 1;
    for (let n = 0; n < enter; n++) {
      const y1 = easeInOut(startY, endY, n / total);
      const y2 = easeInOut(startY, endY, (n + 1) / total);
      pushSeg(easeIn(0, curve, n / enter), y1, y2);
    }
    for (let n = 0; n < hold; n++) {
      const t1 = enter + n;
      pushSeg(curve, easeInOut(startY, endY, t1 / total), easeInOut(startY, endY, (t1 + 1) / total));
    }
    for (let n = 0; n < leave; n++) {
      const t1 = enter + hold + n;
      pushSeg(easeInOut(curve, 0, n / leave), easeInOut(startY, endY, t1 / total), easeInOut(startY, endY, (t1 + 1) / total));
    }
    currentY = endY;
  }

  def.blocks.forEach((b, bi) => {
    const start = segs.length;
    const type = b[0];
    if (type === 'S') {
      addRoad(b[1], 0, 0, 0, b[2] || 0);
      sections.push({ index: bi, type: 'straight', start, end: segs.length, curve: 0, hill: b[2] || 0 });
    } else if (type === 'C') {
      const len = b[1];
      const enter = Math.round(len * 0.32);
      const leave = Math.round(len * 0.32);
      const hold = len - enter - leave;
      addRoad(enter, hold, leave, b[2], b[3] || 0);
      sections.push({ index: bi, type: 'curve', start, end: segs.length, curve: b[2], hill: b[3] || 0 });
    } else if (type === 'K') {
      addRoad(b[1], b[2], b[3], b[4], b[5] || 0);
      sections.push({ index: bi, type: 'curve', start, end: segs.length, curve: b[4], hill: b[5] || 0 });
    }
  });

  const N = segs.length;
  // 让坡度在终点回到 0，保证闭环时地势连续
  const drift = segs[N - 1].y2;
  for (const s of segs) {
    const i = s.index;
    s.y1 = s.y1 - drift * (i / N);
    s.y2 = s.y2 - drift * ((i + 1) / N);
  }
  // 收尾处再强制对齐到 0
  if (N > 0) { segs[0].y1 = 0; segs[N - 1].y2 = 0; }

  const track = {
    ...def,
    themeData: theme,
    name: theme.name,
    en: theme.en,
    tag: theme.tag,
    desc: theme.desc,
    difficulty: theme.difficulty,
    driftBonus: theme.driftBonus || 1,
    accent: theme.accent,
    accent2: theme.accent2,
    music: theme.music,
    weather: theme.weather,
    segments: segs,
    sections,
    length: N * SL,
    laps: GAME.LAPS,
    lapSeconds: Math.round((N * SL) / (GAME.MAX_SPEED * 0.8)),
  };

  // 起终点格子与龙门架
  segmentsFinish(segs);
  decorateScenery(track, def);
  placePads(track, def);
  placeCoins(track, def);
  buildMinimap(track);

  return track;
}

function segmentsFinish(segs) {
  const N = segs.length;
  for (let i = 0; i < 3; i++) {
    // 起终点放在第 0 段附近；如果赛道刚好绕回，保持闭环
    segs[i % N].finish = true;
  }
  segs[1].props.push({ name: 'gantry', offset: 0 });
}

function pickWeighted(catalog, rng, total) {
  let r = rng() * total;
  for (const item of catalog) { r -= item.weight; if (r <= 0) return item; }
  return catalog[catalog.length - 1];
}

function decorateScenery(track, def) {
  const segs = track.segments;
  const N = segs.length;
  const catalog = SCENERY[def.theme];
  const total = catalog.reduce((a, b) => a + b.weight, 0);
  const rng = mulberry32(hashStr(def.id) ^ def.seed);
  let i = 14;
  let side = rng() < 0.5 ? 1 : -1;
  let guard = 0;
  while (i < N - 10 && guard++ < 2000) {
    const item = pickWeighted(catalog, rng, total);
    const size = PROP_SIZE[item.name] || 1.2;
    const off = side * (1.0 + size * 0.62 + rng() * 0.55);
    segs[i].props.push({ name: item.name, offset: off });
    // 偶尔在对侧补一个小道具，让路两侧更热闹
    if (rng() < 0.38 && i + 2 < N - 8 && size < 1.6) {
      const small = catalog.filter((c) => (PROP_SIZE[c.name] || 1) <= 1.1);
      if (small.length) {
        const s2 = small[Math.floor(rng() * small.length)];
        const sz2 = PROP_SIZE[s2.name] || 1;
        segs[i + 2].props.push({ name: s2.name, offset: -side * (1.05 + sz2 * 0.62 + rng() * 0.5) });
      }
    }
    side = -side;
    i += Math.floor(item.gapMin + rng() * (item.gapMax - item.gapMin + 1));
  }
}

function sectionSeg(def, sections, blockIdx, at) {
  const sec = sections[blockIdx];
  if (!sec) return 0;
  return Math.round(sec.start + (sec.end - sec.start - 1) * at);
}

function placePads(track, def) {
  const segs = track.segments;
  const N = segs.length;
  track.pads = [];
  (def.pads || []).forEach((p, pi) => {
    const sec = track.sections[p.block];
    if (!sec) return;
    const start = Math.round(sec.start + (sec.end - sec.start) * p.at - p.len / 2);
    const pad = { index: pi, start: mod(start, N), len: p.len, x: p.x ?? 0, halfW: 0.36 };
    track.pads.push(pad);
    for (let k = 0; k < p.len; k++) segs[mod(start + k, N)].pad = pi;
  });
}

function placeCoins(track, def) {
  const segs = track.segments;
  const N = segs.length;
  let cid = 0;
  (def.coins || []).forEach((g, gi) => {
    const sec = track.sections[g.block];
    if (!sec) return;
    const span = (sec.end - sec.start) - (g.n - 1) * g.gap - 2;
    const base = sec.start + Math.round(clamp(span * g.at, 0, Math.max(0, span))) + 1;
    for (let j = 0; j < g.n; j++) {
      const t = g.n > 1 ? j / (g.n - 1) : 0.5;
      const off = clamp((g.x || 0) + (g.wave || 0) * Math.sin(j * 1.15 + gi) + (g.arc || 0) * (t - 0.4), -0.72, 0.72);
      const seg = mod(base + j * g.gap, N);
      segs[seg].coins.push({ id: cid++, seg, offset: off, star: false, lift: 0.17, phase: (j * 0.7 + gi) % 6.28, collected: false });
    }
  });
  (def.stars || []).forEach((g, gi) => {
    const sec = track.sections[g.block];
    if (!sec) return;
    const seg = sectionSeg(def, track.sections, g.block, g.at);
    segs[seg].coins.push({ id: cid++, seg, offset: g.x || 0, star: true, lift: 0.3, phase: gi * 1.3, collected: false });
  });
  track.coinTotal = segs.reduce((a, s) => a + s.coins.filter((c) => !c.star).length, 0);
  track.starTotal = segs.reduce((a, s) => a + s.coins.filter((c) => c.star).length, 0);
}

function buildMinimap(track) {
  const segs = track.segments;
  const N = segs.length;
  let totalCurv = 0;
  for (const s of segs) totalCurv += s.curve;
  const k = totalCurv === 0 ? 0 : Math.sign(totalCurv) * (Math.PI * 2) / Math.abs(totalCurv);

  const raw = [];
  let heading = 0, x = 0, y = 0;
  for (let i = 0; i < N; i++) {
    raw.push([x, y]);
    heading += segs[i].curve * k;
    x += Math.sin(heading);
    y -= Math.cos(heading);
  }
  // 线性修正首尾误差，使路线漂亮闭合
  const dx = x, dy = y;
  for (let i = 0; i < N; i++) {
    raw[i][0] -= dx * (i / N);
    raw[i][1] -= dy * (i / N);
  }
  let minX = Infinity, maxX = -Infinity, minY = Infinity, maxY = -Infinity;
  for (const [px, py] of raw) {
    if (px < minX) minX = px; if (px > maxX) maxX = px;
    if (py < minY) minY = py; if (py > maxY) maxY = py;
  }
  const w = maxX - minX || 1, h = maxY - minY || 1;
  const pad = 9;
  const scale = Math.min((100 - pad * 2) / w, (100 - pad * 2) / h);
  const ox = 50 - ((minX + maxX) / 2) * scale;
  const oy = 50 - ((minY + maxY) / 2) * scale;
  const full = raw.map(([px, py]) => ({ x: px * scale + ox, y: py * scale + oy }));

  const step = Math.max(4, Math.round(N / 140));
  const pts = [];
  for (let i = 0; i < N; i += step) pts.push(full[i]);
  pts.push(full[0]);
  const path = 'M' + pts.map((p) => `${p.x.toFixed(1)},${p.y.toFixed(1)}`).join(' L') + ' Z';
  track.minimap = { full, path, step };
}

const cache = new Map();
export function getTrack(id) {
  if (!cache.has(id)) {
    const def = TRACK_DEFS.find((t) => t.id === id) || TRACK_DEFS[0];
    cache.set(id, buildTrack(def));
  }
  return cache.get(id);
}

export const TRACK_IDS = TRACK_DEFS.map((t) => t.id);
export const TRACK_DEFS_LIST = TRACK_DEFS;
