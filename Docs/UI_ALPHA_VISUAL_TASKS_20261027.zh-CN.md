# English Strike｜Alpha UI 视觉制作任务拆分表（2026-10-27）

> 版本：Alpha UI Visual v0.1。手机横屏 16:9，Unity 6000.3.22f1 / URP / UGUI。**本文件是视觉任务及对应的源代码落点，不代表 Unity 已导入或通过测试。** 用户在对话中另有 12 页独立 HTML 切换预览和 12 页拼图，均为设计原型，不是已合入本 GitHub 仓库的 Unity 场景或截图。不得假定外部沙盒附件永久可用。

## 一、边界及基线

- 分支：`feature/alpha-ui-visual-spec-20261027`。独立于复工修复 PR #12，以上一阶段提交 `35d6f025831c2d2ccc545240e87258a3f06fbe0c` 为基线。
- 依赖原有 `GameHud`、`CombatHud`、`ListeningCardUI`、`TouchControls`、`ButtonLayoutEditor`、`GameSession`，**不引入第二套输入、存档、答题逻辑**。
- `main`、原 HUD 分支、原武汉美术分支保持不动；不启动 Muse / Codex / Unity Build Automation，不触发付费生成。
- 美术要求：真实武汉街景 + 科幻机器人；当前通用城市剪影只是界面排版示意，不是实际黄鹤楼模型。真实场景资源必须单独标记待导入并验收。

## 二、视觉系统基础规范

| 项目 | 固定原则 |
| --- | --- |
| 分辨率/缩放 | 1920×1080 布局参考，CanvasScaler.ScaleWithScreenSize，必须兼容屏幕安全区和横屏刘海 |
| 主色 | 深海军蓝 `#071522`、深蓝灰 `#0D1D2B` |
| 强调色 | 青色 `#56E0EA`、成功绿 `#7EF4BE`、提示橙 `#F9B665`、危险红 `#FF716B` |
| HUD | 只显示任务、血量、XP/连击、准星、弹药、触控；少量半透明背板，中央射击视野保持通透 |
| 字体 | 英文战术标题与中文学习辅助区分字重；不能依赖 LegacyRuntime.ttf 保证中文正确显示，需在真实 Unity 检查字形 |
| 操控 | 左下虚拟摇杆、右下射击/瞄准/跳跃/蹲下/换弹/奔跑、右上暂停；手指重叠和设备缩放后必须能点中 |
| 音频回答 | `ListeningCardUI` 只能重播/提示，**绝不恢复“点击答案”按钮**；英语答案只有物理射击命中才判定 |
| 文案数字 | 页面设计样稿的 XP、进度、百分比为示例数据，真实游戏须从 `GameSession.Data` / `ListeningCombatModel` 绑定 |

## 三、12 页任务矩阵

| 序号 | 画面 | 具体可见元素及状态 | 现有代码入口 / 设计实施落点 | 阶段 |
| --- | --- | --- | --- | --- |
| UI-01 | 封面 | English Strike 中英标题、武汉任务背景、开始/继续 | 新入口视图，避免更改场景构建器主战斗逻辑 | 独立HTML视觉稿 |
| UI-02 | 主菜单 | 训练继续/新任务、真实累计 XP、本次题目进度与存档异常提示 | `GameSession`、`SaveData` 只读数据绑定；需明确新用户无存档态 | 独立HTML视觉稿 |
| UI-03 | 任务简报 | Unit 1、五题规则、错答重播说明、任务启动 | `ListeningCombatModel` 数据；不得擅自重置已有进度 | 独立HTML视觉稿 |
| UI-04 | 战斗HUD | 生命、XP、连击、弹药、准星、任务进度、多点触控按键 | `GameHud` + `CombatHud` + `TouchControls`；保留原节点路径及触控事件 | 已提交Unity运行时代码视觉换皮，尚未执行Unity测试 |
| UI-05 | 听音通讯卡 | Toby、提示音状态、题号、重播、提示，遮挡最小化 | `GameHud.BuildRadioPanel` + `ListeningCardUI`；仍只有重播、提示两个按钮 | 已提交Unity运行时代码视觉换皮，尚未执行Unity测试 |
| UI-06 | 暂停设置 | 灵敏度、效果/语音音量、画质/帧率、继续、重新训练 | `GameHud.BuildPauseMenu`、`GameSession.SetPause` | 独立HTML视觉稿 + 既有Unity逻辑 |
| UI-07 | 按键布局 | 选中高亮、移动/缩放/透明度、重置/保存 | `ButtonLayoutEditor`、`ButtonLayout`；需要尺寸与安全区预览 | 独立HTML视觉稿 + 既有Unity逻辑 |
| UI-08 | 正确反馈 | CORRECT、+25 XP、短暂淡出 | `ListeningCombatDirector.HandleTargetHit` 的物理正确命中回调驱动 `GameHud.ShowAnswerFeedback`，无新XP逻辑 | 已提交Unity运行时代码，尚未执行Unity测试 |
| UI-09 | 错误反馈 | TRY AGAIN、同题重播、不额外扣血 | `ListeningCombatDirector.HandleTargetHit` 的物理错误命中回调驱动 `GameHud.ShowAnswerFeedback`，无推进逻辑 | 已提交Unity运行时代码，尚未执行Unity测试 |
| UI-10 | 失败画面 | 中断提示、重试、返回主页、保留学习记录 | `GameSession.Respawn` 与暂停路径，需检查保存和重生语义 | 独立HTML视觉稿 |
| UI-11 | 训练结算 | 5/5完成、XP、连击、本次成绩与下一轮 | `GameSession.FinishListening`、`listening.Complete`；奖励只能由原状态机计发 | 独立HTML视觉稿 |
| UI-12 | 加载切换 | 加载进度与学习提示、失败/重试态 | 未来独立场景/资源加载 UI，不得用虚拟进度伪装真实打包完成 | 独立HTML视觉稿 |

