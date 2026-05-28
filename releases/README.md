# 仙途修真 — 发布目录

## 运行目录（固定）

**请始终使用本目录运行，不要切换到 `v2.x.x` 子文件夹。**

| 路径 | 说明 |
|------|------|
| `releases/Xiuxian.exe` | 主程序（发布脚本只更新 exe/dll） |
| `releases/data/` | **持久化数据**（数据库、绑定群、日志、配置） |
| `releases/data/ephemeral/logs/` | **日志文件**（`xiuxian-日期.log`、`hook-日期.log`） |

升级步骤：关闭程序 → 执行 `.\scripts\publish.ps1` → 再开 `releases\Xiuxian.exe`。  
**`data/` 不会被删除**，玩家库与 `bot_settings.json` 会保留。

新电脑：复制整个 `releases/` 目录；若目标机未装 .NET 8：

```powershell
.\scripts\publish.ps1 -SelfContained
```

### 推荐启动顺序（v2.19.3+）

1. 启动 `Xiuxian.exe`（日志：`手动 inject 模式`）  
2. 确认 TCP 已监听（61108 或 61109）  
3. **手动 inject** 登录微信  
4. 群内发 `【菜单】` 验证  

`data/assets/config/appsettings.json` 默认 `AutoStartInject: false`。

---

## 版本信息

当前版本见根目录 **`VERSION`**（当前 **2.19.23**）与 `releases/build-info.json`。

| 版本段 | 摘要 |
|--------|------|
| 2.19.23 | Hook TCP 连接态去伪与启动诊断链路修复，避免假“已连接”状态 |
| 2.19.2 | 人物属性/升级/结缘定稿，GM 速成采集、种植、历练和道具直发 |
| 2.19.x | 生活技能/炼丹配置化、统一文案表、真实 @ 基础能力 |
| 2.18.x | 生活技能、洞府、种植、结缘、师徒主干批量补齐 |
| 2.17.x | Hook 修复、手动 inject 默认、安全加固、Git 发版存档 |
| 2.15–2.16 | 指令注册表、游戏日历、后台 Tick |
| 2.11–2.14 | 配置热改、测试/CI、跑环、即时战收敛 |
| 2.8–2.10 | PVP、困难图、天庭战、交易市场 |

详见根目录 [CHANGELOG.md](../CHANGELOG.md)。

---

## 历史版本归档（仅供参考）

旧发布曾放在 `releases/v2.1.4/` 等子目录。若你曾在子目录里玩过，首次用固定目录发布时，脚本会自动把该目录下的 `data/` 迁到 `releases/data/`。


