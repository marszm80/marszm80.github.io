# 星糖飞车 · Unity 工程（WebGL 体感版）

本目录是《星糖飞车》的 **Unity 6 实现**，目标平台为 WebGL。已使用 **Unity 6000.7.1f1 + WebGL Build Support** 在本机成功构建，产物位于：

```
source/play/star-sugar-rush/unity-build/
  index.html                       自定义全屏模板（无 Unity 页脚，铺满 iframe）
  Build/unity-build.loader.js
  Build/unity-build.data.unityweb
  Build/unity-build.framework.js.unityweb
  Build/unity-build.wasm.unityweb
```

站点数据 `source/_data/games.yml` 的 `playUrl` 已指向 `/play/star-sugar-rush/unity-build/index.html`，线上游戏页嵌入的就是 **Unity WebGL 版**；原 Web 预览构建保留在 `source/play/star-sugar-rush/`（不带 `unity-build` 后缀）作为回退。

## 已实现内容

### 建模 / 着色底座
- `MeshKit.cs`：程序化建模工具箱 —— 超椭球（球 / 圆角方垫 / 软蛋 / 云朵）、旋转体 `Lathe` / `LatheEven`（Catmull-Rom 母线 + 等弧长 UV）、`Torus`、`Capsule`、软 `Cone`、`Flame`、切面 `Gem`、带倒角多边形挤出 `Extrude`（星形 / 心形 / 三角旗）；`MeshBuilder` 按矩阵 + 顶点色把大量部件合并为单网格（含解析法线管道 `AddTube`）。
- `Assets/Shaders/M80Toon.shader`（`Mats/Toon.mat`）：卡通双段明暗 + 阈值高光斑 + 菲涅尔边缘光 + 贴图 / 顶点色开关 + 雾 + `Cull Off` + `VFACE`；环境光由 `Shader.SetGlobalColor("_M80Ambient", …)` 按赛道注入。`M80UnlitVertex.shader`（`Mats/UnlitV.mat`）用于发光件。
- `KenneyLib.cs`：Kenney CC0 3D 资源加载器 —— `Resources.Load` 模型、按最长边归一化、落地对齐、材质统一替换为 Toon（调色板贴图套件用 `ToonTexture`；多材质套件按材质名从颜色表取色再用 `ToonMaterial`）、车辆自动建立 `SteerPivot → SpinPivot` 车轮枢轴。
- `Assets/Resources/Kenney3D/`：6 套 Kenney 3D 资源（保留 `LICENSE-Kenney-*.txt`）
  - `ToyCar/`：vehicle-racer / speedster / racer-low / drag-racer / vintage-racer / monster-truck / suv / truck、item-cone、item-box、gate-finish、tree-pine + colormap / variation-a / variation-b
  - `City/`：building-a…n（14 栋）+ building-skyscraper-a…e（5 栋）+ 3 套调色板贴图
  - `Food/`：cupcake、donut、donut-chocolate、donut-sprinkles、ice-cream-cne、ice-cream-cup、scoop-chocolate / mint、lollypop、candy-bar、cake-birthday、sundae、muffin、pudding、chinese、dim-sum、cup-tea、steamer、popsicle、whipped-cream
  - `Holiday/`：snowman、snowman-hat、candy-cane-red / green、lantern、lantern-hanging、lights-colored、tree-snow-a / b / c、tree-decorated-snow、tree、snow-pile、sled、reindeer、gingerbread-man、present-a-cube、present-b-round、nutcracker
  - `Town/`：stall-red / green、stall、stall-stool、cart-high、fountain-round、lantern、tree-high、tree-high-round、tree、tree-crooked
  - `Racing/`：grandStand、grandStandCovered、grandStandRound、flagCheckers / Red / Green、bannerTowerRed / Green、tent、tentLong、barrierRed / White / Wall、lightPostLarge / Modern、pylon、overheadLights、treeLarge / Small（多材质按名取色）

### 角色与车辆（`Kart.cs` + `KartFactory.cs`）
- 车体：Kenney Toy Car Kit 玩具赛车，按车手主色对应车型与调色板：
  小焰 → 橙色 drag-racer · 薄荷 → 青绿 racer · 星野 → 紫色 vintage-racer · 团子 → 奶黄 truck（variation-a）· 黑酷 → 蓝紫 speedster（variation-a）· 蜜桃 → 粉红 SUV（variation-b 叠加粉色染色）
