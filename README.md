# MARSZM80 GAMES · 原创游戏作品集

> 把想象力开上赛道，也把防线守在基地前。  
> 一个由 **Hexo** 驱动、以「大片展示页」方式呈现原创游戏的个人游戏作品集；现已上线两部作品：**《星糖飞车 STAR SUGAR RUSH》**（Q 版竞速）与 **《钢铁防线 STEEL VANGUARD》**（经典坦克大战 · 2D 像素）。

🎮 **在线访问：<https://marszm80.github.io/>**  
🏁 **星糖飞车：<https://marszm80.github.io/games/star-sugar-rush/>**  
🛡 **钢铁防线：<https://marszm80.github.io/games/steel-vanguard/>**  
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
已使用 **Unity 6000.7.1f1 + WebGL Build Support** 在批处理模式下成功编译并导出 WebGL（IL2CPP → WASM，Gzip 压缩，总计约 10 MB），产物位于 `source/play/star-sugar-rush/unity-build/`。  
**线上游戏页目前嵌入的就是 Unity WebGL 版**（`playUrl: /play/star-sugar-rush/unity-build/index.html`），原 Web 预览构建保留在 `/play/star-sugar-rush/` 作为回退。构建详情与复现命令见 [`unity/README.md`](unity/README.md)。

Unity 工程包含：
- **程序化 3D 建模工具箱**（`MeshKit.cs`）：超椭球（圆角方垫 / 软蛋 / 云朵）、旋转体（带 Catmull-Rom 平滑母线与等弧长 UV）、圆环、胶囊、软圆锥、水滴火苗、切面宝石 / 冰晶、带倒角多边形挤出（星形 / 心形 / 三角旗）与平行输运管道扫掠；`MeshBuilder` 把成百上千个部件按顶点色与矩阵合并为单个网格，一次 DrawCall 渲染整辆卡丁车 / 整片布景
- **Kenney 3D 资源接入**（`KenneyLib.cs` + `Assets/Resources/Kenney3D/`）：引入 Kenney.nl 免费 CC0 3D 套件 —— Toy Car Kit（8 辆玩具赛车 + 雪糕筒等）、City Kit (Commercial)（19 栋圆角高楼，3 套调色板变体）、Food Kit（纸杯蛋糕 / 甜甜圈 / 冰淇淋 / 棒棒糖 / 蛋糕等 20 件）、Holiday Kit（雪人 / 驯鹿 / 雪橇 / 覆雪松树 / 拐杖糖 / 宫灯 / 礼物等 19 件）、Fantasy Town Kit（集市摊位 / 手推车 / 花树 / 喷泉 / 宫灯）、Racing Kit（看台 / 旗帜 / 帐篷 / 旗塔）；加载时统一归一化尺寸、替换为自研 Toon 材质（调色板贴图或多材质按名取色），并保留 CC0 许可文件
- **卡通 Toon 着色器**（`Assets/Shaders/M80Toon.shader`）：双段明暗 + 硬边高光斑 + 边缘光 + 环境色全局参数 + 雾 + 双面渲染（VFACE），支持顶点色与贴图两种模式；另有 `M80UnlitVertex.shader` 负责发光部件（灯球、霓虹招牌、星星金币、冰晶）
- **Q 版主题赛道**：四条**真正闭环**的赛道（总转角自动修正到 360° 并平滑闭合首尾），每条都有专属 Toon 贴图路面（车道虚线 / 边线 / 磨损噪点）、主题地面、彩色路肩、**圆管护栏 + 圆球立柱**（顶点色合批）、起跑门楼（圆润立柱 / 拱形横梁 / 气球束 / 三角彩旗 / 中文 Logo 招牌）、黑白格起跑线、5 条加速带、**立体星形金币**、小地图数据与程序化天空穹顶（极光光幕、灯会圆月、星空、地平线霞光）
- **四套主题建模布景**（`WorldModels.cs`，全部由圆润几何体拼装）：
  - 霓虹环城：Kenney City Kit 圆角高楼（近排 + 远景天际线，三套调色板变体，屋顶加霓虹球 / 星形招牌）+ 赛道灯牌，天鹅颈弧形街灯，星星 / 爱心霓虹招牌，圆球糖果树，气球束，云朵
  - 蜜糖森林：Kenney Food Kit 甜点（纸杯蛋糕、三种甜甜圈、冰淇淋甜筒、棒棒糖、生日蛋糕、圣代、松饼、布丁等）与 Holiday Kit 拐杖糖，另有程序化红白条纹拐杖糖、带蝴蝶结的大圆盘棒棒糖、纸杯蛋糕小屋、甜甜圈堆、蘑菇、超大豆淇淋甜筒、半埋软糖丘、云朵
  - 云上灯会：Kenney Fantasy Town Kit 集市摊位 / 手推车 / 花树 / 喷泉 / 宫灯 + Holiday Kit 宫灯 + Food Kit 中式点心（蒸笼 / 点心 / 茶杯），另有程序化宫灯灯杆、横跨赛道的灯笼拱、三层飞檐楼阁、弯干花树、**玉兔灯**、大鼓；天空绘制圆月
  - 极光冰原：Kenney Holiday Kit 雪人 / 驯鹿 / 雪橇 / 覆雪松树 / 装饰圣诞树 / 礼物盒 / 胡桃夹子 / 姜饼人 + 程序化三层奶油状雪松，**企鹅家族**（白肚皮 / 橙嘴 / 围巾 / 鳍），冰屋，切面冰晶簇与冰星雕塑，雪堆，云朵
  - 赛道通用装饰：Kenney Racing Kit 看台（发车直道两侧）、旗帜、旗塔、帐篷，ToyCar 雪糕筒沿路肩点缀
