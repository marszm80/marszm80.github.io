// 星糖飞车 · 界面与流程控制
import { GAME, CHARACTERS, PLAYABLE_CHARS, CHAR_MAP, THEMES, THEME_ORDER, DIFFICULTIES, GP_POINTS } from './config.js';
import { TRACK_IDS, getTrack } from './tracks.js';
import { Game } from './engine.js';
import { AudioEngine } from './audio.js';
import { drawHudGauge, drawHudMinimap } from './renderer.js';
import { paintPortrait } from './chibi.js';
import { GyroSteer } from './gyro.js';

// ============================ 存档 ============================
const SAVE_KEY = 'starsugar_save_v1';
const DEFAULT_SAVE = { charId: 'yan', difficulty: 'normal', muted: false, records: {}, gpWins: 0 };
let save = loadSave();
function loadSave() {
  try {
    const raw = localStorage.getItem(SAVE_KEY);
    if (!raw) return { ...DEFAULT_SAVE, records: {} };
    const d = JSON.parse(raw);
    return {
      charId: CHAR_MAP[d.charId]?.playable ? d.charId : 'yan',
      difficulty: DIFFICULTIES[d.difficulty] ? d.difficulty : 'normal',
      muted: !!d.muted,
      records: d.records && typeof d.records === 'object' ? d.records : {},
      gpWins: Number.isFinite(d.gpWins) ? d.gpWins : 0,
    };
  } catch (e) { return { ...DEFAULT_SAVE, records: {} }; }
}
function persist() {
  try { localStorage.setItem(SAVE_KEY, JSON.stringify(save)); } catch (e) { /* 忽略隐私模式下的存储失败 */ }
}

// ============================ DOM ============================
const $ = (s) => document.querySelector(s);
const $$ = (s) => Array.from(document.querySelectorAll(s));
const els = {
  loading: $('#loading'), topbar: $('#topbar'), soundBtn: $('#btn-sound'), fullBtn: $('#btn-fullscreen'),
  screens: { menu: $('#screen-menu'), tracks: $('#screen-tracks'), garage: $('#screen-garage'), results: $('#screen-results') },
  hud: $('#hud'), touch: $('#touch-controls'),
  menuPortrait: $('#menu-portrait'), menuCard: $('#menu-driver-card'), menuMap: $('#menu-track-map'),
  trackGrid: $('#track-grid'), tracksStep: $('#tracks-step'), tracksTitle: $('#tracks-title'), tracksSubtitle: $('#tracks-subtitle'),
  diffPicker: $('#diff-picker'), difficultySeg: $('#difficulty-seg'),
  detailIndex: $('#detail-index'), detailName: $('#detail-name'), detailEn: $('#detail-en'), detailFeel: $('#detail-feel'), detailDesc: $('#detail-desc'),
  recordLabel: $('#record-label'), recordValue: $('#record-value'), recordLap: $('#record-lap'), startLabel: $('#start-label'), startBtn: $('#btn-start-race'),
  garagePortrait: $('#garage-portrait'), showcaseBg: $('#showcase-bg'), garageName: $('#garage-name'), garageEn: $('#garage-en'), garageTitle: $('#garage-title'), garageQuote: $('#garage-quote'),
  garageStats: $('#garage-stats'), garageStyleNote: $('#garage-style-note'), garageSkillName: $('#garage-skill-name'), garageSkillEn: $('#garage-skill-en'), garageSkillDesc: $('#garage-skill-desc'),
  garageRoster: $('#garage-roster'), garageFooterName: $('#garage-footer-name'),
  countdown: $('#countdown'), banner: $('#banner'), hudPos: $('#hud-pos'), hudTotal: $('#hud-total'), hudLap: $('#hud-lap'), hudTime: $('#hud-time'), hudCoins: $('#hud-coins'),
  hudGauge: $('#hud-gauge'), hudMinimap: $('#hud-minimap'), hudMinimapName: $('#hud-minimap-name'), nitroWrap: $('#nitro-wrap'), nitroFill: $('#nitro-fill'), nitroPct: $('#nitro-pct'), nitroHint: $('#nitro-hint'),
  driftChip: $('#drift-chip'), driftText: $('#drift-text'), touchNitro: $('.tbtn-nitro'),
  gyroChip: $('#gyro-indicator'), gyroBar: $('#gyro-bar-fill'), gyroLabel: $('#gyro-label'),
  modalPause: $('#modal-pause'), pauseSub: $('#pause-sub'), modalHelp: $('#modal-help'),
  resKicker: $('#res-kicker'), resRank: $('#res-rank'), resRankPre: $('#res-rank-pre'), resRankNum: $('#res-rank-num'), resRankPost: $('#res-rank-post'), resMedal: $('#res-medal'),
  resTitle: $('#res-title'), resSubtitle: $('#res-subtitle'), resPortrait: $('#res-portrait'), resPortraitWrap: $('#results-portrait-wrap'), resDriverName: $('#res-driver-name'), resDriverSkill: $('#res-driver-skill'),
  resTags: $('#res-tags'), resBoardKicker: $('#res-board-kicker'), resBoardTitle: $('#res-board-title'), resBoardLegend: $('#res-board-legend'), resBoard: $('#res-board'), resGp: $('#res-gp'),
  resStats: $('#res-stats'), resActions: $('#res-actions'), rotateHint: $('#rotate-hint'), toast: $('#toast'),
};
const params = new URLSearchParams(location.search);
const audio = new AudioEngine();
const state = {
  screen: 'loading', mode: 'race', trackId: 'neon', charId: save.charId, difficulty: save.difficulty,
  gp: null, paused: false, touchMode: false, rotateDismissed: false, result: null, lastMode: null, gyroActive: false, gyroMode: 'off',
  ui: { hudCache: {}, gaugeAcc: 0, bannerTimer: 0, resultTimer: 0, garageTimer: 0, toastTimer: 0, countdownTimer: 0 },
};

// ============================ 工具函数 ============================
function pad2(n) { return String(n).padStart(2, '0'); }
function fmtTime(sec) {
  if (sec == null || !isFinite(sec)) return '--:--.--';
  const s = Math.max(0, sec);
  const m = Math.floor(s / 60);
  const r = s - m * 60;
  const whole = Math.floor(r);
  const cs = Math.floor((r - whole) * 100 + 1e-6);
  return `${pad2(m)}:${pad2(whole)}.${pad2(cs)}`;
}
function fmtGap(sec) { return '+' + Math.max(0, sec).toFixed(2) + 's'; }
function starsHTML(n, total = 5) { return '★'.repeat(Math.max(0, Math.min(total, n))) + '☆'.repeat(Math.max(0, total - n)); }
function hexToRgba(hex, a) {
  const h = hex.replace('#', ''); const v = h.length === 3 ? h.split('').map((c) => c + c).join('') : h;
  const num = parseInt(v, 16);
  return `rgba(${(num >> 16) & 255},${(num >> 8) & 255},${num & 255},${a})`;
}
function setText(el, key, val) {
  if (state.ui.hudCache[key] !== val) { state.ui.hudCache[key] = val; el.textContent = val; }
}
function toast(msg, ms = 1800) {
  els.toast.textContent = msg; els.toast.classList.add('show');
  clearTimeout(state.ui.toastTimer); state.ui.toastTimer = setTimeout(() => els.toast.classList.remove('show'), ms);
}
function escapeHtml(s) { return String(s).replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c])); }
function gpOrderFrom(startId) {
  const idx = Math.max(0, TRACK_IDS.indexOf(startId));
  return [...TRACK_IDS.slice(idx), ...TRACK_IDS.slice(0, idx)];
}

// ============================ 游戏实例 ============================
const game = new Game($('#game-canvas'), {
  onEvent: handleGameEvent,
  onRaceEnd: handleRaceEnd,
  onTick: handleTick,
});

