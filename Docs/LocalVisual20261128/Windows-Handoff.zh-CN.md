# English Strike Windows 本地开发交接

使用 Unity **6000.3.22f1**，URP **17.3.0**。克隆私库后检出
**windows-handoff/20261128/wuhan-visual-slice**，用 Unity Hub 打开包含
Assets、Packages 和 ProjectSettings 的项目根目录。

## 选择版本

- **windows-handoff/20261128/wuhan-grade3** 是三年级英语基线，包含街区、桥上、江滩与桥下共 14 个巡逻敌人，以及 49 条带离线语音的学习内容。
- **windows-handoff/20261128/wuhan-visual-slice** 包含在该基线之上的武汉街区画面改造。
- 同目录中的其他分支保留这台电脑上各阶段的检查点。

这些分支来自 PR #14 源提交 **e70fde44** 的本地源码快照。快照保留了源文件和 GUID，并单独记录本地开发历史。需要把本地改动接入既有 GitHub 开发线时，以固定的 PR 源提交和本地快照根提交 **086f12a** 对照，按变更检查后再集成。

## 在编辑器运行

1. 打开 **Assets/EnglishStrike/Generated/WindowsWuhanStreetLook.unity**，进入 Play Mode。
2. 用 WASD 和鼠标移动、观察，右键瞄准，左键射击，R 换弹，T 重播，J 打开词汇本。
3. 在支持 Windows 构建的编辑器里，从 **English Strike → Windows Local → Build Wuhan Street Visual Slice** 构建。输出位于 **Builds/WindowsWuhanVisualSlice**。
4. 如果需要重新生成场景，先备份自己的场景修改，再用 **Prepare Wuhan Street Visual Slice**。生成器从三年级场景读取玩法和地图，根据已有的导入资产生成独立 scene。

## 美术资源

- 道路采用 Poly Haven 的 Road Damaged Clean，树木采用 Island Tree 02，均为 CC0。模型经过 Blender 缩减并按距离分级。 [路面](https://polyhaven.com/a/road_damaged_clean) · [树木](https://polyhaven.com/a/island_tree_02)
- 停靠车辆采用 Innerscene 的 White four-door sedan，CC0。场景已包含转换后的 FBX 与材质。 [车辆](https://www.innerscene.com/tools/library/3d-parts/white-four-door-sedan-1f271353)
- 无人机由本地 Blender 脚本生成。**Tools/LocalVisual20261128/ModelDrone.py** 是模型源脚本，Unity 负责旋翼和机身姿态。既有游戏逻辑负责巡逻和命中。
- 桌面中、高画质启用 SSAO 和反射探针。移动端使用独立 Renderer，关闭这两项开销，保留分级阴影和材质。

Unity 会在接手机器上重新导入资产并生成 Library。个人存档留在各自电脑上。

## 当前验收状态

本目录中的前后对照来自 Windows Unity 玩家，分辨率为 1280×720，三个街景机位的坐标和视角一致。听音射击五题、旧存档迁移、四处店内通行、黄鹤楼进楼和位置存读、武器瞄准与换弹，以及桥上与桥下路线均做过运行检查。

巡逻清空后重开检查通过。保留的原始测试报告有一次将江滩与桥下合计 4 个击败记录只计为 3 个，接手源码中的检测改为读取实际存档事件。最终试玩包包含这一检测调整。商业级画面验收、建筑变化、机器人步态及 Android 真机性能仍待验证。