- **Q 版卡丁车与车手**（`Kart.cs` + `KenneyLib.cs` + `KartFactory.cs`）：车体用 Kenney Toy Car Kit 玩具赛车并加强主色（小焰：橙红赛车 / 薄荷：青绿赛车 / 星野：紫色复古赛车 / 团子：奶黄小货车 / 黑酷：蓝紫跑车 / 蜜桃：粉红 SUV），四个车轮为独立枢轴，随速度滚动、前轮随转向偏转；驾驶位放大 Q 版大头车手（1.12×，**猫耳兜帽** + 兜帽包边 + 额头护目镜 + 粗眉大眼双高光 + 腮红 + 微笑 + 耳机 + 天线 + 围巾 + 赛车服），脚下椭圆柔和阴影；过弯 / 漂移侧倾、行驶弹跳、双尾焰（小喷橙色、氮气青蓝）与粒子；追尾相机更近更低，被超车辆贴近镜头时进一步缩小（最低 0.22×）；Kenney 资源缺失时回退到程序化车体
- **Q 版背景点缀**（`WorldModels.BuildCuteBackdrop`，全赛道通用）：带表情的软云（椭圆眼 + 高光 + 腮红 + 微笑，面向来车）、护栏外的圆润灌木与发光小花、星星气球与小气球束，各主题配色随地图变化
- **卡丁车街机物理**：完美起步、漂移集气（黄 / 粉两档）、涡轮小喷、3 秒氮气、加速带、星糖金币、出界减速、复位；AI 对手（内线走位、避让、橡皮筋、三档难度）
- **追尾相机**：根据「当前切线 + 前方 15m 切线」提前转向，入弯时卡丁车与前方赛道始终留在画面中央；加速时后拉 + FOV 拉伸，漂移有轻微侧倾；切换赛道 / 回到菜单时镜头直接就位，不再穿过布景
- **全程序化音频**：5 首原创 BGM（菜单 + 4 条赛道专属曲目，含贝斯、琶音、主旋律、铺底与鼓组）、随速度变调的引擎循环、漂移胎噪循环与风噪循环；倒计时、起步、完美起步、漂移、集气升级、小喷、氮气、加速带、金币、受击、单圈、最后一圈、冲线与界面点击音效全部由 C# 实时合成（`AudioClip.Create`），首次点击 / 按键自动解锁 WebGL 音频
- **大厅 3D 舞台**（`LobbyScene.cs`，参考《跑跑卡丁车：漂移》的明亮樱花广场）：柔和午后光照（压低曝光避免刺眼）+ 粉色樱花树（程序化花团与弯干树枝）+ 蓝灰圆形广场与青色光环 + 草丛小花 / 路灯 / 遮阳伞 / 旗帜（Kenney 资源）+ 淡蓝雾化远景城市 + 飘落花瓣粒子；拟人化猫耳兜帽全身 Q 版角色与对应车手的彩色玩具赛车并排停在光环上，随车手切换刷新，镜头缓慢摇移；菜单胶囊 / 选择行统一深蓝卡片 + 自定义青蓝渐变主按钮，悬停高亮保持高对比
- **交互**：菜单四行 ◀ ▶ 圆形箭头（点击热区 58px）+ 点整行向后切换，赛道 / 模式（极速竞速 / 计时挑战 / 星糖大奖赛，索引与比赛逻辑一一对应）/ 车手 / 难度全部即时生效；比赛中按 `Esc` / `P` 或点右上角圆形「暂停」随时暂停（继续 / 再来一局 / 返回大厅 + 音量滑杆），点「退出」直接返回大厅，再开一局正常重置
- **清爽卡通 HUD**（`HudUI.cs`，参考《跑跑卡丁车：漂移》的界面语言）：深蓝半透明圆角卡片 + 青蓝渐变主按钮 + 青色小标题 + 白色粗体中文；**斜体数字图集**（`UI/digits.png`，0-9 与 `:.%/x-+`）统一绘制速度 / 计时 / 圈数 / 名次 / 百分比；比赛内左上角「名次 + 实时排名列表（车手色点 + 中文名，玩家行高亮）+ 小地图」，右上角「圈数 + 用时 / 最快圈」，底部中央「分段氮气槽 + 大码表 + 漂移提示」，右下角半透明玻璃圆形触控键（氮气就绪脉冲光圈），左下角体感条 / 左右触控键；倒计时为斜体大数字 + 青色下划线；结算面板（最终名次 / 最快圈 / 金币 + 中文车手名列表 +「再来一局 / 返回菜单」）
- **中文菜单**：大厅右侧四行选择器全部中文显示当前值（霓虹环城 / 极速竞速 · 3 圈 6 人 / 小焰 · 火箭起步 / 标准 · 势均力敌 …），左侧 ◀ 右侧 ▶ 圆形箭头按钮 + 圆点指示，点击箭头左右切换、点击整行向后切换；配中文横幅（完美起步！/ 第 2 圈 / 最后一圈！/ 撞车！/ 冲线！）；**体感激活时隐藏左右键**，圆形漂移 / 氮气 / 刹车按钮，无陀螺仪时回退为左右触控键；Kenney Future 字体用于英文回退文本
- **手感与暂停打磨**（`Juice.cs` + 下面的实现清单）：暂停面板（`暂停 / 继续比赛 / 再来一局 / 返回大厅` + 音乐 / 音效滑杆）、0.3s 暗场过场、横幅 / 名次 / 圈数 / 氮气槽弹跳动效、拾取星屑爆发与「+ 能量 / + 加速！」漂浮字、GO / 完美起步 / 最后一圈 / 冲线里程碑（闪白 + 星屑 + 震动 + 音效）、撞车顿帧与相机震动、氮气充满三连音与「氮气已满！」呼吸提示、车手随动（点头 / 侧倾 / 甩头）、每张赛道专属的调色板环境浮尘
- `Assets/Resources/UI/`：`digits.png` 数字图集、`ui_card / ui_glass / ui_cta / ui_btn_dark / ui_btn_yellow / btn_round / btn_round_dark / petal` 等界面贴图，以及 80+ 张中文标签贴图（白字粗体 / 青色小标题 / 白字横幅，含菜单中文选项值、箭头、车手名、提示、暂停 / 继续 / 再来一局 / 返回大厅 / 音乐 / 音效 / 氮气已满！/ + 能量 / + 加速！ / 出发！ 等）；`Assets/Resources/Fonts/`：Kenney UI Pack 字体；`Assets/Resources/Mats/`：着色器材质资源（MARSZM80/Toon、MARSZM80/UnlitVertex 及内置 Unlit / Sprites）；`Assets/Resources/Kenney3D/`：6 套 Kenney CC0 3D 资源（约 100 个 FBX + 调色板贴图 + 许可文件）
- `Assets/WebGLTemplates/Portal/index.html`：自定义全屏加载模板（铺满 iframe、无 Unity 页脚）
- `Assets/Editor/BuildWebGL.cs`：`MARSZM80 → Build WebGL` 一键构建，自动补全材质与 UI 贴图导入设置，清空并重新输出到 `source/play/star-sugar-rush/unity-build/`

