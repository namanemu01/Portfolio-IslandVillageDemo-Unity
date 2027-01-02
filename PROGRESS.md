# 制作进度 · 两端共用

## 当前交接

2027-01-02 电脑端基于 26c60c8。B1 本轮只扩展回归及文档。Unity 6000.3.28f1 隔离 Windows 包 SaveProbe-d83b6b6e73424535957472958da81dd9 隐藏运行 29 阶段全过。指定测试起点，仅封闭第二名工人路线时搬迁被拒；恢复后 T9 任务 11 到达时间不变，T8 任务 12 多走 1332 ms。离线后重开再派两人，木材 9→15→21，再次启动仍 21，T8/T9 分别已采 4/2 次。两次共享冲突来自预期锁档注入。未重跑编辑器 45 项，未验真人输入，桌面包和个人档未动。下步做 B1 新建自由选址的施工存档兼容。

2027-01-02 电脑端基于 7d41907。B1 确认搬迁时在候选网格复查每个在途工人的下一格到目标的路线，防止门口可达却切断采集。Unity 6000.3.28f1 临时工程 CampCheck-23228-26104 通过 45 项，隐藏 Windows 包 SaveProbe-a515d54399664f6b9c18ce2af278286c 通过 25 阶段。搬回原址及重启通过。测试指定工人起点并临时封闭绕道，确认被拒；解除障碍后搬迁成功，T8 任务 10 保留，多走 4 格（1332 ms）。离线后两次重开木材均为 9（原 6），床位 3。两处共享冲突为预期锁档注入。未测双工人并行绕行、触屏或本人操作，桌面包未更新。下一步验证双工人及重开派工。

2027-01-02 电脑端基于 34c7982。B1 成屋长按拖动、旋转后可点 Confirm 免费搬迁，复检后保存成功才换占地、模型和门口。Unity 6000.3.28f1 临时副本 CampCheck-17402-20227 通过 45 项，SaveProbe-68d92f4cace148cc9e7eeca6345cab15 隐藏 Windows 包通过 21 阶段。模拟下一格被占拒绝，锁双槽写失败保留原址，解锁后重试保存；模拟输入确认 (-1,-3) 转 90°，重复确认无效，现场和两次重启检查模型、出入口与占地，床位 3、木石草 6/4/1。两次共享冲突为搬迁和建屋故障注入。本人存档、桌面包未动，未验真鼠标与触屏。下一步验证搬回和在途任务保护。

2027-01-02 电脑端基于 d058369。B1 未搬迁写 v2，旧档按原址零转向加载，搬迁写 v3，保持原合同。临时工程首轮测试字符串编译错误已修，Unity 6000.3.28f1 CampCheck-232-29906 原 45 项通过，另验旧 JSON、非法朝向回退、四向读写。SaveProbe-6e4a7c324ac9476db47035cd8da95df7 隐藏 Windows 包 21 阶段通过，测试注入 (-1,-3) 转 90°，两次重启验证旧地释放、新占地、模型、门口 (-2,-2)、资源与床位。未操作本人存档，桌面包未换。尚未开放玩家确认搬迁，下一步做确认复检与失败回退。

2027-01-02 电脑端基于 24a7fc7。试摆拖出窗口期间忽略窗口外坐标，按住返回继续，外部松开取消。CampCheck-26626-20537 原 45 项通过，SaveProbe-dc509560c600448e82a543ac27f2eb4e 隐藏包 18 阶段通过。模拟 8 朝向 × 3 缩放各往返一格，镜头不动，无格子漂移；越界松开后重新长按恢复原址。未验系统鼠标捕获与触屏，桌面仍 5c18e61。下一步设计位置朝向存档兼容测试。

2027-01-02 电脑端 5c18e61。B1 长按阈值暂设 0.45 秒。[试摆实拍](Tests/Evidence/Hut02/preview-gesture.png)。CampCheck-20803-25408 45 项与 SaveProbe-2b883d652c30443080cbd484de213e43 18 阶段通过，模拟长按、拖动、旋转、取消。桌面小岛开发/B1搬迁预览_5c18e61 143 文件哈希核对，沿用 A4 存档，未启动交付包。未测实体输入、触屏。见后续越界回归。

2027-01-02 电脑端基于 9f20064。B1 [三态预览实拍](Tests/Evidence/Hut02/README.md)。初测 SaveProbe-b8d2668dbac84feca57556259766f3ca 发现草席重叠，修复后 SaveProbe-13f91b1027ff4b5a896bdff9e21e6cdc Windows 可见包 18 阶段通过。两次读档各 324 组，可放从 44 降至 18，原路径仍 4 步。测试脚本调用，桌面包未换。见后续手势记录。

