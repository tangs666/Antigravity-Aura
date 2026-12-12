# ✦ Antigravity Aura

> **100% 零侵入、纯本地离线、60FPS 硬件加速**的 Antigravity 开场动画、动态壁纸与可交互桌面萌宠伴侣（Windows）。

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11-blue.svg)](#)
[![Runtime](https://img.shields.io/badge/.NET%20Framework-4.x%20(Built--in)-purple.svg)](#)
[![License](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

---

## ✨ 核心特性

- **⚡ 0 秒瞬发开机动画**：双击 Antigravity 图标瞬间立刻全屏播放 60FPS 电影级开场动画，后台同步加载主程序，加载完成后无缝淡出显露对话界面，告别等待与黑屏。
- **🎨 内置 4 套高颜值动态主题（零外部依赖，自带高清原画 + 线稿）**：
  1. **♥ 绯瞳动漫女神（Crimson Heart）**：暗夜眼裂水平拉开揭示银红线稿 → 绽放全彩绯瞳女神 → 爱心瞳孔真实心跳频率（扑通-扑通）霓虹发光 + 锐利金属光刃切屏。
  2. **✦ 苍星持剑女神（Star Blade）**：发光线稿扫描揭示 → 全彩星穹持剑女神 + 菱形银白金属剑锋扫光与 8 芒星光学镜头眩光。
  3. **◈ 纯粹深空星辰（Pure Stars）**：极简护眼深空闪烁星尘 + 纤细彗尾流星，专注写代码不抢字。
  4. **☾ 深海月光锦鲤（Deep Moonlight）**：深海体积月光光束 + 幽蓝光影锦鲤游弋。
- **🎬 自定义本地素材**：支持一键导入你喜欢的任意本地 **`.gif` 动图 / `.mp4` / `.wmv` / `.mov` 视频 / `.png` / `.jpg` 图片** 作为开场动画或循环动态壁纸。
- **🐷 可自由拖动、可鼠标互动的二次元小猪挂件**：
  - 独立透明桌宠层，**完全不影响聊天界面其他区域点击**；
  - 支持**左键自由拖动**（自动记住相对窗口位置）、**鼠标悬停摸头**（脸红、`^ ^` 弯弯眼、快速抖耳朵冒爱心）、**单击弹跳气泡**、**双击 360° 撒星庆祝**、**右键快捷复位/隐藏**。
- **🎛️ 炫彩发光粒子托盘面板**：
  - 点击任务栏右下角星芒图标即可实时调节**壁纸透明度**、**4 档特效强度（`Calm` / `Medium` / `High` / `Extra High`）**、切换主题、导入素材、一键绑定/恢复原版快捷方式。
- **🤖 官方 Antigravity 插件联动**：
  - 附带可一键安装的本地 Antigravity 插件（`plugin/antigravity-aura`），支持在聊天中直接用自然语言控制主题、透明度、重播开场动画和小猪挂件，并随 Antigravity 关闭自动退出。

---

## 🛡️ 为什么绝对安全？（零侵入设计）

市面上很多美化工具通过**注入或篡改 Electron 核心前端文件（`workbench.html` / `app.asar`）**实现，不仅会破坏软件完整性校验、每次更新都会失效，还存在注入脚本的安全风险。

**Antigravity Aura 采用 100% 零侵入架构：**
- **零修改核心**：绝不触碰 Antigravity 安装目录里的任何文件、代码或配置。
- **零联网 / 零 API Key**：100% 本地离线运行，不发送任何外部网络请求，不读取你的对话记录或 Token（仅绑定本机回环端口 `127.0.0.1:18923` 用于插件本地通信）。
- **原生鼠标穿透**：壁纸层采用 Windows 原生 `WS_EX_LAYERED | WS_EX_TRANSPARENT` 鼠标穿透，且通过 `DwmGetWindowAttribute` + 智能 Z 轴同步紧贴 Antigravity 窗口，绝不遮挡你切换出来的其他软件。
- **关闭即净**：不依赖 Windows 开机后台常驻；关闭 Antigravity 时自动退出，随时可在控制面板一键恢复原版快捷方式。

---

## 🚀 快速开始

### 方式一：直接下载 Release 预编译包（推荐）
1. 前往本仓库右侧 [**Releases**](../../releases) 下载最新的 `AntigravityAura-v1.0.0-win64.zip` 并解压到任意英文/中文目录。
2. 双击 **`启动_AntigravityAura.bat`**（或 **`AntigravityAura.exe`**）即可立即体验！
3. 点击右下角蓝色星芒托盘图标 → 点击 **「⚡ 绑定 Antigravity 图标 0 秒瞬发启动」**，之后每次直接双击桌面 `Antigravity` 即可 0 秒同步播放开场动画（原版快捷方式会自动备份在 `backup/` 目录，随时可一键恢复）。

### 方式二：从源码一键编译（无需安装 Visual Studio！）
直接利用 Windows 10/11 系统自带的 .NET Framework 4.x 编译器，**零外部依赖、3 秒编译**：

```powershell
git clone https://github.com/tangs666/Antigravity-Aura.git
cd Antigravity-Aura
powershell -ExecutionPolicy Bypass -File .\build.ps1
.\AntigravityAura.exe
```

### 安装 Antigravity 聊天联动插件（可选）
运行根目录自带的插件安装脚本（自动适配你的本机路径，需已安装 Python 3）：

```powershell
powershell -ExecutionPolicy Bypass -File .\plugin\install_plugin.ps1
```

安装完成后即可直接在 Antigravity 对话中控制，例如：
- *“重播一下开场动画”*
- *“切换成苍星持剑女神，透明度调到 20%”*
- *“把特效强度调到 Extra High”*

---

## 📁 目录结构

```text
Antigravity-Aura/
├── src/
│   ├── Program.cs          # 入口、单实例控制、本地回环控制服务、系统托盘
│   ├── OverlayWindow.cs    # 无边框硬件加速叠加层、0 秒瞬发预渲染、GIF/MP4 播放
│   ├── VisualThemes.cs     # 60FPS DirectX 视觉引擎（绯瞳心跳、金属剑芒、纯粹星辰、深海月光）
│   ├── PiggyPetWindow.cs   # 可自由拖动、可鼠标互动的二次元小猪桌宠独立窗口
│   ├── ControlPanel.cs     # 发光粒子滑条与毛玻璃托盘控制面板
│   ├── ShortcutHelper.cs   # 快捷方式安全备份、0 秒绑定与一键恢复
│   ├── Win32Interop.cs     # DWM 精确窗口追踪、鼠标穿透与智能 Z 轴贴合
│   └── Config.cs           # JSON 配置持久化
├── assets/                 # 内置高清动漫女神原画与像素对齐发光线稿
├── plugin/                 # 通用版 Antigravity 联动插件与一键安装脚本
├── build.ps1               # Windows 原生 csc.exe 零依赖编译脚本
├── 启动_AntigravityAura.bat
├── LICENSE                 # MIT License
└── README.md
```

---

## 📄 开源协议

本项目基于 [MIT License](LICENSE) 开源，欢迎 Star、Fork 和自定义你的专属开场动画与动态壁纸！
