# Changelog

版本号规则：`x.y.z.w`
- `x`：世代版本（人工决定）
- `y`：大版本（人工决定）
- `z`：大功能版本（版本承诺的功能清单全部完成并验证后才升级）
- `w`：小版本（修正、细项新增与日常迭代）

## [0.0.5.0] - 2026-12-03
### 里程碑完成（阶段 4：真实废土武器手骨绑定 + 搜刮物资系统 + 钢牙猎犬原型 + 探索与 Boss HUD）
- 新增 `SyntyWeaponVisualBinder`，运行期自动隐藏旧 `boxMan` 浮空红/绿测试双剑网格（完整保留 `BoxSouls` 原生 `WeaponDamageCollider` 判定），并将真实 Synty 废土砍刀（`SM_Wep_Melee_Machete_01`）与管钳（`SM_Wep_PipeWrench_01`）绑定至主角手骨，且支持切换武器防复现。
- 新增 Excel 友好搜刮数值表 `ScavengeLootTable.csv` → `ScavengeLootTable.bytes`、`ScavengeLootTableRepository` 与 `WastelandScavengeNode`（支持靠近按 `E` 搜刮、高熵合金发放、防重复刷取与暖金菱形信标熄灭），在 4 个实景切片区块布放 4 处 Synty 补给箱/弹药箱/工具箱（ID `3001..3004`，奖励 25/35/45/60 高熵合金）。
- 新增第二种敌方单位原型 **钢牙猎犬（Steel-Fang Mechanical Hound，二进制表 ID=1002，生命 45 / 攻击 14 / 掉落 10 高熵合金）**，配独立高速配置资产 `SteelFangHoundProfile.asset`（追击速度 5.6 m/s）与低多边形机械四足视觉（`URP/pbr1`），布放于废墟公路 `(1,0)` 与青岩镇 `(2,0)`。
- 新增 `WastelandRegionNameResolver` 与 `WastelandExplorationHudOverlay`，实现跨区块叙事地名横幅淡入提示与白河断桥 Boss 战底部专属血条，并同步写入 `WorldChunkCatalog` 区域展示名。
- 接入跨项目人机同步中枢 `H:\aiworks\openGamePrj\FTCommonTools\Human_AI_Sync_Info\Agent同步状态-废土中的正义.md` 与 `AGENTS.md` 规范。
- 全量实机验收通过：**EditMode 22/22 + GPU PlayMode 5/5 全绿**，4 张 1280×720 实景截图目视确认无旧测试剑、真武器在手、搜刮箱与钢牙猎犬可见、零粉红材质。

## [0.0.4.0] - 2026-12-02
### 里程碑完成（阶段 3：Synty Polygon 废土 4 区块实景切片 + `PowerXXX` Shader 升级 + GPU 实机视觉验收）
- 新增 `SyntyAssetImportAndShaderUpgrader`，完成本地 Synty Apocalypse / Military / Apocalypse HUD 三个商业包导入、隔离归档至 `ExternalArt/`（`.gitignore` 严格保护）并批量升级 166 个材质至 **`URP/FastLit`**（场景/废土地表）与 **`URP/pbr1`**（角色）。
- 新增 `WastelandSliceDresser` 与 `AnimatorStateMirror`，精装小说前四章 4 区块实景路线：`(0,0)` 03 号掩体与营房 → `(1,0)` 废墟公路与废车阵 → `(2,0)` 青岩镇西入口废墟街区 → `(2,1)` 白河断桥前哨 Boss 试炼场；零侵入替换主角为 Synty 废土求生者（含红披风标识）、敌人为 Synty 黑色战术机械感单位。
- 根治 `FTGameWorld` 异步叠加加载时新区块在 `(0, 0, 0)` 原点闪现 1 帧引发重影与地板 Z-Fighting 的底层隐患（`ChunkRoot` 保存时默认隐藏，由 `ChunkRootPositionSynchronizer` 定位后再激活）。
- 在 `PersistentWorld.unity` 自动装配 `SimpleMCPBridge` 预制体、废土灰白雾效与柔和补光，新增 GPU 实机截屏与零粉红材质验收测试 `VisualSliceCapturePlayModeTests`。
- 全量实机验收通过：**EditMode 20/20 + GPU PlayMode 4/4 全绿**，4 张 1280×720 实景截图全部目视验货通过，夜班决策记录归档于 `docs/夜班-20261202.md`。