2027-01-02 电脑端基于 8763613。CampGrid 分离资源阻挡与已建住宅，CanStand 合并判断，PreviewHutMove 只在副本替换原址。Unity 6000.3.28f1 CampCheck-8939-3136 原 45 项和 B1 规则通过。SaveProbe-6b4f74e136c746ba810e86282fcbaad5 隐藏包 17 阶段通过。两次重启各测 324 组，其中 44 组可放，每次核对全部 81 格、木屋变换与首位居民到 T8 的 4 步路线均未改动。主动锁档异常为预期。未测行进中居民与提交搬迁，未开放玩家操作。见后续预览。

2027-01-02 电脑端基于 e0f250e。Camp.PlaceHut02 由门前格推导朝向和模型原点。Unity 6000.3.28f1 CampCheck-3042-22938 验证 [四向实际顶点](Tests/Evidence/Hut02/README.md) 与原址姿态，12 例预检、324 组坐标、9 例偏门及原 45 项通过。仍未开放玩家选址。见占地分离。

2027-01-02 电脑端基于 5434997。Camp.HutPlan.Candidate 按占地最小格定位，沿 Unity 正 Y 每次转 90°，返回新占地与门前格，不改配置。Unity 6000.3.28f1 CampCheck-29889-269 通过原 45 项与 12 条摆放规则。空网格 81 个原点 × 4 朝向，168 组允许、28 组门出界、128 组屋身出界，均符合预期。另测 5×2 偏门正反旋转 9 例。未接入玩家操作或存档。见四向模型记录。

2027-01-02 电脑端 B1 独立规则，基于 26c5749。CheckCamp.cmd 临时 Unity 6000.3.28f1 日志 CampCheck-24027-7232，12 条 B1 OK 及原 45 项通过。Tests/CampSmoke.cs 的 PlacementCases 构造 x=1 的屏障，封唯一通路拒绝，开放 (1,-4) 后允许绕路。还覆盖空地、重叠、门堵与换朝向、搬迁复用自身占地、越界、错误索引和放弃预览不改原图。CampGrid.PreviewPlacement 要求只含地形障碍的底图，单独传住宅列表。暂沿用每道门至少一名居民可达，未要求全员互通。未接入场景、拖动或存档。后续见四向坐标。

2027-01-02 [联合评审底稿](Tests/Evidence/A4Hud/review.md)。电脑端从 0ddf744 构建，A4Build-84ae144e3cbd4be19e335410dd0ee067 成功，桌面小岛开发/A4联合评审_0ddf744 逐文件核验 143 项，未启动玩家包。17 阶段为上一轮同源码测试结果。下一步独立测试 B1 入口与搬迁预检，保留 A4 场景。

2027-01-02 电脑端基于 207dd82。庆祝粒子改从床位标签两侧发射。SaveProbe-d33ccb6b961c464e90d99c94ed07d9de 可见包 17 阶段通过，90 组位置及两帧截图见 [对照](Tests/Evidence/A4Hud/README.md)。桌面版未更新，下一步整理 A4 样板联合评审证据及缺口。

2027-01-02 电脑端基于 aa2eee4 复核构图。SaveProbe-ac7e8b577a344db38e67d5193eebe065 可见包 17 阶段通过。默认视角屋顶未出屏，近景才复现上一张图的裁切。保留正式镜头，详见 [对照](Tests/Evidence/A4Hud/README.md)。

2027-01-02 电脑端基于 642ca4a 添加在线采集短敲击试音。SaveProbe-e7bcd7c6b59648258d7f7ab00982afc8 隐藏 Windows 包 15 阶段通过。four 首次静音无音源，木材到 9、12 时各追加同帧 8 次播放请求，单音源输出峰值均 0.06462，0.35 秒后停止。锁档异常为预期。桌面包未换。基于 9b0aa3b，SaveProbe-2bf2d08010354b5ca8d0746d7f8f917a 可见 Windows 包 17 阶段通过，采集和建屋同帧结算、重启不重播。见 [实拍](Tests/Evidence/A4Hud/README.md)。未验主观听感或手机。

