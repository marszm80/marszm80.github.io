// 星糖飞车 · 静态自检脚本（node scripts/check.mjs）
// 校验赛道数据、角色配置、资源引用与页面关键节点，方便改完代码后快速回归。
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { CHARACTERS, PLAYABLE_CHARS, THEMES, THEME_ORDER, DIFFICULTIES, GP_POINTS, SCENERY } from '../js/config.js';
import { TRACK_IDS, getTrack } from '../js/tracks.js';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
let failures = 0;
function ok(cond, msg) {
  if (cond) console.log('  ✓ ' + msg);
  else { console.error('  ✗ ' + msg); failures++; }
}

console.log('\n[1/5] 角色配置');
ok(PLAYABLE_CHARS.length === 4, '4 位可选车手');
ok(CHARACTERS.length === 6, '共 6 位车手（含 2 位对手）');
for (const c of CHARACTERS) {
  ok(!!(c.id && c.name && c.skillName && c.skillDesc && c.mods && c.stats), `${c.name}：字段完整`);
  ok(['speed', 'accel', 'corner', 'drift'].every((k) => c.stats[k] >= 1 && c.stats[k] <= 5), `${c.name}：属性范围 1-5`);
}

console.log('\n[2/5] 赛道数据');
ok(TRACK_IDS.length === 4, '4 条主题赛道');
ok(THEME_ORDER.every((id) => THEMES[id]), '4 套主题配置');
for (const id of TRACK_IDS) {
  const t = getTrack(id);
  const segs = t.segments;
  const coins = segs.reduce((a, s) => a + s.coins.length, 0);
  ok(segs.length > 1800 && t.length === segs.length * 200, `${t.name}：${segs.length} 段 / 单圈约 ${t.lapSeconds} 秒`);
  ok(segs.every((s) => Number.isFinite(s.curve) && Number.isFinite(s.y1) && Number.isFinite(s.y2)), `${t.name}：路面数据无 NaN`);
  ok(Math.abs(segs[segs.length - 1].y2) < 1e-6, `${t.name}：坡度闭环`);
  ok(t.pads.length >= 4, `${t.name}：${t.pads.length} 条加速带`);
  ok(coins >= 60, `${t.name}：${coins} 个星糖拾取物（含 ${t.starTotal} 颗大星）`);
  ok(t.minimap.full.length === segs.length && t.minimap.path.startsWith('M'), `${t.name}：迷你地图路径已生成`);
  ok(t.minimap.full.every((p) => p.x >= 0 && p.x <= 100 && p.y >= 0 && p.y <= 100), `${t.name}：迷你地图落在画布内`);
  ok(t.driftBonus > 0, `${t.name}：漂移集气系数 ${t.driftBonus}`);
  ok(SCENERY[t.theme]?.length >= 6, `${t.name}：场景道具表 ${SCENERY[t.theme]?.length} 种`);
  ok(segs[1].props.some((p) => p.name === 'gantry'), `${t.name}：起终点龙门架`);
  const padSegs = segs.filter((s) => s.pad >= 0).length;
  ok(padSegs >= 40, `${t.name}：加速带占用路段 ${padSegs}`);
}

console.log('\n[3/5] 模式与积分');
ok(DIFFICULTIES.easy.aiSkill < DIFFICULTIES.normal.aiSkill && DIFFICULTIES.normal.aiSkill < DIFFICULTIES.hard.aiSkill, '三档难度递增');
ok(GP_POINTS.join(',') === '10,7,5,3,2,1', '大奖赛积分 10/7/5/3/2/1');

console.log('\n[4/5] 页面与资源引用');
const html = fs.readFileSync(path.join(root, 'index.html'), 'utf8');
const css = fs.readFileSync(path.join(root, 'css/style.css'), 'utf8');
const main = fs.readFileSync(path.join(root, 'js/main.js'), 'utf8');
ok(html.includes('js/main.js') && html.includes('css/style.css'), 'index.html 引用入口脚本与样式');
for (const m of html.matchAll(/(?:src|href)="(?!data:|#|https?:\/\/)([^"]+)"/g)) {
  ok(fs.existsSync(path.join(root, m[1])), `资源存在：${m[1]}`);
}
for (const f of ['js/config.js', 'js/tracks.js', 'js/art.js', 'js/chibi.js', 'js/renderer.js', 'js/engine.js', 'js/audio.js', 'js/main.js']) {
  ok(fs.existsSync(path.join(root, f)), `模块存在：${f}`);
}
ok(!/url\(\s*['"]?https?:/i.test(css), 'CSS 无外部图片/字体依赖');
ok(!/(?:src|href)=["']https?:\/\//i.test(html), 'HTML 无外部 CDN 依赖（离线可玩）');
const ids = [...main.matchAll(/\$\('#([a-zA-Z0-9_-]+)'\)/g)].map((m) => m[1]);
const missing = [...new Set(ids)].filter((id) => !html.includes(`id="${id}"`));
ok(missing.length === 0, `main.js 中引用的 ${new Set(ids).size} 个 DOM id 均存在${missing.length ? '（缺失：' + missing.join(', ') + '）' : ''}`);

console.log('\n[5/5] 玩法文案一致性');
ok(html.includes('完美起步') && html.includes('漂移集气') && html.includes('氮气'), '车手手册覆盖核心玩法');
ok(main.includes("mode === 'gp'") && main.includes("mode === 'time'") && main.includes("'race'"), '三种模式均已实现');
ok(fs.existsSync(path.join(root, '.nojekyll')), '.nojekyll 已就位（GitHub Pages 直接静态托管）');

console.log(failures === 0 ? '\n全部检查通过 🎉\n' : `\n有 ${failures} 项检查未通过\n`);
process.exit(failures === 0 ? 0 : 1);
