# 制作进度 · 两端共用

**当前阶段**　预制作实操。共同目标是 [第一间木屋](SLICE.md)。优先复核 A2，再按 [执行清单](TODO.md) 启动 A3.1。

## 证据和边界

- Unity 6000.3.28f1 LTS，内置渲染管线。用户使用 GitHub 网页 ZIP，电脑是 Y9000P（RTX 3060），手机为小米 17P（用户简称）。ZIP 没有 Git 历史，保留本地改动再核对同版本工程。
- 历史记录为 Unity 批处理 Play Mode 通过 A1 拖动、四向点选和复位、A2 最近人选、占用互斥、全忙拒单、绕石、断路释放、重派与第五次清树。首次启动 UnityEditor.Search 索引异常，延迟进入 Play 后未复现。模拟输入不证明手感。用户反馈玩法方向正确，模型质感不足。
- Tests/run_smoke.py 仅有模拟编辑器测试记录，真实 Unity 验证待做。当前云端无编辑器。本轮整理 [制作流程](PRODUCTION.md)、图 A 特征和验收计划，检查文档链接、镜头几何和样板收支，未改游戏代码。尚无持久化、正式样板或双平台实测结果。
- [GDD](PROJECT.md) 为现有设计依据。图 A 的文字分析见 [ART.md](ART.md)，附件未入库。视距已选 D，具体缩放界限待测。

## 两端交接 · 手机端交出，电脑端接手 A2

- 手机端已完成。对照 7faa9b2 与 7abdada 的改动范围，静态核对 Camp.Harvest 与 Tests/CampSmoke.cs。前两棵合计 6，T9 断路释放任务后仍为 6，重新派工四次共 18，第五次共 21 并清树。以上是预期，当前脚本未单独断言 18。运行 python3 Tests/run_smoke.py 退出码 2，缺少 Unity 6000.3.28f1，未进入编辑器。
- 电脑端待做。按 README 在隔离副本对照 7faa9b2 与当前工程（Unity 代码基线 7abdada）。测试已改用只读查询，勿重复改造。记录版本、场景、退出码、日志及 PASS fifth cut，执行 CampViews 四向三视距取样。基线失败先定位。未验证前保留 TODO 未勾选项。
- 手机端 A3.1 准备完成。见 SLICE.md 末节。Python 参考模型校验 31 行，另注入 4 个错误预期均被识别。未执行 C# 或真实存档。电脑端仍先复核 A2，待通过后将同一数据用于 C# 回归。手机端待截图审视距，未改 Assets 和 Tests。
- 第 17 题已结束。树型、比例、伐木与木屋表现见 ART.md，尚未制成正式模型。Prototypes/completion.html 单栋小样有 Chromium 模拟触控记录，未验证真机、Unity 和多栋存档。两张概念图在 ArtReferences。

## 手机端并行准备
已整理 [T7 选材单](ArtReferences/T7.md)，统一树高约为成人两倍。尚无正式模型、采购或 Unity 验收。电脑端第一步是在能访问已激活 Unity 的环境核对版本，按 README 运行 python Tests/run_smoke.py。成功后在编辑器使用 Island/Capture Camp Views。无法访问本机时先指出缺少的环境，不把网页版对话视为本机编辑器。
- [T7 分色样件与四向图](ArtReferences/T7Study/README.md) 已用 Blender 4.3.2 生成，FBX 回读 6436 三角面。手机端待评审，未入 Assets、未测 Unity。电脑端仍先复核 A2。
- 手机端已确认首版 A。电脑端先跑原 A2 四向基线，再单独关闭玩家旋转入口，保留编辑器诊断。调整输入与测试后按 SLICE.md 验收固定镜头。当前 Unity 仍可旋转。
- 手机端 [第二版样树](ArtReferences/T7v2/README.md) 完成 Blender 固定角度对照，4704 三角面，共享图集。未进入 Unity，仍待电脑端 A2 验证和后续试摆。
- 手机端已评审[两版对照](ArtReferences/T7v3/compare.png)，暂用左侧第二版。电脑端完成 A2 回归后，在隔离副本试摆 [T7v2/T7.fbx](ArtReferences/T7v2/T7.fbx)，核对 canopy.png。第三版仅作对照。未修改 Unity 工程。
- 手机端 [林间小路地面样板](ArtReferences/Ground01/README.md) 已用 T7v2 做近景和经营视距 Blender 渲染，中心树试根部过渡，外围实例用于观察重复感。未进 Unity。电脑端 A2 待办不变。
- 手机端 [木屋分色试摆](ArtReferences/Hut01/README.md) 在 Blender 使用第一版地面和第二版树，GLB 分五组，未接入 Unity。电脑端仍先复核 A2。
- 手机端 [第二版木屋](ArtReferences/Hut02/README.md) 完成 Blender 试摆与五组 GLB 回读。门口隐藏规则已记录，未实现。电脑端仍先跑 A2，暂不批量铺高细节模型。
- 手机端 [首位游客](ArtReferences/Visitor01/README.md) 完成静态 GLB 回读与 Blender 门前试摆。待评审经营视距比例和工具辨识度。未做绑定和 Unity 实测，电脑端仍先复核 A2。
- Visitor01 仅用于比例和位置占位。候选图 pose-test.png 身形偏长，未定稿，项目助手未代传第三方平台。先比较侧脸、关节和绑定动作，再决定是否采用。电脑端 A2 顺序不变。
- 用户已用混元生成男游客，用户见到 5 次额度，已生成两次，刷新周期与是否为总额度均未确认，暂停额外生成。仅见截图，Aman.glb 71.82 MB、Aman.fbx 121.86 MB 原件未收到。先检查 GLB 与授权，再做减面和动作测试。
- 手机端完成 [在线施工预演](ArtReferences/Build01/README.md)。Blender 画面与字幕，非 Unity 实测。电脑端仍按 A2 基线任务接续，人物候选缺模型原件。
- 手机端新增 Windows CheckCamp.cmd，仅针对当前四向 A2。已静态核对 25 项标签和旧日志不足，未运行 Windows 或 Unity。电脑端首项见 README 顶部，记录结果再改镜头。
