# 仙途修真 — 发布目录

## 运行目录（固定）

**请始终使用本目录运行，不要切换到 `v2.x.x` 子文件夹。**

| 路径 | 说明 |
|------|------|
| `releases/Xiuxian.exe` | 主程序（发布脚本只更新 exe/dll） |
| `releases/data/` | **持久化数据**（数据库、绑定群、日志、配置） |
| `releases/data/ephemeral/logs/` | **日志文件**（`xiuxian-日期.log`、`hook-日期.log`、`README.txt`） |

升级步骤：关闭程序 → 执行 `.\scripts\publish.ps1` → 再开 `releases\Xiuxian.exe`。  
**`data/` 不会被删除**，玩家库与 `bot_settings.json` 会保留。

新电脑：复制整个 `releases/` 目录；若目标机未装 .NET 8，发布时使用：

```powershell
.\scripts\publish.ps1 -SelfContained
```

---

## 历史版本归档（仅供参考）

旧发布曾放在 `releases/v2.1.4/` 等子目录。若你曾在子目录里玩过，首次用固定目录发布时，脚本会自动把该目录下的 `data/` 迁到 `releases/data/`。

| 版本 | 目录 | 摘要 |
|------|------|------|
| 2.1.4 | [v2.1.4/](v2.1.4/) | 多群绑定、日志可复制 |
| 2.1.3 | [v2.1.3/](v2.1.3/) | TCP 61108 收消息 |
| 2.1.2 | [v2.1.2/](v2.1.2/) | Hook PUT、绑定群 |
| 2.1.1 | [v2.1.1/](v2.1.1/) | 仪表盘 UI |
| 2.1.0 | [v2.1.0/](v2.1.0/) | 乐园、跑环、终局 |

当前版本号见根目录 **`VERSION`**（当前 **2.12.0**）与 `releases/build-info.json`（发布脚本写入）。

| 版本段 | 摘要 |
|--------|------|
| 2.7.x | 征伐注册线、六部位装备、世界 BOSS、图鉴全量、跑环讨伐 |
| 2.6.x | @ 回复、即时战、魅力、仙奴、仙盟战 |
| 2.5.x | 商城、令牌、野外 PK、决斗、统一 CD |
| 2.4.x | 自动挂机结算、84 图、轮道 |

详见根目录 [CHANGELOG.md](../CHANGELOG.md)。
