// 星糖飞车 · 全程序化音频（WebAudio 合成，无任何外部音频文件）
// 包含：五套循环背景音乐、引擎声、漂移胎噪、全套界面与比赛音效

const midi = (m) => 440 * Math.pow(2, (m - 69) / 12);

// 每套音乐：4 小节循环，16 分音符为一步
const PRESETS = {
  menu: {
    bpm: 98, bars: 4, vol: 0.5,
    chords: [
      { bass: 41, notes: [53, 57, 60, 64] }, // Fmaj7
      { bass: 43, notes: [55, 59, 62, 67] }, // G
      { bass: 40, notes: [52, 55, 59, 62] }, // Em
      { bass: 45, notes: [57, 60, 64, 69] }, // Am
    ],
    bass: [1, 0, 0, 0, 0, 0, 1, 0, 0, 1, 0, 0, 0, 0, 1, 0],
    bassVol: 0.115, bassFilter: 380, bassLen: 1.6,
    arp: { pattern: [0, 1, 2, 3, 2, 1], octave: 12, vol: 0.032, wave: 'triangle', len: 1.2, every: 1 },
    pad: { wave: 'triangle', vol: 0.03, filter: 1100 },
    leadWave: 'triangle', leadVol: 0.056, leadFilter: 2600, leadLen: 1.6,
    lead: [
      77, 0, 0, 79, 81, 0, 0, 0, 79, 0, 76, 0, 74, 0, 72, 0,
      74, 0, 0, 76, 79, 0, 0, 0, 81, 0, 79, 0, 76, 0, 0, 0,
      76, 0, 0, 79, 83, 0, 0, 0, 81, 0, 79, 0, 76, 0, 74, 0,
      72, 0, 0, 74, 76, 0, 0, 0, 79, 0, 81, 0, 76, 0, 0, 0,
    ],
    drums: { kick: [0, 8], kickVol: 0.3, snare: [4, 12], snareVol: 0.07, hat: '8', hatVol: 0.035 },
  },
  neon: {
    bpm: 112, bars: 4, vol: 0.46,
    chords: [
      { bass: 45, notes: [57, 60, 64, 69] }, // Am
      { bass: 41, notes: [53, 57, 60, 65] }, // F
      { bass: 48, notes: [55, 60, 64, 67] }, // C
      { bass: 43, notes: [55, 59, 62, 67] }, // G
    ],
    bass: [1, 0, 1, 0, 1, 0, 2, 0, 1, 0, 1, 0, 1, 0, 2, 0],
    bassVol: 0.125, bassFilter: 460, bassLen: 1.3, bassWave: 'sawtooth',
    arp: { pattern: [0, 1, 2, 3, 2, 1, 2, 3], octave: 12, vol: 0.03, wave: 'square', len: 1.0, every: 1, filter: 1900 },
    pad: { wave: 'sawtooth', vol: 0.023, filter: 900 },
    leadWave: 'sawtooth', leadVol: 0.05, leadFilter: 2100, leadLen: 1.5, leadDouble: true,
    lead: [
      76, 0, 0, 76, 0, 72, 0, 76, 0, 79, 0, 76, 74, 0, 72, 0,
      72, 0, 0, 72, 0, 69, 0, 72, 0, 74, 0, 72, 69, 0, 0, 0,
      79, 0, 0, 79, 0, 76, 0, 79, 0, 81, 0, 79, 76, 0, 74, 0,
      74, 0, 0, 76, 0, 79, 0, 83, 0, 81, 0, 79, 76, 0, 74, 0,
    ],
    drums: { kick: [0, 4, 8, 12], kickVol: 0.46, snare: [4, 12], snareVol: 0.14, hat: '16', hatVol: 0.05 },
  },
  candy: {
    bpm: 126, bars: 4, vol: 0.46,
    chords: [
      { bass: 36, notes: [60, 64, 67, 72] }, // C
      { bass: 43, notes: [59, 62, 67, 71] }, // G
      { bass: 45, notes: [57, 60, 64, 69] }, // Am
      { bass: 41, notes: [57, 60, 65, 69] }, // F
    ],
    bass: [1, 0, 0, 1, 0, 1, 0, 0, 1, 0, 0, 1, 0, 1, 2, 0],
    bassVol: 0.115, bassFilter: 480, bassLen: 1.1, bassWave: 'square',
    arp: { pattern: [0, 2, 1, 3, 2, 1, 3, 2], octave: 12, vol: 0.034, wave: 'triangle', len: 1.0, every: 1 },
    pad: { wave: 'triangle', vol: 0.026, filter: 1200 },
    leadWave: 'square', leadVol: 0.038, leadFilter: 2600, leadLen: 1.2,
    lead: [
      72, 0, 76, 0, 79, 0, 84, 0, 79, 0, 76, 0, 74, 0, 72, 0,
      74, 0, 79, 0, 83, 0, 86, 0, 83, 0, 79, 0, 76, 0, 74, 0,
      72, 0, 76, 0, 81, 0, 84, 0, 81, 0, 76, 0, 79, 0, 81, 0,
      77, 0, 81, 0, 84, 0, 81, 0, 79, 0, 77, 0, 76, 0, 74, 0,
    ],
    drums: { kick: [0, 4, 8, 12, 10], kickVol: 0.42, snare: [4, 12], snareVol: 0.12, hat: '8', hatVol: 0.055, hatOff: true },
  },
  lantern: {
    bpm: 120, bars: 4, vol: 0.46,
    chords: [
      { bass: 38, notes: [57, 62, 65, 69] }, // Dm
      { bass: 34, notes: [53, 58, 62, 65] }, // Bb
      { bass: 41, notes: [57, 60, 65, 69] }, // F
      { bass: 36, notes: [55, 60, 64, 67] }, // C
    ],
    bass: [1, 0, 1, 0, 0, 0, 1, 0, 1, 0, 1, 0, 0, 1, 0, 0],
    bassVol: 0.12, bassFilter: 430, bassLen: 1.3, bassWave: 'triangle',
    arp: { pattern: [0, 1, 2, 3, 2, 1], octave: 12, vol: 0.026, wave: 'triangle', len: 1.1, every: 2 },
    pad: { wave: 'triangle', vol: 0.03, filter: 1300 },
    leadWave: 'triangle', leadVol: 0.062, leadFilter: 3000, leadLen: 1.5, leadDouble: true,
    lead: [
      74, 0, 77, 79, 81, 0, 79, 77, 74, 0, 72, 0, 74, 0, 0, 0,
      77, 0, 79, 81, 84, 0, 81, 79, 77, 0, 74, 0, 77, 0, 0, 0,
      81, 0, 84, 81, 79, 0, 81, 84, 86, 0, 84, 0, 81, 0, 79, 0,
      79, 0, 81, 0, 84, 0, 79, 0, 76, 0, 79, 0, 74, 0, 0, 0,
    ],
    drums: { kick: [0, 4, 8, 12], kickVol: 0.36, snare: [4, 12], snareVol: 0.08, hat: '8', hatVol: 0.04, wood: [3, 7, 11, 14] },
  },
  aurora: {
    bpm: 116, bars: 4, vol: 0.48,
    chords: [
      { bass: 40, notes: [64, 67, 71, 76] }, // Em
      { bass: 36, notes: [60, 64, 67, 72] }, // C
      { bass: 43, notes: [55, 59, 62, 67] }, // G
      { bass: 38, notes: [57, 62, 66, 69] }, // D
    ],
    bass: [1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 1],
    bassVol: 0.115, bassFilter: 360, bassLen: 2.1, bassWave: 'sine',
    arp: { pattern: [0, 1, 2, 3, 2, 1], octave: 12, vol: 0.036, wave: 'triangle', len: 2.0, every: 2 },
    pad: { wave: 'sawtooth', vol: 0.023, filter: 820 },
    leadWave: 'sine', leadVol: 0.075, leadFilter: 3200, leadLen: 2.6, leadDouble: true,
    lead: [
      76, 0, 0, 0, 71, 0, 0, 74, 76, 0, 0, 0, 79, 0, 0, 0,
      79, 0, 0, 0, 76, 0, 0, 72, 74, 0, 76, 0, 79, 0, 0, 0,
      74, 0, 0, 0, 71, 0, 0, 74, 79, 0, 0, 0, 83, 0, 0, 0,
      81, 0, 0, 0, 78, 0, 0, 74, 76, 0, 0, 0, 74, 0, 0, 0,
    ],
    drums: { kick: [0, 8, 10], kickVol: 0.34, snare: [4, 12], snareVol: 0.075, hat: '8', hatVol: 0.045 },
  },
};

