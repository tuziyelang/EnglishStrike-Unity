# Muse Assets - 素材说明

## 分支
`feature/muse-assets` — Muse 负责的视觉/音频素材分支

## 已交付（真实文件）

### 语音素材（26 句）
Toby 指挥官的英语台词，WAV 格式，Unity 可直接导入。
- 位置：`Assets/EnglishStrike/Audio/Voice/`（待上传二进制文件）
- 生成脚本：`Assets/EnglishStrike/Audio/Voice/generate-voice.sh`
- 内容：Welcome Unit + Unit 1 的 26 句课本英语（Hello! / Good morning! / What's your name? 等）
- 语音：Helio（清晰友好的男声），语速正常，适合 8 岁儿童
- 授权：TTS 生成，无版权问题

**注意**：WAV 二进制文件无法通过当前推送工具上传。获取方式：
1. 运行 `generate-voice.sh` 重新生成（需 TTS 工具），或
2. 联系 Muse 获取已生成的文件包

### 课本内容库
- `Assets/EnglishStrike/Resources/welcome-unit1.json` — 26 句对话、21 个指令、7 个人物，全部来自用户课本照片转录

## 无法交付（明确说明）

### 3D 模型文件（.fbx / .obj）
**做不到**。我的图像生成只能出 2D 效果图，无法生成真正的 3D 模型文件。
- 机器人、枪械的 3D 建模需要：(a) 美术外包，(b) 购买现成资产（如 Unity Asset Store 的机器人包），或 (c) 继续用代码程序化生成（当前方案）
- 我已用代码在 `ProjectBuilder.cs` 中程序化生成了详细的机器人/枪械/场景（见 `feature/milestone-b2-visual-upgrade` 分支），这是目前可行的最佳方案

### PBR 贴图套装
**部分能做**。我可以生成单张 2D 纹理（PNG），但做不出完整的 PBR 套装（albedo + normal + roughness + metallic）。
- 建议：继续用代码生成的程序化材质（已在 ProjectBuilder.cs 中实现），或购买现成 PBR 材质包

### 专业音效（枪声、爆炸等）
**做不了高质量版本**。TTS 只能做语音，做不出好的枪声/爆炸音效。
- 建议：使用免费音效库（如 Freesound.org，CC0 授权）或购买音效包

## 给 Codex 的整合说明
1. 语音文件放入 `Assets/EnglishStrike/Audio/Voice/` 后，`VoicePlayer.cs` 会自动加载（`Resources.Load<AudioClip>`）
2. `welcome-unit1.json` 的 `audioStatus` 字段可从 `NOT_RECORDED` 改为 `RECORDED`
3. 不要修改 `feature/muse-assets` 分支上的功能代码

## 授权说明
- 语音：TTS 生成，原创，无第三方版权
- 课本内容：用户自有教材照片转录，仅用于个人教育项目，不公开发布
- 代码生成的模型：程序化生成，原创