2027-01-01 电脑端 68dd9ab 目标提示。SaveProbe-b0e5ee0263aa4cf0841c9d8fdc9cc2cc 可见包 15 阶段通过，见 [实拍](Tests/Evidence/A4Hud/README.md)。桌面小岛开发/A4目标提示_68dd9ab 的 143 文件哈希通过，交付包未启动。基于 e42a073 增加在线采集库存差值提示，拒绝原因单列。CampCheck-21625-16239 通过 45 项，SaveProbe-674ddabec7034ee085a1b6dc0bb5e7ad 通过 15 阶段，见静音实拍。桌面版本未换。基于 0bc270e，SaveProbe-d6c0731056e648b094d2de65ad2a2063 通过 15 阶段，采石除草合并提示与拒绝同屏，下一笔只显示新增石头，2.25 秒后均为空。见 1 月 2 日记录。

2027-01-01 电脑端 50766c1。手机端碎石标准已快进到 20bc223。225° 树挡石已复现并修复，CampCheck-17646-27787 日志 45 个 PASS。同点重复点击切换资源为原型方案。SaveProbe-15ffd0544ce74c74bdc275ca64130aff 隐藏独立包 14 阶段通过，详见 [回归记录](Tests/Evidence/A4Hud/README.md)。桌面小岛开发/A4资源切换_50766c1 的 143 个文件哈希一致，未启动交付包。后续见目标提示。

2027-01-01 电脑端 54e7d59。中键左右拖动环绕，半屏 90° 为试调值。Unity 6000.3.28f1 临时副本 CampCheck-10001-31592 通过 45 项，含四向选树与斧头定位。A4Build-defc1d81de094b888da48700ed311495 构建成功。未实测物理中键与旋转手感。用户随后认可环绕效果。基于 6c0346e 修复完工标记遮挡，SaveProbe-cbfbdbf6a395457a9ebe8f4fef495371 独立包 12 阶段与 24 个视角通过，详见 [实拍](Tests/Evidence/A4Hud/README.md)。桌面 54e7d59 未替换。基于 474a83f，SaveProbe-843fdd89e69b4099b8c347435e8ffb60 隐藏独立包 12 阶段通过。右侧半裁切、移出及恢复点击通过。开工阶段主动锁档的 IOException 属预期，重试成功。基于 5ddaa92，SaveProbe-085eb7ed2b9d430f9110cb95fc0e9308 隐藏 Windows 包 14 阶段通过，默认和边缘两档各确认一次、重启不重播。见上方遮挡回归。

电脑端 A4 e4d2245 从 git archive 生成无测试脚本的 Windows 64 位试玩包。桌面小岛开发/A4试玩_e4d2245/IslandVillage.exe，143 文件复制核对一致，运行程序集检查通过。Logs/A4Build-497f7ce03cae4162ae76680c3117a598 构建成功。原副本隐藏启动日志未见异常，超时后主动结束，未验正常退出及玩家手感。本人已反馈检验通过。

电脑端基线 feef5f3。A4 [新路面](Tests/Evidence/CampArt/path.png) 绕 S1 接木屋入口，仍用原导航。Unity 6000.3.28f1 CampCheck-20620-15884.log 45 项通过，SaveProbe-d7e6f5ea73b24524bf7c635fea43c606 隐藏 Windows 包 12 次启动含 HUD 模拟输入通过。未测手机和新提示像素。下一步准备可交付试玩包与验收说明。

A4 电脑端基线 2626978。[营地实拍](Tests/Evidence/CampArt/README.md)。正式运行时接入 T7v2、Ground01、柔和阴影、屋顶提示深色底。T8 暂高 1.55，保留原格子。Unity 6000.3.28f1 CampCheck-18880-21383.log 45 项通过，HudView 默认标记和庆祝文字 y=42，点击有效。相机图不含 HUD，新提示像素、真机与新版独立包未验。下步处理路纹穿石和门口衔接。

电脑端基线 4edebd8，用户选 A。本次可见窗口验证已完成，恢复开发。[三张实拍](Tests/Evidence/A4Hud/README.md)。SaveProbe-86902a96c5f6415bbe82faa16a0ffcaa 十二次启动通过，未验物理输入与听感。下一步处理过亮、屋顶提示对比与入口遮挡。

电脑端 016976c 后，编辑器批处理截图黑帧，另一次内部渲染尝试导致隔离编辑器崩溃，已移除该调用。Tests/HudView.cs 仅在临时副本模拟离线完工和点击，640×480 默认机位标记与庆祝文字上沿均为 42，避开 38 像素库存栏，测试退出 0。未验证实际像素。下一步待本人同意短时显示测试窗口，或选择暂缓。