export class AudioEngine {
  constructor() {
    this.ctx = null;
    this.muted = false;
    this.musicName = null;
    this.step = 0;
    this.nextNoteTime = 0;
    this.timer = null;
    this._unlocked = false;
    this.engineOn = false;
  }

  unlock() {
    if (!this.ctx) {
      try {
        const AC = window.AudioContext || window.webkitAudioContext;
        if (!AC) return null;
        this.ctx = new AC();
        this._setupGraph();
      } catch (e) { this.ctx = null; return null; }
    }
    if (this.ctx.state === 'suspended') this.ctx.resume().catch(() => {});
    this._unlocked = true;
    return this.ctx;
  }

  _setupGraph() {
    const ctx = this.ctx;
    this.master = ctx.createGain(); this.master.gain.value = this.muted ? 0 : 0.82;
    const comp = ctx.createDynamicsCompressor();
    comp.threshold.value = -14; comp.knee.value = 24; comp.ratio.value = 5; comp.attack.value = 0.004; comp.release.value = 0.2;
    this.master.connect(comp); comp.connect(ctx.destination);
    this.musicBus = ctx.createGain(); this.musicBus.gain.value = 0.5; this.musicBus.connect(this.master);
    this.sfxBus = ctx.createGain(); this.sfxBus.gain.value = 0.9; this.sfxBus.connect(this.master);

    // 噪声缓冲
    const len = Math.floor(ctx.sampleRate * 1.2);
    const buf = ctx.createBuffer(1, len, ctx.sampleRate);
    const data = buf.getChannelData(0);
    for (let i = 0; i < len; i++) data[i] = Math.random() * 2 - 1;
    this.noiseBuf = buf;

    // 引擎声
    this.engineGain = ctx.createGain(); this.engineGain.gain.value = 0; this.engineGain.connect(this.sfxBus);
    this.engineFilter = ctx.createBiquadFilter(); this.engineFilter.type = 'lowpass'; this.engineFilter.frequency.value = 520; this.engineFilter.Q.value = 1.4;
    const o1 = ctx.createOscillator(); o1.type = 'sawtooth'; o1.frequency.value = 62;
    const o2 = ctx.createOscillator(); o2.type = 'square'; o2.frequency.value = 93;
    const o2g = ctx.createGain(); o2g.gain.value = 0.42;
    o1.connect(this.engineFilter); o2.connect(o2g); o2g.connect(this.engineFilter);
    this.engineFilter.connect(this.engineGain);
    this.engOsc1 = o1; this.engOsc2 = o2;
    o1.start(); o2.start();

    // 漂移胎噪
    const ns = ctx.createBufferSource(); ns.buffer = buf; ns.loop = true;
    const df = ctx.createBiquadFilter(); df.type = 'bandpass'; df.frequency.value = 1450; df.Q.value = 2.2;
    const dg = ctx.createGain(); dg.gain.value = 0;
    ns.connect(df); df.connect(dg); dg.connect(this.sfxBus); ns.start();
    this.driftFilter = df; this.driftGain = dg;
  }