## [0.0.3.2] - 2026-12-02
### 新增（阶段 3A：双模式适中难度死亡决策 + 高熵合金经济 + 二进制数值表实装）
- `PowerUtilities` 子仓库按规范升至 `v(2.0.25.0)` 并推送 `AICode/CsvBinaryTable` 独立模块。
- `FeiTuGameWorld.Combat` 接入 `EnemyCombatTable.bytes` 运行期读表仓库（`EnemyCombatTableRepository`），`FeiTuWorldBuilder` 构建时自动编译 `Csv/*.csv → Binary/*.bytes` 并为各区块敌人与白河断桥 Boss（ID=2001，生命 180）注入数值与高熵合金掉落。
- 实现高熵合金与机甲状态组件 `PlayerEconomyAndMechState`（支持原型期 `M` 键切换机甲状态）。
- 实现双模式适中难度死亡策略（`DeathDecisionPolicy`、`DeathDecisionOrchestrator`、`DeathDecisionOverlayUi`、`BossEncounterZone`）：
  - Boss 战死亡支持「重来（重置 Boss 并回到挑战入口）」与「蛰伏（平和退出回掩体继续养成）」。
  - 野外死亡支持「驾驶机甲时花费 50 高熵合金原地复活」与「回基地复活」。
- 全量实机验收通过：**EditMode 20/20 + PlayMode 3/3 全绿**。

## [0.0.3.1] - 2026-12-02
### 新增（长期记忆笔记系统 + CSV→二进制独立数值表模块）
- 建立三层粒度项目开发笔记系统 `docs/dev_notes/`（`daily/`、`weekly/`、`monthly/`），沉淀数值存储方案、适中难度死亡设计（Boss 重来/蛰伏 + 野外机甲高熵合金原地复活/回基地）与 `PowerXXX` 高性能 Shader 选型手册，并写入 `AGENTS.md` 规范。
- 在 `Assets/PowerXXX/PowerUtilities/AICode/CsvBinaryTable/` 实现零外部依赖的独立 **CSV（Excel UTF-8 BOM 友好）→ 二进制 `.bytes` 数据表模块**（Runtime + Editor 批量转表器 + 5 项 EditMode 单测），全量 EditMode 16/16 零警告通过。
- 新增《废土中的正义》首张 Excel 友好数值样表 `Assets/FeiTuGameWorld/DataTables/Csv/EnemyCombatTable.csv`。

## [0.0.3.0] - 2026-12-02
### 里程碑完成（阶段 2：最小可玩轻魂类战斗闭环 + 03 号掩体安全点重生）
- 新增独立战斗模块 `Assets/FeiTuGameWorld/Scripts/Combat/`（`FeiTuGameWorld.Combat.asmdef`），零侵入兼容 `BoxSouls` 武器伤害碰撞与锁定系统。
- 实现统一伤害计算器 `CombatDamageCalculator`（规避上游 `BoxSouls.AttackDefenceTools.GetDamage` 中 `Min(0, ...)` 的历史笔误）。
- 实现轻魂类敌人 AI 与战斗编排器 `EnemyCombatOrchestrator`（`Idle / Patrol / Chase / AttackWindup / AttackActive / AttackRecovery / Staggered / Dead`）、纯逻辑状态决策器 `EnemyStateDecisionCalculator`、`EnemyCombatProfile` 配置资产与 `MaterialPropertyBlock` 视觉前摇提示（常态天启霓虹蓝、蓄力警示红、受击白闪）。
- 实现玩家受击保护与翻滚无敌帧桥接组件 `PlayerCombatResilienceController`，以及基于双精度逻辑坐标的 `ShelterCheckpoint`（03 号掩体安全点，按 `E` 休整回满）与 `PlayerRespawnOrchestrator`（支持跨多次原点漂移精准重生回掩体）。
- 升级 `FeiTuWorldBuilder`，在 5×5 大世界中自动布放 03 号掩体与 5 处天启初级抹杀者原型敌人。
- 实机测试验证通过：**EditMode 11/11 + PlayMode 2/2 全部绿灯通过**。

