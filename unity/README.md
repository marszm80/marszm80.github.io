# 星糖飞车 · Unity 工程（WebGL 体感版）

本目录是《星糖飞车》的 **Unity 6** 实现源码，目标平台为 WebGL。它与站点共用同一套游戏数据与设计，并使用 Kenney.nl 的 CC0 资源（Car Kit 卡丁车模型、Particle Pack 粒子贴图）。

> ⚠️ **当前状态说明**  
> 本机环境没有安装 Unity Editor，也没有可用的 Unity 许可证，因此该工程 **尚未在此环境中编译与导出 WebGL 产物**；线上 `https://marszm80.github.io/games/star-sugar-rush/` 当前嵌入的是同仓库的 Web 预览构建（`source/play/star-sugar-rush/`）。本目录中的 Unity 源码、资源、体感桥接与一键构建脚本均已准备好，在装有 Unity 6 的机器上打开即可继续构建与替换，无需修改站点代码（见文末）。

## 已实现内容

- `GameData.cs`：4 条主题赛道（霓虹环城 / 蜜糖森林 / 云上灯会 / 极光冰原）、6 位车手配色、三档难度与手感常量。
- `TrackBuilder.cs`：按弯道 / 坡度方块程序化生成 3D 赛道 —— 路面、红白路肩、草地、三车道虚线、黑白格起跑线、路边树 / 礼盒 / 路锥。
- `Kart.cs`：卡丁车控制器与表现层
  - 完美起步冲刺、漂移（0.45s 黄 / 1.05s 粉两档）、松开漂移的涡轮小喷、100 能量 3 秒氮气、出界减速、R 复位
  - 载入 Kenney Car Kit 的 `kart-*.fbx` 模型（自动归一化尺寸，无需手动调缩放；若缺失则回退为程序化卡丁车）
  - Kenney Particle Pack 粒子：漂移白烟、分级火花、氮气尾焰
- `GameManager.cs`：菜单 / 倒计时 / 比赛 / 结算状态机、AI 对手（走内线、避让、难度系数与轻度追赶）、简单碰撞、圈数与名次、跟车相机、FOV 冲刺变化。
- `HudUI.cs`：即时模式 HUD 与菜单（名次 / 圈数 / 计时 / 速度 / 氮气条 / 提示横幅 / 结算榜单），以及小屏触控按钮：
  - **检测到可用陀螺仪后，自动隐藏左右方向键**，只保留 `DRIFT / N2O / BRK`；倾斜手机控制方向，按 `C` 或再次初始化可重新回正
  - 没有陀螺仪时回退为 `<` `>` 触控方向键
- `InputManager.cs` + `Assets/Plugins/WebGL/M80Gyro.jslib`：键盘 + 体感 + 触控统一输入。`jslib` 处理 `DeviceOrientationEvent`、屏幕方向映射（横屏用 `beta`、竖屏用 `gamma`）、自动校准中位值与 iOS 13+ 的 `requestPermission()`（首次触摸画布时触发）。
- `AudioHooks.cs`：程序化提示音（倒计时 / 小喷 / 冲线），不依赖外部音频。
- `Assets/Editor/BuildWebGL.cs`：菜单 **MARSZM80 → Build WebGL** 一键构建。

## 在 Unity 6 中打开与构建

1. 安装 **Unity 6（6000.x）**，并在 Unity Hub 中为它添加 **WebGL Build Support** 模块。  
   `ProjectSettings/ProjectVersion.txt` 里写的是 `6000.0.32f1`；如果你安装的是其它 6000.x 版本，直接把该文件改成你的版本号即可。
2. Unity Hub → Add → Add project from disk → 选择本目录 `unity/`。
3. 打开任意空场景（或直接运行菜单构建脚本自动创建 `Assets/Scenes/Main.unity`）。运行时 `GameBootstrap` 会自动生成整个游戏，不依赖预制体或手动挂组件。
4. 点击 Play 试玩。键位：`W/↑` 油门、`S/↓` 刹车、`A D / ← →` 转向、`Shift` 漂移、`Space` 氮气、`R` 复位、`Tab` 切赛道、`Enter` 开始。
5. 构建 WebGL：菜单 **MARSZM80 → Build WebGL**，或命令行：
   ```bash
   "/Applications/Unity/Hub/Editor/6000.0.32f1/Unity.app/Contents/MacOS/Unity" \
     -batchmode -nographics -quit -projectPath "$(pwd)/unity" \
     -executeMethod Marszm80.StarSugarRush.EditorTools.BuildWebGL.Build -logFile -
   ```
   产物默认输出到 `source/play/star-sugar-rush/unity-build/`。

## 用 Unity 构建替换线上版本

1. 构建完成后确认 `source/play/star-sugar-rush/unity-build/index.html` 存在。
2. 修改 `source/_data/games.yml` 中该游戏的 `playUrl`：
   ```yaml
   playUrl: /play/star-sugar-rush/unity-build/index.html
   engine: Unity 6 · WebGL
   engineNote: ""   # 可删除这一行
   ```
3. 在仓库根目录执行：
   ```bash
   npm run build   # Hexo 重新生成并同步到根目录
   git add -A && git commit -m "feat: switch Star Sugar Rush to Unity WebGL build" && git push
   ```
   GitHub Pages 构建完成后，游戏页 iframe 即切换为 Unity WebGL 版本；首页与游戏页均无需改动。

## 已知待验证项（因本机无 Unity，未能实测）

- 首次在 Unity 6 中打开时请留意 Console 是否有个别 API 版本差异（如 `FindObjectOfType` 的过时警告，可替换为 `FindFirstObjectByType`）。
- Kenney FBX 模型默认朝向可能因版本不同而需要把 `Kart.BuildVisual` 中的 `model.transform.localRotation` 调整为 `Quaternion.Euler(0, 180, 0)`。
- 若粒子材质在构建后不可见，请在 `Assets/Resources/Kenney/Particles/` 的贴图上重新指定 `Sprites/Default`，或把 `Kart.MakeParticle` 中的 shader 换成项目使用的 Unlit 材质。
- WebGL 构建建议使用 Gzip + Decompression Fallback（构建脚本已设置），确保 GitHub Pages 可直接托管。

## 资源许可

- `Assets/Resources/Kenney/CarKit/`：Kenney **Car Kit**（CC0），含 `kart-*.fbx`、`race.fbx` 与 colormap 贴图。
- `Assets/Resources/Kenney/Particles/`：Kenney **Particle Pack**（CC0），用于漂移烟雾 / 火花 / 尾焰。
- 许可证原文见 `Assets/Resources/Kenney/LICENSE-*.txt`；Kenney 资产可免费用于个人与商业项目，无需署名（本项目仍在此致谢）。
