---
purpose: "给 AI 智能体使用的运行架构、消息链路和关键类索引"
audience: "AI coding agent"
truth_level: "derived-from-code"
last_verified_from: "VERSION + source scan"
do_not_use_for: "customer marketing"
---

# Runtime Architecture

## AI Usage

Read this file when:
- 需要改入站/路由/出站链路。
- 需要定位 WPF 与后端服务耦合点。

Do not use this file for:
- 玩法规则数值（看 `03`）。

Primary truth sources:
- `src/Xiuxian.Desktop/**`
- `src/Xiuxian.WeChat/**`
- `src/Xiuxian.Game.*/**`

## 1. Solution Layout

- `src/Xiuxian.Desktop`：WPF 宿主与 UI
- `src/Xiuxian.WeChat`：Hook 入站/出站、消息管道、Admin API
- `src/Xiuxian.Game.Abstractions`：接口与 DTO
- `src/Xiuxian.Game.Commands`：命令路由与 Handler 注册
- `src/Xiuxian.Game.Core`：领域实现
- `src/Xiuxian.Game.Content`：配置加载
- `src/Xiuxian.Infrastructure`：EF/路径/日志/运维基础设施
- `tools/Xiuxian.Tools.Doctor`：治理门禁工具

## 2. Project Responsibilities

| 项目 | 主要职责 |
|---|---|
| `Xiuxian.Desktop` | 创建 `WebApplication`、注册依赖、启动 WPF |
| `Xiuxian.WeChat` | 回调端点、Parser、Pipeline、Sender、诊断 |
| `Xiuxian.Game.Commands` | `CommandRouter` + `ICommandHandler` 注册 |
| `Xiuxian.Game.Core` | 玩家、战斗、副本、社交等业务实现 |
| `Xiuxian.Game.Content` | `GameConfigStore` 加载全部玩法 JSON |
| `Xiuxian.Infrastructure` | `DataPaths`、数据库、日志、连接状态 |

## 3. Process Startup

关键入口：`src/Xiuxian.Desktop/Hosting/ApplicationHost.cs`

启动顺序（简化）：
1. 初始化 `DataPaths`
2. 加载 `appsettings.json`
3. 初始化日志广播
4. 注册 DB/WeChat/Content/Core/Commands
5. Map 端点：`MapRecvMsg`、`MapHookWebSocket`、`MapLogStream`、`MapAdminApi`
6. 启动 Kestrel 与后台服务

## 4. Hook Inbound Flow

关键文件：
- `src/Xiuxian.WeChat/Endpoints/RecvMsgEndpoint.cs`
- `src/Xiuxian.WeChat/Inbound/HookInboundProcessor.cs`
- `src/Xiuxian.WeChat/Pipeline/MessagePipeline.cs`

```mermaid
flowchart LR
  Hook --> Recv[RecvMsgEndpoint]
  Recv --> Parser[HookInboundProcessor]
  Parser --> Pipeline[MessagePipeline]
  Pipeline --> Router[CommandRouter]
  Router --> Handler[ICommandHandler]
  Handler --> Service[Game.Core Services]
  Service --> DB[(SQLite)]
```

## 5. Command Dispatch Flow

1. 文本标准化 `InboundTextNormalizer`
2. 命令解析 `CommandTextParser`
3. 路由分发 `ICommandRouter.DispatchAsync`
4. Handler 执行并返回 `CommandResult`
5. 有回复则走发送链路

## 6. Outbound Reply Flow

`MessagePipeline` -> `IWeChatSender` (`HookWeChatSender`) -> Hook API。

## 7. WPF Admin Flow

- UI：`MainWindow.xaml` + `MainViewModel`
- 后端接口：`src/Xiuxian.WeChat/Endpoints/AdminApiEndpoint.cs`
- 管理台读取连接状态、Doctor 状态摘要、日志、成员、配置。

## 8. Background Services

示例（以代码注册为准）：
- Hook TCP 入站服务
- Hook 连接监控
- 游戏定时 Tick 服务（世界 BOSS/赛季等）
- 配置加载服务

## 9. Diagnostics And Logging

- Hook 诊断接口：`IHookPipelineDiagnostics`
- 实现：`HookPipelineDiagnostics`
- 记录阶段：HTTP/TCP 入站、解析、过滤、路由、出站
- 安全策略：脱敏 + ring buffer + best-effort（失败不阻塞主链路）

## 10. Critical Interfaces

- `ICommandHandler`
- `ICommandRouter`
- `IMessagePipeline`
- `IWeChatSender`
- `IHookPipelineDiagnostics`
- `IPlayerService` 及各域服务接口

## 11. Extension Points

- 新命令：新增 Handler + 模块注册 + `commands.json` 同步
- 新配置：新增 JSON + `GameConfigStore` 映射 + 校验规则
- 新诊断：扩展 `IHookPipelineDiagnostics` 事件字段

