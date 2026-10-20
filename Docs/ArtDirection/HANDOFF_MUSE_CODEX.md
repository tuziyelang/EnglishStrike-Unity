# 给 Muse 与 Codex 的正式美术开发交接

> **当前阶段暂停 Codex/Muse 新开发任务（2026-10-20 用户确认）**：暂由 ChatGPT 独立准备武汉场景、模型、贴图和照实景的美术质量审核。Codex 的 PR #9 可以保持 Draft/待验证状态，不要求其此刻继续工作或构建；Muse 暂不开展新任务。等美术资产达到可交付标准后，再由用户确认是否恢复 Codex Unity 接入与真实安卓验证。**不能替用户远程暂停任何已在运行的 Codex/Muse 会话。**

> **最新实际提交**：[`WuhanSouthGate/VISUAL_AUDIT_20261020.md`](WuhanSouthGate/VISUAL_AUDIT_20261020.md) 比对 CC0 黄鹤楼实景与 V2 失败形体、拒收空旷道路 V1 的画面；[`WuhanSouthGate/Materials/README.md`](WuhanSouthGate/Materials/README.md) 指向已入库的 ambientCG CC0 沥青/混凝土两套共6张移动端贴图。**贴图已经交付，但模型/街景画面仍未达用户要求**。


> **最新美术要求（2026-10-20，最高优先级）**：用户反馈 G-03 V8 只可暂作单一普通敌人，不接受其玩具/拼块质感扩散成整款游戏画面。必须以真实武汉城市街道、可信地标建筑、FPS第一人称武器和整体光影质量为主导。完整标准：[VISUAL_QUALITY_RESET_20261020.md](VISUAL_QUALITY_RESET_20261020.md)。此前关于不断加细G-03的优先级应让位于环境样板和实际引擎画面验收。此条不要求 Codex 立刻打断 PR #9 的测试工作。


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

## 2026-10-20 最新职责与模型状态（覆盖旧分工）

- **Codex 唯一主开发**：接管 HUD / 听力 UI、安卓触控、枪械与机器人资产导入、游戏代码/动画接口、Unity 工程整合与验证。审查 Muse 分支 `feature/hud-redesign-04` 的单次 HUD commit `7988449ff0c4986d3dbc380bbc2c54672fc4c18e`。不要直接合并该分支的全部历史提交。
- **ChatGPT 建模负责人**：按批准的概念图制作可用的真正3D网格、材质、必要的骨骼/动画或分部件资源。技术成果均以真实模型文件及实际视觉验收为准。
- **Muse 仅负责已完成的成果交接或辅助**：不继续与 Codex 重复开发相同 HUD、地图或动画接入任务。
- **已交付 ES-AR01 V1 GLB（原型，不是成品）**：`Docs/ArtDirection/Models/ES_AR01_SciFi_Rifle_HardSurface_Prototype_v1.glb`，预览 `Docs/ArtDirection/Models/ES_AR01_Model_Rendered_Preview.png`，源脚本 `Docs/ArtDirection/Models/Source/build_es_ar01.py`。共 115 个独立网格 / 3,056 triangles / 8 材质分类；GLB round-trip 已验证；**未在 Unity 导入、编译或安卓验证，未制作枪械动画，机械细节仍不足，不能认定为最终模型。**
- **G-03 机器人最新里程碑 V8（四动作打包 GLB，仍非成品）**：真实模型已保存于 `Docs/ArtDirection/Models/G03_v8_4MotionsPacked.glb.xz`，含274个机械网格、15根机械骨骼及**一条5.43秒的打包动画**。其时间轴中分区包含待机、行走、射击后坐、受击动作（不是四条独立 glTF 动画）；详细时间区间、SHA校验、真实渲染对比及 Blender 可复现源码见 `G03_v8_MotionReport.md`。该模型仍未通过Unity导入/安卓验证、写实材质和脚底接地验收；Codex继续先处理HUD PR #9验证，不要擅自触发构建。
- **程序安全**：不要改稳定 main、核心射击与存档规则，不合并现有 PR，不擅自使用 Unity Cloud 额度或付费服务。所有“Unity实测成功”都需要真实的 Editor/安卓验证记录。
- **交接规则**：美术参考已全部存在 GitHub `Docs/ArtDirection/Originals/`，不要再次让用户手动下载/上传，亦不可假设 Muse 能访问 ChatGPT 文件库。Codex 应主动以 GitHub 为真实信息源。

**从现在开始，所有后续美术参考图优先直接提交GitHub美术分支，再让Codex读取。请勿再要求用户重复中转。**

## 武汉画面样板 — 2026-10-20 新增真实地理基础（高于机器人外观迭代优先级）

- 优先读 [南门外真实街道 Golden Slice 蓝图](WuhanSouthGate/SCENE_BLUEPRINT.md)：以 OSM **黄鹤楼东路 way 105570787 的 86.88m 精确几何线段**为主样板，搭配南门 / 鹅池 / 古碑廊 / 南楼等真实建筑和步行道空间数据。不要把景区内部步道冒充城市马路。GeoJSON 在 `WuhanSouthGate/`；地图以真实经纬度为准，坡度/DEM/建筑立面仍然未知。
- 场景的第一阶段验收须为**Unity第一人称真实游戏截图**，且符合 [画面质量纠偏标准](VISUAL_QUALITY_RESET_20261020.md)。街道质感、路面/石缝、黄鹤楼南门建筑、灯光与层次比继续加G03零件更重要。
- 已归档 `WuhanSouthGate/Models/Huanghelou_V2_Architecture_Prototype.glb.xz`、真实 Blender 渲染、完整建模源脚本和 [缺陷/验证报告](WuhanSouthGate/Models/Huanghelou_V2_PrototypeReport.md)。它**不是已完成的写实黄鹤楼**，模型约178.6k triangles / 1,986 mesh，远超可直接导入安卓的合理背景网格预算；要先做照片形体审核、LOD、去展示台、街区位置和DEM校准。
- **Codex仍先完成HUD PR #9 的Unity编译和测试准备**。本美术分支只交付数据、模型研究与质量规范，不允许因此擅自触发Unity云构建或把未经批准模型合进稳定场景。

