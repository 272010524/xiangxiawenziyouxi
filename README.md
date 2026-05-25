# 仙途修真 · 微信文字游戏后台

C# WPF 桌面程序 + 内置 HTTP 回调服务，对接 Hook（`hook回调与demo`）实现群聊指令与自动回复。

**当前版本**：**v2.15.0**（见根目录 `VERSION`）  
**运行目录**：`releases/`（`Xiuxian.exe` + 持久化 `data/`）

## 快速开始

### 1. 环境

- Windows 10+
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)（或使用 `.\scripts\publish.ps1 -SelfContained`）

### 2. 编译、发布与 Git 存档

需已安装 [Git for Windows](https://git-scm.com/download/win)。

```powershell
cd d:\xiuxian
.\scripts\publish.ps1 -Version "2.17.8"
```

脚本会：编译 → 发布到 **`releases/`** → 自动 `git commit` + 标签 **`v2.17.8`**（本地存档，不 push）。详见 [`docs/发布流程.md`](docs/发布流程.md)。

### 3. 运行

1. 启动 **`releases\Xiuxian.exe`**（监听 `http://127.0.0.1:5000/api/recvMsg`）
2. inject 登录微信，回调 URL 指向本机 5000（界面可「复制 Inject 命令」）
3. WPF 绑定游戏群后，群内发送：`【ping】` / `【菜单】` / `【注册#昵称#男|女】`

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

修改 `data/assets/config/appsettings.json` 中的 inject 路径。

## 文档

> **唯一导航入口**：[docs/00-文档索引.md](docs/00-文档索引.md)（版本、角色、维护规则）

| 文档 | 说明 |
|------|------|
| [docs/00-文档索引.md](docs/00-文档索引.md) | **文档总入口**、发版检查表 |
| [docs/玩家玩法指南.md](docs/玩家玩法指南.md) | **玩家向**：指令与一天流程（与版本同步） |
| [docs/07-项目体检与优化方案.md](docs/07-项目体检与优化方案.md) | 全项目体检与优化路线图 |
| [docs/01-系统上下文与业务全景图.md](docs/01-系统上下文与业务全景图.md) | 系统边界、业务地图 |
| [docs/02-逻辑与物理架构设计.md](docs/02-逻辑与物理架构设计.md) | 分层、项目结构、后台任务 |
| [docs/03-数据流与存储规范.md](docs/03-数据流与存储规范.md) | SQLite、JSON、迁移 |
| [docs/04-接口与核心交互协议.md](docs/04-接口与核心交互协议.md) | Hook HTTP、指令协议 |
| [docs/05-部署与运维治理指南.md](docs/05-部署与运维治理指南.md) | 发布、备份、故障排查 |
| [docs/06-构思实现差距清单.md](docs/06-构思实现差距清单.md) | **未推进项**与简化说明 |
| [docs/自动推进路线图.md](docs/自动推进路线图.md) | 版本里程碑与后续 backlog |
| [docs/发布流程.md](docs/发布流程.md) | `publish.ps1` 约定 |
| [CHANGELOG.md](CHANGELOG.md) | 版本变更记录 |
| [修仙微信机器人-产品设计文档.md](修仙微信机器人-产品设计文档.md) | 原始产品构思（部分已超越） |

## 解决方案结构

```
src/Xiuxian.Desktop      WPF 主程序 + 成员/日志 UI
src/Xiuxian.WeChat       Hook 回调 / TCP+HTTP / 发送
src/Xiuxian.Game.*       游戏模块（Abstractions / Core / Commands / Content）
src/Xiuxian.Infrastructure  EF、路径、Serilog、连接监控
data/assets/             配置与 game/*.json（48 个玩法表）
```

## 当前进度（摘要）

| 阶段 | 状态 |
|------|------|
| v0.1–v1.6 | Hook、挂机四线、副本、仙盟、塔/昆仑、体质灵根等 ✅ |
| v2.0 | 贵族、结婚；P0–P3 核心玩法 ✅ |
| v2.1 | 乐园、百环跑环、终局 360 ✅ |
| v2.2–v2.3 | 成员后台、GM、多群绑定、日志优化、切换游戏群 ✅ |
| v2.4–v2.5 | 自动挂机结算、84 图、商城/令牌、野外PK/决斗、统一 CD ✅ |
| v2.6 | @ 回复、BOSS/仙奴即时战、魅力周榜、仙盟战赛季 ✅ |
| v2.7 | 征伐注册线、六部位装备、世界 BOSS、图鉴全量、跑环讨伐 ✅ |
| v2.8–v2.10 | 即时战/PVP/困难28图/神兵生肖、交易与市场、天庭战 ✅ |
| v2.9–v2.11 | 档案 CRUD、雇佣/跑环深化、WPF **可视化配置热改** ✅ |
| v2.12 | 单元测试 + CI、活动定时广播、配置分页/筛选、`commands` 热改 ✅ |
| v2.12.1 | 经济道具效果补全、通宝灵石加成、跑环衰减测试、0 警告 ✅ |
| v2.13 | 跑环提交装备、任务池验收、通宝法宝槽+1 ✅ |
| v2.14 | 跑环 91 级任务权重、统一即时战引擎收敛 ✅ |
| v2.15 | 指令注册表自动生成、统一游戏日历 Scheduler ✅ |
| v2.12 | 单元测试 + CI、活动定时广播、配置分页/筛选、commands 可视化 ✅ |
| 构思缺口 | 见 [docs/06-构思实现差距清单.md](docs/06-构思实现差距清单.md) |
| 体检与排期 | 见 [docs/07-项目体检与优化方案.md](docs/07-项目体检与优化方案.md) |

变更细节见 [CHANGELOG.md](CHANGELOG.md)。