// 陀螺仪体感转向（仅在小屏 / 触屏设备且检测到传感器时启用）
const gyro = new GyroSteer((active, g) => onGyroChange(active, g));
function onGyroChange(active, g) {
  state.gyroActive = !!active;
  document.body.classList.toggle('gyro-active', !!active);
  if (active) {
    game.setInput('left', false);
    game.setInput('right', false);
    g.calibrate();
    if (els.gyroLabel) els.gyroLabel.textContent = '体感转向已开启';
  } else {
    game.setSteerAnalog(null);
  }
}
function gyroEligible() {
  return state.touchMode && gyro.isSmallScreen();
}

// ============================ 音频解锁与静音 ============================
function syncMutedUI() {
  document.body.classList.toggle('muted', save.muted);
  $$('.js-sound-state').forEach((el) => { el.textContent = save.muted ? '音效：关' : '音效：开'; });
  els.soundBtn.title = save.muted ? '开启声音 (M)' : '静音 (M)';
}
function ensureAudio() {
  if (!save.muted) {
    const wasNull = !audio.ctx;
    audio.unlock();
    if (!audio.ctx) return;
    const desired = musicForScreen();
    if (wasNull || audio.musicName !== desired) audio.setMusic(desired);
  }
}
function musicForScreen() {
  if (state.screen === 'race' && ['countdown', 'racing', 'finishing'].includes(game.state)) {
    const t = game.track || getTrack(state.trackId);
    return THEMES[t.theme].music;
  }
  return 'menu';
}
function toggleSound() {
  save.muted = !save.muted; persist(); syncMutedUI();
  if (!save.muted) { ensureAudio(); audio.setMuted(false); }
  else audio.setMuted(true);
  audio.play('ui');
  toast(save.muted ? '已静音，按 M 可重新开启' : '声音已开启');
}

// ============================ 主菜单 ============================
function updateMenuDriver() {
  const char = CHAR_MAP[state.charId];
  paintPortrait(els.menuPortrait, char, { size: 340, expression: 'happy', time: 0 });
  $('#menu-driver-name').textContent = char.name;
  $('#menu-driver-en').textContent = char.en;
  $('#menu-driver-title').textContent = char.title;
  $('#menu-driver-skill-name').textContent = char.skillName;
  $('#menu-driver-skill-desc').textContent = char.skillDesc;
  els.menuCard.style.setProperty('--char-glow', char.glow);
  const wins = save.gpWins || 0;
  const winsEl = $('#menu-wins');
  if (winsEl) { winsEl.classList.toggle('hidden', wins <= 0); const n = $('#menu-wins-num'); if (n) n.textContent = String(wins); }
}
function updateMenuFeatured() {
  const t = getTrack(state.trackId);
  $('#menu-track-name').textContent = t.name;
  $('#menu-track-stars').textContent = starsHTML(t.difficulty);
  $('#menu-track-meta').textContent = `${t.tag} · 单圈约 ${t.lapSeconds} 秒`;
  const p = t.minimap.path; const s = t.minimap.full[0];
  els.menuMap.innerHTML = `<path class="map-glow" d="${p}"/><path class="map-line" d="${p}"/><circle cx="${s.x.toFixed(1)}" cy="${s.y.toFixed(1)}" r="3.4"/>`;
}

// ============================ 屏幕切换 ============================
function showScreen(name) {
  state.screen = name;
  document.body.dataset.screen = name;
  for (const [key, el] of Object.entries(els.screens)) el.classList.toggle('active', key === name);
  const inRace = name === 'race';
  els.hud.classList.toggle('hidden', !inRace);
  els.hud.setAttribute('aria-hidden', inRace ? 'false' : 'true');
  if (!inRace) {
    els.banner.classList.remove('show');
    els.countdown.classList.remove('show');
  }
  if (name !== 'race') {
    els.modalPause.classList.add('hidden');
    els.modalHelp.classList.add('hidden');
  }
  checkRotateHint();
}
function refreshAttract(force = false) {
  if (state.screen === 'race') return;
  if (!force && game.state === 'attract' && game.trackId === state.trackId && game.charId === state.charId) return;
  game.startAttract(state.trackId, state.charId);
}
function goMenu() {
  closeModals();
  state.paused = false;
  clearInputs();
  state.gp = null;
  showScreen('menu');
  game.startAttract(state.trackId, state.charId);
  updateMenuDriver(); updateMenuFeatured();
  audio.setMusic('menu');
  audio.play('back');
}

// ============================ 赛道选择 ============================
function updateTrackCards() {
  const cards = $$('.track-card');
  const gpOrder = state.mode === 'gp' ? gpOrderFrom(state.trackId) : null;
  for (const card of cards) {
    const id = card.dataset.track; const t = getTrack(id);
    card.classList.toggle('selected', id === state.trackId);
    const ribbon = card.querySelector('.track-ribbon');
    if (state.mode === 'gp') ribbon.textContent = `第 ${gpOrder.indexOf(id) + 1} 站 · 2 圈`;
    else if (state.mode === 'time') ribbon.textContent = '计时 · 3 圈';
    else ribbon.textContent = '竞速 · 3 圈';
    const best = card.querySelector('.track-bestline');
    const rec = save.records[id] || {};
    let txt = '暂无纪录 · 等你来战'; let empty = true;
    if (state.mode === 'time' && rec.timeBestLap != null) { txt = `最佳单圈 ${fmtTime(rec.timeBestLap)}`; empty = false; }
    else if (state.mode === 'race' && (rec.bestTime != null || rec.bestRank != null)) {
      txt = `${rec.bestRank ? '最佳第 ' + rec.bestRank + ' 名' : '已完赛'}${rec.bestTime != null ? ' · ' + fmtTime(rec.bestTime) : ''}`; empty = false;
    } else if (state.mode === 'gp' && rec.bestLap != null) { txt = `最佳单圈 ${fmtTime(rec.bestLap)}`; empty = false; }
    best.textContent = txt; best.classList.toggle('none', empty);
  }
}
function updateTrackDetail() {
  const t = getTrack(state.trackId);
  const theme = THEMES[t.theme];
  const idx = TRACK_IDS.indexOf(t.id);
  els.detailIndex.textContent = pad2(idx + 1);
  els.detailName.textContent = t.name;
  els.detailEn.textContent = t.en;
  els.detailFeel.textContent = theme.feel;
  els.detailDesc.textContent = t.desc;
  // 难度按钮
  $$('#difficulty-seg button').forEach((b) => b.classList.toggle('active', b.dataset.diff === state.difficulty));
  els.diffPicker.classList.toggle('disabled', state.mode === 'time');
  const diffName = DIFFICULTIES[state.difficulty].name;
  const rec = save.records[t.id] || {};
  if (state.mode === 'race') {
    els.tracksStep.textContent = '01 / 选择赛道';
    els.tracksTitle.textContent = '选择你的战场';
    els.tracksSubtitle.textContent = `极速竞速 · 3 圈 · 6 人同场竞技 · 对手强度：${diffName}`;
    els.recordLabel.textContent = '赛道最佳';
    els.recordValue.textContent = (rec.bestRank != null || rec.bestTime != null) ? `${rec.bestRank ? '第 ' + rec.bestRank + ' 名' : '已完赛'}${rec.bestTime != null ? ' · ' + fmtTime(rec.bestTime) : ''}` : '暂无纪录';
    els.recordLap.textContent = `最佳单圈 ${rec.bestLap != null ? fmtTime(rec.bestLap) : '--:--.--'}`;
    els.startLabel.textContent = '出发！';
  } else if (state.mode === 'time') {
    els.tracksStep.textContent = '01 / 计时挑战';
    els.tracksTitle.textContent = '和秒表一决高下';
    els.tracksSubtitle.textContent = '计时挑战 · 3 圈 · 没有对手，只有你和最佳纪录';
    els.recordLabel.textContent = '最佳单圈';
    els.recordValue.textContent = rec.timeBestLap != null ? fmtTime(rec.timeBestLap) : '暂无纪录';
    els.recordLap.textContent = `最佳总时间 ${rec.timeBest != null ? fmtTime(rec.timeBest) : '--:--.--'}`;
    els.startLabel.textContent = '开始计时';
  } else {
    els.tracksStep.textContent = '01 / 星糖大奖赛';
    els.tracksTitle.textContent = '四站连赛，争夺金糖杯';
    els.tracksSubtitle.textContent = `星糖大奖赛 · 4 站 × 2 圈 · 从「${t.name}」发车 · 名次积分 10/7/5/3/2/1`;
    els.recordLabel.textContent = '最佳单圈';
    els.recordValue.textContent = rec.bestLap != null ? fmtTime(rec.bestLap) : '暂无纪录';
    els.recordLap.textContent = '四站依次开跑 · 总分最高者捧杯';
    els.startLabel.textContent = '开始大奖赛';
  }
}
function updateTrackSelectUI() { updateTrackCards(); updateTrackDetail(); }
function openTrackSelect(mode) {
  closeModals();
  state.mode = mode;
  if (mode === 'gp') {
    state.gp = null;
    if (!TRACK_IDS.includes(state.trackId)) state.trackId = 'neon';
  } else if (!TRACK_IDS.includes(state.trackId)) {
    state.trackId = 'neon';
  }
  els.trackGrid.classList.toggle('mode-gp', mode === 'gp');
  showScreen('tracks');
  updateTrackSelectUI();
  refreshAttract(true);
  audio.play('ui');
}
function selectTrack(id) {
  if (!TRACK_IDS.includes(id)) return;
  state.trackId = id;
  updateTrackSelectUI();
  refreshAttract();
  audio.play('ui');
}

