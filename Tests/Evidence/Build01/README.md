# A4 · Hut02 五阶段
[地台](build-1.png) · [框架](build-2.png) · [墙](build-3.png) · [屋顶](build-4.png) · [门廊完工](build-5.png)

Tests/CampSmoke.cs 在临时工程实际开工后检查每组可见状态并用测试相机近景拍摄，不含 HUD。按 0%、25%、50%、75%、100% 累加。当前灰盒场景灯光偏亮，T8 树冠靠近台阶，待优化。手机表现未验。

模型源 ArtReferences/Hut02/hut.glb。重建用 python Tests/prepare_hut.py --export，仅适配此五组已烘焙模型。HutImporter 在编辑器导入各组网格与基础色，运行时仅切换显示。Windows 独立包第二阶段退出，过期两次启动均为第五阶段、3 床、3 木。
