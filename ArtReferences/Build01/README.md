# 第一间木屋 · 在线施工预演

[10 秒短片](construction.mp4) · [六帧对照](stages.jpg)

用第二版木屋的五组网格，在第一版林间小路场景中依次组装地台、木架、墙板、茅草和门廊。固定 45° 正交视角。阶段按演示等分，装配时长不作为玩家等待时间。最后的床位增加和星光为在线示意。离线完成仍应逐栋等玩家点击。此片无声，未模拟 NPC、界面数据或 Unity 存档。

在本目录运行以下命令，需 Blender 4.3.2、Python 3、带 libass 和 libx264 的 FFmpeg 及 Noto Serif CJK SC 字体。依赖相邻 Hut02、Ground01、T7v2，输出覆盖本目录同名视频和预览图。
```sh
export FRAME_DIR="$(mktemp -d)"
blender -b -t 4 --python-exit-code 1 -P motion.py
python3 encode.py
```
演示将模型内相连的几何体分批缩放就位。Unity 首版先按阶段切换五组显示，不需要逐帧修改网格。读档直接恢复到应显示的阶段，动画结束不能再次发放床位。
