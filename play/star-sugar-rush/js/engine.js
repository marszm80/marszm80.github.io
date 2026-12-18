// 星糖飞车 · 游戏引擎与物理
// 负责：状态机、玩家手感（漂移/小喷/氮气/加速带）、AI 对手、圈数判定、碰撞与结算

import { GAME, CHARACTERS, CHAR_MAP, DIFFICULTIES, GP_POINTS } from './config.js';
import { getTrack, mod } from './tracks.js';
import { Renderer } from './renderer.js';

const SL = GAME.SEG_LEN;

function clamp(v, a, b) { return Math.max(a, Math.min(b, v)); }
function approach(cur, target, maxDelta) {
  if (cur < target) return Math.min(target, cur + maxDelta);
  if (cur > target) return Math.max(target, cur - maxDelta);
  return target;
}

export class Game {
  constructor(canvas, hooks = {}) {
    this.canvas = canvas;
    this.hooks = hooks;
    this.renderer = new Renderer(canvas);
    this.input = { left: false, right: false, up: false, down: false, drift: false };
    this.steerAnalog = null; // 体感转向：-1..1 的模拟量；为 null 时使用左右按键
    this.events = [];
    this.state = 'idle';
    this.paused = false;
    this.time = 0;
    this.last = performance.now();
    this.track = null;
    this.themeId = null;
    this.trackId = null;
    this.charId = null;
    this.player = null;
    this.ais = [];
    this.attract = false;
    this.autoThrottleTouch = false;
    this.debugAutoNitro = false;
    this._loop = this._loop.bind(this);
    this._raf = requestAnimationFrame(this._loop);
  }

  resize() { this.renderer.resize(); }

  emit(evt) {
    this.events.push(evt);
    if (this.hooks.onEvent) this.hooks.onEvent(evt, this);
  }

  _loop(now) {
    let dt = (now - this.last) / 1000;
    this.last = now;
    if (!isFinite(dt) || dt < 0) dt = 0;
    dt = Math.min(dt, 0.05);
    if (!this.paused) {
      this.time += dt;
      this._update(dt);
    }
    this.renderer.render(this, this.paused ? 0 : dt, this.time);
    if (this.hooks.onTick) this.hooks.onTick(this, dt);
    this._raf = requestAnimationFrame(this._loop);
  }

  // ============================ 输入 ============================
  setInput(name, pressed) {
    if (!(name in this.input)) return;
    this.input[name] = !!pressed;
  }

  clearInputs() {
    for (const k of Object.keys(this.input)) this.input[k] = false;
    this.steerAnalog = null;
  }

  /** 体感 / 模拟摇杆输入：传 null 恢复键盘与触屏左右键 */
  setSteerAnalog(v) {
    this.steerAnalog = (v == null || !isFinite(v)) ? null : clamp(v, -1, 1);
  }

  trigger(name) {
    if (this.paused || !this.track) return;
    if (name === 'nitro') {
      if (this.state === 'racing') this._activateNitro();
    } else if (name === 'reset') {
      if (this.state === 'racing') this._resetPlayer();
    }
  }

  // ============================ 世界构建 ============================
  startAttract(trackId, charId) {
    this.paused = false;
    this.attract = true;
    this.mode = 'attract';
    this.input = { left: false, right: false, up: false, down: false, drift: false };
    this.steerAnalog = null;
    this._setup({ trackId, charId, attract: true, aiCount: 3, laps: 9999 });
    this.state = 'attract';
  }

  startRace(opts) {
    const { trackId, mode = 'race', charId, difficulty = 'normal', laps = GAME.LAPS, aiCount = 5, autopilot = false, autoThrottleTouch = false } = opts;
    this.paused = false;
    this.attract = false;
    this.mode = mode;
    this.difficultyId = difficulty;
    this.difficulty = DIFFICULTIES[difficulty] || DIFFICULTIES.normal;
    this.autoThrottleTouch = !!autoThrottleTouch;
    this.input = { left: false, right: false, up: false, down: false, drift: false };
    this.steerAnalog = null;
    this._setup({ trackId, charId, attract: false, aiCount: mode === 'time' ? 0 : aiCount, laps, autopilot });
    this.state = 'countdown';
    this.countdown = 3.0;
    this._lastBeep = 3;
    this.emit({ type: 'countdown', value: 3 });
  }

