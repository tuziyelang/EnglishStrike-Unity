# Issue #4：五题听音射击闭环

## 本次来源和边界

- 分支 `feature/issue-4-listening-combat` 基于 PR #5 的 `fix/issue-3-pause-muse-ui` / `c5ca621352a57223640db737096cf5054b3b3db7`，PR 也以该工作分支为目标。保留 Muse HUD、浮动摇杆、布局编辑及暂停修复；不合并 PR #5/main、不改原开发分支。
- 仍使用 CombatLab 场景、现有程序机器人和 Toby WAV；没有重新建游戏、没有网页版本、没有新增地图/模型/付费素材。
- 以下是代码实现和预期验收流程，不是已观察到的 Unity/手机运行结果。本环境没有 Unity Editor 和 dotnet，不能声称已完成可玩验收。

## 五题与演示操作（待实际运行验证）

1. 进入未完成存档后，Toby 播放 **Good morning!**。三个移动机器人标牌分别显示 Hello!、Good morning!、Goodbye!。移动、右区拖动瞄准、FIRE 打中机器人身体，文字本身不是物理命中区域。
2. 先射 Hello!：显示 **Try again: Good morning!** 并重播 morning.wav，同一题仍可继续；Hello 机器人不扣血、不被移除、不发 XP，错题记录变为 incorrect=1、lastWrongAnswer="Hello!"。
3. 再射 Good morning!：命中标记和火花、目标短暂消失，播放正确英语，+25 XP，correct+1，随后进入下一题。
4. 后续依次为 Good afternoon!、Goodbye!、Hello!；最后 Toby 问 **What's your name?**，须射 **My name is Tutu.**，不是射问题原文或 Goodbye!/I'm fine.。
5. 五题首次完成共 +125 XP，然后显示完成菜单。正常重载不会重复发奖；明确选择 NEW TRAINING RUN 才开始新的训练尝试，保留历史 correct/incorrect、XP 与最佳连击。
6. 重播与“? ON/OFF”只是听音/字幕辅助，没有提交答案按钮；严格听辨可关字幕提示。没有任何点击即计正确的路径。

候选每轮随机排列，并避免连续两题把正确答案放在同一个机器人上；判题始终用 questionId / answerId，不依赖机器人左右位置或模糊英文匹配。识别题要求命中听到的原句；姓名题要求命中正确回复。题目在 Resources/listening-rounds.json 中，文字及音频均引用现有 welcome-unit1.json 短语，不复制教材文本。

## 实现

- `ListeningCombatModel`：不依赖 Unity 的规则状态机，VoicePrompt → AwaitShot → WrongFeedback/CorrectFeedback → 下一题/Complete。每轮使用新 token，同一有效子弹 ID 去重；暂停、音频未完成、旧 token、非选项命中全部忽略。
- `ListeningCombatDirector`：复用既有场景中的三个机器人，配置独立 NavMesh 横移巡逻，并绑定世界坐标英文 TextMesh 词牌。其余旧战斗机器人在本训练模式中停用；通用战斗 AI 实现仍保留，但答题机器人不向孩子开枪。无新美术或地图依赖。
- `Weapon`：保留原弹药、后坐力、开镜和枪口遮挡规则；真实相机射线先找到 EnglishTarget，再报告答案。选项命中不进入 Health/击败奖励逻辑。错射不播放正确命中特效，墙/空射不作答；暂停时连 Fire 方法入口也拒绝射击。
- `EnglishTarget`：持有当前 round token 和 answerId，标牌跟随机器人并朝向相机；正确反馈阶段只隐藏身体、标签和命中 Collider，下一题重新绑定，错误不会造成永久移除或软锁。
- `VoicePlayer`：复用现有真实 WAV，检查资源/音量/AudioSource 是否启动。提示音未完整播放、缺资源或静音时，状态保持未就绪、不能计答题；恢复音量/资源后点重播。暂停时音源一起暂停并在 Continue 后恢复。硬件扬声器是否确实可听仍需设备验证，软件播放状态不是听感证明。
- `GameSession/GameHud`：删除旧问候/姓名的 onRespond → CompleteObjective → correct=1 逻辑；底部字幕条仅保留重播和提示开关，顶部显示题目进度与连击；暂停菜单增加语音音量。上一阶段布局编辑和移动/瞄准/开火/换弹等操作保留。
- 弹药完全用完时补训练备用弹药并换弹，避免长期错射导致无解；这不是 XP 奖励，不改变题目或英语记录。