### 5. 手感与暂停打磨（craft 升级）

> 对照 `craft-game-floors` 等 Unity 工艺技能清单逐项补齐：暂停 / 游戏外壳、100ms 反馈、里程碑瞬间、过场与音频闪避。

- **暂停 / 游戏外壳**（`GameManager.TogglePause` + `HudUI.DrawPause`）：比赛中按 `Esc` / `P` 或点右上角圆形「暂停」按钮 → `Time.timeScale = 0` 冻结世界，深蓝遮罩 + 居中卡片 0.2s 淡入：`暂停` 标题、**音乐 / 音效音量滑杆**（点按 / 拖动即时写入 `AudioHooks.MusicGain / SfxGain` 静态增益层，0–100%）、青蓝主按钮「继续比赛」、次按钮「再来一局 / 返回大厅」；暂停时音乐与循环音自动闪避 −6dB（`SetDucked / UpdateDuck`）；右上角暂停 / 退出按钮在小屏放大为 74 虚拟像素（约 40 CSS px）易点按，暂停面板在小屏同步放大
- **0.3s 暗场过场**：开始比赛 / 重开 / 返回大厅时 `HudUI.Transition()` 全屏深蓝淡出；`HudUI.Flash()` 在 GO、完美起步、最后一圈、冲线时白闪；过场与暂停过渡全部使用未缩放时间，`timeScale = 0` 时照常流动
- **拾取反馈（<100ms 可见 + 可听）**：加速带 → 车身 `Pop(0.2)` 1→1.25→1 弹性放大 + 8 颗星屑爆发 + 相机轻震 + FOV 脉冲 + 「+ 加速！」漂浮字 + 音效；星糖金币 → `Pop(0.16)` + 星屑粉色爆发 + 「+ 能量」漂浮字（世界坐标投影到 HUD 上浮渐隐）+ 金币音；氮气充到 100% → 槽体整条弹跳 + 金色「氮气已满！」呼吸提示 + 三连音 `nitrofull` + 12 颗星屑
- **里程碑瞬间**：倒计时 3→2→1（修正了 0.25s 缓冲导致的 "4"），GO 时「出发！」OutBack 弹出 + 白闪 + 22 颗星屑；完美起步额外震动 + FOV 脉冲 + 16 颗星屑；最后一圈 / 冲线各带白闪、星屑与（冲线时）62 颗双色星屑庆祝 + 相机震动；横幅统一 OutBack 弹出 + 柔光条展开 + 末尾淡出
- **命中顿帧与屏幕震动**：撞车时 65ms 顿帧（`timeScale = 0.08` 后恢复）+ 0.22 振幅衰减震动 + 车手 / 车身反馈；震动只作用于相机，不污染逻辑
- **HUD 微动效**：名次数字变化弹跳（第一名金色）、圈数变化弹跳、氮气槽平滑填充、能量满时槽体与提示字呼吸、结算标题与最终名次 OutBack 弹出；`Juice.cs` 统一提供 `Ease.OutCubic / OutBack / OutElastic / InOutCubic / Pulse`
- **车手次要动作 / 环境浮尘**：驾驶位车手随加速点头、过弯侧倾、漂移甩头、拾取弹起（`Kart.UpdateVisual`）；比赛中相机前悬浮至多 70 颗该赛道调色板微光尘粒（`GameManager.BuildMotes`，取赛道两个强调色中点，仅比赛中显示）；被超 AI 车贴近镜头时按 8.8m 渐变缩小到最低 18%
- **音频细节**：音效播放带 ±3% 音高微扰避免机械重复；所有音乐 / 音效 / 循环音统一经过静态增益层与暂停闪避

