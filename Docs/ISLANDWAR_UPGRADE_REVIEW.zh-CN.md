# English Strike 第一轮审查与升级计划（2026-10-18）

## 证据与边界
审查基线：main 19530419993d58a3790917d7aededa01cc5c7461；构建补丁 95369bfd67bddb4add0da89da642151a4e216094。
PR #1 open、未合并，补丁相对 main ahead 1 / behind 0，4 added / 0 modified / 0 deleted。
新分支 feature/islandwar-hybrid-fps-20261018 从补丁 SHA 创建。未改 main、未合并 PR #1。
已枚举完整 Git tree，读取运行时代码、Editor、测试、Packages、ProjectSettings、Docs、构建工具及历史验证摘要。
Assets 下原有文件及 .meta 均保留；本次只修改构建准备脚本、新增本报告。未下载或复制 Island War 美术、音频或脚本。
GitHub Actions runs=0，补丁提交 check-runs=0；这不能证明 Unity Cloud 无构建历史。
本轮浏览器打开 Unity Cloud 后进入 Google 登录验证，未获得 Unity Cloud 组织、项目、配置、额度或日志，未触发构建。
本轮没有运行 Unity 完整编译、EditMode/PlayMode、APK 构建、签名检查或安卓手机测试。历史 Logs 只能表示历史尝试。
Logs/verification-summary.json 记录的旧环境阻碍为 Licensing IPC、UPM IPC、缺少 Android 模块；不是本轮云端错误。

## 现有实现（源码存在，运行待验证）
- InputRouter.cs / TouchControl.cs / GameHud.cs：独立触点归属，左摇杆、右视角、按住开火、ADS、换弹、跳蹲冲刺、安全区和暂停。
- FpsMotor.cs：CharacterController、重力、跳跃、蹲下防顶、速度档、镜头后坐力与临时脚步。
- Weapon.cs / AmmoState.cs / CombatFx.cs / Health.cs：弹药换弹、持续射击、准心射线及枪口遮挡、基础扩散、枪模位移动画、池化弹道火花、命中标记。
- EnemyBrain.cs：巡逻、视线检测、追踪、攻击、横向躲避、受击和击败。Drone 仍使用地面 NavMesh，只是视觉悬浮；没有真实飞行寻路或战术掩体。
- SaveData.cs / SaveRepository.cs / GameSession.cs：校验、临时写、备份、位置/生命/弹药/经验/敌人状态/设置。英语统计只有字段，未形成任务系统。
- ProjectBuilder.cs：CombatLab 灰盒、6 敌人、URP、NavMesh、撤离；并非 10–15 分钟正式首关。
- Content/welcome-unit1.json 是草稿；正式教材对应、答错纠正、离线英语配音、剧情和 Boss 未完成。
- Tests/EditMode/GameplayTests.cs、Tests/PlayMode/CombatIntegrationTests.cs 已有测试；存在测试文件不等于执行通过。
- 原生音频和所有 TEMP 模型继续按 Docs/ASSETS_AND_LICENSES.zh-CN.md 标记占位。

## Island War 具体分析及复用决策
参考仓库 https://github.com/OrkhanElchuev/Island-War ，审查时树 SHA：ed1380008feb2745b12e2cbbfb99065da93026e7。
- Assets/Scripts/PlayerMovementController.cs：左摇杆与独立触摸视角接入 RigidbodyFirstPersonController，Animator Horizontal/Vertical/IsRunning。可借鉴输入与动画解耦及行走/奔跑转换；现项目保留 CharacterController 和新 Input System，重新接入合法新动画。
- Assets/Scripts/FixedTouchField.cs：把 pointerId 当 Input.touches 数组索引；触点松开也未核对归属。不直接复用，保留现项目基于 PointerEventData 的独立触点方案并加入多指回归测试。
- Assets/Packs/Joystick Pack/Scripts/Base/Joystick.cs：值得复用的是 dead zone、手柄范围、轴限制的设计；属于第三方 Pack，根 MIT 不足以证明该包可再分发。AxisOptions getter 还自递归。现 TouchControl 上自行实现所需行为。
- Assets/Scripts/Shooting.cs：中心射线和命中特效思路可参考；MonoBehaviourPunCallbacks/RPC/所有权/复活强耦合 Photon，不能作为离线枪械组件直接搬入。
- Photon、NetworkManager、房间、大厅 UI、低品质地图、枪模、血液效果、Easy FPS 和 Standard Assets 不移植。
- 没有在上述自有 gameplay 脚本中看到满足本项目要求的离线机器人掩体 AI，不据此声称可复用敌人 AI。
- 本轮实际直接复用的 Island War 源码/资源：0。现有 English Strike 输入、武器、存档、健康和特效组件是主要可复用基础。

