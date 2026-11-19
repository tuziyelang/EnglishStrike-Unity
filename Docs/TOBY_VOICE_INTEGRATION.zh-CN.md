# Toby 语音整合记录（2026-10-19）

## 基线与协作

- 用户/Muse 报告已试玩成功：Unity Cloud 构建 #7，提交 `52fb9771f28a490b7f64a73fc25988359937015f`，versionCode 7，包名 `com.englishstrike.training`。这是用户提供的设备验证信息，本次没有重新进行真机测试。
- 本次基于独立整合分支的 `b950b5c1e83ed9f2e82350e93b45302d0424434a`；已包含 B2 的 `315d760e`。不修改 main、Muse 分支或 `Assets/EnglishStrike/Audio/`。
- Muse 通过用户上传的 Toby 语音包交付 26 个 WAV。原始生成脚本与说明存放在 `Docs/Muse/`，仅作来源记录；未运行生成脚本。原说明中“放进 Audio/Voice 可由 Resources.Load 自动加载”不正确，以本记录为准。

## 实际接入

- 26 个短语对应 `Assets/EnglishStrike/Resources/Voice/<id>.wav`，更新 JSON 的 audioPath 与 audioStatus；21 个未交付音频的指令仍标为 NOT_RECORDED。
- 移除所有 WAV 前置的 37 字节 ID3 标签，标准化为 RIFF/WAV。保留原始 RIFF 数据及 .meta GUID；逐文件验证标准化前后的 FFmpeg 解码 PCM 完全一致。原始和导入文件的 SHA-256 见 `Logs/toby-voice-audit-20261019.json`。
- 音频为 24 kHz / 单声道 / 16-bit PCM，总长 26.52 秒。未人工听审或转写，不能据此保证台词发音和音色质量。
- 保留缺失/未录制音频的回退。新增全部短语资源加载测试，并修正 EditMode 测试显式调用 Load，避免依赖运行时 Awake。
- 26 个音频仅代表可调用资源，不代表 26 个英语任务已经设计或完成；当前任务仍为问候和姓名交互。

## 验证范围及下一步

- 已完成：ZIP CRC、WAV 格式和完整解码、非静音检查、PCM 一致性、26 个 JSON 路径匹配、GUID 唯一性检查。
- 未完成：Unity 导入/完整编译、EditMode/PlayMode 实际执行、Unity Cloud APK 构建、签名验证、设备试听和玩法回归。本环境未发现 Unity Editor，当前无法连接 Unity Cloud；GitHub 连接器可用不等于 Unity Cloud 已授权。
- Unity Cloud 项目：`715ca087-69f1-47b1-b0b4-8b69716abf45`，目标 `Default Android`。构建必须指定本次整合分支和提交，Unity `6000.3.22f1`，ARM64 / IL2CPP / APK，Pre-export `EnglishStrike.Editor.CloudBuildPrepare.PrepareAndroid`，保留测试失败阻断。
- 使用与 #7 相同的签名身份及包名，并设置高于已安装版本的 versionCode（至少 9，且需核对后续构建是否已使用更高编号），避免卸载丢失存档。保留 #7 APK 和构建记录，不替换为未经验证的产物。
- 构建后保留 Unity/Gradle 日志、测试 XML、提交 SHA、构建编号、APK SHA-256 和签名结果；再设备验证问候/姓名/重播、音量、移动瞄准射击换弹、敌人 AI、暂停恢复和存档升级。

## 素材来源

Muse 声明语音由 TTS 生成，脚本标注 Meta Shortwave / Helio。原说明中的“无版权问题”为交付方声明，本次没有独立核验服务条款或取得额外授权证明。保留原始来源说明，不将它视作已核实的授权结论。
