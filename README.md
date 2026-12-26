# 潮汐小岛 · A1 营地原型

1. Unity Hub → Add project from disk，选择包含 Assets、Packages、ProjectSettings 的仓库根目录。使用 Unity 6.3 LTS 6000.3.28f1。首次导入会生成其余默认设置。灰盒暂用内置渲染管线、Standard 和旧版 Input Manager，若修改过 Active Input Handling，选 Both 或 Input Manager 并重启。
2. 编译结束后选 Island → Open Camp。首次生成 Assets/A1_Camp.unity，再次使用会打开已有场景。编辑状态只有入口对象。Game 窗口选 16:9，按 Play 生成营地。
3. 拖动画面，滚轮或双指缩放，右上角转 90°。点树冠再点斧头，观察黄色胶囊游客走到树旁。每次确认暂加 3 木材，实际在工作完成后入账。忙时不接单。第五次完成该树消失，单树累计 15 木材。退出 Play 重置。
4. 验收时分别试拖过树、仅点树、连点斧头和四次转向。前两项不派工，连点只结算一次，四转回原视角。遇到错误请保留 Console 第一条红色报错。

[进度](PROGRESS.md) · [设计](PROJECT.md) · [学习](LEARNING.md) · [换号](.agents/skills/project-handoff/references/account.md)
