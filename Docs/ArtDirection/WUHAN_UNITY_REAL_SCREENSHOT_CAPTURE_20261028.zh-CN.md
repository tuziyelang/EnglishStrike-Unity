# English Strike｜真实 Unity 武汉场景截图验收

**状态：截图能力已提交源代码，但尚未在Unity Editor实际运行，以下PNG并不存在。**

此入口用于在支持图形渲染的 Unity 6000.3.22f1 编辑器内，将当前武汉场景渲染成真实Unity PNG。它不导出安卓APK、不调用Unity Cloud DevOps，不需要Muse/Codex或付费构建，也不修改游戏的射击/英语判断。

## 当前已核实的环境事实

- GitHub分支：`feature/wuhan-street-tower-visual-20261027`，工作PR #14（Draft）。
- 项目指定Unity版本：`ProjectSettings/ProjectVersion.txt` -> `6000.3.22f1`；使用URP 17.3.0和Unity AI Navigation 2.0.9。
- 本分支包含 `ProjectBuilder.Generate()`、武汉场景视觉层、真实Git追踪OBJ（黄鹤楼、Sentry、Drone、XR24）。
- **尚无已提交的 `Assets/EnglishStrike/Generated/CombatLab.unity` 场景；GitHub Actions `/actions/runs` 当前返回0条运行记录**，当前执行容器中也未找到Unity Editor或C#编译器。这些是此次核查情况，不构成云端Unity实例不存在的证明。

## 一键本地生成与拍摄

在**真正安装了Unity Editor的电脑/支持GUI的远程计算机**中打开此分支工程，并从Unity菜单选择：

`English Strike → Art → Generate Scene and Capture 3 Unity PNGs (No APK)`

该菜单先调用现有 `ProjectBuilder.Generate()`，生成`CombatLab.unity`及NavMesh，然后用 `WuhanScenePreviewCapture` 创建1280×720的临时渲染相机，连续拍摄三张真实Unity编辑器渲染图：

- `BuildArtifacts/WuhanCaptures/01_PlayerStart.png` —— 游戏玩家实际出生点和初始朝向；
- `BuildArtifacts/WuhanCaptures/02_HuanghelouApproach.png` —— 黄鹤楼近处仰视；
- `BuildArtifacts/WuhanCaptures/03_SentryCloseup.png` —— Sentry步兵机器人近景。若场景缺机器人，第三张会退回地标方向，而不是伪造敌人。
- `BuildArtifacts/WuhanCaptures/render-report.json` —— Unity版本、场景路径、渲染日期、黄鹤楼是否使用A2导入模型、视觉渲染器数、敌人数量、PNG文件名。

如果已有真实生成场景，可直接执行 `English Strike → Art → Capture Real Unity Wuhan Previews (No APK)`，省略重新生成。但如果尚无 `CombatLab.unity`，该入口会拒绝工作并提示先生成场景。

## 必须检查的真实问题

- Console不得含 C# 编译错误；导入应出现黄鹤楼的A2模型，原有程序化塔楼必须被隐藏而不是叠在一起。
- 玩家初始视角应能看到街道和至少部分黄鹤楼；如果黄鹤楼被蛇山、店面遮挡或不在视角内，报告遮挡事实，不能以审美效果图冒充真实画面。
- 机器人近景不能看到旧方块网格穿透；用听音射击模式进入下一题后确认旧模型不重新显示。
- 斑马线、街树、瓦面、阳光和远景雾应符合真实可见性；如果出现粉色材质、缺法线、反面消失，优先修工程而不是继续加物件。
- PNG只是编辑器图形渲染；它不含真实运行时HUD/开火交互的认证，不等于Android真机截屏、运行性能或编译通过后APK。

## 费用与限制

- 此菜单是**工程代码**而非已执行任务。此时没有任何生成的真实Unity截图，也没有自动进行云构建。
- 不能用手机直接执行 Unity Editor 菜单；只有具备相应电脑/图形Unity环境的执行端才可以产生图像。仅靠 GitHub Connector 无法渲染Unity场景。
- 在云平台配置中触发作业前需要明确确认计费方式和配额；本次没有调用该平台的构建API。
- 源码中的 `Camera.Render()` 需要真实图形设备，**不适用于关闭图形设备的 `-nographics` 模式**。渲染结果应以实际PNG+日志为准。