  _setup(opts) {
    const track = getTrack(opts.trackId);
    const char = CHAR_MAP[opts.charId] || CHARACTERS[0];
    this.track = track;
    this.trackId = track.id;
    this.themeId = track.theme;
    this.charId = char.id;
    this.totalLaps = opts.laps || GAME.LAPS;
    this.events.length = 0;
    this.result = null;
    this.raceTime = 0;
    this.finishTimer = 0;
    this._ended = false;
    this._lastBeep = 3;
    this.debugAutoNitro = !!opts.autopilot;

    for (const seg of track.segments) for (const c of seg.coins) c.collected = false;
    const r = this.renderer;
    r.particles.length = 0; r.popups.length = 0; r.rings.length = 0; r.shake = 0; r.flash = null; r.bgShift = 0;

    const gridDist = (slot) => GAME.START_OFFSET - slot * GAME.GRID_GAP;
    const gridX = (slot) => (slot % 2 === 0 ? -0.3 : 0.3);
    const playerSlot = opts.attract ? 0 : opts.aiCount;

    const p = {
      isPlayer: true, id: -1, char, name: char.name,
      dist: opts.attract ? 2700 : gridDist(playerSlot),
      x: opts.attract ? 0.18 : gridX(playerSlot),
      speed: 0, lap: 1, finished: false, finishTime: null, finishRank: null,
      steer: 0, throttle: 0, drifting: false, driftDir: 0, driftTime: 0, driftCharge: 0, driftTier: 0,
      driftVisual: 0, driftCooldown: 0, driftCount: 0, driftScore: 0, _prevTier: 0,
      energy: 0, boostTime: 0, boostPower: 1, boostType: null, onPad: false, offroad: false,
      lapTimes: [], lastLapTime: 0, lapStart: 0, bestLap: null,
      coins: 0, stars: 0, score: 0, position: opts.aiCount + 1, topSpeed: 0,
      startCharge: 0, hitCooldown: 0, resetCooldown: 0, nitroCount: 0,
      autoPilot: !!opts.autopilot, curveSeg: null, emitAcc: 0,
    };
    this.player = p;

    const pool = ['kuro', 'peach', 'mint', 'hoshi', 'tuanzi', 'yan'].filter((id) => id !== char.id);
    this.ais = [];
    for (let i = 0; i < opts.aiCount; i++) {
      const c = CHAR_MAP[pool[i % pool.length]];
      const ai = {
        id: i, char: c, name: c.name, isPlayer: false,
        dist: opts.attract ? p.dist + 950 * (i + 1) : gridDist(i),
        x: opts.attract ? [-0.25, 0.28, -0.05][i % 3] : gridX(i),
        speed: 0, lap: 1, finished: false, finishTime: null,
        boostTime: 0, boostCooldown: 1.6 + i * 0.8, targetX: 0, curveNow: 0, laneVel: 0,
        topSpeed: 0, cornerSkill: 0.84 + ((i * 0.37 + 0.25) % 1) * 0.32,
      };
      this.ais.push(ai);
    }

    if (opts.attract) {
      p.autoPilot = true;
      p.speed = GAME.MAX_SPEED * 0.76;
      p.energy = 38;
      for (const ai of this.ais) { ai.speed = GAME.MAX_SPEED * (0.8 + ai.id * 0.015); ai.targetX = ai.x; }
    } else {
      for (const ai of this.ais) ai.speed = 0;
    }
    this._computePositions();
  }

  // ============================ 暂停 ============================
  pause() {
    if (['countdown', 'racing', 'finishing'].includes(this.state)) this.paused = true;
  }
  resume() { this.paused = false; }

