# English Strike｜武汉街区 R9：真实Blender街道上下文候选（未达标）

2026-11-02。基于用户已有的 3D Jutsu 武汉老街店铺 rev7，新增 rev8 街道几何与 rev9 可打包颜色贴图，未删除或覆盖原有 31 个网格。**这不是武汉实景复刻，也不是Unity运行截图。**

## 可核查成果
- rev8：新增102个真实网格，左右各一幢虚构临街建筑、门窗/檐口/雨棚/排水管、路面、斑马线、路缘石、路灯、隔离柱和人行道；保留原CAM_Main，另建约1.72米高的街道相机 ES_R8_CAM_StreetEye。
- rev9：为沥青、灰泥、砖墙、混凝土、屋顶制作5张256×256 PNG颜色贴图，已实际打包到Blender场景。GitHub中的PNG是 .png.base64 文本形式，须先解码；没有假称仓库里已直接存放二进制PNG。
- 实际从Blender导出的三组原生OBJ：L 39组/980三角面；R 29组/764三角面；ROAD 34组/1016三角面；总计102组、2760三角面。均有MTL、UV、法线。计数仅是新增街道上下文，不包括原rev7主店铺。
- 真实渲染：3D Jutsu项目 0450492e-98df-4a22-b3bf-aea8e65fd811 rev9，操作 shopfront-r9-render-20261102，图片ID e9ab2581afafcc1f0b37894caab9251c，720×405 Blender EEVEE。项目地址：https://higgsfield.ai/3d-jutsu/0450492e-98df-4a22-b3bf-aea8e65fd811

## 验证与使用
仓库根目录运行：
    python tools/verify-wuhan-street-context-r9.py
    python tools/verify-wuhan-street-context-r9.py --prepare

第二条命令在验证三组OBJ、MTL、UV索引、非零面积三角形、5张PNG的大小/SHA256/尺寸后，在 Assets/EnglishStrike/Generated/WuhanStreetContextR9Native/ 创建解码的原生PNG及带map_Kd的MTL。源文件保持不变。生成物仅供Unity Editor手动导入、建立URP Lit材质和预览，不能当作已经通过Unity 6.3编译或导入。

可复现的Blender源脚本：tools/blender_build_wuhan_street_context_r8.py 和 tools/blender_bake_wuhan_street_r9_albedo.py。

## 实际检查
- Blender 5.2 EEVEE真实渲染完成，已目视检查，街道布局相对单体建筑有明显变化，但远未达到写实参考画质。
- 已从GitHub实际OBJ重新独立运行Python几何校验，L/R/ROAD分别得到980/764/1016三角面、39/29/34对象组，UV、法线、面索引和零面积检测通过。
- 五张PNG已由Blender原场景生成、读取并记录SHA256；从GitHub重新读取五份Base64文本、解码后独立逐一计算SHA256，均与清单相符。完整prepare流程仍未在Unity工程环境运行，不能标注已通过。\n- 实际下载并解析Blender rev9 GLB（3,616,432字节），验证包含133个网格、33种材质、17张PNG图像，5张新颜色贴图均在GLB中且被对应材质的baseColorTexture引用；GLB可解析不等于Unity 6.3导入已通过。

## 验收结论：FAIL
相邻建筑仍是简化体块，缺少武汉真实地标与摄影级材质。程序化法线细节未烘焙为可移植法线图；Unity 6.3 OBJ导入、URP材质、移动端帧率，以及枪械/机器人/无人机/黄鹤楼联合画面均未实测。不可视为达到用户认可的写实军事+科幻参考画质。保持Draft，不触发Muse、Codex、Unity Cloud Build、APK或付费生成。
