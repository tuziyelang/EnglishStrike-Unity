# 武汉真实城市地图 Phase 1：数据审计报告

日期：2026-10-19
分支：feature/wuhan-map-phase1
样板区：黄鹤楼（30.5456N, 114.2994E）周边 300m × 300m

## 一、数据源：OpenStreetMap

### 获取方式
- OSM 官方 API（api.openstreetmap.org）直接下载 XML，实测可用
- Overpass API 从本机网络不可达（406/500），不作为主要渠道
- Geofabrik 提供中国区定期切片，可作为备用离线源

### 样板区数据覆盖（bbox 114.2949,30.5443,114.3003,30.5497）
| 类型 | 数量 | 说明 |
|------|------|------|
| 建筑轮廓 | 67 | 全部为真实测绘多边形 |
| 建筑高度 | 1/67 | 仅黄鹤楼本体有 height=51.4 |
| 建筑层数 | 10/67 | 有 building:levels 标签 |
| 道路 | 121 | 含 primary/secondary/tertiary/residential/footway/pedestrian/steps 等完整分级 |
| 地标 | 5+ | 黄鹤楼、白云阁、千禧钟、黄鹤楼公园、司门口地铁站 |

### 地标详情（实测）
- **黄鹤楼**：building=tower，5 层，height=51.4m，1985 年重建版，有完整多语言名称
- **白云阁**：building=pavilion，旅游景点
- **千禧钟**：man_made=tower，钟楼
- **司门口黄鹤楼站**：地铁站，railway=station

### 缺失数据（必须标记，不得虚构）
- ❌ 66/67 栋建筑无高度数据 → 游戏中只能按层数估算（层数×3m）或标记为"高度未知"
- ❌ 无建筑外观/材质数据 → 只能做轮廓拉伸体，**不能声称还原真实外观**
- ❌ 无桥梁结构数据（长江大桥不在样板区内，外围需另查）
- ❌ 无地形高程数据（蛇山 61.7m 海拔为文字资料，非 OSM 实测）
- ❌ 户部巷商铺细节缺失（仅有道路轮廓）

## 二、授权：ODbL

- OSM 数据采用 Open Database License（ODbL）
- **游戏商用允许**，无需付费
- **必须署名**：游戏内启动画面、设置菜单或关于页标注 "© OpenStreetMap contributors" + 链接 openstreetmap.org/copyright
- Share-Alike 仅针对数据库本身，游戏作为 Produced Work 不强制开源
- 不得声称 OSM 数据为自有测绘

## 三、坐标转换方案

- OSM 使用 WGS84 经纬度
- 转换：以样板区中心（114.2976E, 30.5470N）为原点
  - X = (lon - lon0) × 111320 × cos(lat0) ≈ (lon - lon0) × 96200
  - Z = -(lat - lat0) × 110540（Unity 为左手系，北向为 -Z 或 +Z 按项目约定）
- 300m 范围内平面近似误差 < 1cm，可忽略地球曲率
- 武汉其他区域复用同一公式，仅更换原点

## 四、Unity 导入工具评估

| 工具 | 状态 | 结论 |
|------|------|------|
| OSM City Builder（Asset Store） | 付费约 $30 | 用户明确暂不购买，排除 |
| 自研导入脚本 | 可行 | OSM XML 解析简单，建筑轮廓→Extrude，道路→Spline/RoadMesh |
| Cesium for Unity | 免费，支持 3D Tiles | 需在线加载 Google 3D Tiles（有中国区合规风险），暂不采用 |

**决策**：自研轻量 OSM XML → Unity Mesh 导入器，离线运行，无外部依赖。

## 五、下一步清单

1. [ ] 编写 OSM XML 解析器（建筑轮廓、道路中心线）
2. [ ] 建筑轮廓拉伸为 3D 体块（有高度用真实值，无高度按层数×3m，无层数标记未知）
3. [ ] 道路按 highway 分级生成不同宽度路面
4. [ ] 黄鹤楼按真实 51.4m 高度、5 层结构程序化建模（明确标注为示意模型，非实测外观）
5. [ ] 游戏内 OSM 署名 UI
6. [ ] 独立 WuhanSample 场景，不碰 CombatLab
7. [ ] Unity 编辑器截图验证

## 六、严格遵守

- 所有建筑高度缺失必须标记，不得编造
- 不得使用高德/百度/Google 的影像或 3D 数据
- 不得声称程序化建筑外观为真实还原
- 本阶段不触发 Cloud Build，不购买任何服务