## 授权核验
根 LICENSE 为 MIT，版权 Orkhan Elchuev 2024；如以后复制其自有代码，保留完整版权与 MIT 文本。
MIT 不自动覆盖 Packs/AK-47、Desert Environment、PlayerModelsAndAnim/Easy FPS、Joystick Pack、字体、UI 图片、音频、Photon、Standard Assets 等第三方内容。
本轮树中未找到足以确认这些素材可随源码再分发的逐项授权证据，因此均未采用。后续每项记录作者、原始链接、版本、许可文本、署名、修改权、游戏二进制/源码再分发限制。
高品质资源仅使用自制或已核实授权素材。教材句子可做任务语言；不复制教材扫描页、插图或未经授权录音。

## 阶段与受影响文件
| 阶段 | 实际工作 | 主要文件 | 验收 |
|---|---|---|---|
| A | 云端原工程导入、场景生成、完整编译、测试、APK、结构与签名 | Editor/CloudBuildPrepare.cs、ProjectBuilder.cs、Tools/test-unity.sh、verify-apk.py、verify-test-results.py、Packages/manifest.json（仅真实错误时修改） | 真实日志、测试 XML、签名验证和安装 |
| B1 | 摇杆死区、三指移动/瞄准/射击回归、连续开火、蹲姿稳定性、辅助瞄准设置、巡逻/掩体/飞行 AI | TouchControl.cs、InputRouter.cs、FpsMotor.cs、Weapon.cs、GameHud.cs、EnemyBrain.cs、SaveData.cs；新增 CoverPoint/DroneMotor 及测试 | 横屏多指、误触/失焦/暂停、障碍视线、保存重入 |
| B2 | 正式基地模块、枪械手臂、机器人动画、PBR、LOD、分层音效、混音 | ProjectBuilder.cs、CombatFx.cs、FpsMotor.cs、Weapon.cs、EnemyBrain.cs、GameHud.cs；新增美术/音频目录及授权清单 | 替换 TEMP、目标手机帧率/内存/发热记录 |
| C | 黑鹰行动失联基地：抵达→训练→战斗→通信自我介绍→厂区重装→控制中心→Boss→撤离→学习存档 | GameSession.cs、SaveData.cs、SaveRepository.cs、GameHud.cs、Content/welcome-unit1.json；新增 MissionDirector/EnglishDialogue/BossBrain/VoicePlayer | 10–15 分钟完整关卡；准确纠错；离线语音；任务不靠连续选择题 |
| D | 更多地图、教材、装备解锁、每日学习与存档迁移 | SaveData.cs、SaveRepository.cs、GameSession.cs、内容与任务配置 | 退出重入、旧存档迁移、每日进度和错误点统计 |

C 阶段限定 Welcome Unit / Unit 1：Hello、Hi、Good morning/afternoon、Goodbye、How are you?、I'm fine, thank you.、What's your name?、My name is Tutu.，复习课堂指令。教材单元对应仍需核验；超纲词先给简短中文解释。回答归一化不能把错误内容随意算对。
B2 的正式机器人动作、Boss、画面与音效均是待开发，不能由灰盒效果替代验收。

## 本轮实际改动
1. CloudBuildPrepare.cs：校验精确编辑器版本与 Android 模块；关闭 Gradle 工程导出与 OBB 分包，继续强制 ARM64 / IL2CPP / APK，沿用原 PrepareAndroid/Generate 路径。原脚本已关闭 AAB，本轮没有声称修复真实 Unity 编译错误。
2. 新增此审查文档。所有原始 meta、测试和工程文件保留。

## 云构建待执行清单
- 手机登录 https://cloud.unity.com/，进入正确组织与项目的 Build Automation。未确认现有配置前不要另建工程。
- 构建分支 feature/islandwar-hybrid-fps-20261018；Unity 6000.3.22f1，关闭版本 fallback；Android ARM64 / IL2CPP，仓库根目录。
- Pre-Export Method：EnglishStrike.Editor.CloudBuildPrepare.PrepareAndroid；AAB、Export Project、OBB 均关闭。
- 开启 Run project's unit tests、EditMode、PlayMode、test failure fails build。
- PlayMode 测试依赖 CombatLab 已生成：必须检查云端执行顺序。如测试早于 Pre-Export，先完成一次场景准备构建，再在同一工作区运行测试，或按 Tools/test-unity.sh 在云构建机明确先 Generate 再测试；不能以跳过 PlayMode 当验收通过。
- 首次使用 debug signing；不提交密钥。手动触发，保存精确 Git SHA、Unity 版本、完整 Unity/Gradle 日志、测试 XML、APK。
- Tools/verify-apk.py 检查 ZIP/ARM64/IL2CPP，随后构建机用 apksigner verify --verbose --print-certs 验证签名，保存证书摘要和 APK SHA256。该工具当前明确返回 signature NOT_TESTED，不能单独证明签名有效。
- 手机上实际安装/启动，按 DEVICE_TEST_PLAN 记录多指、重载、敌人、存档、帧率和温度。若签名改变导致无法更新，先保护旧存档再处理，不直接要求卸载。
官方配置依据：
https://docs.unity.com/en-us/build-automation/reference/unit-tests
https://docs.unity.com/en-us/build-automation/basic-build-configuration/overview
https://docs.unity.com/en-us/build-automation/advanced-build-configuration/overview
