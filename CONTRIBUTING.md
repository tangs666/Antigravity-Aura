# 贡献指南 (Contributing)

欢迎为 **Antigravity Aura** 贡献新的动态主题、桌宠挂件、音效或 Bug 修复！

## 本地开发与编译
本项目零第三方依赖，在任意 Windows 10/11 电脑上均可直接编译：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

## 添加自定义视觉主题
1. 在 `assets/` 目录放置高清原画与像素对齐的发光线稿（如 `my_theme.png` / `my_theme_lineart.png`）；
2. 在 `src/VisualThemes.cs` 中加载素材并新增对应的 `RenderMyThemeIntro` 和 `RenderMyThemeWallpaper`；
3. 在 `src/ControlPanel.cs` 与 `src/Program.cs` 托盘菜单中添加主题切换入口；
4. 运行 `build.ps1` 编译并测试高 DPI 窗口追踪与鼠标穿透。

## 提交规范
请确保提交前不要包含个人配置文件（`config.json`、`backup/`、`error.log` 等已由 `.gitignore` 自动忽略）。