### 6. 移动端竖屏 HUD 与 iOS 触控修复

- **竖屏紧凑 HUD**（`HudUI.cs`，`vw < 860` 自动启用）：顶部一排「名次 / 圈数 / 用时·最快圈 / 暂停 / 退出」不再互相叠压；左列实时排名列表、右列小地图分居两侧；码表与氮气槽移到下方左右触控区之间的空域；左下左右键与右下「氮气 / 刹车 / 漂移」按弧形错开且互不重叠；结算面板在窄屏改为摘要两行 + 「再来一局 / 返回菜单」上下堆叠；暂停面板沿用放大的小屏版；菜单品牌卡按可用宽度收窄。横屏布局与窄桌面窗口同样兼容。
- **触控尺寸**：横屏小屏暂停 / 退出按钮维持 74 虚拟像素，紧凑竖屏 56–62（约 50–57 CSS px），点击热区再外扩 5；所有触控键保留 ≥ 60 CSS px 的圆形主体，满足拇指点按。
- **提示不再遮挡游戏**：WebGL 模板加入 `env(safe-area-inset-*)` 安全区留白（避开刘海 / 圆角 / Home 指示条），移除此前压在触控键与「开始比赛」按钮上的 `#rotate-note` 悬浮胶囊；改由 Hexo 游戏页在竖屏时于游戏画面**上方**显示一条 26px 提示条（`stage-rotate-tip`：「横屏游玩更带感 · 旋转手机视野更完整，陀螺仪将自动接管转向」），不占画面、不压控件；iOS Safari 不支持对 div 全屏时自动隐藏无效的「全屏游玩」按钮。
- **iOS 触控崩溃修复（Unity 6000.7 的 JSPI 回归 UUM-164207）**：该版本在支持原生 JSPI 的浏览器（iOS Safari / Chrome）中，每次触摸都会在 `touchEventHandlerFunc` 内抛出 `SuspendError: trying to suspend without WebAssembly.promising` 并弹出 Unity 错误框。WebGL 模板在加载 Unity 之前移除 `WebAssembly.promising` 与 `WebAssembly.Suspending`，让引擎自动回退到自带的模拟 Asyncify 路径，触摸输入恢复正常；同时监听 `pageshow`，遇到 bfcache 恢复时整页重载，避免恢复半挂起的 wasm 状态。
- **验证**：无头 Chrome 触控仿真稳定复现原 `SuspendError`；修复后竖屏 440×740@2x 与横屏 844×390 两台手机视口均可用真实 touch 事件完成「点开始 → 倒计时 → 比赛 → 点暂停 → 点继续」全流程，控制台无错误。

