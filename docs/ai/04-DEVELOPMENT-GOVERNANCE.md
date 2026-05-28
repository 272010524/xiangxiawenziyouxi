---
purpose: "给 AI 智能体使用的安全修改流程、门禁、发布、排障与回滚手册"
audience: "AI coding agent"
truth_level: "derived-from-code"
last_verified_from: "VERSION + source scan"
do_not_use_for: "customer marketing"
---

# Development Governance

## AI Usage

Read this file when:
- 你要改代码并保证可提交、可复现、可回滚。
- 你要执行发布前核对或线上故障排查。

Do not use this file for:
- 玩法背景介绍。

Primary truth sources:
- `tools/Xiuxian.Tools.Doctor/**`
- `.github/workflows/ci.yml`
- `scripts/publish.ps1`
- `scripts/smoke-release.ps1`

## 1. Editing Rules For AI Agents

- 不直接信任历史文档数字，必须二次扫描或跑 Doctor。
- 变更 `src/`、`data/assets/`、`scripts/` 后，至少执行 build/test/Doctor。
- 不改玩法时不要顺手重构业务逻辑。
- Hook/日志链路是受保护契约：修改前必须确认用户明确授权，并先读 `docs/contracts/HOOK-RECEIVE-LOGGING-CONTRACT.md`。

## 2. Add A New Command

1. 新增 `ICommandHandler` 实现（`src/Xiuxian.Game.Commands/Handlers`）
2. 在 `CommandRegistrationModules` 注册
3. 同步 `data/assets/game/commands.json`（通过同步脚本/工具）
4. 增加命令测试
5. 执行 `validate-commands`

## 3. Add A New Domain Feature

1. 抽象接口（必要时在 `Abstractions`）
2. 在 `Game.Core` 实现
3. 补齐 Handler 入口
4. 加配置文件与加载逻辑
5. 加测试与 Doctor 校验

## 4. Add Or Change Config

1. 修改 `data/assets/game/*.json`
2. 更新 `GameConfigStore` 映射
3. 执行 `validate-config`
4. 增加对应测试（反序列化/行为）

## 5. Add Or Change Database State

1. 更新实体与映射
2. 生成迁移
3. 确保读取旧档有默认值
4. 执行测试（含回归）

## 6. Add Or Change WPF Admin UI

1. 修改 View/ViewModel
2. 如需后端数据，扩展 `AdminApiEndpoint`
3. 保持 UI 不直接执行业务事务逻辑

## 7. Test Strategy

- 单测主目录：`tests/Xiuxian.Game.Tests`
- 治理测试：`tests/Xiuxian.Game.Tests/Governance`
- 优先行为测试，不依赖私有实现细节

## 8. Doctor Gate

- 工具入口：`tools/Xiuxian.Tools.Doctor/Program.cs`
- 子命令：
  - `validate-commands`
  - `validate-config`
  - `validate-files`
  - `stats` / `stats --check`
  - `check`（聚合门禁）

## 9. Local Verification Commands

```powershell
dotnet restore Xiuxian.sln
dotnet build Xiuxian.sln -c Release
dotnet test Xiuxian.sln -c Release
dotnet run --project tools/Xiuxian.Tools.Doctor/Xiuxian.Tools.Doctor.csproj -- validate-commands
dotnet run --project tools/Xiuxian.Tools.Doctor/Xiuxian.Tools.Doctor.csproj -- validate-config
dotnet run --project tools/Xiuxian.Tools.Doctor/Xiuxian.Tools.Doctor.csproj -- validate-files
dotnet run --project tools/Xiuxian.Tools.Doctor/Xiuxian.Tools.Doctor.csproj -- stats --check
dotnet run --project tools/Xiuxian.Tools.Doctor/Xiuxian.Tools.Doctor.csproj -- check
powershell -ExecutionPolicy Bypass -File .\scripts\smoke-release.ps1
```

## 10. Release Checklist

1. `VERSION` 与 `CHANGELOG.md` 一致
2. build/test/Doctor/check 全通过
3. 冒烟脚本通过
4. 无异常未跟踪产物误入版本管理

## 11. Operations Runbook

- 运行主程序：`releases/Xiuxian.exe`
- 核查配置：`data/assets/config/appsettings.json`
- 核查 Hook 状态：WPF 概览 + 日志 + Hook 诊断
- 核查 Doctor 最近状态：`data/runtime/doctor-last-run.json`

## 12. Troubleshooting

### Hook 收不到消息
- 先确认是否有明确授权改 Hook/日志链路；无授权仅做排查与结论，不改链路实现
- 先读 `docs/contracts/HOOK-RECEIVE-LOGGING-CONTRACT.md`
- 查 `RecvMsgEndpoint` 映射路径与监听地址
- 查 `HookInboundProcessor` 是否记录入站
- 查 Hook 配置与 `ReceiveMode` 对齐

### 收到但不回复
- 先确认是否有明确授权改 Hook/日志链路；无授权仅定位问题
- 查 `MessagePipeline` 过滤（自消息/未绑定群）
- 查 `CommandRouter` 命中与 Handler 注册
- 查发送器 `IWeChatSender` 与 Hook API 可达性

### 配置校验失败
- 先跑 `validate-config`
- 按输出定位文件、字段、引用

### 战斗/状态异常
- 查对应域 Service 与玩家 JSON 状态字段
- 对照最近变更（`CHANGELOG.md` + git diff）

## 13. Rollback

1. 确认目标版本号（`VERSION`/tag）
2. 回退代码到目标 commit/tag
3. 恢复 `data/assets` 备份
4. 重新执行 build/test/Doctor

## 14. Security Rules

- 所有可写路径必须在 `{exe}/data`
- 不在日志输出敏感 token/openid 明文
- 不执行未经确认的远端推送与部署

