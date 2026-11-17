# English Strike｜2026-10-27 复工第一阶段：HUD 基线与云构建源码审查

> 仅记录此次可追溯的源码工作和离线检查。**没有运行 Unity Editor、测试运行器、Android 构建、Muse 或 Codex。没有 APK 成果。**

## 1. 工作边界和依赖关系

- 仓库：`tuziyelang/EnglishStrike-Unity`（私有）。
- 不可改动的基线：`feature/hud-touch-integration` @ `5df76a2cee0731a58810a056a99b2482bcf8aed2`。
- 新增隔离分支：`integration/restart-hud-cloud-audit-20261027`。
- Pull Request 仅指向 `feature/hud-touch-integration`，不直接指向或合并 `main`。
- 玩法与 UI 依赖链：PR #5（修复暂停 / Muse UI）→ PR #6（5题听音射击）→ PR #9（HUD 与触控实际接线）。这几个 PR 均未因此被合并。
- 云构建的 `Assets/EnglishStrike/Editor/CloudBuildPrepare.cs` 在审查开始时已存在于 HUD 基线，且原始 blob SHA 为 `d7053e2c03759bdab69b19c122458eff067ae4c1`；与此前构建分支相同。**不重复 cherry-pick 或覆盖旧构建补丁。**
- Unity 版本仍固定为 `6000.3.22f1`，UBA Pre-Export Method 仍为 `EnglishStrike.Editor.CloudBuildPrepare.PrepareAndroid`。
- 构建目标仍为 Android / IL2CPP / ARM64 / APK，非 AAB。Auto-build 不在此提交中开启。

## 2. 实际修改

### A. 测试场景异常路径恢复

文件：`Assets/EnglishStrike/Editor/ProjectBuilder.cs`。

原先 `GenerateForTests()` 仅在 `GenerateScene(NewSceneMode.Additive)` **正常返回**后记录新场景。若生成过程在新建场景之后、保存场景或返回之前抛出异常，`finally` 内的 `generated` 仍为默认值，不能关闭未保存的临时 additive 场景，进而可能污染 Test Runner 的 bootstrap 场景状态。

修订为先记录进入时所有已加载场景，在 `finally` 恢复原活动场景后，关闭本次新增的场景（即使尚无保存路径）。保持正常 Build / `Generate()` 流程不变。

**校验范围：**源码路径和差异已检查。异常路径能否在目标 Unity Editor 环境中正常运行，仍待 Unity 测试；此次不声称已解决历史云端卡死的全部原因。

### B. 构建前的英语资源门槛

文件：`Assets/EnglishStrike/Editor/CloudBuildPrepare.cs`。

`PrepareAndroid()` 在检查完 Unity 版本与 Android 工具链、切换工程目录后，新增 `ValidateListeningAssets()`：

1. 确认 `Resources/welcome-unit1.json` 和 `Resources/listening-rounds.json` 可作为 Unity TextAsset 导入，且 schema 合法。
2. 检查学习短语 ID 唯一，复用现有 `ListeningDeck.Validate` 对三选项、答案和文案的规则。
3. 对每一道训练题，验证提示音是 `Resources/Voice/*.wav` 的受控路径、非 `NOT_RECORDED`，且其 AudioClip 能由 Unity `AssetDatabase` 加载并且长度大于 0.1 秒。
4. 任何验证失败均抛出 `BuildFailedException`，阻止继续制作可能听不到英语提示的 APK。

**限制：**这验证的是 Unity 资源导入与配置，不是实际扬声器播放质量；也不会自动修复缺失语音或更改题库。

### C. 对应 Unity 测试定义

文件：`Assets/EnglishStrike/Tests/EditMode/HudResourceTests.cs`。

增加 `CloudPreExportRejectsMissingOrUnimportedListeningAssets`，用于在真实 Unity EditMode 中调用相同资源预检查；尚未执行，不能记为通过。

## 3. 此次确实执行的离线核查

使用 GitHub 上固定提交对应的源码、JSON、Git 树和 compare 结果检查：

- 5/5 道英语训练题都指向现有短语与可供判题的三选项，正确答案包含在选项内。
- 5/5 道必需的题目提示音对应 `Assets/EnglishStrike/Resources/Voice/*.wav` 文件及 `.meta`，`audioStatus=RECORDED`；Git Tree `truncated=false`。
- `EnglishStrike.Editor.asmdef` 引用 `EnglishStrike.Runtime`，EditMode 测试程序集引用 `EnglishStrike.Editor`。
- 资源检查入口、APK 标志和异常恢复代码已存在于 GitHub 提交中。
- GitHub compare：独立分支基于 HUD 固定提交，原始 3 个文件修改均为 `modified`，没有删文件。（加入本报告后会增加这一篇文档。）

**以上为静态/仓库检查**，并非 Unity C# 编译、Editor 测试或真机测试。未发现需要擅自修改现有语音 WAV 的证据，所以没有覆盖音频资产。

## 4. 下一次测试门槛（需要用户单独批准，避免云端费用）

1. 在合法激活的 Unity `6000.3.22f1` 环境导入**本独立分支**；保存完整 Console 与 Editor.log，首先检查 C# 编译和包导入。
2. 运行 EditMode，重点检查新增预检、现有资源导入与纯逻辑测试；保留 XML 与失败堆栈。
3. 运行 PlayMode，确认 Test Runner bootstrap 场景保留，三台带词牌的机器人可在 NavMesh 移动，五题的音频门槛、错误重试、奖励去重、存档恢复与触控状态正确。
4. 若测试失败，先修复明确日志错误；**不得**把定义了测试写成通过，更不能因静态检查成功就触发 APK。
5. 以上通过且用户批准额度后，再由**一次手动 Unity Build Automation**构建 APK，并在一加安卓真机实际检查安装、触控、语音、帧率和存档。

## 5. 尚未解决、不得误报为成果

- 整个工程完整 Unity/C# 编译 **未执行**；没有证据证明零编译错误。
- 当前生成的 `CombatLab` 仍是灰盒测试场，不代表武汉写实地图已整合；黄鹤楼/蛇山独立美术 PR #8/#10/#11 不在本分支修改范围。
- 云端历史 PlayMode 卡顿/失败的根因尚未用此次补丁重测确认；`ProjectBuilder` 的异常清理属于可复现源码风险修复，不是验收成功结论。
- `main`、原 HUD 分支、云端配置/构建、已有 `.meta`、语音资源和用户存档均保持原状。

## 6. 审核与后续

合并策略：保持 Draft，审阅差异与真实 Unity 测试后才考虑合并回玩法工作分支。**禁止自动合并 main，禁止自动启动付费云构建。**

供人工检查的关键文件：`CloudBuildPrepare.cs`、`ProjectBuilder.cs`、`HudResourceTests.cs`。执行日志和 Unity Test XML 仍待取得。