### 7. 第二部作品《钢铁防线》（经典坦克大战 · Unity 2D 像素）

- **玩法**：向 8-bit 经典坦克大战致敬的原创 2D 像素射击——13×13 棋盘战场、底部雄鹰基地、每关 16–20 辆敌军（场上最多 4 辆）。
  砖墙按四分之一逐块击碎，钢墙需三级火力洞穿；水面阻挡履带、树林隐蔽行踪、冰面惯性滑行；敌军按轻型 / 快速 / 火力 / 重甲（4 血变色）四类。
  每关 3 辆闪烁奖励坦克掉落 6 种道具：火力星、护盾头盔、时间冻结、堡垒钢铲、全屏手雷、增援坦克。
  6 张手工战区（翠谷前线 / 黄沙要塞 / 霜原防线 / 霓虹夜港 / 熔炉工厂 / 极光雪岭）配 6 套调色板，循环后持续加难。
- **模式与操作**：单人闯关（新兵 / 老兵 / 地狱）与双人同屏合作（各自 3 条命、独立分数与火力）。1P 方向键 + Space/J，2P WASD + F；
  触屏设备自动显示左侧虚拟方向区与右侧开火键，支持双指同时移动 + 连发；Esc / P 或右上角按钮暂停并调节音乐 / 音效音量。
