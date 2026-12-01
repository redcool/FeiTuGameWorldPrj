# Changelog

版本号规则：`x.y.z.w`
- `x`：世代版本（人工决定）
- `y`：大版本（人工决定）
- `z`：大功能版本（版本承诺的功能清单全部完成并验证后才升级）
- `w`：小版本（修正、细项新增与日常迭代）

## [0.0.1.0] - 2026-12-01
### 完成（阶段 0：工程重组与底座搭建）
- 初始化 `FeiTuGameWorld` 主仓库 Git 结构，绑定远程 `https://github.com/redcool/FeiTuGameWorldPrj.git`，配置 Unity `.gitignore`。
- 建立 `tmp/`、`.trash/`、`docs/`、`VERSION`、`AGENTS.md` 工程治理底座。
- 建立游戏本体目录 `Assets/FeiTuGameWorld/`。
- 接入 `Assets/PowerXXX` 与 `Assets/BoxSouls` 两个 Git 子模块，并将 `PowerXXX` 内部 20 个子模块更新至远程最新版（`PowerUtilities v2.0.24.33`、`PowerShaderLib v0.0.9.5`）。
- 备份 `Packages/manifest.json` 至 `tmp/`，安装 `com.unity.addressables`（`1.21.21`）与 `com.simplemcpbridge`。
- 建立异步协作板 `docs/TODO_资源与需求清单.md` 与阶段 1 设计文档 `docs/阶段1_大场景流式加载与原点漂移架构设计.md`。
