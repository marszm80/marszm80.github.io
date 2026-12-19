# MARSZM80 GAMES · 星糖飞车

> 把想象力开上赛道。  
> 一个由 **Hexo** 驱动、以「大片展示页」方式呈现原创游戏的个人游戏作品集；首部作品《星糖飞车 STAR SUGAR RUSH》现已上线。

🎮 **在线访问：<https://marszm80.github.io/>**  
🏁 **直接游玩：<https://marszm80.github.io/games/star-sugar-rush/>**  
📦 **代码仓库：<https://github.com/marszm80/marszm80.github.io>**

---

## ✨ 本次升级内容

### 1. 用 Hexo 重构整个站点
- Hexo 8 静态生成，主题 `themes/portal` 为完全自研的暗色电影感作品集主题。
- **首页不再是传统列表**，而是一块块「大片银幕」模块：
  1. **Hero 首映** —— 自动循环的游戏实机演示短片（`videos/sugar-rush-reel.mp4`）+ 巨幅渐变标题 + 数据条 + 立即进入按钮
  2. **01 / NOW SHOWING** —— 正在上映的游戏：大画幅作品模块（悬停自动播放视频、倾斜透视海报、玩法标签、数据栏、进入按钮），并为「下一部作品」预留银幕位
  3. **02 / FOUR WORLDS** —— 四重世界：2×2 非对称 Bento 赛道画廊
  4. **03 / ARCADE FEEL** —— 互动玩法模块：点击 / 自动轮播的四个核心机制 Tab 与实机截图舞台
  5. **04 / PICK UP & PLAY** —— 操控模块：键盘、触屏与体感转向（带可随鼠标 / 自动倾斜的手机演示）
  6. **Finale + Footer** —— 全屏收束 CTA 与制作信息
- 全站带滚动进度、滚动显现、磁吸按钮、跑马灯、胶片颗粒等电影感细节，完整适配桌面与手机（竖屏 / 横屏均无横向溢出）。
- **数据驱动、可扩展**：所有游戏来自 `source/_data/games.yml`。追加一部新游戏只需要：
  1. 在 `source/_data/games.yml` 追加一项（标题、简介、封面、特性、赛道、操控、`playUrl` 等）；
  2. 把可玩构建放进 `source/play/<slug>/`；
  3. `scripts/games-generator.js` 会自动生成 `/games/<slug>/` 游戏页，首页自动多出一块作品银幕。无需改主题代码。

### 2. 游戏页 `/games/star-sugar-rush/`
- 顶部精简舞台栏（返回游戏库 / 标题 / 全屏游玩 / 独立窗口打开），**第一屏直接嵌入可玩游戏**。
- 向下滚动是完整的游戏介绍：关于本作、玩法特性、四大赛道画廊、三种操控方式与操作键位、实机图集、制作信息与更多作品入口。
- iframe 已授权 `fullscreen; autoplay; gyroscope; accelerometer; magnetometer; gamepad`。

### 3. 小屏体感转向（陀螺仪）
- 在手机 / 小平板上，如果检测到可用的 `DeviceOrientationEvent` 传感器：
  - **自动切换为体感转向**，倾斜设备即可左右控制方向；
  - **左右方向键自动隐藏**，只保留漂移 / 氮气 / 刹车按钮；
  - 左下角出现「体感转向已开启」状态条与实时倾斜量，点击即可重新校准回正；
  - 横屏使用 `beta`、竖屏回退到 `gamma`，启动时取前 10 帧中位值作为回正基准，带 3.2° 死区与 19° 满舵映射；
  - 支持 iOS 13+ 的 `DeviceOrientationEvent.requestPermission()`：在点击「开始比赛」的用户手势中同步申请权限。
- 没有陀螺仪（或权限被拒绝 / 桌面浏览器）时，**自动回退到触屏左右键**，玩法完全不受影响。
- Web 版：`source/play/star-sugar-rush/js/gyro.js` + `engine.js` 的模拟转向量 `setSteerAnalog`；
  Unity 版：`unity/Assets/Plugins/WebGL/M80Gyro.jslib` + `InputManager.cs` + `HudUI.cs`（`gm.gyroOn` 时跳过左右按钮绘制）。

### 4. Unity 实现（WebGL，已构建上线）
已使用 **Unity 6000.7.1f1 + WebGL Build Support** 在批处理模式下成功编译并导出 WebGL（IL2CPP → WASM，Gzip 压缩，总计约 8.1 MB），产物位于 `source/play/star-sugar-rush/unity-build/`。  
**线上游戏页目前嵌入的就是 Unity WebGL 版**（`playUrl: /play/star-sugar-rush/unity-build/index.html`），原 Web 预览构建保留在 `/play/star-sugar-rush/` 作为回退。构建详情与复现命令见 [`unity/README.md`](unity/README.md)。

Unity 工程包含：
- 程序化 3D 赛道（弯道 / 坡度方块 → 路面、路肩、草地、车道线、起跑格、道具），纯网格几何、不依赖 Physics 模块
- 卡丁车街机物理：完美起步、漂移集气（黄 / 粉两档）、涡轮小喷、3 秒氮气、出界减速、复位
- AI 对手（内线走位、避让、橡皮筋、三档难度）、圈数 / 名次、跟车相机与 FOV 冲刺
- 即时模式菜单 / HUD / 结算 / 触屏按钮；**体感激活时隐藏左右键**；无陀螺仪时回退为左右触控键并自动油门
- Kenney Car Kit 的 `kart-*.fbx` 模型（自动归一化、按车手主色染色）与 Particle Pack 粒子
- `Assets/WebGLTemplates/Portal/index.html`：自定义全屏加载模板（铺满 iframe、无 Unity 页脚）
- `Assets/Editor/BuildWebGL.cs`：`MARSZM80 → Build WebGL` 一键构建，清空并重新输出到 `source/play/star-sugar-rush/unity-build/`

