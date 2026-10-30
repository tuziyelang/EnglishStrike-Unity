# English Strike｜G03 实际法线贴图与UV补齐实验（2026-10-30）

## 实际操作（不是概念效果图）

本轮读取了 GitHub 私库现有 Draft PR #14 / #16，继续使用此前已有的真实 G03 Blender 场景，而不是生成一张假3D图。3D Jutsu 项目：<https://higgsfield.ai/3d-jutsu/83155412-bc6d-454c-9350-92860ca5a3ed>，**revision 10 → revision 11**（操作 `es_g03_rev11_uv_tangentnormal_20261030`）。不修改原有274个Mesh的顶点/面数量：

- 发现 **96/274** 个Mesh没有UV。对这96个Mesh执行Blender Smart UV Project；已有178个Mesh的UV保持原样。提交后 **274/274** 个Mesh均有UV。
- 使用确定性的周期函数生成**实际的512×512切线空间微表面法线PNG**，打包进Blender文件，链接到9种真实Principled BSDF材质的Normal Map节点（强度0.24）。这是**新生成的可移植贴图**，不是把原有Blender Noise/Bump节点无损烘焙；原有程序化粗糙度尚未烘焙。
- 实际Blender EEVEE从 `CAM_G03_StudioFront` 渲染480×600图片；本目录 `RenderEvidence/ES_G03_rev11_actual_blender_20261030.jpg` 为真实渲染证据，**不是Unity或安卓截图**。画面仍明显偏风格化，不满足此前认可的写实军事+科幻目标。
- 已从revision 11导出真正GLB（3,939,608字节），独立读取GLB二进制验证：274个mesh、50,304三角面、274个mesh有TEXCOORD_0、11种材质、9种材质含`normalTexture`、1张实际嵌入PNG。没有把“有几何”误判为“达到画质”。

## GitHub中可供Unity使用的真实资产

- `Assets/EnglishStrike/ArtSource/Combat/HighDetailG03/ES_G03_TileableMicroNormal_256.png`：将实际Blender 512贴图缩小为256×256的**安卓实验版RGB法线PNG**，103,807字节，SHA256 `04a8e10311df59e6db795235c3b368200fbcb631c56a461e2ecf5da077b69a95`。保留对应Unity .meta，原图在Blender rev11。
- `G03TacticalPbrPalette.cs` 新增源文件SHA256验证、Unity NormalMap/Non-Color/mipmap导入与URP Lit `_BumpMap` / `_BumpScale=0.24` / `_NORMALMAP`，只为显式G03实验预览创建新材质变体，不改变已有标量材质。
- `SentryG03VisualPreview.cs` 在真实Mesh的UV非退化时才启用微表面法线材质；没有UV的Mesh继续用原标量PBR材质，避免直接给退化UV强行套法线贴图。
- `tools/verify-g03-rev11.py` 使用Python标准库独立校验导出GLB真实几何/UV/嵌入PNG/法线材质和GitHub PNG的字节SHA256。**实际运行通过**。Unity NUnit新增2项测试定义，尚未在Unity执行。

## 风险、未完成项

1. GitHub现有G03 OBJ仍是早期源文件，UV覆盖不完整；Blender revision 11 的UV补齐已保存在其独立GLB/Blend，不应宣称现有Unity OBJ已自动升级为rev11的UV。Unity预览只在检测到有意义UV的网格上尝试使用法线贴图。
2. **未执行Unity 6.3编译、Unity原生OBJ导入、URP实际材质截图、Android FPS测试或APK构建**。无付费生成、Muse、Codex、Unity Cloud Build，也没有合并main。
3. 9种材质共用一张可平铺微法线，只有微观凹凸，不是完整高质量PBR贴图集；机器人仍偏风格化，枪械、无人机、黄鹤楼和武汉街景也未全部达标。不能以本次提交替代最终验收。

本变更在独立Draft PR内，正常游戏ProjectBuilder不启用它；保留旧资源、旧材质和恢复入口，可回滚。