function buildTrackCards() {
  els.trackGrid.innerHTML = TRACK_IDS.map((id, i) => {
    const t = getTrack(id); const th = THEMES[t.theme]; const p = t.minimap.path; const s = t.minimap.full[0];
    return `<button type="button" class="track-card" data-track="${id}" style="--card-bg:${th.cardBg};--accent:${th.accent}">
      <div class="track-art">
        <span class="track-num">${pad2(i + 1)}</span>
        <span class="track-en">${th.en}</span>
        <svg class="track-map" viewBox="0 0 100 100" aria-hidden="true">
          <path class="map-glow" d="${p}"/><path class="map-line" d="${p}"/><path class="map-dash" d="${p}"/>
          <circle cx="${s.x.toFixed(1)}" cy="${s.y.toFixed(1)}" r="3.2"/>
        </svg>
        <span class="track-stars">${starsHTML(t.difficulty)}</span>
        <span class="track-ribbon">竞速 · 3 圈</span>
      </div>
      <div class="track-info">
        <h3>${escapeHtml(t.name)}</h3>
        <p class="track-tag">${escapeHtml(t.tag)}</p>
        <div class="track-meta"><span>${th.feel.split(' · ')[0]}</span><span>单圈约 ${t.lapSeconds} 秒</span></div>
        <div class="track-bestline none">暂无纪录 · 等你来战</div>
      </div>
    </button>`;
  }).join('');
}

// ============================ 车库 ============================
const SHOWCASE_BG = {
  yan: 'radial-gradient(circle at 28% 18%, rgba(255,228,110,.6), transparent 44%), linear-gradient(155deg,#5e1226 0%,#d43a2a 46%,#ffb347 100%)',
  mint: 'radial-gradient(circle at 72% 18%, rgba(255,170,205,.5), transparent 44%), linear-gradient(155deg,#063b45 0%,#0f9480 48%,#a8f2d8 100%)',
  hoshi: 'radial-gradient(circle at 72% 16%, rgba(255,220,110,.55), transparent 42%), linear-gradient(155deg,#191149 0%,#4b32c0 48%,#ff8fc2 100%)',
  tuanzi: 'radial-gradient(circle at 30% 18%, rgba(255,255,255,.55), transparent 44%), linear-gradient(155deg,#74361a 0%,#e79624 46%,#ffe36e 100%)',
};
const STYLE_NOTES = { yan: '均衡型 · 起步凶猛', mint: '技巧型 · 过弯顺滑', hoshi: '漂移型 · 集气飞快', tuanzi: '灵动型 · 拾取加成' };
const SKILL_EN = { yan: 'ROCKET START', mint: 'CORNER QUEEN', hoshi: 'STAR DRIFT', tuanzi: 'LUCKY SWEET' };
const STAT_DEFS = [
  ['speed', '速度', '#ff8fc2', '#ffe36e'], ['accel', '加速', '#ffb347', '#ff5fa2'],
  ['corner', '过弯', '#5fe8ff', '#6ff0c8'], ['drift', '漂移', '#8a6dff', '#ff8fc2'],
];

function buildRoster() {
  els.garageRoster.innerHTML = PLAYABLE_CHARS.map((c) => `
    <button type="button" class="roster-card" data-char="${c.id}" style="--r-color:${c.color}">
      <span class="roster-pick"></span>
      <canvas width="400" height="400" data-roster="${c.id}"></canvas>
      <b>${escapeHtml(c.name)}</b>
      <small>${escapeHtml(c.title)}</small>
      <span class="roster-skill">${escapeHtml(c.skillName)}</span>
    </button>`).join('');
  for (const c of PLAYABLE_CHARS) {
    const cv = els.garageRoster.querySelector(`canvas[data-roster="${c.id}"]`);
    if (cv) paintPortrait(cv, c, { size: 200, res: 2, expression: 'happy', time: 0 });
  }
}
function updateGarageStats(char) {
  els.garageStats.innerHTML = STAT_DEFS.map(([key, label, a, b]) => {
    const v = char.stats[key];
    return `<div class="stat-row"><span class="stat-name">${label}</span><div class="bar"><i style="--v:${(v / 5) * 100}%;--bar-a:${a};--bar-b:${b}"></i></div><b>${v}</b></div>`;
  }).join('');
}
function renderGarage(charId, animate = true) {
  const char = CHAR_MAP[charId];
  if (!char || !char.playable) return;
  state.charId = charId;
  save.charId = charId; persist();
  els.showcaseBg.style.background = SHOWCASE_BG[char.id];
  els.garageName.textContent = char.name; els.garageEn.textContent = char.en; els.garageTitle.textContent = char.title;
  els.garageQuote.textContent = `“${char.quote}”`;
  els.garageStyleNote.textContent = STYLE_NOTES[char.id];
  els.garageSkillName.textContent = char.skillName; els.garageSkillDesc.textContent = char.skillDesc; els.garageSkillEn.textContent = SKILL_EN[char.id];
  els.garageFooterName.textContent = char.name;
  updateGarageStats(char);
  $$('.roster-card').forEach((c) => c.classList.toggle('selected', c.dataset.char === charId));
  clearTimeout(state.ui.garageTimer);
  if (animate) {
    els.garagePortrait.classList.add('swap');
    state.ui.garageTimer = setTimeout(() => {
      paintPortrait(els.garagePortrait, char, { size: 340, expression: 'happy', time: 0 });
      els.garagePortrait.classList.remove('swap');
    }, 110);
  } else {
    paintPortrait(els.garagePortrait, char, { size: 340, expression: 'happy', time: 0 });
    els.garagePortrait.classList.remove('swap');
  }
  updateMenuDriver();
}
function openGarage() {
  closeModals();
  showScreen('garage');
  renderGarage(state.charId, false);
  refreshAttract();
  audio.play('ui');
}
function selectChar(charId) {
  if (charId === state.charId || !CHAR_MAP[charId]?.playable) return;
  renderGarage(charId, true);
  refreshAttract();
  audio.play('ui');
}
function garageConfirm() {
  save.charId = state.charId; persist();
  updateMenuDriver(); updateMenuFeatured();
  audio.play('ui');
  openTrackSelect('race');
}