  setMuted(m) {
    this.muted = !!m;
    if (this.ctx && this.master) this.master.gain.setTargetAtTime(this.muted ? 0 : 0.82, this.ctx.currentTime, 0.03);
  }

  // ------------------------- 引擎 / 胎噪实时更新 -------------------------
  updateEngine(st) {
    if (!this.ctx || !this.engineGain) return;
    const now = this.ctx.currentTime;
    const active = !!st.active;
    const sp = Math.max(0, Math.min(1.5, st.speedPct || 0));
    const boost = st.boost || 0;
    const base = 50 + sp * 155 + (boost ? 20 : 0);
    const activeGain = active ? (0.026 + (st.throttle || 0) * 0.026 + sp * 0.025 + boost * 0.02) : 0;
    this.engOsc1.frequency.setTargetAtTime(base, now, 0.05);
    this.engOsc2.frequency.setTargetAtTime(base * 1.502 + 1.5, now, 0.05);
    this.engineFilter.frequency.setTargetAtTime(340 + sp * 1900 + boost * 900, now, 0.06);
    this.engineGain.gain.setTargetAtTime(activeGain, now, 0.07);
    const drifting = active && !!st.drifting;
    this.driftGain.gain.setTargetAtTime(drifting ? 0.04 + sp * 0.025 : 0, now, 0.04);
    this.driftFilter.frequency.setTargetAtTime(1250 + sp * 900 + (st.offroad ? -450 : 0), now, 0.08);
  }