- 车轮：独立枢轴，随速度滚动、前轮随转向偏转 ±26°
- 车手：`DriverKit.cs` 程序化 **粉黑哥特洛丽塔 × 羊角骑士** Q 版车手（`KartFactory.BuildDriver` 调用 `DriverKit.Add(mb, team, true)`）：卷曲公羊角 + 角根粉色蝴蝶结与金环、蓬松黑紫卷发 + 高光发丝 + 呆毛 + 两缕粉色挑染、✖ 发夹与小花夹、深色亮面大眼 + 下缘车手色虹膜 + 双高光 + 睫毛 + 小虎牙、蕾丝荷叶领与粉颈圈 + 金扣、象牙衬衫 + 胸前粉领结 + 交叉束带、铠甲腰封 / 裙甲 / 粉宝石扣 / 金铆钉、黑外粉里披风 + 金滚边 + 肩披风、百褶短裙 + 粉边 + 象牙荷叶裙撑、泡泡袖 + 蕾丝袖口；主色固定粉黑 + 象牙白 + 金，车手主色只用于虹膜与少量点缀（头发挑染 / 领结宝石），放在驾驶位
- 侧倾、弹跳、双尾焰（水滴造型；小喷橙 / 氮气青蓝）、漂移粒子；近镜头被超车辆自动缩小；Kenney 资源缺失时回退到程序化车体 `KartFactory.BuildBody`

### Q 版世界模型（`WorldModels.cs` + `TrackBuilder.cs`）
- **起跑门楼**：程序化圆润立柱 + 圆环 + 气球束 + 拱形圆管横梁 + 彩灯 + 圆角横幅 + 三角彩旗 + 中文 Logo 面片
- **星糖金币**：带倒角的五角星挤出体 + 内层亮星，旋转浮动
- **霓虹环城**：Kenney City 高楼（近排 2 栋 + 远景天际线，屋顶霓虹球 / 星形招牌，赛道灯牌）+ 程序化天鹅颈街灯、星星 / 爱心霓虹招牌、圆球糖果树、气球束、软云
- **蜜糖森林**：Kenney Food 甜点与 Holiday 拐杖糖（近路肩）+ 程序化大拐杖糖、大圆盘棒棒糖、纸杯蛋糕小屋、甜甜圈堆、蘑菇、超大豆淇淋甜筒、半埋软糖丘、软云
- **云上灯会**：Kenney Town 集市摊位 / 推车 / 花树 / 喷泉 / 宫灯 + Holiday 宫灯 + Food 中式点心 + 程序化宫灯灯杆、灯笼拱、三层飞檐楼阁、花树、**玉兔灯**、大鼓；天空暖色圆月
- **极光冰原**：Kenney Holiday 雪人 / 驯鹿 / 雪橇 / 覆雪松树 / 装饰圣诞树 / 礼物 / 胡桃夹子 / 姜饼人 + 程序化奶油雪松、**企鹅家族**、冰屋、切面冰晶簇、冰星雕塑、雪堆、软云；天空极光光幕与星点
- **赛道通用装饰**（`WorldModels.BuildRacingDressing`）：Kenney Racing 看台 ×3（发车直道两侧）、起跑区旗杆、旗塔 / 帐篷、ToyCar 雪糕筒沿路肩
- **赛道本体**：闭环生成（总转角修正到 360° + smoothstep 闭合首尾）；Toon 贴图路面 / 主题地面；彩色路肩；圆管护栏 + 圆球立柱（顶点色合批）；5 条加速带；黑白格起跑线；小地图折线数据；天空穹顶

