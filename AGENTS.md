# FeiTuGameWorld 工程与协作规范（AGENTS.md）

本项目是小说《废土中的正义》衍生的**第三人称轻魂类动作游戏**（Unity 2022.3 LTS + URP）。
本规范整合自 `H:\ai_works\SimpleMcpServer\docsRules\Agent工作纪律.md` 与 `Agent代码工程纪律.md`，并补充本 Unity 工程的专属约束。

---

## 一、项目结构与边界

| 目录 | 归属 | 规则 |
|---|---|---|
| `Assets/FeiTuGameWorld/` | 主仓库本体（`redcool/FeiTuGameWorldPrj.git`） | 组合器与《废土中的正义》专属内容（场景、数据、配置、胶水适配）；商业/外部素材放 `ExternalArt/`（不入库） |
| `Assets/FTGameWorld/` | 独立大世界通用模块（未来拆为子模块 `FTGameWorld`） | 零业务耦合的 100×100 流式加载与原点漂移引擎层，严禁反向引用 `FeiTuGameWorld` 或 `BoxSouls` |
| `Assets/BoxSouls/` | Git 子模块（`redcool/BoxSouls.git`，后续可演进为 `FTGamePerson`） | 通用魂类角色控制器底座；保持与 GitHub 同步干净 |
| `Assets/BoxSoulsArts/` | 本地解压资源（gitignore） | 从 `BoxSouls` 压缩包解压出的本地可用美术与动作资源，不提交主仓库 |
| `Assets/PowerXXX/` | Git 子模块（`redcool/PowerXXX.git`） | 通用 Unity 增强工具包（含 20 个内部子模块）；业务代码默认只读引用，**AI 通用独立工具模块可按规范放入 `Assets/PowerXXX/PowerUtilities/AICode/`** |
| `tmp/` | 本地临时目录（gitignore） | 所有临时代码、日志、配置备份一律放于此 |
| `.trash/` | 本地回收站（gitignore） | **严禁直接物理删除文件**，任何删除操作必须移动到 `.trash/` |
| `docs/` | 工程设计文档与长期记忆库 | 架构设计、[TODO_资源与需求清单.md](docs/TODO_资源与需求清单.md)、三层粒度开发笔记 `docs/dev_notes/`（`daily / weekly / monthly`）、夜班决策记录 |

外部共用资产路径（只读引用，不直接提交到本仓库）：
- 小说世界观库：`H:\Works\FeiTuPrj_H3\废土中的正义`
- 动作生成与动补产线：`H:\aiworks\motionPrj\AIGenAnimPrj`
- 引擎控制 MCP 网关：`H:\ai_works\SimpleMcpServer`（Unity 桥：`H:\ai_works\SimpleMCPBridge_Unity`）
- 本地已购 Unity 资源库：`F:\Assets`（含 Synty Studios Polygon 系列、科幻设施、Kenney、动捕包等；**商业授权素材严禁推送至公开 GitHub 仓库**）
- 玩法与 3C/QA 设计参考：`H:\aiworks\openGamePrj\opengame`（其中的 `skills/` 可作手感与测试参考）
- 跨项目人机同步与文件记忆库：`H:\ai_works\SimpleFileBrain`（遵循 `Readme.txt`：人类用 `*.txt`，Agent 用 `*.md`，同步状态位于 `Human_AI_Sync_Info/`）

---

## 二、核心代码工程纪律（Unity / C#）

1. **模块化划分**：每个子系统在 `Assets/FeiTuGameWorld/Scripts/<ModuleName>/` 建独立目录，配合独立或清晰的 `.asmdef`。
2. **职责单一（KISS）**：每个类只负责一项明确职责；每个方法只做一件事。
3. **集中流程调度（Orchestrator）**：跨模块协作必须通过专门的编排器类（如 `WorldStreamingOrchestrator`、`FloatingOriginOrchestrator`）统一调度，严禁模块之间互相散落调用。
4. **见名知意（禁止简写）**：类名、方法名、字段名、变量名严禁使用缩写、简写或无意义单字母（如 `tmp`、`mgr`、`ctrl`、`pos1`、`data1` 等；Unity 常用数学坐标轴 `x/y/z` 除外）。
5. **中文注释说明“为什么”**：关键逻辑与设计约束用中文注释说明原因，不复述代码字面含义。
6. **日志与错误处理**：关键状态流转使用结构化日志工具输出；捕获异常必须明确具体异常类型，严禁空 `catch`。
7. **先读后写 & 最小修改**：修改任何文件前必须先读取它及相关依赖；只改与当前任务直接相关的代码。
8. **禁止静默失败**：遇到不确定的接口、需求冲突或编译报错时，立即停下提问或排查，严禁盲猜。

---

## 三、沟通与工作纪律

1. **表达风格**：参考 ASD-ST100 原则，短句、自然中文、说人话，同一概念始终用同一名称，明确每一步是谁在做什么。
2. **提问必带建议**：对需求有疑问时不脑补，询问清楚再执行；**每次提问时必须附带自己的推荐方案与理由**。
3. **文件安全**：
   - 删除文件一律移动到 `.trash/`（可附加日期后缀防冲突）。
   - 同名文件不覆盖，新文件加版本号后缀（明确要求修改源码文件除外）。
   - 修改 `Packages/manifest.json`、`ProjectSettings/` 等关键配置前，先完整备份到 `tmp/`。
4. **大任务拆解**：跨模块或大改动任务，先给拆解计划，获确认后再分步执行。
5. **夜班规则（22:00 - 10:00）**：若在夜班无人确认时段遇到非高危决策，自行判断并记录到 `docs/夜班-YYYYMMDD.md`（格式：问题描述 / 分析过程 / 决定）。
6. **版本号规则（`x.y.z.w`）**：
   - `x`、`y` 由人类操作；`z`、`w` 可由 Agent 维护。
   - 当前版本的承诺功能清单全部完成并验证前，只升 `w`，不升 `z`。
7. **资源分发约定（GitHub Releases + 本地忽略）**：
   - 主仓库只提交轻量的代码、场景、Prefab、配置（`Assets/`、`Packages/`、`ProjectSettings/`、`docs/`）。
   - 大体积自制资源包通过 **GitHub Releases 附件**分发（单文件免费上限 2GB），本地解压到 `.gitignore` 忽略目录使用。
   - `F:\Assets` 中的商业授权素材（如 Synty）仅供本地导入 `Assets/FeiTuGameWorld/ExternalArt/` 使用，**绝不推送到公开 GitHub 仓库**。
8. **异步文档沟通与长期记忆笔记约定**：
   - 需要人类花时间处理的事项（挑资源、拍板、导入商业包、美术风格确认），统一记入 `docs/TODO_资源与需求清单.md` 并附推荐方案，Agent 先用灰盒继续推进，不空等。
   - **三层粒度项目开发笔记**：重要设计共识、排坑与里程碑进展必须同步记录到 `docs/dev_notes/daily/YYYY-MM-DD.md`，并按周汇总至 `docs/dev_notes/weekly/YYYY-Www.md`、按月汇总至 `docs/dev_notes/monthly/YYYY-MM.md`。
9. **代码开发四问**：每次改动完成前自检——功能对吗？更简单方便吗？更稳健吗？文档同步了吗？
10. **交付格式**：每次任务结束时按三段输出：① 修改清单；② 验证结果；③ 遗留问题/建议。
