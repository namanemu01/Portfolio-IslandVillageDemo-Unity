# 制作进度 · 2026-12-26

**当前阶段**　预制作。A1/A2 灰盒有编辑器回归记录。下一次综合目标是 [第一间木屋](SLICE.md)。本轮在 work 分支，起点与远端 main 均为 5c43749，A2 游戏代码基线为 5045c41。接续时比较 git rev-parse HEAD 与 git ls-remote origin refs/heads/main。

## 证据和边界

- Unity 6000.3.28f1 LTS，内置渲染管线。用户使用 GitHub 网页 ZIP，电脑是 Y9000P（RTX 3060），手机为小米 17P（用户简称）。ZIP 没有 Git 历史，保留本地改动再核对同版本工程。
- 历史记录为 Unity 批处理 Play Mode 通过 A1 拖动、四向点选和复位、A2 最近人选、占用互斥、全忙拒单、绕石、断路释放、重派与第五次清树。首次启动 UnityEditor.Search 索引异常，延迟进入 Play 后未复现。模拟输入不证明手感。用户反馈玩法方向正确，模型质感不足。
- Tests/run_smoke.py 仅有模拟编辑器测试记录，真实 Unity 验证待做。当前云端无编辑器。本轮整理 [制作流程](PRODUCTION.md)、图 A 特征和验收计划，检查文档链接、镜头几何和样板收支，未改游戏代码。尚无持久化、正式样板或双平台实测结果。
- [GDD](PROJECT.md) 为现有设计依据。图 A 的文字分析见 [ART.md](ART.md)，附件未入库。视距已选 D，具体缩放界限待测。

## 下一次工作

1. 电脑端按 [执行清单首项](TODO.md) 在隔离副本跑 `python Tests/run_smoke.py` 或 [原始命令](README.md)。记录基线日志及镜头对照，拆开测试对物体命名和私有字段的依赖。原场景 T9 第五次后应共 21 木材，终项 PASS fifth cut。
2. 手机端可看同机位三张对照和近景操作，评估近中远景下的可读性。尚无截图时只做准备，不虚构实测或重复追问。A0 分平台导出与真机风险同步跟进。
3. 沿用 C 模式。学习停在 CampGrid.Route 与树的配置、实例、表现区别，尚未确认掌握。下一课用第四次和第五次解释结算重放。

新对话启动语：请按 AGENTS.md 和 project-handoff 核对仓库，沿用 C 模式，从 TODO 当前优先项继续。按 PRODUCTION.md 验收，区分历史结果、本次实测和未测项。
- A2 测试已改用 Wood、TargetOf、PickPoint 等查询。测试临时改名后仍经 Pointer 和射线选树。新增 CampViews 编辑器菜单与 Unity 内置 imageconversion 模块。下一步在电脑对照 7faa9b2 和新版回归，执行 README 构图拍摄。云端找不到 Unity，只有语法检查，尚未得到新日志和截图。