  // ============================ 主更新 ============================
  _update(dt) {
    if (!this.track || !this.player) return;
    if (this.state === 'countdown') { this._tickCountdown(dt); return; }
    if (this.state === 'idle') return;

    const isRace = this.state === 'racing' || this.state === 'finishing';
    if (isRace && !this.attract) this.raceTime += dt;

    this._updatePlayer(dt);
    this._updateAIs(dt);
    if (isRace && !this.attract) this._handleCollisions(dt);
    if (this.state === 'racing' && !this.attract) this._handlePickups(dt);
    if (this.state === 'racing' && !this.attract) this._handleLapsAndFinish();
    if (this.state === 'finishing') {
      this.finishTimer -= dt;
      if (this.finishTimer <= 0) this._endRace();
    }
    this._computePositions();
  }

  _tickCountdown(dt) {
    const p = this.player;
    const prev = this.countdown;
    this.countdown -= dt;
    if (this.input.up || this.autoThrottleTouch || p.autoPilot) p.startCharge += dt;
    if (this.countdown <= 2 && prev > 2) { this._lastBeep = 2; this.emit({ type: 'countdown', value: 2 }); }
    if (this.countdown <= 1 && prev > 1) { this._lastBeep = 1; this.emit({ type: 'countdown', value: 1 }); }
    if (this.countdown <= 0) { this.countdown = 0; this._go(); }
  }

  _go() {
    const p = this.player;
    this.state = 'racing';
    this.raceTime = 0;
    p.lapStart = 0;
    this.emit({ type: 'go' });
    const perfect = p.startCharge >= 0.35;
    if (perfect) {
      const extra = p.char.mods.startBoost || 1;
      p.boostTime = 0.85 * extra;
      p.boostPower = 1.22;
      p.boostType = 'start';
      p.speed = GAME.MAX_SPEED * p.char.mods.speed * 0.52;
      p.score += 100;
      this.emit({ type: 'startBoost', perfect: true });
    } else {
      p.speed = 0;
      this.emit({ type: 'startBoost', perfect: false });
    }
    for (const ai of this.ais) {
      ai.speed = GAME.MAX_SPEED * (ai.char.mods.speed || 1) * 0.34;
      ai.boostCooldown = 2.4 + ai.id * 0.9;
    }
    p.startCharge = 0;
  }

