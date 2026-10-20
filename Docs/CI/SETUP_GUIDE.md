# GitHub Actions 免费构建配置指南

目标：用 GitHub Actions 免费额度（私有仓库 2000 分钟/月）替代 Unity Cloud Build，
在云端打包 Android APK。每月可打约 60 次，每次约 30 分钟。

## 一、一次性配置（约 30 分钟）

### 第 1 步：添加两个 workflow 文件（手动，需仓库管理员）

> Muse 的 GitHub 连接不能推送 `.github/workflows/`（403），需要人工添加。

在 GitHub 网页进入仓库 tuziyelang/EnglishStrike-Unity：

1. 点 **Add file → Create new file**
2. 路径填 `.github/workflows/activation.yml`，内容复制仓库内 `Docs/CI/activation.yml`
3. 提交
4. 再建 `.github/workflows/build-android.yml`，内容复制仓库内 `Docs/CI/build-android.yml`
5. 提交

### 第 2 步：生成 .alf 激活请求文件

1. 仓库 **Actions** 标签 → 点 **Request Unity Activation File**
2. 点 **Run workflow**
3. 等约 2 分钟完成，点进这次运行 → 下方 **Artifacts** 下载 `Unity_v6000.3.22f1.alf`

### 第 3 步：在 Unity 官网激活，拿到 .ulf 许可证

1. 打开 https://license.unity3d.com/manual ，用 Unity 账号登录
2. 上传第 2 步的 .alf 文件
3. 按页面指引选 **Unity Personal** 许可，下载 `.ulf` 文件

### 第 4 步：把许可证和账号存到 GitHub Secrets

仓库 → **Settings → Secrets and variables → Actions → New repository secret**，依次添加：

| Name | Value |
|------|-------|
| `UNITY_LICENSE` | 打开 .ulf 文件，复制**全部文本内容**粘贴 |
| `UNITY_EMAIL` | Unity 账号邮箱 |
| `UNITY_PASSWORD` | Unity 账号密码 |

> Secrets 是加密存储的，仓库成员在页面也看不到原文。

## 二、日常使用

- **手动构建**：Actions 标签 → **Build Android APK** → Run workflow，选分支
- **自动构建**：推送到 `feature/issue-4-listening-combat` 或 `feature/hud-redesign-04` 自动触发
- **下载 APK**：运行完成后在 Artifacts 下载 `EnglishStrike-Android`

## 三、注意事项

- Unity 版本必须保持 `6000.3.22f1`，与项目一致。
- 若项目里没有自定义 `BuildScript.PerformAndroidBuild`，把 workflow 中
  `buildMethod` 一行删掉，unity-builder 会用默认场景构建。
- 免费额度为私有仓库 2000 分钟/月，超出后 Actions 停跑，不会超支扣费
  （除非绑定了付费方式并开启超额）。
- 许可证为 Unity Personal：年收入/融资低于 20 万美元的个人与小团队免费使用。

## 四、费用对比

| 方案 | 免费额度 | 每次构建（约30分钟） |
|------|----------|----------------------|
| Unity Cloud Build | 200 分钟/月 | 免费额度外 $0.02/分钟 ≈ $0.6 |
| GitHub Actions | 2000 分钟/月 | 额度内 $0 |
| 本地笔记本构建 | 无限 | $0（电费忽略） |
