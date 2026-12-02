# FTGameWorld

独立、零业务耦合的 Unity 大世界管理模块，设计为可作为 Git 子模块直接复用到不同品类的游戏项目中（动作、RPG、俯视角射击等）。

## 核心能力
- **100×100 网格流式加载**：基于 Addressables（附带原生 SceneManager 回退）的九宫格异步叠加加载与滞回卸载。
- **原生原点漂移（Floating Origin）**：按区块整格步长平移世界原点，避免远距离浮点误差；内置 `Rigidbody`、`Cinemachine`、`ParticleSystem` 适配器。
- **编辑器生产力工具**：菜单 `FTGameWorld/World Streaming/Chunk Generator Window`，一键生成 N×N 灰盒测试区块、自动注册 Addressables 与 `WorldChunkCatalog`。
- **单元测试**：`Tests/Editor/` 覆盖双坐标换算、原点漂移零漂移验证与滞回加载规划算法。

## 目录结构
- `Runtime/Coordinates/`：双精度逻辑坐标与区块坐标换算
- `Runtime/Data/`：`WorldStreamingSettings`、`WorldChunkCatalog` 配置资产
- `Runtime/FloatingOrigin/`：`FloatingOriginOrchestrator` 与各系统适配器
- `Runtime/Streaming/`：`WorldStreamingOrchestrator`、加载规划器与场景加载器
- `Runtime/Diagnostics/`：结构化日志与实时调试面板（F3 开关）
- `Editor/`：灰盒区块生成器与常驻世界场景脚手架
- `Tests/Editor/`：NUnit EditMode 单元测试
