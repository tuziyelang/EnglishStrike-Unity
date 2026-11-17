# English Strike — Unity Build Automation 安卓APK最小部署

**状态：这是一个待导入/待真实编译的补丁，不是已经生成的 APK。**

## 与原工程的关系

- 仓库：`tuziyelang/EnglishStrike-Unity`（私有）；以现有 `main` 为基础，建议先建独立分支并审查后合并。
- Unity版本：`6000.3.22f1`，不要擅自用不兼容的版本代替。
- 新增 `Assets/EnglishStrike/Editor/CloudBuildPrepare.cs` 及其 `.meta`；不删除或覆盖原文件。
- 原仓库的 `FirstImport` 在 batch mode 下不会自动生成 `CombatLab.unity`。云端构建的 **Pre-export method** 必须填写：
  `EnglishStrike.Editor.CloudBuildPrepare.PrepareAndroid`
- 该钩子发现 `CombatLab.unity` 不存在时，调用现有 `ProjectBuilder.Generate()` 生成场景、NavMesh、材质及 URP 配置，然后设置 Android ARM64、IL2CPP、APK 和启动场景；由 Unity Build Automation 本身执行 BuildPlayer。
- 原始工具 `Tools/build-android.sh` / `.ps1` 仍用于具备 Unity 编辑器及许可证的本机构建，**不要**把它们填到 Unity Cloud 的 Pre-Build Script 里以免执行双重编译。

## 设置 Unity Cloud（一次性手动授权）

1. 在 `https://cloud.unity.com/` 登录 Unity 帐号，选择 `DevOps → Build Automation`。按页面要求创建/选择项目；费用、套餐、配额以页面实时说明为准。
2. 在 `Source control` 中连接 **GitHub 私人仓库** `tuziyelang/EnglishStrike-Unity`，仅授予所需的仓库访问权限。可以按 Unity 官方指引使用 GitHub 授权令牌或只读 SSH deploy key；不要把令牌/密钥发进聊天或加入代码仓库。
3. 在 `Configurations` 创建 Android 构建配置：
    - Repository branch：包含这个补丁的分支（审查/合并后选 `main`）。
    - Project subfolder：留空（`Assets/Packages/ProjectSettings` 在仓库根目录）。
    - Unity version：使用 `ProjectSettings/ProjectVersion.txt` 指定的 `6000.3.22f1`，前提是云端有该版本；如果没有，**停止并报告**，不要未经审查改变引擎版本。
    - Platform：Android；编译器工具链使用与Unity版本兼容的默认SDK/NDK/JDK。
    - Android application ID：`com.englishstrike.training`。
    - Signing credentials：**Auto-generated debug keystore (for development only)**。
    - Advanced → Platform specific (Android) → `Build app bundles (.aab) instead of an APK`：**关闭**。
    - Advanced → Script hooks → **Pre-Export Method**：`EnglishStrike.Editor.CloudBuildPrepare.PrepareAndroid`。
    - 暂时关闭Auto-build，以免多次失败消耗额度；先手动执行首构建。
4. 首次构建如果报脚本编译/Unity Package Manager/场景生成/Gradle错误，应下载并保留 **完整 Unity 编辑器日志及构建日志**，先定位错误再重新构建。不可把静态C#检查当作真实Unity编译通过。
5. 首次真正生成 APK 后，检查 ZIP 结构（`Tools/verify-apk.py`）、Android签名 (`apksigner verify`) 与 `arm64-v8a` 库文件，然后在一加安卓手机上真实安装、启动并验证触控、射击、敌人、存档。真机测试项目参考 `Docs/DEVICE_TEST_PLAN.zh-CN.md`。

## 完成判据

只有同时满足 **(1) Unity云端构建成功 (2) 已下载且能验证签名的APK (3) 实机安装/启动/功能测试通过**，才能宣布里程碑A交付。此补丁仅解决云构建之前的项目场景准备工作，不能保证一次就构建成功。

官方文档：
- https://docs.unity.com/en-us/build-automation/get-started-with-build-automation/connect-your-version-control-system
- https://docs.unity.com/en-us/build-automation/basic-build-configuration/overview
- https://docs.unity.com/en-us/build-automation/advanced-build-configuration/run-custom-scripts-during-the-build-process
- https://docs.unity.com/en-us/build-automation/sign-build-artifacts/sign-an-android-application
