# 钢铁防线 · STEEL VANGUARD（unity-tank）

《钢铁防线》是作品集里的第二部原创游戏：向 8-bit 经典坦克大战致敬的 **2D 像素射击**。
使用 **Unity 6000.7.1f1 + WebGL Build Support** 构建，产物位于：

```
source/play/steel-vanguard/unity-build/
  index.html / Build/unity-build.{loader.js,data.unityweb,framework.js.unityweb,wasm.unityweb}
```

`source/_data/games.yml` 中 `steel-vanguard.playUrl` 指向该构建；游戏页 `/games/steel-vanguard/` 以 iframe 嵌入。

## 工程结构

```
unity-tank/
  Assets/
    Editor/BuildWebGL.cs          一键构建：MARSZM80 → Build Tank WebGL（自动补全 UI 贴图导入设置并输出到 source/play/steel-vanguard/unity-build）
    Scripts/
      GameBootstrap.cs            运行时自动创建 TankGame（无需配置场景）
      TankData.cs                 13×13 棋盘 / 6 张手工战区 / 6 套主题调色板 / 敌军与道具表 / 三档难度 / 敌军队列生成
      TankArt.cs                  程序化像素美术：地面、砖块 16 掩码、钢墙、水 3 帧、树、冰、雄鹰基地（完好/损毁）、
                                  四向坦克（履带 2 帧 + 奖励闪烁变体）、子弹、炮口焰、护盾、爆炸帧、星屑、道具卡、光晕/暗角/扫描线
      TankAudio.cs                全程序化音频：3 首原创芯片 BGM（title / battle_a / battle_b）+ 16 个音效、音量增益层、暂停闪避
      TankGame.cs                 主控：状态机（Menu/Intro/Playing/Clear/GameOver/Paused）、关卡与出生流程、玩家 1P/2P、
                                  键鼠 + 多点触控输入、敌军 AI、道具与碰撞、计分 / 最高分、暂停
      TankGame.Combat.cs          战斗层：瓦片/四分之一砖块碰撞、坦克通道对齐移动、子弹与互撞、击杀、基地、道具、粒子/浮字/震屏
      TankHud.cs                  IMGUI 渲染：标题菜单（吸引模式战场 + 选择器）、末尾帧像素战场、侧栏/顶栏 HUD、暂停面板、结算、触控控件
      TankLayout.cs               720 高虚拟坐标系的响应式布局（横屏侧栏 / 竖屏顶栏 + 虚拟方向区与开火键）
      Ease.cs                     缓动工具（OutCubic / OutBack / OutElastic / Pulse）
    Plugins/WebGL/TankBridge.jslib    M80_SmallScreen / M80_IsTouch
    WebGLTemplates/Portal/index.html  自定义加载页 + JSPI 触控回归修复（UUM-164207）+ bfcache 重载 + 安全区留白
    Resources/UI/                  logo.png、9-slice 面板/按钮（panel / panel_light / panel_dark / btn_amber / btn_steel）、Labels/*.png 中文标签
    Resources/Fonts/               Kenney Future / Kenney Future Narrow（CC0，附许可文件）
```

## 玩法规则（经典坦克大战）

- **目标**：守住底部雄鹰基地，击退每关 16–20 辆敌军；基地被击中或全员生命耗尽即失败。
- **地形**：砖墙可按四分之一逐块击碎（带破口描边），钢墙需三级火力（3 颗星）才能击穿；水面阻挡坦克但子弹可过；
  树林覆盖坦克与子弹；冰面让坦克带惯性滑行。
- **敌军 4 类**：轻型（100 分）、快速紫（200 分）、火力红（300 分，速射高速弹）、重甲（400 分，4 血并随血量变色：绿→黄→橙→红）。
  场上最多 4 辆，敌军会绕墙贴近基地或追击玩家并对齐开火；每关第 5 / 11 / 倒数第 2 辆为闪烁奖励坦克。
- **6 种道具**（奖励坦克掉落，16 秒后消失，末尾闪烁）：火力星（1 级加速弹、2 级双发、3 级破钢）、护盾头盔（10 秒无敌）、
  时间冻结（8 秒定身）、堡垒钢铲（基地砖墙变钢墙 15 秒，结束前闪烁警告）、全屏手雷、增援坦克（+1 生命）。