  // ============================ 玩家物理 ============================
  _updatePlayer(dt) {
    const p = this.player;
    const track = this.track;
    const segs = track.segments;
    const N = segs.length, L = track.length;
    const maxSpeed = GAME.MAX_SPEED * p.char.mods.speed;
    const mods = p.char.mods;
    const pos = mod(p.dist, L);
    const segIdx = Math.floor(pos / SL) % N;
    const seg = segs[segIdx];
    p.curveSeg = seg;

    // --- 输入 ---
    let steerInput = 0, throttle = 0, brake = false, driftHeld = false;
    const cruise = this.state === 'finished';
    if (p.autoPilot) {
      let weighted = 0, wsum = 0, maxAbs = 0;
      for (let k = 2; k <= 26; k += 2) {
        const cs = segs[(segIdx + k) % N].curve;
        if (Math.abs(cs) > maxAbs) maxAbs = Math.abs(cs);
        const w = 1 - k / 34;
        weighted += cs * w; wsum += w;
      }
      const avg = weighted / wsum;
      let target = cruise ? 0 : clamp(avg * 0.12, -0.56, 0.56);
      if (!this.attract && !cruise) {
        for (const ai of this.ais) {
          const dz = this._delta(ai.dist, p.dist, L);
          if (dz > 40 && dz < 480 && Math.abs(ai.x - p.x) < 0.34) {
            target += (p.x >= ai.x ? 1 : -1) * 0.24;
          }
        }
      }
      target = clamp(target, -0.8, 0.8);
      steerInput = clamp((target - p.x) * 5.2, -1, 1);
      throttle = 1;
      brake = false;
      if (this.debugAutoNitro && p.energy >= 100 && p.boostTime <= 0) this._activateNitro();
    } else {
      if (this.steerAnalog != null) {
        steerInput = this.steerAnalog;
      } else {
        if (this.input.left) steerInput -= 1;
        if (this.input.right) steerInput += 1;
      }
      throttle = this.input.up ? 1 : 0;
      brake = this.input.down;
      if (this.autoThrottleTouch) { throttle = brake ? 0 : 1; }
      driftHeld = this.input.drift;
    }

    const speedPct = p.speed / GAME.MAX_SPEED;

    // --- 转向平滑 ---
    p.steer = approach(p.steer, steerInput, dt * (p.autoPilot ? 10 : 9));
    if (p.autoPilot) p.autoPilotSteerSmoothed = true;

    // --- 漂移生命周期 ---
    p.driftCooldown = Math.max(0, p.driftCooldown - dt);
    if (p.drifting) {
      p.driftTime += dt;
      p.driftCharge = p.driftTime;
      const invalid = (!p.autoPilot && !driftHeld) || speedPct < 0.22 || Math.abs(p.x) > 1.34 || p.offroad;
      if (invalid) {
        const released = (!p.autoPilot && !driftHeld) && speedPct >= 0.22 && !p.offroad && Math.abs(p.x) <= 1.34;
        this._endDrift(released);
      } else {
        p.driftTier = p.driftTime >= 1.05 ? 2 : p.driftTime >= 0.45 ? 1 : 0;
        p.energy = Math.min(100, p.energy + 23 * mods.driftCharge * track.driftBonus * (0.55 + 0.45 * Math.min(1, speedPct)) * dt);
        p.driftScore += 26 * dt;
      }
    } else if (!p.autoPilot && driftHeld && speedPct > 0.32 && Math.abs(steerInput) > 0.15 && !p.offroad && p.driftCooldown <= 0) {
      p.drifting = true;
      p.driftDir = Math.sign(steerInput);
      p.driftTime = 0; p.driftCharge = 0; p.driftTier = 0; p.driftScore = 0; p.driftCount++;
      p._prevTier = 0;
      this.emit({ type: 'driftStart' });
    }

    // --- 横向移动 ---
    const handling = mods.handling || 1;
    if (p.speed > 60) {
      if (p.drifting) {
        const driftLat = p.driftDir * 0.36 + p.steer * 0.56;
        p.x += driftLat * 2.3 * speedPct * handling * dt;
      } else {
        p.x += p.steer * 2.3 * speedPct * handling * dt;
      }
    }
    // 离心力
    const centri = (p.drifting ? 0.05 : 0.15) * (mods.centri || 1);
    if (!cruise && this.state !== 'finished') {
      p.x -= seg.curve * speedPct * speedPct * 2.3 * centri * dt;
    }
    // 路边界
    if (Math.abs(p.x) > 1.42) { p.x = Math.sign(p.x) * 1.42; p.speed = Math.max(0, p.speed * Math.max(0, 1 - 0.8 * dt)); }
    p.offroad = Math.abs(p.x) > 1.02;

    // --- 漂移车身姿态 ---
    const visualTarget = p.drifting ? p.driftDir * (0.34 + 0.1 * p.steer * p.driftDir) : clamp(p.steer * 0.05, -0.06, 0.06) * (0.3 + Math.min(1, speedPct));
    p.driftVisual = approach(p.driftVisual, visualTarget, dt * 5.2);

    // --- 加速计时 ---
    if (p.boostTime > 0) {
      p.boostTime -= dt;
      if (p.boostTime <= 0) { p.boostTime = 0; p.boostPower = 1; p.boostType = null; }
    }

    // --- 纵向速度 ---
    const boosting = p.boostTime > 0;
    const accel = (maxSpeed / 4.0) * (mods.accel || 1);
    if (p.autoPilot && (this.attract || cruise)) {
      const targetSpeed = maxSpeed * (cruise ? 0.52 : 0.76);
      const rate = 9000 * (this.attract ? 0.6 : 1);
      p.speed = approach(p.speed, targetSpeed, rate * dt);
    } else if (boosting) {
      const targetMax = maxSpeed * p.boostPower * (p.offroad ? 0.42 : 1);
      if (p.speed < targetMax) p.speed = Math.min(targetMax, p.speed + accel * 1.65 * dt);
      else p.speed = Math.max(targetMax, p.speed - maxSpeed * 0.32 * dt);
    } else {
      if (throttle > 0.1) {
        if (p.speed < maxSpeed) p.speed = Math.min(maxSpeed, p.speed + accel * (p.drifting ? 0.92 : 1) * dt);
        else p.speed = Math.max(maxSpeed, p.speed - maxSpeed * 0.32 * dt);
      } else {
        p.speed = Math.max(0, p.speed - (maxSpeed / 6.5) * dt);
      }
      if (brake) p.speed = Math.max(0, p.speed - (maxSpeed / 1.8) * dt);
      if (p.offroad && p.speed > maxSpeed * 0.4) p.speed = Math.max(maxSpeed * 0.4, p.speed - maxSpeed * 0.5 * dt);
    }
    p.speed = clamp(p.speed, 0, maxSpeed * 1.47);
    p.topSpeed = Math.max(p.topSpeed, p.speed);
    p.throttle = throttle;

    // --- 位移 ---
    p.dist += p.speed * dt;

    // 复位冷却
    p.resetCooldown = Math.max(0, p.resetCooldown - dt);
    p.hitCooldown = Math.max(0, p.hitCooldown - dt);
  }