电脑端 07e985c 后，Tests/run_save_probe.ps1 -Hud 独立包 12 次启动通过。SaveProbe-efc41943893b445084e7b636d4a9117a/11-hud.log 第30行，模拟 Pointer 双击标记仅触发一次，庆祝中拖动及派工成功，Unity 混音输出峰值 0.08338366，重启无重播。隐藏窗口多种截屏均黑帧，不作视觉证据。未验证听感、物理输入、画面。下步改用编辑器 Game 视图取证。

电脑端基线 0627b3c，A4 在线完工保存后触发庆祝，离线待点标记与床位分开。补入 Unity 内置音频模块解决首次编译错误。Unity 6000.3.28f1 CampCheck-22300-17474.log 45 项及在线一次触发通过。SaveProbe-d9df5129f3d84278bf248c2820e1057f Windows 12 次启动通过，两次未点重启保留标记，方法连调只触发一次，重启无重播，仍为 3 床。批处理跳过声音，未验听感、HUD 画面和真实点击。下一步带 HUD 的可视验证。

电脑端基线 e9c361e，Hut02 D 版 0.48 已接正式运行时。[五阶段截图](Tests/Evidence/Build01/README.md)。Unity 6000.3.28f1 CampCheck-17565-29852.log 五阶段可见性及 45 项通过。SaveProbe-fa1e2f6ea2604616b69b56dfc69e29f5 十次启动通过，第二阶段退出，两次重启均第五阶段、3 床、3 木。未验真机。下一步在线反馈与离线待领取提示（床位已自动生效）。

A4 电脑端基线 655ca86。FirstHut 暂用 10 秒，旧施工配方缺失时长也取 10 秒。Camp.Advance 以开工时间计算进度并保存完工标志。Unity 6000.3.28f1 CampCheck-16239-24143.log 在线完工及 45 项通过。SaveProbe-368eedb747a94b88aaedc3f7ff265047 独立包十次启动通过，施工 2 床，退出等待后连续两次读取 3 床、3 木。未接五阶段模型与完工反馈。

A4 电脑端 c270bd5 后实现开工。CampInput → StartHut → TrySpendWood → ReserveHut → Commit。Schema 2 保存开工时间和已付配方，读档只恢复占地。首次双击测试发现 R2 停在 (2,3) 阻挡，改为开工前预留周边空格并即时让位。Unity 6000.3.28f1 CampCheck-12762-13123.log 第1290行双击 33→21，45 项通过。Windows SaveProbe-ae6f145c6633485188de385061fcb9d1 十次启动，锁档失败后自动重试，15→3，两次重启仍为 3 木 4 石 1 草，九格占用，入口可走。灰盒地台，无让位动画、完工、床位和真机实测。下一步施工进度与离线完工。

A4 电脑端基线 9a7c136。FirstHut.json 统一屋址、入口偏移与木材配方，HUD 读取同一配置。Unity 6000.3.28f1 临时副本 CheckCamp 45 项通过，CampCheck-10319-1475.log 第 1302 行验证改价、移址、越界、零费用与门偏移。未重跑 Windows 包。下一步开工扣料、占地、重启防重复。

A4 首步 · 电脑端基线 c2e2bd6。按 SLICE 演示，屋址 X/Z 2..4，门前 (3,1)，与 T7 重叠。仅 HUD 预检，未扣款。Unity 6000.3.28f1 CheckCamp 45 项通过，CampCheck-27598-8791.log 第1298行确认 T9/S1/G1 清除后通行且射线命中 Ground、缺料和断路测试通过。Windows SaveProbe-ba0fcace28dc4d4a848dbf90e46f398d 七次启动通过，四砍 12 木 Blocked，第五次派工退出后二次读档均 15 木 Ready。未测正式美术地表和新屋址模型。下步配置化屋址、配方与开工扣料存档。

电脑端基线 f70e3b8，用户已选 D（0.48），恢复开发。Unity 独立试摆两名游客依次到门，背面青点触发，详见 [实测](Tests/Evidence/Hut02/README.md)。尚未接正式入住。

电脑端 fe91b8d 完成 [Hut02 隔离试摆](Tests/Evidence/Hut02/README.md)。3×3 占地、入口胶囊和两条路径通过。早期基准，已由 D 取代。

