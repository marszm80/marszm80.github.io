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

- `GameData.cs`：4 条主题赛道（霓虹环城 / 蜜糖森林 / 云上灯会 / 极光冰原）的方块布局与配色（主色 / 辅色 / 天空渐变 / 云色 / 护栏色 / 曝光）、6 位车手配色、三档难度与手感常量。
- `TrackBuilder.cs`：程序化生成 **Q 版闭环主题赛道**
  - **闭环生成**：把整圈总转角修正到最近的 360° 整数倍，再用 smoothstep 把首尾位置差均摊到整圈，赛道真正闭合，不再出现横穿赛道的接缝；坡度按“每段起伏”处理，始终回到基线
  - **主题贴图**：运行时生成路面贴图（沥青噪点 + 两条虚线车道 + 两侧边线）、四套主题地面贴图（霓虹网格 + 光点、糖果条纹 + 小花、灯会团花 + 金线、极光雪地波纹）、楼宇霓虹窗贴图、天空穹顶渐变贴图（含星空与极光光幕）、极光纹理
  - **赛道部件**：3.3m 宽彩色路肩、双面发光护栏 + 亮色压顶、黑白格起跑线、起跑门楼（立柱 / 横梁 / 灯泡 / 中文 Logo 招牌）、5 条加速带（雪佛龙箭头 + 亮边）、星糖金币（旋转 + 浮动）、小地图折线数据
  - **四套主题布景**：霓虹都市（贴图楼宇 + 屋顶霓虹招牌 + 街灯 + 赛道灯牌 + 粉云）、糖果乐园（棒棒糖树 / 大棒棒糖 / 纸杯蛋糕小屋 / 蘑菇 / 云）、云上灯会（宫灯灯杆 / 花树 / 三层楼阁 / 横跨赛道的灯笼拱）、极光雪原（雪松 / 冰晶簇 / 雪人 / 冰屋 / 云）
  - **天空穹顶**：半径 380m 的半球网格，每帧跟随相机；在极光冰原上绘制绿 / 青 / 紫三色极光光幕与星点
  - 全部用内置网格 + 自建网格绘制，不依赖 Physics 模块与 Collider（WebGL 裁剪后不会缺组件）
- `Kart.cs`：
  - 完美起步、漂移（0.45s 黄 / 1.05s 粉）、松开漂移触发涡轮小喷、100 能量 3 秒氮气、出界减速、复位
  - 载入 Kenney Car Kit 的 `kart-*.fbx`；自动归一化尺寸；重新绑定 `colormap.png` 并按车手主色轻染色
  - **Q 版大头车手**：头盔、护目镜帽檐、大眼睛与高光、腮红、耳机、天线、围巾与赛车服身体；车手随速度弹跳、转弯 / 漂移侧倾
  - **双尾焰**：加速时车尾两团脉动火焰（小喷橙色、氮气青蓝色），配合 Kenney Particle Pack 的漂移白烟、分级火花与尾焰余烬
  - **近镜头缩放**：被超车的 AI 卡丁车贴近相机时自动缩小，避免大头挡住玩家镜头
- `GameManager.cs`：
  - 菜单 / 倒计时 / 比赛 / 结算状态机；AI 对手（内线走位、避让、难度系数、轻度追赶）；碰撞、圈数名次
  - **追尾相机**：取“当前赛道切线”与“前方 15m 切线”的混合方向作为相机朝向（入弯前提前转向，卡丁车始终在画面中央），抬高并后拉镜头形成 Q 版大视野；转向 / 漂移时轻微侧倾，氮气时后拉 + FOV 70；切换赛道与回菜单时镜头直接就位
  - 每帧按赛道配置设置雾色、环境光、平行光颜色与强度、相机背景色；天空穹顶跟随相机
  - **道具拾取**：加速带（1.05s 小喷，对所有车手生效）、星糖金币（+4 能量并计数，配合音效）
  - **音频调度**：菜单 / 各赛道专属 BGM、漂移 / 小喷 / 氮气 / 加速带 / 金币 / 受击 / 单圈 / 最后一圈 / 冲线 / 完美起步 / 倒计时 / 界面音效
- `HudUI.cs`：Q 版中文界面（即时模式）
  - 中文渐变标题 PNG（Logo、四张赛道名、35 张按钮 / 横幅 / 提示 / 触控键标签）+ Kenney Future / Narrow 字体；圆角九宫格面板与按钮
  - 菜单：Logo、赛道名、车手色标、赛道 / 模式 / 车手 / 难度四行选择、醒目的「开始比赛」按钮、键位与体感提示
  - HUD：名次、圈数、计时、实时小地图（赛道折线 + 车手光点）、速度数字 + 弧形刻度码表、N2O 条（满能量脉冲发光）、中文横幅（完美起步！/ 最后一圈！/ 冲线！）、漂移提示 / 体感状态条
  - 触屏：圆形「漂移 / 氮气 / 刹车」按钮（氮气就绪时发光）；**检测到陀螺仪后自动隐藏左右方向键**；无陀螺仪的小屏设备显示圆形「左 / 右」按钮并自动油门
  - 结算：冠军 / 领奖台 / 顺利完赛标题、最快圈、金币数、成绩列表与「再来一局 / 返回菜单」
