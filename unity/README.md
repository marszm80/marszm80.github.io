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

### 程序化建模与卡通渲染
- `MeshKit.cs`：Q 版建模工具箱
  - 基础体：`SuperEllipsoid`（e=1 球、e≈0.36 圆角方垫、e≈0.86 软蛋 / 云朵）、`Lathe` / `LatheEven`（旋转体，Catmull-Rom 母线 + 等弧长 UV）、`Torus`、`Capsule`、`Cone`（软圆锥）、`Flame`（水滴火苗）、`Gem`（切面冰晶，硬边平面法线）、`Extrude`（带倒角的多边形挤出，支持星形 / 心形 / 三角旗）
  - 轮廓与路径：`StarPts`、`HeartPts`、`FanPts`、`CirclePts`、`SmoothClosed`、`Curve`（三维 Catmull-Rom）、`Arc`
  - `MeshBuilder`：把任意数量的部件按矩阵 + 顶点色合并为单个网格（含法线矩阵逆变换、镜像翻面、解析法线管道 `AddTube` 平行输运扫掠、贴图 UV 平铺），每种模型 1 次 DrawCall
- `Assets/Shaders/M80Toon.shader`（材质 `Assets/Resources/Mats/Toon.mat`）：卡通双段明暗（硬/软边界可调）+ 阈值高光斑 + 菲涅尔边缘光 + 顶点色 / 贴图开关 + 线性雾 + `Cull Off` + `VFACE` 双面法线；环境光由 `Shader.SetGlobalColor("_M80Ambient", …)` 按赛道注入
- `Assets/Shaders/M80UnlitVertex.shader`（材质 `Assets/Resources/Mats/UnlitV.mat`）：顶点色无光照材质，用于灯球、霓虹招牌、星星金币、冰晶等发光部件

### 角色与车辆（`KartFactory.cs` + `Kart.cs`）
- **Q 版卡丁车**：低矮宽体圆润车壳（超椭球拼装）+ 前鼻锥 + 引擎盖拉花与星星徽章 + 圆管前后保险杠 + 侧箱 + 轮拱 + 尾翼（翼片 / 端板 / 双撑杆）+ 镀铬双排气管 + 车尾星徽与尾灯 + 带高光的大灯
- **外露大车轮**：独立网格（圆润轮胎 + 奶油色轮辋 + 车手色轮毂 + 5 颗螺栓），前轮 0.42m / 后轮 0.5m，随速度滚动、前轮随转向偏转 ±24°
- **大头 Q 版车手**：大脑袋 + 头盔（只盖头顶与后脑，脸部完整露出）+ 帽檐 + 鸡冠饰条 + 额头护目镜 + 深色大眼（双高光）+ 眉毛 + 腮红 + 微笑 + 耳机 + 天线圆球 + 小围巾与飘带 + 赛车服身体 + 手臂与手套
- **动画与特效**：行驶弹跳、转弯 / 漂移侧倾、双尾焰（小喷橙色 / 氮气青蓝，水滴造型）、漂移白烟 + 分级火花 + 尾焰余烬（Kenney Particle Pack）；被超车 AI 卡丁车贴近镜头时自动缩小
- 街机物理不变：完美起步、漂移集气（黄 / 粉两档）、涡轮小喷、3 秒氮气、出界减速、复位、加速带与金币充能

### Q 版世界模型（`WorldModels.cs` + `TrackBuilder.cs`）
- **起跑门楼**：圆润立柱（旋转体）+ 奶油 / 强调色圆环 + 金色圆球 + 气球束（三只气球 + 细绳）+ 拱形圆管横梁 + 悬挂彩灯 + 圆角横幅 + 三角彩旗 + 中文 Logo 面片
- **星糖金币**：带倒角的五角星挤出体 + 内层亮星，旋转浮动
- **霓虹环城**：贴图圆顶高楼（旋转体 + 霓虹窗贴图，不同高度 / 半径 / 配色）+ 霓虹腰线 + 圆顶 + 天线圆球；天鹅颈弧形街灯 + 灯罩 + 发光大灯球；星星 / 爱心霓虹招牌与底座；圆球糖果树；气球束；软云
- **蜜糖森林**：红白条纹拐杖糖（分段变色圆管）；带蝴蝶结的大圆盘棒棒糖；纸杯蛋糕小屋（旋转体纸杯 + 三层奶油 + 火焰奶尖 + 樱桃梗 + 圆角门 / 拱门 + 发光圆窗 + 糖针）；甜甜圈堆（圆环 + 糖霜 + 糖针）；蘑菇（旋转体菌盖 + 白点）；超大豆淇淋甜筒（蛋筒 + 双球 + 樱桃）；半埋软糖丘；软云
- **云上灯会**：宫灯灯杆（弯臂 + 大灯笼 + 金箍 + 流苏）；横跨赛道的灯笼拱（圆管拱 + 金脊 + 垂挂灯笼串 + 立柱）；三层飞檐楼阁（旋转体屋檐 + 发光窗 + 金色檐角 + 塔刹 + 挂灯）；弯干花树（多团花簇）；**玉兔灯**（垂耳、腮红、围巾、小灯笼）；大鼓；天空绘制暖色圆月与月晕
- **极光冰原**：三层奶油状雪松（部分挂星星）；雪人（礼帽、围巾、胡萝卜鼻、树枝手、纽扣）；**企鹅家族**（白肚皮、橙嘴、腮红、鳍、围巾）；冰屋（旋转体穹顶 + 拱门）；切面冰晶簇与冰星雕塑；雪堆；软云；天空绘制极光光幕与星点
- **赛道本体**：闭环生成（总转角修正到 360° + smoothstep 闭合首尾）；Toon 贴图路面（车道虚线 / 边线 / 噪点）与主题地面；彩色路肩；**圆管护栏（上下双管）+ 圆球立柱**（顶点色合批）；5 条加速带；黑白格起跑线；小地图折线数据；天空穹顶

