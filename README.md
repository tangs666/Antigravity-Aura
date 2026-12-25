<p align="center">
  <img src="docs/hero_banner.png" alt="Antigravity Aura Hero Banner" width="100%" />
</p>

<h1 align="center">✦ Antigravity Aura</h1>

<p align="center">
  <b>专为 Antigravity 打造的 100% 零侵入、纯本地离线、60FPS 硬件加速开场动画、动态壁纸与可互动桌面萌宠伴侣（Windows）</b>
</p>

<p align="center">
  <a href="https://github.com/tangs666/Antigravity-Aura/releases"><img src="https://img.shields.io/github/v/release/tangs666/Antigravity-Aura?color=f43f5e&label=Release" alt="Release" /></a>
  <img src="https://img.shields.io/badge/Platform-Windows%2010%2F11-3b82f6.svg" alt="Windows 10/11" />
  <img src="https://img.shields.io/badge/Runtime-.NET%20Framework%204.x%20(Built--in)-8b5cf6.svg" alt=".NET 4.x" />
  <img src="https://img.shields.io/badge/Zero--Touch-100%25%20Safe-10b981.svg" alt="Zero Touch" />
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-22c55e.svg" alt="MIT License" /></a>
</p>

<p align="center">
  <a href="#-视觉演示">视觉演示</a> •
  <a href="#-核心特性">核心特性</a> •
  <a href="#-30-秒快速上手">30 秒快速上手</a> •
  <a href="#-详细使用指南">详细使用指南</a> •
  <a href="#-为什么绝对安全">安全与原理</a> •
  <a href="#-常见问题-faq">常见问题 FAQ</a>
</p>

---

## 🖼️ 视觉演示

### 四大内置 60FPS 动态主题
内置 4 套高颜值主题，无需额外下载视频素材，解压即用，同时支持随时导入你自己的本地 GIF / MP4 / 图片：

<p align="center">
  <img src="docs/themes_showcase.png" alt="Built-in 4 Visual Themes" width="100%" />
</p>

| 编号 | 主题名称 | 开场动画表现 | 聊天界面动态壁纸效果 |
| :---: | :--- | :--- | :--- |
| **01** | **绯瞳动漫女神 · 4K 重制（默认）**<br>`crimson` | 暗夜眼裂水平拉开揭示 4K 银红线稿 → 无缝绽放 4K Anime4K 超清绯瞳女神 → 双眼爱心瞳孔心跳发光 + 锐利金属光刃 + **Vivaldi 皇室花体英文** | 4K 女神微呼吸视差漂浮 + 爱心瞳孔同步心跳发光 + 纯粹深空星辰与纤细流星 |
| **02** | **苍星持剑女神 · 4K 重制**<br>`twinstars` | 4K 银蓝线稿垂直扫描揭示 → 绽放 4K 精修持剑女神（去噪去瑕疵）+ 菱形金属剑锋扫光与 8 芒星光学眩光 + **Vivaldi 花体英文** | 4K 女神柔和漂浮 + 剑身周期性金属星芒呼吸 + 纯粹深空星辰 |
| **03** | **纯粹流光星河**<br>`aurora` | 极简暗夜星海浮现流动银河星尘与星轨连线，平滑淡出 | 160 颗流光星尘沿银河轨漂移 + 纤细星座连线 + 四芒星钻芒，极简高级护眼 |
| **04** | **黑洞视界奇点 · 4K**<br>`moonlight` | 4K 物理光线追踪「卡冈图雅」黑洞线稿揭示 → 引力透镜吸积盘与星镜视界绽放 + 环绕光子轨道流光 | 4K 相对论吸积盘微呼吸 + 实时 60FPS 环绕光子弧与深空星辰 |

### 可自由拖动、可鼠标互动的二次元小猪桌宠

<p align="center">
  <img src="docs/piggy_showcase.png" alt="Interactive Chibi Piggy Mascot" width="100%" />
</p>

---

## ✨ 核心特性