A3.4 电脑端基线 bfe1acb。G1 草丛接入，暂定 1.2 秒产 1 草。地图 v1→v2→v3，旧居民占用或即将踏入 G1 时保持通路不发奖。Unity 6000.3.28f1 CheckCamp 45 项通过（CampCheck-21986-3411.log，含模拟 v1 和 v2 站位迁移）。独立 Windows 测试包 SaveProbe-a54596b3356e48209d391a2f28d5319c 七次启动通过，末次木15石4草1，T7/S1/G1 均已清除。未测手机 HUD、旧档下一步踏入分支及正式美术。另待核对清除后的地表。目前无需本人操作 Unity。

## 2026-12-28 电脑端 · A3.3 首版存档通过

- 基线 f524d77。Unity 6000.3.28f1 两入口均 43/43，顺序一致，退出 0。日志 Logs/CampCheck-1751-30144.log、Logs/CampSmoke-3571s6y9.log。验证独立档、截断回退、两槽损坏保护、写失败重试及未来版本拒写。不是实际断电测试。
- Windows 五次启动，赶路退出后补发，四次 12，第五次接单退出，再进 15，重进仍 15。Logs/SaveProbe-a9454afaac67478ab49a3e5a4f45cce7。见 [复现记录](Tests/Evidence/A3/README.md)。首次磁盘格式 v1，未做云同步、设备改时与真机测试。
- 美术支线在隔离 Unity 副本首次导入 T7v2 和 Ground01 色图，三档截图、中景三个原点击锚点通过。路与石块重叠，未测试整冠、清树后地表和正式人物。手机端可审图。正式场景仍为灰盒。
- 下一步 A3.4 先保留 v1 测试档，扩展石头与草的状态和迁移。同步试木屋占地及门口。当前无需本人操作，试玩练习见 README，必要时按 AGENTS 明确通知。完整路线见 [任务规划](TODO.md)。

## 2026-12-28 电脑端 · A3.2 通过

- 基线 895a320。树木配置、稳定 ID、可替换时钟、任务互斥与计时见 ARCHITECTURE.md。初次编译 CS0103，补齐 Unity JSON 模块后通过。Unity 6000.3.28f1 CheckCamp.cmd 和 python Tests/run_smoke.py 退出 0，38 项顺序一致，含原 31 行数据和重排、改配置、时间跳跃、改道取消与无效地图。日志 Logs/CampCheck-32252-9086.log、Logs/CampSmoke-bsl_0bh7.log。
- 隔离 Windows D3D11 构建把 wood 改 7、workMs 改 500，模拟选择 T7 并确认。4 格 × 333 + 500 = 1832 毫秒，实测约 1841 毫秒，木材 7，R2 空闲。构建和程序退出 0，Logs/ConfigProbe/player.log。仓库默认 3、2000、5。未录新画面，未测手机。
- 下一步电脑端 A3.3 补快照和双槽读写，先验证第 4 次重开与第 5 次跨时段只结算一次。未实现磁盘恢复和设备改时处理。手机端可并行准备坏档案例或继续 Aman 评审。无新增待决策项。

## 2026-12-28 电脑端 · A3.1 已通过

- 基线 b30d605。Camp 已调用 Island.Domain 的 HarvestRules，树和任务号都匹配才发奖。双人并发、断路释放、旧任务重放、第四次保留、第五次清除与内存 JSON 往返通过。见 ARCHITECTURE.md。
- Unity 6000.3.28f1，CheckCamp.cmd、python Tests/run_smoke.py 均退出 0，34 项顺序一致（首项覆盖 31 行与并发，后 33 项为场景回归）。本机 Logs/CampCheck-20291-24809.log、Logs/CampSmoke-cn2dst8j.log。参考模型另跑 31 行通过。Windows 录像为前一阶段固定镜头，未重录 A3.1。未测真机，未实现退出读盘与离线恢复。
- 电脑端下一步 A3.2，先改配置验证奖励可变且无需改输入，再接稳定 ID 与时钟。手机端可评审 Aman 或准备时间测试，无需重复确认镜头。

## 2026-12-28 电脑端 · 固定镜头通过

1a3cec6 加固定镜头。Unity 6000.3.28f1 CheckCamp.cmd 33/33，Logs/CampCheck-19680-13705.log。隔离 Windows 模拟输入，构建和程序退出 0，[录像](Tests/Evidence/A2/README.md) 全程未旋转。编辑器保留四向诊断，未测真机。下一步 A3.1。

## 2026-12-27 电脑端 · 第 18 题已完成