- **战区**：翠谷前线 / 黄沙要塞 / 霜原防线 / 霓虹夜港 / 熔炉工厂 / 极光雪岭 6 张手工地图与主题调色板，之后循环并提高敌军强度。
- **模式**：单人闯关（新兵 / 老兵 / 地狱）、双人同屏合作（各自 3 条命、独立分数与火力）。
- **计分**：击毁敌军 + 过关奖励（200×关卡 + 无伤 500「铁壁防守」）；最高分写入 PlayerPrefs 并在再次打开时保留。

## 操作

| 场景 | 键盘 | 触屏 |
| --- | --- | --- |
| 1P 移动 | 方向键 / WASD | 左侧虚拟方向区（按住滑动，4 向吸附） |
| 1P 开火 | Space / J（按住连发） | 右侧「开火」按钮（按住连发，支持与方向区双指同时） |
| 2P 合作 | 2P：WASD 移动、F / 右 Shift 开火 | 不提供（小屏强制单人） |
| 菜单 | ↑↓ / W S 选择 · ←→ 切换 · Enter / 空格 开战 | 点按选项切换 / 点击「开始战斗」 |
| 暂停 | Esc / P 或右上角暂停按钮 | 右上角暂停按钮 |

## 手感与反馈

- 玩家转向时自动对齐通道中心（6 格/秒）并逐轴碰撞，冰面带 0.5 秒衰减滑行；输入缓冲 + 按住连发。
- 拾取道具：星屑环形爆发 + 轻微闪白 + 世界坐标漂浮中文提示（火力提升！/ 护盾启动！…）+ 专属音效。
- 击毁敌军：小顿帧（40ms）+ 相机震动 + 2 帧以上爆炸精灵 + 火花/烟尘粒子 + 得分飘字；重甲受击逐级变色并闪白。
- 里程碑：关卡幕布 STAGE 01（柱状幕布开合 + 舞台编号）、GO「开火！」OutBack 横幅、最后一批敌军警报、基地告急、
  过关 / 铁壁防守、任务失败结算（分数 / 历史最高 / 抵达关卡 / 击毁敌军逐条弹出）。
- 标题界面为吸引模式：真实关卡地图上两辆坦克巡逻与曳光弹，叠加蓝图网格与暗角。
- 暂停面板（深色遮罩 + 未缩放淡入）：音乐 / 音效滑杆实时生效，继续战斗 / 重新开始 / 返回主菜单，音频闪避 −6dB。
- 触屏提示：现在由 Hexo 游戏页在画面上方显示不遮挡的提示条，并保留安全区 `env(safe-area-inset-*)` 留白。

## 构建与验证

```bash
cd unity-tank
/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -quit -projectPath "$(pwd)" \
  -executeMethod Marszm80.SteelVanguard.EditorTools.BuildWebGL.Build \
  -logFile /tmp/unity-tank-build.log
# 成功日志：[MARSZM80] Tank WebGL build succeeded -> .../source/play/steel-vanguard/unity-build
```

本地预览：在仓库根目录 `python3 -m http.server 8125 --bind 127.0.0.1`，
访问 `http://127.0.0.1:8125/source/play/steel-vanguard/unity-build/index.html`；
或 `node tools/build-site.mjs && node tools/check.mjs` 后打开 `games/steel-vanguard/index.html`。

无头 Chrome 验证记录（均无控制台异常）：
- 桌面 1440×900 / 1600×900：菜单、开场幕布、战斗、暂停、继续、返回主菜单、最高分与敌军 AI 行为。
- 手机竖屏 440×740@2x 与横屏 844×390：真实 touch 事件完成点开始、双指（方向区上滑 + 按住开火）、暂停与继续；
  顶栏 / 侧栏无重叠，按钮触控目标约 55–150 CSS px。
- 触控模拟下验证 Unity 6000.7 JSPI 回归（UUM-164207）修复：模板在加载前移除 `WebAssembly.promising / Suspending`，
  触控不再抛 `SuspendError`。
