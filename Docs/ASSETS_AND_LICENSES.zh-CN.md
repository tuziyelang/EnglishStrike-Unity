# 资源与授权清单

| 已包含内容 | 来源 | 状态 |
| --- | --- | --- |
| C#源码、构建脚本、文档 | 本次为本项目编写 | 可继续修改；没有引入现有商业游戏代码 |
| 测试场、武器、机器人外观 | Unity基础网格经脚本组合 | A临时模型，不能作为最终高品质视觉验收 |
| 金属、发光和粒子材质 | 本项目URP参数材质 | 没有实际PBR贴图库 |
| shot/reload/step/dry WAV | 本次合成的原创机械效果测试音 | 临时声音，没有英语配音、音乐或专业效果音库 |
| Welcome/Unit1内容 | 用户提供的词句与课堂指令 | 草稿，尚未接入A；没有复制教材页面或出版社录音 |
| Unity模块与依赖 | Unity编辑器及Package Manager | 从合法Unity安装获取；按各包LICENSE及Third Party Notices使用 |

后续美术候选均未购买、下载或导入，不保证Unity6.3/URP或安卓兼容性：

| 用途 | 可追溯来源 | 接入前需核验 |
| --- | --- | --- |
| 模块化基地 | [Sci-Fi Modular Pack](https://marketplace.unity.com/packages/3d/environments/sci-fi/sci-fi-modular-pack-64442) | 写实画风、URP转换、LOD、烘焙UV及面数 |
| 机械人物动作 | [Robot Hero: Modular HP](https://assetstore-fallback.unity.com/packages/3d/characters/humanoids/sci-fi/robot-hero-modular-hp-106014) | 骨骼、巡逻/攻击/受击/死亡动作；不能假定有第一人称手臂 |
| 科幻武器 | [Sci-Fi Modular Weapons and Turrets](https://marketplace.unity.com/packages/3d/props/weapons/sci-fi-modular-weapons-and-turrets-146883) | 模型不等于ADS和换弹动作；另需手臂rig |
| PBR金属贴图 | [Poly Haven许可证](https://polyhaven.com/license) | 其资产为CC0；记录实际资源名称、作者、URL和哈希；网站/API条款另行适用 |
| 英语指挥官、专业音效 | 自行录制或许可明确的供应方 | 清晰自然、离线嵌入许可；不用未经授权教材录音 |

素材采用记录：名称、作者、来源、版本、日期、SHA256、许可原文、授权持有人、获取凭证、原始资产能否向其他开发者交付。未授权付费素材不得放进ZIP，必要时提供购买链接、资源GUID及导入位置。

接入点：替换玩家CameraPivot下ViewModel_TEMP，保留Weapon.model/muzzle并使用ViewModel层；替换敌人visual但保留根Health/NavMeshAgent、稳定ID和命中Collider；环境Default层，改造后重新烘焙NavMesh。B阶段必须接入真实PBR贴图、骨骼动画、烘焙光照、LOD和遮挡剔除。A只含渲染比例、阴影距离和帧率目标设置。近墙枪模仍可能穿插，不计为成熟持枪动画。

不得复制使命召唤、泰坦陨落、命运系列的角色、模型、地图、音频、UI或商标；本次没有包含这些内容。