// ============================ 倒计时 / 横幅 / 事件 ============================
function showCountdown(text, isGo = false) {
  const el = els.countdown;
  el.textContent = text;
  el.className = 'countdown';
  void el.offsetWidth;
  el.classList.add('show');
  if (isGo) el.classList.add('go');
  clearTimeout(state.ui.countdownTimer);
  state.ui.countdownTimer = setTimeout(() => { el.classList.remove('show'); }, 900);
}
function showBanner(text, sub = '', tone = '', ms = 1600) {
  const el = els.banner;
  el.innerHTML = `<span>${text}</span>${sub ? `<small>${sub}</small>` : ''}`;
  el.className = 'banner' + (tone ? ' ' + tone : '');
  void el.offsetWidth;
  el.classList.add('show');
  clearTimeout(state.ui.bannerTimer);
  state.ui.bannerTimer = setTimeout(() => el.classList.remove('show'), ms);
}
function flashNitroDenied() {
  els.nitroWrap.classList.remove('denied'); void els.nitroWrap.offsetWidth; els.nitroWrap.classList.add('denied');
  setTimeout(() => els.nitroWrap.classList.remove('denied'), 380);
}
function handleGameEvent(evt) {
  switch (evt.type) {
    case 'countdown':
      showCountdown(String(evt.value)); audio.play('countdown', evt.value); break;
    case 'go':
      showCountdown('GO!', true); audio.play('countdown', 0); break;
    case 'startBoost':
      if (evt.perfect) {
        const extra = (CHAR_MAP[state.charId]?.mods.startBoost || 1);
        showBanner('完美起步！', `按住油门起跑 · 冲刺 ${(0.85 * extra).toFixed(2)} 秒`, '', 1500);
        audio.play('startBoost');
      }
      break;
    case 'lap':
      showBanner(evt.lap >= evt.total ? '最后一圈！' : `第 ${evt.lap} 圈`, `上一圈 ${fmtTime(evt.lapTime)}${evt.best ? ' · 个人最佳' : ''}`, evt.lap >= evt.total ? 'pink' : 'cyan', 1900);
      audio.play('lap', evt.lap >= evt.total);
      break;
    case 'finish':
      showBanner('冲线！', '正在统计成绩…', '', 1800); audio.play('finish'); break;
    case 'miniBoost': audio.play('miniBoost', evt.tier); break;
    case 'nitro': audio.play('nitro'); break;
    case 'pad': audio.play('pad'); break;
    case 'hit': audio.play('hit'); break;
    case 'coin': audio.play('coin', evt.star); break;
    case 'driftStart': audio.play('driftStart'); break;
    case 'deny': audio.play('deny'); flashNitroDenied(); break;
    case 'reset': audio.play('reset'); break;
  }
}

// ============================ 每帧回调：HUD 与引擎声 ============================
function handleTick(g, dt) {
  if (!g.player || !g.track) return;
  const p = g.player;
  const inRace = state.screen === 'race' && !state.paused;
  // 体感转向：每帧平滑输出并写入模拟转向量
  const gs = gyro.update(dt);
  const useGyro = inRace && gyro.active && gyroEligible() && ['countdown', 'racing', 'finishing'].includes(g.state) && !p.autoPilot;
  g.setSteerAnalog(useGyro ? gs : null);
  if (els.gyroBar) els.gyroBar.style.width = Math.round((Math.max(-1, Math.min(1, gs)) * 0.5 + 0.5) * 100) + '%';
  // 引擎声
  const throttleNow = ['countdown', 'racing'].includes(g.state) ? ((g.input.up || g.autoThrottleTouch || p.autoPilot) ? 1 : 0) : 0;
  audio.updateEngine({
    active: inRace && ['countdown', 'racing', 'finishing'].includes(g.state),
    speedPct: p.speed / GAME.MAX_SPEED, throttle: throttleNow,
    boost: p.boostTime > 0 ? 1 : 0, drifting: p.drifting, offroad: p.offroad,
  });
  if (state.screen !== 'race') return;

  // 文本类 HUD
  setText(els.hudPos, 'pos', String(p.position));
  setText(els.hudTotal, 'total', String(1 + g.ais.length));
  setText(els.hudLap, 'lap', `${Math.min(p.lap, g.totalLaps)}/${g.totalLaps}`);
  setText(els.hudTime, 'time', fmtTime(g.attract ? 0 : g.raceTime));
  setText(els.hudCoins, 'coins', String(p.coins + p.stars));

  // 速度表 & 小地图（约 30fps 重绘）
  state.ui.gaugeAcc += dt;
  if (state.ui.gaugeAcc >= 0.03) {
    state.ui.gaugeAcc = 0;
    const kmh = (p.speed / GAME.MAX_SPEED) * GAME.DISPLAY_SPEED;
    drawHudGauge(els.hudGauge, kmh, p.energy, p.boostTime > 0, p.boostType === 'nitro');
    drawHudMinimap(els.hudMinimap, g);
  }
  // 氮气条
  const energy = Math.max(0, Math.min(100, p.energy));
  els.nitroFill.style.width = energy.toFixed(1) + '%';
  setText(els.nitroPct, 'npc', Math.floor(energy) + '%');
  const nitroActive = p.boostTime > 0 && p.boostType === 'nitro';
  const ready = energy >= 100;
  const wrapClass = 'nitro-wrap' + (nitroActive ? ' active' : ready ? ' ready' : '') + (els.nitroWrap.classList.contains('denied') ? ' denied' : '');
  if (els.nitroWrap.className !== wrapClass) els.nitroWrap.className = wrapClass;
  const hintKey = state.touchMode ? 'th' : 'dk';
  let hint;
  if (nitroActive) hint = `<kbd>BOOST</kbd> 氮气喷射中！`;
  else if (ready) hint = state.touchMode ? `<kbd>氮气</kbd> 已就绪，点击喷射！` : `<kbd>Space</kbd> 氮气已就绪，喷射！`;
  else hint = state.touchMode ? `<kbd>漂移</kbd> 集气至 100 可喷射氮气` : `<kbd>Space</kbd> 氮气喷射`;
  if (els.nitroHint.dataset.k !== hintKey + hint) { els.nitroHint.dataset.k = hintKey + hint; els.nitroHint.innerHTML = hint; }
  els.touchNitro.classList.toggle('ready', ready && !nitroActive);

  // 漂移提示条
  let chipClass = 'drift-chip'; let chipText;
  if (p.drifting) {
    const tier = p.driftTime >= 1.05 ? 2 : p.driftTime >= 0.45 ? 1 : 0;
    if (tier === 2) { chipClass += ' tier2'; chipText = '漂移中 · 粉色涡轮小喷蓄满！松开触发'; }
    else if (tier === 1) { chipClass += ' tier1'; chipText = '漂移中 · 涡轮小喷就绪，继续集气！'; }
    else chipText = '漂移中 · 继续按住方向与漂移键…';
  } else if (nitroActive) {
    chipClass += ' ready'; chipText = '氮气全开！冲呀——';
  } else if (p.boostTime > 0) {
    chipClass += ' tier1'; chipText = '小喷加速中！';
  } else if (p.offroad && !p.autoPilot) {
    chipClass += ' tier2';
    if (gyro.active && gyroEligible()) chipText = '偏离赛道！倾斜手机回到路面，或点「刹车」减速';
    else chipText = state.touchMode ? '偏离赛道！用方向键回到路面，或点「刹车」减速' : '偏离赛道！转向回到路面，或按 R 复位';
  } else if (ready) {
    chipClass += ' ready'; chipText = state.touchMode ? '氮气已就绪！点击右下角「氮气」' : '氮气已就绪！按 Space 喷射';
  } else if (gyro.active && gyroEligible()) {
    chipText = '体感转向已开启 · 倾斜手机控制方向，按住漂移入弯';
  } else {
    chipText = state.touchMode ? '自动油门已开启 · 转向 + 漂移按钮集气' : '按住 Shift + 方向键 漂移集气';
  }
  if (els.driftChip.className !== chipClass) els.driftChip.className = chipClass;
  setText(els.driftText, 'drift', chipText);
}