## 存档与兼容

- 继续使用原 checksum/备份存档及 schemaVersion=1，新增可缺省的 `listening` 字段；旧 XP、英语记录、已击败 IDs、原 extracted 字段不删除。首次进入此训练模式回到入口附近，防止旧撤离位置离新目标太远。
- 新的学习项使用 `listen-morning` 等 questionId，旧版靠按钮获得的 morning/name_question 等 correct 不会跳过射击题，也不会被抹除。
- 同一次保存载荷包含 WordProgress、已完成 questionId、XP、连击和下一题 ID。正确反馈中途退出，恢复后从第一道未完成题重新播音，不再领上一题奖励。错题保存后仍是同题并保留错误表达；进度恢复不会把未播放音频当已完成。
- 重载始终重新播放当前提示，旧回合 token 无效；明确新训练会新建本次完成清单，同时保留累计学习记录和最佳连击。

## 实际验证状态

- 已运行 `python Tools/verify-listening-content.py`：五题、唯一选项、教材映射、7 个实际引用 WAV 的 RIFF/PCM 参数和非空数据校验通过。完整记录见 Logs/listening-content-check.json。这不是 Unity 资源导入或听感测试。
- 程序集 JSON、工程 XML、冲突标记、GUID 和远端树/哈希检查另见 Logs/listening-test-status.json 及 PR。
- 已准备 **41 个 EditMode + 14 个 PlayMode 用例**。上一阶段操作/布局/焦点测试继续保留，六敌人和点击答题相关预期改为三机器人及无按钮判分；新增规则、真实 Weapon 射线、错射纠正、五题完成/恢复、墙/空射、静音、暂停和三指回归。
- 新增 .NET 8 逻辑探针 Tools/ListeningModelProbe.csproj，直接编译实际 ListeningCombatModel/SaveData 源码，不用 Unity stub。原 CoreModelProbe 工程也补齐新增类型依赖。尝试执行时 dotnet 不存在（退出码 127），因此 **没有 C# 探针通过结果**。
- 未执行：C# 完整编译、Unity EditMode/PlayMode、音频设备试听、NavMesh/词牌实际画面、录屏、真机、APK 构建。C# 语法解析器安装也失败；未把文件检查声称为语法解析或编译通过。本轮不设置自动 CI/Unity Cloud 构建。

## 用户批准后交给 Muse 的验证步骤

1. 审查 PR 精确 SHA 后才安排构建；不自动合并，不触发 #10，不修改已成功运行的 #7 基线。由用户批准、Muse 统一触发 Unity Cloud。
2. 使用 Unity 6000.3.22f1 导入完整仓库，运行 EditMode 和 PlayMode（保留测试失败阻断及 XML/完整日志），先解决实际编译/播放问题。无音频输出的 CI 若播放检查失败，应报告原因，不能绕过音频门控宣布玩法通过。
3. 检查 ES_LISTENING_ROUND / ES_LISTENING_AUDIO / ES_LISTENING_HIT 和现有暂停日志；确认三机器人均有可达 NavMesh、持续横移、标签可读不遮准星、射线命中标签对应的身体。
4. 每题分别验证错射、重播、再射正确；检查 XP、连击、错题文本、奖励只记一次。第一题错射 Hello! 与最后姓名回复题必须实测。
5. 正确反馈期间、错射纠正期间分别切后台/强制退出后恢复，核对题号及存档记录。暂停时不耗弹不计分；移动+拖动瞄准+开火三指共存，不弹暂停、不残留输入；旧布局编辑/换弹/音量继续回归。
6. 语音文件缺失/音量为 0 时不得判正确，恢复后重播再答；字幕可关，未出现大面积选项窗口。真机测试成功后才确认本阶段可玩闭环完成。

开发机可用 .NET 8 时另运行：`dotnet run --project Tools/ListeningModelProbe.csproj -- /实际仓库路径`。它验证真实 C# 规则和存档载荷，仍不能代替 Unity 物理、音频和安卓测试。
