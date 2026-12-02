# FeiTuGameWorld 长期项目开发笔记（三层粒度记忆系统）

本目录是 `FeiTuGameWorld` 的超长期记忆库，按时间粒度分为三层，方便后续按需快速回溯：

| 粒度 | 路径规则 | 用途 | 更新时机 |
|---|---|---|---|
| **日笔记（Daily）** | `docs/dev_notes/daily/YYYY-MM-DD.md` | 记录当日关键设计决策、排坑结论、产出清单、验证数据与版本号变化 | 每日开发推进或有重要共识时追加 |
| **周总结（Weekly）** | `docs/dev_notes/weekly/YYYY-Www.md` | 汇总本周达成的里程碑、架构演进、技术债清单与下周重点 | 每周末或完成重大阶段里程碑时更新 |
| **月总结（Monthly）** | `docs/dev_notes/monthly/YYYY-MM.md` | 沉淀月度级世界观/引擎/美术/玩法资产、关键指标与长期方向校准 | 每月末或跨大阶段节点时更新 |

## 查阅建议
- 想快速恢复项目全貌：先读最新一份 `monthly/` → 再读最新一份 `weekly/`。
- 想追查某项参数、Shader 或 Bug 为什么这样改：按日期查 `daily/`。
