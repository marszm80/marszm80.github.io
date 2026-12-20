# 钢铁防线 · STEEL VANGUARD（unity-tank）

《钢铁防线》是作品集里的第二部原创游戏：参考 Unity Learn 官方课程
[Tanks: Make a battle game for web and mobile](https://learn.unity.com/course/tanks-make-a-battle-game-for-web-and-mobile)
玩法重新设计的 **3D 等轴坦克对战**（悬浮海岛竞技场、四款坦克、三张主题战场、蓄力弧线炮击、先取 3 回合）。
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
    Editor/BuildWebGL.cs          一键构建：MARSZM80 → Build Tank WebGL（补全 UI 贴图 / 字体导入设置、生成 Materials、创建引导场景并输出到 source/play/steel-vanguard/unity-build）
    Scripts/
      GameBootstrap.cs            运行时自动创建 TankGame（无需配置场景）
      TankData.cs                 3D 对战数据：四款坦克（速度 / 转向 / 火力 / 装甲 / 蓄力 / 装填 / 爆炸半径）、
                                  三种对战编成、三档 AI 难度、三张主题战场（掩体布局 / 配色 / 光照 / 环境色）、四种补给、出生点
      TankModels.cs               程序化 3D 模型工坊：竞技场海岛（平台 / 地面色斑 / 护栏 / 掩体 / 场外装饰）、
                                  四款坦克车体 + 炮塔（1P / 2P / 敌军三套涂装）、补给模型、可复用圆形辉光网格
      MeshKit.cs                  通用建模工具箱（从星糖飞车复用）：超椭球、旋转体、圆环、胶囊、切面宝石、挤出多边形、MeshBuilder 顶点色合批
      TankGame.cs                 主控：菜单 / 回合流程（Menu → RoundIntro → Playing → RoundEnd → MatchEnd）、
                                  坦克驾驶与碰撞、蓄力炮击、抛物线炮弹、范围爆炸、AI（索敌 / 预判 / 避障 / 蓄力 / 抢补给）、
                                  补给与增益、粒子 / 爆炸 / 彩带特效、动态取景 3D 摄像机与震屏、音频循环、多点触控摇杆与蓄力键、弹道预测
      TankHud.cs                  IMGUI 渲染：菜单（卡片 + 状态条 + 属性条 + 点击 / 方向键切换）、世界空间血条 / 护盾条 / 蓄力条 /
                                  弹道预览点与落点光圈 / 飘字、回合比分板、开场与回合胜负横幅、触控摇杆与开火键、暂停（音量滑杆）、结算、
                                  程序化圆形贴图（SStep 抗锯齿圆 / 环 / 柔光点）
      TankAudio.cs                全程序化音频：3 首原创 BGM（title / battle_a / battle_b）、引擎与蓄力循环音、15 个音效
                                  （ui / select / go / cannon / explosion / explode_small / clank / hit / pickup / spawn / round_win / round_lose / match_win / match_lose）、音量增益层与暂停闪避
      Ease.cs                     缓动工具（OutCubic / OutBack / OutElastic / Pulse）
    Shaders/
      M80Toon.shader              卡通 Toon 着色（双段明暗 + 高光 + 边缘光 + 全局环境色 _M80Ambient）
      M80UnlitVertex.shader       无光顶点色（爆炸碎片 / 彩带）
      M80Glow.shader              半透明顶点色辉光（地面光环、护盾泡、烟尘、补给光池）
    Resources/Mats/               构建时生成的材质资源：Toon.mat / UnlitV.mat / Glow.mat
    Resources/UI/                 logo.png、9-slice 面板 / 按钮（panel / panel_light / panel_dark / btn_amber / btn_steel）、Labels/*.png 中文标签
    Resources/Fonts/              Kenney Future / Kenney Future Narrow（CC0，附许可文件）
    Plugins/WebGL/TankBridge.jslib    M80_SmallScreen / M80_IsTouch
    WebGLTemplates/Portal/index.html  自定义加载页（UNITY 3D）+ JSPI 触控回归修复（UUM-164207）+ bfcache 重载 + 安全区留白
```

## 玩法规则

- **流程**：菜单选择「对战编成 · 作战难度 · 坦克 · 战场」→ 回合开场（坦克降落动画 + 1.55s 倒计时）→ 对战 →
  一方全部阵亡即回合结束（慢动作 + 胜负横幅）→ 先取 **3 回合**者赢得整场对战 → 结算面板。
- **编成**：单人 1v1（1v1 时敌军镜像玩家坦克）、单人 1v3（敌军为游隼 / 蜂刺 / 铁砧，血量 ×0.70、伤害 ×0.62）、
  双人 2v2（1P 与 2P 友军，敌军为游隼 / 铁砧，血量 ×0.84、伤害 ×0.80）。小屏触控设备禁用双人编成。
- **坦克**：
  | 坦克 | 速度 | 转向 °/s | 单发伤害 | 生命 | 蓄力 s | 装填 s | 爆炸半径 |
  | --- | --- | --- | --- | --- | --- | --- | --- |
  | 游隼 FALCON | 8.4 | 168 | 52 | 150 | 0.55 | 0.82 | 3.0 |
  | 铁砧 ANVIL | 6.4 | 132 | 70 | 225 | 0.70 | 0.95 | 3.3 |
  | 重锤 HAMMER | 4.6 | 98 | 100 | 300 | 0.95 | 1.15 | 3.8 |
  | 蜂刺 STING | 6.0 | 142 | 86 | 175 | 0.50 | 0.90 | 3.1 |
- **蓄力炮击**：按住开火键蓄力（0 → 1），松开时以 水平初速 = Lerp(minForce, maxForce, charge)、竖直初速 4.6 发射；
  炮弹受 11.5 的重力沿弧线飞行；蓄力时坦克减速到 64%、转向 ×0.84。弹道预测点与落点光圈实时显示预计落点（会在掩体处截断）。
- **伤害**：爆炸对半径内所有坦克结算——`有效距离 = max(0, 距离 − 1.05)`，在爆炸半径内则 `伤害 = 基础 × (1 − 0.62 × 有效距离 / 半径)`；
  直接命中 ×1.12，自伤与友军 ×0.5，护盾期间完全吸收（带格挡特效）。单发伤害最少 5。
- **补给**（击毁坦克掉落，最多同时 3 个，14 秒后消失，最后 3 秒闪烁）：装甲修复（+35% 生命）、护盾（7 秒）、速射（装填 ×0.42，8 秒）、引擎超频（速度 ×1.38，8 秒）。
- **AI**：选最近敌人 + 预判提前量（`lead × 0.8s` 目标速度），瞄准误差 / 转向倍率 / 蓄力质量 / 开火间隔随难度变化；
  需要蓄力时按住开火键直至达到目标蓄力且大致对准后松开；保持约 10.5 单位的中距离（过远前进、过近倒车）；
  前方被掩体阻挡时比较左右净空后倒车转向；靠近护栏时朝场心转；血量或护盾需要时会优先去捡近处补给。

## 操作

| 场景 | 键盘 | 触屏 |
| --- | --- | --- |
| 1P 驾驶 | W / S 前进后退 · A / D 转向（单人模式方向键同样可用） | 左下虚拟摇杆（动态出现：上下前后 · 左右转向） |
| 1P 开火 | 按住 Space 蓄力，松开炮击（单人模式左 Ctrl / Enter 亦可） | 右下「开火」按住蓄力，松开炮击 |
| 2P（2v2） | 方向键驾驶 · Enter / 右 Ctrl 蓄力炮击 | 不提供（小屏禁用双人编成） |
| 菜单 | ↑↓ / W S 选择 · ←→ / A D 切换 · Enter / 空格 开战 · 鼠标点击行与箭头 | 点按选项值或左右箭头切换 · 点「开始战斗」 |
| 暂停 | Esc / P 或右上角暂停按钮 | 右上角暂停按钮 |
| 结算 | Enter 再战 · Esc 返回主菜单 · 或点按钮 | 点「再战一局」/「返回主菜单」 |

## 手感与反馈

- 回合开场：坦克从空中落到出生点（OutCubic 下落 + OutBack 缩放）、「回合 N」横幅 + 模式名，GO 时「开火！」OutBack 弹出并闪白。
- 炮击：炮管后坐位移、炮口闪光 + 烟尘 + 火星、炮弹拖尾光点、震屏（随蓄力增强）、镜头微顿。
- 爆炸：白黄核心闪光 + 双层地面冲击环 + 地面光斑 + 火焰团 + 烟雾 + 抛射碎片 + 火星；击毁坦克触发二次爆炸、0.16s 慢动作、强震屏并掉落补给。
- 受击：血条缩短并转红、飘出伤害数字、坦克脚下光环闪白、火花四溅；护盾格挡有蓝色环爆与「护盾」浮字。
- 镜头：透视等轴 3D 摄像机（FOV 34°、俯角 40°），按所有存活坦克的屏幕包围解析计算所需距离并平滑跟随，自动避开顶部分数板与底部提示区；
  菜单中缓慢摆动并跟随演示战，按卡片宽度把画面主体偏移到卡片右侧。
- 界面：菜单卡片含 Logo、副标题、四行选择器（带左右箭头与悬停 / 选中高亮）、坦克三项属性条（切换时带回弹动画）、开战按钮；暂停 / 结算面板带滑入淡入。

## 构建与验证

```bash
cd unity-tank
/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -quit -projectPath "$(pwd)" \
  -executeMethod Marszm80.SteelVanguard.EditorTools.BuildWebGL.Build \
  -logFile /tmp/unity-tank-build.log
# 成功日志：[MARSZM80] Tank WebGL build succeeded -> .../source/play/steel-vanguard/unity-build
```

构建后回到仓库根目录运行 `node tools/build-site.mjs && node tools/check.mjs`，再把 `source/`、`play/`、`games/` 等生成产物一起提交即可上线。