// ============================ 开始比赛 ============================
function clearInputs() {
  game.clearInputs();
  $$('.tbtn.pressed').forEach((b) => b.classList.remove('pressed'));
}
function startCurrentRace() {
  ensureAudio();
  closeModals();
  state.paused = false;
  state.result = null;
  state.ui.hudCache = {}; state.ui.gaugeAcc = 1;
  clearInputs();
  const track = getTrack(state.trackId);
  const mode = state.mode;
  const laps = mode === 'gp' ? GAME.GP_LAPS : GAME.LAPS;
  els.hudMinimapName.textContent = track.name;
  els.nitroWrap.className = 'nitro-wrap';
  els.driftChip.className = 'drift-chip';
  els.banner.classList.remove('show');
  els.countdown.className = 'countdown';
  if (mode === 'gp' && !state.gp) {
    const order = gpOrderFrom(state.trackId);
    state.gp = { order, leg: 0, points: Object.fromEntries(CHARACTERS.map((c) => [c.id, 0])), lastLegPoints: {} };
  }
  if (mode === 'gp' && state.gp) state.trackId = state.gp.order[state.gp.leg];
  if (gyro.active) gyro.calibrate();
  showScreen('race');
  game.startRace({
    trackId: state.trackId, mode, charId: state.charId, difficulty: state.difficulty,
    laps, aiCount: mode === 'time' ? 0 : 5, autoThrottleTouch: state.touchMode,
  });
  audio.setMusic(track.music);
  const startHint = gyro.active && gyroEligible()
    ? '陀螺仪体感转向已开启：倾斜手机控制方向，按住漂移入弯！'
    : state.touchMode ? '触屏自动油门已开启，起跑自动冲刺！' : '倒计时期间按住 ↑ / W 油门，起跑瞬间冲刺！';
  showBanner('完美起步', startHint, 'dark', 2050);
  requestAnimationFrame(() => { if (state.screen === 'race') drawHudGauge(els.hudGauge, 0, 0, false, false); drawHudMinimap(els.hudMinimap, game); });
}

// ============================ 暂停 / 帮助 ============================
function updatePauseModal() {
  const t = getTrack(state.trackId);
  const p = game.player;
  const modeName = state.mode === 'gp' ? `第 ${(state.gp?.leg ?? 0) + 1} 站` : state.mode === 'time' ? '计时挑战' : '极速竞速';
  els.pauseSub.textContent = p ? `${t.name} · ${modeName} · 第 ${Math.min(p.lap, game.totalLaps)} / ${game.totalLaps} 圈` : `${t.name} · ${modeName}`;
  syncMutedUI();
}
function pauseRace() {
  if (state.screen !== 'race' || state.paused) return;
  if (!['countdown', 'racing', 'finishing'].includes(game.state)) return;
  state.paused = true;
  game.pause();
  clearInputs();
  updatePauseModal();
  els.modalPause.classList.remove('hidden');
  audio.play('back');
}
function resumeRace() {
  if (!state.paused) return;
  state.paused = false;
  game.resume();
  els.modalPause.classList.add('hidden');
  audio.play('ui');
}
function restartRace() {
  els.modalPause.classList.add('hidden');
  els.modalHelp.classList.add('hidden');
  state.paused = false;
  game.resume();
  startCurrentRace();
}
function quitRace() {
  els.modalPause.classList.add('hidden');
  state.paused = false;
  game.resume();
  state.gp = null;
  clearInputs();
  showScreen('menu');
  game.startAttract(state.trackId, state.charId);
  updateMenuDriver(); updateMenuFeatured();
  audio.setMusic('menu');
  audio.play('back');
}
function openHelp() { els.modalHelp.classList.remove('hidden'); audio.play('ui'); }
function closeModals() {
  els.modalHelp.classList.add('hidden');
  els.modalPause.classList.add('hidden');
  if (state.paused) { state.paused = false; game.resume(); }
}
function closeHelpOnly() { els.modalHelp.classList.add('hidden'); audio.play('back'); }