- `InputManager.cs` + `Assets/Plugins/WebGL/M80Gyro.jslib`：键盘 / 体感 / 触控统一输入。`jslib` 监听 `deviceorientation`（横屏用 `beta`、竖屏用 `gamma`，自动取中位值校准 + 3.2° 死区 + 19° 满舵），并处理 iOS 13+ 的 `requestPermission()`（首次触摸画布时触发）。
- `AudioHooks.cs`：**全程序化音频**（无任何外部音频资源）
  - 自研迷你合成器：正弦 / 三角 / 软方波 / 软锯齿 / Pluck / FM 钟声 + 琶音、贝斯、铺底、底鼓、军鼓、踩镲、拍手与噪声铺底，带峰值归一化与循环接缝淡入淡出
  - 5 首 BGM：`menu`（C 大调 100 BPM 梦幻）、`neon`（A 小调 124 BPM 合成器波）、`candy`（F 大调 132 BPM 跳跃）、`lantern`（D 五声音阶 112 BPM 国风拨弦）、`aurora`（E 小调 104 BPM 空灵钟声），首次播放时生成并按曲目缓存
  - 3 条循环音：引擎（8 次谐波 + 22Hz 点火脉动，随车速变调）、漂移胎噪（高通噪声 + 1000Hz 啸叫）、风噪
  - 17 个音效：界面点击、倒计时、出发、完美起步、小喷、氮气、加速带、金币、起漂、集气升档 ×2、受击、单圈、最后一圈、冲线
  - 浏览器自动播放策略：每次点击 / 按键调用 `Nudge()` 唤醒音频上下文（Unity WebGL 会自动恢复 AudioContext）
- `Assets/WebGLTemplates/Portal/index.html`：自定义全屏 WebGL 模板（霓虹紫加载页、进度条、错误横幅、铺满视口的 Canvas，适配 iframe 与全屏）。
- `Assets/Editor/BuildWebGL.cs`：菜单 **MARSZM80 → Build WebGL** / 批处理一键构建。构建前自动生成 `Assets/Resources/Mats/` 的内置着色器材质（Legacy Diffuse / Unlit Texture / Unlit Color / Sprites），补全 `Assets/Resources/UI/` 贴图导入设置（关闭 mipmap、点采样钳制、无压缩、alphaIsTransparency），创建 `Assets/Scenes/Main.unity`，使用 Gamma 色彩空间、Gzip + Decompression Fallback，并清空输出目录。
- `Assets/Resources/`：
  - `Kenney/CarKit/`、`Kenney/Particles/`：Kenney CC0 模型、贴图与许可证
  - `Fonts/`：Kenney UI Pack 的 `KenneyFuture.ttf`、`KenneyFutureNarrow.ttf` 与许可证
  - `UI/`：`logo.png`、`track_{neon,candy,lantern,aurora}.png`、九宫格面板 / 按钮 / 圆形按钮 / 光点贴图与 `Labels/` 下 35 张中文标签
  - `Mats/`：4 个内置着色器材质资源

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

- 加载 `unity-build/index.html`：Canvas 铺满视口、加载遮罩隐藏、控制台 0 报错；构建总计约 9 MB。
- 菜单：四张赛道的 Logo / 赛道名 / 按钮文字（透明 PNG）与 3D 背景正常叠加，切换赛道时镜头直接就位。
- 比赛：倒计时 → 完美起步 → 漂移（火花 + 中文提示「松开触发小喷！」）→ 弯道中卡丁车保持画面中央、前方赛道完整可见；HUD 名次 / 圈数 / 计时 / 小地图 / 码表 / N2O 全部正常。
- 音频：注入 WebAudio 探针后确认首次点击后 `AudioContext.state === 'running'`，比赛期间持续创建 `AudioBufferSourceNode`（BGM + 循环 + 音效），无异常。
- 844×390 触屏 + 合成 `deviceorientation`：体感激活、左右键隐藏，倾斜驱动转向并显示体感状态条；无陀螺仪事件时显示圆形「左 / 右」按钮且按下可转向。
- 主题赛道：霓虹都市 / 糖果乐园 / 云上灯会 / 极光雪原在比赛视角下均有专属路面贴图、路肩、护栏、加速带、金币与布景；极光冰原天空含极光光幕与星点。

## 资源许可

- `Assets/Resources/Kenney/CarKit/`：Kenney **Car Kit**（CC0），含 `kart-*.fbx`、`race.fbx` 与 colormap 贴图。
- `Assets/Resources/Kenney/Particles/`：Kenney **Particle Pack**（CC0）。
- `Assets/Resources/Fonts/`：Kenney **UI Pack** 字体（CC0）。
- 许可证原文见 `Assets/Resources/Kenney/LICENSE-*.txt` 与 `Assets/Resources/Fonts/LICENSE-Kenney-Fonts.txt`。