### 明亮樱花大厅与清爽 HUD（参考《跑跑卡丁车：漂移》风格）
- `LobbyScene.cs`：大厅 3D 舞台 —— 柔和晴空 + 圆形广场（发丝青色光环 / 柔光圆盘）+ 程序化樱花树（弯干树枝 + 大团粉色花冠 + 高光花簇）+ 草丛小花 + 白色云朵 + 淡蓝雾化 Kenney City 远景天际线 + Kenney Town 路灯 / City 遮阳伞 / Town 摊位 / Racing 旗帜 + 飘落花瓣粒子（`UI/petal.png`）；`RefreshActor` 生成全身 Q 版粉黑羊角骑士 `KartFactory.BuildChibi`（`DriverKit.Add(..., seated: false)`：站立版带过膝袜、十字绑带玛丽珍鞋与裙下层次）与对应车手的 Kenney 玩具赛车并排站立，角色轻微呼吸摆动；`UpdateCamera` 固定 3/4 机位缓慢摇移
- `GameManager`：`EnterMenuStage / ApplyLobbyEnv / SetKartsVisible` 在菜单与比赛之间切换「明亮大厅」与「主题赛道」两套环境（安全隐藏赛道与发车格卡丁车，避免与大厅重叠）
- `HudUI.cs` 全新重写：深蓝半透明圆角卡片（`UI/ui_card` / `ui_glass`）+ 青蓝渐变按钮（`UI/ui_cta`）+ 深蓝次按钮（`UI/ui_btn_dark`）+ 半透明玻璃圆形触控键（`UI/btn_round`）；`UI/digits.png` 斜体数字图集绘制速度 / 计时 / 圈数 / 名次 / 百分比；大厅右侧四行中文选择器（◀ ▶ 圆形箭头 + 圆点指示，点击箭头左右切换）+ 模式摘要 + 大号「开始比赛」按钮；比赛 HUD：名次卡、实时排名列表、小地图、圈数 / 用时 / 最快圈、底部氮气分段槽 + 大码表 + 漂移提示、横幅（白字粗斜体 + 青色下划线）、体感条 / 圆形触控键；结算面板：最终名次 / 最快圈 / 金币 + 中文车手名列表 + 「再来一局 / 返回菜单」
- **车手造型重做（粉黑哥特洛丽塔 × 羊角骑士）**：新增 `DriverKit.cs`（站立 / 驾驶两套版型），`KartFactory.BuildDriver / BuildChibi / BuildBody` 回退车手全部改走 `DriverKit.Add`；`TrackBuilder.ToonDriverMat()` 车手专用低高光 toon 材质（`_SpecStrength` 0.14），解决黑发 / 羊角 / 漆皮鞋上出现突兀白色高光斑的问题；`Kart.cs` 与 `LobbyScene.cs` 车手渲染器改用该材质
- `Assets/Resources/UI/` 新增 `digits.png`、`ui_card.png`、`ui_glass.png`、`ui_cta.png`、`ui_btn_dark.png`、`ui_btn_yellow.png`、`btn_round_dark.png`、`petal.png`，并重生全部中文标签（白色粗体 / 青色小标题 / 白字横幅，无粗描边）

### 近期打磨（第二轮大厅 / 交互 / Q 版强化）
- 大厅降曝：环境光 (0.56,0.58,0.68) + 主光 0.8 + 雾色 (0.60,0.74,0.88)、草地 / 广场改为中明度蓝灰与草绿，樱花色略加深、远景城市改为淡色雾化剪影，整体柔和不再刺眼；菜单胶囊与选择行统一深蓝卡片，悬停用提亮深蓝而非浅色玻璃（保持对比度）；移除与主按钮重叠的水印文字
- 交互修复：模式中文标签顺序与 `GameManager.mode` 对齐（0 极速竞速 / 1 计时挑战 / 2 星糖大奖赛）；四行选择器箭头热区扩大到 58px 并放大圆形按钮；新增 `Esc` 与右上角圆形「退出」按钮在比赛中随时返回大厅；`BackToMenu` 重置倒计时与冷却；被超车 AI 贴近镜头时缩小幅度加强（≥7.4m 恢复，最低 0.22×）
- 角色 / 车辆 / 背景更 Q：车手放大到 1.12×、脚下加椭圆柔影（早期曾用猫耳兜帽造型，现已重做为粉黑羊角骑士，见上）；小焰座驾换为橙红赛车并加强全车手主色染色；追尾相机拉近压低；全赛道新增 `WorldModels.BuildCuteBackdrop`（表情软云 / 圆润灌木与小发光花 / 星星气球与气球束，随主题配色）

