# English Strike G03 高细节机器人：实际源网格导入交接

日期：2026-10-28。**状态：高细节3D几何已入Git，但尚不是用户认可的写实成品，也不是已通过Unity测试的战斗角色。**

## 与网页低模的区别

- 网页预览的 `ES_Sentry_A1.obj`：2,328个三角面，是低保真占位模型，画面明显不符合用户要求。
- 本文件对应的 **G03** 候选来自用户已有私有 Blender / Higgsfield 3D Jutsu 项目 `83155412-bc6d-454c-9350-92860ca5a3ed` 的 **revision 8 几何**，不是第三方盗用资产，也不是只出效果图。
- 真实GLB与OBJ检查：**50,304三角面**、274原始网格组、25,650个去重坐标、26,828个法线、11种实际使用的MTL分组；原始三维包围尺寸约2.282×3.239×0.991米（X/Y/Z），**原尺寸高约3.24米，不等于游戏里正确角色尺寸**。
- Blender revision **9** 的可编辑工程增加18个金属、漆面和陶瓷材质的程序化微表面粗糙度/法线变化，保留原274个网格。已用原机位渲染：材质略有提升，但**整体仍偏风格化机甲，离用户确认的照片级军事科幻效果图有明显差距**。无照片贴图可交付；程序化节点不能直接作为Unity PBR贴图迁移。因此Git源OBJ刻意标记为rev8几何及MTL颜色，不能冒充rev9完整材质烘焙。
- **全新Git真实二进制资源**：`Assets/EnglishStrike/ArtSource/Combat/HighDetailG03/ES_Sentry_G03.obj.gz.part01` 至 `part08`（共8个文件，前7个各89,700字节，最后87,779字节），包含无损压缩的真实OBJ网格；相邻有 `.mtl`、`manifest.json` 和跟踪的 `.meta`。
- GitHub远端逐个校验每一分段的Git Blob SHA，与本地压缩文件的Git对象SHA**全部匹配**。合计715,679字节；压缩SHA-256：`758ad9727c301c9086a6ebc06362e3fce85a9293813b9936230fc04156d40174`；解码后3,156,914字节，SHA-256：`aaa15dd9ceb3955cb818c4bb9954772e95a0f3e733e4870cdbba07be1c9ee40f`。

## Unity 6.3 中的安全导入路径

- 新增 `Assets/EnglishStrike/Editor/SentryG03SourceAssembly.cs` + meta。
- 菜单：`English Strike → Art → Experimental → Prepare Detailed Sentry G03 OBJ (No Scene Changes)`。
- 该入口先用 SHA-256 校验8份二进制及解压后的原始OBJ，检查50,304个三角面和11种材质，然后**按照来源材质进行合批**，把274个原始组重组为约11个材料组的OBJ，写到 `Assets/EnglishStrike/Generated/HighDetailG03/ES_Sentry_G03_Batched.obj`，旁边生成 `.mtl` 并调用Unity的原生OBJ导入器。
- 面索引和原始法线不改，预期减少独立MeshRenderer数量；**真实Unity中最终Renderer/DrawCall数量及颜色必须以Unity ModelImporter输出为准**，没有性能数据不得声称优化已经生效。
- 另有仅供开发者使用的菜单 `English Strike → Art → Experimental → Preview G03 on Selected Sentry (No APK)`：只在场景中选中原来的Sentry才会试用高细节模型。会验证导入后的三角面数，按约0.65倍率临时放置，禁止新增Collider，保留原EnemyBrain/EnglishTarget/枪口/移动/听音逻辑。可逆恢复；**普通CombatLab生成流程不自动启用G03**，避免未经实际视觉验证就把游戏替换成尺寸/材质/帧率不确定的资产。
- `WuhanCombatSilhouettePass.RestoreImportedVisuals` 现在会先清理实验性G03，再按旧顺序清理A1等模型。对原代码的其他玩法逻辑没有改动。
- 新增 `SentryG03SourceAssemblyTests.cs` + meta：定义二进制解压、SHA-256、重组面数、材质合批和非法OBJ测试。**由于本环境没有Unity Editor，EditMode测试仍未实际运行**。
- `.gitignore` 排除 `Assets/EnglishStrike/Generated/HighDetailG03/`，避免自动重建文件污染仓库；8份真实压缩源及元数据均正常跟踪。

## 当前不足与下一步真实验收

1. G03当前依然偏写实感不足，首要是基于实际Blender渲染继续改善整体军事风格、真实防护装甲形体和材质，不是再堆Cube。
2. rev9在Blender里有程序微表面材料，但**还没有贴图烘焙与Unity URP中相同的效果**。
3. 必须在真实 Unity Editor 中运行导入菜单和EditMode测试，验证OBJ层级、法线、材质分组、缩放、阴影、与旧碰撞器对齐。
4. 需在安卓手机真实APK里评估多敌人同时出现时的FPS和内存；50k三角面不代表可以不经LOD直接大量实例化。
5. 此次没有触发付费3D生成、Unity Cloud Build、Muse或Codex；没有动主分支，也没有生成可安装APK或Unity实机截图。

**只有经真实3D渲染和Unity验证，且实际视觉接近用户此前认可的高品质效果图，才能向用户宣称美术达标。**
