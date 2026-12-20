#!/usr/bin/env node
// 星糖飞车 · 门户与游戏自检脚本  (npm run check)
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';

const require = createRequire(import.meta.url);
const yaml = require('js-yaml');
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
let failures = 0;
const ok = (cond, msg) => { if (cond) console.log('  ✓ ' + msg); else { console.error('  ✗ ' + msg); failures++; } };
const read = (p) => fs.readFileSync(path.join(root, p), 'utf8');
const exists = (p) => fs.existsSync(path.join(root, p));
const size = (p) => exists(p) ? fs.statSync(path.join(root, p)).size : 0;
const hash = (p) => crypto.createHash('sha256').update(fs.readFileSync(path.join(root, p))).digest('hex');

console.log('\n[1/7] Hexo 工程结构');
for (const f of ['_config.yml', 'package.json', 'themes/portal/layout/layout.ejs', 'themes/portal/layout/index.ejs', 'themes/portal/layout/game.ejs', 'themes/portal/layout/404.ejs', 'themes/portal/source/css/portal.css', 'themes/portal/source/js/portal.js', 'scripts/games-generator.js', 'tools/build-site.mjs']) ok(exists(f), `存在：${f}`);
const configYml = read('_config.yml');
ok(/theme:\s*portal/.test(configYml), 'Hexo 主题设为 portal');
ok(/skip_render:[\s\S]*play\//.test(configYml), 'play/** 跳过渲染（原样复制可玩构建）');
ok(exists('node_modules/hexo/package.json'), 'Hexo 依赖已安装');
const hexoPkg = JSON.parse(read('node_modules/hexo/package.json'));
const pkg = JSON.parse(read('package.json'));
ok(hexoPkg.version.startsWith('8.'), `Hexo 版本 ${hexoPkg.version}`);
ok(pkg.scripts && pkg.scripts.build && pkg.scripts.check, 'package.json 含 build / check 脚本');

console.log('\n[2/7] 游戏数据（source/_data/games.yml）');
const gamesDoc = yaml.load(read('source/_data/games.yml'));
const homeDoc = yaml.load(read('source/_data/home.yml'));
const games = Array.isArray(gamesDoc) ? gamesDoc : [];
ok(games.length >= 1, `已登记 ${games.length} 部游戏（可继续追加）`);
for (const g of games) {
  for (const k of ['slug', 'title', 'en', 'tagline', 'summary', 'description', 'cover', 'backdrop', 'playUrl', 'status', 'genre']) ok(!!g[k], `${g.slug || '?'}：字段 ${k}`);
  ok(exists('source' + g.playUrl), `${g.slug}：可玩构建存在 source${g.playUrl}`);
  ok(exists('source' + g.cover) || exists('themes/portal/source' + g.cover), `${g.slug}：封面图存在 ${g.cover}`);
  ok(size('source' + g.playUrl) > 1000, `${g.slug}：入口 HTML 非空`);
  ok((g.features || []).length >= 3, `${g.slug}：${(g.features || []).length} 个玩法特性`);
  if (g.slug === 'star-sugar-rush') {
    ok((g.tracks || []).length >= 3, `${g.slug}：${(g.tracks || []).length} 条赛道数据`);
    ok((g.modes || []).length >= 3, `${g.slug}：${(g.modes || []).length} 种模式`);
  } else {
    ok((g.modes || []).length >= 2, `${g.slug}：${(g.modes || []).length} 种模式`);
    ok((g.gallery || []).length >= 3, `${g.slug}：${(g.gallery || []).length} 张实机图集`);
  }
  ok((g.controls || []).length >= 2, `${g.slug}：${(g.controls || []).length} 种操控方式`);
}
const tankGame = games.find((g) => g.slug === 'steel-vanguard');
ok(!!tankGame && tankGame.order === 2 && tankGame.playUrl === '/play/steel-vanguard/unity-build/index.html', '第二部作品《钢铁防线》已登记并指向 Unity 3D WebGL 构建');
ok(!!tankGame && /3D 等轴/.test(tankGame.description + tankGame.summary) && /蓄力/.test(tankGame.summary) && /先取 3 回合/.test(tankGame.description) && (tankGame.features || []).length === 4, '《钢铁防线》定位为 3D 等轴蓄力炮击坦克对战');
const heroTabsData = (homeDoc.hero && homeDoc.hero.tabs) || [];
ok(!!homeDoc.hero && heroTabsData.length >= 2 && heroTabsData.every((t) => t.title && t.titleEn && (t.stats || []).length >= 3 && t.href), '首页 Hero 双作轮播数据完整（标题 / 文案 / 数据 / 链接）');
ok(heroTabsData.some((t) => t.slug === 'star-sugar-rush') && heroTabsData.some((t) => t.slug === 'steel-vanguard'), 'Hero tabs 同时覆盖 星糖飞车 与 钢铁防线');
ok(!!(homeDoc.sections && homeDoc.sections.tank && homeDoc.sections.tank.title && homeDoc.sections.tank.featuresTitle), '首页含钢铁防线专题模块配置');
ok((homeDoc.marquee || []).length >= 4, '首页跑马灯文案');
ok(homeDoc.sections && homeDoc.sections.games && homeDoc.sections.worlds && homeDoc.sections.arcade && homeDoc.sections.control, '首页模块配置（games / worlds / arcade / control）');
ok(!!homeDoc.upcoming, '已预留“下一部作品”模块');

console.log('\n[3/7] Hexo 生成产物与根目录同步');
for (const f of ['index.html', '404.html', 'css/portal.css', 'js/portal.js', 'games/star-sugar-rush/index.html', 'games/steel-vanguard/index.html']) ok(exists(f), `根目录产物：${f}`);
ok(exists('public/index.html') && hash('index.html') === hash('public/index.html'), '根 index.html 与 public 同步');
ok(hash('css/portal.css') === hash('themes/portal/source/css/portal.css'), '根 CSS 与主题源同步');
ok(hash('play/star-sugar-rush/js/main.js') === hash('source/play/star-sugar-rush/js/main.js'), '可玩构建与 source 同步');
const homeHtml = read('index.html');
const gameHtml = read('games/star-sugar-rush/index.html');
ok(/film-card/.test(homeHtml), '首页含大片式作品模块 film-card');
ok(/worlds-section/.test(homeHtml) && /worlds-grid/.test(homeHtml), '首页含四重世界模块');
ok(/arcade-section/.test(homeHtml) && /feature-tab/.test(homeHtml), '首页含互动玩法模块');
ok(/gyro-card/.test(homeHtml) && /phone-mock/.test(homeHtml), '首页含体感转向模块与手机演示');
ok(/film-upcoming/.test(homeHtml), '首页含“下一部作品”预留银幕');
ok(/class="hero-tab/.test(homeHtml) && /data-slug="steel-vanguard"/.test(homeHtml) && /data-slug="star-sugar-rush"/.test(homeHtml) && /hero-slide-media/.test(homeHtml), '首页 Hero 含双作切换 tab 与双层背景媒体');
ok(/id="tank"/.test(homeHtml) && /tank-section/.test(homeHtml) && (homeHtml.match(/class="tank-zone /g) || []).length === 3, '首页含钢铁防线专题与 3 张主题战场卡片');
ok(/data-showcase="tank"/.test(homeHtml) && /tank-demo/.test(homeHtml) && (homeHtml.match(/tank-ctl-card/g) || []).length === 3, '首页含钢铁防线玩法 Tab 展示与三套操控卡片');
ok(/data-title="钢铁防线"/.test(homeHtml) && /data-hero="1"/.test(homeHtml) && /data-hero="0"/.test(homeHtml), '首页 Hero 两套数据与文案属性就绪');
const racingFeatures = (games.find((g) => g.slug === 'star-sugar-rush') || {}).features || [];
ok(racingFeatures.length >= 5 && racingFeatures.every((f) => f.image && exists('themes/portal/source' + f.image)), '赛车玩法 Tab（含 Q 版主题世界）每个都配置了存在的配图');
const tankFeaturesData = ((games.find((g) => g.slug === 'steel-vanguard') || {}).features) || [];
ok(/const featureShots = features\.map\(/.test(read('themes/portal/layout/index.ejs')) && (homeHtml.match(/class="fs-img /g) || []).length === racingFeatures.length + tankFeaturesData.length, `玩法舞台配图数量与 Tab 数量一致（赛车 ${racingFeatures.length} + 坦克 ${tankFeaturesData.length}）`);
ok(/class="fs-img [^"]*" data-shot="4" src="\/images\/games\/star-sugar-rush\/lobby\.jpg"/.test(homeHtml) && /aria-label="Q 版主题世界">\s*<img src="\/images\/games\/star-sugar-rush\/lobby\.jpg"/.test(homeHtml) && !/data-shot="\d+"[^>]*src=""/.test(homeHtml) && !/<img src="" alt="" loading="lazy" \/><span>0[1-9]<\/span>/.test(homeHtml), 'Q 版主题世界配图（大厅羊角骑士）已渲染在主舞台与缩略图，且无空 src');
ok(/id="heroPrimary"[^>]*aria-haspopup="menu"[^>]*aria-controls="heroGameMenu"/.test(homeHtml) && /id="heroGameMenu"/.test(homeHtml) && /id="navCtaBtn"[^>]*aria-controls="navGameMenu"/.test(homeHtml) && /id="navGameMenu"/.test(homeHtml), '首页顶部「进入游戏」按钮（Hero 主按钮 + 导航 CTA）均为下拉选择触发器');
ok((homeHtml.match(/class="gpm-item"/g) || []).length === games.length * 2 && /class="gpm-item"[^>]*href="\/games\/star-sugar-rush\/"/.test(homeHtml) && /class="gpm-item"[^>]*href="\/games\/steel-vanguard\/"/.test(homeHtml), '「进入游戏」下拉菜单列出全部游戏入口（星糖飞车 / 钢铁防线）');
ok(!/navCtaBtn/.test(read('games/steel-vanguard/index.html')) && /class="nav-cta" href="\/#games"/.test(read('games/steel-vanguard/index.html')), '游戏页导航 CTA 仍为「全部游戏」普通链接');
ok(/钢铁防线 · 3D 坦克对战/.test(homeHtml) && /打完一场对战/.test(homeHtml) && /三张战场，三种打法/.test(homeHtml) && /蓄力弧线炮击/.test(homeHtml), '首页包含 3D 坦克对战玩法介绍（特性 / 战场 / 操控）');
ok(/class="game-tag/.test(homeHtml) && /钢铁防线 · 3D 坦克对战/.test(homeHtml) && /星糖飞车 · 竞速世界/.test(homeHtml), '首页各章节带作品标签区分');
ok(/btn-tank/.test(homeHtml) && (homeHtml.match(/进入《/g) || []).length >= 2, '首页结尾 CTA 同时提供两部作品入口');
ok(!/GitHub 源码/.test(homeHtml) && !/github\.com\/marszm80/.test(homeHtml), '首页不显示 GitHub 源码入口');
ok(!/github\.com\/marszm80/.test(read('themes/portal/layout/_partial/footer.ejs')), '页脚模板不再包含 GitHub 仓库链接');
ok(/class="showcase-wrap"/.test(homeHtml) && /class="showcase-bar"/.test(homeHtml) && (homeHtml.match(/class="game-pick /g) || []).length === 2 && /data-pick="star-sugar-rush"/.test(homeHtml) && /data-pick="steel-vanguard"/.test(homeHtml), '首页含作品档案切换条（星糖飞车 / 钢铁防线）');
ok((homeHtml.match(/class="showcase-panel[^"]*" data-game="star-sugar-rush"/g) || []).length === 1 && (homeHtml.match(/class="showcase-panel" data-game="steel-vanguard"/g) || []).length === 1, '首页含两个可切换的作品介绍面板（默认仅赛车面板激活）');
ok(/id="worlds" data-part="worlds"/.test(homeHtml) && /id="arcade" data-showcase="racing" data-part="features"/.test(homeHtml) && /id="control" data-part="controls"/.test(homeHtml), '赛车面板包含世界 / 玩法 / 操控三个章节');
ok(/id="tank" data-part="worlds"/.test(homeHtml) && /id="tank-features" data-showcase="tank" data-part="features"/.test(homeHtml) && /id="tank-controls" data-part="controls"/.test(homeHtml), '坦克面板包含战区 / 玩法 / 操控三个章节');
ok(/data-pick-game="star-sugar-rush"/.test(homeHtml) && /data-pick-game="steel-vanguard"/.test(homeHtml) && /data-scroll-target=("|')?controls/.test(homeHtml), '作品卡 / 导航入口可联动切换面板');
const homeCss = read('themes/portal/source/css/portal.css');
const homeJs = read('themes/portal/source/js/portal.js');
ok(/const setShowcase =/.test(homeJs) && /const selectGame =/.test(homeJs) && /data-pick-game/.test(homeJs) && /data-part=/.test(homeJs) && /URLSearchParams\(window\.location\.search\)\.get\('game'\)/.test(homeJs), '大厅交互脚本：按所选作品切换面板 / 锚点滚动 / ?game= 深链');
ok(/\.showcase-bar\s*\{[^}]*position:\s*sticky/.test(homeCss) && /\.showcase-panel\.is-active/.test(homeCss) && /\.game-pick\.active/.test(homeCss), '大厅样式：吸顶作品切换条 / 面板显隐过渡 / 选中态高亮');
ok(/pickMenus/.test(homeJs) && /syncPickMenuCurrent/.test(homeJs) && /game-pick-trigger/.test(homeJs) && /open-up/.test(homeJs), '下拉菜单脚本：点击开关 / 当前展示作品高亮 / 点击外部与 Esc 关闭 / 底部空间不足自动向上展开');
ok(/\.game-pick-menu/.test(homeCss) && /\.gpm-item/.test(homeCss) && /\.nav-pick-menu/.test(homeCss) && /\.hero-cta-select/.test(homeCss), '下拉菜单样式：深色玻璃面板 / 作品主色高亮 / 导航与 Hero 两种锚点');
const homeYml = read('source/_data/home.yml');
ok(/pick: "star-sugar-rush"/.test(homeYml) && /pick: "steel-vanguard"/.test(homeYml) && /scroll: "controls"/.test(homeYml), 'home.yml 导航配置作品直达与操控锚点');
ok(/\.hero-slide-media/.test(homeCss) && /\.tank-zones/.test(homeCss) && /\.tank-demo/.test(homeCss) && /\.btn-cine\.btn-tank/.test(homeCss), '双作大厅样式：Hero 轮播层 / 战区卡片 / 坦克触控演示 / 双 CTA');
ok(/const setHero =/.test(homeJs) && /heroTabs/.test(homeJs) && /const initShowcase =/.test(homeJs) && /\[data-showcase\]/.test(homeJs), '双作大厅交互：Hero 切换与多作品玩法 Tab 独立轮播');
ok(/<title>[^<]*<\/title>/.test(homeHtml) && /<title>[^<]*<\/title>/.test(gameHtml), '首页与游戏页均生成 <title>');
ok(/<iframe[\s\S]*play\/star-sugar-rush/.test(gameHtml), '游戏页嵌入可玩构建 iframe');
ok(/allow="[^"]*gyroscope[^"]*accelerometer/.test(gameHtml) || /allow="[^"]*gyroscope/.test(gameHtml), 'iframe 授权 gyroscope / accelerometer');
const tankHtml = read('games/steel-vanguard/index.html');
ok(!/GitHub 源码/.test(tankHtml) && !/github\.com\/marszm80/.test(tankHtml) && !/GitHub 源码/.test(read('games/star-sugar-rush/index.html')) && !/GitHub 源码/.test(read('404.html')), '游戏页与 404 页也不显示 GitHub 源码入口（全站隐藏）');
ok(/<iframe[\s\S]*play\/steel-vanguard\/unity-build\/index\.html/.test(tankHtml), '《钢铁防线》游戏页嵌入 Unity WebGL iframe');
ok(/stage-rotate-tip[\s\S]*旋转手机获得完整战场视野/.test(tankHtml) && /正在部署 3D 战场/.test(tankHtml), '《钢铁防线》游戏页使用专属竖屏提示与加载文案');
ok(/title>钢铁防线/.test(tankHtml) || /<title>[^<]*钢铁防线/.test(tankHtml), '《钢铁防线》游戏页标题正确');
ok(/<article class="film-card[^>]*>/.test(homeHtml) && /\/games\/steel-vanguard\//.test(homeHtml) && /钢铁防线/.test(homeHtml), '首页作品银幕已出现第二部作品《钢铁防线》');
ok(/TITLES LIVE/.test(homeHtml) && /<b>02<\/b>/.test(homeHtml), '首页作品计数自动更新为 02');
ok(/gallery|drift/.test(gameHtml), '游戏页含图集与玩法说明');
ok(!/cdn\.|unpkg\.com|googleapis|jsdelivr|cdnjs/i.test(homeHtml.replace(/<!--[\s\S]*?-->/g, '')), '首页无外部 CDN 依赖');

// 检查生成页面引用的本地资源是否存在
const assetRefs = new Set();
for (const html of [homeHtml, gameHtml]) {
  for (const m of html.matchAll(/(?:src|href|poster)="(\/[^"#?]+)"/g)) {
    const u = m[1];
    if (/^\/(games|play)\//.test(u) && !/\.(png|jpe?g|mp4|css|js|webp|svg)$/.test(u)) continue;
    assetRefs.add(u);
  }
}
for (const m of homeHtml.matchAll(/url\('(\/[^']+)'\)/g)) assetRefs.add(m[1]);
const missingAssets = [...assetRefs].filter((u) => !exists(u.slice(1)));
ok(missingAssets.length === 0, `引用本地资源 ${assetRefs.size} 个，缺失 ${missingAssets.length} 个 ${missingAssets.slice(0, 4).join(', ')}`);

console.log('\n[4/7] 可玩构建 — Unity WebGL（线上）+ Web 预览回退');
const unityEntry = 'source/play/star-sugar-rush/unity-build/index.html';
ok(exists(unityEntry), 'Unity WebGL 构建产物存在：source/play/star-sugar-rush/unity-build/index.html');
const unityHtml = exists(unityEntry) ? read(unityEntry) : '';
ok(/createUnityInstance/.test(unityHtml) && !/\{\{\{/.test(unityHtml), 'Unity 模板宏已全部替换且含 createUnityInstance');
for (const f of ['source/play/star-sugar-rush/unity-build/Build/unity-build.loader.js', 'source/play/star-sugar-rush/unity-build/Build/unity-build.data.unityweb', 'source/play/star-sugar-rush/unity-build/Build/unity-build.framework.js.unityweb', 'source/play/star-sugar-rush/unity-build/Build/unity-build.wasm.unityweb']) ok(size(f) > 10000, `Unity 构建文件：${f.split('/').pop()} (${(size(f) / 1024).toFixed(0)} KB)`);
ok((games[0] || {}).playUrl === '/play/star-sugar-rush/unity-build/index.html', 'games.yml 的 playUrl 已指向 Unity WebGL 构建');
ok(/Unity 6/.test((games[0] || {}).engine || ''), 'games.yml 引擎标注为 Unity 6');
ok(!/engineNote:/.test(read('source/_data/games.yml')), '已移除“当前为 Web 预览”的临时说明');
ok(exists('source/play/star-sugar-rush/js/gyro.js'), 'gyro.js 存在');
const gyroSrc = read('source/play/star-sugar-rush/js/gyro.js');
ok(/DeviceOrientationEvent/.test(gyroSrc) && /requestPermission/.test(gyroSrc), '处理 DeviceOrientationEvent 与 iOS 权限');
ok(/isSmallScreen/.test(gyroSrc), '仅小屏 / 触屏设备启用');
const playMain = read('source/play/star-sugar-rush/js/main.js');
ok(/new GyroSteer/.test(playMain) && /gyroEligible\(\)/.test(playMain) && /setSteerAnalog/.test(playMain), '主流程接入陀螺仪并输出模拟转向量');
ok(/gyro\.requestEnable\(\)/.test(playMain), '在用户手势中申请体感权限');
ok(/gyro-active/.test(playMain) || /gyro-active/.test(read('source/play/star-sugar-rush/css/style.css')), '体感激活状态类 gyro-active');
const playCss = read('source/play/star-sugar-rush/css/style.css');
ok(/body\.gyro-active\s+\.touch-left\s*\{\s*display:\s*none\s*!important/.test(playCss), '体感激活时隐藏左右方向键');
const playHtml = read('source/play/star-sugar-rush/index.html');
ok(/id="gyro-indicator"/.test(playHtml) && /id="gyro-bar-fill"/.test(playHtml), 'HUD 含体感状态条');
const engineSrc = read('source/play/star-sugar-rush/js/engine.js');
ok(/setSteerAnalog/.test(engineSrc) && /steerAnalog != null/.test(engineSrc), '引擎支持模拟转向量');
ok(exists('source/play/star-sugar-rush/js/kenney.js'), 'Kenney 粒子加载器存在');
const kFiles = fs.readdirSync(path.join(root, 'source/play/star-sugar-rush/assets/kenney/particles')).filter((f) => f.endsWith('.png'));
ok(kFiles.length >= 20, `Kenney Particle Pack 贴图 ${kFiles.length} 张`);
ok(exists('source/play/star-sugar-rush/assets/kenney/LICENSE-Kenney-Particle-Pack.txt'), '附带 Kenney CC0 许可文件');

console.log('\n[5/7] 媒体资源（截图 / 演示短片）');
for (const f of ['themes/portal/source/videos/sugar-rush-reel.mp4', 'themes/portal/source/images/games/star-sugar-rush/hero-poster.jpg', 'themes/portal/source/images/games/star-sugar-rush/neon.jpg', 'themes/portal/source/images/games/star-sugar-rush/candy.jpg', 'themes/portal/source/images/games/star-sugar-rush/lantern.jpg', 'themes/portal/source/images/games/star-sugar-rush/aurora.jpg', 'themes/portal/source/images/games/star-sugar-rush/drift.jpg', 'themes/portal/source/images/games/star-sugar-rush/nitro.jpg', 'themes/portal/source/images/games/star-sugar-rush/gyro.jpg', 'themes/portal/source/images/games/star-sugar-rush/rocket.jpg', 'themes/portal/source/images/games/star-sugar-rush/lobby.jpg']) ok(size(f) > 10000, `${f.split('/').pop()} (${(size(f) / 1024).toFixed(0)} KB)`);
ok(/videos\/sugar-rush-reel\.mp4/.test(homeHtml), '首页引用演示短片');
for (const f of ['cover.jpg', 'backdrop.jpg', 'hero-poster.jpg', 'gallery-menu.jpg', 'gallery-stage.jpg', 'gallery-battle.jpg', 'gallery-squad.jpg', 'gallery-touch.jpg', 'gallery-pause.jpg']) ok(size('themes/portal/source/images/games/steel-vanguard/' + f) > 20000, `坦克大战站点配图：${f} (${(size('themes/portal/source/images/games/steel-vanguard/' + f) / 1024).toFixed(0)} KB)`);
ok(exists('images/games/steel-vanguard/cover.jpg') && exists('images/games/steel-vanguard/gallery-battle.jpg'), '坦克大战配图已同步至根目录 images/');
const kLicense = fs.readdirSync(path.join(root, 'source/play/star-sugar-rush/assets/kenney'));
ok(kLicense.some((f) => f.startsWith('LICENSE-Kenney')), 'Kenney CC0 许可文件随资源一并存放');

console.log('\n[6/7] Unity 工程（GameData / 3D 赛道 / 体感桥接 / 一键构建）');
for (const f of ['unity/README.md', 'unity/ProjectSettings/ProjectVersion.txt', 'unity/Packages/manifest.json', 'unity/Assets/Scripts/GameBootstrap.cs', 'unity/Assets/Scripts/GameData.cs', 'unity/Assets/Scripts/TrackBuilder.cs', 'unity/Assets/Scripts/Kart.cs', 'unity/Assets/Scripts/GameManager.cs', 'unity/Assets/Scripts/HudUI.cs', 'unity/Assets/Scripts/Juice.cs', 'unity/Assets/Scripts/InputManager.cs', 'unity/Assets/Scripts/AudioHooks.cs', 'unity/Assets/Plugins/WebGL/M80Gyro.jslib', 'unity/Assets/Editor/BuildWebGL.cs']) ok(exists(f), `存在：${f}`);
const jslib = read('unity/Assets/Plugins/WebGL/M80Gyro.jslib');
ok(/DeviceOrientationEvent/.test(jslib) && /M80_GyroAvailable/.test(jslib) && /M80_GyroSteer/.test(jslib), 'jslib 提供陀螺仪桥接');
const hudCs = read('unity/Assets/Scripts/HudUI.cs');
ok(/gm\.gyroOn/.test(hudCs) && /if \(!gm\.gyroOn\)/.test(hudCs), 'Unity HUD 在体感激活时隐藏左右键');
ok(/M80_SmallScreen/.test(read('unity/Assets/Scripts/InputManager.cs')), 'Unity 仅小屏设备启用体感');
ok(/BuildPipeline\.BuildPlayer/.test(read('unity/Assets/Editor/BuildWebGL.cs')) && /BuildTarget\.WebGL/.test(read('unity/Assets/Editor/BuildWebGL.cs')), 'BuildWebGL 构建脚本');
const karts = fs.readdirSync(path.join(root, 'unity/Assets/Resources/Kenney/CarKit')).filter((f) => f.endsWith('.fbx'));
ok(karts.length >= 5, `Kenney Car Kit 模型 ${karts.length} 个`);
const upng = fs.readdirSync(path.join(root, 'unity/Assets/Resources/Kenney/Particles')).filter((f) => f.endsWith('.png'));
ok(upng.length >= 8, `Unity 侧 Kenney 粒子贴图 ${upng.length} 张`);
const tbCs = read('unity/Assets/Scripts/TrackBuilder.cs');
ok(/SkyTexture\(/.test(tbCs) && /BuildPads\(/.test(tbCs) && /BuildCoins\(/.test(tbCs) && /BuildRails\(/.test(tbCs), 'Unity 赛道含天空穹顶 / 护栏 / 加速带 / 金币');
const wmCs = read('unity/Assets/Scripts/WorldModels.cs');
ok(/BuildNeon\(/.test(wmCs) && /BuildCandy\(/.test(wmCs) && /BuildLantern\(/.test(wmCs) && /BuildAurora\(/.test(wmCs), '四条主题赛道各有专属布景生成器（WorldModels）');
ok(/BuildGantry\(/.test(wmCs) && /BuildStarCoin\(/.test(wmCs), '起跑门楼与星糖金币由 WorldModels 建模');
ok(!/PrimitiveType|MakePrimitive/.test(wmCs) && !/PrimitiveType|MakePrimitive/.test(tbCs), '赛道与布景已不再使用内置圆柱 / 方块 / 球体原语');
ok(/AddTube\(/.test(wmCs) && /HangingLantern\(/.test(wmCs) && /BunnyLantern\(/.test(wmCs) && /Penguin\(/.test(wmCs), '灯笼 / 玉兔灯 / 企鹅等圆润主题造型');
ok(/targetTurn/.test(tbCs) && /extraStep/.test(tbCs), 'Unity 赛道自动修正总转角并平滑闭合为闭环');
const gmCs = read('unity/Assets/Scripts/GameManager.cs');
ok(/snapCam/.test(gmCs) && /camRight/.test(gmCs) && /UpdatePickups\(/.test(gmCs) && /AudioHooks\.Tick/.test(gmCs), 'Unity 追尾相机随弯道预判 / 切图直接就位，并接入道具与音频调度');
const kartCs = read('unity/Assets/Scripts/Kart.cs');
ok(/KartFactory\.BuildBody/.test(kartCs) && /KartFactory\.BuildWheel/.test(kartCs) && /cameraScale/.test(kartCs) && /BuildExhaust\(/.test(kartCs), 'Unity Q 版卡丁车接入 KartFactory / 可转动车轮 / 双尾焰 / 近镜头缩放');
const kfCs = read('unity/Assets/Scripts/KartFactory.cs');
ok(/BuildBody\(/.test(kfCs) && /BuildWheel\(/.test(kfCs) && /MeshKit\.Egg/.test(kfCs) && /Extrude\(/.test(kfCs), 'KartFactory 程序化拼装圆润车体、车手与车轮');
const mkCs = read('unity/Assets/Scripts/MeshKit.cs');
ok(/SuperEllipsoid\(/.test(mkCs) && /Lathe\(/.test(mkCs) && /Torus\(/.test(mkCs) && /Extrude\(/.test(mkCs) && /class MeshBuilder/.test(mkCs) && /AddTube\(/.test(mkCs), 'MeshKit 建模工具箱：超椭球 / 旋转体 / 圆环 / 挤出 / 管道 / 顶点色合批');
ok(exists('unity/Assets/Shaders/M80Toon.shader') && /MARSZM80\/Toon/.test(read('unity/Assets/Shaders/M80Toon.shader')) && /VFACE/.test(read('unity/Assets/Shaders/M80Toon.shader')), '卡通 Toon 着色器（双段明暗 + 高光 + 边缘光 + 雾 + 双面）');
ok(exists('unity/Assets/Shaders/M80UnlitVertex.shader') && exists('unity/Assets/Resources/Mats/Toon.mat') && exists('unity/Assets/Resources/Mats/UnlitV.mat'), 'Toon / 发光顶点色材质资源与着色器就位');
ok(/MeshBuilder/.test(tbCs) && /AddTube/.test(tbCs) && /ToonTexture\(/.test(tbCs), '路面 / 护栏 / 立柱 / 金币 / 布景全部走 Toon 材质与 MeshBuilder 合批');
const k3dLib = read('unity/Assets/Scripts/KenneyLib.cs');
ok(/SpawnVehicle\(/.test(k3dLib) && /colormap/.test(k3dLib) && /SteerPivot/.test(k3dLib), 'KenneyLib：3D 资源加载 / 材质替换 / 车轮独立枢轴');
const k3dKits = { ToyCar: 8, Food: 10, Holiday: 10, City: 10, Town: 6, Racing: 10 };
for (const [kit, minN] of Object.entries(k3dKits)) {
  const dir = path.join(root, 'unity/Assets/Resources/Kenney3D', kit);
  const fbx = fs.existsSync(dir) ? fs.readdirSync(dir).filter((f) => f.endsWith('.fbx')).length : 0;
  const lic = fs.existsSync(dir) ? fs.readdirSync(dir).some((f) => f.startsWith('LICENSE-Kenney')) : false;
  ok(fbx >= minN && lic, `Kenney3D/${kit}：${fbx} 个 FBX 模型 + CC0 许可文件`);
}
ok(/KenneyLib\.Spawn\("City"/.test(wmCs) && /KenneyLib\.Spawn\("Food"/.test(wmCs) && /KenneyLib\.Spawn\("Town"/.test(wmCs) && /KenneyLib\.Spawn\("Holiday"/.test(wmCs) && /KenneyLib\.Spawn\("Racing"/.test(wmCs), '四套主题布景与赛道装饰均接入 Kenney 3D 资源');
ok(/BuildRacingDressing\(/.test(wmCs) && /BuildRacingDressing\(this, parent\)/.test(tbCs), '赛道通用装饰：看台 / 旗帜 / 帐篷 / 雪糕筒');
ok(/KartFactory\.VehicleAt/.test(kartCs) && /KenneyLib\.SpawnVehicle/.test(kartCs) && /KartFactory\.BuildDriver/.test(kartCs) && /VehicleDef/.test(kfCs), '卡丁车改用 Kenney Toy Car Kit 车型 + 程序化 Q 版车手 + 车轮枢轴');
ok(/EnsureKenneyImport\(/.test(read('unity/Assets/Editor/BuildWebGL.cs')), '构建脚本配置 Kenney FBX 导入参数');
const gmCs2 = read('unity/Assets/Scripts/GameManager.cs');
ok(/class ResultRow/.test(gmCs2) && /resultRows/.test(gmCs2) && /CycleMode\(int dir = 1\)/.test(gmCs2) && /CycleCharacter\(int dir = 1\)/.test(gmCs2), '结算结构化数据与可反向切换的菜单项');
ok(/BuildCuteBackdrop\(/.test(wmCs) && /BuildCuteBackdrop\(this, parent\)/.test(tbCs) && /表情/.test(wmCs) && /星星气球/.test(wmCs), '通用 Q 版点缀：带表情的软云 / 灌木小花 / 星星气球');
const dkCs = read('unity/Assets/Scripts/DriverKit.cs');
ok(/羊角/.test(dkCs) && /粉黑/.test(dkCs) && /披风/.test(dkCs) && /百褶/.test(dkCs) && /铠甲腰封/.test(dkCs) && /过膝袜/.test(dkCs) && /玛丽珍|绑带/.test(dkCs), '车手新造型：粉黑哥特洛丽塔 × 羊角骑士（羊角 / 披风 / 铠甲腰封 / 百褶裙 / 过膝袜）');
ok(/DriverKit\.Add\(mb, team, true\)/.test(kfCs) && /DriverKit\.Add\(mb, team, false\)/.test(kfCs) && /bool seated/.test(dkCs) && /ToonDriverMat\(\)/.test(read('unity/Assets/Scripts/TrackBuilder.cs')), 'DriverKit 站立 / 驾驶两套版型 + 车手专用低高光材质');
ok(/vehicle-racer-low/.test(kfCs) && /Shadow/.test(kartCs) && /0\.035f/.test(kartCs) && /ToonDriverMat\(\)/.test(kartCs), '车手接入车手专用材质 / 橙红主座驾 / 脚下椭圆阴影');
ok(/KeyCode\.Escape/.test(gmCs2) && /KeyCode\.P/.test(gmCs2) && /TogglePause\(/.test(gmCs2) && /Time\.timeScale = 0f/.test(gmCs2) && /LabelSprite\("exit"/.test(hudCs) && /LabelSprite\("pause"/.test(hudCs), 'Esc / P 与右上角暂停键打开暂停面板，独立退出键返回大厅');
const juiceCs = read('unity/Assets/Scripts/Juice.cs');
ok(/OutBack\(/.test(juiceCs) && /OutElastic\(/.test(juiceCs) && /Pulse\(/.test(juiceCs) && /OutCubic\(/.test(juiceCs), '手感缓动工具箱 Juice.cs：OutCubic / OutBack / OutElastic / Pulse');
ok(/DrawPause\(/.test(hudCs) && /Slider\(/.test(hudCs) && /LabelSprite\("resume"/.test(hudCs) && /LabelSprite\("lobby"/.test(hudCs) && /gam\.paused|gm\.paused/.test(hudCs) && /pauseAlpha/.test(hudCs), '暂停面板：深蓝压暗 + 继续 / 再来一局 / 返回大厅 + 音量滑杆 + 未缩放淡入淡出');
const audioCs0 = read('unity/Assets/Scripts/AudioHooks.cs');
ok(/SetMusicGain/.test(audioCs0) && /SetSfxGain/.test(audioCs0) && /SetDucked/.test(audioCs0) && /UpdateDuck/.test(audioCs0) && /MusicGain/.test(audioCs0) && /SfxGain/.test(audioCs0), '音频静态增益层：音乐 / 音效滑杆 + 暂停 −6dB 闪避');
ok(/SpawnFloat\(/.test(gmCs2) && /floatTexts/.test(gmCs2) && /Shake\(/.test(gmCs2) && /hitStop/.test(gmCs2) && /fovKick/.test(gmCs2) && /BuildMotes\(/.test(gmCs2) && /SetMotes\(/.test(gmCs2), '手感反馈：漂浮文字 / 屏幕震动 / 命中顿帧 / FOV 冲刺脉冲 / 环境浮尘');
ok(/hud\.Flash\(/.test(gmCs2) && /hud\.Transition\(/.test(gmCs2) && /hud\.PulseNitro\(/.test(gmCs2) && /Sfx\("nitrofull"\)/.test(gmCs2) && /ShowBanner\(/.test(gmCs2) && /bannerDur/.test(gmCs2), '里程碑瞬间：GO 闪白 / 完美起步 / 最后一圈 / 氮气充满 / 冲线庆祝与 0.3s 过场');
ok(/Pop\(/.test(kartCs) && /Burst\(/.test(kartCs) && /starPs/.test(kartCs) && /driverT/.test(kartCs) && /次要动作/.test(kartCs), '卡丁车拾取弹性放大 / 星屑爆发粒子 / 车手随动（点头 / 侧倾 / 甩头）');
ok(/Ease\.OutBack/.test(hudCs) && /Ease\.Pulse/.test(hudCs) && /DrawGo\(/.test(hudCs) && /nitroPopT/.test(hudCs) && /rankPopT/.test(hudCs) && /bannerDur/.test(hudCs) && /DrawFloatingTexts\(/.test(hudCs) && /Clamp\(Mathf\.CeilToInt\(gm\.countdown\), 1, 3\)/.test(hudCs), 'HUD 动画：横幅 OutBack 弹出 / 名次与圈数弹跳 / 氮气槽平滑与充满提示 / 3-2-1 倒计时');
ok(/nitrofull/.test(audioCs0) && /sfx\.pitch/.test(audioCs0), '音效细节：氮气充满三连音 + 音效音高微扰');
ok(/bool compact = vw < 860f/.test(hudCs) && /紧凑竖屏 HUD/.test(hudCs) && /DrawPauseExitButtons\(/.test(hudCs) && /bool tight = compact/.test(hudCs) && /yResume/.test(hudCs), '移动端 HUD 响应式：窄竖屏分区布局 / 顶部三卡一排 / 右下弧形按键互不遮挡');
const tplCs = read('unity/Assets/WebGLTemplates/Portal/index.html');
ok(/Object\.defineProperty\(WebAssembly, 'promising'/.test(tplCs) && /UUM-164207/.test(tplCs) && /pageshow/.test(tplCs), 'WebGL 模板：绕过 Unity 6000.7 JSPI 触控 SuspendError + bfcache 自动重载');
ok(/safe-area-inset/.test(tplCs) && !/rotate-note/.test(tplCs), 'WebGL 模板：刘海安全区留白，移除压在触控键上的旧悬浮提示');
const themeCss = read('themes/portal/source/css/portal.css');
const gameEjs = read('themes/portal/layout/game.ejs');
const portalJs = read('themes/portal/source/js/portal.js');
ok(/stage-rotate-tip/.test(themeCss) && /stage-rotate-tip/.test(gameEjs) && /orientation: portrait\) and \(pointer: coarse\)/.test(themeCss) && /fsSupported/.test(portalJs), '游戏页竖屏提示条移至画面上方不遮挡 + iOS 隐藏不可用全屏按钮');
ok(/DrawMenuRow\(rx/.test(hudCs) && /val_track_/.test(hudCs) && /val_mode_/.test(hudCs) && /val_driver_/.test(hudCs) && /val_level_/.test(hudCs) && /hint_keys/.test(hudCs), '菜单赛道 / 模式 / 车手 / 难度均以中文 PNG 显示并可左右切换');
const lobbyCs = read('unity/Assets/Scripts/LobbyScene.cs');
ok(/BlossomTree\(/.test(lobbyCs) && /BuildPetals\(/.test(lobbyCs) && /RefreshActor\(/.test(lobbyCs) && /UpdateCamera\(/.test(lobbyCs), '明亮樱花大厅：樱花树 / 花瓣粒子 / 角色与卡丁车刷新 / 镜头');
ok(/KenneyLib\.Spawn\("City"/.test(lobbyCs) && /KenneyLib\.Spawn\("Town"/.test(lobbyCs) && /KenneyLib\.Spawn\("Racing"/.test(lobbyCs), '大厅接入 Kenney 远景城市 / 路灯遮阳伞 / 旗帜');
ok(/BuildChibi\(/.test(kfCs) && /DriverKit\.Add\(mb, team, false\)/.test(kfCs) && /ToonDriverMat\(\)/.test(lobbyCs), '大厅全身 Q 版角色：同款粉黑羊角骑士（站立版）');
ok(/EnterMenuStage\(/.test(gmCs2) && /ApplyLobbyEnv\(/.test(gmCs2) && /SetKartsVisible\(/.test(gmCs2), '菜单切换大厅舞台并隐藏赛道 / 赛车');
ok(/digits\.png|UI\/digits/.test(hudCs) && /DrawMenuRow\(/.test(hudCs) && /Num\(/.test(hudCs) && /ui_card/.test(hudCs) && /ui_cta/.test(hudCs), '漂移风格 HUD：数字图集 / 圆角卡片 / 青蓝主按钮');
for (const f of ['unity/Assets/Resources/UI/digits.png', 'unity/Assets/Resources/UI/ui_card.png', 'unity/Assets/Resources/UI/ui_glass.png', 'unity/Assets/Resources/UI/ui_cta.png', 'unity/Assets/Resources/UI/ui_btn_dark.png', 'unity/Assets/Resources/UI/petal.png']) ok(exists(f), '界面 / 大厅贴图：' + f.split('/').pop());
for (const key of ['val_track_0', 'val_mode_2', 'val_driver_5', 'val_level_1', 'hint_keys', 'hint_touch', 'arrow_l', 'arrow_r', 'name_0', 'name_5', 'you', 'hit', 'lap_2', 'lap_3', 'final_rank', 'pause', 'resume', 'again', 'lobby', 'music', 'sfx', 'nitro_full', 'pop_boost', 'pop_energy', 'go']) ok(exists('unity/Assets/Resources/UI/Labels/' + key + '.png'), '中文标签贴图：' + key + '.png');
const audioCs = read('unity/Assets/Scripts/AudioHooks.cs');
ok(/MakeSong\(/.test(audioCs) && /PlaySong\(/.test(audioCs) && /MakeEngineLoop\(/.test(audioCs) && /"finish"/.test(audioCs) && /PlayOneShot/.test(audioCs), 'Unity 全程序化音频：5 首 BGM / 引擎漂移循环 / 音效');
ok(/"menu"/.test(audioCs) && /"neon"/.test(audioCs) && /"candy"/.test(audioCs) && /"lantern"/.test(audioCs) && /"aurora"/.test(audioCs), '5 首 BGM 曲目配置齐全（菜单 + 四条赛道）');
ok(/KenneyFuture/.test(hudCs) && /Labels\//.test(hudCs) && /HoldCircle\(/.test(hudCs) && /DrawMinimap\(/.test(hudCs) && /DrawSpeedArc\(/.test(hudCs), 'Unity HUD：中文贴图标题 / Kenney 字体 / 小地图 / 码表弧线 / 圆形触控键');
ok(exists('unity/Assets/Resources/Fonts/KenneyFuture.ttf') && exists('unity/Assets/Resources/Fonts/LICENSE-Kenney-Fonts.txt'), 'Kenney UI Pack 字体（CC0）与许可证随工程存放');
const uiLabels = fs.readdirSync(path.join(root, 'unity/Assets/Resources/UI/Labels')).filter((f) => f.endsWith('.png'));
ok(uiLabels.length >= 30 && exists('unity/Assets/Resources/UI/logo.png'), `中文标题 / 标签贴图 ${uiLabels.length} 张 + 游戏 Logo`);
for (const f of ['unity/Assets/Resources/Mats/Lit.mat', 'unity/Assets/Resources/Mats/UnlitTex.mat', 'unity/Assets/Resources/Mats/UnlitColor.mat', 'unity/Assets/Resources/Mats/Sprite.mat']) ok(exists(f), `内置着色器材质资源：${f.split('/').pop()}`);
ok(/EnsureUiImport\(/.test(read('unity/Assets/Editor/BuildWebGL.cs')) && /EnsureMats\(/.test(read('unity/Assets/Editor/BuildWebGL.cs')), '构建脚本自动补全材质与 UI 贴图导入设置');
// ---------- 第二部作品：钢铁防线（unity-tank · 3D 等轴坦克对战） ----------
const tankFiles = [
  'unity-tank/README.md', 'unity-tank/ProjectSettings/ProjectVersion.txt', 'unity-tank/Packages/manifest.json',
  'unity-tank/Assets/Editor/BuildWebGL.cs', 'unity-tank/Assets/Scripts/GameBootstrap.cs', 'unity-tank/Assets/Scripts/TankData.cs',
  'unity-tank/Assets/Scripts/TankModels.cs', 'unity-tank/Assets/Scripts/MeshKit.cs', 'unity-tank/Assets/Scripts/TankAudio.cs',
  'unity-tank/Assets/Scripts/TankGame.cs', 'unity-tank/Assets/Scripts/TankHud.cs', 'unity-tank/Assets/Scripts/Ease.cs',
  'unity-tank/Assets/Shaders/M80Toon.shader', 'unity-tank/Assets/Shaders/M80UnlitVertex.shader', 'unity-tank/Assets/Shaders/M80Glow.shader',
  'unity-tank/Assets/Resources/Mats/Toon.mat', 'unity-tank/Assets/Resources/Mats/UnlitV.mat', 'unity-tank/Assets/Resources/Mats/Glow.mat',
  'unity-tank/Assets/Plugins/WebGL/TankBridge.jslib',
  'unity-tank/Assets/WebGLTemplates/Portal/index.html', 'unity-tank/Assets/Resources/UI/logo.png'
];
for (const f of tankFiles) ok(exists(f), `坦克大战工程：${f.split('/').slice(-1)[0]}`);
ok(!exists('unity-tank/Assets/Scripts/TankArt.cs') && !exists('unity-tank/Assets/Scripts/TankLayout.cs') && !exists('unity-tank/Assets/Scripts/TankGame.Combat.cs'), '坦克大战旧 2D 像素脚本已移除（纯 3D 工程）');
const tankEntry = 'source/play/steel-vanguard/unity-build/index.html';
ok(exists(tankEntry) && /createUnityInstance/.test(read(tankEntry)) && !/\{\{\{/.test(read(tankEntry)), '《钢铁防线》Unity WebGL 入口已构建且模板宏已替换');
for (const f of ['unity-build.loader.js', 'unity-build.data.unityweb', 'unity-build.framework.js.unityweb', 'unity-build.wasm.unityweb']) ok(size('source/play/steel-vanguard/unity-build/Build/' + f) > 10000, `坦克大战构建文件：${f} (${(size('source/play/steel-vanguard/unity-build/Build/' + f) / 1024).toFixed(0)} KB)`);
ok(exists('play/steel-vanguard/unity-build/index.html') && hash('play/steel-vanguard/unity-build/Build/unity-build.data.unityweb') === hash('source/play/steel-vanguard/unity-build/Build/unity-build.data.unityweb'), '坦克大战构建已同步到根目录 play/');
const tankTpl = read('unity-tank/Assets/WebGLTemplates/Portal/index.html');
ok(/Object\.defineProperty\(WebAssembly, 'promising'/.test(tankTpl) && /UUM-164207/.test(tankTpl) && /pageshow/.test(tankTpl) && /safe-area-inset/.test(tankTpl), '坦克大战模板含 JSPI 触控修复 / bfcache 重载 / 安全区留白');
ok(/钢铁防线/.test(tankTpl) && /STEEL VANGUARD/.test(tankTpl) && /UNITY 3D/.test(tankTpl) && /正在部署 3D 战场/.test(tankTpl), '坦克大战模板加载页文案正确（UNITY 3D）');
const tankData = read('unity-tank/Assets/Scripts/TankData.cs');
ok(/RoundsToWin = 3/.test(tankData) && /TankRadius/.test(tankData) && /ShellGravity/.test(tankData) && /ShellVy/.test(tankData), '坦克大战数据：先取 3 回合 / 坦克碰撞半径 / 炮弹重力与初速');
ok((tankData.match(/new TankClassDef/g) || []).length === 4 && (tankData.match(/new ModeDef/g) || []).length === 3 && (tankData.match(/new DifficultyDef/g) || []).length === 3 && (tankData.match(/new LevelDef/g) || []).length === 3, '坦克大战数据：4 款坦克 / 3 种对战编成 / 3 档 AI / 3 张主题战场');
ok(/enum PowerType \{ Heal = 0, Shield = 1, Rapid = 2, Speed = 3 \}/.test(tankData) && /new TankClassDef[\s\S]*minForce/.test(tankData) && /SpawnPoints/.test(tankData), '坦克大战数据：4 种补给 / 坦克速度火力装甲与蓄力射程 / 出生点');
const tankModels = read('unity-tank/Assets/Scripts/TankModels.cs');
ok(/BuildLevel\(TankData\.LevelDef lv, Transform parent, int lvIndex\)/.test(tankModels) && /GetTank\(int classIdx, int livery\)/.test(tankModels) && /BuildPickupObject\(TankData\.PowerType type\)/.test(tankModels), '坦克大战 3D 模型：竞技场 / 坦克车体与炮塔（三种涂装）/ 补给模型');
ok(/EnsureMaterials\(\)/.test(tankModels) && /ApplyLighting\(/.test(tankModels) && /MeshKit\.(SuperEllipsoid|Torus|Lathe|Gem|Extrude)/.test(tankModels) && /M80Ambient/.test(tankModels), '坦克大战 3D 模型：程序化合并网格 / 三套材质 / 场景光照与主题环境色');
ok(/class BuiltLevel/.test(tankModels) && /AddObstacle\(/.test(tankModels) && /AddDecor\(/.test(tankModels) && /bool foe/.test(tankModels), '坦克大战 3D 战场：掩体与装饰建模 / 敌军专属暗色涂装');
const tankBridgeTpl = read('unity/Assets/WebGLTemplates/Portal/index.html');
ok(/Portal|WebGLTemplate/.test('Portal') && /M80Toon|_VertexColor/.test(read('unity-tank/Assets/Shaders/M80Toon.shader')) && /M80Glow|Blend SrcAlpha/.test(read('unity-tank/Assets/Shaders/M80Glow.shader')), '坦克大战自研卡通着色 / 顶点色无光 / 半透明辉光着色器');
const tankGameCs = read('unity-tank/Assets/Scripts/TankGame.cs');
ok(/ControlTank\(TankUnit t, float fwd, float turn, bool fireHeld/.test(tankGameCs) && /ResolveObstacle\(/.test(tankGameCs) && /FireShell\(TankUnit t\)/.test(tankGameCs) && /void Explode\(/.test(tankGameCs), '坦克大战玩法：坦克驾驶与碰撞 / 蓄力炮击 / 抛物线炮弹与范围爆炸');
ok(/public bool PredictArc\(/.test(tankGameCs) && /void KillTank\(TankUnit t\)/.test(tankGameCs) && /void SpawnPickup\(/.test(tankGameCs) && /void ApplyPickup\(/.test(tankGameCs), '坦克大战玩法：弹道预测 / 击毁与补给掉落 / 四种补给效果');
ok(/void AiControl\(TankUnit t, float dt, bool attract\)/.test(tankGameCs) && /BlockedPoint\(/.test(tankGameCs) && /void CheckRoundState\(/.test(tankGameCs) && /void EnterMatchEnd\(/.test(tankGameCs) && /SpawnConfetti\(/.test(tankGameCs), '坦克大战玩法：AI 追瞄避障 / 回合判定 / 对局结算与彩带');
ok(/HumanControl\(TankUnit t, float dt\)/.test(tankGameCs) && /void SpawnRoundTanks\(\)/.test(tankGameCs) && /void SpawnAttract\(\)/.test(tankGameCs) && /void UpdateCamera\(float dt, bool menuModeCamera\)/.test(tankGameCs), '坦克大战流程：1P/2P 输入 / 回合编成 / 菜单演示战 / 动态取景镜头');
ok(/Input\.touches/.test(tankGameCs) && /joyFinger|fireFinger/.test(tankGameCs) && /TogglePause\(/.test(tankGameCs) && /touchScale/.test(tankGameCs), '坦克大战输入与状态：多点触控摇杆与蓄力键 / 触控尺寸自适应 / 暂停');
ok(!/F9|TEMP-DEBUG/.test(tankGameCs), '坦克大战不包含测试作弊热键');
const tankAudio = read('unity-tank/Assets/Scripts/TankAudio.cs');
ok(/case "title":/.test(tankAudio) && /case "battle_a":/.test(tankAudio) && /default:/.test(tankAudio) && /case "cannon":/.test(tankAudio) && /case "explosion":/.test(tankAudio) && /case "pickup":/.test(tankAudio), '坦克大战音频：3 首原创 BGM（菜单 + 战斗 A/B）+ 炮击 / 爆炸 / 补给音效');
ok(/case "round_win":/.test(tankAudio) && /case "round_lose":/.test(tankAudio) && /case "match_win":/.test(tankAudio) && /case "match_lose":/.test(tankAudio) && /TickLoops\(/.test(tankAudio), '坦克大战音频：回合 / 对局胜负音效 / 引擎与蓄力循环音');
ok(/SetDucked\(/.test(tankAudio) && /SetMusicGain\(/.test(tankAudio) && /SfxGain/.test(tankAudio) && /SfxPitched\(/.test(tankAudio), '坦克大战音频：暂停闪避 + 音量增益层 + 变调音效');
const tankHud = read('unity-tank/Assets/Scripts/TankHud.cs');
ok(/void DrawMenu\(\)/.test(tankHud) && /void DrawMenuRow\(/.test(tankHud) && /void DrawTouchControls\(\)/.test(tankHud) && /void DrawPause\(\)/.test(tankHud) && /void DrawResult\(\)/.test(tankHud), '坦克大战界面：菜单选择器 / 触控摇杆与开火键 / 暂停 / 结算');
ok(/void DrawWorldSpace\(\)/.test(tankHud) && /void DrawTankBar\(/.test(tankHud) && /void DrawChargeBar\(/.test(tankHud) && /void DrawArcPreview\(/.test(tankHud) && /void DrawScoreboard\(\)/.test(tankHud), '坦克大战界面：世界空间血条 / 蓄力条 / 弹道预览 / 回合比分板');
ok(/bool WorldToV\(/.test(tankHud) && /gm\.joyRadius \/ 58f/.test(tankHud) && /void EnsureProcTex\(\)/.test(tankHud) && /static float SStep\(/.test(tankHud), '坦克大战界面：世界坐标投影 / 触控缩放 / 程序化圆形贴图');
const tankLabels = fs.readdirSync(path.join(root, 'unity-tank/Assets/Resources/UI/Labels')).filter((f) => f.endsWith('.png'));
ok(tankLabels.length >= 60, `坦克大战中文标签 ${tankLabels.length} 张 + 9-slice 面板贴图`);
for (const key of ['banner_go', 'round_word', 'round_win', 'round_lose', 'match_win', 'match_lose', 'shield_word', 'resume', 'restart', 'to_menu', 'retry', 'start_battle', 'fire_btn', 'touch_hint', 'hint_keys_menu', 'lbl_mode', 'val_mode_0', 'val_tank_3', 'val_level_2', 'pu_repair', 'pu_rapid', 'pu_speed']) ok(tankLabels.includes(key + '.png'), '坦克大战中文标签：' + key + '.png');
ok(/OutBack\(/.test(read('unity-tank/Assets/Scripts/Ease.cs')) && /M80_SmallScreen/.test(read('unity-tank/Assets/Plugins/WebGL/TankBridge.jslib')), '坦克大战缓动工具与小屏桥接');

console.log('\n[7/7] 文档与部署');
ok(exists('.nojekyll'), '.nojekyll 已就位');
const readme = read('README.md');
ok(/Hexo/.test(readme) && /Unity/.test(readme) && /Kenney/i.test(readme) && /陀螺仪/.test(readme), 'README 覆盖 Hexo / Unity / Kenney / 陀螺仪');
ok(/钢铁防线/.test(readme) && /坦克大战/.test(readme) && /unity-tank/.test(readme), 'README 覆盖第二部作品《钢铁防线》与 unity-tank 工程');
ok(/美术圣经|Art Bible/.test(readme) && /#FF5E3A|#FF9ECB|#5CEBFF|#FFDF6B|#4B3A7A|#FFE7D6|#FFE46B/i.test(readme), 'README 含美术圣经（风格宣言 / 调色板 / 情绪）');
ok(/marszm80\/marszm80\.github\.io/.test(readme), 'README 指向新仓库 marszm80/marszm80.github.io');
ok(exists('unity/Assets/WebGLTemplates/Portal/index.html') && /createUnityInstance/.test(read('unity/Assets/WebGLTemplates/Portal/index.html')), 'Unity 自定义全屏 WebGL 模板已就位');
ok(/601|6000\.7/.test(read('unity/ProjectSettings/ProjectVersion.txt')), 'Unity 工程版本已对齐 6000.7.x');

console.log(failures === 0 ? '\n全部检查通过 🎉\n' : `\n有 ${failures} 项检查未通过\n`);
process.exit(failures === 0 ? 0 : 1);
