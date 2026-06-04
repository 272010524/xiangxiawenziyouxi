---
purpose: "给 AI 智能体使用的项目总入口与任务路由"
audience: "AI coding agent"
truth_level: "derived-from-code"
last_verified_from: "VERSION + source scan"
do_not_use_for: "customer marketing"
---

# AI Entry

## AI Usage

Read this file when:
- 你刚进入仓库，需要快速确定“先读什么、改哪里、怎么验收”。
- 你要做跨模块任务（Hook + 命令 + 配置 + 测试 + 发布）。

Do not use this file for:
- 客户演示文案。
- 玩家教程。

Primary truth sources:
- `VERSION`
- `CHANGELOG.md`
- `src/**`
- `tools/Xiuxian.Tools.Doctor/**`
- `data/assets/game/*.json`
- `docs/generated/project-stats.*`
- `docs/contracts/HOOK-RECEIVE-LOGGING-CONTRACT.md`

## 0. Purpose

这是 AI 唯一入口。后续细节分别在 `01~04`。

## 1. Project Definition

`Xiuxian` 是 C#/.NET 8 WPF 桌面宿主 + 内置 ASP.NET Core 回调服务的微信 Hook 文字游戏后端，核心运行形态是单机进程 `Xiuxian.exe` + 本地 `data/` 数据根。

## 2. Truth Sources

- 版本真相源：`VERSION`
- 变更真相源：`CHANGELOG.md`
- 实现真相源：`src/**` 与 `tools/**`
- 指令真相源：`src/Xiuxian.Game.Commands/Modules/CommandRegistrationModules.cs` + `data/assets/game/commands.json`
- 配置真相源：`data/assets/game/*.json`
- 质量门禁真相源：`tools/Xiuxian.Tools.Doctor`
- 历史参考：`docs/archive/**`（不得作为当前实现依据）

## 3. Read Order

1. `docs/ai/00-AI-ENTRY.md`
2. `docs/ai/01-SYSTEM-MAP.md`
3. `docs/ai/02-RUNTIME-ARCHITECTURE.md`
4. `docs/ai/03-DOMAIN-DATA-CONFIG.md`
5. `docs/ai/04-DEVELOPMENT-GOVERNANCE.md`
6. `docs/contracts/HOOK-RECEIVE-LOGGING-CONTRACT.md`（涉及 Hook/网络连接/接口回调/日志/WPF 连接状态时必读）

## 4. Task Routing Table

| AI 任务 | 先读 | 必查代码/配置 | 提交前检查 |
|---|---|---|---|
| 新增玩家指令 | `03`,`04` | `ICommandHandler`、`CommandRouter`、`CommandRegistrationModules`、`commands.json` | `validate-commands` + `dotnet test` |
| 修改 Hook 收发 | `02`,`04` | `src/Xiuxian.WeChat/**`、`HookInboundProcessor`、`MessagePipeline`、`appsettings.json` | `build/test/check` |
| 修改 WPF 后台 | `02`,`04` | `src/Xiuxian.Desktop/**`、`AdminApiEndpoint`、`MainViewModel` | `build/test` |
| 修改玩法配置 | `03`,`04` | `data/assets/game/*.json`、`GameConfigStore`、`validate-config` | `validate-config` + `check` |
| 修改数据库字段 | `03`,`04` | `PlayerEntity`、`XiuxianDbContext`、迁移文件 | `build/test` + 迁移验证 |
| 排查“收到不回复” | `02`,`04` | `RecvMsgEndpoint`→`HookInboundProcessor`→`MessagePipeline`→`CommandRouter` | `Doctor check` + 日志 |
| 发布前冻结核对 | `04` | `.github/workflows/ci.yml`、`scripts/smoke-release.ps1`、`VERSION`、`CHANGELOG.md` | 全量命令清单 |

## 5. Before Editing Code

必须先确认：
- `git status --porcelain`
- `VERSION` 当前版本
- 目标模块对应的 AI 文档章节
- 涉及 Hook、网络连接、接口回调、日志、WPF 连接状态前，必须先读 `docs/contracts/HOOK-RECEIVE-LOGGING-CONTRACT.md`
- 若改 `src/`、`data/assets/`、`scripts/`，最终执行构建/测试/Doctor 门禁

## 6. Never Trust These Without Verification

- 文档中的历史统计数字（必须以 Doctor 或实时扫描为准）
- `docs/archive/**` 的设计结论
- 旧阶段报告中的“已完成/未完成”状态
- 非 Hook/日志任务不得顺手修改 Hook 接收、发送、连接状态、日志链路

## 7. Document Map

- 系统边界与业务全景：`docs/ai/01-SYSTEM-MAP.md`
- 运行链路与代码结构：`docs/ai/02-RUNTIME-ARCHITECTURE.md`
- 域模型/数据/配置：`docs/ai/03-DOMAIN-DATA-CONFIG.md`
- 修改流程/门禁/排障/回滚：`docs/ai/04-DEVELOPMENT-GOVERNANCE.md`
- **文字游戏玩法现状（v2.19.73）**：`docs/75-文字游戏玩法现状收口-v2.19.73.md`
- **玩家群内指令大全**：`docs/user/PLAYER-GUIDE.md`
- 征伐/跑环/召唤兽阶段文档：`docs/37`–`docs/74`（21D 对账未实现运行时）