  _endDrift(released) {
    const p = this.player;
    if (!p.drifting) return;
    const t = p.driftTime;
    p.drifting = false;
    p.driftCooldown = 0.16;
    const tier = t >= 1.05 ? 2 : t >= 0.45 ? 1 : 0;
    p.driftTier = 0;
    p._prevTier = 0;
    p.energy = Math.min(100, p.energy + (tier === 2 ? 7 : tier === 1 ? 4 : 0));
    if (released && tier > 0) {
      const mod = p.char.mods.miniBoost || 1;
      const dur = (tier === 2 ? 0.95 : 0.55) * mod;
      const power = tier === 2 ? 1.25 : 1.17;
      const base = GAME.MAX_SPEED * p.char.mods.speed;
      const nitroActive = p.boostTime > 0.2 && p.boostType === 'nitro';
      if (!nitroActive) {
        if (p.boostTime <= 0 || power >= p.boostPower) { p.boostPower = power; p.boostType = tier === 2 ? 'mini2' : 'mini1'; }
        p.boostTime = Math.max(p.boostTime, dur);
        p.speed = Math.max(p.speed, base * Math.min(power, 1.12) * 0.97);
      }
      p.score += (tier === 2 ? 150 : 70) + Math.round(p.driftScore || 0);
      this.emit({ type: 'miniBoost', tier });
    }
    p.driftScore = 0;
  }

  _applyBoost(dur, power, type) {
    const p = this.player;
    const base = GAME.MAX_SPEED * p.char.mods.speed;
    if (p.boostTime > 0.25 && p.boostType === 'nitro' && type !== 'nitro') return;
    if (p.boostTime <= 0 || power >= p.boostPower) { p.boostPower = power; p.boostType = type; }
    p.boostTime = Math.max(p.boostTime, dur);
    p.speed = Math.max(p.speed, base * Math.min(power, 1.12) * 0.97);
  }

  _activateNitro() {
    const p = this.player;
    if (!p || p.finished || this.state !== 'racing') return;
    if (p.energy < 100) { this.emit({ type: 'deny' }); return; }
    const base = GAME.MAX_SPEED * p.char.mods.speed;
    p.energy = 0;
    p.boostTime = 3.0;
    p.boostPower = 1.34;
    p.boostType = 'nitro';
    p.nitroCount++;
    p.speed = Math.max(p.speed, base * 1.05);
    this.emit({ type: 'nitro' });
  }