- **画面**：全部像素美术在 Unity 运行时由 C# 逐像素生成（`TankArt.cs`）——地面、砖块 16 种残块掩码、钢墙、水 3 帧、树冠、冰面、
  完好 / 损毁雄鹰基地、四向坦克（履带 2 帧 + 奖励闪烁白热变体）、子弹、枪口焰、护盾环、爆炸 6 帧、星屑、6 种道具卡、
  光晕 / 暗角 / 扫描线；标题界面为「吸引模式」：真实关卡上两辆坦克巡逻曳光，配蓝图网格；HUD 为军事风深蓝钢制面板
  （横屏侧栏：关卡 / 敌军图标矩阵 / 1P·2P 分数 / 生命 / 火力星 / 道具倒计时 / 作战提示卡；竖屏自动切换单行顶栏 + 居中大战场）。
- **手感与反馈**：转向前自动对齐通道中心、逐轴 AABB 碰撞与子弹子步进；击毁敌军 40ms 顿帧 + 震屏 + 爆炸帧 + 碎片粒子 + 得分飘字；
  重甲受击逐级变色闪白；拾取道具星屑环爆 + 飘字 + 音效；关卡幕布 STAGE 01 开合；GO「开火！」/ 最后一批敌军 / 基地告急 / 胜利 / 失败横幅 OutBack 弹出；
  暂停 0.18s 变暗面板 + 音量滑杆 + 闪避 −6dB；最高分持久化到 PlayerPrefs。
- **音频**：`TankAudio.cs` 实时合成 3 首原创芯片进行曲 / 战斗 BGM 与 16 个像素街机音效（射击、砖 / 钢命中、大小爆炸、道具、冻结、过关、失败等）。
- **工程**：独立 Unity 工程 `unity-tank/`（与 `unity/` 星糖飞车共用最小 WebGL 模块清单），`MARSZM80 → Build Tank WebGL` 一键输出到
  `source/play/steel-vanguard/unity-build/`；模板同样内置 JSPI 触控回归修复、安全区与 bfcache 重载；详情见 [`unity-tank/README.md`](unity-tank/README.md)。
- **首页大厅「按作品切换」改造**：Hero 保留双作轮播舞台（星糖飞车 / 钢铁防线）；作品列表下方新增**吸顶作品切换条**（`#showcase`）——选择某部作品后，下方只展示该作品的世界 / 玩法 / 操控三个章节：
  星糖飞车 → 四重赛道世界 + 四大漂移玩法 Tab（实机画面切换）+ 键盘 / 触屏 / 体感手机演示；钢铁防线 → 六大战区主题卡片 + 四大坦克玩法 Tab（战场画面切换）+ 键盘单人 / 双人合作 / 触屏操控卡片（含 CSS 像素坦克与虚拟按键演示）。
  Hero 切换、切换条、内容面板、导航（星糖飞车 / 钢铁防线 / 操控）与作品卡「先看看玩法」入口全部联动；支持 `/?game=steel-vanguard#showcase` 深链直接定位，滚动到内容区时切换条保持吸顶，手机端自动变为双列紧凑切换按钮。

