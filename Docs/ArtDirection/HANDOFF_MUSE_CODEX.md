# 给 Muse 与 Codex 的正式美术开发交接

**2026-10-20更新：原始文件已就绪，无需用户中转。** 仓库 `tuziyelang/EnglishStrike-Unity`，分支 `feature/art-direction-catalog-20261019`，草稿 PR #8；武汉技术审查 PR #7 保持独立。

## 全部文件都在 GitHub

`Docs/ArtDirection/Originals/` 已实际包含且校验通过**9张初始资料（5张概念图+2张武汉氛围图+2张旧画面对比截图）和4张专用3D建模参考图**。文件清单、路径和SHA见 `Docs/ArtDirection/manifest_sha256.json`。

请直接从该分支读取原始PNG/JPG。原先关于“仅有文字清单”“必须向用户索取ZIP”“Muse可能需要访问ChatGPT文件库”的表述**全部作废**。

## 开发优先顺序（先解决游戏画面）

1. **可用安卓HUD及英语听音题卡**：按 `01_Approved_Game_Art/04_Android_FPS_HUD_English_Learning.png`、整体FPS图重建摇杆、射击/换弹/跳跃、生命/护盾/弹药及可交互听力卡。使用真实Unity UI/TextMeshPro，布局避开主要射击视野，兼容安卓触控。
2. **枪械接入接口**：ES-AR01 概念图和 `04_3D_Modeling_Refs/ES_AR01_rifle_*reference.png` 是外观标准。先完成武器模型挂载点、缩放/瞄准/后坐、枪口和动画接口，不能用方块枪宣称3D美术已完成；模型未就绪就明确标记placeholder。
3. **机器人接入接口**：G-03概念图和 `04_3D_Modeling_Refs/G03_robot_*reference.png` 为外观基准。要求红色胸口弱点、可识别机器人轮廓、受击反馈和后续骨骼/动画接口，保留旧AI行为。
4. **武汉视觉样板**：从现有OSM武汉地图的小区域提升道路材质、地面、建筑轮廓、URP灯光、雨夜/暮色氛围；`WuhanPhotoMood/` 两图是气氛参考，不是空间测绘依据；不得用虚构基地假冒真实武汉。
5. **升级对比**：以 `03_Current_Game_Before_Screenshots/3043.jpg` 和 `3044.jpg` 为旧效果对照，交付后必须展示真实Unity或APK截图并标明来源。

## 责任与验收

- **Muse负责**：继续Unity HUD/听力UI落地、武器/机器人挂载逻辑、局部场景材质与光照，以及合法可用的模型资源的导入接口。无需自行声称能够从概念图完成复杂3D建模。
- **Codex负责**：审查代码、功能兼容性和Unity验证方案，独立记录编译/测试结果及缺陷；不要仅把Python检查当作Unity运行成功。
- **AI建模或合规模型文件**：实际的GLB/FBX、纹理、授权证据需要后续交付。2D概念图不能代替3D模型；不得拿简单Cube或整幅平面图贴屏冒充成品。
- **安全边界**：本阶段不改稳定main、CombatLab的核心射击与存档功能，不合并现有PR，不触发Unity Cloud或收费建模任务。不得伪造实际运行/截图。
- **完成证据**：每个里程碑给出源码分支/commit、Unity实际资源路径、输入参考图名称、实际可运行截图、遗留缺口。

**从现在开始，所有后续美术参考图优先直接提交GitHub美术分支，再让Muse/Codex读取。请勿再要求用户重复中转。**
