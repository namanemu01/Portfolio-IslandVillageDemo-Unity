# A 版主岛原型设计
- 九题已确认。阅读 [GDD 1.0](PROJECT.md) 区分首版 B 与长期方向。概念图左图 A 仅在原对话中，文字特征已记录。
- 用户熟悉 Unity 2022.3 与 Unity 6。用户指定 Unity 6.3 LTS（6000.3.28f1），待查双端兼容组合。已记录 Android 与电脑测试条件，已确认 B+D 帧率目标，画质选 C+D，首版统一网格吸附，禁止堵死住宅唯一通道，首版单栋免费搬迁，后续全村编辑。当前单机优先，好友模块后置，排行暂缓。
- 2026-12-26，ZIP 与 GitHub main f891581 对照无内容差异。隔离克隆 Logs/Check，按 D 同步，远端以 git ls-remote origin refs/heads/main 核对。ZIP 本身无 Git 历史。
- Unity 6000.3.28f1 批处理 Play Mode，A1 拖动、四向点选、复位、单次结算通过。首次启动 UnityEditor.Search 索引异常，测试延迟进入 Play 后未复现。A2 按 README 回归通过，含最近人选、排他、满员拒单、绕石、断路取消、重派和第五次清树。输入由脚本模拟，未做手感、真机或平台验证。
- 下一步 A3，先将 Camp.Harvest 结算拆出，用第四次后重开、第五次重放验证库存只加一次。尚无持久化。教学停在 CampGrid.Route，未确认掌握。
