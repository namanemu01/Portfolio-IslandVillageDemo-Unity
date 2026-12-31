# 潮汐小岛 · A3 营地原型

## 电脑与手机交接

电脑沿用原目录，已接入 Git。每次接手先运行以下只读对照和远端更新检查。

~~~powershell
git status -sb
git rev-parse HEAD
git fetch origin
git log --oneline --left-right HEAD...origin/main
git diff --stat HEAD origin/main
~~~

先核对本地修改及未跟踪文件是否与更新重叠。仅落后且无冲突时关闭 Unity 编辑器并执行 git merge --ff-only origin/main。双方有新提交或文件重叠就先保留各自改动并比较。两端分开编辑文件，当前交接端维护公共进度。只按路径暂存本次成果，检查 git diff --cached，再次核对远端后提交推送，最后用 git ls-remote origin refs/heads/main 对照 HEAD。无需反复解压 ZIP。

Windows 两个回归入口使用 -force-d3d11 避开本机 D3D12 初始化故障，仅影响测试进程。非默认安装路径可设置当前终端的 UNITY_EDITOR 指向 Unity.exe，再运行 .\CheckCamp.cmd。历史对照只替换启动器，保留对应版本的游戏和 CampSmoke.cs。

**Windows 双击验证当前营地**　先登录 Unity Hub，确认已安装并激活 6000.3.28f1。在已同步的 Git 工程根目录双击 CheckCamp.cmd。无需 Python。若提示路径，粘贴对应 Editor 目录下 Unity.exe 的完整路径。脚本使用 Windows PowerShell 和 robocopy，在新建的临时副本运行，最多等 20 分钟。看到 PASS - A3 camp - 45 checkpoints 才算本轮通过。失败保留窗口截图和 Logs 下对应的 CampCheck 日志。临时副本路径显示在窗口，Unity 退出后可按路径清理本次副本。该入口仅适用于当前镜头与采集测试，历史版仍按下文原始命令验证。
**制作导航**　[从立项到发行](PRODUCTION.md) · [当前任务](TODO.md) · [第一间木屋验收单](SLICE.md)

以下是现有 A2 灰盒的运行方法。

1. Unity Hub → Add project from disk，选择包含 Assets、Packages、ProjectSettings 的仓库根目录。使用 Unity 6.3 LTS 6000.3.28f1。首次导入会生成其余默认设置。灰盒暂用内置渲染管线、Standard 和旧版 Input Manager，若修改过 Active Input Handling，选 Both 或 Input Manager 并重启。
2. 编译结束后选 Island → Open Camp。首次生成 Assets/A1_Camp.unity，再次使用会打开已有场景。编辑状态只有入口对象。Game 窗口选 16:9，按 Play 生成营地。
3. 拖动画面，滚轮或双指缩放，按住中键左右拖动旋转。点树冠再点斧头。默认视角下，右上 T7、右下 T8、左上 T9。黄蓝两人从草席出发，到树旁工作 2 秒后加 3 木材。第五次树消失。停止 Play 后进度保留，编辑器和独立程序各用自己的档。
4. 以下数字按新档计算。快速依次派 T7、T8、T9。两人忙时应提示 Both busy，等两人完成后只有 6 木材。重新派 T9 才变 9。试拖过树、重复派同一棵树、点击右上角原旋转按钮位置，检查无误派。

自动回归仅在干净的临时工程副本中运行。复制 Tests/CampSmoke.cs、Tests/HarvestCases.cs 和 Tests/SaveCases.cs 到副本 Assets/Editor，复制 Prototypes/harvest.csv 到副本根目录，执行 Unity.exe -batchmode -projectPath "<副本绝对路径>" -executeMethod CampSmoke.Run -logFile "<日志绝对路径>"。脚本自动进入 Play 并退出编辑器，检查退出码 0 和 PASS fifth cut。不要加 -quit。

[进度](PROGRESS.md) · [设计](PROJECT.md) · [学习](LEARNING.md) · [换号](.agents/skills/project-handoff/references/account.md)

## 一条命令运行回归
有 Python 3.8+ 和已激活的 Unity 编辑器时，在仓库根目录执行 `python Tests/run_smoke.py`。默认查找 Windows Unity Hub 标准安装目录，其他位置用 `--unity "编辑器可执行文件绝对路径"`。脚本复制当前工程到临时目录，注入测试，最多等待 20 分钟，退出码为 0 且 43 项检查包含采集首项和 PASS fifth cut 末项才通过。日志保留在 Logs。没有 Python 时仍可使用上面的原始命令。

[美术选材与分工](ART.md) · [架构与存档](ARCHITECTURE.md) · [平台验证](ENGINE.md)

## A2 构图对照（电脑端已取样）
在 Island → Open Camp 后按 Play，等营地出现，选择 Island → Capture Camp Views。当前内置管线下生成 12 张 1280×720 无 HUD 图片，保存在工程 Logs/Views-时间戳，Console 打印路径。先比较 camp-000-size3、5、7。检查拍完后原镜头恢复。此工具只比较构图，斧头、按钮与安全区仍需在 Game 或手机检查。Logs 不随 Git 同步。

## A3.2 采集配置

[CampTrees.json](Assets/Resources/CampTrees.json) 中 wood 是单次木材，workMs 是到达后的工时毫秒，maxCuts 是总次数。改后重新进入 Play，Windows 构建需重新打包。正式回归使用默认 3、2000、5，定制数值请在独立副本验证。首次启动若提示 JsonUtility 缺失，核对 Packages/manifest.json 已同步 com.unity.modules.jsonserialize。存档说明见下文。

## A3.3 本地存档

- 选 Island → Open Camp，按 Play。选一棵未砍过的树，点斧头后赶路中停止，等 5 秒再 Play。应比出发前多 3 木材，再重进一次不能重复增加。第五次砍完该树永久移除。试玩使用正常档，无需为测试删除存档。
- 文件位于 Application.persistentDataPath 下的 IslandVillage/Editor 或 IslandVillage/Player，两个槽为 camp-0.json 和 camp-1.json。编辑器自动回归改用临时工程的 Logs/TestProfile。两个有效槽取较新版本，单槽损坏时可退回上一次有效进度。出现 Save failed 时暂停新派工并重试。出现 Save unavailable 时保留文件，先备份整个目录并核对版本。
- 五次独立进程验证在 PowerShell 运行 ./Tests/run_save_probe.ps1 -Unity "完整 Unity.exe 路径"。测试使用独立产品名，构建保留在 Logs 下。请勿把探针放入正式工程。[实测与三档试摆](Tests/Evidence/A3/README.md)
