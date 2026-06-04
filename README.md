# 仙途修真 · 微信文字游戏后台

C# WPF 桌面程序 + 内置 HTTP 回调服务，对接 Hook（`hook回调与demo`）实现群聊指令与自动回复。

**当前版本**：见根目录 `VERSION`  
**运行目录**：`releases/`（**仅 `Xiuxian.exe`** + 持久化 `data/`，无需 npm）

## 快速开始

### 1. 环境

- Windows 10+
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)（或使用 `.\scripts\publish.ps1 -SelfContained`）

### 2. 编译、发布与 Git 存档

需已安装 [Git for Windows](https://git-scm.com/download/win)。

```powershell
cd d:\xiuxian
.\scripts\publish.ps1 -Version "x.y.z"
```

脚本会：编译 → 发布到 **`releases/`** → 自动 `git commit` + 标签 **`vX.Y.Z`**（本地存档，不 push）。发布与治理规则见 AI 入口文档。

### 3. 运行（外部手动 inject）

1. 启动 **`releases\Xiuxian.exe`**（**只开一个**；重复启动会提示已在运行）
2. 确认顶栏 HTTP/TCP 监听地址正常
3. **在外部手动 inject** 并登录微信（本程序不启动 inject、不提供复制命令）
4. WPF：绑定群 → 群内 `【ping】` / `【菜单】` / `【注册#昵称#男|女】`

管理界面为内置 **WPF（Dark Luxury）**。**不需要** Node.js 或浏览器。

### 4. 部署到其他电脑

复制整个 **`releases/`** 目录（必须含 `data/`）：

```
releases/
  Xiuxian.exe
  data/
    assets/config/appsettings.json
    assets/db/xiuxian.db
    ephemeral/logs/
```

修改 `data/assets/config/appsettings.json` 的 `Hook` 节（端口、`ReceiveMode` 等）；inject 参数在外部工具中配置，须与监听端口一致。

## 文档

> **`docs/` 仅保留 8 份文档**，入口：`docs/项目总览.md`

| 文档 | 说明 |
|------|------|
| 项目总览 | `docs/项目总览.md` |
| 玩法规则总纲 | `docs/玩法规则总纲.md` |
| 玩家指令手册 | `docs/玩家指令手册.md` |
| 系统架构与消息链路 | `docs/系统架构与消息链路.md` |
| 数据模型与状态说明 | `docs/数据模型与状态说明.md` |
| 接口与中间件文档 | `docs/接口与中间件文档.md` |
| 测试与验收文档 | `docs/测试与验收文档.md` |
| 部署配置与排障文档 | `docs/部署配置与排障文档.md` |
| 版本变更记录 | `CHANGELOG.md` |

## 解决方案结构

```
src/Xiuxian.Desktop      WPF 主程序（Dark Luxury 管理台：概览/成员/配置/日志）
src/Xiuxian.WeChat       Hook 回调 / TCP+HTTP / 发送
src/Xiuxian.Game.*       游戏模块（Abstractions / Core / Commands / Content）
src/Xiuxian.Infrastructure  EF、路径、Serilog、连接监控
data/assets/             配置与 game/*.json（数量以 Doctor/生成统计为准）
tests/Xiuxian.Game.Tests 单元测试（数量以 Doctor/生成统计为准）
```

## 版本与治理真相源

- 当前版本以 `VERSION` 为准。
- 变更历史以 `CHANGELOG.md` 为准。
- 开发理解以 `docs/项目总览.md` 及同目录 8 份文档为准。
- 质量门禁以 `docs/测试与验收文档.md` 与 Doctor 工具为准。
- 全量指令以 `data/assets/game/commands.json` 为准。



