# FeiTuGameWorld 本体资源与代码目录

本目录归属主仓库 `FeiTuGameWorldPrj`，按功能模块组织：
- `Scripts/`：核心 C# 模块（`WorldStreaming/`、`Combat/`、`Enemies/` 等，各模块配独立 `.asmdef`）
- `Data/`：ScriptableObject 配置资产（世界区块清单、敌人配置、武器配置等）
- `Scenes/`：常驻主场景与 `WorldChunks/`（100×100 分块场景）
- `Prefabs/`：游戏预制体
- `ExternalArt/`：（已 gitignore）本地导入的商业授权或大体积外部美术包