  // ------------------------- 音乐调度 -------------------------
  setMusic(name) {
    if (!this.ctx) return;
    if (this.musicName === name) return;
    if (!name || !PRESETS[name]) {
      this.musicName = null;
      if (this.timer) { clearInterval(this.timer); this.timer = null; }
      this.musicBus.gain.setTargetAtTime(0.0001, this.ctx.currentTime, 0.08);
      return;
    }
    const p = PRESETS[name];
    this.musicName = name;
    this.step = 0;
    this.nextNoteTime = this.ctx.currentTime + 0.08;
    this.musicBus.gain.cancelScheduledValues(this.ctx.currentTime);
    this.musicBus.gain.setTargetAtTime(p.vol ?? 0.46, this.ctx.currentTime, 0.06);
    if (!this.timer) this.timer = setInterval(() => this._scheduler(), 25);
  }

  _scheduler() {
    if (!this.ctx || !this.musicName) return;
    const ctx = this.ctx;
    if (ctx.state === 'suspended') return;
    const p = PRESETS[this.musicName];
    const stepDur = 60 / p.bpm / 4;
    if (this.nextNoteTime < ctx.currentTime - 0.3) { this.nextNoteTime = ctx.currentTime + 0.06; this.step = 0; }
    let guard = 0;
    while (this.nextNoteTime < ctx.currentTime + 0.16 && guard++ < 16) {
      this._scheduleStep(this.step, this.nextNoteTime, p, stepDur);
      this.step = (this.step + 1) % (p.bars * 16);
      this.nextNoteTime += stepDur;
    }
  }

  _scheduleStep(step, t, p, stepDur) {
    const s = step % 16, bar = Math.floor(step / 16) % p.bars;
    const chord = p.chords[bar % p.chords.length];
    const d = p.drums;
    // 鼓组
    if (d.kick.includes(s)) this._kick(t, d.kickVol ?? 0.4);
    if (d.snare.includes(s)) this._snare(t, d.snareVol ?? 0.12);
    const hat = d.hat || '8';
    if (hat === '16' || (hat === '8' && s % 2 === 0) || (hat === 'off' && s % 4 === 2)) {
      const accent = s % 4 === 2 ? 1 : 0.55;
      this._hat(t, (d.hatVol ?? 0.045) * accent, s % 8 === 6 || (d.hatOff && s % 4 === 3) ? 0.11 : 0.035);
    }
    if (d.wood && d.wood.includes(s)) {
      this._synth(this.musicBus, t, 1046, 0.05, { type: 'triangle', vol: 0.07, attack: 0.002, decay: 0.035, sustain: 0.15, release: 0.05 });
      this._synth(this.musicBus, t, 784, 0.04, { type: 'sine', vol: 0.05, attack: 0.002, decay: 0.03, sustain: 0.1, release: 0.04 });
    }
    // 贝斯
    const bv = p.bass[s] || 0;
    if (bv) {
      const bmidi = chord.bass + (bv === 2 ? 12 : 0);
      this._synth(this.musicBus, t, midi(bmidi), stepDur * (p.bassLen || 1.4), {
        type: p.bassWave || 'sawtooth', filter: p.bassFilter || 440, filterType: 'lowpass', q: 1.1,
        vol: p.bassVol ?? 0.12, attack: 0.006, decay: 0.09, sustain: 0.55, release: 0.07,
      });
    }
    // 和弦铺底
    if (s === 0 && p.pad) {
      for (const n of chord.notes) {
        this._synth(this.musicBus, t, midi(n), stepDur * 16 * 0.92, {
          type: p.pad.wave, filter: p.pad.filter, filterType: 'lowpass', q: 0.7,
          vol: p.pad.vol, attack: 0.16, decay: 0.2, sustain: 0.68, release: 0.35,
        });
      }
    }
    // 琶音
    if (p.arp) {
      const a = p.arp; const every = a.every || 1;
      if (s % every === 0) {
        const idx = a.pattern[Math.floor(step / every) % a.pattern.length];
        const n = chord.notes[idx % chord.notes.length] + (a.octave ?? 12);
        this._synth(this.musicBus, t, midi(n), stepDur * (a.len || 1.2) * every, {
          type: a.wave || 'triangle', filter: a.filter || 2400, filterType: 'lowpass', q: 0.8,
          vol: a.vol ?? 0.032, attack: 0.005, decay: 0.07, sustain: 0.3, release: 0.1,
        });
      }
    }
    // 主旋律
    const note = p.lead[step % p.lead.length];
    if (note) {
      const dur = stepDur * (p.leadLen || 1.6);
      this._synth(this.musicBus, t, midi(note), dur, {
        type: p.leadWave || 'triangle', filter: p.leadFilter || 2400, filterType: 'lowpass', q: 0.8,
        vol: p.leadVol ?? 0.06, attack: 0.012, decay: 0.1, sustain: 0.55, release: 0.14,
      });
      if (p.leadDouble) {
        this._synth(this.musicBus, t, midi(note) * 2, dur * 0.7, {
          type: 'sine', vol: (p.leadVol ?? 0.06) * 0.28, attack: 0.02, decay: 0.12, sustain: 0.4, release: 0.15,
        });
      }
    }
  }

