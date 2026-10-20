# 黄鹤楼地标建筑形体研究 V2 — 真实 Blender 3D / 非游戏成品

日期：2026-10-20。用户要求的是**像真实武汉的高品质 FPS**，不是把简陋多边形扩大到整座城市。本档案保存数据支撑的建筑形体研究原型，**尚未通过照片匹配和 Unity 视觉验收**。

## 实际文件
- `Huanghelou_V2_Architecture_Prototype.glb.xz` — XZ压缩的真实 GLB 2.0（184,200 字节；SHA256 `5ebbca161bbcbfdc6a38284c0eaab7bf4709346920776a686e48d4b26663aef4`）。
- 解压 GLB 为 9,138,852 字节，SHA256 `cd56aff191c39ac86f5f7ae103416103b2397b2fa74fc0c916f1c70116d43518`。
- `Huanghelou_V2_ActualBlenderRender.jpg` — **真实 Blender 渲染图片**；不是图片生成工具伪造的游戏截图。
- `Source/huanghelou_landmark_v1.py` — 完整从空场景创建 V1 5层建筑的 Blender 5.2 Python 脚本。
- `Source/huanghelou_landmark_v2_detail.py` — V2 以 V1 为前置的屋檐、4面挑屋顶、彩画材质细节改进补丁。
- 可旋转原始 Blender 工程（项目 revision 2）：https://higgsfield.ai/3d-jutsu/0a434e51-f495-46f5-9148-8ad58064d3cf

## 数据支持与实际统计
- 已查阅湖北省住建厅历史资料：高度 **51.4m**、五层飞檐、72立柱、60翘角。源：https://zjt.hubei.gov.cn/bmdt/ztzl/hbcjda/gzdt_7471/201910/t20191028_79891.shtml
- 另一份公开建筑介绍提到底层30m、顶层18m，此作为**设计参考参数，并非实测施工图**。
- 项目脚本生成 **5层金色琉璃瓦屋顶、72根柱、60组檐角、16组V2外挂屋顶、裙楼及护栏**。它们的造型和空间排布仅是研究人员推定，*不能因为数量相符就说黄鹤楼外观已准确还原*。
- GLB 二进制头与 JSON 内容已独立解析：**1,986个真实mesh、178,596个三角形、12种导出材质、0动画**，文件尺寸一致。
- 实际 Blender geometry bounds（排除 ENV 展示台）为 x -22.50到22.50m、y -23.04到22.50m、z 0至51.50m。注意模型宝顶最高点 **51.5m**，比来源中51.4m高0.1m，后续照片/尺度修正时应改正，当前不宣称精确复刻。
- **存在展示环境地面 `ENV_StoneCourt`、编辑相机与灯光**。导入工程时必须只取主体层级，不能把展示地面/灯光带入武汉道路，也不能把这个地标随意搬到南门外道路正中央。
- 附近黄鹤楼 OSM way `81641900` 是实体地理位置依据；真实高程/建筑所在地 DEM 尚未接入，当前模型只是本地原点几何，**未自动对齐经纬度**。

## 目前视觉未通过的项目

1. 真实相机渲染依然简化、规则分层过于明显；还不够像1985版黄鹤楼的复杂飞檐、彩画、匾额、檐角和屋脊。**不是最终可验收的黄鹤楼模型**。
2. 瓦片以程序化材质和几何瓦脊表示，真实釉面贴图、修建细节、真实纹理/法线/金属度/粗糙度贴图未完成。程序化Blender Noise不保证GLB导出成Unity可用纹理。
3. 约178.6k三角形 / 1,986 mesh **不适合直接当安卓远景场景原样加载**：未来必须创建LOD（如近景/中景/远景）、材质合并、静态合批和场景遮挡优化。
4. 不包含场地 DEM、近景道路、园林树木、精确南门立面或黄鹤楼的摄影视线验证；**也没有Unity Editor/安卓试玩截图或FPS数据**。

## 如何核验真实文件

```bash
python3 - <<'PY'
from pathlib import Path
import hashlib,lzma
p=Path('Docs/ArtDirection/WuhanSouthGate/Models/Huanghelou_V2_Architecture_Prototype.glb.xz')
assert hashlib.sha256(p.read_bytes()).hexdigest() == '5ebbca161bbcbfdc6a38284c0eaab7bf4709346920776a686e48d4b26663aef4'
raw=lzma.decompress(p.read_bytes())
assert hashlib.sha256(raw).hexdigest() == 'cd56aff191c39ac86f5f7ae103416103b2397b2fa74fc0c916f1c70116d43518'
target=p.with_suffix('');target.write_bytes(raw);print(target,len(raw))
PY
```

**下一步**：参考最新真实施工手稿与实景照片改善复杂屋檐比例，先解决东西北三种真实摄影角度；然后拆掉展示环境并压缩LOD远景，再做可交付的 Unity 游戏资产。由于当前外形仍有明显差距，**不应让 Codex 提前替换正式场景**。PR #9 的 HUD 编译测试照常推进。

全部空间数据和约87m真实道路样板路线见上级目录 `SCENE_BLUEPRINT.md`，GIS源文件保留ODbL署名。没有触发Unity Build/计费或合并main。