状态中的「独立HTML视觉稿」仅说明当前对话有可切换UI设计示意，**不是已写入Unity的完整页面**。

## 四、实际制作拆分：开发包

### A1：UI Design Tokens 与可复用组件

- `UiPalette`：颜色、透明度、间距、字号、描边的唯一入口；与 UGUI Image/Button 可配合。
- `UiPanel`：标题条、半透明背景、边界线、警告与反馈面板模板。
- `UiButton`：默认/禁用/按下样式；指针按下事件必须继续交给现有控件系统。
- `UiTypography`：中文、英文、数字组合字号；解决 Android 中文缺字。

### A2：先做真实战斗主视图

- 先处理 UI-04、UI-05、UI-08、UI-09：在 `GameHud` 现有生成路径中替换布局与颜色，保留所有事件回调，避免重做输入。
- 兼顾任务卡和机器人词牌的重叠、中央视野、适配屏幕安全区、三指操作，不能占据中央准星区域。
- 不改动 `ListeningCombatModel` 判题/XP 逻辑。

### A3：游戏外流程与状态

- 再做 UI-01、UI-02、UI-03、UI-06、UI-07、UI-10、UI-11、UI-12。
- 必须补齐“无存档”“任务中断”“已完成存档”“音频不可用”“训练完成后新一局”等状态，不只做静态图片。

## 五、后续场景视觉包（不属于 UI 代码完成证明）

- 场景：武汉道路 + 蛇山 + 实景照片匹配建筑和树木，不能将已拒绝的灰盒 V5 当最终画面。
- 黄鹤楼：已有 V7 是局部屋檐和待执行的 Unity 检视工具，须补齐塔身/角度/比例、合法纹理、实际 LOD 渲染。
- 模型：步兵机器人、无人机、听音目标；导入后检查碰撞层、`EnglishTarget` 绑定、NavMesh 和 Android 性能。
- 武器：现有 XR24 程序化占位枪需替换成可用3D模型并保留开火原点/弹道/换弹功能。

## 六、验收门槛

1. **视觉原型审核**：当前先看完12页，确定风格、大小、按钮位置；用示意城市背景时明确说明。
2. **Unity UI 接入**：仅在实际提交 Canvas/Prefab 或运行时UI生成代码以后，才标为「已接入」。
3. **引擎测试**：Unity 6000.3.22f1 全量编译、EditMode/PlayMode、横屏安全区、同屏多点触摸。
4. **最终APK**：用户单独批准手动构建额度后，才验证下载、安装、帧率、语音与存档。

**当前不启动 Unity 验证，遵从「先完成主要画面，再一起验收」的顺序。**

## 七、2026-10-27 核心战斗UI实际接入记录（源码阶段）

已向当前独立分支提交下列**Unity运行时代码**，不是仅有示意图片：

- `Assets/EnglishStrike/Runtime/UI/TacticalPalette.cs` + 同名 `.meta`：统一深蓝、青、绿色/警告色、字幕和 UGUI Button 按下/悬停状态。
- `Assets/EnglishStrike/Runtime/GameHud.cs`：复用同一 Canvas/安全区和原 HUD 命名路径；改造顶部 HP/任务信息芯片、弹药面板、战术通讯卡、按钮基础外观；新增 `SafeArea/AnswerFeedback` 只读淡出反馈层，`CanvasGroup.blocksRaycasts=false`。
- `Assets/EnglishStrike/Runtime/ListeningCombatDirector.cs`：在现有射击判题返回 Correct/Wrong 后通知 UI 显示对应反馈，保留 XP、回答记录、Replay、NavMesh、射击模式及原 Save 流程。
- `Assets/EnglishStrike/Tests/EditMode/HudResourceTests.cs`：新增视觉颜色对比和 Button 颜色状态测试定义。
- `Assets/EnglishStrike/Tests/PlayMode/CombatIntegrationTests.cs`：新增反馈不拦截触控、不改变 XP/答题记录、按非缩放时间淡出的测试定义。
- 未修改 `InputRouter`、`TouchControl`、`TouchControls`、`GameSession`、`ListeningCombatModel`、`ProjectBuilder`、`main` 或武汉美术文件。

本轮仅为**已提交实现、待Unity实测**。旧有 HUD PlayMode 测试依赖 `SafeArea/HudBar/Health`、`SafeArea/HudBar/HealthTrack/HealthFill`、`SafeArea/AmmoPanel/Ammo` 等层级，因此保留这些路径。贴图/字体在真实安卓中的表现、最终文字自适应与色彩对比尚未现场验收。

下一批UI实际接入目标：主菜单/任务简报/加载与结算四屏，均需先解决现有单场景启动/旧存档兼容问题；此批不擅自改变训练开始行为。
