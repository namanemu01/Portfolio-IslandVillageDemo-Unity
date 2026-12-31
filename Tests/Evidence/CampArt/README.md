# A4 营地整合
[默认视野](camp-camera.png) · [同机位调整前](../Build01/build-5.png) · [调整后](build-5.png)

Unity 6000.3.28f1，Tests/HudView.cs 用独立测试档拍摄全景，Tests/CampSmoke.cs 记录施工完成近景。两张均为相机输出，不含 HUD。全景保留石草，近景来自采尽石草的另一份回归档。

T7v2 与 Ground01 沿用仓库参考资源，门前 T8 暂高 1.55，其余树高 2。网格位置和木屋 0.48 不变。地表路纹穿过灰盒石块，未对齐入口，需后续修正。顶部标记已改为深底粗体，仅验证矩形和点击，未验新样式像素和真机。

## A4 路面调整
[调整前](camp-camera.png) · [调整后](path.png)。同一固定营地、默认镜头、S1 未采。CampPath.shader 用世界 XZ 到折线的距离混合泥土和 Ground01 草纹。路径经过 S1 南侧、T8 北侧，接到 HutPlan.Door 后的台阶。仅地面视觉，逻辑继续使用 CampGrid。不是自由选址的动态道路。