  _resetPlayer() {
    const p = this.player;
    if (p.finished || p.resetCooldown > 0) return;
    const base = GAME.MAX_SPEED * p.char.mods.speed;
    p.x = 0;
    p.speed = Math.min(Math.max(p.speed, base * 0.36), base * 0.42);
    p.drifting = false; p.driftTier = 0; p._prevTier = 0; p.driftCooldown = 0.2;
    p.boostTime = 0; p.boostType = null; p.boostPower = 1;
    p.resetCooldown = 0.6; p.hitCooldown = 0.4; p.offroad = false;
    p.driftVisual = 0; p.steer = 0;
    this.emit({ type: 'reset' });
  }

  // ============================ AI ============================
  _delta(a, b, L) {
    return mod(a - b + L / 2, L) - L / 2;
  }

  _racersAll() {
    return this.player ? [this.player, ...this.ais] : this.ais;
  }

  _updateAIs(dt) {
    const track = this.track;
    const segs = track.segments, N = segs.length, L = track.length;
    const p = this.player;
    const diff = this.difficulty || DIFFICULTIES.normal;
    const all = this._racersAll();

    for (const ai of this.ais) {
      const pos = mod(ai.dist, L);
      const segIdx = Math.floor(pos / SL) % N;
      const seg = segs[segIdx];
      ai.curveNow = seg.curve;

      let maxAbs = 0, weighted = 0, wsum = 0;
      for (let k = 2; k <= 26; k += 2) {
        const cs = segs[(segIdx + k) % N].curve;
        if (Math.abs(cs) > maxAbs) maxAbs = Math.abs(cs);
        const w = 1 - k / 34;
        weighted += cs * w; wsum += w;
      }
      const avgCurve = weighted / wsum;
      let targetX = clamp(avgCurve * 0.115, -0.54, 0.54);
      targetX += Math.sin(this.time * 0.6 + ai.id * 2.1) * 0.05;
      // 避让
      for (const other of all) {
        if (other === ai) continue;
        const dz = this._delta(other.dist, ai.dist, L);
        if (Math.abs(dz) < 430 && Math.abs(other.x - ai.x) < 0.33) {
          const dir = Math.sign(ai.x - other.x) || (ai.id % 2 ? 1 : -1);
          targetX += dir * (dz > 0 ? 0.24 : 0.12);
        }
      }
      targetX = clamp(targetX, -0.82, 0.82);
      const laneSpeed = 1.0 + (ai.char.mods.handling || 1) * 0.26;
      const dx = clamp(targetX - ai.x, -laneSpeed * dt, laneSpeed * dt);
      ai.x = clamp(ai.x + dx, -0.86, 0.86);
      ai.laneVel = dt > 0 ? dx / dt : 0;

      // 目标速度
      const maxS = GAME.MAX_SPEED * (ai.char.mods.speed || 1) * (this.attract ? 0.9 : diff.aiSkill);
      let cornerSlow = 1;
      if (maxAbs > 1.7) {
        cornerSlow = 1 - Math.min(0.16, 0.028 + (maxAbs - 1.7) * 0.042) * ai.cornerSkill;
      }
      let target = maxS * cornerSlow;
      if (!this.attract && this.mode !== 'time') {
        const lead = p.dist - ai.dist; // 玩家领先为正
        const rubber = diff.rubber ?? 1;
        if (!p.finished && !ai.finished) {
          if (lead > 3200) target *= 1 + Math.min(0.06, ((lead - 3200) / 26000) * rubber);
          else if (lead < -3500) target *= Math.max(0.93, 1 - ((-lead - 3500) / 30000) * rubber);
          if (p.boostTime > 0 && lead > 1200) target *= 1.018;
        }
      }
      if (ai.finished) target *= 0.6;

      // 直道爆发
      ai.boostCooldown -= dt;
      if (ai.boostTime > 0) {
        ai.boostTime -= dt;
        target *= 1.15;
      } else if (ai.boostCooldown <= 0 && maxAbs < 1.25 && ai.speed > maxS * 0.66 && !ai.finished) {
        ai.boostTime = 1.3;
        ai.boostCooldown = 6.2 + ((ai.id * 37) % 5) * 0.8 + ((this.time * 13 + ai.id) % 2.4);
        ai.speed = Math.max(ai.speed, maxS * 1.0);
      }

      const accel = maxS / 3.2;
      if (ai.speed < target) ai.speed = Math.min(target, ai.speed + accel * (ai.boostTime > 0 ? 1.7 : 1) * dt);
      else ai.speed = Math.max(target, ai.speed - maxS * 0.55 * dt);
      ai.speed = clamp(ai.speed, 0, maxS * 1.36);
      ai.topSpeed = Math.max(ai.topSpeed || 0, ai.speed);
      ai.dist += ai.speed * dt;

      if (!this.attract) {
        let guard = 0;
        while (ai.dist >= L * ai.lap && guard++ < 3) {
          if (ai.lap >= this.totalLaps) {
            if (!ai.finished) {
              ai.finished = true;
              const over = ai.dist - L * ai.lap;
              ai.finishTime = Math.max(0, this.raceTime - (ai.speed > 0 ? over / ai.speed : 0));
            }
            break;
          }
          ai.lap++;
        }
      }
    }
  }