## [0.0.2.0] - 2026-12-02
### 里程碑完成（阶段 1：100×100 大场景流式加载 + 原点漂移闭环）
- 新增 `FeiTuGameWorld.WorldIntegration` 组合胶水层（`PlayerWorldIntegrationOrchestrator`、`FeiTuWorldBuilder`），零侵入接入 `BoxSouls` `Player1`、Cinemachine 第三人称相机与 HUD，并实现开局区块未就绪时的重力稳定保护。
- 一键生成 5×5（25 块、500m×500m）URP 灰盒区块场景（`Assets/FeiTuGameWorld/Scenes/WorldChunks/`）、注册 Addressables `WorldChunks` 分组与 `WorldChunkCatalog`，并构建可运行常驻引导场景 `PersistentWorld.unity`。
- 修复 `AddressableChunkSceneLoader` 卸载句柄 `autoReleaseHandle` 生命周期问题，确保 Addressables `1.22.3` 卸载零异常。
- 新增 PlayMode 端到端集成测试（`WorldStreamingPlayModeTests`），Unity `2022.3.62f2` 实机验证 **EditMode 6/6 + PlayMode 1/1 零警告全绿通过**。

## [0.0.1.1] - 2026-12-01
### 新增（阶段 1：FTGameWorld 独立大世界模块原型代码）
- 新建零业务耦合的独立大世界模块 `Assets/FTGameWorld/`（为后续拆为独立 Git 子模块做好结构准备）。
- 实现双精度逻辑坐标与区块整数坐标换算（`WorldChunkCoordinate`、`LogicalWorldPosition`、`WorldCoordinateConverter`）。
- 实现原生整格原点漂移编排器（`FloatingOriginOrchestrator`）及 `Rigidbody`、`Cinemachine`、`ParticleSystem` 适配器，并内置 25m 滞回缓冲杜绝边界来回抖动。
- 实现 Addressables + SceneManager 双通道流式加载编排器（`WorldStreamingOrchestrator`）、滞回规划器（`ChunkLoadPlanCalculator`）、区块根坐标同步器（`ChunkRootPositionSynchronizer`）与兼容新输入系统的 F3 调试面板（`WorldStreamingDebugOverlay`）。
- 新增编辑器一键生成器 `WorldChunkGeneratorWindow`（生成 N×N 100×100 URP 灰盒区块、自动登记 `WorldChunkCatalog` 与 Addressables、生成 `PersistentWorld.unity`）及 6 个 NUnit EditMode 单元测试。

## [0.0.1.0] - 2026-12-01
### 完成（阶段 0：工程重组与底座搭建）
- 初始化 `FeiTuGameWorld` 主仓库 Git 结构，绑定远程 `https://github.com/redcool/FeiTuGameWorldPrj.git`，配置 Unity `.gitignore`。
- 建立 `tmp/`、`.trash/`、`docs/`、`VERSION`、`AGENTS.md` 工程治理底座。
- 建立游戏本体目录 `Assets/FeiTuGameWorld/`。
- 接入 `Assets/PowerXXX` 与 `Assets/BoxSouls` 两个 Git 子模块，并将 `PowerXXX` 内部 20 个子模块更新至远程最新版（`PowerUtilities v2.0.24.33`、`PowerShaderLib v0.0.9.5`）。
- 备份 `Packages/manifest.json` 至 `tmp/`，安装 `com.unity.addressables`（`1.21.21`）与 `com.simplemcpbridge`。
- 建立异步协作板 `docs/TODO_资源与需求清单.md` 与阶段 1 设计文档 `docs/阶段1_大场景流式加载与原点漂移架构设计.md`。
