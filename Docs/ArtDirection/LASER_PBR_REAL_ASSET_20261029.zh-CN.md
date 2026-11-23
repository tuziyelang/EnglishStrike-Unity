# English Strike：科幻激光步枪PBR候选资源

状态：**真实GLB已获取并且通过Chrome WebGL3D模型渲染测试；GitHub加入安全的原始素材暂存入口。Unity真实导入、2K KTX2转码、第一人称瞄准和安卓性能全部待验证。并未替换游戏XR24。**

## 来源与许可

- 原作者：**Sotudios**；原资产包：**FPS Weapons Pack v1.0.0**。
- 原始下载：<https://sotudios.com/Assets/FPS-WeaponsPack/downloads/fps-weapons-pack-v1.0.0.zip>
- 资产说明：<https://sotudios.com/Assets/FPS-WeaponsPack/>
- 授权：**CC BY 4.0** <https://creativecommons.org/licenses/by/4.0/>；必须署名 `FPS Weapons Pack by Sotudios`，附来源和许可证。用户的游戏若采用该模型，仍需正式credits署名。
- 源包 ZIP：14,711,550 字节，SHA-256 `2b3aa78b6d67b4179d910a5b058917d3e4438988102c17b41ca34108205b75af`。
- ZIP中的源文件：`models/glb/laser.glb`，1,169,052 字节，SHA-256 `7ff08e21a0af7c59b1b9c917d281a28bb88a57727336dd1a92fd014e8398d5d5`。已与原包携带的 CHECKSUMS.sha256 比对完全相同。
- 源GLB包含约8,000个三角形，UV与内置2K KTX2 PBR颜色/金属粗糙度纹理；使用 `KHR_texture_basisu` 扩展。是真实模型，不是概念效果图。
- 真正通过Chrome/WebGL `model-viewer` 加载并截图检查了本GLB，清晰度与结构明显胜过旧XR24 976三角面的单色积木枪；但镜头外观还未达到完整游戏效果图的水准，且尚无换弹动画。
- 同时从用户已有的Higgsfield媒体空间提供GLB原字节副本作为预览，公有浏览器页面：<https://english-strike-model-preview.vercel.app/>，界面中可切换 `科幻枪械` 和 `装甲机器人`。两者均保留CC BY 4.0署名。

## Unity工程安全接入边界

- 新增编辑器入口 `Assets/EnglishStrike/Editor/LicensedLaserRifleSourceStage.cs`，只在开发者主动选择菜单 `English Strike > Art > Experimental > Stage Laser PBR GLB (CC BY 4.0, 14 MB download)` 并确认后才下载。
- 精确校验源ZIP和单独GLB的SHA256，按固定存储路径写入 `Assets/EnglishStrike/Generated/HighFidelityLaser/Sotudios_Laser_Rifle_CC_BY_4.glb`。
- **只暂存并尝试导入模型资源，不改任何游戏Weapon/射击逻辑/枪口/ADS/HUD/输入或游戏存档，也不运行Unity Cloud。**
- Unity 6000.3.22f1及URP 17.3.0未装GLB/KTX2导入器；此资源的Unity显示还需要安装并验证适配 `KHR_texture_basisu` 的glTF导入器，或在外部可信流程中转换FBX+PBR PNG后再导入。不应仅仅因为网页GLB能显示，就声称Unity自动导入成功。
- 下载到Library中的完整ZIP不会被Git提交；可重新生成的 `Assets/EnglishStrike/Generated/HighFidelityLaser/` 被gitignore排除。
- 目前的第一人称XR24仍使用原来的低模，手动预览与Unity正式运行不可混淆。

下一步：真实Unity Editor编译、转换2K KTX2并匹配URP Lit PBR通道、调整枪管前端与原Weapon.muzzle同位，检查ADS和HUD遮挡，安卓帧率测试。**这些尚未完成，不作为已交付报告。**
