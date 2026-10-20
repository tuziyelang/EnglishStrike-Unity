# 黄鹤楼 V4 实物研究与「不予验收」记录

记录日期：**2026-10-21**。这是美术质量评估结果，不是游戏完成报告。

## 四格真实对照

`Huanghelou_V3V4_PhotoAudit_RealCompare.jpg` 四格依次为：
1. **实景照片**：Gary Lee Todd, 《Yellow Crane Tower, Wuhan (10160289433).jpg》，Wikimedia Commons，**CC0**；真实照片来源：https://commons.wikimedia.org/wiki/File:Yellow_Crane_Tower,_Wuhan_(10160289433).jpg
2. **V3 Blender 实际渲染**：五层近圆盘屋檐过于规律，建筑主体不似实物，拒收。
3. **V4 Blender 实际渲染（斜侧角度）**：改成方形交错飞檐和四面外伸屋面，在部分方向有改善，但仍然像程序化堆叠楼阁，不是真实黄鹤楼，拒收。
4. **V4 Blender 实际渲染（另一角度）**：叠加屋檐间距和斗拱比例不对，进一步证实不能验收。

对照图为**真实照片 + 真正运行 Blender 输出的原型渲染**，不使用概念图充当引擎画面。原始建模工程见 https://higgsfield.ai/3d-jutsu/0a434e51-f495-46f5-9148-8ad58064d3cf （**revision 4**，只用于美术研究）。

## V4 的新文件和真实审查结论

- 修改脚本（已单独提交）：`Source/huanghelou_landmark_v4_photo_guided_crosship.py`。
- V4 Blender 成功生成 1,186 个 Mesh，导出实际 GLB 2.0 **9,667,140字节、200,046 triangles、12材质**，SHA256 `6e1da6c1d7f06d236692d6877c9918582818dd26bdba0f4879a5ce5cc6864161`；该模型仍保存在 3D Jutsu revision4，**未在 GitHub 提交 GLB 二进制，不具备正式移交资格**。
- 虽然屋面已从较圆的 V3 改成四面飞檐几何，但与实景的四望如一、复杂屋脊、交叠伸展飞檐、宽基座与真实栏杆仍有很大差距；**视觉验收不通过**。
- 模型约 200k triangles / 1,186 Mesh，在安卓中不适合直接大规模绘制。绝不能以 Script/Polygon 增量代替质量。
- **不得作为 Unity 最终黄鹤楼建筑**；也不得声称武汉游戏画面已升级。

## 实际找到的合法替代资产（均只是候选，不在仓库）

| 候选 | 公开信息 | 当前可否由本端直接拿到 | 风险 |
|---|---|---|---|
| [CUNO / Sketchfab 黄鹤楼摄影测量](https://sketchfab.com/3d-models/yellow-crane-tower-8d56b5d7f23246be91da35b7a33328fe) | 144张图片 RealityCapture 重建；177.5k 三角面；页面标 CC BY，允许商业使用但要求署名 | **目前不能**。Sketchfab 官方 Download API 需要账户 OAuth 授权。没有在用户账户中登陆、未私自绕过 | 如拿到模型，须保存 CUNO 署名、许可链接、注明修改，还需修整、LOD、纹理检验 |
| [Nexprint / 墩墩 黄鹤楼](https://www.nexprint.com/en/models/G7529762) | 1.83MB 3MF 打印模型；页面标 CC BY | **目前不能**。实际在其网页通过 Download 按钮点击后，网站要求 **Log In** | 3D打印零件不一定有照片级细节、UV/PBR或游戏可用拓扑，不能假定比摄影测量好 |
| [CadNav Yellow Crane Tower](https://www.cadnav.com/3d-models/model-40980.html) | 约 13.5k 多边形 .max 模型 | **不采用** | 公开标记 Non-commercial，不满足未来商业游戏需求 |
| [CGmodel 黄鹤楼景区商品](https://www.cgmodel.com/model/658150.html) | 商业付费授权、约74万面、多个格式 | **不采用／未购买** | 用户尚未授权购买，许可及移动端性能均需另外核查 |

Sketchfab 官方下载规则：https://sketchfab.com/developers/download-api/downloading-models 。未经账户授权，不通过直接抓取网站后台贴图/模型绕过下载流程。

## 美术工作顺序纠正

1. 停止用 1k+ 个 Blender 程序化方块、五层圆盘屋顶堆叠来冒充黄鹤楼。
2. 建立实景参照多角度摄影图、建筑师公开轮廓信息与明确版权记录；若以后能合法获取摄影测量GLB，优先评估它的外形与贴图，且需做原比例 51.4m、遮挡和场地地形对齐。
3. 现有蛇山 V3 单地形 GLB、OSM 道路线、CC0 PBR 材质继续保留为**有效基础数据资产**，不声称它们构成可玩的写实武汉关卡。
4. 在建筑视觉达到正面+45°两个视角相似、材质合理、网格可优化之前，**不安排 Codex/Muse 导入、不动稳定游戏、不触发 Unity 构建**。

美术负责人仍由 ChatGPT 承担。此文档是本轮实际试验和失败评估的完整记录，而非停止项目开发。