### 5. Kenney.nl 免费 CC0 资源
- **Particle Pack**：`source/play/star-sugar-rush/assets/kenney/particles/`（25 张贴图，用于漂移白烟、火花、星糖爆裂、尾焰余烬的着色粒子）
- **Game Icons**：站点特性 / 功能图标
- **Car Kit**：Unity 工程中的 `kart-oobi / oodi / ooli / oopi / oozi / race` 模型与贴图
- 以上均为 CC0，许可证原文已随资源一同存放；页脚与 README 均已致谢。

---

## 🕹 游戏玩法（星糖飞车）

- **4 条原创主题赛道**：霓虹环城（新手）、蜜糖森林（连续 S 弯）、云上灯会（发卡弯）、极光冰原（冰面漂移集气 +25%）。
- **4 位可选车手 + 2 位对手**：小焰（火箭起步）、薄荷（弯道魔女）、星野（星夜漂移）、团子（甜心幸运）。
- **核心手感**：完美起步、漂移集气（0.45s 黄 / 1.05s 粉）、涡轮小喷、N₂O 氮气、加速带、星糖 / 大星、碰撞与复位。
- **3 种模式**：极速竞速（3 圈 6 人）、星糖大奖赛（4 站 × 2 圈积分制，可自选发车站，金糖杯）、计时挑战（独立纪录）。
- **3 档 AI 难度**：新手 / 标准 / 车神。

| 操作 | 键盘 | 触屏（横屏） |
| --- | --- | --- |
| 油门 | `W` / `↑` | 自动油门（体感 / 触屏模式） |
| 刹车 | `S` / `↓` | 右下 `刹车` |
| 转向 | `A` `D` / `←` `→` | 有陀螺仪：**倾斜设备，左右键自动隐藏**；无陀螺仪：左下 `<` `>` |
| 漂移 | `Shift` / `X` | 右下 `漂移` |
| 氮气 | `Space` | 右下 `氮气` |
| 复位 | `R` | 点刹车减速后转向回路面 |
| 暂停 | `Esc` / `P` | 右上暂停按钮 |

---

## 🧱 项目结构

```
_config.yml                  Hexo 主配置（主题 portal，skip_render play/**）
package.json                 Hexo 8 + 生成器 + 构建/自检脚本
scripts/games-generator.js   数据驱动：为 games.yml 中每部游戏生成 /games/<slug>/ 与 404
tools/build-site.mjs         hexo clean + generate，并把 public/ 同步到仓库根目录供 Pages 托管
tools/check.mjs              全量自检（数据 / 生成 / 同步 / 体感 / Kenney / Unity / 文档）
source/
  _data/games.yml            游戏目录（新增游戏只改这里 + 放入 play 构建）
  _data/home.yml             首页大片式模块的文案与配置
  play/star-sugar-rush/      Unity WebGL 构建（unity-build/）+ Web 预览回退构建
themes/portal/               Hexo 主题
  layout/                    layout / index / game / 404 + 导航页脚 partial
  source/css/portal.css      全站视觉与响应式
  source/js/portal.js        交互：滚动显现、作品悬停视频、玩法 Tab、手机体感演示、全屏等
  source/images|videos/      游戏截图、演示短片（MP4）、Kenney 图标
unity/                       Unity 6 工程（Assets/Scripts、Plugins/WebGL、WebGLTemplates/Portal、Editor、Kenney 资源、README）
games/  play/  css/  js/  images/  videos/  index.html   Hexo 生成产物（GitHub Pages 根目录直接托管）
```

> `public/`、`db.json`、`node_modules/` 已在 `.gitignore` 中忽略；Pages 托管的是同步到根目录的生成产物。

---

## 🚀 本地开发

```bash
# 安装依赖（如内网 npm 镜像对个别包做了隔离，可改用官方源）
npm install --registry=https://registry.npmjs.org

npm run build      # hexo clean + generate，并同步产物到仓库根目录
npm run check      # 运行自检
npm run serve      # 可选：Hexo 本地预览（http://localhost:4000）
```

> 直接看构建产物：`python3 -m http.server 8080` 后访问 `http://localhost:8080/`。

### 调试入口

- Unity 版：`/play/star-sugar-rush/unity-build/`（`window.__unityInstance`、`window.__m80gyro` 可用于调试）
- Web 回退版：`/play/star-sugar-rush/?debug=1`：暴露 `window.__starsugar`，关闭切后台自动暂停
- `?touch=1`：在桌面模拟触屏布局；可用脚本派发 `deviceorientation` 事件测试体感映射
- `?race=neon&autopilot=1&laps=1`：直接进入指定赛道自动驾驶测试

---

## 📦 部署到 GitHub Pages

仓库 `marszm80/marszm80.github.io` 为公开用户站点仓库，GitHub Pages 从 `main` 根路径托管：

```bash
npm run check
npm run build
git add -A
git commit -m "..."
git push origin main
```

推送后等待 Pages 自动构建（通常 1–3 分钟）即可在 <https://marszm80.github.io/> 看到更新。

---

## 🎨 原创与致谢

- 《星糖飞车 / STAR SUGAR RUSH》的世界观、角色、赛道、界面、Unity 工程与 Web 预览实现均为本项目原创；玩法上向前辈街机卡丁车与 Q 版竞速游戏致敬，不含任何第三方作品的美术、名称或商标素材。
- 粒子贴图、图标与 3D 车辆模型来自 **Kenney.nl** 的免费 CC0 资源（Particle Pack / Game Icons / Car Kit），感谢 Kenney 对独立游戏社区的无私贡献。