  // ------------------------- 基础合成器 -------------------------
  _synth(dest, t, freq, dur, opts = {}) {
    const ctx = this.ctx; if (!ctx) return;
    const osc = ctx.createOscillator();
    osc.type = opts.type || 'triangle';
    osc.frequency.setValueAtTime(Math.max(20, freq), t);
    if (opts.toFreq) osc.frequency.exponentialRampToValueAtTime(Math.max(20, opts.toFreq), t + dur);
    let node = osc;
    if (opts.filter) {
      const f = ctx.createBiquadFilter(); f.type = opts.filterType || 'lowpass';
      f.frequency.setValueAtTime(opts.filter, t); f.Q.value = opts.q ?? 0.8;
      if (opts.filterTo) f.frequency.exponentialRampToValueAtTime(opts.filterTo, t + dur);
      node.connect(f); node = f;
    }
    const g = ctx.createGain();
    const peak = Math.max(0.0002, opts.vol ?? 0.08);
    const a = opts.attack ?? 0.008, d = opts.decay ?? 0.08, s = opts.sustain ?? 0.6, r = opts.release ?? 0.1;
    const end = t + Math.max(dur, a + d);
    g.gain.setValueAtTime(0.0001, t);
    g.gain.linearRampToValueAtTime(peak, t + a);
    g.gain.linearRampToValueAtTime(Math.max(0.0001, peak * s), t + a + d);
    g.gain.setValueAtTime(Math.max(0.0001, peak * s), end);
    g.gain.exponentialRampToValueAtTime(0.0001, end + r);
    node.connect(g); g.connect(dest);
    osc.start(t); osc.stop(end + r + 0.04);
  }

  _noise(t, dur, vol, opts = {}) {
    const ctx = this.ctx; if (!ctx) return;
    const src = ctx.createBufferSource(); src.buffer = this.noiseBuf;
    src.loop = true;
    const f = ctx.createBiquadFilter();
    f.type = opts.type || 'highpass'; f.frequency.setValueAtTime(opts.freq || 6000, t); f.Q.value = opts.q ?? 0.9;
    if (opts.toFreq) f.frequency.exponentialRampToValueAtTime(opts.toFreq, t + dur);
    const g = ctx.createGain();
    const peak = Math.max(0.0002, vol);
    const a = opts.attack ?? 0.002;
    g.gain.setValueAtTime(0.0001, t);
    g.gain.linearRampToValueAtTime(peak, t + a);
    g.gain.exponentialRampToValueAtTime(0.0001, t + dur);
    src.connect(f); f.connect(g); g.connect(opts.dest || this.sfxBus);
    src.start(t, Math.random() * 0.5); src.stop(t + dur + 0.05);
  }

  _kick(t, vol = 0.42) {
    const ctx = this.ctx;
    const o = ctx.createOscillator(); o.type = 'sine';
    o.frequency.setValueAtTime(150, t); o.frequency.exponentialRampToValueAtTime(44, t + 0.12);
    const g = ctx.createGain(); g.gain.setValueAtTime(0.0001, t); g.gain.linearRampToValueAtTime(vol, t + 0.004); g.gain.exponentialRampToValueAtTime(0.0001, t + 0.24);
    o.connect(g); g.connect(this.musicBus); o.start(t); o.stop(t + 0.28);
    this._noise(t, 0.03, vol * 0.22, { type: 'lowpass', freq: 900, dest: this.musicBus });
  }
  _snare(t, vol = 0.12) {
    this._noise(t, 0.15, vol, { type: 'bandpass', freq: 1900, q: 0.8, dest: this.musicBus });
    const o = this.ctx.createOscillator(); o.type = 'triangle'; o.frequency.setValueAtTime(190, t); o.frequency.exponentialRampToValueAtTime(130, t + 0.08);
    const g = this.ctx.createGain(); g.gain.setValueAtTime(vol * 0.55, t); g.gain.exponentialRampToValueAtTime(0.0001, t + 0.1);
    o.connect(g); g.connect(this.musicBus); o.start(t); o.stop(t + 0.12);
  }
  _hat(t, vol = 0.04, decay = 0.035) {
    this._noise(t, decay + 0.02, vol, { type: 'highpass', freq: 7800, dest: this.musicBus, attack: 0.001 });
  }

