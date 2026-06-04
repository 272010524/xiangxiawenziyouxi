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

### 3. 运行（手动 inject）

1. 启动 **`releases\Xiuxian.exe`**（**只开一个**；重复启动会提示已在运行）
2. 使用窗口 **左侧导航**：运营概览 → 绑定群 → 成员 / 配置 / 日志
3. **自行 inject 登录微信**（默认 `AutoStartInject=false`）
4. 绑定群后，群内发送：`【ping】` / `【菜单】` / `【注册#昵称#男|女】`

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

修改 `data/assets/config/appsettings.json` 中的 inject 路径；保持 `AutoStartInject: false` 除非你明确需要自动注入。

## 文档

> **唯一主入口**：`docs/ai/00-AI-ENTRY.md`
>
> 旧文档已迁移到 `docs/archive/`，仅作历史参考，不作为当前实现依据。

| 文档 | 说明 |
|------|------|
| AI / 开发代理入口 | `docs/ai/00-AI-ENTRY.md` |
| 玩家说明 | `docs/user/PLAYER-GUIDE.md` |
| 玩法现状收口（v2.19.73） | `docs/75-文字游戏玩法现状收口-v2.19.73.md` |
| 客户介绍 | `docs/customer/PRODUCT-INTRO.md` |
| 自动生成统计 | `docs/generated/` |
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
- AI / 开发理解以 `docs/ai/00-AI-ENTRY.md` 为准。
- 质量门禁以 `docs/ai/04-DEVELOPMENT-GOVERNANCE.md` 与 Doctor 工具为准。
- 指令/统计以 `docs/generated/` 与 Doctor 结果为准。



