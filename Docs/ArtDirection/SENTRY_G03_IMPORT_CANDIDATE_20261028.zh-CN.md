# ES_Sentry_G03：真正的 Blender 3D 候选资源（未达写实验收）

**2026-10-28 证据链**：从用户已有的 Higgsfield 3D Jutsu 私有项目 `83155412-bc6d-454c-9350-92860ca5a3ed` 的 **revision 8**，在 Blender 5.2.0 通过 `bpy.ops.wm.obj_export` 实际导出静态 OBJ + MTL；没有调用付费生成、Muse、Codex、Unity Cloud Build、GitHub Actions，也没有修改 main 或原 PR #14 分支。

- 源文件：`Assets/EnglishStrike/ArtSource/Combat/Candidates/ES_Sentry_G03_export.obj.gz`（gzip 归档的真实 OBJ，不是概念图，也不是 Unity 直接可导入的 .gz 格式）。
- 配套材质：同目录 `ES_Sentry_G03_export.mtl`；材质仅为传统 MTL 漫反射/高光参数，**无 PBR 图片贴图**。
- 真实 Blender 预览：`Docs/ArtDirection/RenderEvidence/ES_Sentry_G03_rev8_20261028.jpg`，使用 `CAM_G03_StudioFront` / EEVEE / 300×300。**不是 Unity 或安卓实机截图**。
- OBJ 解压后 3,552,649 字节，25,698 个顶点，32,301 条法线，50,304 个三角面，274 个对象，11 种导出 MTL 材质；压缩包 786,227 字节。
- gzip SHA256: `66c27640fc6138b059d1bcb6119d6b0f7d7fa191c145a72754155025efd3fd4b`
- OBJ SHA256: `74cf092a4a129d1eaa07244ba8e23c29c55ee440739325bb707aca4efa17d7a2`
- MTL SHA256: `d787c87bbef0027ef758c18abfcd3aafb241e9025e74bba298c123a4afe046d1`

## 零云构建的离线验证

在有 Python 3 的开发机器、仓库根目录执行：

```sh
python tools/unpack_sentry_g03.py
python -m unittest discover -s tools -p test_unpack_sentry_g03.py -v
python tools/unpack_sentry_g03.py --extract
```

默认只校验 SHA256、不写文件；显式 `--extract` 后在 `Candidates` 目录生成 `ES_Sentry_G03_export.obj`。Unity Editor 可原生导入 OBJ/MTL；Unity 会为解压后的新 OBJ 自动生成 .meta。脚本拒绝覆盖已修改的 OBJ。此模型只作**隔离候选**，不会替换现有 Sentry A1 或改变游戏对象绑定。

## 严格未通过的验收项

这只是较 A1 更丰富的真实几何：当前 Blender 相机渲染仍呈**风格化服务机器人**，与用户要求的写实军事/科幻目标有明显差距。缺少 PBR BaseColor/Metallic/Roughness/Normal 贴图、优化后的移动端材质合批、Unity 实际导入记录、EnemyBrain/EnglishTarget 绑定验证、真实武汉场景整合、Unity/安卓截图和帧率数据。274 个独立对象可能造成较高 DrawCall，**不能默认替换运行时资源**。资产商业使用许可仍需依据 Higgsfield 条款复核。

这次只提供可复核的原始模型候选与真实 Blender 渲染证据；不把面数、脚本测试或 PR 提交当作画质达标。
