# English Strike · 武汉写实美术当日真实工作记录 — 2026-10-21

**分支:** `feature/art-direction-catalog-20261019`, Draft PR #8。Codex/Muse 暂停，Unity Cloud 不触发。旧 main、射击玩法、HUD PR #9、武汉技术地图 PR #7 均未改动。

## 继承（没有重造）
- 已有武汉地图 300×300m 独立技术基底、OSM 南门 / 黄鹤楼东路 way 105570787 的 86.88m 原始几何轨迹与坐标基准。
- SRTM/Mapzen 高程原始 65×73，原生精度约 30m；纯地形 GLB LOD0 9,216 triangles、LOD1 2,304、LOD2 576；这不等于建筑基座实际标高。
- 现有 ambientCG CC0 5 套摄影材质，以及 13 张经入库校验的原始美术参考。
- 原黄鹤楼 V4 约 200k triangles/1186 Mesh，虽有真实 Blender 渲染、但实景匹配失败，**仍不得作为游戏成品**。G-03 V8 只当单一测试敌人，不继续堆部件。

## 本轮实际构建并验证到什么程度
1. 在原蛇山 Blender 工程（3D Jutsu revision 3）基础上叠加 OSM 86.88m 道路线，建筑研究之外新增 asphalt ribbons、实体路缘、人行铺装、排水井盖构件。实际 revision 4 GLB `Models/EastRoad/WuhanSnakeHill_EastRoad_SurfaceStudy_v4.glb.xz`：925,000 bytes、11 meshes、14,192 tris、SHA256 `7740a51b332593cd7508829d27bade8516ec3618320b5fab687834e5986e94c7`。**2026-10-21 修复了旧版 Git 上传截断的三段文件**，更换一个完整 Git blob（Git SHA1 `9ed5feb1d6d862d3c0f61e886d29743d77c2808e`）；修复前的上传绝不算有效交付。
2. Blender revision 5 修复纵坡和地形衔接研究，并加入假设位置示意树木。第一次实际 Workbench 视角画面显示 V4 断面严重异常；V5 首人称渲染仍是球形树冠、灰色空地、缺少立面，**明确拒收**。证据图 `WuhanEastRoad_V5_NOT_APPROVED_Workbench.jpg` 与审查 `VISUAL_AUDIT_20261021.md`。
3. **新增可独立使用的摄影纹理 GLB 道路表面模块**：`Models/EastRoad/Wuhan_EastRoad_PhotoPBR_SurfaceModule_v1.glb.xz.part01..part09`，各 Git blob 与完整原件 SHA1 逐段比对成功。完整 XZ 1,020,088 bytes、SHA256 `1d780a52747f420669c0b5cea1770c8ba70c90281f7b834f267190a1318eeb86`；解压 GLB 2,190,852 bytes、SHA256 `7234f416dbe0164828f6325a3d43c67757f55ca2389ab7e5c107a4e58379a67f`。GLB 自包含 **12 网格、6448 triangles、4 材质、6 张原始 CC0 摄影派生贴图**（2类 × Color/NormalGL/Roughness），均为 768² JPG，UV0 全覆盖。使用 `unpack_photopbr_and_validate.py` 复合哈希/解压/GLB解析测试通过。**排除球形树冠和旧 DEM，不能作为完整山地场景。**
4. 生成源码全部入库：`Models/Source/huanghelou_eastroad_dem_surface_study_v2.py`、`...seamfix_v5.py`、`Models/EastRoad/pack_cc0_photo_pbr_surface_v1.py`，与合法贴图原始来源、处理假设和二进制验签文档。

## 验收与阻断
- 这是**可验证数据/几何/纹理进度，不是视觉验收通过**；Blender Workbench 的 V5 实际视觉已拒收，新的自含 PBR GLB 还没有真实 Unity 或 Android 实机检查，不能说武汉场景达到“写实”“3A品质”。
- 没有经过测量的宽 6.8m 道路、1.8m 人行道、纵坡、井盖/树木位置均为画面设计假设；OSM/DEM 不能据此证明地貌和地标建筑外立面；不能把南门内步道当城市车道。
- Unity URP 法线切线/roughness→smoothness、材质平铺米制尺度、贴图颜色空间均待真实编辑器验证。未构建 APK，不导入活动 `Assets/`（目前仅在 `Docs/ArtDirection/`）。
- 黄鹤楼仍需合法、可核对来源的正面及45°多视角照片匹配模型；不能从无许可公开 GitHub 或绕过 Sketchfab 授权获取模型。
- 下一次质量优先序：①黄鹤楼可信飞檐、主体比例和构件 PBR／经许可摄影测量模型；②与实际南门地形相符的台阶和挡墙；③写实树干树枝/叶片+真实场地照片依据；④路侧可信立面与可控 URP 暮色照明；⑤得到批准后用真实 Unity FPS 视角及安卓测试证明。**禁止进一步堆积基础几何假装成写真。**

## 跟进责任
**本阶段 ChatGPT 继续独立美术文件准备。Codex/Muse 保持不接新任务，且不触发 Unity Cloud、不改 main、不合并 PR。** 当前进度只表示本轮执行已提交、已检验的成果，不隐含后台自动开发或完成承诺。