  // ------------------------- 音效 -------------------------
  play(name, arg) {
    if (!this.ctx) return;
    const ctx = this.ctx, t = ctx.currentTime + 0.005;
    const bus = this.sfxBus;
    switch (name) {
      case 'ui':
        this._synth(bus, t, 880, 0.045, { type: 'triangle', vol: 0.09, attack: 0.003, decay: 0.04, sustain: 0.25, release: 0.06 });
        this._synth(bus, t + 0.045, 1318.5, 0.06, { type: 'triangle', vol: 0.075, attack: 0.003, decay: 0.05, sustain: 0.2, release: 0.08 });
        break;
      case 'back':
        this._synth(bus, t, 660, 0.05, { type: 'triangle', vol: 0.07, attack: 0.003, decay: 0.04, sustain: 0.2, release: 0.06 });
        this._synth(bus, t + 0.05, 440, 0.07, { type: 'triangle', vol: 0.06, attack: 0.003, decay: 0.05, sustain: 0.2, release: 0.08 });
        break;
      case 'countdown': {
        const v = arg ?? 1;
        if (v > 0) {
          this._synth(bus, t, 523.25, 0.14, { type: 'square', filter: 1800, vol: 0.085, attack: 0.004, decay: 0.05, sustain: 0.5, release: 0.08 });
          this._synth(bus, t, 261.63, 0.14, { type: 'triangle', vol: 0.07, attack: 0.004, decay: 0.05, sustain: 0.5, release: 0.08 });
        } else {
          [523.25, 659.25, 783.99, 1046.5].forEach((f, i) => {
            this._synth(bus, t + i * 0.012, f, 0.42, { type: 'sawtooth', filter: 2800, vol: 0.07, attack: 0.004, decay: 0.12, sustain: 0.5, release: 0.2 });
            this._synth(bus, t + i * 0.012, f / 2, 0.42, { type: 'triangle', vol: 0.06, attack: 0.004, decay: 0.12, sustain: 0.5, release: 0.2 });
          });
          this._noise(t, 0.3, 0.06, { type: 'highpass', freq: 3000, freqTo: 8000 });
        }
        break;
      }
      case 'coin': {
        const star = !!arg;
        const notes = star ? [1046.5, 1318.5, 1568, 2093] : [1318.5, 1760];
        notes.forEach((f, i) => this._synth(bus, t + i * 0.055, f, 0.09, { type: 'triangle', vol: star ? 0.1 : 0.085, attack: 0.002, decay: 0.05, sustain: 0.35, release: 0.1 }));
        if (star) this._noise(t, 0.25, 0.04, { type: 'highpass', freq: 5000, freqTo: 9000 });
        break;
      }
      case 'driftStart':
        this._noise(t, 0.14, 0.045, { type: 'bandpass', freq: 1500, q: 2 });
        break;
      case 'miniBoost': {
        const tier = arg || 1;
        this._noise(t, 0.3, tier >= 2 ? 0.11 : 0.075, { type: 'bandpass', freq: 500, freqTo: tier >= 2 ? 3200 : 2200, q: 1.4 });
        this._synth(bus, t, tier >= 2 ? 300 : 260, 0.3, { type: 'sawtooth', toFreq: tier >= 2 ? 1250 : 900, filter: 1500, filterTo: 4000, vol: tier >= 2 ? 0.1 : 0.075, attack: 0.008, decay: 0.08, sustain: 0.5, release: 0.1 });
        break;
      }
      case 'nitro': {
        this._noise(t, 0.9, 0.16, { type: 'bandpass', freq: 260, freqTo: 5200, q: 1.1, attack: 0.04 });
        this._synth(bus, t, 110, 0.85, { type: 'sawtooth', toFreq: 880, filter: 700, filterTo: 5200, vol: 0.14, attack: 0.03, decay: 0.2, sustain: 0.6, release: 0.25 });
        this._synth(bus, t + 0.05, 1500, 0.7, { type: 'sawtooth', toFreq: 2400, filter: 3000, vol: 0.045, attack: 0.08, decay: 0.2, sustain: 0.4, release: 0.2 });
        break;
      }
      case 'pad':
        this._noise(t, 0.32, 0.09, { type: 'bandpass', freq: 700, freqTo: 3000, q: 1.2 });
        this._synth(bus, t, 330, 0.25, { type: 'triangle', toFreq: 880, vol: 0.085, attack: 0.01, decay: 0.08, sustain: 0.5, release: 0.1 });
        break;
      case 'hit':
        this._noise(t, 0.18, 0.18, { type: 'lowpass', freq: 800, freqTo: 200 });
        this._synth(bus, t, 130, 0.18, { type: 'sine', toFreq: 50, vol: 0.22, attack: 0.004, decay: 0.06, sustain: 0.4, release: 0.1 });
        break;
      case 'reset':
        this._synth(bus, t, 880, 0.2, { type: 'triangle', toFreq: 330, vol: 0.08, attack: 0.005, decay: 0.08, sustain: 0.4, release: 0.1 });
        this._noise(t, 0.2, 0.05, { type: 'bandpass', freq: 2400, freqTo: 500, q: 1.5 });
        break;
      case 'deny':
        this._synth(bus, t, 180, 0.09, { type: 'square', filter: 900, vol: 0.06, attack: 0.004, sustain: 0.6, release: 0.05 });
        this._synth(bus, t + 0.1, 150, 0.1, { type: 'square', filter: 900, vol: 0.055, attack: 0.004, sustain: 0.6, release: 0.05 });
        break;
      case 'lap': {
        const notes = arg ? [523.25, 659.25, 783.99, 1046.5] : [659.25, 783.99, 1046.5];
        notes.forEach((f, i) => this._synth(bus, t + i * 0.085, f, 0.16, { type: 'triangle', vol: 0.085, attack: 0.004, decay: 0.06, sustain: 0.45, release: 0.14 }));
        break;
      }
      case 'finish': {
        const notes = [523.25, 659.25, 783.99, 1046.5, 1318.5, 1568];
        notes.forEach((f, i) => {
          const tt = t + i * 0.11;
          this._synth(bus, tt, f, 0.34, { type: 'triangle', vol: 0.1, attack: 0.005, decay: 0.1, sustain: 0.55, release: 0.2 });
          this._synth(bus, tt, f / 2, 0.34, { type: 'sawtooth', filter: 1400, vol: 0.04, attack: 0.005, decay: 0.1, sustain: 0.5, release: 0.2 });
        });
        this._noise(t + notes.length * 0.11, 0.5, 0.05, { type: 'highpass', freq: 4000, freqTo: 9000 });
        break;
      }
      case 'startBoost': {
        this._noise(t, 0.45, 0.1, { type: 'bandpass', freq: 600, freqTo: 3400, q: 1.2 });
        this._synth(bus, t, 240, 0.42, { type: 'sawtooth', toFreq: 960, filter: 900, filterTo: 3600, vol: 0.09, attack: 0.01, decay: 0.1, sustain: 0.5, release: 0.12 });
        break;
      }
      case 'record': {
        [659.25, 830.6, 987.77, 1318.5].forEach((f, i) => this._synth(bus, t + i * 0.1, f, 0.3, { type: 'triangle', vol: 0.09, attack: 0.004, decay: 0.08, sustain: 0.5, release: 0.2 }));
        break;
      }
      case 'trophy': {
        const seq = [523.25, 659.25, 783.99, 659.25, 1046.5, 1318.5, 1568, 2093];
        seq.forEach((f, i) => {
          this._synth(bus, t + i * 0.12, f, 0.36, { type: 'triangle', vol: 0.1, attack: 0.004, decay: 0.1, sustain: 0.55, release: 0.22 });
          this._synth(bus, t + i * 0.12, f / 2, 0.3, { type: 'triangle', vol: 0.055, attack: 0.004, decay: 0.1, sustain: 0.5, release: 0.2 });
        });
        break;
      }
    }
  }
}