### 8. Kenney.nl 免费 CC0 资源
- **Particle Pack**：`source/play/star-sugar-rush/assets/kenney/particles/`（25 张贴图，用于漂移白烟、火花、星糖爆裂、尾焰余烬的着色粒子）
- **Game Icons**：站点特性 / 功能图标
- **3D 套件**（Unity 工程 `Assets/Resources/Kenney3D/`，已替换为 Toon 材质接入游戏）：**Toy Car Kit**（卡丁车 / 雪糕筒）、**City Kit (Commercial)**（霓虹环城高楼）、**Food Kit**（蜜糖森林甜点、灯会小吃）、**Holiday Kit**（极光雪原雪景 / 圣诞树 / 拐杖糖 / 宫灯）、**Fantasy Town Kit**（灯会集市摊位 / 花树 / 喷泉）、**Racing Kit**（看台 / 旗帜 / 帐篷）
- **Car Kit**：`kart-oobi / oodi / ooli / oopi / oozi / race` 模型与贴图（保留在 `Assets/Resources/Kenney/CarKit/` 备用）
- **UI Pack**：Unity 工程中的 `KenneyFuture.ttf` / `KenneyFutureNarrow.ttf` 界面字体，以及圆形按钮 / 圆点等界面贴图参考
- 以上均为 CC0，许可证原文已随资源一同存放；页脚与 README 均已致谢。

---

## 🎨 美术圣经（Art Bible）

- **风格宣言**：明亮、圆润、有弹性的「糖果玩具赛道」——所有物体都像被手心捂热的软糖 / 搪胶玩具，没有尖锐棱角；界面像《跑跑卡丁车：漂移》一样干净清爽，用深蓝卡片托住高饱和赛道。
- **调色板**（单一事实来源：`GameData.Tracks[].accent / accent2 / accent3` 与 `GameData.KartColors[]`）：

  | 色值 | 用途 |
  | --- | --- |
  | `#FF5E3A` | 小焰主色 / 暖色强调 |
  | `#FF9ECB` | 蜜桃粉 / 霓虹与灯会强调、樱花 |
  | `#5CEBFF` | 青蓝主按钮、氮气、UI 高亮 |
  | `#FFDF6B` | 星糖金币、氮气充满、第一名 |
  | `#4B3A7A` | 霓虹夜空 / 深蓝暂停遮罩与环境暗部 |
  | `#FFE7D6` | 暖白高光、卡片文字、粒子高光 |
  | `#FFE46B` | 漂浮提示金（+ 加速！/ 氮气已满！） |

- **色彩比例**：60% 主题中间调（天空 / 路面 / 布景）+ 30% 深蓝卡片与暗部 + 10% 高亮强调（青蓝、金、粉）。
- **光照情绪**：每张地图一套「暖主光 + 冷环境光」——霓虹环城紫夜粉霓虹、蜜糖森林晴日糖果色、云上灯会暖橙灯火、极光冰原蓝青极光；光只用来塑造圆润体积，不追求写实。
- **角色**：大头 Q 版 + 猫耳兜帽 + 粗眉大眼 + 腮红，全身两段色调（主色车身 / 对比围巾），始终有可一眼识别的剪影与随动次要动作。
- **反馈原则**：任何可见状态变化在 100ms 内同时给出「可见 + 可听」反馈；粒子只用调色板颜色，禁止默认白 / 灰；数字与横幅永远缓动弹出，不硬切。

## 🕹 游戏玩法（星糖飞车）

