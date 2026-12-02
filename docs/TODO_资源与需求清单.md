# 异步协作板：资源与需求清单（TODO）

> **使用方式**：需要人类抽空处理、拍板或导入资源的事项统一登记在这里。  
> Agent 不会因为等待这些事项而停工——凡是能用灰盒/占位推进的系统开发，Agent 会先继续做；你处理完某一项后，直接在对应条目打 `[x]` 或在对话里告知即可。

---

## 一、待确认决策（非阻塞，Agent 先按推荐方案搭骨架）

### [ ] D-01：MVP 阶段的美术风格路线
- **背景**：在 `F:\Assets\Assets\Synty Studios` 发现了极其完整的 **Synty Polygon 系列**，风格统一、性能极轻，非常适合 100×100 大世界流式加载。
- **Agent 推荐方案**：**MVP 阶段统一采用 Synty Polygon 风格化低模路线**。
  - 理由：一套风格通吃废土建筑、军事掩体、科幻研究所、角色、粒子特效与废土 HUD，不会出现写实模型和低模混搭违和感；而且 URP 兼容性好、帧率高，开发速度快 5 倍。
- **需要你确认**：同意 MVP 先走 Synty Polygon 统一风格，还是希望混用写实科幻资源（如 `Sci-Fi Facility Sector 43`）？

### [ ] D-02：首批推荐导入本地的资源包清单（不入公开 Git 仓库）
> **安全提醒**：Synty 等商业授权资源导入后建议统一归档到 `Assets/FeiTuGameWorld/ExternalArt/`（已在 `.gitignore` 中忽略，**不会推送到公开 GitHub**）。

| 优先级 | 用途（对应《废土中的正义》） | 本地路径（`F:\Assets`） | 说明 |
|---|---|---|---|
| **P0（阶段 1 灰盒即可开始）** | 100×100 大世界灰盒地形/障碍/测试块 | `F:\Assets\Assets\Synty Studios\Polygon\POLYGON - Prototype Pack v1.1.unitypackage` | 带刻度网格的白模件，验证 100×100 区块接缝与原点漂移最直观 |
| **P1（阶段 3 废土切片）** | 青岩镇废墟、荒原公路、废车、求生者 | `F:\Assets\Assets\Synty Studios\Polygon\POLYGON - APOCALYPSE PACK.unitypackage` | 废土核心视觉锚点 |
| **P1（阶段 3 废土切片）** | 废土风格血条/精力条/UI 面板 | `F:\Assets\Assets\Synty Studios\ui\INTERFACE - Apocalypse HUD - UI v1.0.1.unitypackage` | 直接替换现有原型 HUD |
| **P2（阶段 3 掩体/禁区）** | 旧军事禁区、03 号掩体、路障工事 | `F:\Assets\Assets\Synty Studios\Polygon\POLYGON - Military Pack v1.01.unitypackage` | 对应小说 1–4 章掩体与禁区 |
| **P2（阶段 3–4 机械与 719）** | 719 研究所、天启机械视觉、传送点 | `F:\Assets\Assets\Synty Studios\Polygon\POLYGON - Sci-Fi City Pack v1.18.unitypackage` | 可作科幻废墟与量子传送点 |
| **P2（特效与性能）** | 打击火花/辐射尘/爆炸粒子 + 自动 LOD | `POLYGON - Particle FX v1.0.unitypackage`、`Poly Few Mesh Simplifier and Auto LOD Generator 5.7.unitypackage` | 阶段 2–3 提质与大世界性能优化 |

### [ ] D-03：主角与首个敌人的 MVP 选型（阶段 2 前拍板即可）
- **Agent 推荐方案**：
  - **主角**：阶段 1–2 先沿用 `boxMan` 跑通大世界与战斗闭环；阶段 3 换为 Synty Apocalypse 求生者（少年林川 + 标志性红披风色块）。
  - **首个敌人**：先做 **人形近战天启侦察机/初期抹杀者**（能直接复用 `BoxSouls` 现有 Humanoid 骨骼与动画，开发最快）；第二个敌人再做 **钢牙猎犬**（用 `AIGenAnimPrj` 通用权重生成四足动作）。

### [ ] D-04：外层文件夹重命名与首次推送 GitHub
- **现状**：主仓库已绑定远程 `https://github.com/redcool/FeiTuGameWorldPrj.git`。
- **Agent 推荐时机**：等我们跑通首次 Unity 编译并完成初始提交后，你再把 `D:\Works\BoxSouls` 重命名为 `D:\Works\FeiTuGameWorld`（或 `FeiTuGameWorldPrj`），并在新目录重新打开工作区与 Unity Hub。

---

## 二、关于 `H:\aiworks\openGamePrj\opengame` 的评估结论

- **定位**：OpenGame 是面向 HTML5 / Three.js 的 AI 小游戏工坊（非 Unity 引擎）。
- **对本项目的价值**：
  1. **可直接借用的部分**：其 `skills/` 目录里包含 3C 手感、动作打击感、QA 测试规范参考文档，做阶段 2 战斗调优时可作为设计检查表。
  2. **暂不接入的部分**：它的运行时模板与构建管线不接入本项目 Unity 工程，避免引入无关复杂度。
  3. **未来扩展**：后期如果要给《废土中的正义》做网页试玩小游戏/宣传页，可以复用它。

---

## 三、已完成项（归档）
- [x] `2026-12-02` 阶段 1 里程碑 `v0.0.2.0` 验收通过：`FTGameWorld` 独立大世界模块 + 5×5（500m×500m）灰盒大世界 + `Player1` 接入 + EditMode(6/6) & PlayMode(1/1) 全绿。
- [x] `2026-12-01` 确认统一项目命名 `FeiTuGameWorld`、远程仓库 `FeiTuGameWorldPrj.git`。
- [x] `2026-12-01` 将 `Assets/BoxSouls/BoxSoulsArts` 移至 `Assets/BoxSoulsArts`，保持 `BoxSouls` 子模块干净。
- [x] `2026-12-01` 安装 `com.unity.addressables`（1.21.21）与 `com.simplemcpbridge`。
