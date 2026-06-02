---
purpose: "给 AI 智能体使用的 Hook 接收/回调/日志保护契约（禁止破坏）"
audience: "AI coding agent"
truth_level: "derived-from-code"
last_verified_from: "VERSION + source scan"
do_not_use_for: "customer marketing"
---

# HOOK RECEIVE LOGGING CONTRACT

## AI Usage

Read this file when:
- 涉及 `Hook`、网络连接、接口回调、消息管道、日志链路、WPF 连接状态。
- 涉及 `RecvMsgEndpoint`、`HookInboundProcessor`、`MessagePipeline`、`HookWeChatSender`、`ConnectionState`。

Do not use this file for:
- 玩法改动说明。
- 客户文案。

Primary truth sources:
- `src/Xiuxian.Desktop/Hosting/ApplicationHost.cs`
- `src/Xiuxian.WeChat/Endpoints/RecvMsgEndpoint.cs`
- `src/Xiuxian.WeChat/Inbound/HookInboundProcessor.cs`
- `src/Xiuxian.WeChat/Pipeline/MessagePipeline.cs`
- `src/Xiuxian.WeChat/Sending/HookWeChatSender.cs`
- `src/Xiuxian.WeChat/Inbound/HookTrafficLogger.cs`
- `src/Xiuxian.Infrastructure/Hosting/ConnectionState.cs`
- `data/assets/config/appsettings.json`

## 1. 当前 Hook 接收模式（稳定基线）

- HTTP 回调入口：`http://127.0.0.1:5000/api/recvMsg`
- TCP 接收端口：`127.0.0.1:61108`（fallback `61109`）
- Hook API 发送端口：`http://127.0.0.1:19088`
- 默认 `ReceiveMode`：`tcp`（仅 TCP 61108 入站；HTTP 回调保留供健康检查）
- `EnableTcpSessionRecovery`：默认 **`true`**（exe 运行期间周期 config 脉冲 + wechat_init，**不** inject/不登录微信）
- 本程序**不**提供 Inject 命令、**不**启动 inject.exe
- `EnableHookApiProbe`：当前默认值为 `true`（周期探测启用）
- `EnableStaleRecovery`：当前默认值为 `true`（孤儿 TCP / 假死时 config 脉冲 + 必要时 refresh inject）

> 契约要点：以上为当前可用状态，后续非授权任务不得改动这些连接链路开关与端口。

## 2. 当前入站链路（必须保持）

1. Hook 回调进入 `RecvMsgEndpoint`（HTTP）或 `HookTcpInboundHostedService`（TCP）。
2. 原始包体先按 `HookRecv` 分类记录摘要，并进入 `HookTrafficLogger` 文件日志。
3. `HookInboundProcessor` 调用 `HookMessageParser.TryParse` 解析为 `InboundMessage`。
4. 解析成功后进入 `IMessagePipeline.EnqueueAsync`（实现为 `MessagePipeline`）。
5. `ConnectionState.NotifyCallbackReceived()` 更新连接状态与回调计数。
6. 过滤规则：
   - 机器人自身消息过滤（`HookSelfMessageFilter`）
   - 未绑定群过滤（`IsGameChatAllowed`，空绑定列表兼容放行）
7. HTTP 回调只要收到请求并处理链路，返回 `200 OK`（`{ ok = true }`）。

## 3. 当前出站链路（必须保持）

- 发送器：`HookWeChatSender`（`IWeChatSender`）
- 文本发送接口：`/api/send_text_msg`
- @消息发送接口：`/api/send_at_text`
- 长消息分片规则：按 `MaxMessageLength` 切片后逐片发送
- 发送日志：通过 `HookTrafficLogger.LogOutbound` 写摘要 + 文件详细体

## 4. 当前日志规则（必须保持）

- Hook 收包日志：`HookTrafficLogger.LogInbound`
- Hook 发包日志：`HookTrafficLogger.LogOutbound`
- UI 日志展示：摘要优先；大体积内容截断显示
- 完整 Hook 报文：写入文件滚动日志，不持续灌入 UI 文本框
- 敏感信息：不得向外部通道透传 token/openid/cookie 等敏感字段
- 性能约束：禁止把大段原始 JSON 逐条全量刷 UI，避免卡顿与误判“掉线”

## 5. 当前 WPF 连接状态规则（必须保持）

- 状态源：`ConnectionState`
- 判定原则：
  - 最近收到回调 => `FullyConnected`
  - TCP 监听并有客户端 => `HookApiOnline`
  - 仅监听 => `CallbackReady`
- 回调计数刷新：来自 `NotifyCallbackReceived`
- 禁止伪造在线：不能仅依赖“发送 API 可达”来宣称 FullyConnected
- 其他模块改动不得顺带改连接状态判定逻辑

## 6. DO NOT CHANGE（未授权禁止）

- 不要随意修改 Hook 回调 URL
- 不要随意修改 TCP/HTTP 接收模式
- 不要恢复自动 inject（历史关闭策略）或反向强制切换自动策略
- 不要恢复周期 Hook API 探测（历史关闭策略）或反向强制切换探测策略
- 不要恢复假死自动 re-inject（历史关闭策略）或反向强制切换急救策略
- 不要让每条群消息都触发全局 UI 刷新
- 不要把完整 Hook 原始包体写入 UI 日志
- 不要在非日志页持续刷新大文本日志框
- 不要让连接状态依赖单纯发送 API 探测
- 不要为了改玩法、指令、配置、测试而顺手改 Hook/日志链路

## 7. 允许修改条件（仅用户明确授权）

只有用户明确表达以下意图，才允许改 Hook/日志链路：

- “允许修改 Hook 接收”
- “允许修改连接状态”
- “允许修改日志链路”
- “修复 Hook 收不到消息”
- “修复 Hook 发送失败”
- “修复 WPF 连接状态显示”

## 8. 标准排障顺序（必须遵守）

1. 先读 `docs/contracts/HOOK-RECEIVE-LOGGING-CONTRACT.md`
2. 再读 `docs/ai/02-RUNTIME-ARCHITECTURE.md`
3. 再读 `docs/ai/04-DEVELOPMENT-GOVERNANCE.md`
4. 再检查 `appsettings.json`
5. 再检查 `RecvMsgEndpoint` / Parser / Pipeline / Sender / Diagnostics
6. 最后才允许提出代码改动

## 9. 当前已知正常状态（冻结结论）

- 当前 Hook 接收回调已恢复正常
- 当前日志记录已恢复正常
- 当前 WPF 连接状态显示已恢复正常
- **启动时序**：手动 inject 模式下仅 sync config + 探测 Hook API + wechat_init，**禁止**启动 inject.exe/微信；`AutoStartInject=true` 时才自动 inject
- **孤儿 TCP**：Hook API 在线但 TCP 从未连入本程序时，约 20s 内 `HookOrphanTcpRecoveryHostedService` 触发 config 脉冲 + wechat_init（手动模式不 inject）
- 当前不需要继续改 Hook/日志链路
- 后续开发默认将该链路视为稳定基线