### 近期打磨（第三轮：暂停 / 手感 / 过场）
- **暂停面板与设置**：`GameManager.TogglePause()`（`Esc` / `P` / 右上角「暂停」按钮）+ `HudUI.DrawPause()`：`Time.timeScale = 0` 冻结世界、深蓝遮罩（0.2s 未缩放淡入）、`暂停` 标题、音乐 / 音效滑杆（点按或拖动写入 `AudioHooks.MusicGain / SfxGain`）、「继续比赛 / 再来一局 / 返回大厅」；暂停时 `AudioHooks.SetDucked(true)` 闪避 −6dB；小屏面板与右上角按钮放大易点按
- **过场与闪白**：`HudUI.Transition()` 0.3s 暗场淡出；`HudUI.Flash()` 在 GO / 完美起步 / 最后一圈 / 冲线闪白；`HudUI.PulseNitro()` 氮气满槽弹跳
- **手感反馈**：`Juice.cs`（OutCubic / OutBack / OutElastic / InOutCubic / Pulse）；`Kart.Pop()` 拾取弹性缩放 + `Kart.Burst()` 星屑爆发（`star_01` 粒子）；`Kart.UpdateVisual` 车手次要动作（点头 / 侧倾 / 漂移甩头 / 拾取弹起）；`GameManager` 命中顿帧（65ms `timeScale = 0.08`）、相机震动（Perlin 噪声）、FOV 冲刺脉冲、世界坐标漂浮文字（`+ 能量` / `+ 加速！`）、`BuildMotes` 环境浮尘 `BuildMotes`（赛道强调色中点，最多 70 颗）；AI 近镜头缩放改为 8.8m 渐变（最低 18%）
- **HUD 动效与修正**：倒计时修正为 3→2→1（不再闪 "4"）+ GO 时「出发！」OutBack 弹出；横幅 OutBack 弹出 + 柔光条展开 + 末尾淡出；名次 / 圈数弹跳（第一名金色）；氮气槽平滑填充、充满时「氮气已满！」呼吸提示 + `nitrofull` 三连音音效；结算标题 / 最终名次弹出；暂停 / 退出按钮与右上角卡片重新排布不再重叠
- **新增中文标签**：`pause / resume / again / lobby / music / sfx / nitro_full / pop_boost / pop_energy / go` 等

### 移动端适配与 iOS 触控修复（竖屏 HUD / JSPI）
- `HudUI.cs` 新增 `compact = vw < 860` 紧凑竖屏布局：顶部三卡（名次 / 圈数 / 用时+最快圈）+ 暂停 / 退出一排；左列 142px 实时排名、右列 142px 小地图；码表与氮气槽居中放在 `vh-264` / `vh-190` 一带的空域；底部左键 `(48, vh-54)` / `(136, vh-54)` 84px、右键组 `drift (vw-56, vh-58, 100)` / `nitro (vw-136, vh-130, 80)` / `brake (vw-150, vh-46, 64)` 弧形错开；`tight = compact && vw < 500` 时进一步收窄按钮与顶栏卡片；`DrawPauseExitButtons` 统一两套布局的暂停 / 退出按钮；窄屏 `DrawResults` 摘要两行 + 按钮纵向堆叠；`DrawMenu` 品牌卡宽度自适应；`DrawTouch` 紧凑坐标；`DrawPause` 小屏面板放大到 520 虚拟高
- `Assets/WebGLTemplates/Portal/index.html`：`<head>` 顶部注入 JSPI 回退脚本（在 Unity 加载前 `Object.defineProperty(WebAssembly,'promising'|'Suspending', {value: undefined})`）规避 Unity 6000.7 的 UUM-164207 触控 `SuspendError`；`pageshow persisted` 时重载；`#unity-container` 增加 `env(safe-area-inset-*)` padding；移除旧 `#rotate-note` 悬浮胶囊
- Hexo 主题：`game.ejs` 增加 `.stage-rotate-tip` 竖屏提示条（位于 iframe 上方不遮挡），`portal.css` 增加 `@media (orientation: portrait) and (pointer: coarse)` 规则并扣减 26px 高度，`portal.js` 在设备不支持全屏时隐藏 `#btnFullscreen`