// ============================ 结算 ============================
const MEDALS = ['冠军', '亚军', '季军', '殿军', '第五名', '第六名'];
function applyRecords(result) {
  const rec = save.records[result.trackId] || (save.records[result.trackId] = {});
  const hasAny = (r) => r.bestTime != null || r.bestLap != null || r.bestRank != null || r.timeBest != null || r.timeBestLap != null;
  const flags = { bestTime: false, bestLap: false, bestRank: false, firstClear: !hasAny(rec) };
  if (result.mode === 'time') {
    // 计时挑战单独记录，不影响竞速模式的最佳名次
    if (result.bestLap != null && (rec.timeBestLap == null || result.bestLap < rec.timeBestLap)) { rec.timeBestLap = result.bestLap; flags.bestLap = true; }
    if (result.totalTime != null && (rec.timeBest == null || result.totalTime < rec.timeBest)) { rec.timeBest = result.totalTime; flags.bestTime = true; }
  } else {
    if (result.bestLap != null && (rec.bestLap == null || result.bestLap < rec.bestLap)) { rec.bestLap = result.bestLap; flags.bestLap = true; }
    if (result.mode === 'race' && result.laps === GAME.LAPS) {
      if (rec.bestTime == null || result.totalTime < rec.bestTime) { rec.bestTime = result.totalTime; flags.bestTime = true; }
      if (rec.bestRank == null || result.position < rec.bestRank) { rec.bestRank = result.position; flags.bestRank = true; }
    }
  }
  persist();
  return flags;
}
function handleRaceEnd(result) {
  if (state.screen !== 'race') return;
  state.result = result;
  const flags = applyRecords(result);
  let gpFinal = false, gpRank = null, gpTotals = null, gpChampion = false;
  if (result.mode === 'gp' && state.gp) {
    const gp = state.gp;
    gp.lastLegPoints = {};
    for (const e of result.standings) {
      gp.points[e.char.id] = (gp.points[e.char.id] || 0) + (e.points || 0);
      gp.lastLegPoints[e.char.id] = e.points || 0;
    }
    gpFinal = gp.leg >= gp.order.length - 1;
    gpTotals = Object.entries(gp.points).map(([id, pts]) => ({ id, char: CHAR_MAP[id], pts })).sort((a, b) => {
      if (b.pts !== a.pts) return b.pts - a.pts;
      const pa = result.standings.find((s) => s.char.id === a.id)?.position ?? 99;
      const pb = result.standings.find((s) => s.char.id === b.id)?.position ?? 99;
      return pa - pb;
    });
    gpRank = gpTotals.findIndex((x) => x.id === result.charId) + 1;
    if (gpFinal) {
      gpChampion = gpRank === 1;
      if (gpChampion) { save.gpWins = (save.gpWins || 0) + 1; persist(); }
    }
  }
  state.lastFlags = flags;
  buildResults(result, flags, { gpFinal, gpRank, gpTotals, gpChampion });
  clearInputs();
  showScreen('results');
  audio.setMusic('menu');
  if (gpChampion) setTimeout(() => audio.play('trophy'), 350);
  else if (flags.bestTime || flags.bestLap || flags.bestRank) setTimeout(() => audio.play('record'), 300);
  else setTimeout(() => audio.play('ui'), 120);
}
function resultRowAvatar(char) {
  return `<span class="res-avatar" style="background:linear-gradient(145deg,${char.color},${char.colorDark})">${escapeHtml(char.name[0])}</span>`;
}
function buildBoardRows(rows) {
  return rows.map((r) => `<div class="board-row${r.cls ? ' ' + r.cls : ''}${r.me ? ' me' : ''}">${r.cells.join('')}</div>`).join('');
}
function buildResults(result, flags, gpInfo) {
  const char = result.char;
  const track = getTrack(result.trackId);
  const isTime = result.mode === 'time';
  const isGp = result.mode === 'gp';
  const final = isGp && gpInfo.gpFinal;

  // ---------- 左侧 ----------
  els.resPortraitWrap.style.setProperty('--res-glow', char.glow);
  let expression = 'happy'; let bigRank = result.position; let bigPre = '第'; let bigPost = '名'; let medalText = MEDALS[result.position - 1] || `第${result.position}名`; let medalCls = result.position <= 3 ? ['', 'silver', 'bronze'][result.position - 1] : 'plain';
  let kicker = 'RACE COMPLETE'; let title = ''; let subtitle = ''; let timeMode = false;

  if (isTime) {
    timeMode = true; bigPre = ''; bigPost = ''; bigRank = fmtTime(result.bestLap); medalText = '最佳单圈'; medalCls = 'plain';
    kicker = 'TIME ATTACK COMPLETE';
    title = (flags.bestTime || flags.bestLap) && !flags.firstClear ? '新纪录诞生！' : '计时完成！';
    subtitle = `${track.name} · ${result.laps} 圈 · 总用时 ${fmtTime(result.totalTime)}\n最高时速 ${Math.round((result.topSpeed / GAME.MAX_SPEED) * GAME.DISPLAY_SPEED)} km/h · 最佳单圈 ${fmtTime(result.bestLap)}`;
    expression = 'happy';
  } else if (isGp && final) {
    bigRank = gpInfo.gpRank; medalText = MEDALS[gpInfo.gpRank - 1] || `第${gpInfo.gpRank}名`; medalCls = gpInfo.gpRank <= 3 ? ['', 'silver', 'bronze'][gpInfo.gpRank - 1] : 'plain';
    kicker = 'GRAND PRIX FINAL';
    title = gpInfo.gpChampion ? '金糖杯总冠军！' : gpInfo.gpRank <= 3 ? '登上大奖赛领奖台！' : '大奖赛完赛！';
    subtitle = `四站总积分 ${state.gp.points[char.id]} 分 · 本站第 ${result.position} 名\n最佳单圈 ${fmtTime(result.bestLap)}`;
    expression = gpInfo.gpRank <= 3 ? 'happy' : 'normal';
  } else if (isGp) {
    kicker = `STAR SUGAR GP · 第 ${state.gp.leg + 1} / ${state.gp.order.length} 站`;
    title = result.position === 1 ? `${track.name} · 分站冠军！` : `${track.name} · 完赛！`;
    const myTotal = state.gp.points[char.id];
    const sorted = Object.entries(state.gp.points).sort((a, b) => b[1] - a[1]);
    const curRank = sorted.findIndex(([id]) => id === char.id) + 1;
    subtitle = `本站第 ${result.position} 名 · 收获 ${result.standings.find((s) => s.isPlayer)?.points || 0} 积分\n当前总积分 ${myTotal}（第 ${curRank} 名）`;
    expression = result.position <= 3 ? 'happy' : 'normal';
  } else {
    kicker = 'RACE COMPLETE';
    title = result.position === 1 ? '冲线！冠军到手！' : result.position === 2 ? '漂亮！亚军！' : result.position === 3 ? '登上领奖台！' : '冲线！继续加油！';
    subtitle = `${track.name} · ${result.laps} 圈 · 总用时 ${fmtTime(result.totalTime)}\n最佳单圈 ${fmtTime(result.bestLap)} · ${DIFFICULTIES[result.difficultyId].name}难度`;
    expression = result.position <= 3 ? 'happy' : 'normal';
  }

  els.resRank.className = 'results-rank' + (timeMode ? ' time-mode' : '');
  els.resKicker.textContent = kicker;
  els.resRankPre.textContent = bigPre; els.resRankPost.textContent = bigPost;
  els.resRankNum.textContent = String(bigRank);
  els.resMedal.textContent = medalText;
  els.resMedal.className = 'rank-medal' + (medalCls ? ' ' + medalCls : '');
  els.resTitle.textContent = title;
  els.resSubtitle.textContent = subtitle;
  paintPortrait(els.resPortrait, char, { size: 340, expression, time: 0 });
  els.resDriverName.textContent = char.name;
  els.resDriverSkill.textContent = char.skillName;

  // 标签
  const tags = [];
  const addTag = (text, cls = '', ico = '') => tags.push(`<span class="res-tag ${cls}">${ico ? `<svg class="ico"><use href="#${ico}"/></svg>` : ''}${text}</span>`);
  if (isGp && final) {
    if (gpInfo.gpChampion) addTag('金糖杯总冠军', 'gold', 'i-trophy');
    addTag(`总积分 ${state.gp.points[char.id]}`, 'cyan', 'i-star');
    addTag(`本站第 ${result.position} 名`, 'pink');
  } else if (isGp) {
    const pts = result.standings.find((s) => s.isPlayer)?.points || 0;
    addTag(`本站 +${pts} 积分`, 'gold', 'i-trophy');
    addTag(`总积分 ${state.gp.points[char.id]}`, 'cyan', 'i-star');
  }
  if (flags.bestTime && !isGp) addTag(`新纪录 · 总时间 ${fmtTime(result.totalTime)}`, 'gold', 'i-timer');
  if (flags.bestLap) addTag(`新纪录 · 单圈 ${fmtTime(result.bestLap)}`, 'gold', 'i-timer');
  if (flags.bestRank && !isGp && !isTime) addTag(`最佳名次 · 第 ${result.position} 名`, 'cyan', 'i-flag');
  if (flags.firstClear) addTag('首次完赛', 'pink');
  if (!tags.length) addTag(`星糖得分 ${result.score}`, '', 'i-star');
  els.resTags.innerHTML = tags.slice(0, 4).join('');

  // ---------- 右侧榜单 ----------
  if (final) {
    els.resBoardKicker.textContent = 'FINAL STANDINGS';
    els.resBoardTitle.textContent = '金糖杯 · 最终积分榜';
    els.resBoardLegend.textContent = '4 站累计积分';
    const last = state.gp.lastLegPoints || {};
    const rows = [`<div class="board-row final head"><div></div><div>车手</div><div>本站</div><div>总积分</div></div>`];
    gpInfo.gpTotals.forEach((it, i) => {
      const me = it.id === result.charId;
      rows.push(`<div class="board-row final${me ? ' me' : ''}"><div class="board-pos p${i + 1}">${i + 1}</div><div class="board-driver">${resultRowAvatar(it.char)}<b>${escapeHtml(it.char.name)}</b>${me ? '<span class="me-tag">你</span>' : ''}${i === 0 ? '<svg class="ico" style="width:14px;height:14px;color:#ffe36e"><use href="#i-trophy"/></svg>' : ''}</div><div class="board-pts">+${last[it.id] || 0}</div><div class="board-pts total">${it.pts}</div></div>`);
    });
    els.resBoard.innerHTML = rows.join('');
    els.resGp.classList.add('hidden');
  } else if (isGp) {
    els.resBoardKicker.textContent = 'RACE RESULT';
    els.resBoardTitle.textContent = `${track.name} · 分站排名`;
    els.resBoardLegend.textContent = `${result.laps} 圈 · * 为推算成绩`;
    const rows = [`<div class="board-row gp head"><div></div><div>车手</div><div>用时</div><div>本站</div><div>总积分</div></div>`];
    for (const e of result.standings) {
      const me = e.isPlayer;
      rows.push(`<div class="board-row gp${me ? ' me' : ''}"><div class="board-pos p${e.position}">${e.position}</div><div class="board-driver">${resultRowAvatar(e.char)}<b>${escapeHtml(e.char.name)}</b>${me ? '<span class="me-tag">你</span>' : ''}</div><div class="board-time${e.estimated ? ' est' : ''}">${fmtTime(e.finishTime)}${e.estimated ? '*' : ''}</div><div class="board-pts">+${e.points}</div><div class="board-pts total">${state.gp.points[e.char.id] || 0}</div></div>`);
    }
    els.resBoard.innerHTML = rows.join('');
    // 临时积分条
    const sorted = Object.entries(state.gp.points).sort((a, b) => b[1] - a[1]);
    els.resGp.innerHTML = `<div class="gp-strip-head"><span>大奖赛临时积分榜</span><span>第 ${state.gp.leg + 1} / ${state.gp.order.length} 站结束后</span></div><div class="gp-strip-rows">${sorted.map(([id, pts], i) => `<span class="gp-pill${id === result.charId ? ' me' : ''}"><i>#${i + 1}</i>${escapeHtml(CHAR_MAP[id].name)}<b>${pts}</b></span>`).join('')}</div>`;
    els.resGp.classList.remove('hidden');
  } else {
    els.resBoardKicker.textContent = isTime ? 'TIME SHEET' : 'RACE RESULT';
    els.resBoardTitle.textContent = `${track.name} · 最终排名`;
    els.resBoardLegend.textContent = `${result.laps} 圈 · ${DIFFICULTIES[result.difficultyId].name}难度` + (isTime ? '' : ' · * 为推算成绩');
    const rows = [`<div class="board-row head"><div></div><div>车手</div><div>差距</div><div>用时</div></div>`];
    for (const e of result.standings) {
      const me = e.isPlayer;
      rows.push(`<div class="board-row${me ? ' me' : ''}"><div class="board-pos p${e.position}">${e.position}</div><div class="board-driver">${resultRowAvatar(e.char)}<b>${escapeHtml(e.char.name)}</b>${me ? '<span class="me-tag">你</span>' : ''}</div><div class="board-gap">${e.position === 1 ? '领先' : fmtGap(e.gap)}</div><div class="board-time${e.estimated ? ' est' : ''}">${fmtTime(e.finishTime)}${e.estimated ? '*' : ''}</div></div>`);
    }
    els.resBoard.innerHTML = rows.join('');
    els.resGp.classList.add('hidden');
  }

  // ---------- 数据卡 ----------
  const topKmh = Math.round((result.topSpeed / GAME.MAX_SPEED) * GAME.DISPLAY_SPEED);
  els.resStats.innerHTML = `
    <div class="rstat gold"><small>最佳单圈</small><b>${fmtTime(result.bestLap)}</b></div>
    <div class="rstat cyan"><small>星糖得分</small><b>${result.score}<small>分</small></b></div>
    <div class="rstat"><small>最高时速</small><b>${topKmh}<small>km/h</small></b></div>
    <div class="rstat"><small>漂移 / 氮气</small><b>${result.driftCount}<small>次</small> / ${result.nitroCount}<small>次</small></b></div>`;

  // ---------- 按钮 ----------
  const btnPrimary = (action, text, ico = 'i-arrow') => `<button class="btn btn-primary" data-action="${action}"><span>${text}</span><svg class="ico"><use href="#${ico}"/></svg></button>`;
  const btnGlass = (action, text, ico = '') => `<button class="btn btn-glass" data-action="${action}">${ico ? `<svg class="ico"><use href="#${ico}"/></svg>` : ''}<span>${text}</span></button>`;
  if (isGp && !final) {
    const next = getTrack(state.gp.order[state.gp.leg + 1]);
    els.resActions.innerHTML = btnPrimary('gp-next', `下一站：${next.name}`, 'i-arrow') + btnGlass('gp-quit', '退出大奖赛', 'i-home');
  } else if (final) {
    els.resActions.innerHTML = btnPrimary('gp-new', '再战一届', 'i-trophy') + btnGlass('back-menu', '返回主菜单', 'i-home');
  } else {
    els.resActions.innerHTML = btnPrimary('restart', '再来一局', 'i-restart') + btnGlass('change-track', '更换赛道', 'i-flag') + btnGlass('back-menu', '主菜单', 'i-home');
  }
}
function handleResultAction(action) {
  if (action === 'restart') { startCurrentRace(); return; }
  if (action === 'change-track') { state.mode = state.mode === 'time' ? 'time' : 'race'; openTrackSelect(state.mode); return; }
  if (action === 'gp-next') {
    if (!state.gp) { openTrackSelect('race'); return; }
    state.gp.leg = Math.min(state.gp.leg + 1, state.gp.order.length - 1);
    state.trackId = state.gp.order[state.gp.leg];
    startCurrentRace(); return;
  }
  if (action === 'gp-new') {
    state.trackId = 'neon'; state.mode = 'gp'; state.gp = null;
    startCurrentRace(); return;
  }
  if (action === 'gp-quit' || action === 'back-menu') { goMenu(); return; }
}

