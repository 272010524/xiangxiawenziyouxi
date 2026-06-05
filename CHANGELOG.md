# 更新日志

格式基于 [Keep a Changelog](https://keepachangelog.com/zh-CN/1.0.0/)，版本号遵循 [语义化版本](https://semver.org/lang/zh-CN/)。

## [2.19.92] - 2026-06-05

### Changed
- **升级修为曲线**：`realm_exp_curve.json` 写入客户参考的 1–210 逐级所需修为 + 211+ 固定档（1.5亿/2亿/2.5亿/3.5亿/5亿）；停用运行时 Bootstrap 覆盖。
- **等级成长**：`level_growth_rules.json` 已按客户 10 档区间（生命/攻防/四维/潜能）配置，升级回复沿用 `LevelGrowthService` 明细。
- **文档**：`docs/等级经验表.csv` 与 `scripts/generate-realm-exp-curve.py` 同步新曲线。

## [2.19.91] - 2026-06-05

### Changed
- **选择基础灵根**成功提示：91 级变异指引改为 `【变异灵根#】可选风雷阳冰暗`（不再写「开启异灵根变异 / 选择变异灵根#雷系」）。

## [2.19.90] - 2026-06-05

### Changed
- **人物属性**：`👫性别` 行改为符号展示（男 `👨🏻‍🦰`、女 `👩🏻`），不再显示「男/女」文字。

## [2.19.89] - 2026-06-05

### Changed
- **ping 路由**：已绑群后，非绑定群不再响应 ping（从入站豁免列表移除）；仅绑定群、私聊，或未配置绑群时的群可连通测试。回复文案仍为 `🍀我在线 [绑定]` / `[非绑定]`。

## [2.19.88] - 2026-06-05

### Changed
- **ping 连通回复**：改为 `@昵称` + `🍀我在线 [绑定]` / `🍀我在线 [非绑定]`（按当前群是否在绑定列表区分）；非绑定群也可发 ping 测试连通。

## [2.19.87] - 2026-06-04

### Fixed
- **27A 灵根与历练门槛不一致**：`选择基础灵根` 走 `SpiritualRootGameplayService` 时未写 `PlayerFlagsJson.BasicRootChosen`，导致已选灵根仍提示「请先选择基础灵根」。现选灵根时同步写标志，且 `历练/升级` 门槛同时认可 `spiritualRoot` 已选状态（已选玩家无需重选）。

## [2.19.86] - 2026-06-01

### Added
- **Hook 会话恢复**（`HookSessionRecoveryHostedService`）：exe 启动后自动同步 `config.ini`、TCP 脉冲重连、`wechat_init`；周期检测「API 在线但无 TCP/回调」并恢复。**不**启动 inject.exe。
- 配置：`EnableSessionRecovery`（默认 true）、`SessionRecoveryMaxAttempts`、`OrphanTcpRecoverySeconds`。

### Fixed
- 修复 v2.19.85 删除自动刷新后，已 inject 微信在 exe 重启后无法收消息的问题。

## [2.19.85] - 2026-06-01

### Removed
- **Hook inject 减法**：删除 `HookInjectLauncher`、`HookAutoInjectHostedService`、`HookOrphanTcpRecoveryHostedService`、`HookInjectRefreshPolicy`、`HookInjectArgsBuilder`、Inject 命令对话框与「复制 Inject」UI。
- 配置项：`AutoStartInject`、`AutoRefreshInject`、`InjectExePath`、`InjectJsonArgs`、`EnableStaleRecovery` 等；不再由本程序启动/刷新 inject 或假死 re-inject。

### Changed
- 宿主仅保留 HTTP/TCP 入站、19088 发消息、TCP 首次连入时 `wechat_init` + `config.ini` 同步。
- `HookOptions` 精简；`publish.ps1` 合并键与文档改为「外部手动 inject」流程。

## [2.19.84] - 2026-06-03

### Added
- **元婴系统（客户《探索 元婴》）**：七重凝练（凝丝→法相）、化婴丹+先天灵液 roll、元婴升级（灵髓+元力曲线）、重凝/定灵重凝。
- 探索：`nascent_explore.json` 28 图、神识门槛、探索度、机遇三选一、灵髓/元力/未鉴定仙缘；`一键探索`。
- 秘境：8 人房 `NascentRelicMatchStore`、报名/满员结算排名、领取奖励。
- 仙缘：`xianyuan.json` 12 类 + 收集档位加成；鉴定/一键鉴定。
- 干扰：3 分钟 CD、偷灵石/失败，跑环完成仍记任务（`DisturbAsync`）。
- 命令：元婴境界、元婴重凝、定灵重凝、机遇1~3、秘境列表/报名/领取等；`NascentSoulCalculatorTests`。

### Changed
- 替换旧 MVP（仅 `RealmTier++` + 修为升级 + 随机神力探索）。

### Note
- 探索事件池、100% 里程碑、大道树/神兵碎片、秘境 15 分钟定时开赛与详细战报等为 **MVP+**，见 `docs/玩法规则总纲.md` 附录 A。

## [2.19.83] - 2026-06-03

### Added
- 昆仑修炼室（客户 6.1 确认）：`kunlun_cultivation_room.json` **active**；入场/修炼/结束、双人邀请/同意/结束/领取；`【修炼#小时】` 兼容入场+开始。
- `KunlunCultivationRoomService`：30 灵晶入场与预扣、单人基础 120 万修为/时、无双修倍率、双人取高洞府/灵阵感悟与熟练度；>12h 自动扣延时令（上限 24h）；与历练/打坐/采药/挖矿互斥；红名≥100 禁入。
- 挂机 `昆仑修炼` 由 `AfkSettlementService` 自动结算；单元测试 `KunlunCultivationRoomTests`。

### Changed
- 旧 `KunlunService.CultivateAsync` 即时扣费路径在修炼室 active 时改由修炼室服务承接说明页与兼容命令。

## [2.19.82] - 2026-06-03

### Added
- 昆仑试炼二期（客户确认）：【即时试炼】固定公平属性、不加减⭐；【消除试炼挂机惩罚】绑定天晶×100；规则文案 24h 开放。
- `kunlun_trial_rules` 增补 `banLiftBoundTianjingCost` / `instantTrialEnabled` / `open24Hours`。

### Changed
- `kunlun_cultivation_room.json` 草案对齐客户口径（120万/时基础、无双修倍率、双人取高洞府加成）；**修炼室运行时仍未接入**。

## [2.19.81] - 2026-06-03

### Added
- 阶段 23F：套装重铸（随机×3 锤）/ 指定套装重铸（×5 锤）；仅已穿戴 SSS+ 套装仙器；`equipment_set_reforge_rules.json` active。
- 洗练/洗炼限制为**已穿戴**装备；全潜能 affix 穿戴加点、取下/替换扣回（含已分配四维）。
- 锻造成功率：`EquipmentForgeSuccessCalculator` 汇总锻造等级、强化成功率、天阶鼎（`tianjie_forge_ding`）与一次性神锻加成；仙器上限 75%，普通锻造同步 life skill 加成。

## [2.19.80] - 2026-06-03

### Added
- 阶段 23E：仙器器胚（3×同境界 S+）、锻造仙器/锻造套装仙器（器胚+器灵+本源）、成功率上限 75%、失败仅损器胚。
- 仙器生成：EX 必第三属性、1/1000 第三/第四属性、套装名入装备名、属性上限展示。
- 成长：融合仙器喂养 10/20/30/40/50 档、五档线性加成（攻/防 600、生命 1200 每级）、成长值交换（灵晶×100）。
- SSS/EX 锻造全服群公告；命令【仙器】【锻造器胚】【锻造仙器】【锻造套装仙器】【融合仙器】【成长值转移】等。

## [2.19.79] - 2026-06-03

### Added
- 阶段 23A–23D（客户 6.3 装备篇）：洗练/洗炼全属性重 roll、阶梯洗练石消耗；六部位精炼 1–100 + 熔炼得经验；附灵上中下品与 1/200 特殊属性；移灵 10 符 100% 转移。
- `equipment_wash/refine/enchant/transfer_rules` 与评级概率、战力反算评级配置 active。

## [2.19.78] - 2026-06-03

### Added
- 阶段 27G–27H：13 领域战斗效果接入（`domain_effects` active）：镜花水月反制、咒术回响咒印、魔神吸血、不动减伤、六道轮回叠攻等。
- `DomainCombatResolver` + `CombatPriorityArbiter`：领域展开时抑制套装**战斗被动**（属性套装加成仍生效）。
- 昆仑扩展心法：`kunlun_heart_method_extended` active；命令【升级源初经】【升级神魔经】【昆仑心法】；属性/魂力上限接入面板。
- 道果：双倍经验 buff（1h/3h/1d）接入挂机/战斗修为；魂果永久 +魂力上限。
- 回溯/神威：决斗、征伐副本 BOSS 反击全队线完整回合快照（含魂力/石化/致盲状态）。

## [2.19.77] - 2026-06-03

### Added
- 阶段 27C–27F（基础层）：`resource_energy_rules`、`dao_fruit_pools`、`time_space_powers`、`domain_definitions`、`domain_restrictions`、`domain_heart_method_requirements`、`domain_upgrade_progression` **active**（WPF 配置页可热改）。
- 领域：`领域查询`/`领域选择#编号`/`升级领域`/`领域开|关`；13 领域选择与灵根限制；养成段 0–9（感悟/灵晶/残卷/真解）；属性收益接入 `AttributeCalculator`；体质称谓**不再**加领域战力%。
- 道果：无每日上限；池子含仙品魂果 10%/+50、神品 5%/+100；时间/空间果实计数→回溯/神威被动注册。
- 战斗：灵力/魂力每 6 秒 +10；血量低于 50% 触发回溯（优先）与神威（各 1 次/场）；领域魂力 1500/2000 与不足自动关闭（沿用 27B 门闩）。

### Not in this release
- 13 领域**战斗效果**（分身/致盲/暴君套冲突等）仍见 `domain_effects.json` draft，属 **27G–27H**。
- 源初/神魔 50 级心法升级命令、道果双倍经验 buff、魂果永久加魂力面板字段待接。

## [2.19.76] - 2026-06-03

### Added
- 阶段 26A：仙器套装**属性向**件数加成（2/4/6 件，无 3 件；侧重属性 +5%、4 件 +10% 防御、6 件 +10% 血攻防 +10000 战力）。
- `artifact_set_effects.json` **active**（破晓/裁决/游龙/魅影/暴君/恶魔/不朽/涅槃）；`ArtifactSetBonusCalculator` 接入 `AttributeCalculator` 与穿戴反馈。
- 百分比按套装生效前面板基数计算（与客户「5% 闪避 = 基础×5%」一致）；各档为累计总效果，避免 6 件防御叠成 20%。
- 测试 `ArtifactSetBonusPhase26ATests`。

### Not in this release
- 套装战斗被动（魅影闪避反伤、沉默、涅槃、石化等）；`activationPassive.enabledInCombat=false`。

## [2.19.75] - 2026-06-03

### Added
- 阶段 21E：征伐召唤兽**参与式战斗**（群内 @我 A/技能、5 分钟、伤害分经验、复活 30 秒 CD）。
- 命令：`开启雇佣令`、`扫荡雇佣令#次数`；`开启征伐令` 改为群内开启参与战。
- 兽属性按玩家等级插值（1 级 1000/500/300 → 361+ 50 万/20 万/8 万）；经验池 = 开启者等级 `GetExpToNext×1%`。
- 修为倍率：开启征伐 90%、扫荡征伐 100%、开启雇佣 80%、扫荡雇佣 90%；停用 `使用雇佣令`/`征伐召唤`。
- `conquest_beast_participation_rules.json`、`conquest_token_reward_bonus.json` **active**。

### Not in this release
- 客户正式掉落概率表（仍用 `conquest_beast_rules` 占位池 + 随机分配捡取者）。
- 召唤/击杀特别奖励（可忽略或后续 1%）；兽主动反击致玩家阵亡逻辑待加强。

## [2.19.74] - 2026-06-03

### Added
- 阶段 27B：灵根战斗伤害管线接入（克制、技能倍率+熟练度+资质、灵力扣费、领域乘区）。
- 覆盖：PVP/决斗、副本、征伐副本、战场、跑环讨伐等 `RealtimeCombatService` / `BattlefieldCombatService` 路径。
- `SpiritualCombatMath` / `SpiritualCombatSkillResolver`；121 级变异二段技能灵力 1200（`divineLowTier`）。
- 测试 `SpiritualCombatMathTests`。

### Not in this release
- 道果时间/空间被动（血&lt;50% 一次触发）；昆仑试炼技能战；召唤兽参与式战斗；祖神套装战效。

## [2.19.73] - 2026-06-03

### Added
- 阶段 21C：祖神套装掉落 MVP（`conquest_ancestor_set_rules.json` active）。
- 征伐召唤兽胜利后 1% 掉落 + 100 胜保底；生成装备入背包（`ancestor_set` 标识）；最近 10 条掉落记录。
- GM：`GM祖神套装#玩家#随机|武器|衣服|帽子|腰带|手镯|鞋子`；Doctor `ConquestAncestorSetConfigValidation`。
- 文档 `docs/68`、`docs/69`；测试 `ConquestAncestorSetPhase21C*`。

### Not in this release
- 套装战斗效果、仙器成长、器胚、移灵、征伐令奖励加成、召唤兽公式改动。

## [2.19.72] - 2026-06-03

### Added
- 阶段 28B 二期：跑环任务池配额规划强化（`run_ring_task_quotas.json` + `RunRingTaskQuotaService`）。
- 百环 `RingPlan` 持久化；探索接取后新探索才算完成；干扰 `干扰@/#`、5 分钟 CD、无负面效果。
- 绑定天晶字段提交、生活技能书上交、境界+部位装备环（拒绝已穿戴）；二三轮 `quotaBias` / `materialMode`。
- 任务类型 `submit_bound_tianjing`；Doctor `RunRingTaskQuotaConfigValidation`；`commands.json` 含干扰别名。
- 文档 `docs/66`、`docs/67`；测试 `RunRing*Phase28B*`（+24）。

### Not in this release
- 宝盒/收益/征伐令/祖神套装/召唤兽增强/昆仑/战场等（见阶段边界）。

## [2.19.71] - 2026-06-03

### Added
- 阶段 21B：征伐召唤兽临时战斗 MVP（`conquest_beast_rules.json` + `ConquestBeastService`）。
- 自动结算 PVE：消耗雇佣令、按玩家战力与征伐令等级生成召唤兽战力、胜负与基础奖池。
- 指令：`召唤兽`、`召唤兽战斗`、`征伐召唤`；`使用雇佣令` 接入战斗；`GM召唤兽#玩家#开启|完成|清空`。
- 状态 `PlayerFlagsJson.conquestBeast`（最近 10 条记录）；Doctor `ConquestBeastConfigValidation`。
- 文档 `docs/63`、`docs/64`；测试 `ConquestBeastPhase21B*`。

### Not in this release
- 永久宠物、养成、祖神套装掉落（21C）、征伐令等级奖励加成、灵根/领域/套装战斗接入。

## [2.19.70] - 2026-06-03

### Added
- 阶段 28D：征伐令升阶表（`conquest_token_leveling.json` + `ConquestTokenLevelingHelper`）。
- 开启/扫荡/雇佣（计当日次数）累计进度；主页显示等级与进度；升级时回复提示。
- 玩家状态 `conquest.tokenLevel` / `usesTowardNextLevel`；Doctor 段表校验。
- 文档 `docs/59`、`docs/60`；测试 `ConquestTokenLevelingPhase28DTests`。

### Not in this release
- 征伐令等级对扫荡奖励加成；28B 二期段内材料表与指定装备名环。

## [2.19.69] - 2026-06-03

### Added
- 阶段 28B 一期：跑环任务池 2.0 配额规划（`run_ring_task_quotas.json` + `RunRingTaskPlanner`）。
- 干扰任务：`干扰` / `干扰#玩家`；速通令 `speed_token`；绑定天晶袋任务；境界+部位装备环 `submit_equipment_by_realm`。
- 二/三轮材料提交数量抬高；装备 `RealmBand` 字段。
- 文档 `docs/57`、`docs/58`；测试 `RunRingPhase28BPlannerTests`。

### Not in this release
- 28D 征伐令升阶表；28B 二期段内材料预算全表、指定装备名称环。

## [2.19.68] - 2026-06-03

### Added
- 阶段 28C：跑环宝盒开箱与鸿蒙仙气使用（`RunRingBoxService` + `run_ring_boxes.json` active）。
- 指令：`跑环宝盒`、`使用乾坤宝盒[#数量]`、`使用鸿蒙宝盒[#数量]`、`使用鸿蒙仙气`。
- 鸿蒙宝盒每周开 10 次、每 5 次保底 `hongmeng_xianqi`；仙气每日 1 次、等级段修为百分比。
- 奖池支持物品、灵根熟练度 +10（无已学技能改发心法残卷）、生活技能经验 +10。
- 玩家状态 `PlayerFlagsJson.runRingBox`；Doctor `RunRingBoxConfigValidation`。
- 文档：`docs/55`、`docs/56`；测试 `RunRingBoxPhase28CTests` 等。

### Not in this release
- 28B 任务池 2.0、干扰、装备环；28D 征伐令升阶表。

## [2.19.67] - 2026-06-03

### Added
- 阶段 28.1 + 28A：跑环 2.0 客户回复对账；91 级门槛；跑环面板 2.0；每周 1 次 `跑环重置`（当前轮回第 1 环、50/100 宝盒可再领）；百环经验方案 C + 灵石线性/361+ 固定；`GM跑环清空`。
- 配置：`run_ring.json` v5；`run_ring_v2_*` 草案同步客户确认值。
- 文档：`docs/52`、`docs/53`；测试 `RunRingPhase28A*`。

### Not in this release
- 宝盒开箱、鸿蒙仙气使用、任务池 2.0、干扰、征伐令升阶表（28B–28D）。

## [2.19.66] - 2026-06-03

### Fixed
- 阶段 27A.1：空间果实口径闭环（空间之力/神威）；`查看技能` 提示暂未接入实战伤害；GM技能别名（学习/熟练度/清空）。
- Git/tag/release 与最终 HEAD 对齐；新增 `docs/48` 灵根技能实机验收清单。

### Added
- 测试：GM 熟练度上限截断、灵根不改变 `AttributeCalculator` 战力。

### Not in this release
- 克制/技能实战伤害、领域战斗、道果被动、灵力魂力精力战斗消耗（27B+）。

## [2.19.65] - 2026-06-03

### Added
- 阶段 27.2：灵根领域客户 24 问对账；时间/空间果实确认（回溯/神威）。
- 阶段 27A：灵根技能基础运行时（`SpiritualRootGameplayService`、查看/选择灵根、学习/查看技能、GM灵根/资质/技能）。
- 5 个 `spiritual_*` 配置 `status=active` 接入 `GameConfigStore`；玩家状态 `PlayerFlagsJson.spiritualRoot`。

### Not in this release
- 克制/技能实战伤害、领域战斗、道果被动、灵力魂力精力战斗消耗（27B+）。

## [2.19.64] - 2026-06-02

### Reverted
- 回退 v2.19.63：恢复「复制 Inject 命令」、`ReceiveMode=both`/`AutoRefreshInject` 会话恢复逻辑（等同 v2.19.62 行为）。

## [2.19.63] - 2026-06-02

### Changed
- （已回退）纯 TCP 入站、移除 Inject UI、持续 TCP 恢复服务。

## [2.19.62] - 2026-06-02

### Fixed
- `AutoRefreshInject` 不再启动 `inject.exe`（避免打开 exe 弹出微信登录窗）；仅做 config 脉冲 + `wechat_init` 重连 TCP。
- 仅 `AutoStartInject=true` 时才会由本程序启动 inject.exe。

## [2.19.61] - 2026-06-02

### Fixed
- 旧版 `releases/data` 无 `AutoRefreshInject` 键时仍默认启用自动刷新；发布脚本可合并新增 Hook 配置项。

## [2.19.60] - 2026-06-02

### Fixed
- Hook 重连：新增 `Hook:AutoRefreshInject`（默认 **true**）。exe 更新/重开后，若微信已在运行则自动刷新 inject + TCP config 脉冲，无需每次手动复制 Inject 命令。
- 仍不自动启动微信；`AutoStartInject=false` 时仅刷新已登录会话。

## [2.19.59] - 2026-06-02

### Fixed
- 阶段 21A.1：跨日打开 `征伐令`/`征伐雇佣令` 时持久化 `dailyUsed` 重置与过期雇佣令清零。
- `v2.19.59` 标签与 `releases/` 对齐最终 HEAD；`docs/39` 实机清单补强；征伐雇佣/扣除补充测试。

## [2.19.58] - 2026-06-02

### Added
- 阶段 21A：征伐令基础（`ConquestTokenService`、购买/开启/扫荡/雇佣/记录、GM）。
- 配置 `conquest_token_rules.json`、`conquest_sweep_rewards.json` active；`PlayerFlagsJson.conquest`。
- 客户确认归档 `docs/customer-input/2026.6.2-1回答1-未接入玩法确认.md`；文档 `docs/38`、`docs/39`。
- 旧散修雇佣命令改名为 `雇佣散修令`；征伐雇佣见 `征伐雇佣令`/`雇佣令`（查看）。

### Not in this release
- 召唤兽战斗（21B）、祖神套装掉落（21C）、洗练/仙器/套装战斗、昆仑试炼二期。

## [2.19.57] - 2026-06-02

### Fixed
- 阶段 18A.1：昆仑试炼口径一致性收口（无试炼战功正式结算、1V1/2V2/3V3 默认全开、文档/Doctor/测试对齐）。
- 试炼与战场双状态异常检测；`A` 指令遇双状态时 fail-closed 提示联系 GM。
- `kunlun_trial_ranks.trialMerit` 标废弃且 `winAdd=false`。

## [2.19.56] - 2026-06-01

### Added
- 阶段 18A：昆仑试炼 MVP（1V1/2V2/3V3 可配置、AI 补位、公平模板、段位星星、开战扣每日 3 次）。
- 无试炼战功结算；挂机仅禁赛；真传弟子一次性仙气×5 后星星冻结。
- 配置 `kunlun_trial_rules.json` / `kunlun_trial_ranks.json` active；`KunlunTrialJson` 与征伐战场状态隔离。
- 命令：昆仑试炼、匹配试炼#模式、试炼段位/记录/规则、GM试炼次数/段位/战功(debug)。
- 文档 `docs/34`、`docs/35`；GM 指令总表补昆仑试炼章节。

## [2.19.55] - 2026-06-01

### Added
- 阶段 22C：`level_growth_rules.json` 等级段成长；`GM升级` 无需经验逐级升级；`GM战场段位` / `GM战场奖励` 测试能力；`docs/GM指令总表.md`。

### Fixed
- 征伐战场匹配：首场 10:15、链式报名窗、取消后重匹配不进错场次；取消文案与自动解散/退出队伍。
- 升级：四维/潜能/战斗属性统一走等级成长配置并计入战力（移除旧 level 线性双加）。

## [2.19.54] - 2026-06-01

### Added
- 阶段 22B：`equipment_realms.json` 对齐 1–360（36 十级段）；`equipment_name_pools_by_level.json` 接入 1–280 客户名称；祖神套装 `conquest_ancestor_set_name_pools.json`（draft）。
- 普通装备生成/锻造/GM 按等级段选名，不再使用「炼气·青锋剑」前缀格式；`EquipEntry.Description` 来自配置。
- Doctor `Phase22BConfigValidation`；测试 `EquipmentNamePoolPhase22BTests`；文档 `docs/32`。

### Changed
- 锻造规则：无精确 `realmBand` 时按 `statScale` 缩放模板成本；281–360 名称回退 legacy 池（WARN）。

## [2.19.53] - 2026-06-01

### Fixed
- 玩法配置后台：`GameConfigTypeRegistry` 补全天机阁、普通装备、征伐副本、仙器/征伐令草案、昆仑试炼等 20+ 项中文映射与可视化 DTO；列表按中文名排序，不再显示英文文件名。

## [2.19.52] - 2026-06-01

### Fixed
- 阶段 20.4.2：`AttributeCalculator` 普通装备仅经 `EquipmentCombatBonus` 汇总，修复与 legacy 武器/衣服 JSON 双计导致的面板不变或异常。
- GM 钓鱼等级：`PlayerFlagsJson.FishingLevel` / `FishingExp` 持久化；生活技能面板展示真实等级（收益公式待后续）。

### Added
- 自动化测试：`EquipmentAttributePhase204Tests`；扩充采药/挖矿、锻造、天机、GM 用例。

### Changed
- 文档 `docs/30`–`31`、`docs/25`、`docs/28`：20.4.2 口径与实机项。

## [2.19.51] - 2026-06-01

### Fixed
- 阶段 20.4.1 高风险验收：天机 `times` 奖励写入 `TianjiRunBonuses`，与 `GmRunCountAdjustments` 分离；征伐副本天机/GM 同步 `ExpeditionDungeonJson` 周加成。
- GM 属性/次数修正下限 0；钓鱼等级返回明确错误文案；移除错误 `GM次数#玩家#无限` 双参数分支。
- 采药/挖矿：防重复领取、开始时清旧挂机、精力消耗提示。

### Added
- GM 操作审计旁路日志（`GmOpsAudit`）。
- 自动化测试：`TianjiShopPhase204Tests`、`EquipmentForgePhase22ATests`、`BattlefieldGmBypassTests` 及 Phase204 用例扩充。

### Changed
- 文档 `docs/30`–`31`、`docs/25`、`docs/28`：验收口径与钓鱼方案 B 说明。

## [2.19.50] - 2026-06-01

### Added
- 天机阁：`天机阁`、`天机兑换#编号#数量`；`tianji_shop.json`（19 项）；`GM天机#玩家#增加#数量`。
- GM 运维：`GM属性`、`GM战力`、`GM副本令牌`、`GM次数`（含无限测试标记）、扩展 `GM等级`/`GM修为`/`GM生活技能`。
- 普通装备：`equipment_*` active 配置、`锻造#境界#部位`、`GM发装备`、`取下`、`GM删装备`/`GM清装备`。
- 采药/挖矿：普通玩家 12 小时定时领取（`TimedHerb`/`TimedMine`）；GM 采药/挖矿仍即时。

### Changed
- GM 可绕过战场开放时间（GM 账号或战场无限测试标记）。
- `AttributeCalculator` 叠加 `GmAttributeAdjustments` / `GmCombatPowerBonus`。

## [2.19.49] - 2026-06-01

### Added
- 阶段 20 境界 / 经验：`境界`、`祖神境界#` 命令；active 配置 `realm_levels` / `realm_exp_curve` / `realm_ascension_requirements`。
- 281+ 升级材料（280→281 起扣仙气）、360→361 祖神择道、361+ 无限阶与固定成长。

### Changed
- 境界展示细至觉醒十阶；61–90 脱凡境；161–170 天仙境；祖神分支展示。
- 经验曲线：1–210 bootstrap 锚点，211+ 固定修为档；材料不足时修为溢出保留。

### Fixed
- 升级材料按**目标等级**扣费（280→281 即扣 1 仙气，与客户原文一致）。

## [2.19.48] - 2026-05-31

### Fixed
- P0 群聊回复：默认不再 @ 玩家、不走 `send_at_text`；`ReplyTextNormalizer` 剥离 Handler 正文行首 `@`。
- 空/空白 `reply` 不再发送，杜绝单独 `@我` / `@昵称` 空消息。
- 非实时战斗状态不再误判战场输入；移除任意短文本当技能的解析规则。
- 菜单别名：`征伐战场` / `战场主页` → `战场`。

## [2.19.47] - 2026-05-31

### Fixed
- 修复昆仑山/征伐战场两条数据库迁移未被 EF 发现（缺少 `[DbContext]` 特性），导致 `Players.BattlefieldJson` 等列缺失、群内指令全部处理失败。
- 昆仑山迁移 `InsertData` 改为原生 SQL，避免过期 ModelSnapshot 导致迁移应用崩溃。
- 启动时日志输出待应用迁移 ID 与当前版本，便于排查。

## [2.19.46] - 2026-05-31

### Changed
- 默认 `AutoStartInject=false`（手动 inject）：打开 exe **不再**自动启动微信/inject.exe。
- 启动会话恢复始终运行：sync config.ini、探测 Hook API、`wechat_init`、TCP 配置脉冲；手动模式下绝不调用 inject。
- 孤儿 TCP / 假死急救：仅 `AutoStartInject=true` 时才尝试 re-inject。

## [2.19.45] - 2026-05-31

### Fixed
- 新增 `HookOrphanTcpRecoveryHostedService`：每 10s 检测「Hook API 在线但 TCP 未连入」，20s 后即触发 config 脉冲 + inject（不等待 60s 周期探测）。

## [2.19.44] - 2026-05-31

### Fixed
- Hook 收消息：识别「Hook API 在线但 TCP 从未连入」孤儿连接，20s 内强制刷新 `config.ini`（TcpOpen 脉冲）+ re-inject + `wechat_init`（绕过 10 分钟冷却）。
- 启动恢复：inject 失败时仍尝试 TCP 配置脉冲；每轮 inject 后验证 TCP 连入/回调，最多 3 次。
- `InjectExePath` 解析扩展：除 exe 目录外，在 `InjectDllPath` 同目录查找 `x64 inject.exe` / `inject.exe`。
- 概览页提示：按 `AutoStartInject` 区分自动/手动 inject 文案。

## [2.19.43] - 2026-05-29

### Fixed
- Hook 收消息：自动 inject 现等待 TCP 监听器就绪（含 61108→61109 回退）后再启动，避免 inject 指向错误端口。
- TCP 主端口被占切换备用端口后，若开启 `AutoStartInject` 则自动 re-inject 并同步 `config.ini`。
- Hook API 刚上线 / 假死急救 re-inject 前强制同步 WechatTools `config.ini`。

## [2.19.42] - 2026-05-31

### Added
- 阶段 17B：匹配/组队/移动时绑定 `BattlefieldChatId`；战报优先投递匹配群。
- `BattlefieldPendingReportStore` + `BattlefieldReportDispatchService` 持久化重试队列（`data/ephemeral/battlefield_pending_reports.json`）。
- `combat.skillMultiplierTypes` 初版映射；`scripts/smoke-battlefield-combat.ps1`；`BattlefieldPhase17BTests`。
- 文档 `docs/19-征伐战场实时战斗实机验收报告.md`。

### Changed
- Doctor：校验 `reportDispatch`、`skillMultiplierTypes` 与废弃规则。
- 文档 `docs/18` 更新已映射/待确认清单。

## [2.19.41] - 2026-05-31

### Added
- 阶段 17.1：`BattlefieldRuntimeRecovery` 启动清理战斗/匹配残留并返还未结算扣次；`BattlefieldPhase171Tests` 集成冒烟。
- 战报投递：`BattlefieldCombatReportSender` 经 `lastChatId` + `IWeChatSender` 发送（失败不影响结算）。
- 文档 `docs/18-征伐战场技能倍率映射清单.md`。

### Changed
- Pipeline：仅进程内征伐战斗状态处理 `A`/技能形输入，避免误触发竞技场。
- Doctor：`battlefield_rules` 校验 `combat` 全字段及废弃 `bestOf3`/`killMerit≠3`。
- 文档 13/15/16/17：移除失败扣战功/击杀+6 主口径；Q-BF-02 标为已实现。

## [2.19.40] - 2026-05-31

### Added
- 阶段 17A：征伐战场实时战斗一期（`BattlefieldCombatService`、移动战场、复活、平A/技能、AI 托管、战功/星级/MVP 结算、战报与战场记录）。
- `battlefield_rules.json` v4：`combat` 段（6s 攻击频率、15s 平A CD、失败 0 战功、挂机惩罚等）。
- 命令：`移动战场`、`复活`、`A`；战斗输入兼容 `BOSS#A`、`@机器人A`、技能名及 `#编号` 指定。

### Changed
- 战功：胜利 +150/+200；失败不扣；击杀 +3；挂机 -200/-500（双战功字段同步扣）。
- 行为锁：移动战场后非战场指令返回「正在战斗中」；`BattlefieldActivityGuardFacade` 统一匹配/战斗门禁。
- 文档 `docs/13`、`15`、`17` 同步客户最新战斗口径。

### Verified
- `BattlefieldPhase17Tests` + 全量测试；Doctor `combat` 字段校验。

## [2.19.39] - 2026-05-31

### Added
- 阶段 16：征伐战场匹配/组队/AI 补位（`BattlefieldMatchService`、`BattlefieldMatchHostedService`、12 条新命令）。
- 战前展示：`我方战场` / `敌方战场` / `战前数据`；可测试场次调度 `BattlefieldSchedule`。
- 行为锁：已匹配时阻止副本组队等对战活动（历练/修炼/挖矿/采药/钓鱼/探索白名单保留）。

### Changed
- `battlefield_rules.json` v3：挂机惩罚、补偿、每周 70 次、AI 配置、赛程时间窗。
- `kunlun_trial_ranks.json` draft：每天 3 次、领域编号 1～13（修正重复 9）。
- 客户确认项从 `docs/15` 迁入已确认（阶段 16 范围）。

### Verified
- `dotnet test` 179 通过；Doctor validate-config/check 通过。

## [2.19.38] - 2026-05-31

### Fixed
- 发布脚本始终同步 `commands.json` 到 `releases/data`（避免冒烟时发布包命令数落后仓库）。

## [2.19.37] - 2026-05-31

### Added
- 阶段 15.1 本地集成冒烟：`Phase151IntegrationSmokeTests`（昆仑山/战场基础/未开放命令门禁）。
- 验收文档 `docs/17-阶段13-15本地冒烟验收报告.md`。

### Fixed
- 昆仑山药材捐献第 39 项改为 **造化青莲**（`zaohua_qinglian`），并补 `items.json` 条目。
- 征伐战场主页显示 **本周对局 0/70**（匹配暂未开放）。
- `smoke-release.ps1` 期望命令数更新为 **346**，并校验发布包内 `commands.json`、禁止 `doctor-last-run.json` 入包。

### Verified
- `dotnet build` / `dotnet test` 170 通过；Doctor `validate-commands`、`validate-config`、`check`、`stats --check` 通过（draft 仅 WARN）。

## [2.19.36] - 2026-05-29

### Fixed
- 运行日志 UI：Hook 原始 JSON/Detail 不再进入界面；非日志页不再堆积 `_pending`；环形缓冲默认 500 条；TextBox 增量追加替代周期性全文重建。
- TCP raw fragment 仅写 Debug/文件，不再推送到 UI 广播。
- `ChannelLogBroadcaster` 最近条目降至 600 并剥离 Hook `Detail` 大字段。

### Added
- 配置 `Logging:UiMaxEntries`（默认 500）、`Hook:LogRawPayload`（默认 false，排查时可开完整 Hook 文件日志）。

### Verified
- `dotnet build Xiuxian.sln -c Release` passed.

## [2.19.35] - 2026-05-29

### Added
- 征伐副本通关奖励：东征/诸神黄昏基础修为·感悟·灵石，281 级起每级 +1 万；诸神黄昏/困难终局 +20%；第 6–7 次地狱倍率（2–3 BOSS）。
- 按队员随机分配物品（神级丹药固定 3/5 + 1–4 件随机），战报格式对齐参考样例。
- 通关耗时、【继续挑战】/【解散队伍】、5 分钟自动退出提示。

### Changed
- 征伐战斗：玩家领域按至少 2 级结算（本回合生效）；BOSS 领域展示为 2 级（魂技下回合生效）。
- 最后一击即发放奖励，无需再点【开始挑战】结算。

### Verified
- `dotnet build Xiuxian.sln -c Release` passed.

## [2.19.34] - 2026-05-29

### Changed
- 征伐副本恢复**回合制手动战斗**：队长【开始挑战】仅开战；全员需 `@我` 发【A】/技能名，全员出手后 BOSS 反击。
- 撤销 v2.19.33 一次性自动推演整局战报方案；保留 `ExpeditionDungeonDefaults` 内置 BOSS 轮换（JSON 可只配基础字段）。

### Removed
- `ExpeditionDungeonAutoCombatRunner`。

### Verified
- `dotnet build Xiuxian.sln -c Release` passed.

## [2.19.33] - 2026-05-29

### Changed
- 征伐副本改为**全自动推演**：队长【开始挑战】一次回复完整战报，队员无需 `@我 A/技能` 逐条出手。
- BOSS 技能轮换、领域、石化等逻辑内置 `ExpeditionDungeonDefaults`，JSON 可只保留编号/战力/奖励等基础字段。

### Added
- `ExpeditionDungeonAutoCombatRunner`：按队员已学技能自动选招，多回合模拟至胜负。

### Verified
- `dotnet build Xiuxian.sln -c Release` passed.

## [2.19.32] - 2026-05-29

### Added
- 征伐副本深度回合制：BOSS 技能轮换（美杜莎凝视石化 3 回合、魅惑之吻、心相乐舞、平A），第 2 回合起预告下回合行动。
- 玩家领域：镜花水月（20% 本回合敌方攻击无效化）、魂力维持领域（不足自动关闭）。
- 负面状态免疫：石化/致盲期间不再叠加魅惑等效果；石化玩家 BOSS#A 确认准备。

### Changed
- 美杜莎副本 `bossSkillRotation` 配置化；新增体质「镜花水月体」。

### Verified
- `dotnet build Xiuxian.sln -c Release` passed.

## [2.19.31] - 2026-05-29

### Added
- 征伐副本战斗增强：BOSS 体质/领域/特殊魂技展示，玩家领域战报，组队准备态文案（未准备技能/准备释放防御）。
- BOSS 特殊魂技每 3 回合预告并单体锁定（如「美杜莎凝视」），下回合高额伤害。
- 指令对齐：`【创建征伐副本#编号】`、`【进入副本】`（征伐队伍自动识别）。

### Changed
- 诸神黄昏副本 BOSS 配置为美杜莎（魅神体/红姬欢狱），入场叙事与示例一致。

### Verified
- `dotnet build Xiuxian.sln -c Release` passed.

## [2.19.30] - 2026-05-29

### Added
- 新增征伐副本玩法（2 个副本：东征、诸神黄昏）：组队、灵晶入场、BOSS 随机战力、击败后随机掉宝分配、每周次数与 CD。
- 新增困难征伐副本（指令在征伐副本基础上加「困难」前缀），独立进度与更高战力门槛。
- 配置 `data/assets/game/expedition_dungeons.json`，特殊掉落「登临巅峰的一切」。

### Verified
- `dotnet build Xiuxian.sln -c Release` passed.

## [2.19.29] - 2026-05-28

### Fixed
- 修复 Hook TCP 入站端口错位：将默认监听端口恢复为 `61108`（fallback `61109`），并同步 inject 参数端口，避免配置为 `61109` 时与 WechatTools 仍使用 `61108` 造成“有广播无指令入站”。

### Verified
- `dotnet build Xiuxian.sln -c Release` passed.
- `dotnet run --project tools/Xiuxian.Tools.Doctor/Xiuxian.Tools.Doctor.csproj -- check` passed.

## [2.19.28] - 2026-05-28

### Fixed
- 修复群消息指令全量被拦截的问题：当 `bot_settings.json` 尚未绑定任何群时，回退为允许群消息进入指令链路，避免仅自动广播生效而玩家指令无响应。

### Verified
- `dotnet build Xiuxian.sln -c Release` passed.
- `dotnet run --project tools/Xiuxian.Tools.Doctor/Xiuxian.Tools.Doctor.csproj -- check` passed.

## [2.19.27] - 2026-05-28

### Added
- 新增阶段 8 验收文档：`docs/08-治理验收与运行加固报告.md` 与 `docs/09-运维与回滚手册.md`。
- 新增发布冒烟脚本 `scripts/smoke-release.ps1`，覆盖发布目录、版本、命令表、Doctor 体检与异常文件检查。
- 新增 Doctor 反向失败测试与 Hook 诊断并发/脱敏/失败阶段测试（`tests/Xiuxian.Game.Tests/Governance`）。

### Changed
- Doctor 增强 `stats --check` 严格校验模式，失败返回非 0；`check` 统一改用该门禁。
- `validate-commands` 增加 alias 冲突、`commands.json` 数量一致性、ignore 条目必须带理由。
- `validate-config` 与 `validate-files` 增强错误场景覆盖并保留非 0 退出码门禁。
- Hook 诊断增加脱敏、连续失败计数、最近成功/失败时间、最后失败阶段，且诊断异常不影响主链路。
- 管理端概览接口补充运行态健康信息（版本、启动时间、链路状态、命令表数量等）。

### Verified
- `dotnet restore Xiuxian.sln` passed.
- `dotnet build Xiuxian.sln -c Release` passed.
- `dotnet test Xiuxian.sln -c Release` passed.
- `dotnet run --project tools/Xiuxian.Tools.Doctor/Xiuxian.Tools.Doctor.csproj -- stats --check` passed.
- `dotnet run --project tools/Xiuxian.Tools.Doctor/Xiuxian.Tools.Doctor.csproj -- validate-commands` passed.
- `dotnet run --project tools/Xiuxian.Tools.Doctor/Xiuxian.Tools.Doctor.csproj -- validate-config` passed.
- `dotnet run --project tools/Xiuxian.Tools.Doctor/Xiuxian.Tools.Doctor.csproj -- validate-files` passed.
- `dotnet run --project tools/Xiuxian.Tools.Doctor/Xiuxian.Tools.Doctor.csproj -- check` passed.
- `powershell -ExecutionPolicy Bypass -File .\\scripts\\smoke-release.ps1` passed.

## [2.19.26] - 2026-05-28

### Fixed
- `scripts/CommandRegistrySync` 已适配模块化注册入口（`Modules/CommandRegistrationModules.cs`），发布阶段自动同步 `commands.json` 恢复为完整 309 条。
- 发布链路与命令注册一致性重新打通，避免模块化后出现“发布时命令表被清空”的问题。

### Verified
- `dotnet run --project scripts/CommandRegistrySync/CommandRegistrySync.csproj -c Release -- d:\\xiuxian` 输出 309 条。
- `dotnet build Xiuxian.sln -c Release` passed.
- `dotnet test Xiuxian.sln -c Release` passed.
- `dotnet run --project tools/Xiuxian.Tools.Doctor/Xiuxian.Tools.Doctor.csproj -- check` passed.

## [2.19.25] - 2026-05-28

### Fixed
- 修复发布链路中的命令注册同步回归：`commands.json` 恢复为完整注册清单，避免发布产物出现 0/不完整命令列表。
- `scripts/Sync-CommandRegistry.ps1` 去除会提前终止脚本的扫描分支，避免后续生成流程被短路。

### Verified
- `dotnet build Xiuxian.sln -c Release` passed.
- `dotnet test Xiuxian.sln -c Release` passed.
- `dotnet run --project tools/Xiuxian.Tools.Doctor/Xiuxian.Tools.Doctor.csproj -- check` passed.

## [2.19.24] - 2026-05-28

### Added
- 新增 `tools/Xiuxian.Tools.Doctor`，提供 `check`、`stats`、`validate-commands`、`validate-config`、`validate-files` 统一体检命令，并生成 `docs/generated/project-stats.{json,md}` 与文档自动区域。
- 新增 Hook 管线诊断模型与 ring buffer（`IHookPipelineDiagnostics` / `HookPipelineDiagnostics`），覆盖 HTTP/TCP 入站、解析过滤、路由与出站阶段，后台首页新增诊断卡展示关键计数。
- 新增治理测试：命令注册覆盖校验、Hook 诊断 ring buffer 容量与计数校验。

### Changed
- 命令 DI 注册从 `ServiceCollectionExtensions` 主文件迁移到 `Modules/CommandRegistrationModules.cs`，总入口改为模块聚合，保持命令行为不变。
- `RealtimeCombatService` 增加副本战斗流策略接口（普通流/团队流），将“谁可出手、何时触发 BOSS 反击”的流程决策抽象化，为后续 golden master 回归铺路。
- GitHub Actions 增加 `Doctor Check` 门禁步骤。

### Verified
- `dotnet build Xiuxian.sln -c Release` passed.
- `dotnet test Xiuxian.sln -c Release --no-build` passed.
- `dotnet run --project tools/Xiuxian.Tools.Doctor/Xiuxian.Tools.Doctor.csproj -- check` passed.

## [2.19.23] - 2026-05-28

### Fixed
- TCP receive status is now marked connected only after real Hook data arrives, not when a diagnostic socket merely opens and closes.
- Startup diagnostics no longer connect to the inbound TCP listener, avoiding fake "TCP client connected" log entries and misleading callback status.

### Verified
- `dotnet test Xiuxian.sln -c Release` passed.

## [2.19.22] - 2026-05-28

### 修复
- 启动后不再只因为 Hook API 在线就认为入站可用；现在会主动同步 `config.ini`、调用 `wechat_init`，并在可用时刷新 inject，使 exe 更新或重开后自动恢复回调。
- 默认开启 Hook 健康探测与假死恢复：Hook API 在线但长时间没有入站回调时会自动尝试恢复。
- 发布脚本会同步这些 Hook 恢复开关到 `releases/data/assets/config/appsettings.json`，避免发布后仍保留旧的关闭配置。

### 验证
- `dotnet test Xiuxian.sln -c Release` 通过。

## [2.19.21] - 2026-05-28

### 修复
- Hook 入站解析日志改为完整中文摘要：显示群聊/私聊、群名或群 ID、发送者昵称或 wxid、以及完整文本内容。
- 非绑定群仍只记录不执行游戏命令，但提示中会附带同一条完整微信消息摘要，便于直接看到“谁在哪个群说了什么”。

### 验证
- `dotnet test Xiuxian.sln -c Release` 通过。

## [2.19.20] - 2026-05-28

### 修复
- Hook 入站日志改为“收到即记录、解析即显示”：每条可解析的 Hook 推送都会额外显示 `IN parsed`，包含会话、群聊标记、发送者和文本。
- 取消非绑定群日志限流；非绑定群每条消息都会显示为 HookRecv，只是不进入游戏指令处理。
- 自己发出的回调也会先完整显示 HookRecv，再标记为未路由到游戏，避免排查时误以为被屏蔽。

### 验证
- `dotnet test Xiuxian.sln -c Release` 通过。

## [2.19.19] - 2026-05-28

### 修复
- 非绑定群消息不再在运行日志中显示为 Game 层“忽略”；改为 HookRecv 层“已记录但未路由到游戏”，避免误解为入站日志缺失。
- 保持业务逻辑不变：个人消息和绑定群可进入游戏指令处理，非绑定群只记录 Hook 入站，不触发机器人响应。

### 验证
- `dotnet test Xiuxian.sln -c Release` 通过。

## [2.19.18] - 2026-05-28

### 修复
- 修复真实微信 Hook 推送因注入模式与程序接收模式不一致而无日志的问题：程序现在只要启用 TCP 监听，就会始终开启 TCP 兜底接收，同时保留 HTTP 回调入口。
- 默认 Hook 配置改为 `ReceiveMode=both`，复制 Inject 命令使用 `recivemode=tcp`，避免已注入 Hook 继续按 TCP 推送时程序只开 HTTP 导致真实消息丢失。
- 运行日志顶部 TCP 文案改为兜底接收，避免误判“发送消息接口”和“收消息回调”存在冲突。

### 验证
- `dotnet test Xiuxian.sln -c Release` 通过。

## [2.19.17] - 2026-05-28

### 修复
- 修复 UI/日志流订阅互相抢走日志的问题：`ChannelLogBroadcaster` 改为真正的多订阅者广播，Hook 入站、Hook 出站和系统诊断会同时送达所有日志消费者。
- 运行日志页后台持续收集日志，不再因为当前不在日志页而丢弃实时 Hook 消息；界面缓冲从 500 行提升到 5000 行。

### 验证
- 新增 `ChannelLogBroadcasterTests.Publish_DeliversSameEntryToAllSubscribers`。
- `dotnet test Xiuxian.sln -c Release` 通过。

## [2.19.16] - 2026-05-28

### 修复
- 修复启动时不会主动同步 WechatTools `config.ini` 的问题；现在 exe 打开后立即把 `RecvMessageMode/RecvHttpUrl/RecvTcp` 写入 Hook 实际配置，避免运行目录已改为 HTTP 但 Hook 仍按旧 TCP 配置回调。

### 验证
- `dotnet build Xiuxian.sln -c Release` 通过。

## [2.19.15] - 2026-05-28

### 修复
- 根据 Hook 文档将默认回调接收模式切换为 HTTP：`recivemode=http`，回调地址保持 `http://127.0.0.1:5000`，由现有通配路由接收 `/主动推送的群聊消息`、`/主动推送的私聊消息` 等 PUT 回调。
- 保留 TCP 配置作为备用，但不再把主链路依赖在易断开的 TCP 长连接上。

### 验证
- `dotnet build Xiuxian.sln -c Release` 通过。

## [2.19.14] - 2026-05-28

### 修复
- 发布单文件 exe 时自动清理 `releases/Xiuxian*.dll` 旧项目程序集，避免 release 目录残留旧 Hook DLL 干扰排查。

### 验证
- `dotnet build Xiuxian.sln -c Release` 通过。

## [2.19.13] - 2026-05-28

### 修复
- 修复 release 目录仍运行旧 Hook TCP 入站实现的问题：发布包重新生成后会包含最新端口回退与落盘诊断逻辑。
- 修复发布脚本只同步 `ReceiveMode`、不同步 `TcpPort/TcpFallbackPort/InjectJsonArgs` 的问题，避免 `releases/data` 继续保留旧的 `tcp_port=61108`。

### 验证
- `dotnet build Xiuxian.sln -c Release` 通过。

## [2.19.12] - 2026-05-28

### 修复
- Hook 入站日志改为“全量可见”策略：TCP/HTTP 收到的每条入站内容都会在运行日志中显示（摘要 + 报文详情），不再只显示解析后的指令摘要。
- TCP 通道新增“原始入站分片”日志（按每次读包记录），用于排查“微信有消息但业务未响应”时的底层链路问题。
- 运行日志中 Hook 详情展示上限从 200 提升到 8000 字符，便于直接在 exe 界面查看回调正文。

### 验证
- `dotnet build Xiuxian.sln -c Release` 通过。

## [2.19.11] - 2026-05-28

### 修复
- 修复“Hook 在线但运行日志无新增”的高频场景：当 TCP 61108 被占用并自动回退到新端口时，后台 Inject 命令与提示端口现会自动刷新为实际监听端口，避免继续用旧端口注入导致 `回调计数=0`、日志不更新。
- 连接提示文案改为显示当前有效 TCP 端口（优先实际监听端口），便于快速判断“接收不到”还是“注入端口不一致”。
- Hook 入站链路新增“先记日志再解析”机制：即使消息不满足指令解析，也会在运行日志显示 `↑ HTTP/PUT /api/recvMsg ...`，并对解析失败输出告警，避免出现“微信有消息但日志页完全无新增”的盲区。

### 验证
- `dotnet build Xiuxian.sln -c Release` 通过。

## [2.19.10] - 2026-05-28

### 修复
- 修复“开始挑战”在困难副本场景下路由到普通副本逻辑的问题：现已按队伍场景自动识别并优先走困难副本挑战，避免点击开场按钮后看起来“无响应”或进入错误流程。
- 保持普通副本原有 `开始挑战` 流程不变：仅在检测到困难副本上下文时切换到困难副本战斗推进。

### 验证
- `dotnet build Xiuxian.sln -c Release` 通过。

## [2.19.9] - 2026-05-28

### 变更
- 困难副本“进入副本”开场文案逐字贴齐样例（机械星球叙述、分隔线、`👹BOSS` 与 `👏战斗力` 展示、`【队伍状态】/【开始挑战】/副本剩余时间` 提示）。
- 困难副本“开始挑战/继续挑战”战场卡片补齐字段样式：统一 `👹BOSS/👹守关BOSS` 标识，并按样例输出体质/领域字段与分隔线排版。

### 验证
- `dotnet build Xiuxian.sln -c Release` 通过。

## [2.19.8] - 2026-05-28

### 变更
- 困难副本战斗结束播报文案对齐样例：改为“结束当前战斗，全体恢复100%状态 / 准备新的战斗吧 / 队伍状态 / 开始挑战 / 继续挑战 / 副本剩余时间”完整段落格式。
- 困难副本领奖文案改为逐 Boss 图鉴碎片逐行展示（每个 Boss 单独一行 `获得【Boss名图鉴碎片×N】`），并保留总碎片统计显示，贴合样例展示风格。

### 验证
- `dotnet build Xiuxian.sln -c Release` 通过。

## [2.19.7] - 2026-05-28

### 变更
- 普通副本战斗回路按玩法分流：恢复“队长操作即可”的普通副本节奏；困难/征伐继续保持“存活成员全员出手后 BOSS 反击”的同步回合制。
- 普通副本最终两本（11/12）BOSS 技能改为 130% 特技节奏（第 4 回合触发一次），其余普通副本维持平A反击。
- 普通副本奖励补充固定包与递增掉落：新增固定技能书/心法残卷/高阶附灵符与生活书组合，并扩充鲜花、宝箱、长生经残卷等概率掉落。
- 困难副本奖励细化：四本灵石档位调整为 500万/600万/800万/1000万，新增星相碎片掉落，图鉴碎片改为按 7-BOSS 每关 1-3 片累加；保留 20% 仙器本源与 0-2 仙阶附灵符。
- 困难副本经验感悟引入等级递增基线（200级后每级+5000，上限 80万修为 / 230万感悟）。

### 验证
- `dotnet build Xiuxian.sln -c Release` 通过。

## [2.19.6] - 2026-05-28

### 变更
- “征伐挑战”正式接入实时回合战斗引擎：征伐 BOSS 战改为与困难副本同口径的多人回合同步机制（存活成员全部出手后 BOSS 才反击，支持 `防御` 与全体技能预警）。
- 困难副本改为完整 7-BOSS 连战流程：每击败 1 个 BOSS 才结算一次令牌消耗并推进进度，失败立即结束本次挑战并进入 CD，不再随机跳关。
- 新增统一指令 `继续挑战`，用于困难副本/征伐在当前 BOSS 击破后进入下一关，战斗引擎会在关间提示“全体恢复100%”并等待继续开战。
- 实时战斗服务新增“玩法结算回传”能力，困难副本与征伐服务可消费战斗结果，完成各自状态推进与奖励发放闭环。

### 验证
- `dotnet build Xiuxian.sln -c Release` 通过。

## [2.19.5] - 2026-05-28

### 变更
- 副本回合战斗新增 `防御` 指令（作为一次有效出手），用于困难/征伐同口径的“全员准备后再结算 BOSS 反击”机制打底。
- 副本战斗改为“存活成员全部出手后 BOSS 才反击”，并新增准备提示（已准备/未准备名单），死亡成员不再要求出手。
- BOSS 反击改为团队结算：每 3 次普通攻击后触发一次全体技能回合（第 4 回合），防御状态减伤且可提高闪避概率。
- 困难副本配置同步最新口径：单次消耗令牌改为 `6`、每周手动重置上限 `4`、菜单显示守关 BOSS 与战斗力信息，并新增 `解散困难副本` 指令。
- 困难副本令牌扣除时机调整为“击败本次 BOSS 后再扣除”，失败解散不预扣。

### 验证
- `dotnet build Xiuxian.sln -c Release` 通过。

## [2.19.4] - 2026-05-28

### 新增
- 困难副本新增独立组队与进度指令：`创建困难队伍#编号`、`领取困难副本#编号`、`重置困难副本`，并改为按副本维度周进度领奖。
- 困难副本菜单升级为 4 大副本展示（创世之地、封印之地、龙族墓地、域外文明），每个副本固定 7 个 BOSS 与对应图鉴区间展示。

### 变更
- 困难副本挑战改为“单次推进多 BOSS 进度”模型，进入消耗每人 `5` 个副本令牌，挑战后触发 `60` 分钟 CD。
- 领取困难副本奖励改为配置化区间掉落：洗练石、昆仑山声望、仙阶附灵符（0-2）、20% 仙器本源或图鉴碎片，并追加特殊炼丹/锻造材料掉落。
- `hard_dungeons.json` 重构为 4 本 28 BOSS 的最新数值基线，进入战力门槛分别为 18w/26w/34w/42w，灵石奖励分档 500w/600w/800w/850w。

### 验证
- `dotnet build Xiuxian.sln -c Release` 通过。

## [2.19.3] - 2026-05-28

### 修复
- 修复后台“注册成员”页默认按更新时间排序时，SQLite 不支持 `DateTimeOffset ORDER BY` 导致列表加载失败的问题；注册玩家数据未丢失，现在会正常显示。
- 成员分页列表对 `UpdatedAt`、战力、挂机状态改为内存排序后分页，避免 SQLite 表达式限制影响后台可用性。

### 保障
- 新增 SQLite 内存库回归测试，确保已有注册成员在后台分页列表中可正常显示。
- 发布流程继续保留 `releases/data`，版本更新不会覆盖玩家库、绑定群和运行配置。

### 验证
- `dotnet build Xiuxian.sln --no-restore` 通过。
- `dotnet test Xiuxian.sln --no-build` 通过，113/113。

## [2.19.2] - 2026-05-28

### 新增
- 新增 `GM采药#编号#小时数`、`GM挖矿#编号#小时数`、`GM种植#编号#小时数`、`GM历练#数值`、`GM重新加成采药/挖矿/锻造/炼丹`，用于后台快速验算采集、种植、历练和生活职业加成。
- 新增 `GM#完整道具名称` 直发道具入口，便于按成品名称快速测试背包和道具效果。

### 变更
- 人物属性面板固定无天阶显示为 `炎黄血脉`，无称号显示 `无`，UID 改为 168001 起步的 6 位展示编号。
- 升级回复只面向指令发送人，潜能在 281 级后固定 +8，升级生命成长提高并保持攻击/防御/副属性递增。
- 结缘等级与宝宝上限同步提升到 520 级；双修结算按 22 级、44 级实测样例锁定修为和结缘加成。
- 群回复可识别已经自带 `@玩家` 的文本，避免重复可见艾特。

### 修复
- 清理 GM、人物、结缘、后台成员服务中的旧乱码回复和编码破坏风险，保证后续中文文案可维护。
- 采药/挖矿/种植 GM 速成路径补齐数据库落盘与即时结算。

### 验证
- `dotnet build Xiuxian.sln --no-restore` 通过。
- `dotnet test Xiuxian.sln --no-build` 通过，112/112。

## [2.19.1] - 2026-05-27

### 修复
- 修复长时间 Hook 入站后管理台卡顿：最近群记录不再每条群消息写 `bot_settings.json`，只在新增群或群名变化时落盘并通知 UI。
- 修复日志页隐藏时仍持续刷新 `LogTextBox` 的问题；无新日志时不再每 180ms 重复重建全文。
- Hook UI 日志改为只显示摘要，完整报文仅写滚动 hook 日志；移除 HookTrafficLogger 与 Serilog UI sink 的重复广播。
- 连接状态回调计数改为节流通知，避免高频消息持续触发顶栏刷新。
- MessageDedups 增加 7 天清理逻辑，避免长期挂机后 SQLite 去重表无限增长。

### 变更
- 默认 `Hook:ReceiveMode` 从 `both` 调整为 `tcp`，与当前 inject `recivemode=tcp` 保持一致，避免双通道重复入站。

### 验证
- `dotnet build Xiuxian.sln --no-restore` 通过。
- `dotnet test Xiuxian.sln --no-restore` 通过：112/112。

## [2.19.0] - 2026-05-27

### 新增
- **生活技能配置化**：采药、采矿、炼丹配方、经验/收益曲线、成功率、背包页数等迁入 `data/assets/game/*.json`，后台改数值不再需要改代码。
- **统一文案表**：新增 `text_templates.json`，错误前缀和公共菜单尾部可配置。
- **真实 @ 基础能力**：入站消息记录 `MentionedWxIds` / `MentionedNames`，结缘请求支持【@对方 请求结缘】。
- **玩家状态版本化**：`PlayerFlagsJson`、`FarmJson`、`MentorshipJson` 增加 `SchemaVersion` 与后续配图/施肥/打劫/师徒扩展预留字段。
- **配置快照测试**：补采药 45 点、采矿 30 点、炼丹 40 方、统一文案表和 @ 解析测试。

### 变更
- 玩法配置表由 **57** 个扩展为 **58** 个。
- 发布脚本新增 `-ForceGameConfig`，需要整包同步最新玩法 JSON 时可显式覆盖运行目录配置。

### 验证
- `dotnet build Xiuxian.sln --no-restore` 通过。
- `dotnet test Xiuxian.sln --no-restore` 通过，111/111。

## [2.18.0] - 2026-05-27

### 新增
- **生活技能重构**：采药 7 区、采矿 6 区改为区域列表 + 移动进入详情；采集点使用全局唯一编号。
- **丹药与锻造**：丹药背包扩展为 10 页，新增批量炼丹、失败废丹、成功后扣精力、双倍丹药率；锻造背包第 4 页补齐高阶/法宝材料。
- **洞府与打坐**：新增【移动洞府】，打坐需先进入洞府；打坐结算改为修为、感悟、灵石、精力、技能奖励分项展示。
- **种植/结缘/师徒/灵脉**：补齐基础菜单和可测闭环，包括一键种植、一键收获、结缘双修、师徒出师、灵脉争夺新版展示。
- **GM 测试指令**：新增生活技能等级设置、采药/挖矿模拟挂机时长、常用种子与锻造材料发放别名。

### 变更
- 指令注册表同步至 **278** 个 Handler。
- 客户版产品介绍、设计系统和发布文档同步到当前版本。

### 验证
- `dotnet build Xiuxian.sln` 通过。
- `dotnet test Xiuxian.sln` 通过，104/104。

## [2.17.24] - 2026-05-27

### 修复
- **采药区域配置同步**：修复发布时 `releases/data` 对现有 `assets/game/herb_areas.json` 的“补缺不覆盖”导致运行时仍使用旧配置

---

## [2.17.23] - 2026-05-27

### 变更
- **采药区域展示**：按产品文案重构（7 区、分组展示、全局编号 1-44）
- **采药指令解析**：`采药#n` 按全局编号映射到区域/药材；并校验必须已移动到对应采药区域
- **采药移动校验**：`移动采药#编号` 同时校验修为等级与采药等级
- **缺失物品名展示**：`DropEntry.DisplayName` 优先展示，避免缺少 items.json key 时显示异常

---

## [2.17.22] - 2026-05-26

### 修复
- **物品下拉选中空白**：移除 `SelectedValuePath`（与 `DisplayMemberPath` 同用会使折叠区只显示 key 导致空白）；改用 `SelectedItem` + `ItemTemplate` 与深色 `ControlTemplate`

---

## [2.17.21] - 2026-05-26

### 修复
- **注册成员·物品下拉**：改用 `ItemPickOption` + `SelectedValue`/`DisplayMemberPath`（修复选中后不显示）；下拉项高亮对比度；虚拟化与限高减轻滚动卡顿
- **桌面 UI 性能**：Hook 每条消息不再触发整窗 `RefreshAll`（连接状态 500ms 防抖）；成员列表取消 3 秒轮询（改进入页/手动刷新）；玩家数仅变化时刷新概览

### 变更
- 运营概览玩家数轮询间隔 3s → 15s

---

## [2.17.20] - 2026-05-26

### 变更
- **WPF 布局**：管理台导航移至左侧；运行日志区用外层 `ScrollViewer` 承载

### 修复
- **运行日志滚动**：批量刷新时不再无条件 `ScrollToHome()`；用户下滚后保持阅读位置，滚回顶部或点「跟随最新」恢复自动跟随

---

## [2.17.19] - 2026-05-26

### 修复
- **WPF 启动崩溃**：补全主题中缺失的 `Brush.Success`、`Brush.Warning`（顶栏连接状态与回调提示引用）

---

## [2.17.18] - 2026-05-26

### 修复
- **WPF 启动崩溃**：主题 `DarkLuxury.xaml` 改用 `pack://application` 嵌入加载，修复单文件发布下 `StaticResource` 找不到 `Brush.*` 的问题

---

## [2.17.17] - 2026-05-26

### 变更
- **WPF 管理台换肤**：Dark Luxury 主题（`Themes/DarkLuxury.xaml`），右侧导航、运营概览四指标卡、统一按钮/表格/日志终端样式
- **单实例启动**：重复运行 exe 时提示，避免 5000 端口冲突
- **移除独立 Web 工程**：不再使用 npm/Next.js；管理能力全部在 exe 内

### 文档
- 新增 [docs/10-桌面管理界面使用指南.md](docs/10-桌面管理界面使用指南.md)
- 更新 [design-system.md](design-system.md)、[docs/00](docs/00-文档索引.md)、[docs/01](docs/01-系统上下文与业务全景图.md)、[README.md](README.md)

---

## [2.17.16] - 2026-05-26

### 新增
- **玩法配置 REST API**：`GET/PUT /api/admin/config/{fileName}`、配置列表 `GET /config/files`
- **Web `/config` 页**：react-hook-form + zod 校验、未保存模块导航圆点、保存并热重载 Spinner 防重复提交

---

## [2.17.15] - 2026-05-26

### 新增
- **管理 REST API**（`/api/admin/*`）：运营概览、成员服务端分页/搜索/排序、GM/等级/发物品/档案、群绑定与清空数据
- **Web 控制台**：`/` 与 `/members` 对接真实 API；`MetricCard` / `DataTable` Skeleton 加载态；成员操作乐观更新 + Sonner 提示

### 变更
- `IPlayerAdminService` 增加 `CountPlayersAsync`、`ListMembersPagedAsync`（SQLite 分页，适配上万玩家）

---

## [2.17.14] - 2026-05-26

### 新增
- **日志 SSE 流**：`GET /api/logs/stream`（text/event-stream），与 WPF 同源 `ILogBroadcaster`；连接时推送最近 500 条快照
- **Web 控制台日志页**：`useLogStream` 自动重连、Sonner 断线/恢复提示、正则与级别过滤、rAF 节流渲染

### 变更
- `ChannelLogBroadcaster` 保留环形快照供 SSE 首包

---

## [2.17.12] - 2026-05-26

### 文档
- 全库文档收口至 v2.17.12（00 索引、01~07、README、releases/README、玩家指南）

### 变更
- **默认手动 inject 模式**：`AutoStartInject=false`，未开启时不注册自动 inject 后台服务
- 关闭 API 周期探测与假死 re-inject（保持 v2.17.11 默认）
- 启动日志与界面提示改为「仅收发消息，不自动注入」

---

## [2.17.13] - 2026-05-26

### 发布与交付
- **单文件 self-contained**：发布产物默认合并为 `releases/Xiuxian.exe`（无需安装 .NET）
- **首启自生成 data/**：exe 内置 `data/assets/config/appsettings.json` 与 `data/assets/game/*.json` 模板；首次运行自动生成缺失文件
- **更新不覆盖旧数据**：若 `data/` 已存在，仅补齐缺失文件；不覆盖已有 db/config/日志/已调优的玩法 JSON

---

## [2.17.11] - 2026-05-26

### 修复
- **停止持续检测注入**：自动 inject 改为启动时最多 N 次（默认 1），不再每 8 秒轮询
- **默认关闭 Hook API 周期探测**（`EnableHookApiProbe=false`），状态改由 TCP 连入与消息回调被动推断
- **默认关闭假死强制 re-inject**（`EnableStaleRecovery=false`）

---

## [2.17.10] - 2026-05-26

### 修复
- **自动 inject 动态端口**：启动 inject 时使用 `HookTcpListenState.ActivePort`（含 61109 fallback），不再写死配置里的 `tcp_port`
- **Hook 假死急救**：API 在线但超过 120 秒无回调时强制 re-inject，并重置会话状态

---

## [2.17.9] - 2026-05-26

### 安全加固
- **FilterSelfMessages**：入口与 MessagePipeline 双重拦截自身消息；支持 `SelfWxId`、`account_wxid`、「个人发送」回调路径
- **Kestrel**：强制 `CallbackListenUrl` 绑定 `127.0.0.1`（封杀 `0.0.0.0`/`*`/`+`）；全局 HTTP Body 上限 5MB
- **玩法配置 Fail-Fast**：必需 JSON 缺失或损坏时 Error 日志并拒绝启动，不再静默空配置

---

## [2.17.8] - 2026-05-28

### 修复
- **日志刷屏**：不再每 30 秒重复 wechat_init / 同步 37 群 / config.ini / anti_revoke；仅 Hook 刚上线或 TCP 首次连入时初始化
- **61108 被占**：连续监听失败后自动改听 **61109**，更新 config.ini 的 `RecvTcp`，并提示用新 `tcp_port` 重新 inject
- **复制 Inject**：自动使用当前实际监听端口（含备用 61109）

### 说明
- 若日志提示已改听 61109：完全退出微信 → 复制 Inject（含 61109）→ 再 inject

---

## [2.17.7] - 2026-05-28

### 修复（收不到消息 — 第三根因）
- **61108 被微信占用时错误「主动连接」**：该连接能建立但 Hook 不会推送消息；默认改回仅重试监听（`TcpConnectWhenPortBusy=false`）
- **同步群列表**：改用 Hook `get_chatroom_list`（此前 `get_frien_lists` 不含群）
- **自己发的群消息**：解析 HTTP「个人发送文本消息回调」并记入日志

### 说明
- 正确顺序：完全退出微信 → 启动本程序（日志出现「TCP 已监听 61108」）→ 再 inject

---

## [2.17.6] - 2026-05-26

### 修复
- **收不到消息**：`config.ini` 的 `RecvMessageMode` 与 inject 的 `recivemode=tcp` 对齐（不再强制写成 `http`）
- **无法绑定群**：首页「从微信同步群列表」调用 Hook `get_frien_lists`，无需先收到消息即可看到群 ID
- **绑定丢失**：`bot_settings.json` 原子写入 + `bot_settings.bak.json` 备份；启动时若绑定为空则从备份恢复

### 增强
- Hook JSON 支持 `data`/`msg` 包装与数组批量帧
- `wechat_init` 成功后后台自动同步群列表
- 默认 `TcpConnectWhenPortBusy=true`（61108 被微信占用时主动连接）

### 说明
- 修正 config 后请**完全退出微信并重新 inject** 一次

---

## [2.17.5] - 2026-05-26

### 修复（收不到消息 — 第二根因）
- **61108 由微信进程监听**：本程序在端口被占用时改为主动 TCP 连接（不再空等 bind）
- **WebSocket 入站**：实现 `ws://127.0.0.1:5000/ws`（config.ini `RecvWSUrl`），Hook 可经 WS 推送
- **config.ini 同步**：`RecvMessageMode=http`、`TcpOpen=1`、`RunHttp=1`、`RecvWSUrl=ws://127.0.0.1:5000/ws`

### 说明
- 修改 config 后需**退出微信并重新 inject** 一次

---

## [2.17.4] - 2026-05-26

### 修复（收不到群聊/私聊消息 — 根因）
- **WechatTools config.ini 与 inject 不一致**：实测 `RecvMessageMode=http`、`TcpOpen=0`、`RunHttp=0` 会导致 Hook 不向本程序推送任何消息
- 启动 / TCP 连入 / `wechat_init` 后自动修正 `config.ini`（`RecvMessageMode=tcp`、`TcpOpen=1`、`RunHttp=1`、`RecvHttpUrl=http://127.0.0.1:5000`）
- 默认 `ReceiveMode=both`（TCP 61108 + HTTP PUT `/主动推送的群聊消息`）
- 自动 `anti_revoke` 开启消息拦截

### 说明
- 修正 config 后需**重启微信 inject 一次**使 Hook 重新加载配置

---

## [2.17.3] - 2026-05-26

### 修复
- **复制 Inject 假死**：去掉 UI 线程上的 `Dispatcher.Invoke` 嵌套与 `Thread.Sleep`；失败时弹出可选手动复制的命令窗口
- **收不到消息（TCP 角色）**：inject 标准模式为本程序**监听** 61108；端口占用时改为每 5 秒重试监听，不再默认改连 Hook（`TcpConnectWhenPortBusy=false`）
- **TCP 已连无推送**：inject 连入后自动 `wechat_init`；增强无长度前缀 JSON 解析

### 说明
- 正确顺序：**先启 Xiuxian → 再 inject 登录微信**；日志应出现「TCP 已监听…等待 inject 连入」→「TCP 客户端已连接」→ `[HookRecv]`

---

## [2.17.2] - 2026-05-26

### 改进
- **Hook 全量日志**：所有入站微信消息（TCP/HTTP、任意 msgType）与出站 API 均写入界面 `[HookRecv]`/`[HookSend]`，并附带 JSON 正文
- **hook-YYYYMMDD.log**：每条 Hook 报文追加完整 JSON，不限于系统诊断或游戏回调

---

## [2.17.1] - 2026-05-26

### 修复
- **复制 Inject 崩溃**：剪贴板写入加重试与异常保护，不再导致进程退出
- **inject JSON 对齐**：`http_callback_url` 含 `/api/recvMsg`，与常用 `x64 inject.exe` 命令一致（tcp 61108、Hook API 19088）

### 改进
- **自动重连**：本程序重启后自动连接已 inject 的微信（TCP 61108 占用时改为主动连接）
- **Hook 恢复**：Hook API 从离线恢复时重新调用 `wechat_init`，无需重新登录
- **自动 inject**（`Hook:AutoStartInject=true`）：微信在运行且 Hook 离线时自动执行 inject

---

## [2.17.0] - 2026-05-26

### 修复（Hook 收消息全盘对齐文档）
- **http_callback_url** 改为根地址 `http://127.0.0.1:5000`（不含 `/api/recvMsg`），与 `HOOK接口回调.md` 中 **PUT /主动推送的群聊消息** 等路径一致
- **ReceiveMode=both**：同时监听 HTTP 5000 + TCP 61108（恢复历史可用架构）
- 顶栏区分 **收消息 HTTP/TCP** 与 **发消息 Hook API 19088**（19088 不是收消息端口）
- 启动诊断：端口探测、HTTP 自检、Hook 配置路径

### 说明
- 发消息：`POST http://127.0.0.1:19088/api/send_text_msg`
- 收消息 tcp：`61108`；收消息 http：`5000` 根路径下各 PUT 回调

---

## [2.16.3] - 2026-05-26

### 修复
- **恢复 Hook 默认可用配置**：`ReceiveMode` 与 `InjectJsonArgs.recivemode` 改回 **tcp**（与 `HOOK接口回调.md` / inject 历史一致）
- 撤销 v2.16.2 在 `ReceiveMode=http` 时**关闭 TCP 61108** 的行为（导致 inject 仍走 tcp 时完全收不到消息）
- 启动时若 Inject 为 tcp 但配置写成 http，自动校正并打 WARN

### 说明
- HTTP 5000 始终监听，兼容 Hook **PUT** `/主动推送的群聊消息` 等路径；tcp 模式主通道仍为 61108

---

## [2.16.2] - 2026-05-26

### 修复
- **收不到消息（端口/模式）**：默认改为 **HTTP 入站**（`ReceiveMode=http`，inject `recivemode=http` → `5000/api/recvMsg`）
- 关闭 `TcpDualConnect`，避免本程序自连 61108 产生空 TCP 会话
- TCP 模式按端口占用自动选择「监听」或「连接 Hook」，不再双通道并行

### 改进
- 新增 `Hook:ReceiveMode`、`HookInjectArgsBuilder`；启动日志标明 HTTP/TCP 入站地址

---

## [2.16.1] - 2026-05-26

### 修复
- **TCP 收不到消息**：长度前缀仅在载荷以 `{`/`[` 开头时才消费，避免误吞 JSON 流；支持 HTTP PUT 信封、UTF-16、GZIP、`\0` 分隔
- TCP 连接/首包/未解析缓冲写入界面日志；HTTP 入站亦显示在日志页

### 改进
- 顶栏提示区分「TCP 未连接」与「TCP 已连接但无回调」

---

## [2.16.0] - 2026-05-25

### 新增
- **游戏日历后台 Tick**：`activity_schedule.json` → `backgroundTicks`（天庭战/世界BOSS/仙盟战/魅力周榜），由 `GameScheduleHostedService` 统一调度
- **指令注册表别名**：`CommandRegistrySync` 按 Handler 类块提取 `Name` + `Aliases` 写入 `commands.json`

### 改进
- 移除 `HeavenlyCourtTickHostedService` 等 4 个分散 Tick 服务；未绑群时仍可跑后台玩法 Tick
- `GuildWarSeasonTickHelper` 保留周一 04:00 仙盟战赛季逻辑

### 测试
- `ScheduleIntervalEvaluatorTests`、指令别名一致性用例

---

## [2.15.0] - 2026-05-25

### 新增
- **指令注册表同步工具**：`scripts/CommandRegistrySync` 从 `RegisterHandler<T>` 生成 `commands.json` + [09-指令注册表](docs/09-指令注册表.md)（268 条）
- **统一游戏日历**：`GameScheduleHostedService` 合并活动广播 + 日常 20:00 提醒；`activity_schedule.json` 增加 `dailyReminder`

### 改进
- `ScheduleTickEvaluator` 纯函数可测；发布脚本自动同步指令注册表
- 移除分散的 `ActivityBroadcastHostedService` / `DailyReminderHostedService`

### 测试
- `ScheduleTickEvaluatorTests`、`CommandRegistryConsistencyTests`

---

## [2.14.0] - 2026-05-25

### 新增
- **跑环任务权重表**：`run_ring.json` → `levelWeightTiers`（Lv≥91 偏探索/讨伐/洗练等）
- **统一即时战引擎**：`CombatSkillResolver` + `CombatTurnResolver` + `CombatEngagementProfile`

### 改进
- 跑环【跑环讨伐】并入 `RealtimeCombatService`（`CombatMode.RunRingTaofa`），`RunRingRaidService` 改为薄委托
- BOSS/比武/讨伐/PK 共用回合伤害公式，按模式切换冷却与暴击模板

### 测试
- `RunRingTaskPickerTests`、`CombatTurnResolverTests`

---

## [2.13.0] - 2026-05-25

### 新增
- **跑环提交装备**：任务类型 `submit_equipment` + 指令【提交装备#背包编号】
- 任务池补全：洗练石、副本令牌、鲜花、炼丹等级、B/A 级装备上交
- **通宝如意诀**：24h 内除灵石 +15% 外，临时 **法宝槽 +1**
- [08-跑环任务池验收.md](docs/08-跑环任务池验收.md) + `RunRingTaskPoolTests`

### 修复
- `items.json` 补登记跑环任务引用的神格碎片、鸿蒙灵气、元石

---

## [2.12.1] - 2026-05-25

### 修复
- **经济道具效果补全**：绝缘令解除道侣、叛出师门令扣灵石并退仙盟、通宝如意灵石 +15% 在挂机/跑环结算生效
- **物品 key 别名**：`wunian_fu`/`wunianfu`、`panshiling`/`pan_chumen` 统一消耗与效果查找
- 清理未使用依赖注入参数（0 警告构建）

### 改进
- `items.json` 去除重复道具条目；`economy.json` 补全别名效果
- 跑环 `rewardDecay` 单元测试；economy 可消耗效果覆盖测试

---

## [2.12.0] - 2026-05-25

### 新增
- **Xiuxian.Game.Tests**：玩法 JSON 反序列化快照、PathGuard、战力公式单元测试
- **GitHub Actions CI**：Release 构建 + 测试门禁
- **活动定时广播**：`activity_schedule.json` + `ActivityBroadcastHostedService`
- **指令注册表可视化**：`commands.json` 纳入配置热改

### 改进
- 配置页**列表筛选/分页**（大表如物品、地图）
- 配置页 **ConfigStateChanged** 分区刷新，减轻全窗卡顿
- 清理 `ServiceCollectionExtensions` 重复 using（0 警告构建）
- `.gitignore` 忽略 `releases/` 二进制，仅保留说明文件

---

## [2.11.2] - 2026-05-25

### 改进
- 配置表单**全面中文化**：`ConfigLabelHumanizer` 词元拆分 + 完整名映射；装备精炼/元婴/神兵等模型补 `[Display]`
- `commands.json` 列表显示为「指令注册表」
- **切换配置流畅度**：后台构建表单、文件级缓存、取消上一次加载、整表替换绑定、`VirtualizingStackPanel` 虚拟滚动；大列表（物品等）限制展示条数

### 修复
- 配置页 XAML 虚拟化面板标签笔误

---

## [2.11.1] - 2026-05-25

### 修复
- WPF 配置页选中文件即崩溃：DataTemplate 中 `TargetName` 跨嵌套 Grid 触发 WPF 模板异常，已改为各控件自带 Style 触发器

---

## [2.11.0] - 2026-05-25

### 改进
- **WPF 玩法配置可视化热改**：左侧列表显示中文分类名；右侧由强类型 DTO 动态生成表单（`[Display]` / `[Browsable]` / `[ReadOnly]`）；保存前校验并序列化写回 JSON，保留热重载
- 配置类型注册表覆盖 `GameConfigStore` 已加载的全部玩法 JSON；洞府/炼丹/仙盟战/天庭战/交易市场等核心模型补充中文标注

---

## [2.10.0] - 2026-05-25

### 新增
- **天庭战完整规则**：盟主【战争号角】报名（仙盟≥8级、200绑定天晶）；周六21:00–22:00【攻占天庭】；五尊神将讨伐（A/技能）；【天庭攻击#UID】；伤害榜入主；盟主人族之主称号+灵晶分红
- **交易挂单市场**：【挂单出售/收购#物品#数量#总价】【市场列表】【购买挂单#编号#数量】【我的挂单】【撤销挂单】；托管与2%手续费

### 改进
- 点对点【交易】帮助文案链至交易市场；仙盟战菜单指向天庭战

---

## [2.9.0] - 2026-05-25

### 新增
- **WPF 配置热改**：「配置」页编辑 `data/assets/game/*.json`，保存并热重载；首页「重载玩法配置」
- **玩家档案 CRUD**：成员页昵称/修为/四货币/红名/地图等字段保存
- **玩家间交易**：【发起交易】【交易请求#换#】【接受交易】【我的交易】；Redis 可选分布式锁
- **雇佣令深度**：【雇佣散修#跑环|讨伐|挂机】；跑环代劳、讨伐 -15% 战力、24h 收益加成
- **跑环材料分区**：171/201/231 三档 + 终阶任务；洗练/生活技能等级类任务
- **五子棋 15×15** 评分 AI + 盘面显示；【图片签到】连签 streak
- **PostgreSQL**：`appsettings` `Database:Provider=Postgres` + 连接串（默认仍 SQLite）

---

## [2.8.0] - 2026-05-25

### 新增
- **全场景即时战**：轮道、野外 PK、决斗、比武挑战统一 A/技能（2 秒普攻 / 5 秒指令 CD）
- **PVP 生态**：仇敌榜、【追杀#UID】、击杀灵石/装备掉落、重伤状态
- **困难地图 28 张**（85–112）：【困难地图】【移动困难地图#编号】
- **装备套装加成**（宙主/创世/灭世）、征伐六部位纳入战力
- **神兵/生肖/经济扩展**：【神兵】【锻造神兵#key】【生肖】【合成生肖#key】
- **四货币兑换**：【兑换天晶#】【兑换仙玉#】；盲盒/雇佣令等【使用物品#key】
- **传统融合**：【名片】【五子棋#列,行】【图片签到】
- **消息去重**、**日常 20:00 群提醒**、【重载配置】热加载 JSON

### 改进
- 仙盟战榜别名【天庭战榜】；商城购入盲盒类自动开启

---

## [2.7.7] - 2026-05-25

### 新增
- **终局玩法配置**：`hard_maps.json`、`equipment_sets.json`、`divine_weapons.json`、`zodiac.json`、`economy.json`
- **物品表**：生肖碎片、神炼石/法宝本源别名、灵晶/天晶盲盒等

---

## [2.7.6] - 2026-05-25

### 新增
- **图鉴全量**：84 地图 × 3 条、`【图鉴#页】` 分页、碎片故事、全集激活 +5 潜能
- **跑环讨伐**：【跑环讨伐】文字战；秘境探索计入跑环探索类任务

### 改进
- 跑环/图鉴与征伐地图、装备玩法文案对齐

---

## [2.7.5] - 2026-05-25

### 新增
- **世界 BOSS 定时刷新**：`WorldBossTickHostedService`（15 分钟）；刷新/击杀向绑定群广播战报

### 改进
- 【世界BOSS】【讨伐世界BOSS】与 `world_boss.json` 合力伤害结算

---

## [2.7.4] - 2026-05-25

### 新增
- **征伐地图 84 张**：东倭线 / 神魔线 / 终局秘域；地图守关兽与 BOSS 联动
- **世界 BOSS** 指令与全服状态（`WorldBossStateStore`）

---

## [2.7.3] - 2026-05-25

### 新增
- **征伐六部位装备**：【我的装备】【装备背包】【装备#编号】【洗练】【附灵*】【熔炼】
- **矿石商城**：【矿石商城】【购买矿石#key】；**【秘境#地图编号】** 探索掉落
- 装备开关：【开启洗练】【关闭洗练】【开启附灵】【关闭附灵】

### 改进
- 战力计算纳入 `PlayerFlagsJson` 内 `EquipmentJson`（六部位）

---

## [2.7.2] - 2026-05-25

### 新增
- **附近玩家 / 突袭**：【附近玩家#页】【突袭#UID】同图 PVP 简化战
- 配置：`forge_tiers.json` 等征伐锻造档位

---

## [2.7.1] - 2026-05-25

### 新增
- **征伐新手线**：【注册#昵称#性别】、【选择基础灵根#系列】、【征伐】【新手攻略】【新手礼包】
- 注册后引导选择五行灵根与征伐玩法目录

---

## [2.7.0] - 2026-05-25

### 变更
- 征伐玩法与旧版「仅【注册】」分流：新号须带昵称与性别参数
- 文档与菜单补充征伐、世界 BOSS、装备相关入口

---

## [2.6.0] - 2026-05-25

### 新增
- **群聊回复自动 @ 触发玩家**（`send_at_text` + 正文 `@昵称` 前缀）
- **即时技能战**：【挑战BOSS】进入回合，群内发 `A` / 技能名（5 秒指令间隔、2 秒普攻 CD）
- **仙奴体系**：【仙奴】【购买仙奴#UID】【赎身】【释放仙奴#UID】【仙奴3V3#UID#赌注】
- **魅力周榜**：【赠送鲜花#UID#数量】【魅力榜】【我的魅力】；周榜前 10 修炼加成；每小时周切换 tick
- **仙盟战正式赛季**：【宣战】报名、周榜【仙盟战榜】、每周一 04:00 自动匹配结算

### 改进
- 挂机满通知同样 @ 玩家
- 日常商城可购「鲜花」

---

## [2.5.0] - 2026-05-25

### 新增
- **商城**：日常/万仙/尊享页、【购买#key#数量】、【兑换灵晶/灵石】
- **令牌**：延时令（24h 挂机 + 结算扣灵晶）、时空令（立即结算）、行军令（历练→打坐→挖矿→采药链）
- **PVP**：【野外PK#UID】同图 PK；【决斗#UID】+【同意决斗】【决斗攻击】【认输】
- **仙盟战**（试运行菜单 + 宣战登记）
- **困难副本扩至 28 个**；跑环任务支持 `minLevel` 过滤
- 挂机满 **自动结算后微信通知**（记录最近发言群）；行军链自动接下一环

### 改进
- 统一 **冷却**（移图/探索/钓鱼/轮道/比武/排位/野PK/决斗等）
- 【移动地图】返回明确冷却与解锁提示

---

## [2.4.0] - 2026-05-25

### 新增
- **【怎么玩】** 新手指引；菜单简称可直接发送（`MenuCommandAliases`）
- **挂机满时长自动结算**（历练/打坐/挖矿/采药，每 3 分钟扫描）
- **地图扩至 84 张**；跑环任务池扩充

### 改进
- **论道/论战** 统一为 **【轮道】**（旧名仍兼容）
- 【属性】标明 UID 用途；注册/菜单/挂机文案与玩法指南对齐
- 文档：`docs/玩家玩法指南.md`

---

## [2.3.0] - 2026-05-25

### 新增
- 首页 **切换游戏群**：旧群封禁时一键替换绑定，玩家 SQLite 数据不变
- 群内 **【切换绑定#原群ID】**：在新群完成绑定迁移
- 日志页 **打开日志目录**；`data/ephemeral/logs/README.txt` 说明文件位置

### 改进
- 日志界面批量刷新 + 环形缓冲，Hook 完整报文仅写文件，界面只显示摘要（大幅减轻卡顿）
- 按天滚动：`xiuxian-YYYYMMDD.log`、`hook-YYYYMMDD.log`
- 非绑定群忽略日志每分钟每群最多 1 条

---

## [2.2.3] - 2026-05-25

### 改进
- GM 玩家在群内发【菜单】时，底部显示 GM 指令区块
- 【GM菜单】仅 GM 可见，含示例与【GM物品表】；新增别名 `GM等级`、`GM物品`
- 成员页说明 GM 在群内自助调等级、发物品、加灵石/修为的用法

---

## [2.2.2] - 2026-05-25

### 新增
- 首页 **「清空所有数据」**：二次确认后删除全部玩家/宗门/队伍/灵脉等（群绑定保留）

### 修复
- 成员列表 SQLite 不支持 `DateTimeOffset` 排序导致的加载失败

---

## [2.2.1] - 2026-05-25

### 修复
- **成员页列表为空**：加载成员时若战力/修为计算异常不再整表失败；刷新错误会显示在状态栏
- 成员列表刷新改为 UI 线程安全更新，与首页「注册玩家」计数使用同一数据库

### 改进
- 成员表 **表头**：深红底 + 红色字体；数据行浅色字便于辨认
- 成员页显示 **数据库文件路径**，便于确认 `data` 是否被保留

---

## [2.2.0] - 2026-05-25

### 新增
- 后台导航 **「成员」**：注册玩家列表（等级/境界/修为/灵石/战力/挂机），约 3 秒自动刷新
- 后台可对成员：**设为/取消 GM**、设置等级、发放指定物品、发放全部配置物品
- 群内 **GM 指令**（须后台授权）：`GM设置等级`、`GM发物品`、`GM全物品`、`GM灵石`、`GM修为`、`GM菜单`

---

## [2.1.7] - 2026-05-25

### 改进
- 【菜单】改为 **三列短标签 + 全角对齐**，适配微信行宽，避免一行过长被截断
- 新增 `WeChatMenuLayout` 排版工具

---

## [2.1.6] - 2026-05-25

### 改进
- 【菜单】改为双列 `🎐` 网格样式（参考群功能菜单排版）
- 修复「征伐」被误登记为菜单别名导致无法进入征伐的问题

---

## [2.1.5] - 2026-05-24

### 变更
- **发布目录固定为 `releases/`**：每次只更新 exe/dll，**保留 `data/`**（数据库、绑定群、日志不再因换版本目录丢失）
- 首次从 `releases/v2.x.x/data` 自动迁移到 `releases/data`
- 新增 `docs/06-构思实现差距清单.md`（对照构思的未实现项与智能运行缺口）
- `publish.ps1` 支持 `-SelfContained`（新电脑免装 .NET 8）

---

## [2.1.4] - 2026-05-24

### 新增
- **多群绑定**：可绑定多个游戏群，机器人多群互通、玩家数据共享
- 首页「清空全部」解除所有绑定；「添加绑定」追加群而不覆盖已有绑定

### 改进
- 群下拉列表项改为**黑字白底**，便于辨认
- 日志页改为可选中文本框，支持鼠标拖选复制

---

## [2.1.3] - 2026-05-24

### 修复
- **收不到任何 Hook 消息**：inject 默认 `recivemode=tcp`，消息走 **61108** 而非 HTTP 5000；新增 **TCP 入站监听**（端口占用时自动改为主动连接 Hook）
- 统一 `HookInboundProcessor`：HTTP / TCP 全部写入日志并计入「累计回调」
- HTTP 兜底：支持 Hook 文档全部 PUT 路径 + 任意路径 POST/PUT/PATCH
- Hook 在线后自动调用 `POST /api/wechat_init` 一次

### 改进
- 启动日志明确 HTTP 与 TCP 双通道地址；排查提示说明 tcp 模式须先启本程序再 inject

---

## [2.1.2] - 2026-05-24

### 修复
- **Hook 回调**：支持 **PUT**（及 POST/PATCH）推送，修复群消息完全收不到的问题
- 解析增强：`msgType` 数字/字符串、群消息 `member_info` 等

### 新增
- **全量消息日志**：文本/图片/表情等均在日志页记录摘要
- **绑定游戏群**：首页绑定 UI + 群内【绑定本群】；仅绑定群响应游戏指令
- 配置：`data/assets/config/bot_settings.json`

---

## [2.1.1] - 2026-05-24

### 新增
- WPF **仪表盘**：左侧导航「首页 / 日志」；首页显示注册玩家数；日志页黑底红字
- Hook 回调 **INFO 级日志**（收包字节数、解析成功/失败）；顶栏累计回调次数与排查提示
- Cursor 铁律：`.cursor/skills/xiuxian-build-publish` + 规则 `xiuxian-build-publish.mdc`

### 改进
- `ConnectionState.TotalCallbacks` 统计

---

## [2.1.0] - 2026-05-24

### 新增
- **数字乐园**：骰子大小、灵脉红包猜单双；灵石下注，每日次数上限
- **跑环全量**：100 环 × 每周 3 轮，环奖励表插值、50/100 环里程碑宝箱、多类型任务、免费/仙玉跳过
- **终局境界**：Lv.281 混沌 → 311 宙主 → 321 创世/灭世道途 → 360 终局圆满

### 指令
- 【数字乐园】【乐园骰子#大#1000】【乐园红包#单#1000】
- 【跑环】【提交跑环】【跳过跑环】
- 【飞升境界】【混沌突破】【宙主飞升】【选择道途#创世|灭世】【终局突破】

### 配置
- `paradise.json` `endgame.json`；`run_ring.json` v2；`realms.json` / `exp_levels.json` 扩展至 360

---

## [2.0.0] - 2026-05-24

### 里程碑
产品文档 **P0–P3** 核心玩法已在机器人中落地（配置驱动 + 指令）。v1.7–v2.0 合并发布。

### 新增（v1.7 师徒 / 延时）
- 拜师、收徒、出师；延时令 24 小时挂机上限

### 新增（v1.8 装备）
- 【洗练】武器、【附灵】防具

### 新增（v1.9 仙气 / CD）
- 【领取仙气】每日（210 级前）
- 【移动地图】冷却

### 新增（v2.0 社交扩展）
- 【贵族】【购买贵族#档位】【结婚#UID】
- 贵族挂机修为加成

### 配置
`mentorship.json` `equipment_refine.json` `cooldowns.json` `nobility.json`

---

## [1.6.0] - 2026-05-24

### 新增
- 五行灵根：31 级选金木水火土，五系技能升级
- 异灵根：91 级雷/暗/阳/冰/风觉醒技能
- 道果：开启随机奖励，每日上限
- 配置：`spirit_roots.json`、`dao_fruits.json`

### 指令
- 【灵根】【选择灵根#jin】【学习灵根技能#key】【选择异灵根#lei】
- 【道果】【开启道果】

---

## [1.5.0] - 2026-05-24

### 新增
- 天赋体质：6 系体质觉醒（绑定天晶）、切换、领域开/关
- 领域 1–2 级升级，神技领悟（修为+感悟），比武场战斗战力加成
- 配置：`constitution.json`

### 指令
- 【查看体质】【觉醒体质#key】【切换体质#key】
- 【领域开】【领域关】【升级领域】【领悟神技#key】

---

## [1.4.0] - 2026-05-24

### 新增
- 洞府种植：灵田格子、五种种子、成熟收获、每日领种子、种植等级
- 专精技能：Lv.11 六系专精（剑刀枪珠环杖），12 招式学习升级，属性计入战力
- 配置：`cave_garden.json`、`specialization.json`

### 指令
- 【种植】【种植#格#种子key】【一键收获】【领取种子】
- 【查看专精】【选择专精#key】【技能】【学习技能#key】

---

## [1.3.0] - 2026-05-24

### 新增
- 洞府：【升级洞府】消耗灵石/灵晶，提升打坐修为与感悟加成
- 灵阵：【升级灵阵】五阶阵法（1–20 级），叠加挂机收益
- 灵脉争夺：Lv.91+ 黄/玄/地/天四档据点，每日 4 次，10–22 点争夺，占据后挂机加成与晶魄产出
- 配置：`cave_config.json`、`spirit_veins.json`；表 `SpiritVeinSlots`

### 指令
- 【升级洞府】【升级灵阵】【灵脉争夺】【争夺#编号】【灵脉排行】

---

## [1.2.0] - 2026-05-24

### 新增
- 心法完整：长生经、等级上限突破（心法真解）、残卷兑换真解
- 征伐组队 UI：【征伐队伍】面板、队伍用途标记（征伐/困难副本）
- 困难副本回合战：进入后 3 回合推进【困难副本挑战】，全队待领取奖励

### 指令
- 【突破心法#key】【兑换心法真解#批数】【征伐队伍】【困难副本挑战】

---

## [1.1.0] - 2026-05-24

### 新增
- 心法：四种心法升级（感悟+心法残卷），打坐累积感悟，修为转化感悟
- 征伐令：额外周次数、征伐中回血、通关领取奖励加成
- 困难副本：BOSS 技能展示与技能战力加成判定
- 配置：`heart_methods.json`；`expedition.json` / `hard_dungeons.json` 扩展

### 指令
- 【心法】【升级心法#key】【感悟转化#数量】【使用征伐令】

---

## [1.0.0] - 2026-05-24

### 新增（里程碑）
- 组队：创建/邀请/退出，组队战力加成征伐
- 困难副本：每周 2 次，1–3 人组队挑战 4 关
- 排位 3V3：每日匹配、段位积分、排行榜
- 配置：`hard_dungeons.json`、`rank_3v3.json`

### 说明
v1.0.0 涵盖产品文档 P1 核心循环：挂机成长、副本跑环、社交、PVP、征伐组队。

---

## [0.9.0] - 2026-05-24

### 新增
- 征伐：东征 / 诸神黄昏，每周 2 次，5 关 BOSS 链，状态恢复与通关奖励
- 道侣：请求/同意结缘、双修、结缘等级加成战力
- 比武场：入场费 PK，场内不计红名，胜败灵石结算
- 属性面板显示 UID
- 配置：`expedition.json`、`partner.json`、`arena.json`

---

## [0.8.0] - 2026-05-24

### 新增
- 推图 BOSS：`挑战BOSS` 击败守护兽解锁下一地图
- 图鉴：碎片掉落、`激活图鉴#编号` 换潜能
- 灵宠：领取/切换/合成，主宠属性计入战力
- 钓鱼：`钓鱼`/`抛竿#水域`，每日 5 次，计入日常
- 配置：`codex.json`、`pets.json`、`fishing.json`

---

## [0.7.0] - 2026-05-24

### 新增
- 镇倭塔：闯关/扫荡，倭国 BOSS 主题，每 5 层阵盘碎片，法宝计入战力
- 法宝：4 槽装备、升级、本命（+50%），首次查看赠送凡品番天印
- 昆仑山（91 级+）：捐献换贡献、兑换、修炼室扣灵晶换修为
- 配置：`zhenwo_tower.json`、`treasures.json`、`kunlun.json`

---

## [0.6.0] - 2026-05-24

### 新增
- 仙盟：创建/列表/加入/捐献/退出，功绩自动升级，10 级称号
- 论道：每日 6 次 AI 匹配，`论道` / `论道#编号` / `重新匹配`，天梯分
- 日常：活跃任务自动累计（历练/打坐/炼丹/锻造/副本/论道/签到），40/70/100 档领取
- 签到：每日灵石奖励
- 配置：`guild.json`、`daily_tasks.json`、`lundao.json`

---

## [0.5.0] - 2026-05-24

### 新增
- 潜能：`潜能`、四维分配、`潜能洗点`、`潜能详解`
- 元婴（91 级+）：`元婴`/`元婴升级`/`元婴凝练`、`探索#地图`、`仙缘`/`鉴定仙缘`
- 江湖：`查红名`、`红名`、`使用赦免令`（赦免令道具）
- 配置：`nascent_soul.json`、`xianyuan.json`，化婴丹/未鉴定仙缘/赦免令物品

---

## [0.4.0] - 2026-05-24

### 新增
- 副本：8 个倭国主题副本，战力判定自动通关，每日 2 次，`进入副本#` / `领取副本`
- 跑环：20 环精简版，随机任务池，周轮收益衰减 100%/50%/20%，`跑环` / `提交跑环` / `跑环重置`
- 配置：`dungeons.json`、`run_ring.json`

---

## [0.3.0] - 2026-05-24

### 新增
- 生活技能系统：挖矿、采药、炼丹、锻造（配置驱动，对齐构思）
- 精力消耗：采集/炼丹/锻造扣精力，181 级后随等级增加上限
- 材料背包 JSON 存储；注册赠送灵草×30、玄铁×15
- 配置：`life_skills.json`、`mining_areas.json`、`herb_areas.json`、`items.json`、`alchemy_recipes.json`、`forge_recipes.json`
- 指令：生活技能、挖矿区域、采药区域、移动挖矿/采药、挖矿/采药挂机、炼丹背包、锻造背包、炼丹#、锻造#、丹药#
- 数据库迁移 `LifeSkills`：技能等级、精力、背包、装备 JSON

### 变更
- 锻造成功装备计入战力（武器攻/衣防）
- 菜单/help 更新生活技能指令列表

---

## [0.2.0] - 2026-05-24

### 新增
- SQLite 玩家存档：注册、属性、升级、货币（灵石/灵晶/绑定天晶）
- 游戏配置：`realms.json`、`maps.json`、`exp_levels.json`（来自构思）
- 挂机：历练 / 打坐、状态查询、结束结算（12 小时上限）
- 指令：地图、移动地图、背包、洞府、公告、征伐（菜单索引）
- WPF 标题显示版本号；关于页显示构建信息
- 发布脚本 `scripts/publish.ps1` → `releases/v{版本}/`
- 发布说明 `releases/v0.2.0/RELEASE_NOTES.md`

### 变更
- 注册指令写入数据库，重复注册提示已存在
- 消息处理接入 `IPlayerService`

### 修复
- 无

---

## [0.1.0] - 2026-05-24

### 新增
- WPF 主程序 + Hook 回调 `POST /api/recvMsg`
- Hook 发送 `POST /api/send_text_msg`
- 连接监控、实时日志 UI、50MB 滚动文件日志
- 基础指令：菜单、ping、注册（仅文案）