- **4 条原创主题赛道**：霓虹环城（新手）、蜜糖森林（连续 S 弯）、云上灯会（连续变向）、极光冰原（高速长弯）——Unity 版每条都有专属贴图、布景、天空穹顶与配乐。
- **6 位可选 Q 版车手**：小焰（火箭起步）、薄荷、星野、团子、黑酷、蜜桃。
- **核心手感**：完美起步、漂移集气（0.45s 黄 / 1.05s 粉）、涡轮小喷、N₂O 氮气、加速带、星糖金币、碰撞与复位。
- **3 种模式**：极速竞速（3 圈 6 人）、星糖大奖赛（2 圈 6 人快节奏冲刺）、计时挑战（单人 3 圈刷最快圈）。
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

## 🛡 第二部作品《钢铁防线》怎么玩

- **目标**：守住底部雄鹰基地并消灭每关全部敌军；基地中弹或两位玩家生命耗尽即失败。
- **地形**：砖墙可打穿四角、钢墙需三级火力、水面拦车不拦弹、树林藏身、冰面打滑。
- **道具**：闪烁奖励坦克掉落——★火力（1 加速 / 2 双发 / 3 破钢）、头盔护盾 10s、时钟冻结 8s、钢铲加固基地 15s、手雷清场、+1 生命。
- **关卡**：6 张手工战区循环，敌军强度与数量随难度和轮次提升；过关奖励 200×关卡 + 无伤 500。
- **操作**：见上表；手机竖屏自动使用紧凑顶栏布局，横屏使用侧栏 + 左右分置的触控区，全部控件带安全区留白。

---

## 🧱 项目结构

```
_config.yml                  Hexo 主配置（主题 portal，skip_render play/**）
package.json                 Hexo 8 + 生成器 + 构建/自检脚本
scripts/games-generator.js   数据驱动：为 games.yml 中每部游戏生成 /games/<slug>/ 与 404
tools/build-site.mjs         hexo clean + generate，并把 public/ 同步到仓库根目录供 Pages 托管
tools/check.mjs              全量自检（数据 / 生成 / 同步 / 体感 / Kenney / Unity / 文档）
source/
  _data/games.yml            游戏目录（星糖飞车 + 钢铁防线；新增游戏只改这里 + 放入 play 构建）
  _data/home.yml             首页大片式模块的文案与配置
  play/star-sugar-rush/      Unity WebGL 构建（unity-build/）+ Web 预览回退构建
  play/steel-vanguard/       第二部作品《钢铁防线》Unity 2D WebGL 构建（unity-build/）
themes/portal/               Hexo 主题
  layout/                    layout / index / game / 404 + 导航页脚 partial
  source/css/portal.css      全站视觉与响应式
  source/js/portal.js        交互：滚动显现、作品悬停视频、玩法 Tab、手机体感演示、全屏等
  source/images|videos/      游戏截图、演示短片（MP4）、Kenney 图标
unity/                       Unity 6 工程 · 星糖飞车（Assets/Scripts、Plugins/WebGL、WebGLTemplates/Portal、Editor、Kenney 资源、README）
unity-tank/                  Unity 6 工程 · 钢铁防线（程序化像素美术 TankArt / 战斗 TankGame / HUD TankHud / 音效 TankAudio、README）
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

- 《星糖飞车 / STAR SUGAR RUSH》的世界观、角色、赛道、界面、Unity 工程与 Web 预览实现均为本项目原创；玩法上向前辈街机卡丁车与 Q 版竞速游戏致敬，界面布局与角色气质参考《跑跑卡丁车：漂移》（KartRider: Drift）的明亮卡通风格，不含任何第三方作品的美术、名称或商标素材。
- 粒子贴图、图标、界面字体与 3D 场景 / 车辆资产来自 **Kenney.nl** 的免费 CC0 资源（Particle Pack / Game Icons / UI Pack / Toy Car Kit / City Kit Commercial / Food Kit / Holiday Kit / Fantasy Town Kit / Racing Kit / Car Kit），感谢 Kenney 对独立游戏社区的无私贡献。
- 全部配乐与音效由 `AudioHooks.cs` 实时合成，未使用任何第三方音频素材。