### 玩法 / 相机 / 音频 / 中文界面
- `GameManager.cs`：状态机、AI、碰撞、名次、追尾相机（切线混合预判 / 切图直接就位 / 漂移侧倾 / 氮气 FOV）、加速带与金币、`_M80Ambient` 注入、音频调度、结构化结算 `ResultRow[]`、可反向切换的 `Cycle*(int dir = 1)`
- `AudioHooks.cs`：全程序化音频（5 首 BGM + 引擎 / 漂移 / 风噪循环 + 18 个音效）
- `HudUI.cs`：Q 版中文界面
  - 菜单四行（赛道 / 模式 / 车手 / 难度）均以中文 PNG 显示当前值（霓虹环城 / 极速竞速 · 3 圈 6 人 / 小焰 · 火箭起步 / 标准 · 势均力敌 …），左侧 ◀ 右侧 ▶ 圆形箭头按钮 + 圆点指示：点击箭头左右切换，点击整行向后切换；顶部车手色标也改为中文名 PNG；底部两行中文提示按设备切换（键盘 / 触屏 / 体感）
  - HUD 名次 / 圈数 / 计时 / 小地图 / 弧形码表 / N2O / 中文横幅（完美起步！第 2 圈 最后一圈！撞车！冲线！）/ 结算（最终名次 + 中文车手名 +（你）+ 成绩）
  - 圆形触控键；体感激活时隐藏左右键，无陀螺仪小屏显示圆形左 / 右键
  - 标签贴图位于 `Assets/Resources/UI/Labels/`（约 70 张：按钮 / 横幅 / 选项值 val_* / 车手名 name_* / 提示 hint_* / 箭头 arrow_* 等）
- `InputManager.cs` + `M80Gyro.jslib`：键盘 / 体感 / 触控统一输入；`Assets/WebGLTemplates/Portal/index.html` 自定义加载模板；`Assets/Editor/BuildWebGL.cs` 一键构建（自动补全 `Mats/`、`UI/` 导入设置与 Kenney FBX 导入参数）

## 重新构建

```bash
/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -quit \
  -projectPath "$(pwd)/unity" \
  -executeMethod Marszm80.StarSugarRush.EditorTools.BuildWebGL.Build \
  -logFile /tmp/unity-build.log

# 重新生成站点并发布
npm run build && npm run check
git add -A && git commit -m "feat: rebuild Unity WebGL" && git push
```

键位：`W/↑` 油门、`S/↓` 刹车、`A D / ← →` 转向、`Shift` 漂移、`Space` 氮气、`R` 复位、`Tab` 切赛道、`Enter` 开始、`Esc` 返回菜单。

## 已验证（无头 Chrome + SwiftShader，1440×900 与 844×390 触屏模拟）

- 构建成功，着色器无编译错误，运行期控制台 0 报错。
- 大厅：樱花广场 / 远景城市 / 角色与卡丁车（切换车手时车型与配色同步刷新）/ 青色光环 / 花瓣粒子正常；4 行中文选择器与 ◀ ▶ 箭头、模式摘要、「开始比赛」按钮点击正常。
- 菜单：四行中文选项值 + ◀ ▶ 切换（赛道 / 模式 / 车手 / 难度分别点击验证）；6 位车手逐一核对车型与主色（橙 / 青绿 / 紫 / 黄 / 蓝 / 粉）；提示文案按设备切换。
- 比赛：四张赛道倒计时 / 起步 / 行驶截图核对 —— Kenney 城市天际线、甜点与拐杖糖、集市与宫灯、雪景与驯鹿、看台与旗帜、雪糕筒全部正常渲染；玩具赛车 + 大头车手清晰可辨，车轮滚动 / 前轮转向 / 漂移 / 尾焰正常。
- 844×390 触屏 + 合成 `deviceorientation`：体感激活、左右键隐藏、圆形触控键正常；音频探针确认点击后 `AudioContext.state === 'running'`。

## 资源许可

- `Assets/Resources/Kenney3D/`：Kenney **Toy Car Kit / City Kit (Commercial) / Food Kit / Holiday Kit / Fantasy Town Kit / Racing Kit**（全部 CC0），许可证原文见各目录 `LICENSE-Kenney-*.txt`。
- `Assets/Resources/Kenney/Particles/`：Kenney **Particle Pack**（CC0）。
- `Assets/Resources/Kenney/CarKit/`：Kenney **Car Kit**（CC0，模型保留备用）。
- `Assets/Resources/Fonts/`：Kenney **UI Pack** 字体（CC0）。
