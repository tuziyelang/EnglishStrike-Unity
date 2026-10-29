# English Strike：Maul 写实机甲候选资产（2026-10-29）

**状态：已经获得可实际旋转、带PBR纹理的GLB并在Chrome WebGL上成功渲染；Unity工程中有手动导入/安全回退的源码，尚未运行Unity导入、PlayMode或安卓APK。此候选并非已正式通过用户指定画质验收。**

## 为什么本次改变路线

用户已对之前方盒Sentry/Drone/XR24模型明确表示不满意，要求达到最初真实军事+科幻的效果图风格。本次不再靠程序堆方块：从授权清晰的真实3D资源库中选取一套完整几何与表面材质。真实Chrome浏览器视角已检查，明显比2,328三角面的旧Sentry A1更接近军事机甲视觉，但仍不等于Unity的最终游戏画面。

## 源模型、授权、改动说明

- 原资产：**Maul**，属于 `Humanoid Robot Pack v1.0.0`，作者 **Sotudios**。
- 资产来源：<https://sotudios.com/Assets/Humanoid-RobotPack/>
- 原始下载：<https://sotudios.com/Assets/Humanoid-RobotPack/downloads/humanoid-robot-pack-v1.0.0.zip>
- **授权：Creative Commons Attribution 4.0 (CC BY 4.0)**，允许商业使用和修改，但必须保留：`Humanoid Robot Pack by Sotudios`、来源、<https://creativecommons.org/licenses/by/4.0/> 和下述修改说明。若正式入游戏，应在游戏credits中署名。
- 官方原包含8个角色、未绑定骨骼的FBX源、Mixamo用OBJ、2K四通道PBR纹理。**本次只选择Maul，不将全部8个模型自动加载进游戏。**
- 原包总长188,688,046字节，SHA-256：
  `4808a040170c25c2bc01e6dc3b3235f6de89571e21776f7d260687b198013911`
- 嵌套 `mixamo-ready/maul-mixamo-ready.zip` SHA-256：
  `9c41299c5cab306a0f049e94d29e955846a24783879d9117ec29a31b0628957f`
- 可供Unity原生导入的完整OBJ（对应Mixamo准备版）约**24,999个三角面、45,095个顶点记录、1.85米高**。其SHA-256：
  `484239d987dff8f2abc9ac83ecf5c8aa0f68b0707416d43e09b5c40dcd81bc52`
- 对应纹理：`maul_basecolor.png`、`maul_normal.png`、`maul_metallic.png`、`maul_roughness.png`，原始2048×2048。导入后Unity Android纹理最大边1024，并生成符合URP Lit的金属光滑度mask（**R=金属度、A=255-粗糙度**），不混淆Unity的smoothness/roughness概念。
- 预览GLB修改项：从原OBJ的UV坐标组装网格，颜色、法线贴图缩小为1K，roughness/metallic打包为GLB标准PBR metallicRoughness（G=roughness/B=metallic）。**不含骨骼或动画**。经实际Chrome WebGL2/model-viewer加载成功。
- 预览GLB SHA-256：`ad3a5f2891020933c0f59014fea3cb09ebd023576b65e641a49ab8693dd7f1e3`；大小6,220,976字节。
- 本次GLB已作为单独可下载的资源保存在Higgsfield用户媒体空间，供 <https://english-strike-model-preview.vercel.app/> 展示。该网页有显著的版权署名和许可证链接。

## 实际工程代码

- `Assets/EnglishStrike/Editor/MaulPbrArtImporter.cs`：
  - 只能开发者主动运行菜单 `English Strike > Art > Experimental > Install Maul PBR Robot (CC BY 4.0, 180 MB download)`，有二次确认；
  - 不改主游戏场景或碰撞器；先下载并校验原包文件长度/SHA-256，读取固定ZIP路径，校验嵌套OBJ/MTL、四张纹理和版权LICENSE的真实哈希；
  - 从无骨骼OBJ建立原生Unity模型、URP Lit材质、归一化的移动端1K贴图和实验性Prefab；
  - 输出在 `Assets/EnglishStrike/Generated/HighFidelityMaul/`，属于可重新生成的编辑器素材（被gitignore排除）；不自动并入当前CombatLab。
- `Assets/EnglishStrike/Editor/MaulPbrVisualPreview.cs`：
  - 仅当开发者已生成场景并选中现有Sentry后，运行菜单 `English Strike > Art > Experimental > Preview Maul PBR on Selected Sentry (No APK)`；
  - 验证目标是Sentry、源OBJ三角面数和URP材质后，才隐藏原低模MeshRenderer；
  - 原 `EnemyBrain`、`EnglishTarget`、Colliders、枪口、射击判题/错题存档均不替换或移动；
  - `WuhanCombatSilhouettePass.RestoreImportedVisuals` 有Maul实验预览的回退步骤。
- `Assets/EnglishStrike/Tests/EditMode/MaulPbrArtImporterTests.cs`：离线测试材质通道映射、授权地址和试验模式；**仅提交了测试定义，没有执行Unity Test Runner**。

## 当前严禁误报的项目

- **没有Unity Editor可用，未编译/运行新C#，没有真实Unity渲染、没有Android APK或性能数据**。
- 浏览器预览成功仅能证明独立GLB网格、贴图与WebGL管线可显示，不代表该模型在Unity自动导入成功，也不保证其骨骼、动画或碰撞对齐。
- Maul现在没有骨骼蒙皮或动作，不能简单取代有战斗动作的NPC；需要后续Mixamo/手工绑定、真Unity测试。
- 初步模型更像写实装甲机甲，是否完全达到用户此前参考图，仍需将它与武汉游戏场景、枪械和光影放在同一实际引擎画面验证。
- **没有Unity Cloud Build、没有付费3D生成、没有触发Codex/Muse、没有修改或合并`main`**。
