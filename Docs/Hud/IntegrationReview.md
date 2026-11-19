# HUD 与触屏操作接管记录

日期：2026-10-20。此交付是待 Unity 验证的代码集成，不是已通过手机测试的 APK。

## 来源与隔离

- Muse 待审核提交：[7988449ff0c4986d3dbc380bbc2c54672fc4c18e](https://github.com/tuziyelang/EnglishStrike-Unity/commit/7988449ff0c4986d3dbc380bbc2c54672fc4c18e)。实际变更只有四个 C# 文件和四个 `.meta`，没有 Canvas、Prefab、场景或输入系统接入。
- 该提交的直接父提交是 `e6b5aa4bde997fa43546b45b29af46df714080a9`，即本次读取时的 `feature/issue-4-listening-combat` 最新提交。因此从这个玩法基线创建 `feature/hud-touch-integration`，仅按四个脚本的职责接收、修订；没有合并 Muse 整条历史。
- PR 目标为 `feature/issue-4-listening-combat`，以隔离本轮差异；保持 Draft，等待真实 Unity 结果。main、已成功试玩版本、Muse 原分支和武汉地图分支均未修改。

## 首轮审查发现及处理

| 发现 | 处理 |
| --- | --- |
| `ModelMountPoints.cs` 内有 `WeaponMountPoint` 和 `EnemyMountPoint` 两个 MonoBehaviour，与文件名不匹配 | 拆成两个同名脚本；原 GUID 保留给 WeaponMountPoint，EnemyMountPoint 使用新 GUID |
| 原 UI 目录在命名 Runtime 程序集之外，GameHud 无法从 Runtime 程序集引用默认 Assembly-CSharp 中的组件 | 移到 `Assets/EnglishStrike/Runtime/UI/`，继承 EnglishStrike.Runtime.asmdef |
| 原脚本依赖 TMP_Text，但 Runtime asmdef 没有 TextMeshPro 引用，也没有交付字体资源及字段绑定 | 使用工程现有 UGUI Text 与 LegacyRuntime 字体，不增加字体/包依赖；所有字段由 GameHud 生成时明确绑定 |
| 听力卡有可点击选项与 OnOptionChosen 回调，可能重新引入点选答题 | 删除选项路径，仅保留重播、提示、进度与来自听音射击流程的反馈 |
| 触屏脚本没有连接 InputRouter，原始屏幕像素用于摇杆半径，缺少完整指针归属和取消处理 | 由 TouchControls 管理各触点，经现有 TouchControl 事件适配器转发到 InputRouter；摇杆统一转换为 Canvas 本地坐标 |
| 暂停/失焦时只清内部缓存，公开的 Fire/Move/Look 会保留到下一帧 | InputRouter.ClearTouch 立即清公开状态并通知 TouchControls 释放归属；阻塞期间拒收新按下/视角输入 |
| AttachModel 遍历销毁挂点所有子对象，可能删除枪口、其他挂点，重复附加同对象也不安全 | 只管理此前附加的那个视觉对象；拒绝层级循环，重复附加同对象不销毁；初始化只创建空 Transform |
| 旧 GameHud 每次更新无线电内容都会销毁并重建重播/提示按钮 | 新卡片一次创建和绑定；刷新仅替换文字和回调，避免重复监听 |

CombatHud、ListeningCardUI、TouchControls 的原 GUID 保留；ModelMountPoints 的 GUID 保留给 WeaponMountPoint。因为原提交没有 Prefab/场景引用，没有需要迁移的序列化 UI 实例。

## 实际接入

现有 CombatLab 中的 GameHud 在 Awake 生成 Canvas、CanvasScaler、GraphicRaycaster 和安全区。该启动路径现已生成：

```text
HUD (GameHud, Canvas, CombatHud, TouchControls, ButtonLayoutEditor)
  SafeArea
    LookZone (TouchControl -> TouchControls)
    HudBar / Health / HealthTrack / HealthFill / Score / Objective
    AmmoPanel / WeaponName / Ammo / ReloadStatus
    Crosshair / HitMarker / DamageFlash
    Radio (ListeningCardUI)
      RadioSpeaker / RadioEn / RadioZh / Progress / HintBtn / ReplayBtn
    MoveBase / Knob
    Fire / ADS / JUMP / CROUCH / RELOAD / SPRINT
    PauseBtn / PauseMenu / LayoutEditor
```

- Health 显示当前 HP 与比例条，Damaged 事件触发受伤反馈；弹药和换弹进度来自原 Weapon/AmmoState；XP、题号和连击来自原存档及 ListeningCombatModel。
- Weapon 原有 HitMarker 调用接入 CombatHud，正确命中反馈仍由原射击判定触发。准星指向任意实体答题机器人时变色，不提前泄露正确答案。
- 一根手指只能归属一个控件，一个控件只接受一个触点；移动、视角、开火和 ADS 可以分别持有。鼠标指针 -1 也可正常测试，不用 -1 当空状态。
- TouchControl 保留为事件适配器，所以原按钮布局编辑器和已准备的触屏回归测试仍沿用相同组件和层级。使用 coordinator 时不执行旧输入逻辑，避免双重写入。
- 暂停、InputRouter 清空、输入失焦、后台、控件禁用和 Cancel 均有释放路径。退出暂停后旧 Drag/Up 事件不会重新激活开火。
- 听力卡只显示导演传入的文本，默认不显示英语答案。错误纠正、重播、错题记录、正确奖励与五题推进仍由原 ListeningCombatDirector/Model 处理。
- Weapon 与 EnemyBrain 初始化空导入挂点，未新增任何几何占位模型；既有模型、枪口、命中碰撞体与导航保持原逻辑。未来导入模型还需适配尺寸、层级、Layer、材质、动画、碰撞体与 EnglishTarget 的 Renderer 缓存，这里不宣称完成真实模型集成。

这是已接入启动路径的具体 UI 生成代码，不是仅有序列化字段或事件接口。由于本环境未运行 Unity，未产出或声称产出已由 Editor 保存的新版 Prefab、运行截图或可安装包。

## 验证记录

- 本环境未发现 Unity Editor/Unity Hub，也没有可用 C# 编译器。因此没有执行整个工程的 C# 编译、EditMode/PlayMode 测试、渲染或 Android 真机测试。
- 已实际运行 `Tools/check-hud-resources.py`：14 项源码/资源引用检查通过，0 项失败。日志：[source-resource-check.json](Validation/source-resource-check.json)。检查包括 83 个 meta 的 GUID 格式与唯一性、组件文件名、程序集归属、五题语音路径及受保护文件比对。
- 本地是通过 GitHub 获取的文本快照，不含 WAV 二进制；音频存在性依据固定提交的真实 Git 树清单 [base-asset-inventory.json](Validation/base-asset-inventory.json)，不等于已导入或播放音频。
- 新增待执行的 Unity 测试：6 个 EditMode 用例（5 个 MonoScript/GUID/程序集用例及 1 个真实语音资源加载用例），7 个 PlayMode 用例。原有 14 个 CombatIntegrationTests 用例保留，总计 21 个 PlayMode 用例。
- PlayMode 新用例检查真实生成层级、生命/弹药/换弹及暂停中的反馈计时、四指共存、指针误释放/重复归属、暂停后旧事件、鼠标 -1、Cancel/禁用/失焦、不同 Canvas 缩放、重复刷新卡片回调、挂点不破坏锚点/碰撞/导航。
- 原有五道物理射击、错题持久化、音频缺失/静音、XP 去重、暂停与按钮布局回归测试仍须一并执行。新增测试没有执行，不能把 13 个新用例写成通过。

复现已运行的独立检查（完整 clone 不需要 inventory 参数）：

```bash
python Tools/check-hud-resources.py \
  --asset-inventory Docs/Hud/Validation/base-asset-inventory.json \
  --baseline /path/to/pristine-e6b5aa4-snapshot \
  --output Docs/Hud/Validation/source-resource-check.json
```

后续真实验证需要已合法授权的 Unity 6000.3.22f1 环境。读取该 PR 分支，运行现有全部 EditMode 和 PlayMode 测试，保留 XML 和 Editor 日志；PlayMode 使用现有 CombatSceneBuildSetup 生成测试场景。先确认测试，再由获准的 Muse 安排手动 APK 构建。没有新增工作流，没有发出构建/测试云任务，也没有变更 Unity Cloud 自动触发设置。

Unity 待核验项包括 Console 编译结果、UI 布局/安全区与中文字体覆盖、输入模块在安卓的实际多指行为、暂停切换、五题语音射击与存档恢复、真实 FPS/分配情况。本次没有可交付 APK。

## 修改文件

- `Assets/EnglishStrike/Runtime/GameHud.cs`：完整 UI 生成及状态绑定。
- `Assets/EnglishStrike/Runtime/InputRouter.cs`：立即清空、释放通知及阻塞输入保护。
- `Assets/EnglishStrike/Runtime/TouchControl.cs`：保留布局兼容性的事件适配与 Cancel。
- `Assets/EnglishStrike/Runtime/Weapon.cs`、`EnemyBrain.cs`：初始化空模型挂点。
- `Assets/EnglishStrike/Runtime/UI/CombatHud.cs`、`ListeningCardUI.cs`、`TouchControls.cs`、`WeaponMountPoint.cs`、`EnemyMountPoint.cs` 及各自 `.meta`，另有 `Runtime/UI.meta`。
- `Assets/EnglishStrike/Tests/EditMode/HudResourceTests.cs` 及 `.meta`；`Tests/PlayMode/CombatIntegrationTests.cs`。
- `Tools/check-hud-resources.py`、本记录及 `Docs/Hud/Validation/` 下的两份 JSON。

未改动 FpsMotor、GameSession、听音射击规则、教材数据、SaveData/SaveRepository、Audio 目录或已有语音资源；未改动任何构建脚本、URP 或 Unity 版本配置。