// ============================ 全局交互 ============================
function onAction(action) {
  switch (action) {
    case 'quick-race': openTrackSelect('race'); break;
    case 'gp': openTrackSelect('gp'); break;
    case 'time': openTrackSelect('time'); break;
    case 'garage': openGarage(); break;
    case 'back-menu': goMenu(); break;
    case 'start-race': startCurrentRace(); break;
    case 'garage-confirm': garageConfirm(); break;
    case 'pause': pauseRace(); break;
    case 'resume': resumeRace(); break;
    case 'restart': restartRace(); break;
    case 'quit-race': quitRace(); break;
    case 'help': openHelp(); break;
    case 'close-help': closeHelpOnly(); break;
    case 'toggle-sound': toggleSound(); break;
    case 'fullscreen': toggleFullscreen(); break;
    case 'gyro-recalibrate':
      gyro.calibrate();
      if (els.gyroLabel) { els.gyroLabel.textContent = '已重新回正'; setTimeout(() => { if (els.gyroLabel && state.gyroActive) els.gyroLabel.textContent = '体感转向已开启'; }, 1100); }
      break;
    case 'restart-from-results': startCurrentRace(); break;
    case 'gp-next': case 'gp-new': case 'gp-quit': case 'change-track': handleResultAction(action); break;
  }
}
function toggleFullscreen() {
  if (!document.fullscreenElement) {
    document.documentElement.requestFullscreen?.().catch(() => toast('当前环境不支持全屏'));
  } else {
    document.exitFullscreen?.().catch(() => {});
  }
}
function bindEvents() {
  document.addEventListener('click', (e) => {
    if (state.screen === 'race' && e.target.closest('#hud') && !e.target.closest('[data-action]')) return;
    ensureAudio();
    const actionEl = e.target.closest('[data-action]');
    if (actionEl) {
      const action = actionEl.dataset.action;
      // 必须在用户手势中同步触发 iOS 的体感权限申请
      if (['start-race', 'restart', 'gp-next', 'gp-new', 'resume'].includes(action) && gyroEligible()) gyro.requestEnable();
      if (!['start-race', 'garage-confirm', 'resume', 'toggle-sound', 'close-help', 'help', 'pause', 'restart', 'quit-race'].includes(action)) audio.play('ui');
      onAction(action); return;
    }
    const trackEl = e.target.closest('.track-card[data-track]');
    if (trackEl) { selectTrack(trackEl.dataset.track); return; }
    const charEl = e.target.closest('.roster-card[data-char]');
    if (charEl) { selectChar(charEl.dataset.char); return; }
    const diffEl = e.target.closest('#difficulty-seg button[data-diff]');
    if (diffEl) {
      state.difficulty = diffEl.dataset.diff; save.difficulty = state.difficulty; persist();
      audio.play('ui'); updateTrackSelectUI(); return;
    }
  });

  // 键盘
  const KEYMAP = { KeyW: 'up', ArrowUp: 'up', KeyS: 'down', ArrowDown: 'down', KeyA: 'left', ArrowLeft: 'left', KeyD: 'right', ArrowRight: 'right', ShiftLeft: 'drift', ShiftRight: 'drift', KeyX: 'drift' };
  window.addEventListener('keydown', (e) => {
    if (e.target && ['INPUT', 'TEXTAREA'].includes(e.target.tagName)) return;
    const code = e.code;
    if (code === 'KeyM') { ensureAudio(); toggleSound(); e.preventDefault(); return; }
    if (code === 'Escape' || code === 'KeyP') {
      if (!els.modalHelp.classList.contains('hidden')) { closeHelpOnly(); e.preventDefault(); return; }
      if (state.screen === 'race') {
        if (state.paused) resumeRace(); else pauseRace();
        e.preventDefault(); return;
      }
      if (code === 'Escape' && ['tracks', 'garage'].includes(state.screen)) { ensureAudio(); goMenu(); e.preventDefault(); }
      return;
    }
    if (state.screen !== 'race' || state.paused) return;
    if (!els.modalHelp.classList.contains('hidden')) return;
    ensureAudio();
    const act = KEYMAP[code];
    const raceState = game.state;
    if (act) {
      if (code.startsWith('Arrow') || code === 'Space') e.preventDefault();
      if (e.repeat) return;
      if (['racing', 'countdown'].includes(raceState)) game.setInput(act, true);
      return;
    }
    if (code === 'Space') {
      if (['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight'].includes(code)) e.preventDefault();
      e.preventDefault();
      if (!e.repeat) game.trigger('nitro');
      return;
    }
    if (code === 'KeyR') { if (!e.repeat) game.trigger('reset'); return; }
  });
  window.addEventListener('keyup', (e) => {
    const act = KEYMAP[e.code];
    if (act) game.setInput(act, false);
  });
  window.addEventListener('blur', clearInputs);
  document.addEventListener('visibilitychange', () => { if (document.hidden && !params.has('debug')) pauseRace(); });

  // 触屏按钮
  $$('.tbtn').forEach((btn) => {
    const key = btn.dataset.touch;
    const down = (e) => {
      e.preventDefault(); ensureAudio();
      if (state.screen !== 'race' || state.paused) return;
      btn.classList.add('pressed');
      try { btn.setPointerCapture(e.pointerId); } catch (err) { /* ignore */ }
      if (key === 'nitro') { game.trigger('nitro'); }
      else if (['left', 'right', 'down', 'drift'].includes(key)) { if (game.state === 'countdown' && key !== 'drift') { /* 自动油门负责起步 */ } game.setInput(key, true); }
    };
    const up = (e) => {
      e.preventDefault(); btn.classList.remove('pressed');
      if (['left', 'right', 'down', 'drift'].includes(key)) game.setInput(key, false);
    };
    btn.addEventListener('pointerdown', down);
    btn.addEventListener('pointerup', up);
    btn.addEventListener('pointercancel', up);
    btn.addEventListener('lostpointercapture', up);
    btn.addEventListener('contextmenu', (e) => e.preventDefault());
  });
  $('#btn-sound').addEventListener('click', () => {});
  document.addEventListener('contextmenu', (e) => { if (state.screen === 'race') e.preventDefault(); });

  // 旋转 / 尺寸变化
  let resizeTimer = 0;
  const doResize = () => { game.resize(); checkRotateHint(); };
  window.addEventListener('resize', () => { clearTimeout(resizeTimer); resizeTimer = setTimeout(doResize, 80); });
  window.addEventListener('orientationchange', () => setTimeout(doResize, 200));
  $('#btn-rotate-continue').addEventListener('click', () => { state.rotateDismissed = true; els.rotateHint.classList.add('hidden'); });
  document.addEventListener('fullscreenchange', () => setTimeout(doResize, 120));
}