### 玩法 / 相机 / 音频 / 界面
- `GameManager.cs`：菜单 / 倒计时 / 比赛 / 结算状态机；AI 对手（内线走位、避让、难度系数、轻度追赶）；碰撞、圈数名次；**追尾相机**（当前切线 + 前方 15m 切线混合、入弯前提前转向、漂移侧倾、氮气后拉 + FOV、切图直接就位）；加速带与金币拾取；每帧注入 `_M80Ambient` 并调度音频
- `AudioHooks.cs`：全程序化音频 —— 自研迷你合成器（正弦 / 三角 / 软方波 / 软锯齿 / Pluck / FM 钟声 + 鼓组），5 首 BGM（`menu` / `neon` / `candy` / `lantern` / `aurora`），引擎 / 漂移胎噪 / 风噪循环，17 个音效，首次点击自动解锁 AudioContext
- `HudUI.cs`：Q 版中文界面（Logo 与 35 张中文标签 PNG + Kenney Future / Narrow 字体、圆角九宫格面板与按钮、名次 / 圈数 / 计时、实时小地图、弧形码表、N2O 条、中文横幅、结算面板、圆形触控键；**体感激活时隐藏左右键**，无陀螺仪小屏回退圆形左右键）
- `InputManager.cs` + `Assets/Plugins/WebGL/M80Gyro.jslib`：键盘 / 体感 / 触控统一输入；横屏 `beta`、竖屏 `gamma`、中位值校准 + 3.2° 死区 + 19° 满舵、iOS `requestPermission()`
- `Assets/WebGLTemplates/Portal/index.html`：自定义全屏 WebGL 加载模板
- `Assets/Editor/BuildWebGL.cs`：`MARSZM80 → Build WebGL` 一键构建；自动创建 `Mats/Toon.mat`、`Mats/UnlitV.mat` 等材质资源，补全 `UI/` 贴图导入设置，清空输出目录后导出 Gzip + Decompression Fallback 构建
- `Assets/Resources/`：`UI/`（Logo、四张赛道名、九宫格与圆形按钮贴图、`Labels/` 35 张中文标签）、`Fonts/`（Kenney UI Pack 字体与许可证）、`Mats/`（Toon / UnlitV / UnlitTex / UnlitColor / Sprite / Lit）、`Kenney/`（Particle Pack 贴图；CarKit 模型保留备用）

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

也可以在 Unity Hub 打开 `unity/` 项目，点击 Play 试玩，再通过菜单 **MARSZM80 → Build WebGL** 构建。键位：`W/↑` 油门、`S/↓` 刹车、`A D / ← →` 转向、`Shift` 漂移、`Space` 氮气、`R` 复位、`Tab` 切赛道、`Enter` 开始、`Esc` 返回菜单。

## 已验证（无头 Chrome + SwiftShader，1440×900 与 844×390 触屏模拟）

- 构建成功（总计约 9.3 MB），着色器无编译错误，运行期控制台 0 报错。
- 四张赛道菜单 / 倒计时 / 比赛截图核对：Toon 明暗与高光正常；霓虹高楼与天鹅颈街灯、糖果拐杖糖 / 纸杯蛋糕 / 蘑菇 / 甜甜圈 / 冰淇淋甜筒、灯会花树 / 宫灯 / 玉兔 / 楼阁 / 圆月、极光雪松 / 雪人 / 企鹅 / 冰屋 / 冰晶均正确渲染。
- Q 版卡丁车：四轮外露且深色轮胎 + 奶油轮辋 + 车手色轮毂清晰可辨，车手头盔 / 耳机 / 天线 / 护目镜 / 大眼高光 / 腮红 / 围巾正常；漂移侧倾、车轮滚动、前轮转向与尾焰生效。
- 844×390 触屏 + 合成 `deviceorientation`：体感激活、左右键隐藏、圆形触控键正常；音频探针确认点击后 `AudioContext.state === 'running'` 且持续播放音源。

## 资源许可

- `Assets/Resources/Kenney/Particles/`：Kenney **Particle Pack**（CC0）。
- `Assets/Resources/Kenney/CarKit/`：Kenney **Car Kit**（CC0，模型保留备用，当前卡丁车为全程序化建模）。
- `Assets/Resources/Fonts/`：Kenney **UI Pack** 字体（CC0）。
- 许可证原文见 `Assets/Resources/Kenney/LICENSE-*.txt` 与 `Assets/Resources/Fonts/LICENSE-Kenney-Fonts.txt`。
