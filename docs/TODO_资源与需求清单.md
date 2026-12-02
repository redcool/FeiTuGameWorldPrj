# 异步协作板：资源与需求清单（TODO）

> **使用方式**：需要人类抽空处理、拍板或导入资源的事项统一登记在这里。  
> Agent 不会因为等待这些事项而停工——凡是能用灰盒/占位推进的系统开发，Agent 会先继续做；你处理完某一项后，直接在对应条目打 `[x]` 或在对话里告知即可。

---

## 一、已确认决策与本地资源导入队列（按需分批导入 `Assets/FeiTuGameWorld/ExternalArt/`）

> **安全提醒**：Synty 等商业授权资源导入后统一归档到 `Assets/FeiTuGameWorld/ExternalArt/`（已在 `.gitignore` 中忽略，**绝不推送到公开 GitHub**）；未来大体积自制资源包通过 **GitHub Releases 附件**分发。

### [x] D-01：MVP 阶段的美术风格路线（已定稿）
- **决策**：MVP 阶段统一采用 **Synty Polygon 风格化低模路线**（简洁优美、风格统一、URP 性能高）。

### [x] D-02：首批推荐导入本地的资源包清单（已授权 Agent 管理）

| 优先级 | 用途（对应《废土中的正义》） | 本地路径（`F:\Assets`） | 状态 |
|---|---|---|---|
| **P0（阶段 3 首包）** | 青岩镇废墟、荒原公路、废车、求生者角色 | `F:\Assets\Assets\Synty Studios\Polygon\POLYGON - APOCALYPSE PACK.unitypackage` | 已本地导入 `ExternalArt/`（gitignore） |
| **P0（阶段 3 首包）** | 废土风格血条/精力条/UI 面板 | `F:\Assets\Assets\Synty Studios\ui\INTERFACE - Apocalypse HUD - UI v1.0.1.unitypackage` | 已本地导入 `ExternalArt/`（gitignore，阶段 4 替换 UI） |
| **P1（阶段 3 掩体/禁区）** | 旧军事禁区、03 号掩体、路障工事 | `F:\Assets\Assets\Synty Studios\Polygon\POLYGON - Military Pack v1.01.unitypackage` | 已本地导入 `ExternalArt/`（gitignore） |
| **P1（阶段 3 研究所）** | 719 研究所、天启机械视觉、量子传送点 | `F:\Assets\Assets\Synty Studios\Polygon\POLYGON - Sci-Fi City Pack v1.18.unitypackage` | 待阶段 3 导入 |
| **P2（特效与优化）** | 粒子特效 + 自动 LOD + 白模扩充 | `POLYGON - Particle FX v1.0.unitypackage`、`Poly Few Mesh Simplifier and Auto LOD Generator 5.7.unitypackage` | 待按需导入 |

### [x] D-03：主角与首个敌人的 MVP 选型（已定稿）
- **决策**：阶段 2 先用现有灰盒/骨骼跑通完整战斗闭环；阶段 3 从 Synty Polygon 导入已绑定 Humanoid 角色（搭配 Mixamo / `BoxSoulsArts` 动作）替换 `boxMan` 与首个敌人。

### [x] D-04：提交与推送策略（已定稿）
- **决策**：Git 提交与推送由 Agent 按版本号规则（`x.y.z.w`）统一维护，外层文件夹重命名可择机由人类在本地执行。

---

## 二、关于 `H:\aiworks\openGamePrj\opengame` 的评估结论

- **定位**：OpenGame 是面向 HTML5 / Three.js 的 AI 小游戏工坊（非 Unity 引擎）。
- **对本项目的价值**：
  1. **可直接借用的部分**：其 `skills/` 目录里包含 3C 手感、动作打击感、QA 测试规范参考文档，做阶段 2 战斗调优时可作为设计检查表。
  2. **暂不接入的部分**：它的运行时模板与构建管线不接入本项目 Unity 工程，避免引入无关复杂度。
  3. **未来扩展**：后期如果要给《废土中的正义》做网页试玩小游戏/宣传页，可以复用它。

---

## 三、已完成项与上游备忘（归档）
- [x] `2026-12-02` 阶段 2 里程碑 `v0.0.3.0` 验收通过：轻魂类战斗闭环（天启初级抹杀者 AI + 红光前摇 + 翻滚无敌帧 + 03 号掩体按 E 休整 + 跨原点漂移重生），EditMode(11/11) & PlayMode(2/2) 全绿。
- [x] `2026-12-02` 阶段 1 里程碑 `v0.0.2.0` 验收通过：`FTGameWorld` 独立大世界模块 + 5×5（500m×500m）灰盒大世界 + `Player1` 接入 + EditMode(6/6) & PlayMode(1/1) 全绿。
- [ ] **上游 `BoxSouls` 顺手修补备忘**（不阻塞本项目，已在本项目战斗层绕开）：`Assets/BoxSouls/Scripts/Data/Stats/AttackDefenceTools.cs` 第 15 行 `Min(0, a.attack - b.defence)` 应为 `Max(0, ...)`；`PlayerCamera.cs` 第 81 行 `Time.time * 2` 应为 `Time.deltaTime * 2`；`PlayerWeaponControl.cs` 第 54 行 `rightSocket` 在左手分支也会被覆盖。
- [x] `2026-12-01` 确认统一项目命名 `FeiTuGameWorld`、远程仓库 `FeiTuGameWorldPrj.git`。
- [x] `2026-12-01` 将 `Assets/BoxSouls/BoxSoulsArts` 移至 `Assets/BoxSoulsArts`，保持 `BoxSouls` 子模块干净。
- [x] `2026-12-01` 安装 `com.unity.addressables`（1.21.21）与 `com.simplemcpbridge`。