- **🛡️ 官方中文适配 · 100% 绝对安全零注入（v2.1 升级）**：随着 Antigravity 官方推出原生简体中文与原生 `低 / 中 / 高 / 极高` 推理档位菜单，v2.1 彻底移除调试端口参数与一切页面注入（旧汉化与旧 CDP 模块完整归档在 `archive/` 与 `snapshot-pre-official-zh` 快照中），回归最纯粹的零注入外部悬浮视觉伴侣（零改 `app.asar`、零调试端口、零 JS/CSS 注入、零碰账号/网络/内部状态）。
- **🗑️ 安全「一键卸载」与自动回滚备份（v2.1 新增）**：内置可视化卸载向导与独立入口 `一键卸载_AntigravityAura.bat`，卸载前展示完整待处理清单与二次确认，自动生成时间戳回滚备份（含 `restore_from_backup.ps1`），并逐项反馈成功/跳过/失败及真实原因；绝不卸载反重力本体，绝不触碰官方文件、账号、聊天记录与下载目录。
- **🎨 4K 超清重制主题 + Vivaldi 皇室花体英文**：主题一/二升级为 4K Anime4K 边缘锐化重制画质；内置 4K 光线追踪「黑洞视界奇点」主题与纯粹流光星河；开场动画英文字幕采用 **Vivaldi 皇室花体** + 珠光银白渐变光晕。
- **⚡ 0 秒瞬发开机动画（Instant Splash）**：双击 `Antigravity` 图标后 **0.05 秒内**立刻顶层全屏播起开场动画，后台同步拉起 Antigravity 主程序；加载完成后自动对齐窗口并平滑淡出，彻底告别黑屏等待与进聊天页才弹出的延迟感。
- **🎛️ 炫彩发光粒子托盘面板**：点击任务栏右下角星芒图标即可实时调节：
  - **特效等级（4 档发光粒子滑条）**：`Calm` / `Medium` / `High` / `Extra High`，实时控制星辰密度、心跳光效与流星频率；
  - **壁纸透明度滑条**：`0% ~ 65%` 精细调节（推荐 `18% ~ 26%`，既有氛围感又绝不遮挡文字阅读）；
  - **一键绑定 / 一键恢复原版快捷方式**：修改快捷方式前自动备份原版至 `backup/`，随时可一键还原。
- **🎬 全格式自定义素材支持**：支持原生播放本地 **`.gif` 动图**（内置多帧解码器）、**`.mp4` / `.wmv` / `.mov` 视频** 以及 **`.png` / `.jpg` 图片**，开场动画和动态壁纸可分别独立设置。
- **🤖 官方 Antigravity 插件对话联动**：附带轻量本地插件（`plugin/antigravity-aura`），安装后可以直接在聊天框里用自然语言切换主题、改透明度、重播动画、调整小猪位置。
- **🪶 超轻量零依赖**：纯 C# WPF + Win32 原生编译，体积不足 100 KB，无需安装 Electron / Node / Visual Studio，Windows 10/11 开箱即用。

---

## 🚀 30 秒快速上手