- 基线 0447523。Camp.Axe 取消顶边位置限制，CampInput 忽略屏幕外按下或松开。放大时斧头随树自然裁切，移回保留选择。部分可见时仍会经过库存栏，按用户决定不另行避让。
- Unity 6000.3.28f1，CheckCamp.cmd 29/29，Windows 构建与模拟操作退出 0。[前后视频和实测数据](Tests/Evidence/A2/README.md)。电脑日志 Logs/CampCheck-23638-15787.log、Logs/HudStudy/anchor.log。未测真机触控。
- 电脑端下一步按 [TODO](TODO.md) 验收固定镜头，四向仅留编辑器诊断，之后推进 A3.1。手机端并行查看 [Aman 问题、修复建议和验收顺序](ArtReferences/AmanReview/REPAIRS.md)。本轮只整理模型检查结果，未改模型，授权待核。后续每步更新计划、结果、证据和下一步，交接核对远端提交。
## 2026-12-27 电脑端 · A2 录像验收

基线 35a7af2。首次 Windows 构建 Camp.Paint 查找 Standard 得到 null，改为引用 Resources/CampPaint.mat 模板。隐藏窗口黑帧弃用，隔离窗口重录，[视频及五个关键帧](Tests/Evidence/A2/README.md) 已回读。构建与 Player 退出 0，CheckCamp.cmd 25/25 退出 0。电脑日志 Logs/HudStudy/visible.log、Logs/CampCheck-18453-19445.log。未测真机触控。当时发现 T9 贴边，现已按第 18 题更新。

## 2026-12-27 电脑端 · Aman 本地检查完成

d91f1f9 基线，Blender 5.3.1 后台 Python 分别导入 GLB/FBX，均 993,876 三角面、539,624 顶点、1 材质、无骨骼。静态指缝与双腿可分，未验证动作。GLB 退化面更少，建议作高模参考。Ground01、Hut02、T7v2 比例图与报告见 [手机端可读图文版](ArtReferences/AmanReview/README.md)。按用户要求共享 13 张渲染图与报告。模型授权待核，原件、贴图和日志留在电脑。未动 Unity 业务代码。人物支线待评比例再决定是否重拓扑。

## 2026-12-27 电脑端接管 · A2 自动回归通过

- 原 ZIP 对照 5045c41，仅 Unity 补写版本修订号和 24 个本地额外文件。已在同级目录备份 57 个文件并校验哈希，原路径接入 Git main 跟踪 origin/main，基线 4a94a78（Assets、Tests、Packages、ProjectSettings 与 7abdada 一致）。本地场景、设置和锁文件保留，未纳入此次提交。同步见 README。
- 本机 Unity 6000.3.28f1 LTS，Assets/A1_Camp.unity，隔离批处理 Play Mode。原 CheckCamp.cmd 在 D3D12 初始化时设备重置 887a0005/887a0007，Unity 退出 1073741845，脚本退出 1，未进入断言。日志 Logs/CampCheck-7915-2882.log。仅将 Windows 测试启动参数改为 D3D11，未改游戏或工程渲染设置。
- CheckCamp.cmd 退出 0，Logs/CampCheck-8101-25717.log 完整通过 25 项。Python 同参数对照 7faa9b2 原游戏和测试（Logs/Base7/Logs/CampSmoke-l6k0xn76.log，18 项）与当前版（Logs/CampSmoke-aze5qh_m.log，25 项），均退出 0，均以 PASS fifth cut 结束。当前两入口顺序相同。改名点选、双人派工、断路后仍为 6、重派五次达到 21 并清树通过。未单独断言 18 木材。许可客户端校验和令牌更新报错未阻止测试。
- 额外隔离诊断调用 Island/Capture Camp Views，退出 0。Logs/CameraAudit/camera.log，Logs/CameraAudit/Logs/Views-20261227-221253-573 下四向三档共 12 张 1280×720 无 HUD 图。相机恢复通过。Size 5 选中 T9，切到 3 后树冠中心相对屏高 1.036，斧头矩形顶边 y=0。模拟拖动后中心回到 0.696，斧头 y=55.39，未派工。临时诊断脚本有两个未用局部函数警告。日志与图片仅在电脑本地。
- 依用户要求停在同步和验证。未录操作短片，未测真实触控、小游戏、存档和手感。下次先核对两端版本，再补带 HUD 的 T9 操作记录。尚未关闭旧版旋转入口，未开展新玩法或美术。无阻塞选题。

## 手机端历史准备（以下待办以顶部最新实测为准）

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
