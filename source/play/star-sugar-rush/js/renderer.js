// 星糖飞车 · 伪 3D 渲染器
// 负责：天空与视差远景、透视公路、道具与金币、AI 卡丁车、玩家卡丁车、粒子与速度感特效

import { GAME, THEMES } from './config.js';
import { mod } from './tracks.js';
import { getBackdrop, getPropSpec, getCoinSprite } from './art.js';
import { drawKartRear, getKartSprite } from './chibi.js';
import { kenney } from './kenney.js';

const SL = GAME.SEG_LEN;

function clamp(v, a, b) { return Math.max(a, Math.min(b, v)); }
function lerp(a, b, t) { return a + (b - a) * t; }
function mixRgb(a, b, t) {
  return [Math.round(a[0] + (b[0] - a[0]) * t), Math.round(a[1] + (b[1] - a[1]) * t), Math.round(a[2] + (b[2] - a[2]) * t)];
}
function rgb(c) { return `rgb(${c[0]},${c[1]},${c[2]})`; }
function rngFrom(seed) {
  let a = seed >>> 0;
  return () => { a |= 0; a = (a + 0x6d2b79f5) | 0; let t = Math.imul(a ^ (a >>> 15), 1 | a); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
}

const SKY = {
  neon: ['#110936', '#31156b', '#9a2f8c', '#f0567e', '#ffb266'],
  candy: ['#35b8d6', '#74dbe4', '#b9f0dd', '#fff2cf'],
  lantern: ['#150e3a', '#371a54', '#822c57', '#da5c50', '#ffb45e'],
  aurora: ['#030d1c', '#071e38', '#0c3450', '#1a566f'],
};

const KART_BASE = 0.5; // AI 车辆宽度（单位：路面半宽）

export class Renderer {
  constructor(canvas) {
    this.canvas = canvas;
    this.ctx = canvas.getContext('2d');
    this.W = 1280; this.H = 720; this.dpr = 1;
    this.themeId = null;
    this.theme = null;
    this.cache = {};
    this.sprites = {};
    this.particles = [];
    this.popups = [];
    this.weather = [];
    this.rings = [];
    this.bgShift = 0;
    this.shake = 0;
    this.flash = null;
    this.sparkAcc = 0;
    this.smokeAcc = 0;
    this.emberAcc = 0;
    this.time = 0;
    this.playerScreen = { x: 640, y: 640, k: 1 };
    kenney.load();
    this.resize();
    this._initWeather();
  }

  resize() {
    const rect = this.canvas.getBoundingClientRect();
    const cssW = Math.max(320, Math.round(rect.width || window.innerWidth));
    const cssH = Math.max(240, Math.round(rect.height || window.innerHeight));
    const dprCap = Math.sqrt(3300000 / (cssW * cssH)); // 控制像素总量，保证高分屏也能稳定 60 帧
    const dpr = Math.max(1, Math.min(window.devicePixelRatio || 1, 2, dprCap));
    this.W = cssW; this.H = cssH; this.dpr = dpr;
    this.canvas.width = Math.round(cssW * dpr);
    this.canvas.height = Math.round(cssH * dpr);
    this.ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    this._initWeather();
  }

  _initWeather() {
    const type = this.theme ? this.theme.weather : 'dust';
    const count = Math.round(clamp((this.W * this.H) / 26000, 24, 70));
    const rng = rngFrom(2024 + count);
    this.weather = [];
    for (let i = 0; i < count; i++) {
      this.weather.push({
        x: rng() * this.W, y: rng() * this.H, r: 1.5 + rng() * 3.5, sp: 0.4 + rng() * 0.9,
        ph: rng() * 6.28, rot: rng() * 6.28, vr: (rng() - 0.5) * 2, kind: Math.floor(rng() * 3),
      });
    }
  }

  ensureTheme(themeId) {
    if (this.themeId === themeId) return;
    this.themeId = themeId;
    this.theme = THEMES[themeId];
    this._initWeather();
    const theme = this.theme;
    const D = GAME.DRAW_DIST + 3;
    // 预先混合雾色，渲染时按距离直接取用
    const palette = [];
    for (let n = 0; n < D; n++) {
      const f = 1 - Math.exp(-Math.pow(n / GAME.DRAW_DIST, 2) * GAME.FOG_DENSITY);
      const fog = theme.fog;
      palette.push({
        ga: rgb(mixRgb(theme.groundA, fog, f)), gb: rgb(mixRgb(theme.groundB, fog, f)),
        ra: rgb(mixRgb(theme.roadA, fog, f)), rb: rgb(mixRgb(theme.roadB, fog, f)),
        ca: rgb(mixRgb(theme.curbA, fog, f)), cb: rgb(mixRgb(theme.curbB, fog, f)),
        lane: rgb(mixRgb(theme.lane, fog, f)), edge: rgb(mixRgb(theme.edge, fog, f)),
        pada: rgb(mixRgb(theme.padA, fog, f)), padb: rgb(mixRgb(theme.padB, fog, f)),
        finW: rgb(mixRgb([250, 247, 255], fog, f)), finB: rgb(mixRgb([24, 20, 46], fog, f)),
      });
    }
    this.palette = palette;
    this.backdrop = getBackdrop(themeId);
    this.sprites = {};
    // 预热常用道具
    const names = ['gantry', 'lamp', 'holoTree', 'candyTreeA', 'lollipop', 'lanternPole', 'snowPineA', 'crystal'];
    for (const n of names) {
      try { getPropSpec(themeId, n); } catch (e) { /* 某些主题没有该道具，忽略 */ }
    }
    this.bgShift = 0;
    this.particles.length = 0; this.popups.length = 0; this.rings.length = 0;
    this.shake = 0; this.flash = null;
  }

  getSprite(themeId, name) {
    const key = themeId + ':' + name;
    if (!this.sprites[key]) this.sprites[key] = getPropSpec(themeId, name);
    return this.sprites[key];
  }

  // ============================ 主渲染入口 ============================
  render(game, dt, time) {
    const ctx = this.ctx;
    const { W, H } = this;
    if (!game.track || !game.player) return;
    this.time = time;
    this.ensureTheme(game.themeId);
    ctx.setTransform(this.dpr, 0, 0, this.dpr, 0, 0);
    ctx.globalAlpha = 1;
    ctx.globalCompositeOperation = 'source-over';

    const p = game.player;
    const track = game.track;
    const segs = track.segments;
    const N = segs.length;
    const L = track.length;
    const pScreen = this._computePlayerScreen(p, W, H);
    this.playerScreen = pScreen;

    // 事件 → 粒子/弹字
    if (game.events && game.events.length) this._consumeEvents(game, pScreen);
    if (dt > 0) {
      this._updateParticles(dt);
      this._updateWeather(dt, p, game);
      this.shake *= Math.exp(-dt * 9);
      if (this.flash) { this.flash.t -= dt; if (this.flash.t <= 0) this.flash = null; }
      // 漂移火花 / 轮胎烟 / 草地尘土 / 加速尾迹
      this._emitPlayerFx(p, dt, pScreen);
    }

    // 屏幕震动
    const sh = this.shake;
    const shx = sh > 0.05 ? Math.sin(time * 87) * sh : 0;
    const shy = sh > 0.05 ? Math.cos(time * 73) * sh * 0.7 : 0;
    ctx.save();
    if (sh > 0.05) ctx.translate(shx, shy);

    // 相机参数
    const trackPos = mod(p.dist, L);
    const camPos = mod(trackPos - GAME.PLAYER_Z, L);
    const baseIndex = Math.floor(camPos / SL) % N;
    const basePct = (camPos % SL) / SL;
    const playerSegIdx = Math.floor(trackPos / SL) % N;
    const playerPct = (trackPos % SL) / SL;
    const pSeg = segs[playerSegIdx];
    const playerY = lerp(pSeg.y1, pSeg.y2, playerPct);
    const camY = playerY + GAME.CAM_H;
    const camX = p.x * GAME.ROAD_W;
    const curSeg = pSeg;

    // 背景视差
    if (dt > 0) {
      const sp = clamp(p.speed / GAME.MAX_SPEED, 0, 1.4);
      this.bgShift += (curSeg.curve * 0.05 * (0.45 + 0.55 * Math.min(1, sp)) + p.steer * 0.022) * dt;
    }

    // 背景 + 地面底色
    this._drawBackground(ctx, time, dt, camPos, p);

    // 投影整条路
    const projected = this._projectRoad(segs, N, baseIndex, basePct, camX, camY, W, H);

    // 公路（近 → 远）
    let maxy = H;
    for (let n = 1; n < GAME.DRAW_DIST; n++) {
      const pr = projected[n];
      if (!pr) continue;
      if (pr.y2 >= pr.y1 || pr.y2 >= maxy) continue;
      const seg = pr.seg;
      const needClip = pr.y1 > maxy + 0.5;
      if (needClip) { ctx.save(); ctx.beginPath(); ctx.rect(-20, -H * 3, W + 40, maxy + H * 3); ctx.clip(); }
      this._drawSegment(ctx, seg, pr, n, W, H, time);
      if (needClip) ctx.restore();
      maxy = pr.y2;
    }

    // 精灵与 AI（远 → 近）
    this._drawSprites(ctx, game, segs, N, baseIndex, projected, W, H, time, dt);

    // 轮胎烟雾（在车身之后、车手之前绘制）
    this._drawSmokeLayer(ctx);

    // 玩家卡丁车
    this._drawPlayer(ctx, game, p, pScreen, time, dt);

    // 粒子、弹字、天气
    this._drawRings(ctx);
    this._drawParticles(ctx);
    this._drawPopups(ctx, dt);
    this._drawWeather(ctx, time);

    // 速度线 & 边缘光
    this._drawBoostOverlay(ctx, game, p, time);

    // 闪屏
    if (this.flash) {
      ctx.save();
      ctx.globalAlpha = clamp(this.flash.t / this.flash.dur, 0, 1) * 0.55;
      ctx.fillStyle = this.flash.color;
      ctx.fillRect(-20, -20, W + 40, H + 40);
      ctx.restore();
    }

    ctx.restore();
  }

  _computePlayerScreen(p, W, H) {
    const yRatio = 0.5 + 0.5 * (GAME.CAM_D / GAME.PLAYER_Z) * GAME.CAM_H; // ≈ 0.889
    const k = clamp(H / 720, 0.56, 1.5) * 1.04;
    return {
      x: W * 0.5 + p.steer * W * 0.012 + (p.driftVisual || 0) * -W * 0.02,
      y: H * yRatio + H * 0.032,
      k,
    };
  }

  // ============================ 事件处理 ============================
  _consumeEvents(game, ps) {
    const { W, H } = this;
    const events = game.events.splice(0, game.events.length);
    for (const e of events) {
      switch (e.type) {
        case 'coin': {
          const star = !!e.star;
          const active = this.popups.filter((q) => q.kind === 'pickup' && q.life > 0.3).length;
          const offs = [0, 1, -1, 2, -2, 3, -3];
          const slot = offs[Math.min(active, offs.length - 1)];
          this.addPopup(`+${e.value || (star ? 300 : 100)}`, ps.x + slot * W * 0.06, ps.y - H * 0.4 + Math.abs(slot) * H * 0.022, star ? '#fff3a0' : '#ffe36e', star ? 32 : 25, 'pickup');
          this._burst(ps.x, ps.y - H * 0.16, star ? 16 : 9, star ? ['#ffe36e', '#fff3a0', '#ffb347'] : ['#ffe36e', '#fff7c9'], 180, 0.55, 'star');
          if (star) { this.shake = Math.max(this.shake, 3); }
          break;
        }
        case 'miniBoost': {
          const tier = e.tier || 1;
          this.addPopup(tier >= 2 ? '涡轮小喷！' : '小喷！', ps.x, ps.y - H * 0.36, tier >= 2 ? '#ffd1f0' : '#b9f6ff', tier >= 2 ? 34 : 28);
          this._burst(ps.x, ps.y - H * 0.08, tier >= 2 ? 16 : 10, tier >= 2 ? ['#ff7ad9', '#ffd166', '#ffffff'] : ['#7fe8ff', '#ffffff', '#ffd166'], 240, 0.45, 'spark');
          this.rings.push({ x: ps.x, y: ps.y - H * 0.08, r: H * 0.06, vr: H * 0.55, life: 0.35, max: 0.35, color: tier >= 2 ? '255,140,225' : '120,235,255', lw: 5 });
          this.shake = Math.max(this.shake, tier >= 2 ? 4 : 2);
          break;
        }
        case 'nitro': {
          this.addPopup('氮气喷射！', ps.x, ps.y - H * 0.4, '#aef7ff', 40);
          this.flash = { t: 0.35, dur: 0.35, color: '#8ff2ff' };
          this.shake = Math.max(this.shake, 10);
          this.rings.push({ x: ps.x, y: ps.y - H * 0.1, r: H * 0.08, vr: H * 0.95, life: 0.45, max: 0.45, color: '130,240,255', lw: 7 });
          this._burst(ps.x, ps.y - H * 0.1, 22, ['#7fe8ff', '#ffffff', '#9d86ff'], 300, 0.55, 'spark');
          break;
        }
        case 'pad': {
          this.addPopup('加速带！', ps.x, ps.y - H * 0.32, '#ffe36e', 28);
          this._burst(ps.x, ps.y - H * 0.06, 10, ['#ffb347', '#ffe36e', '#ffffff'], 220, 0.4, 'spark');
          this.shake = Math.max(this.shake, 4);
          break;
        }
        case 'hit': {
          this.addPopup('碰撞！', ps.x, ps.y - H * 0.28, '#ffb3b3', 26);
          this._burst(ps.x, ps.y - H * 0.12, 10, ['#ffffff', '#ffe36e', '#ff9b9b'], 180, 0.4, 'star');
          this.shake = Math.max(this.shake, 8);
          break;
        }
        case 'reset': {
          this.flash = { t: 0.22, dur: 0.22, color: '#ffffff' };
          this.addPopup('已复位', ps.x, ps.y - H * 0.3, '#ffffff', 26);
          break;
        }
        case 'startBoost': {
          this._burst(ps.x, ps.y - H * 0.06, 14, ['#ffe36e', '#ff9d3c', '#ffffff'], 220, 0.5, 'spark');
          break;
        }
        case 'finish': {
          this.flash = { t: 0.5, dur: 0.5, color: '#fff3c9' };
          break;
        }
      }
    }
  }

  // ============================ 投影 ============================
  _projectRoad(segs, N, baseIndex, basePct, camX, camY, W, H) {
    const D = GAME.DRAW_DIST + 2;
    const projected = new Array(D + 1).fill(null);
    const rem = 1 - basePct;
    // 先走完基础段的剩余部分
    const baseSeg = segs[baseIndex];
    let shift = 0, slope = 0;
    const adv = (d, k) => { shift = shift + slope * d + 0.5 * k * d * d; slope += k * d; };
    adv(rem, baseSeg.curve);
    let z = Math.max(rem * SL, 4);
    const camZ0 = camY;
    for (let n = 1; n < D; n++) {
      const seg = segs[(baseIndex + n) % N];
      const k = seg.curve;
      const z1 = z;
      const x1 = W * 0.5 + (GAME.CAM_D / z1) * (shift - camX) * W * 0.5;
      const y1 = H * 0.5 - (GAME.CAM_D / z1) * (seg.y1 - camZ0) * H * 0.5;
      const w1 = (GAME.CAM_D / z1) * GAME.ROAD_W * W * 0.5;
      const shiftNear = shift;
      adv(1, k);
      z += SL;
      const z2 = z;
      const x2 = W * 0.5 + (GAME.CAM_D / z2) * (shift - camX) * W * 0.5;
      const y2 = H * 0.5 - (GAME.CAM_D / z2) * (seg.y2 - camZ0) * H * 0.5;
      const w2 = (GAME.CAM_D / z2) * GAME.ROAD_W * W * 0.5;
      projected[n] = { n, seg, x1, y1, w1, x2, y2, w2, z1, z2, shiftNear, scale: GAME.CAM_D / z1 };
    }
    // 基准段的远端（用于 AI 插值边界）
    return projected;
  }

  // ============================ 背景 ============================
  _drawBackground(ctx, time, dt, camPos, p) {
    const { W, H } = this;
    const theme = this.theme;
    const hor = H * 0.5;
    const sky = SKY[this.themeId];
    const g = ctx.createLinearGradient(0, 0, 0, hor + H * 0.06);
    const stops = sky.length === 5 ? [0, 0.32, 0.62, 0.86, 1] : [0, 0.38, 0.72, 1];
    sky.forEach((c, i) => g.addColorStop(stops[i], c));
    ctx.fillStyle = g; ctx.fillRect(0, 0, W, hor + H * 0.06);

    // 地面底色（防止路段间隙露出天空）
    const fogGround = this.palette[Math.min(this.palette.length - 1, 70)];
    ctx.fillStyle = fogGround.ga;
    ctx.fillRect(0, hor, W, H - hor + 4);

    // 天体、星空、极光、烟花
    if (this.themeId === 'neon') this._skyNeon(ctx, W, H, hor, time);
    else if (this.themeId === 'candy') this._skyCandy(ctx, W, H, hor, time);
    else if (this.themeId === 'lantern') this._skyLantern(ctx, W, H, hor, time);
    else this._skyAurora(ctx, W, H, hor, time);

    // 视差远景 / 中景
    const far = this.backdrop.far, mid = this.backdrop.mid;
    this._drawStrip(ctx, far, H * 0.43, 0.42, hor + H * 0.028, W);
    this._drawStrip(ctx, mid, H * 0.35, 1.0, hor + H * 0.05, W);

    // 地平线雾光
    const haze = ctx.createLinearGradient(0, hor - H * 0.1, 0, hor + H * 0.06);
    haze.addColorStop(0, 'rgba(' + theme.fog.join(',') + ',0)');
    haze.addColorStop(0.75, 'rgba(' + theme.fog.join(',') + ',0.55)');
    haze.addColorStop(1, 'rgba(' + theme.fog.join(',') + ',0.18)');
    ctx.fillStyle = haze; ctx.fillRect(0, hor - H * 0.1, W, H * 0.17);
  }

  _drawStrip(ctx, layer, dispH, parallax, bottomY, W) {
    const img = layer.canvas;
    const aspect = layer.w / layer.h;
    const dw = dispH * aspect;
    let start = mod(-(this.bgShift || 0) * parallax * 0.11, 1) * dw;
    start -= dw;
    const y = bottomY - dispH;
    for (let x = start; x < W + 4; x += dw) {
      ctx.drawImage(img, x, y, dw + 0.6, dispH);
    }
  }

  _stars(ctx, W, H, hor, time, count, seed, maxY = 0.86) {
    const rng = rngFrom(seed);
    ctx.save();
    for (let i = 0; i < count; i++) {
      const x = rng() * W, y = rng() * hor * maxY;
      const r = 0.6 + rng() * 1.6, ph = rng() * 6.28;
      const tw = 0.45 + 0.55 * (0.5 + 0.5 * Math.sin(time * (1.2 + rng() * 1.4) + ph));
      ctx.globalAlpha = tw * (1 - y / (hor * 1.05)) * 0.95;
      ctx.fillStyle = i % 7 === 0 ? '#ffe7b0' : i % 5 === 0 ? '#aee9ff' : '#ffffff';
      ctx.beginPath(); ctx.arc(x, y, r, 0, Math.PI * 2); ctx.fill();
      if (r > 1.9) { ctx.globalAlpha *= 0.5; ctx.fillRect(x - r * 2.4, y - 0.5, r * 4.8, 1); ctx.fillRect(x - 0.5, y - r * 2.4, 1, r * 4.8); }
    }
    ctx.restore();
  }

  _skyNeon(ctx, W, H, hor, time) {
    this._stars(ctx, W, H, hor, time, 64, 101, 0.62);
    // 复古条纹落日
    const cx = W * 0.68, cy = hor - H * 0.105, r = H * 0.17;
    ctx.save();
    const halo = ctx.createRadialGradient(cx, cy, r * 0.4, cx, cy, r * 2.4);
    halo.addColorStop(0, 'rgba(255,160,90,0.55)'); halo.addColorStop(1, 'rgba(255,120,140,0)');
    ctx.fillStyle = halo; ctx.fillRect(cx - r * 2.5, cy - r * 2.5, r * 5, r * 5);
    ctx.beginPath(); ctx.arc(cx, cy, r, 0, Math.PI * 2); ctx.clip();
    const sg = ctx.createLinearGradient(0, cy - r, 0, cy + r);
    sg.addColorStop(0, '#ffe880'); sg.addColorStop(0.45, '#ffab5e'); sg.addColorStop(1, '#ff4f8b');
    ctx.fillStyle = sg; ctx.fillRect(cx - r, cy - r, r * 2, r * 2);
    // 横条纹
    ctx.fillStyle = 'rgba(80,30,110,0.85)';
    for (let i = 0; i < 6; i++) {
      const yy = cy + r * 0.05 + i * r * 0.17;
      ctx.fillRect(cx - r, yy, r * 2, Math.max(2, r * 0.035 + i * r * 0.015));
    }
    ctx.restore();
    // 探照灯光柱
    ctx.save();
    ctx.globalCompositeOperation = 'lighter';
    for (let i = 0; i < 2; i++) {
      const bx = W * (i === 0 ? 0.16 : 0.9), ang = -Math.PI / 2 + (i === 0 ? 1 : -1) * (0.35 + Math.sin(time * 0.4 + i * 1.7) * 0.25);
      const lg = ctx.createLinearGradient(bx, hor, bx + Math.cos(ang) * H * 0.6, hor + Math.sin(ang) * H * 0.6);
      lg.addColorStop(0, 'rgba(255,140,200,0.20)'); lg.addColorStop(1, 'rgba(120,220,255,0)');
      ctx.fillStyle = lg;
      ctx.beginPath(); ctx.moveTo(bx, hor); ctx.lineTo(bx + Math.cos(ang - 0.08) * H * 0.72, hor + Math.sin(ang - 0.08) * H * 0.72); ctx.lineTo(bx + Math.cos(ang + 0.08) * H * 0.72, hor + Math.sin(ang + 0.08) * H * 0.72); ctx.closePath(); ctx.fill();
    }
    ctx.restore();
  }

  _skyCandy(ctx, W, H, hor, time) {
    // 柔和太阳
    const cx = W * 0.22, cy = hor - H * 0.23, r = H * 0.085;
    const halo = ctx.createRadialGradient(cx, cy, r * 0.5, cx, cy, r * 4.2);
    halo.addColorStop(0, 'rgba(255,250,200,0.85)'); halo.addColorStop(0.35, 'rgba(255,240,170,0.35)'); halo.addColorStop(1, 'rgba(255,240,170,0)');
    ctx.fillStyle = halo; ctx.fillRect(cx - r * 4.5, cy - r * 4.5, r * 9, r * 9);
    ctx.fillStyle = '#fffbe0'; ctx.beginPath(); ctx.arc(cx, cy, r, 0, Math.PI * 2); ctx.fill();
    // 缓慢飘动的云
    const clouds = [[0.12, 0.12, 1.2, 0.02], [0.42, 0.2, 0.8, 0.012], [0.72, 0.1, 1.35, 0.016], [0.92, 0.26, 0.9, 0.01]];
    for (const [fx, fy, s, sp] of clouds) {
      let x = mod(fx * W + time * sp * W - this.bgShift * 24 * s, W + 300) - 150;
      this._cloud(ctx, x, H * fy, H / 720 * s * 1.15, 0.78, '#fffaf2');
    }
    // 小彩旗 / 气球点缀
    const rng = rngFrom(88);
    for (let i = 0; i < 5; i++) {
      const fx = (i + 0.35 + 0.08 * Math.sin(time * 0.4 + i)) / 5;
      const x = mod(fx * W - this.bgShift * 40, W + 100) - 50;
      const y = hor - H * (0.24 + 0.1 * rng()) + Math.sin(time * 1.3 + i) * 7;
      const col = ['#ff9dc0', '#ffd166', '#7fe8d0', '#8fbaff', '#c7a6ff'][i];
      ctx.strokeStyle = 'rgba(255,255,255,0.55)'; ctx.lineWidth = 1.5; ctx.beginPath(); ctx.moveTo(x, y + 26); ctx.quadraticCurveTo(x + 8, y + 48, x - 2, y + 66); ctx.stroke();
      ctx.fillStyle = col; ctx.beginPath(); ctx.ellipse(x, y, 16, 20, 0, 0, Math.PI * 2); ctx.fill();
      ctx.fillStyle = 'rgba(255,255,255,0.45)'; ctx.beginPath(); ctx.ellipse(x - 5, y - 7, 5, 7, -0.4, 0, Math.PI * 2); ctx.fill();
    }
  }

  _cloud(ctx, x, y, s, alpha, color) {
    ctx.save(); ctx.globalAlpha = alpha; ctx.fillStyle = color;
    for (const [dx, dy, r] of [[-52, 6, 30], [-18, -12, 40], [24, -4, 34], [58, 10, 24], [0, 14, 40]]) {
      ctx.beginPath(); ctx.arc(x + dx * s, y + dy * s, r * s, 0, Math.PI * 2); ctx.fill();
    }
    ctx.restore();
  }

  _skyLantern(ctx, W, H, hor, time) {
    this._stars(ctx, W, H, hor, time, 56, 303, 0.72);
    // 满月
    const cx = W * 0.74, cy = hor - H * 0.215, r = H * 0.105;
    const halo = ctx.createRadialGradient(cx, cy, r * 0.7, cx, cy, r * 2.6);
    halo.addColorStop(0, 'rgba(255,236,190,0.55)'); halo.addColorStop(0.45, 'rgba(255,190,130,0.2)'); halo.addColorStop(1, 'rgba(255,170,110,0)');
    ctx.fillStyle = halo; ctx.fillRect(cx - r * 2.7, cy - r * 2.7, r * 5.4, r * 5.4);
    const mg = ctx.createRadialGradient(cx - r * 0.3, cy - r * 0.3, r * 0.1, cx, cy, r);
    mg.addColorStop(0, '#fffbe8'); mg.addColorStop(1, '#ffd89a');
    ctx.fillStyle = mg; ctx.beginPath(); ctx.arc(cx, cy, r, 0, Math.PI * 2); ctx.fill();
    ctx.fillStyle = 'rgba(214,160,110,0.28)';
    for (const [dx, dy, rr] of [[-0.3, -0.15, 0.22], [0.28, 0.2, 0.16], [-0.05, 0.42, 0.12], [0.36, -0.34, 0.1]]) {
      ctx.beginPath(); ctx.ellipse(cx + dx * r, cy + dy * r, rr * r, rr * r * 0.82, 0.4, 0, Math.PI * 2); ctx.fill();
    }
    // 烟花
    ctx.save();
    ctx.globalCompositeOperation = 'lighter';
    const bursts = [[0.24, 0.34, 0, '#ffd36b', '#ff7a6b'], [0.5, 0.46, 1, '#ff8fc8', '#ffe36e'], [0.88, 0.4, 2, '#8fe8ff', '#ffd36b']];
    for (const [fx, fy, phase, c1, c2] of bursts) {
      const period = 3.2;
      const tt = mod(time + phase * 1.13, period);
      if (tt > 1.9) continue;
      const pgr = tt / 1.9;
      const bx = W * fx + Math.sin(phase * 2.1) * W * 0.02, by = hor - H * fy;
      const rad = H * 0.155 * (1 - Math.pow(1 - pgr, 2.4));
      const alpha = (1 - pgr) * 0.95;
      ctx.globalAlpha = alpha;
      // 中心余晖
      const gl = ctx.createRadialGradient(bx, by, 0, bx, by, rad * 1.3);
      gl.addColorStop(0, c1); gl.addColorStop(1, 'rgba(0,0,0,0)');
      ctx.globalAlpha = alpha * 0.22; ctx.fillStyle = gl; ctx.beginPath(); ctx.arc(bx, by, rad * 1.3, 0, Math.PI * 2); ctx.fill();
      ctx.globalAlpha = alpha * 0.75;
      for (let k = 0; k < 26; k++) {
        const a = (k / 26) * Math.PI * 2 + phase;
        const rr = rad * (0.82 + 0.18 * Math.sin(k * 3.7));
        const px = bx + Math.cos(a) * rr, py = by + Math.sin(a) * rr + pgr * pgr * H * 0.055;
        ctx.strokeStyle = k % 2 ? c1 : c2; ctx.lineWidth = 2;
        ctx.beginPath(); ctx.moveTo(px - Math.cos(a) * rad * 0.18, py - Math.sin(a) * rad * 0.18); ctx.lineTo(px, py); ctx.stroke();
        ctx.fillStyle = '#fff7dc'; ctx.beginPath(); ctx.arc(px, py, 2.2, 0, Math.PI * 2); ctx.fill();
      }
    }
    ctx.restore();
    // 孔明灯
    ctx.save();
    for (let i = 0; i < 6; i++) {
      const fx = 0.08 + i * 0.17 + Math.sin(time * 0.25 + i) * 0.02;
      const x = mod(fx * W - this.bgShift * 30, W + 60) - 30;
      const y = hor - H * (0.15 + 0.08 * ((i * 37) % 7) / 7) - mod(time * (5 + i), 40);
      const a = 0.55 + 0.3 * Math.sin(time * 2 + i);
      ctx.globalAlpha = a;
      const kg = ctx.createLinearGradient(0, y - 16, 0, y + 10); kg.addColorStop(0, '#ffe6a0'); kg.addColorStop(1, '#ff8a4c');
      ctx.fillStyle = kg; ctx.beginPath(); ctx.moveTo(x - 7, y - 14); ctx.quadraticCurveTo(x, y - 22, x + 7, y - 14); ctx.lineTo(x + 5, y + 8); ctx.lineTo(x - 5, y + 8); ctx.closePath(); ctx.fill();
      ctx.fillStyle = 'rgba(255,160,70,0.5)'; ctx.beginPath(); ctx.ellipse(x, y + 10, 3, 5, 0, 0, Math.PI * 2); ctx.fill();
    }
    ctx.restore();
  }

  _skyAurora(ctx, W, H, hor, time) {
    this._stars(ctx, W, H, hor, time, 90, 707, 0.82);
    // 极光光幕
    ctx.save();
    ctx.globalCompositeOperation = 'lighter';
    const bands = [
      { base: 0.34, amp: 0.055, h: 0.22, c1: '120,255,196', c2: '70,200,255', sp: 0.22, seed: 0.0 },
      { base: 0.46, amp: 0.075, h: 0.17, c1: '150,140,255', c2: '80,230,255', sp: 0.17, seed: 1.8 },
      { base: 0.25, amp: 0.04, h: 0.13, c1: '130,255,220', c2: '90,160,255', sp: 0.27, seed: 3.4 },
    ];
    const step = Math.max(12, W / 90);
    for (const b of bands) {
      for (let x = -step; x < W + step; x += step) {
        const u = x / W;
        const wave = Math.sin(u * Math.PI * 2 * 1.5 + time * b.sp + b.seed) * 0.06 + Math.sin(u * Math.PI * 2 * 3.1 - time * b.sp * 0.7 + b.seed * 2) * 0.03;
        const top = hor - H * (b.base + b.amp + wave);
        const hh = H * b.h * (0.72 + 0.32 * Math.sin(u * 9 + time * 0.5 + b.seed));
        const g = ctx.createLinearGradient(0, top - hh, 0, top + H * 0.02);
        g.addColorStop(0, `rgba(${b.c1},0)`);
        g.addColorStop(0.55, `rgba(${b.c2},0.10)`);
        g.addColorStop(0.9, `rgba(${b.c1},0.34)`);
        g.addColorStop(1, 'rgba(150,255,220,0)');
        ctx.fillStyle = g;
        ctx.fillRect(x, top - hh, step + 1.2, hh + H * 0.03);
      }
    }
    ctx.restore();
    // 月牙
    const cx = W * 0.82, cy = hor - H * 0.34, r = H * 0.06;
    const halo = ctx.createRadialGradient(cx, cy, r * 0.3, cx, cy, r * 3.2);
    halo.addColorStop(0, 'rgba(200,235,255,0.35)'); halo.addColorStop(1, 'rgba(200,235,255,0)');
    ctx.fillStyle = halo; ctx.fillRect(cx - r * 3.3, cy - r * 3.3, r * 6.6, r * 6.6);
    ctx.save();
    ctx.beginPath(); ctx.arc(cx, cy, r, 0, Math.PI * 2); ctx.clip();
    ctx.fillStyle = '#effaff'; ctx.fillRect(cx - r, cy - r, r * 2, r * 2);
    // 用同一片夜空渐变“挖”出月牙（避免在主画布上使用 destination-out）
    const hole = ctx.createLinearGradient(0, 0, 0, hor + H * 0.06);
    SKY.aurora.forEach((c, i) => hole.addColorStop([0, 0.38, 0.72, 1][i], c));
    ctx.fillStyle = hole;
    ctx.beginPath(); ctx.arc(cx + r * 0.42, cy - r * 0.14, r * 0.86, 0, Math.PI * 2); ctx.fill();
    ctx.restore();
  }

  // ============================ 公路 ============================
  _drawSegment(ctx, seg, pr, n, W, H, time) {
    const { x1, y1, w1, x2, y2, w2 } = pr;
    const pal = this.palette[Math.min(n, this.palette.length - 1)];
    const dark = Math.floor(seg.index / GAME.RUMBLE_LEN) % 2 === 0;

    // 草地 / 雪地 / 地面
    ctx.fillStyle = dark ? pal.ga : pal.gb;
    ctx.fillRect(0, y2, W, Math.max(1, y1 - y2 + 1));

    // 主路面
    ctx.fillStyle = dark ? pal.ra : pal.rb;
    ctx.beginPath();
    ctx.moveTo(x1 - w1, y1); ctx.lineTo(x1 + w1, y1); ctx.lineTo(x2 + w2, y2); ctx.lineTo(x2 - w2, y2); ctx.closePath(); ctx.fill();

    // 路肩（红白相间的路缘石）
    const r1 = w1 * 0.095, r2 = w2 * 0.095;
    ctx.fillStyle = dark ? pal.ca : pal.cb;
    // 左
    ctx.beginPath(); ctx.moveTo(x1 - w1, y1); ctx.lineTo(x1 - w1 + r1, y1); ctx.lineTo(x2 - w2 + r2, y2); ctx.lineTo(x2 - w2, y2); ctx.closePath(); ctx.fill();
    // 右
    ctx.beginPath(); ctx.moveTo(x1 + w1, y1); ctx.lineTo(x1 + w1 - r1, y1); ctx.lineTo(x2 + w2 - r2, y2); ctx.lineTo(x2 + w2, y2); ctx.closePath(); ctx.fill();

    // 内侧白线
    const e1 = w1 * 0.018, e2 = w2 * 0.018;
    ctx.fillStyle = pal.edge;
    const drawEdge = (side) => {
      const a1 = x1 + side * w1 * 0.845, b1 = x1 + side * (w1 * 0.845 - e1);
      const a2 = x2 + side * w2 * 0.845, b2 = x2 + side * (w2 * 0.845 - e2);
      ctx.beginPath(); ctx.moveTo(a1, y1); ctx.lineTo(b1, y1); ctx.lineTo(b2, y2); ctx.lineTo(a2, y2); ctx.closePath(); ctx.fill();
    };
    drawEdge(-1); drawEdge(1);

    // 车道虚线（3 车道 → 2 条虚线）
    if (!seg.finish && (seg.index % 9) < 5) {
      ctx.fillStyle = pal.lane;
      const lanes = GAME.LANES;
      for (let l = 1; l < lanes; l++) {
        const off = -1 + (2 * l) / lanes;
        const a1 = x1 + off * w1, a2 = x2 + off * w2;
        const hw1 = w1 * 0.011, hw2 = w2 * 0.011;
        ctx.beginPath(); ctx.moveTo(a1 - hw1, y1); ctx.lineTo(a1 + hw1, y1); ctx.lineTo(a2 + hw2, y2); ctx.lineTo(a2 - hw2, y2); ctx.closePath(); ctx.fill();
      }
    }

    // 加速带
    if (seg.pad >= 0) {
      ctx.fillStyle = dark ? pal.pada : pal.padb;
      const pw1 = w1 * 0.42, pw2 = w2 * 0.42;
      ctx.beginPath(); ctx.moveTo(x1 - pw1, y1); ctx.lineTo(x1 + pw1, y1); ctx.lineTo(x2 + pw2, y2); ctx.lineTo(x2 - pw2, y2); ctx.closePath(); ctx.fill();
      ctx.fillStyle = 'rgba(255,255,255,0.85)';
      for (const side of [-1, 1]) {
        const a1 = x1 + side * pw1, b1 = a1 - side * w1 * 0.035;
        const a2 = x2 + side * pw2, b2 = a2 - side * w2 * 0.035;
        ctx.beginPath(); ctx.moveTo(a1, y1); ctx.lineTo(b1, y1); ctx.lineTo(b2, y2); ctx.lineTo(a2, y2); ctx.closePath(); ctx.fill();
      }
      // 中央箭头
      if (seg.index % 3 === 0) {
        ctx.fillStyle = 'rgba(255,255,255,0.7)';
        const t0 = 0.28, t1 = 0.62;
        const mx1 = lerp(x1, x2, t0), my1 = lerp(y1, y2, t0), mw1 = lerp(w1, w2, t0);
        const mx2 = lerp(x1, x2, t1), my2 = lerp(y1, y2, t1), mw2 = lerp(w1, w2, t1);
        for (const side of [-1, 1]) {
          ctx.beginPath();
          ctx.moveTo(mx2, my2);
          ctx.lineTo(mx2 + side * mw2 * 0.24, my2 + (my1 - my2) * 0.25);
          ctx.lineTo(mx2 + side * mw2 * 0.11, my2 + (my1 - my2) * 0.25);
          ctx.lineTo(mx2 + side * mw2 * 0.04, my2 + (my1 - my2) * 0.42);
          ctx.closePath(); ctx.fill();
        }
      }
    }

    // 起终点黑白格
    if (seg.finish) {
      const cols = 10, rows = 2;
      for (let r = 0; r < rows; r++) {
        const tA = r / rows, tB = (r + 1) / rows;
        const cxa = lerp(x1, x2, tA), cya = lerp(y1, y2, tA), cwa = lerp(w1, w2, tA) * 0.9;
        const cxb = lerp(x1, x2, tB), cyb = lerp(y1, y2, tB), cwb = lerp(w1, w2, tB) * 0.9;
        for (let c = 0; c < cols; c++) {
          const u0 = (c / cols) * 2 - 1, u1 = ((c + 1) / cols) * 2 - 1;
          ctx.fillStyle = (c + r + seg.index) % 2 === 0 ? pal.finW : pal.finB;
          ctx.beginPath();
          ctx.moveTo(cxa + u0 * cwa, cya); ctx.lineTo(cxa + u1 * cwa, cya);
          ctx.lineTo(cxb + u1 * cwb, cyb); ctx.lineTo(cxb + u0 * cwb, cyb);
          ctx.closePath(); ctx.fill();
        }
      }
    }
  }

  // ============================ 精灵与 AI ============================
  _drawSprites(ctx, game, segs, N, baseIndex, projected, W, H, time, dt) {
    const themeId = this.themeId;
    const p = game.player;
    const D = GAME.DRAW_DIST;
    const track = game.track;
    const L = track.length;
    const fogAlpha = (n) => 1 - (1 - Math.exp(-Math.pow(n / D, 2) * GAME.FOG_DENSITY)) * 0.88;

    // AI 按所在路段分桶
    const buckets = new Map();
    for (const ai of game.ais) {
      const pos = mod(ai.dist, L);
      const segIdx = Math.floor(pos / SL) % N;
      let n = (segIdx - baseIndex + N) % N;
      if (n === 0) n = N; // 基准段前方的第一段（投影从 1 开始）
      if (n >= 1 && n < D - 1) {
        const pct = (pos % SL) / SL;
        if (!buckets.has(n)) buckets.set(n, []);
        buckets.get(n).push({ ai, pct });
      }
    }

    const coinSprite = { c: getCoinSprite(false), s: getCoinSprite(true) };
    const kartCache = this.kartSprites || (this.kartSprites = {});

    for (let n = D - 1; n >= 1; n--) {
      const pr = projected[n];
      if (!pr) continue;
      const seg = segs[(baseIndex + n) % N];
      const alpha = clamp(fogAlpha(n), 0, 1);
      if (alpha < 0.04) continue;

      // 道具
      for (const prop of seg.props) {
        if (prop.name === 'gantry') {
          if (n < 3) continue;
          const spec = this.getSprite(themeId, 'gantry');
          if (!spec) continue;
          const dw = pr.w1 * spec.size * 1.04;
          const dh = dw * spec.aspect;
          ctx.globalAlpha = alpha;
          ctx.drawImage(spec.canvas, pr.x1 - dw / 2 + prop.offset * pr.w1, pr.y1 - dh + pr.w1 * 0.02, dw, dh);
          ctx.globalAlpha = 1;
          continue;
        }
        const spec = this.getSprite(themeId, prop.name);
        if (!spec) continue;
        const dw = pr.w1 * spec.size;
        const dh = dw * spec.aspect;
        const px = pr.x1 + prop.offset * pr.w1;
        if (px + dw * 0.55 < 0 || px - dw * 0.55 > W) continue;
        if (dw < 1.2) continue;
        ctx.globalAlpha = alpha;
        ctx.drawImage(spec.canvas, px - dw * 0.5, pr.y1 - dh + 2, dw, dh);
        ctx.globalAlpha = 1;
      }

      // 星糖金币
      for (const coin of seg.coins) {
        if (coin.collected) continue;
        const spr = coin.star ? coinSprite.s : coinSprite.c;
        const dw = pr.w1 * (coin.star ? 0.34 : 0.19);
        if (dw < 1.2) continue;
        const cx = pr.x1 + coin.offset * pr.w1;
        if (cx + dw < 0 || cx - dw > W) continue;
        const cy = pr.y1 - pr.w1 * (coin.lift + 0.07) - Math.sin(time * 2.6 + coin.phase) * pr.w1 * 0.025;
        const squash = coin.star ? 0.86 + 0.14 * Math.sin(time * 3 + coin.phase) : 0.3 + 0.7 * Math.abs(Math.cos(time * 4.2 + coin.phase));
        const dh = dw;
        ctx.globalAlpha = alpha;
        ctx.drawImage(spr.canvas, cx - (dw * squash) / 2, cy - dh / 2, dw * squash, dh);
        ctx.globalAlpha = 1;
      }

      // AI 卡丁车
      const bucket = buckets.get(n);
      if (bucket) {
        for (const item of bucket) {
          const { ai, pct } = item;
          const next = projected[n + 1];
          if (!next) continue;
          const cx = lerp(pr.x1, next.x1, pct) + ai.x * lerp(pr.w1, next.w1, pct);
          const cy = lerp(pr.y1, next.y1, pct) + 2;
          const sw = lerp(pr.w1, next.w1, pct);
          const dw = sw * KART_BASE;
          if (dw < 2 || cx + dw < -20 || cx - dw > W + 20) continue;
          if (!kartCache[ai.char.id]) kartCache[ai.char.id] = getKartSprite(ai.char);
          const spr = kartCache[ai.char.id];
          const dh = dw * (spr.h / spr.w);
          const ax = dw * (spr.anchorX / spr.w), ay = dh * (spr.anchorY / spr.h);
          ctx.save();
          ctx.globalAlpha = alpha;
          ctx.translate(cx, cy);
          // 过弯侧倾
          const lean = clamp(-(ai.curveNow || 0) * 0.028 * (ai.speed / GAME.MAX_SPEED), -0.14, 0.14) + clamp((ai.laneVel || 0) * 0.05, -0.1, 0.1);
          ctx.rotate(lean);
          // 加速尾焰
          if (ai.boostTime > 0) {
            ctx.save();
            ctx.globalCompositeOperation = 'lighter';
            const fl = 0.7 + 0.3 * Math.sin(time * 35 + ai.id);
            for (const s of [-1, 1]) {
              const gg = ctx.createRadialGradient(s * ax * 0.24, -ay * 0.1, 1, s * ax * 0.24, -ay * 0.04, ax * 0.3 * fl);
              gg.addColorStop(0, 'rgba(255,255,255,0.95)'); gg.addColorStop(0.4, 'rgba(255,210,90,0.85)'); gg.addColorStop(1, 'rgba(255,120,40,0)');
              ctx.fillStyle = gg; ctx.beginPath(); ctx.ellipse(s * ax * 0.24, -ay * 0.02, ax * 0.2 * fl, ax * 0.34 * fl, 0, 0, Math.PI * 2); ctx.fill();
            }
            ctx.restore();
          }
          ctx.drawImage(spr.canvas, -ax, -ay, dw, dh);
          ctx.restore();
          ctx.globalAlpha = 1;
        }
      }
    }
  }

  // ============================ 玩家卡丁车 ============================
  _drawPlayer(ctx, game, p, ps, time, dt) {
    const { H } = this;
    const char = p.char;
    const speedPct = clamp(p.speed / GAME.MAX_SPEED, 0, 1.5);
    const boost = p.boostTime > 0 ? clamp(p.boostTime / 0.35 + 0.35, 0, 1) : 0;
    const nitro = p.boostType === 'nitro' && p.boostTime > 0;
    const k = ps.k;
    // 车身随转向/漂移倾斜
    const driftAngle = p.driftVisual || 0;
    const steerTilt = p.steer * 0.045 * Math.min(1, speedPct * 2 + 0.2);
    const rot = driftAngle * 0.94 + steerTilt;
    const bounce = Math.sin(time * (10 + speedPct * 14)) * (0.6 + speedPct * 1.2) + (p.offroad ? Math.sin(time * 55) * 2.4 : 0);
    const bobX = p.drifting ? -p.driftDir * k * 6 : 0;

    ctx.save();
    // 地面投影（单独绘制，不随车身旋转太多）
    ctx.save();
    ctx.translate(ps.x, ps.y + 4 * k);
    ctx.fillStyle = 'rgba(8, 6, 26, 0.36)';
    ctx.beginPath(); ctx.ellipse(0, 0, 152 * k, 24 * k, driftAngle * 0.5, 0, Math.PI * 2); ctx.fill();
    ctx.restore();

    // 加速光环
    if (boost > 0) {
      ctx.save();
      ctx.globalCompositeOperation = 'lighter';
      const col = nitro ? '110,235,255' : '255,180,70';
      const gg = ctx.createRadialGradient(ps.x, ps.y - 40 * k, 10, ps.x, ps.y - 30 * k, 200 * k);
      gg.addColorStop(0, `rgba(${col},${0.32 * boost})`); gg.addColorStop(1, `rgba(${col},0)`);
      ctx.fillStyle = gg; ctx.beginPath(); ctx.ellipse(ps.x, ps.y - 20 * k, 200 * k, 150 * k, 0, 0, Math.PI * 2); ctx.fill();
      ctx.restore();
    }

    ctx.translate(ps.x + bobX, ps.y + bounce * k);
    ctx.rotate(rot);
    ctx.scale(k, k);
    drawKartRear(ctx, char, {
      shadow: false, time, steer: p.steer, boost, nitro, driftTier: p.driftTier || 0,
    });
    ctx.restore();
  }

  // ============================ 玩家特效 ============================
  _emitPlayerFx(p, dt, ps) {
    const { H, W } = this;
    if (!p) return;
    const speedPct = clamp(p.speed / GAME.MAX_SPEED, 0, 1.5);
    const k = ps.k;
    // 漂移火花 / 白烟
    if (p.drifting && speedPct > 0.22) {
      const tier = p.driftTier || 0;
      const cols = tier >= 2 ? ['#ff8fe0', '#ffe36e', '#ffffff'] : tier === 1 ? ['#ffe36e', '#ffb347', '#fff3c0'] : ['#7fe8ff', '#b9f6ff', '#ffffff'];
      this.sparkAcc += dt * (tier >= 2 ? 95 : 70);
      while (this.sparkAcc >= 1) {
        this.sparkAcc -= 1;
        const side = Math.random() < 0.5 ? -1 : 1;
        const wx = ps.x + side * 112 * k - p.driftDir * 40 * k;
        const wy = ps.y - 14 * k;
        const outward = -p.driftDir;
        this.particles.push({
          type: 'spark', x: wx + (Math.random() - 0.5) * 20 * k, y: wy + (Math.random() - 0.5) * 8 * k,
          vx: (outward * (120 + Math.random() * 260) + (Math.random() - 0.5) * 140) * k, vy: -(90 + Math.random() * 260) * k,
          g: 720 * k, life: 0.28 + Math.random() * 0.24, max: 0.52, size: (2 + Math.random() * 3.2) * k,
          color: cols[Math.floor(Math.random() * cols.length)], rot: Math.random() * 6, vr: (Math.random() - 0.5) * 16, drag: 0.9,
          variant: Math.floor(Math.random() * 5),
        });
      }
      this.smokeAcc += dt;
      if (this.smokeAcc > 0.045) {
        this.smokeAcc = 0;
        for (const side of [-1, 1]) {
          this.particles.push({
            type: 'smoke', x: ps.x + side * 112 * k - p.driftDir * 30 * k, y: ps.y - 8 * k,
            vx: (-p.driftDir * 60 + (Math.random() - 0.5) * 50) * k, vy: -(30 + Math.random() * 40) * k,
            g: -20 * k, life: 0.36 + Math.random() * 0.24, max: 0.6, size: (10 + Math.random() * 8) * k, grow: 46 * k,
            color: p.offroad ? '225,210,190' : '225,220,250', drag: 0.94, alpha: 0.22, variant: Math.floor(Math.random() * 6),
          });
        }
      }
      // 集气升级的一瞬间火花爆发
      if (p.driftTier > (p._prevTier || 0)) {
        this._burst(ps.x, ps.y - 12 * k, 10, cols, 200, 0.4, 'spark');
      }
      p._prevTier = p.driftTier;
    } else {
      p._prevTier = 0;
    }

    // 草地 / 雪地尘土
    if (p.offroad && speedPct > 0.15 && dt > 0) {
      this.smokeAcc += dt;
      if (this.smokeAcc > 0.06) {
        this.smokeAcc = 0;
        const cols = this.themeId === 'aurora' ? '244,251,255' : this.themeId === 'candy' ? '215,245,200' : this.themeId === 'lantern' ? '200,180,190' : '190,170,230';
        for (const side of [-1, 1]) {
          this.particles.push({
            type: 'smoke', x: ps.x + side * 108 * k, y: ps.y - 2 * k,
            vx: (side * 40 + (Math.random() - 0.5) * 70) * k, vy: -(40 + Math.random() * 70) * k,
            g: 40 * k, life: 0.36 + Math.random() * 0.22, max: 0.58, size: (10 + Math.random() * 9) * k, grow: 44 * k,
            color: cols, drag: 0.93, alpha: 0.3, variant: Math.floor(Math.random() * 6),
          });
        }
      }
    }

    // 加速尾迹火星
    if (p.boostTime > 0 && dt > 0) {
      const nitro = p.boostType === 'nitro';
      const cols = nitro ? ['#8ff2ff', '#ffffff', '#9d86ff'] : ['#ffe36e', '#ffb347', '#ffffff'];
      this.emberAcc += dt * (nitro ? 60 : 34);
      while (this.emberAcc >= 1) {
        this.emberAcc -= 1;
        const side = Math.random() < 0.5 ? -1 : 1;
        this.particles.push({
          type: 'ember', x: ps.x + side * 44 * k, y: ps.y - 24 * k,
          vx: (side * 60 + (Math.random() - 0.5) * 120) * k, vy: (120 + Math.random() * 180) * k,
          g: 120 * k, life: 0.22 + Math.random() * 0.2, max: 0.42, size: (2.5 + Math.random() * 3.5) * k,
          color: cols[Math.floor(Math.random() * cols.length)], drag: 0.92, variant: Math.floor(Math.random() * 4),
        });
      }
    }
  }

  _burst(x, y, count, colors, speed, life, type = 'spark') {
    for (let i = 0; i < count; i++) {
      const a = Math.random() * Math.PI * 2, sp = speed * (0.35 + Math.random() * 0.75);
      this.particles.push({
        type, x, y, vx: Math.cos(a) * sp, vy: Math.sin(a) * sp - speed * 0.25, g: type === 'star' ? 420 : 300,
        life: life * (0.65 + Math.random() * 0.65), max: life * 1.2, size: (type === 'star' ? 7 : 3) + Math.random() * (type === 'star' ? 7 : 3),
        color: colors[Math.floor(Math.random() * colors.length)], rot: Math.random() * 6, vr: (Math.random() - 0.5) * 14, drag: 0.93,
        variant: Math.floor(Math.random() * 5),
      });
    }
  }

  _updateParticles(dt) {
    const arr = this.particles;
    for (let i = arr.length - 1; i >= 0; i--) {
      const q = arr[i];
      q.life -= dt;
      if (q.life <= 0) { arr.splice(i, 1); continue; }
      q.vy += (q.g || 0) * dt;
      if (q.drag) { const d = Math.pow(q.drag, dt * 60); q.vx *= d; q.vy *= d; }
      q.x += q.vx * dt; q.y += q.vy * dt;
      if (q.rot !== undefined) q.rot += (q.vr || 0) * dt;
      if (q.grow) q.size += q.grow * dt;
    }
    for (let i = this.rings.length - 1; i >= 0; i--) {
      const r = this.rings[i]; r.life -= dt; if (r.life <= 0) { this.rings.splice(i, 1); continue; }
      r.r += r.vr * dt;
    }
    for (let i = this.popups.length - 1; i >= 0; i--) {
      const q = this.popups[i]; q.life -= dt; if (q.life <= 0) { this.popups.splice(i, 1); continue; }
      q.y -= 64 * dt; q.x += Math.sin(q.life * 9 + q.seed) * 10 * dt;
    }
  }

  _drawParticles(ctx) {
    ctx.save();
    for (const q of this.particles) {
      const a = clamp(q.life / (q.max || 0.5), 0, 1);
      if (q.type === 'smoke') {
        continue;
      } else if (q.type === 'star') {
        ctx.globalCompositeOperation = 'source-over';
        ctx.globalAlpha = a;
        ctx.save(); ctx.translate(q.x, q.y); ctx.rotate(q.rot || 0);
        const cvStar = kenney.tintedCanvas('star', q.variant || 0, q.color);
        if (cvStar) {
          const s2 = q.size * 4.4;
          ctx.shadowColor = q.color; ctx.shadowBlur = 8;
          ctx.drawImage(cvStar, -s2 / 2, -s2 / 2, s2, s2);
        } else {
          ctx.fillStyle = q.color; ctx.strokeStyle = 'rgba(50,30,20,0.55)'; ctx.lineWidth = 2;
          ctx.beginPath();
          for (let k = 0; k < 10; k++) {
            const rr = k % 2 === 0 ? q.size : q.size * 0.45;
            const an = (k * Math.PI) / 5 - Math.PI / 2;
            const px = Math.cos(an) * rr, py = Math.sin(an) * rr;
            if (k === 0) ctx.moveTo(px, py); else ctx.lineTo(px, py);
          }
          ctx.closePath(); ctx.fill(); ctx.stroke();
        }
        ctx.restore();
      } else {
        ctx.globalCompositeOperation = 'lighter';
        ctx.globalAlpha = a;
        ctx.save(); ctx.translate(q.x, q.y); ctx.rotate(q.rot || 0);
        const cvSpark = q.type === 'ember'
          ? kenney.tintedCanvas('flame', q.variant || 0, q.color)
          : kenney.tintedCanvas('spark', q.variant || 0, q.color);
        if (cvSpark) {
          const s2 = q.size * (q.type === 'ember' ? 5.2 : 6.0);
          ctx.drawImage(cvSpark, -s2 / 2, -s2 / 2, s2, s2);
        } else if (q.type === 'ember') {
          ctx.fillStyle = q.color; ctx.beginPath(); ctx.arc(0, 0, q.size, 0, Math.PI * 2); ctx.fill();
        } else {
          ctx.fillStyle = q.color; ctx.fillRect(-q.size * 1.6, -q.size * 0.45, q.size * 3.2, q.size * 0.9);
        }
        ctx.restore();
      }
    }
    ctx.restore();
  }

  _drawSmokeLayer(ctx) {
    ctx.save();
    ctx.globalCompositeOperation = 'source-over';
    for (const q of this.particles) {
      if (q.type !== 'smoke') continue;
      const a = clamp(q.life / (q.max || 0.6), 0, 1);
      // Kenney Particle Pack 的烟雾贴图（按当前颜色缓存染色）
      const cv = kenney.tintedCanvas('smoke', q.variant || 0, `rgb(${q.color})`);
      if (cv) {
        const s = q.size * 3.1;
        ctx.globalAlpha = a * (q.alpha ?? 0.2) * 1.25;
        ctx.drawImage(cv, q.x - s / 2, q.y - s / 2, s, s);
        continue;
      }
      ctx.globalAlpha = a * (q.alpha ?? 0.2);
      const g = ctx.createRadialGradient(q.x, q.y, 0, q.x, q.y, q.size);
      g.addColorStop(0, `rgba(${q.color},0.9)`);
      g.addColorStop(0.55, `rgba(${q.color},0.45)`);
      g.addColorStop(1, `rgba(${q.color},0)`);
      ctx.fillStyle = g;
      ctx.beginPath(); ctx.arc(q.x, q.y, q.size, 0, Math.PI * 2); ctx.fill();
    }
    ctx.restore();
  }

  _drawRings(ctx) {
    ctx.save();
    ctx.globalCompositeOperation = 'lighter';
    for (const r of this.rings) {
      ctx.globalAlpha = clamp(r.life / r.max, 0, 1) * 0.7;
      ctx.strokeStyle = `rgb(${r.color})`; ctx.lineWidth = r.lw;
      ctx.beginPath(); ctx.ellipse(r.x, r.y, r.r, r.r * 0.55, 0, 0, Math.PI * 2); ctx.stroke();
    }
    ctx.restore();
  }

  addPopup(text, x, y, color = '#ffffff', size = 28, kind = 'other') {
    // 限制同屏弹字数量，避免刷屏
    if (this.popups.length > 9) this.popups.splice(0, this.popups.length - 9);
    this.popups.push({ text, x, y, color, size, kind, life: 0.9, max: 0.9, seed: Math.random() * 6 });
  }

  _drawPopups(ctx, dt) {
    if (!this.popups.length) return;
    const { W, H } = this;
    ctx.save();
    ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
    for (const q of this.popups) {
      const t = clamp(q.life / q.max, 0, 1);
      const pop = q.life > q.max - 0.16 ? 1 + (q.max - q.life) / 0.16 * 0.28 : 1;
      const fs = Math.round(q.size * (H / 720) * pop);
      ctx.globalAlpha = Math.min(1, t * 2.2);
      ctx.font = `900 ${fs}px "PingFang SC", "Microsoft YaHei", "Arial Black", sans-serif`;
      ctx.lineWidth = Math.max(4, fs * 0.22); ctx.strokeStyle = 'rgba(28, 18, 54, 0.92)'; ctx.lineJoin = 'round';
      ctx.strokeText(q.text, q.x, q.y);
      ctx.fillStyle = q.color; ctx.fillText(q.text, q.x, q.y);
    }
    ctx.restore();
  }

  _updateWeather(dt, p, game) {
    const { W, H } = this;
    const type = this.theme.weather;
    const sp = clamp(p.speed / GAME.MAX_SPEED, 0, 1.5);
    const drift = p.steer || 0;
    for (const w of this.weather) {
      w.ph += dt * (0.8 + w.sp);
      if (type === 'snow') {
        w.y += (34 + w.r * 16 + sp * 55) * w.sp * dt;
        w.x += (-28 - sp * 110 + Math.sin(w.ph * 1.6) * 26 - drift * 80) * dt;
        w.rot += w.vr * dt;
      } else if (type === 'petal') {
        w.y += (22 + w.r * 9 + sp * 26) * w.sp * dt;
        w.x += (-22 - sp * 70 + Math.sin(w.ph * 1.3) * 34 - drift * 60) * dt;
        w.rot += w.vr * 2.2 * dt;
      } else if (type === 'ember') {
        w.y -= (12 + w.r * 7 + sp * 18) * w.sp * dt;
        w.x += (-14 - sp * 48 + Math.sin(w.ph * 1.5) * 22 - drift * 44) * dt;
      } else {
        w.y += (6 + w.r * 4) * w.sp * dt;
        w.x += (-16 - sp * 60 + Math.sin(w.ph) * 18 - drift * 50) * dt;
      }
      if (w.y > H + 20) { w.y = -20; w.x = Math.random() * W; }
      if (w.y < -20) { w.y = H + 20; w.x = Math.random() * W; }
      if (w.x < -20) w.x += W + 40;
      if (w.x > W + 20) w.x -= W + 40;
    }
  }

  _drawWeather(ctx, time) {
    const { W, H } = this;
    const type = this.theme.weather;
    ctx.save();
    for (const w of this.weather) {
      const fade = clamp(Math.min(w.y, H - w.y) / 60 + 0.2, 0, 1);
      if (type === 'snow') {
        ctx.globalCompositeOperation = 'source-over';
        ctx.globalAlpha = 0.55 * fade * w.sp;
        ctx.fillStyle = '#ffffff';
        ctx.beginPath(); ctx.arc(w.x, w.y, w.r * 0.62, 0, Math.PI * 2); ctx.fill();
      } else if (type === 'petal') {
        ctx.globalCompositeOperation = 'source-over';
        ctx.globalAlpha = 0.62 * fade;
        ctx.fillStyle = ['#ffe1ec', '#ffc3d9', '#fff5e0'][w.kind];
        ctx.save(); ctx.translate(w.x, w.y); ctx.rotate(w.rot);
        ctx.beginPath(); ctx.ellipse(0, 0, w.r * 1.5, w.r * 0.72, 0, 0, Math.PI * 2); ctx.fill();
        ctx.restore();
      } else if (type === 'ember') {
        ctx.globalCompositeOperation = 'lighter';
        const tw = 0.35 + 0.65 * (0.5 + 0.5 * Math.sin(w.ph * 2.2));
        ctx.globalAlpha = 0.55 * fade * tw;
        ctx.fillStyle = w.kind === 0 ? '#ffb45e' : w.kind === 1 ? '#ffd98a' : '#ff8f7a';
        ctx.beginPath(); ctx.arc(w.x, w.y, w.r * 0.55, 0, Math.PI * 2); ctx.fill();
      } else {
        ctx.globalCompositeOperation = 'lighter';
        const tw = 0.4 + 0.6 * (0.5 + 0.5 * Math.sin(w.ph * 2));
        ctx.globalAlpha = 0.5 * fade * tw;
        ctx.fillStyle = w.kind === 0 ? '#ff9fd0' : w.kind === 1 ? '#8fe8ff' : '#ffe36e';
        ctx.beginPath(); ctx.arc(w.x, w.y, w.r * 0.55, 0, Math.PI * 2); ctx.fill();
      }
    }
    ctx.restore();
  }

  _drawBoostOverlay(ctx, game, p, time) {
    const { W, H } = this;
    const boostT = p.boostTime > 0 ? clamp(p.boostTime / 0.4 + 0.3, 0, 1) : 0;
    const nitro = p.boostType === 'nitro';
    // 边缘光晕
    if (boostT > 0 || p.offroad) {
      ctx.save();
      const col = nitro ? '90,225,255' : '255,190,80';
      const a = boostT > 0 ? (nitro ? 0.46 : 0.24) * boostT : 0.0;
      if (a > 0) {
        const g = ctx.createRadialGradient(W / 2, H * 0.55, Math.min(W, H) * 0.32, W / 2, H * 0.55, Math.max(W, H) * 0.72);
        g.addColorStop(0, `rgba(${col},0)`); g.addColorStop(1, `rgba(${col},${a})`);
        ctx.fillStyle = g; ctx.fillRect(0, 0, W, H);
      }
      ctx.restore();
    }
    // 速度线
    if (boostT > 0.05) {
      ctx.save();
      ctx.globalCompositeOperation = 'lighter';
      ctx.strokeStyle = nitro ? 'rgba(190,245,255,0.85)' : 'rgba(255,240,200,0.75)';
      ctx.lineCap = 'round';
      const cx = W * 0.5, cy = H * 0.48;
      const seed = Math.floor(time * 28);
      const count = nitro ? 46 : 24;
      for (let i = 0; i < count; i++) {
        const r1 = Math.abs(Math.sin(i * 12.9898 + seed * 78.233)) * 6.283;
        const r2 = Math.abs(Math.sin(i * 4.1414 + seed * 3.77)) * 2 - 1;
        const edge = 0.62 + 0.28 * Math.abs(Math.sin(i * 7.13 + seed * 1.71));
        const d = Math.min(W, H) * (0.42 + 0.25 * Math.abs(r2));
        const len = (nitro ? 200 : 120) * (0.6 + 0.7 * Math.abs(Math.cos(i * 3.3 + seed)));
        const x1 = cx + Math.cos(r1) * (Math.max(W, H) * edge);
        const y1 = cy + Math.sin(r1) * (Math.max(W, H) * edge * 0.68);
        const nx = Math.cos(r1), ny = Math.sin(r1) * 0.68;
        const nl = Math.hypot(nx, ny) || 1;
        ctx.globalAlpha = (0.3 + 0.55 * Math.abs(r2)) * boostT * (nitro ? 0.95 : 0.65);
        ctx.lineWidth = 2 + Math.abs(r2) * 2.8;
        ctx.beginPath(); ctx.moveTo(x1, y1); ctx.lineTo(x1 - (nx / nl) * len, y1 - (ny / nl) * len); ctx.stroke();
      }
      ctx.restore();
    }
  }
}

// =====================================================================
// HUD 组件绘制：速度表 & 迷你地图
// =====================================================================
export function drawHudGauge(canvas, speedKmh, energy, boosting, nitro) {
  const ctx = canvas.getContext('2d');
  const W = 230, H = 150;
  const dpr = Math.min(window.devicePixelRatio || 1, 2);
  if (canvas.width !== W * dpr || canvas.height !== H * dpr) { canvas.width = W * dpr; canvas.height = H * dpr; }
  ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
  ctx.clearRect(0, 0, W, H);
  const cx = W / 2, cy = 106, R = 88;
  const a0 = Math.PI * 1.03, a1 = Math.PI * 1.97;
  // 背景弧
  ctx.lineCap = 'round';
  ctx.strokeStyle = 'rgba(15, 10, 42, 0.55)'; ctx.lineWidth = 16;
  ctx.beginPath(); ctx.arc(cx, cy, R, a0, a1); ctx.stroke();
  // 刻度
  for (let i = 0; i <= 10; i++) {
    const a = lerp(a0, a1, i / 10);
    const r1 = R - 15, r2 = i % 5 === 0 ? R - 26 : R - 21;
    ctx.strokeStyle = i >= 8 ? 'rgba(255,120,170,0.9)' : 'rgba(255,255,255,0.55)'; ctx.lineWidth = i % 5 === 0 ? 3.5 : 2;
    ctx.beginPath(); ctx.moveTo(cx + Math.cos(a) * r1, cy + Math.sin(a) * r1); ctx.lineTo(cx + Math.cos(a) * r2, cy + Math.sin(a) * r2); ctx.stroke();
  }
  // 速度进度弧
  const frac = clamp(speedKmh / 300, 0, 1);
  const grad = ctx.createLinearGradient(cx - R, 0, cx + R, 0);
  grad.addColorStop(0, '#5fe8ff'); grad.addColorStop(0.55, '#ffe36e'); grad.addColorStop(1, '#ff5fa2');
  ctx.strokeStyle = grad; ctx.lineWidth = 11; ctx.shadowColor = 'rgba(120,230,255,0.65)'; ctx.shadowBlur = 10;
  ctx.beginPath(); ctx.arc(cx, cy, R, a0, lerp(a0, a1, frac)); ctx.stroke();
  ctx.shadowBlur = 0;
  // 指针
  const ang = lerp(a0, a1, frac);
  ctx.strokeStyle = '#ffffff'; ctx.lineWidth = 4;
  ctx.beginPath(); ctx.moveTo(cx + Math.cos(ang) * 20, cy + Math.sin(ang) * 20); ctx.lineTo(cx + Math.cos(ang) * (R - 8), cy + Math.sin(ang) * (R - 8)); ctx.stroke();
  ctx.fillStyle = '#ff5fa2'; ctx.beginPath(); ctx.arc(cx + Math.cos(ang) * (R - 8), cy + Math.sin(ang) * (R - 8), 5, 0, Math.PI * 2); ctx.fill();
  ctx.fillStyle = '#ffffff'; ctx.beginPath(); ctx.arc(cx, cy, 8, 0, Math.PI * 2); ctx.fill();
  ctx.fillStyle = '#2b2060'; ctx.beginPath(); ctx.arc(cx, cy, 3.5, 0, Math.PI * 2); ctx.fill();
  // 数字
  ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
  ctx.fillStyle = boosting ? (nitro ? '#9ff3ff' : '#ffe36e') : '#ffffff';
  ctx.font = '900 42px "Arial Black", "DIN Alternate", Arial, sans-serif';
  ctx.fillText(String(Math.round(speedKmh)), cx, cy - 26);
  ctx.fillStyle = 'rgba(255,255,255,0.62)'; ctx.font = '700 12px "Arial", sans-serif';
  ctx.fillText('KM/H', cx, cy - 2);
}

export function drawHudMinimap(canvas, game) {
  const ctx = canvas.getContext('2d');
  const S = 132;
  const dpr = Math.min(window.devicePixelRatio || 1, 2);
  if (canvas.width !== S * dpr || canvas.height !== S * dpr) { canvas.width = S * dpr; canvas.height = S * dpr; }
  ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
  ctx.clearRect(0, 0, S, S);
  const track = game.track;
  if (!track) return;
  const theme = THEMES[track.theme];
  const sc = (S - 26) / 100, ox = 13, oy = 13;
  const path = new Path2D(track.minimap.path);
  ctx.save();
  ctx.translate(ox, oy); ctx.scale(sc, sc);
  ctx.lineJoin = 'round'; ctx.lineCap = 'round';
  ctx.strokeStyle = 'rgba(12, 8, 36, 0.72)'; ctx.lineWidth = 9; ctx.stroke(path);
  ctx.strokeStyle = 'rgba(255,255,255,0.92)'; ctx.lineWidth = 4.5; ctx.stroke(path);
  ctx.strokeStyle = theme.accent; ctx.lineWidth = 1.6; ctx.setLineDash([2.2, 3.4]); ctx.stroke(path); ctx.setLineDash([]);
  // 起终点
  const start = track.minimap.full[0];
  ctx.fillStyle = '#ffffff'; ctx.strokeStyle = '#1a123f'; ctx.lineWidth = 2;
  ctx.beginPath(); ctx.arc(start.x, start.y, 3.4, 0, Math.PI * 2); ctx.fill(); ctx.stroke();
  // AI 点
  const L = track.length, N = track.segments.length;
  for (const ai of game.ais) {
    const pos = mod(ai.dist, L);
    const pt = track.minimap.full[Math.floor(pos / SL) % N];
    ctx.fillStyle = ai.char.color; ctx.strokeStyle = 'rgba(15,10,40,0.9)'; ctx.lineWidth = 1.8;
    ctx.beginPath(); ctx.arc(pt.x, pt.y, 2.9, 0, Math.PI * 2); ctx.fill(); ctx.stroke();
  }
  // 玩家
  const p = game.player;
  if (p) {
    const pt = track.minimap.full[Math.floor(mod(p.dist, L) / SL) % N];
    ctx.save();
    ctx.shadowColor = '#fff'; ctx.shadowBlur = 6;
    ctx.fillStyle = '#ffffff'; ctx.strokeStyle = p.char.colorDark; ctx.lineWidth = 2.6;
    ctx.beginPath(); ctx.arc(pt.x, pt.y, 4.6, 0, Math.PI * 2); ctx.fill(); ctx.stroke();
    ctx.restore();
    ctx.fillStyle = p.char.color; ctx.beginPath(); ctx.arc(pt.x, pt.y, 2.2, 0, Math.PI * 2); ctx.fill();
  }
  ctx.restore();
}