### 方式一：直接下载预编译 Release 包（推荐，小白友好）
1. 打开右侧 [**Releases 页面**](https://github.com/tangs666/Antigravity-Aura/releases/latest)，下载最新 **`AntigravityAura-v2.1.0-win64.zip`**（或按需选择 `v1.0.0` ~ `v2.0.0` 历史版本）并解压到任意文件夹（例如 `D:\Tools\AntigravityAura`）。
2. 双击运行 **`启动_AntigravityAura.bat`**（或直接双击 **`AntigravityAura.exe`**），即可立刻预览开场动画与动态壁纸！
3. **开启「0 秒瞬发绑定启动」**：
   - 左键点击 Windows 任务栏右下角的**蓝紫星芒托盘图标**；
   - 点击面板里的 **「⚡ 绑定 Antigravity 图标 0 秒瞬发启动」**；
   - 以后每次直接双击桌面的 `Antigravity` 图标，开场动画就会 0 秒同步弹出，关闭 Antigravity 时自动退出！
   - *(小提示：如果你平时习惯点屏幕最底下**任务栏**上的旧图标，请右键旧图标选择「从任务栏取消固定」，再右键桌面上的 `Antigravity` 选择「固定到任务栏」即可。)*

### 方式二：从源码一键编译（3 秒完成，无需装 VS）
项目直接调用 Windows 10/11 系统自带的 `.NET Framework 4.x` 编译器（`csc.exe`），零第三方包依赖：

```powershell
git clone https://github.com/tangs666/Antigravity-Aura.git
cd Antigravity-Aura
powershell -ExecutionPolicy Bypass -File .\build.ps1
.\AntigravityAura.exe
```

---

## 📖 详细使用指南

### 1. 托盘控制面板功能详解
- **左键点击右下角星芒图标**：弹出深色毛玻璃悬浮控制面板；
- **右键点击右下角星芒图标**：快速切换主题、重播开场动画或退出程序；
- **面板核心选项说明**：
  - `炫彩视觉主题`：点击任意主题卡片**实时生效**，下次启动开场动画也会同步使用该主题；
  - `特效等级`：拖动红色发光粒子滑条在 `Calm` → `Extra High` 间切换；
  - `壁纸透明度`：拖动蓝紫发光粒子滑条调节背景浓淡；
  - `动态小猪挂件`：开关桌宠显示，点击右侧 **「复位」** 可一键回到输入框右上角默认位置；
  - `关闭 Antigravity 时自动退出动画程序`：默认开启，不留后台残留；
  - `恢复原版 Antigravity 快捷方式`：随时一键解绑，完全恢复初始状态。

### 2. 导入自己的本地动态壁纸 / 开场动画
1. 打开托盘控制面板：
   - 点击 **「🎬 导入本地动态图/视频壁纸 (GIF/MP4/图)」** 选择你喜欢的动态壁纸；
   - 点击 **「🎞 导入本地开场动画 (MP4/GIF)」** 选择你喜欢的开场视频或动图；
2. 建议选择 **16:9 暗色调素材**，并将壁纸透明度设为 `18% ~ 28%`，观感最惊艳且护眼；
3. 想换回内置女神时，点击 **「↺ 清除自定义素材（恢复内置女神）」** 即可。

### 3. 自定义开场字幕文案
打开程序目录下的 `config.json`（首次运行自动生成），修改以下两行保存即可：

```json
"IntroSubtitle1": "Where twin stars align, my blades carve a new horizon.",
"IntroSubtitle2": "Ready to rewrite the universe?"
```

### 4. 安装 Antigravity 聊天联动插件（可选）
如果你希望直接在 Antigravity 对话框里喊 AI 帮你换壁纸、调透明度、重播动画，可以运行一键安装脚本（需已安装 Python 3）：

```powershell
powershell -ExecutionPolicy Bypass -File .\plugin\install_plugin.ps1
```

安装完成后，直接在聊天里发送以下自然语言指令即可控制：

| 你可以直接这样说 | 实际触发效果 |
| :--- | :--- |
| *“重播一下开场动画”* | 立即重新播放当前主题的完整开场动画 |
| *“换成苍星持剑女神，透明度调到 20%”* | 切换主题为 `twinstars` 并将透明度设为 `0.20` |
| *“特效等级调到 Extra High”* | 将星辰与心跳光效调至最高档 `4` |
| *“把开场字幕改成：星河璀璨，代码如诗”* | 自定义开场动画台词 |
| *“先把小猪挂件藏起来”* | 隐藏小猪桌宠（随时可再喊出来） |

---

## 🛡️ 为什么绝对安全？（零侵入架构原理）

许多第三方美化插件通过**篡改 Electron 安装目录的 `workbench.html` / `app.asar` 并注入 JS/CSS** 实现，会导致软件完整性校验报错、每次版本更新失效，且存在注入脚本权限过高的安全隐患。

**Antigravity Aura 从底层设计上坚持「绝对零侵入」：**

```mermaid
flowchart LR
    A["双击 Antigravity 图标"] --> B["AntigravityAura.exe<br/>(0.05s 瞬发开场动画)"]
    A --> C["原版 Antigravity.exe<br/>(核心文件 0 修改)"]
    B -->|"DWM 精确窗口追踪 +<br/>WS_EX_TRANSPARENT 鼠标穿透"| D["动态壁纸悬浮层<br/>(Z 轴紧贴窗口，不挡其他软件)"]
    B -->|"独立透明交互微窗口"| E["二次元小猪桌宠<br/>(自由拖动 / 摸头 / 点击)"]
    C -->|"关闭主窗口"| F["自动检测并静默退出<br/>(零后台常驻 / 零残留)"]
```

- **核心文件 0 修改**：绝不碰 `AppData\Local\Programs\antigravity` 里的任何文件。
- **0 联网 / 0 隐私采集**：纯本地运行，不发外部网络请求，不读取对话内容或 API Key（仅绑定本机回环地址 `127.0.0.1:18923` 供本地插件通信）。
- **原生鼠标穿透**：壁纸模式下开启 `WS_EX_LAYERED | WS_EX_TRANSPARENT`，100% 不影响打字、点击、滚轮和窗口缩放；通过 `DwmGetWindowAttribute` 自动适配 100%~200% 高 DPI 缩放。
- **智能 Z 轴遮挡**：壁纸层仅紧贴在 Antigravity 窗口正上方，当你切换到浏览器、微信等其他软件时，壁纸会自动退在后面，绝不挡屏。

---

## ❓ 常见问题 FAQ

<details>
<summary><b>Q1：为什么我点了屏幕最下面任务栏里的图标，开场动画还是延迟几秒才出来？</b></summary>
<br>
Windows 会为“固定到任务栏”的图标单独保留一份旧快捷方式副本。只需要右键任务栏上的旧 Antigravity 图标 → 选择<b>「从任务栏取消固定」</b>，再右键桌面上的 <code>Antigravity</code> 图标 → 选择<b>「固定到任务栏」</b>即可享受 0 秒瞬发启动。
</details>

<details>
<summary><b>Q2：如何彻底卸载、恢复原状？</b></summary>
<br>
只需 2 步，零残留：<br>
1. 打开托盘控制面板，点击<b>「↺ 恢复原版 Antigravity 快捷方式」</b>并点击退出；<br>
2. 直接删除 <code>AntigravityAura</code> 文件夹即可（如果安装了联动插件，可在 Antigravity 设置的 Customizations 页面直接卸载 <code>antigravity-aura</code>）。
</details>

<details>
<summary><b>Q3：笔记本 125% / 150% / 200% 高分屏缩放会错位吗？</b></summary>
<br>
不会。程序使用 <code>DwmGetWindowAttribute(DWMWA_EXTENDED_FRAME_BOUNDS)</code> 获取真实可视窗口边框，并通过 WPF <code>TransformToDevice</code> 实时换算 DPI 比例，高分屏下严丝合缝。
</details>

<details>
<summary><b>Q4：如何贡献新主题或自己二次开发？</b></summary>
<br>
所有核心代码都在 <a href="src/"><code>src/</code></a> 目录中，无需重型 IDE，改完任意 <code>.cs</code> 文件后运行 <code>powershell -ExecutionPolicy Bypass -File .\build.ps1</code> 即可在 3 秒内重新生成 <code>AntigravityAura.exe</code>。详见 <a href="CONTRIBUTING.md">CONTRIBUTING.md</a>。
</details>

---

## 📁 项目结构

```text
Antigravity-Aura/
├── src/
│   ├── Program.cs          # 入口、单实例互斥、本地回环控制服务、系统托盘
│   ├── OverlayWindow.cs    # 无边框硬件加速叠加层、0 秒瞬发预渲染、GIF/MP4 播放
│   ├── VisualThemes.cs     # 60FPS DirectX 视觉引擎（4K 绯瞳/剑女神、流光星河、黑洞视界、Vivaldi 花体）
│   ├── CdpTranslator.cs    # 表层零侵入中文汉化引擎 + 模型栏「推理等级」星辰粒子滑条联动
│   ├── PiggyPetWindow.cs   # 可自由拖动、可鼠标互动的二次元小猪桌宠独立窗口
│   ├── ControlPanel.cs     # 发光粒子滑条与毛玻璃托盘控制面板
│   ├── ShortcutHelper.cs   # 快捷方式安全备份、0 秒绑定与一键恢复
│   ├── Win32Interop.cs     # DWM 精确窗口追踪、鼠标穿透与智能 Z 轴贴合
│   └── Config.cs           # JSON 配置持久化
├── dict_zh.json            # 表层无损中文汉化词典（273+ 词条与动态正则规则）
├── assets/                 # 内置 4K 动漫女神/黑洞原画与像素对齐发光线稿
├── docs/                   # README 视觉演示图
├── plugin/                 # 通用版 Antigravity 联动插件与一键安装脚本
├── build.ps1               # Windows 原生 csc.exe 零依赖编译脚本
├── 启动_AntigravityAura.bat
├── CHANGELOG.md
├── CONTRIBUTING.md
├── LICENSE                 # MIT License
└── README.md
```

---

## 📄 开源协议与致谢

本项目基于 [MIT License](LICENSE) 开源。如果你喜欢这个项目，欢迎点一个 ⭐ **Star** 支持一下，也欢迎提交 PR 分享更多好看的开场动画和桌宠挂件！
