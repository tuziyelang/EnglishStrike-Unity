# English Strike / Unity 安卓 FPS 工程

**这是里程碑 A 的源码工程。APK、编译和运行的真实状态见 Docs/STATUS.zh-CN.md 及 Logs。临时模型不能作为最终画面交付。**

工程目标：Unity 6.3 LTS（固定 6000.3.22f1）、C#、URP、Input System、ARM64 IL2CPP 原生安卓 APK。没有网页、业务数据库连接、联网登录、GMS、广告或内购。

## 打开和运行

1. 在 Unity Hub 安装 6000.3.22f1，勾选 Android Build Support、Android SDK & NDK Tools、OpenJDK。通过 Hub 正常激活适用的 Unity 许可。
2. 解压整个 EnglishStrike 文件夹，Hub 中 Add project from disk，选择同时包含 Assets / Packages / ProjectSettings 的目录。
3. 首次导入需要下载缺少的 Unity 包；构建时可能需要联网，游戏运行不依赖网络。
4. 等待脚本编译；首次 GUI 导入自动创建 CombatLab。未创建时使用菜单 English Strike → 1. Generate Milestone A Scene。
5. 打开 Assets/EnglishStrike/Generated/CombatLab.unity，Play 后选择 CONTINUE。遇 Console 错误须先修复，不能把源码存在当作已经可玩。
6. 测试场目标：击败 6 个移动哨兵/无人机，再到北端青色撤离标记。玩家会受到反击，死亡可从入口重试；击败敌人补备用弹药；通关奖励只领一次。

| 平台 | 操作 |
| --- | --- |
| 手机 | 左摇杆移动，右空白区域拖动视角；FIRE射击、ADS开镜、RELOAD换弹、JUMP跳、CROUCH蹲、SPRINT冲刺、PAUSE暂停 |
| 电脑 | WASD与鼠标；左键射击、右键ADS、R换弹、Space跳、Ctrl蹲、Shift冲刺、Esc暂停 |

暂停界面可调整灵敏度、效果音、三个渲染档位和30/60帧目标。A没有英语配音，因此没有假装可用的语音滑块；voiceVolume字段只为后续预留。枪模动画目前为程序位移，不含骨骼手臂与专业动作。

## 安卓构建

菜单 English Strike → 2. Build Android APK (A Development)，默认输出 Builds/EnglishStrike-A.apk。

Windows PowerShell（按实际安装路径调整）：

```powershell
$env:UNITY_EDITOR = 'C:\Program Files\Unity\Hub\Editor\6000.3.22f1\Editor\Unity.exe'
$env:ES_VERSION_CODE = '1'
.\Tools\build-android.ps1
```

Linux/macOS：

```bash
export UNITY_EDITOR='/实际安装目录/Editor/Unity'
export ES_VERSION_CODE=1
./Tools/build-android.sh
```

macOS可执行文件通常位于 Unity.app/Contents/MacOS/Unity。建议用Hub配套依赖；Unity6.3核验基线为 NDK r27c、JDK17、SDK Build Tools36，具体以Hub为该版本安装的工具为准。官方说明：https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/android/getting-started/sdksetup/supported-dependency-versions 。

开发脚本使用本机调试签名。更新必须保持包名、签名并递增ES_VERSION_CODE；换电脑须保留签名身份。正式发布私钥不包含在工程中。用覆盖安装更新，不要先卸载，以免丢存档。

## 检查

```bash
./Tools/test-unity.sh
python3 Tools/verify-apk.py Builds/EnglishStrike-A.apk
```

APK结构脚本只验证ZIP完整性和ARM64 IL2CPP文件，不证明签名有效、安装成功或可玩。EditMode测试弹药守恒、重复换弹和损坏存档恢复；PlayMode测试场景加载、敌人移动、开火换弹及撤离读档。真机验收见 Docs/DEVICE_TEST_PLAN.zh-CN.md。

静态语法检查：安装 tree-sitter 和 tree-sitter-c-sharp 后运行 `python3 Tools/static-check.py`，它不代替Unity编译或游戏测试。

## 目录与存档

Runtime包含FPS、敌人、HUD、会话与存档；Editor生成URP场景/NavMesh并构建；Tests含逻辑和场景测试；Content是尚未接入A的Welcome/Unit1草稿；Audio为原创临时机械音效；Docs与Logs包含状态、授权、后续首关规格及真实检查记录。

存档是 Application.persistentDataPath 中的 english-strike-v1.json，带SHA256损坏检查、临时写入、原子替换（平台支持时）及.bak备份。校验不是防作弊加密。每15秒以及击败敌人、换弹完成、暂停/切后台时保存。强制结束时只能恢复最后一次成功保存，无法保证最后一帧；卸载可能清除数据。

生成场景菜单会重建灰盒测试场，人工改造前另存场景。构建只在场景不存在时生成，避免每次覆盖人工修改。
