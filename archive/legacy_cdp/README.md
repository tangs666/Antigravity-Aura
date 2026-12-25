# 旧版 CDP 注入模块归档（Legacy CDP Injection Archive）

## 归档原因
在反重力推出官方中文与原生 `低 / 中 / 高 / 极高` 推理档位菜单后，为严格遵守**绝对安全四条红线**：
1. 零修改 `app.asar` 与官方程序本体；
2. 零调试端口（不再向 `Antigravity.exe` 附加 `--remote-debugging-port`）、零页面样式/脚本注入；
3. 零页面监听、零回读/伪造 `selectedModel`、零自动点击官方菜单；
4. 零触碰账号凭证、网络请求与前端内部状态（`__reactFiber$`）；

自本次更新起，已将旧版 `CdpTranslator.cs` 从编译与运行链路中彻底移除并归档于此目录，界面汉化与推理档位切换 100% 交由反重力官方原生功能处理。

## 历史回滚
如需查阅或回退至旧版，可使用：
```powershell
git checkout snapshot-pre-official-zh
```
