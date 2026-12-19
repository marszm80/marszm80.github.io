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

- `GameData.cs`：4 条主题赛道（霓虹环城 / 蜜糖森林 / 云上灯会 / 极光冰原）、6 位车手配色、三档难度与手感常量。
- `TrackBuilder.cs`：程序化生成 3D 赛道 —— 路面、红白路肩、草地、三车道虚线、黑白格起跑线、路边树 / 礼盒 / 路锥。全部用内置网格 + 顶点色网格绘制，不依赖 Physics 模块与 Collider（WebGL 裁剪后不会缺组件）。
- `Kart.cs`：
  - 完美起步、漂移（0.45s 黄 / 1.05s 粉）、松开漂移触发涡轮小喷、100 能量 3 秒氮气、出界减速、复位
  - 载入 Kenney Car Kit 的 `kart-*.fbx`；自动归一化尺寸；尝试重新绑定 `colormap.png`，并用车手主色给车体染色
  - Kenney Particle Pack 粒子：漂移白烟、分级火花、氮气尾焰；模型缺失时回退为程序化卡丁车
- `GameManager.cs`：菜单 / 倒计时 / 比赛 / 结算状态机；AI 对手（内线走位、避让、难度系数、轻度追赶）；碰撞、圈数名次、跟车相机、氮气 FOV 拉伸。
- `HudUI.cs`：即时模式菜单、HUD（名次 / 圈数 / 计时 / 速度 / 氮气条 / 提示 / 结算）与触屏按钮：
  - **检测到陀螺仪后自动隐藏左右方向键**，只保留 `N2O / BRK / DRIFT`，倾斜手机转向，按 `C` 重新回正
  - 无陀螺仪的小屏设备回退为 `<` `>` 触屏方向键，并同样自动油门
- `InputManager.cs` + `Assets/Plugins/WebGL/M80Gyro.jslib`：键盘 / 体感 / 触控统一输入。`jslib` 监听 `deviceorientation`（横屏用 `beta`、竖屏用 `gamma`，自动取中位值校准 + 3.2° 死区 + 19° 满舵），并处理 iOS 13+ 的 `requestPermission()`（首次触摸画布时触发）。
- `AudioHooks.cs`：程序化提示音（倒计时 / 小喷 / 冲线）。
- `Assets/WebGLTemplates/Portal/index.html`：自定义全屏 WebGL 模板（霓虹紫加载页、进度条、错误横幅、铺满视口的 Canvas，适配 iframe 与全屏）。
- `Assets/Editor/BuildWebGL.cs`：菜单 **MARSZM80 → Build WebGL** / 批处理一键构建。自动创建 `Assets/Scenes/Main.unity`、使用 Gamma 色彩空间、Gzip + Decompression Fallback，并在构建前清空输出目录。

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

## 已验证

- 无头 Chrome 加载 `unity-build/index.html`：Canvas 铺满视口，加载遮罩正常隐藏，无控制台报错。
- 点击 START RACE 后进入倒计时与比赛：HUD 显示 POS / LAP / TIME / SPEED / N2O，3D 赛道与 AI 卡丁车正常渲染，键盘 W 加速达到 248 km/h。
- 844×390 触屏模拟 + 合成 `deviceorientation` 事件：体感激活、左右按键隐藏、倾斜量驱动转向（`target≈0.57` 对应 14° 倾角）。
- 构建文件总计约 8.1 MB（`.wasm.unityweb` 5.5 MB、`.data.unityweb` 2.3 MB 等）。

## 资源许可

- `Assets/Resources/Kenney/CarKit/`：Kenney **Car Kit**（CC0），含 `kart-*.fbx`、`race.fbx` 与 colormap 贴图。
- `Assets/Resources/Kenney/Particles/`：Kenney **Particle Pack**（CC0）。
- 许可证原文见 `Assets/Resources/Kenney/LICENSE-*.txt`。
