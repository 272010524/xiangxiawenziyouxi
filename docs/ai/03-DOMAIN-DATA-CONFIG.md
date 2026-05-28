---
purpose: "给 AI 智能体使用的业务域、数据模型、配置映射与指令注册规则"
audience: "AI coding agent"
truth_level: "derived-from-code"
last_verified_from: "VERSION + source scan"
do_not_use_for: "customer marketing"
---

# Domain, Data And Config

## AI Usage

Read this file when:
- 你要改玩法规则、状态字段或配置文件。
- 你要新增命令并同步配置/测试。

Do not use this file for:
- 运行链路调试（看 `02`）。

Primary truth sources:
- `src/Xiuxian.Game.Core/**`
- `src/Xiuxian.Game.Commands/**`
- `src/Xiuxian.Game.Content/**`
- `data/assets/game/*.json`
- `data/assets/game/commands.json`

## 1. Domain Inventory

- Player/Growth
- LifeSkill/Forge/Alchemy
- Dungeon/HardDungeon/Expedition
- Combat/PVP/Realtime
- Guild/Party/Social
- Economy/Shop/Trade
- Endgame/Advanced Systems

## 2. Domain To Code Map

| Domain | Commands | Main Handlers | Services | Config Files | State Fields | Tests |
|---|---|---|---|---|---|---|
| Player/Growth | 注册、属性、升级 | `*Register*`,`*Attribute*` | `PlayerService` | `realms.json`,`exp_levels.json` | `Players` 表基础字段 | `tests/*Player*` |
| Run Ring | 跑环、提交跑环 | `RunRing*Handler` | `RunRing*Service` | `run_ring.json` | `RunRingJson` | `RunRing*Tests` |
| Dungeon | 副本相关 | `*Dungeon*Handler` | `DungeonService`,`HardDungeonService` | `dungeons.json`,`hard_dungeons.json`,`expedition.json` | `PendingDungeon*`,`HardDungeonJson` | `Combat*`,`CommandRegistry*` |
| Combat | 攻击、防御、挑战 | `*Fight*`,`*Challenge*` | `RealtimeCombatService` | 多域配置 | 战斗会话内存态 + 玩家字段 | `CombatTurnResolverTests` |
| Social | 仙盟、组队、道侣、师徒 | `Guild*`,`Party*`,`Partner*`,`Mentorship*` | 对应域服务 | `guild.json`,`partner.json`,`mentorship.json` | `GuildId`,`PartyId`,JSON 扩展 | `*Admin*`,`*Schedule*` |
| Economy/Trade | 商城、交易市场 | `Shop*`,`Trade*`,`Market*` | `Economy*`,`Trade*` | `shop.json`,`trade_market.json` | 货币与交易状态字段 | `Economy*Tests` |

> 指令精确数量以 `Doctor validate-commands` 或 `docs/generated/command-registry*.md` 为准。

## 3. Command To Handler Map

- 真实注册入口：`src/Xiuxian.Game.Commands/Modules/CommandRegistrationModules.cs`
- Router：`src/Xiuxian.Game.Commands/CommandRouter*`
- 生成表：`data/assets/game/commands.json`

## 4. Database Model

- 数据库：`data/assets/db/xiuxian.db`（SQLite）
- 主要实体：`PlayerEntity`、`GuildEntity`、`PartyEntity`、`MessageDedupEntity` 等
- 迁移：`src/Xiuxian.Infrastructure/Data/Migrations/**`

## 5. PlayerEntity State Map

- 标量：等级、修为、货币、关系 ID、时间戳
- JSON 扩展：`RunRingJson`、`HardDungeonJson`、`PlayerFlagsJson`、`CooldownsJson`、`FarmJson`、`EndgameJson` 等
- 规则：兼容旧档优先；新增字段需可回退/可默认

## 6. Game Config Files

- 主目录：`data/assets/game/`
- 文件数量以 Doctor stats 为准（当前由 `project-stats.md` 反映）
- 常见核心文件：
  - `items.json`
  - `commands.json`
  - `dungeons.json`
  - `hard_dungeons.json`
  - `expedition.json`
  - `run_ring.json`
  - `maps.json`
  - `life_skills.json`
  - `activity_schedule.json`

## 7. Config Loading And Validation

- 加载：`GameConfigStore`（启动 + reload）
- 校验：Doctor `validate-config`
  - 解析
  - 重复 id/key
  - 概率/权重
  - 引用存在性
  - schemaVersion 基础约束

```mermaid
flowchart LR
  JSON[data/assets/game/*.json] --> Store[GameConfigStore]
  Store --> Core[Game.Core Services]
  JSON --> Doctor[Xiuxian.Tools.Doctor validate-config]
```

## 8. Command Registry Rules

1. Handler 必须在模块中显式 `Register<Handler>`
2. 命令名/别名冲突必须失败
3. `commands.json` 数量必须与注册项一致
4. 忽略项必须 `Handler|reason`

## 9. How To Add A Domain Feature

1. 先定域（命令、服务、配置、状态字段）
2. 新增或扩展 Handler 与 Service
3. 更新模块注册
4. 更新配置 JSON + `GameConfigStore`
5. 增加测试
6. 跑 Doctor + build/test

## 10. Risky Data Areas

- 玩家 JSON 结构演进（兼容性）
- 交易与货币结算原子性
- 战斗状态与结算重复发放风险
- `commands.json` 与注册漂移