function checkRotateHint() {
  const need = state.touchMode && window.innerHeight > window.innerWidth && window.innerWidth <= 900 && state.screen !== 'loading' && !state.rotateDismissed && state.screen !== 'results';
  els.rotateHint.classList.toggle('hidden', !need);
}

// ============================ 初始化 ============================
function detectTouch() {
  const p = params.get('touch');
  if (p === '1') return true;
  if (p === '0') return false;
  return window.matchMedia('(pointer: coarse)').matches && (navigator.maxTouchPoints > 0 || 'ontouchstart' in window);
}
function init() {
  state.touchMode = detectTouch();
  document.body.classList.toggle('touch-mode', state.touchMode);
  if (gyroEligible()) gyro.enableAuto();
  if (!document.documentElement.requestFullscreen) els.fullBtn.classList.add('hidden');
  buildTrackCards();
  buildRoster();
  syncMutedUI();
  updateMenuDriver();
  updateMenuFeatured();
  bindEvents();
  // 初始场景（优先霓虹环城）
  state.trackId = 'neon';
  game.startAttract(state.trackId, state.charId);
  game.resize();
  showScreen('menu');
  checkRotateHint();
  // 加载层淡出
  requestAnimationFrame(() => {
    setTimeout(() => { els.loading.classList.add('done'); }, 380);
  });
  // 调试 / 自动化入口
  window.__starsugar = {
    game, audio, gyro, state, save, GAME, startCurrentRace,
    startRace: (opts = {}) => {
      if (opts.trackId) state.trackId = opts.trackId;
      if (opts.mode) state.mode = opts.mode;
      if (opts.charId) { state.charId = opts.charId; save.charId = opts.charId; }
      if (opts.difficulty) { state.difficulty = opts.difficulty; save.difficulty = opts.difficulty; }
      closeModals(); state.paused = false; clearInputs();
      state.ui.hudCache = {}; state.ui.gaugeAcc = 1;
      els.hudMinimapName.textContent = getTrack(state.trackId).name;
      els.banner.classList.remove('show'); els.nitroWrap.className = 'nitro-wrap'; els.driftChip.className = 'drift-chip';
      if (opts.mode === 'gp') { state.gp = { order: gpOrderFrom(state.trackId), leg: 0, points: Object.fromEntries(CHARACTERS.map((c) => [c.id, 0])), lastLegPoints: {} }; }
      if (gyro.active) gyro.calibrate();
      showScreen('race');
      game.startRace({
        trackId: state.trackId, mode: state.mode, charId: state.charId, difficulty: state.difficulty,
        laps: opts.laps || (state.mode === 'gp' ? GAME.GP_LAPS : GAME.LAPS),
        aiCount: state.mode === 'time' ? 0 : 5, autopilot: !!opts.autopilot, autoThrottleTouch: state.touchMode,
      });
      audio.setMusic(getTrack(state.trackId).music);
    },
    showScreen, updateMenuDriver, updateMenuFeatured, openTrackSelect, openGarage, goMenu,
  };
  // 若带调试参数：?race=neon&autopilot=1&laps=1 可直接进入测试
  if (params.get('race')) {
    state.trackId = TRACK_IDS.includes(params.get('race')) ? params.get('race') : 'neon';
    state.mode = params.get('mode') || 'race';
    if (state.mode === 'gp') state.gp = null;
    els.loading.classList.add('done');
    window.__starsugar.startRace({ trackId: state.trackId, mode: state.mode, laps: params.get('laps') ? Number(params.get('laps')) : undefined, autopilot: params.get('autopilot') === '1', charId: params.get('char') || undefined, difficulty: params.get('diff') || undefined });
  }
}

init();