  // ============================ 碰撞与拾取 ============================
  _handleCollisions(dt) {
    const p = this.player;
    if (p.finished || p.hitCooldown > 0 || this.state !== 'racing') return;
    if (this.raceTime < 2.0) return; // 起步阶段短暂“幽灵化”，避免发车即连环追尾
    const L = this.track.length;
    for (const ai of this.ais) {
      const dz = this._delta(ai.dist, p.dist, L);
      if (Math.abs(dz) < 150 && Math.abs(ai.x - p.x) < 0.25) {
        const dir = Math.sign(p.x - ai.x) || (p.x >= 0 ? 1 : -1);
        const nitro = p.boostTime > 0 && p.boostType === 'nitro';
        p.x = clamp(p.x + dir * 0.17, -1.4, 1.4);
        ai.x = clamp(ai.x - dir * 0.13, -0.86, 0.86);
        p.speed *= nitro ? 0.96 : 0.88;
        ai.speed *= 0.88;
        p.hitCooldown = 0.5;
        this.emit({ type: 'hit' });
        break;
      }
    }
  }

  _handlePickups(dt) {
    const p = this.player;
    if (p.finished) return;
    const track = this.track;
    const segs = track.segments, N = segs.length, L = track.length;
    const pos = mod(p.dist, L);
    const segIdx = Math.floor(pos / SL) % N;
    const windowZ = Math.max(GAME.COIN_Z_WINDOW, p.speed * dt * 0.65 + 40);
    const mult = p.char.mods.pickup || 1;

    for (let d = -1; d <= 1; d++) {
      const seg = segs[(segIdx + d + N) % N];
      for (const coin of seg.coins) {
        if (coin.collected) continue;
        const cz = coin.seg * SL + SL * 0.5;
        const dz = this._delta(cz, pos, L);
        const xWindow = (coin.star ? GAME.COIN_X_WINDOW + 0.05 : GAME.COIN_X_WINDOW);
        if (Math.abs(dz) <= windowZ && Math.abs(coin.offset - p.x) <= xWindow) {
          coin.collected = true;
          const value = Math.round((coin.star ? 300 : 100) * mult);
          p.score += value;
          if (coin.star) {
            p.stars++;
            p.energy = Math.min(100, p.energy + 8 * mult);
          } else {
            p.coins++;
            p.energy = Math.min(100, p.energy + 3 * mult);
          }
          this.emit({ type: 'coin', star: coin.star, value });
        }
      }
    }

    // 加速带
    let onPadNow = false;
    for (const pad of track.pads) {
      const rel = mod(pos - pad.start * SL, L);
      if (rel < pad.len * SL) {
        onPadNow = true;
        if (Math.abs(p.x - pad.x) < pad.halfW + 0.08 && !p.onPad) {
          this._applyBoost(1.15, 1.24, 'pad');
          p.energy = Math.min(100, p.energy + 12 * mult);
          p.score += 50;
          this.emit({ type: 'pad' });
        }
      }
    }
    p.onPad = onPadNow;
  }

