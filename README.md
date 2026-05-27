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
.\scripts\publish.ps1 -Version "2.19.1"
```

脚本会：编译 → 发布到 **`releases/`** → 自动 `git commit` + 标签 **`v2.19.1`**（本地存档，不 push）。详见 [`docs/发布流程.md`](docs/发布流程.md)。

### 3. 运行（手动 inject）

1. 启动 **`releases\Xiuxian.exe`**（**只开一个**；重复启动会提示已在运行）
2. 使用窗口 **左侧导航**：运营概览 → 绑定群 → 成员 / 配置 / 日志
3. **自行 inject 登录微信**（默认 `AutoStartInject=false`）
4. 绑定群后，群内发送：`【ping】` / `【菜单】` / `【注册#昵称#男|女】`

管理界面为内置 **WPF（Dark Luxury）**，详见 [docs/10-桌面管理界面使用指南.md](docs/10-桌面管理界面使用指南.md)。**不需要** Node.js 或浏览器。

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

> **唯一导航入口**：[docs/00-文档索引.md](docs/00-文档索引.md)（版本、角色、维护规则）

| 文档 | 说明 |
|------|------|
| [docs/00-文档索引.md](docs/00-文档索引.md) | **文档总入口**、发版检查表 |
| [docs/10-桌面管理界面使用指南.md](docs/10-桌面管理界面使用指南.md) | **管理员**：单 exe 界面说明 |
| [design-system.md](design-system.md) | WPF 设计令牌与布局约定 |
| [docs/玩家玩法指南.md](docs/玩家玩法指南.md) | **玩家向**：指令与一天流程（与版本同步） |
| [docs/07-项目体检与优化方案.md](docs/07-项目体检与优化方案.md) | 全项目体检与优化路线图 |
| [docs/01-系统上下文与业务全景图.md](docs/01-系统上下文与业务全景图.md) | 系统边界、业务地图 |
| [docs/02-逻辑与物理架构设计.md](docs/02-逻辑与物理架构设计.md) | 分层、项目结构、后台任务 |
| [docs/03-数据流与存储规范.md](docs/03-数据流与存储规范.md) | SQLite、JSON、迁移 |
| [docs/04-接口与核心交互协议.md](docs/04-接口与核心交互协议.md) | Hook HTTP/TCP、指令格式 |
| [docs/05-部署与运维治理指南.md](docs/05-部署与运维治理指南.md) | 发布、备份、故障排查 |
| [docs/06-构思实现差距清单.md](docs/06-构思实现差距清单.md) | **未推进项**与简化说明 |
| [docs/自动推进路线图.md](docs/自动推进路线图.md) | 版本里程碑与后续 backlog |
| [docs/发布流程.md](docs/发布流程.md) | `publish.ps1` 约定 |
| [CHANGELOG.md](CHANGELOG.md) | 版本变更记录 |
| [修仙微信机器人-产品设计文档.md](修仙微信机器人-产品设计文档.md) | 原始产品构思（部分已超越） |

## 解决方案结构

```
src/Xiuxian.Desktop      WPF 主程序（Dark Luxury 管理台：概览/成员/配置/日志）
src/Xiuxian.WeChat       Hook 回调 / TCP+HTTP / 发送
src/Xiuxian.Game.*       游戏模块（Abstractions / Core / Commands / Content）
src/Xiuxian.Infrastructure  EF、路径、Serilog、连接监控
data/assets/             配置与 game/*.json（58 个必需玩法表）
tests/Xiuxian.Game.Tests 单元测试（112 项）
```

## 当前进度（摘要）

| 阶段 | 状态 |
|------|------|
| v0.1–v1.6 | Hook、挂机四线、副本、仙盟、塔/昆仑、体质灵根等 ✅ |
| v2.0–v2.3 | 贵族、结婚、成员后台、GM、多群绑定 ✅ |
| v2.4–v2.5 | 自动挂机结算、84 图、商城/令牌、野外 PK ✅ |
| v2.6–v2.10 | 即时战、PVP、困难 28 图、天庭战、交易市场 ✅ |
| v2.11–v2.13 | WPF 可视化配置热改、测试/CI、跑环验收 ✅ |
| v2.14–v2.15 | 即时战收敛、指令注册表、游戏日历 Scheduler ✅ |
| v2.16 | 后台 Tick 配置化、`commands.json` 别名 ✅ |
| **v2.17** | Hook 收消息修复、安全加固、**默认手动 inject**、关闭周期探测 ✅ |
| **v2.18** | 生活技能、洞府、种植、结缘、师徒主干批量补齐 ✅ |
| **v2.19** | 生活技能/炼丹配置化、统一文案表、真实 @ 基础能力、112 项测试 ✅ |
| 构思缺口 | 见 [docs/06-构思实现差距清单.md](docs/06-构思实现差距清单.md) |
| 体检与排期 | 见 [docs/07-项目体检与优化方案.md](docs/07-项目体检与优化方案.md) |

变更细节见 [CHANGELOG.md](CHANGELOG.md)。



