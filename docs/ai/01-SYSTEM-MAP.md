---
purpose: "给 AI 智能体使用的系统边界、业务域和能力地图"
audience: "AI coding agent"
truth_level: "derived-from-code"
last_verified_from: "VERSION + source scan"
do_not_use_for: "customer marketing"
---

# System Map

## AI Usage

Read this file when:
- 需要判断某个需求属于哪个业务域。
- 需要判断“已实现/简化实现/历史方案”。

Do not use this file for:
- 细粒度类级修改步骤（看 `02/03/04`）。

Primary truth sources:
- `src/**`
- `data/assets/game/*.json`
- `CHANGELOG.md`

## 1. What This Project Is

面向微信群聊的修仙文字游戏后端，包含：
- 玩家交互（群聊命令）
- 运营后台（WPF）
- 微信 Hook 入站/出站
- 配置驱动玩法（JSON）
- SQLite 持久化

## 2. Runtime Shape

- 单机主进程：`releases/Xiuxian.exe`
- 入站：HTTP 回调 + TCP 兜底
- 出站：Hook API
- 数据根：`{exe}/data`

## 3. Actors And Boundaries

- 玩家（微信群消息发送者）
- 运营/管理员（WPF 后台）
- 微信 PC + Hook
- `Xiuxian.exe`（业务宿主）
- SQLite（`data/assets/db/xiuxian.db`）
- 游戏配置 JSON（`data/assets/game/*.json`）

## 4. C4 Context

```mermaid
flowchart LR
  Player[玩家/群聊]
  WeChat[微信PC+Hook]
  App[Xiuxian.exe]
  DB[(SQLite)]
  CFG[(game/*.json)]
  Admin[WPF 管理员]

  Player --> WeChat
  WeChat -->|HTTP/TCP| App
  App -->|发送回复| WeChat
  App --> DB
  App --> CFG
  Admin --> App
```

## 5. Player Journey

1. 玩家发 `【指令#参数】`
2. Hook 推送到本机回调
3. 系统解析并路由到 Handler
4. Handler 调用领域 Service 更新状态
5. 回复通过 Hook API 发回群聊

## 6. Operator Journey

1. 打开 WPF 后台
2. 查看连接态/日志/成员/配置
3. 执行绑定群、配置热改、数据管理
4. 通过 Admin API 驱动后台操作

## 7. Business Domain Map

- 账号与成长：注册、等级、修为、境界
- 探索与挂机：历练、打坐、采集
- 装备与养成：锻造、洗练、附灵、体质/灵根/道果
- 副本与战斗：普通/困难/征伐/世界BOSS
- 社交系统：仙盟、组队、道侣、师徒、结婚
- 经济系统：商城、货币兑换、交易市场
- 运营治理：Doctor、测试、CI、发布门禁

## 8. Feature Status Matrix

| 类型 | 说明 |
|---|---|
| Implemented | 主干玩法与运营后台已可运行 |
| Simplified | 部分玩法按“文案+结算”简化，而非全模拟 |
| Config-driven | 大部分玩法参数来自 `data/assets/game/*.json` |
| Generated | `docs/generated/project-stats.*`、命令注册表由工具生成 |
| Historical | `docs/archive/**` 只作历史参考 |
| Unknown | 文档与代码冲突时以代码/Doctor 输出为准 |

### 8.1 文字游戏近期上线（至 v2.19.73）

| 域 | 版本 | 运行时要点 |
|---|---|---|
| 跑环 2.0 | 2.19.67–72 | 91+；周 3 轮；宝盒/仙气；任务池配额；干扰/装备环 |
| 征伐令 | 2.19.58–70 | 购买/扫荡/雇佣；日 300；TokenLevel 升阶 |
| 召唤兽 | 2.19.71 | **自动结算 MVP**（非参与式 A/技能） |
| 祖神套装掉落 | 2.19.73 | 仅兽胜后概率+保底；无套装战效 |
| 灵根技能基础 | 2.19.65–66 | 学习/查看；伤害未接征伐/兽战 |
| 昆仑试炼 MVP | 2.19.57 | 1V1/2V2/3V3 |
| 征伐令奖励加成 / 参与式兽战 | — | **未实现**；`docs/71`–`74` 对账中 |

收口总表：`docs/75-文字游戏玩法现状收口-v2.19.73.md`。

## 9. Explicit Non-goals

- 本文不作为客户宣传稿。
- 本文不替代源码细节索引。
- 本文不承诺历史文档中的所有方案仍有效。