  _handleLapsAndFinish() {
    const p = this.player;
    if (p.finished) return;
    const L = this.track.length;
    let guard = 0;
    while (p.dist >= L * p.lap && guard++ < 3) {
      const lapTime = this.raceTime - p.lapStart;
      p.lapTimes.push(lapTime);
      const isBest = p.bestLap === null || lapTime < p.bestLap;
      if (isBest) p.bestLap = lapTime;
      if (p.lap >= this.totalLaps) {
        p.finished = true;
        p.finishTime = this.raceTime;
        p.finishRank = 1 + this.ais.filter((ai) => (ai.finished ? ai.finishTime <= p.finishTime + 1e-6 : ai.dist > p.dist)).length;
        this.state = 'finishing';
        this.finishTimer = 1.9;
        p.autoPilot = true;
        p.startCharge = 0;
        this.emit({ type: 'finish', rank: p.finishRank });
        break;
      } else {
        p.lap++;
        p.lapStart = this.raceTime;
        for (const seg of this.track.segments) for (const c of seg.coins) c.collected = false;
        this.emit({ type: 'lap', lap: p.lap, total: this.totalLaps, lapTime, best: isBest });
      }
    }
  }

  _computePositions() {
    const p = this.player;
    if (!p) return;
    if (this.attract) { p.position = 1; return; }
    if (p.finished && p.finishRank) { p.position = p.finishRank; return; }
    let ahead = 0;
    for (const ai of this.ais) {
      if (ai.finished || ai.dist > p.dist) ahead++;
    }
    p.position = 1 + ahead;
  }

  // ============================ 结算 ============================
  _endRace() {
    if (this._ended) return;
    this._ended = true;
    this.state = 'finished';
    this.player.autoPilot = true;
    this.result = this._buildResult();
    if (this.hooks.onRaceEnd) this.hooks.onRaceEnd(this.result, this);
  }

  _buildResult() {
    const p = this.player;
    const L = this.track.length;
    const entries = [{
      isPlayer: true, char: p.char, name: p.name, finished: true, estimated: false,
      finishTime: p.finishTime, bestLap: p.bestLap, lapTimes: p.lapTimes.slice(), topSpeed: p.topSpeed,
    }];
    for (const ai of this.ais) {
      let ft = ai.finishTime, finished = ai.finished, estimated = false;
      if (!finished) {
        estimated = true;
        const remain = Math.max(0, L * this.totalLaps - ai.dist);
        const avg = GAME.MAX_SPEED * 0.86 * (this.difficulty?.aiSkill || 0.94);
        ft = Math.max(this.raceTime + 0.4 + remain / avg, (p.finishTime || this.raceTime) + 0.4);
      }
      entries.push({ isPlayer: false, char: ai.char, name: ai.name, finished, estimated, finishTime: ft, bestLap: null, lapTimes: [], topSpeed: ai.topSpeed });
    }
    entries.sort((a, b) => a.finishTime - b.finishTime);
    entries.forEach((e, i) => {
      e.position = i + 1;
      e.points = this.mode === 'gp' ? (GP_POINTS[i] || 0) : 0;
      e.gap = i === 0 ? 0 : Math.max(0, e.finishTime - entries[0].finishTime);
    });
    const me = entries.find((e) => e.isPlayer);
    return {
      mode: this.mode, attract: false,
      trackId: this.track.id, trackName: this.track.name, themeId: this.track.theme,
      difficultyId: this.difficultyId, laps: this.totalLaps,
      charId: p.char.id, char: p.char,
      totalTime: p.finishTime, bestLap: p.bestLap, lapTimes: p.lapTimes.slice(),
      position: me.position, score: p.score, coins: p.coins, stars: p.stars,
      topSpeed: p.topSpeed, nitroCount: p.nitroCount, driftCount: p.driftCount,
      standings: entries,
    };
  }
}

export { CHARACTERS };