## 真实 Snake Hill / 黄鹤楼地形新交付（2026-10-20）

- **有真实源头的 SRTM 高程文件**：`WuhanSouthGate/Terrain/` 已提交 65×73 的绝对高度厘米 CSV、16-bit PNG、高程/许可元数据与 `read_wuhan_terrain.py`。原始数据来自 Mapzen/AWS `N30E114.hgt.gz`，不是原来平坦的 `WuhanFlatTerrain` 假设。原始 DEM 约30米分辨率，插值图 65×73 **不代表新增8米测绘精度**。
- **可直接下载的三档独立纯地形GLB**：`WuhanSouthGate/Terrain/Meshes/` 有 `Wuhan_SnakeHill_TerrainOnly_LOD0.glb.xz` （9,216 triangles）、LOD1（2,304）、LOD2（576）及可重复生成的标准库 Python 脚本、SHA 校验日志。无模型占位方盒、无图片广告牌，不夹带演示柱。独立二次检验 glTF 二进制、完整索引和朝上法线全部通过。可用 Python lzma 还原 `.glb`。
- **同源可视 Blender 检查场景**：`https://higgsfield.ai/3d-jutsu/1651c6b4-0a11-4664-9b9c-0a30a0204ca3`（revision 2），在正确经纬度处展示黄鹤楼、南门、黄鹤楼东路相对位置。**不是游戏实景**；地形颜色仅调试，标记柱是参考，不是 Unity 玩法模型。真实 Blender 渲染图位于 `Terrain/Meshes/SnakeHill_V2_ActualBlenderRender.jpg`。
- **高程读数与局限**：黄鹤楼 OSM 轮廓中心附近约61.7m、南门约44.4m、样板道路两端约43.8/44.7m。这是 SRTM 雷达 DEM 的模型估计，不可当成现场楼基、台阶、坡度的精确实测。要保留数据源、垂直基准及误差说明。
- **开发暂停仍有效**：Codex/Muse 无需现在执行任务，不合并、不触发Unity Cloud。未来用户允许后，Codex再负责DEM地形导入、位置标高核验、游戏场景和真机测试。地形可用**不表示**黄鹤楼建筑、城市外立面、PBR材质灯光已经达到用户的写实目标。

## 2026-10-20 蛇山实际高程3D资产 V2（新增）

**已实际上传并核对文件**：`WuhanSouthGate/Terrain/Wuhan_SnakeHill_DEM_V2_65x73.glb.xz`（真GLB的XZ压缩文件，解压和 SHA-256 见 `WuhanSouthGate/Terrain/Wuhan_SnakeHill_DEM_V2_AssetReport.md`）、`WuhanSouthGate/Terrain/WuhanSnakeHill_V2_ActualRender.jpg`（真实Blender渲染），以及完整高程CSV/16位高度图/元数据/生成源码。 terrain V2 = 4,745 地形顶点、9,216 地形三角面；原始 DEM 约30米分辨率，不可声称为测绘级地形。地标/道路为参考标记，**不是**黄鹤楼建筑模型和真实道路渲染。当前仍维持 Codex/Muse 暂停接新任务，未经用户批准不得改 main、整合至 HUD PR #9 或触发 Unity Cloud 构建。

## 2026-10-20 更新：蛇山真实高程地形 V3 已完成文件交付（仍不是城市美术成品）

- **最新、无需演示标记的实物**：`WuhanSouthGate/Terrain/Wuhan_SnakeHill_TerrainOnly_V3.glb.xz` 是压缩真实 glTF 2.0 模型（单个地形mesh、4745顶点、9216 triangles）。校验、解压命令、真实坐标、约30m SRTM/Mapzen 原生分辨率局限，请看 [Terrain V3 Asset Report](WuhanSouthGate/Terrain/Wuhan_SnakeHill_V3_TerrainAssetReport.md)。
- 实际 Blender V3 渲染，非概念图：`WuhanSouthGate/Terrain/Wuhan_SnakeHill_TerrainOnly_V3_ActualBlenderRender.jpg`。只有坡面，没有城市房屋或真实植被、没放黄鹤楼3D模型，不得以此冒充高品质武汉游戏画面。
- DEM 数值原件：`WuhanSouthGate/Terrain/Wuhan_SnakeHill_65x73_HeightCM.csv` 及16位PNG、数据来源与元信息、两份可复现的 Blender 脚本。当地形场景真正放到Unity时要检查坐标 X东/Z南、Y高程原点40m、南门和黄鹤楼的相对高差。不属于已测量场地标高。
- **新增3套CC0摄影材质**：`WuhanSouthGate/Materials/SnakeHill/` 内有 `Ground106`、`Rock051`、`Bricks097` 的颜色/NormalGL/粗糙度共9张512纹理。GitHub分四段储存真正的二进制ZIP，运行 `unpack_snakehill_materials.py` 后用完整SHA256校验再解压；[材质README](WuhanSouthGate/Materials/SnakeHill/README.md) 含CC0来源/Unity URP处理限制。通用岩土砖石材质不能当成武汉现场真实墙面证据。
- 当前**已做好资源备份、并未做好Unity中的画面**，因此不要求Codex/Muse现在导入，也不得触发云端构建/合并 main。用户明确要求先做好美术资产，图像最终验收仍以**写实武汉一段街道的实际Unity第一人称截图**为准。
