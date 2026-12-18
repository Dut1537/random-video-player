# 推送到 GitHub 并产出安装包（手动步骤）

GitHub 连接器为只读权限，无法代替你的账号 fork / 建仓 / 推送，因此最后这一步需要你本地执行。
全程约 3 分钟。

## 前置
- 本机已安装 Git 并已登录 GitHub（`git config --global user.name` / `user.email`，以及凭据管理器已保存 token）。
- 本地源码目录：`D:\WorkBuddy\2026-12-18-11-40-57\Screenbox`

## 步骤 1：在 GitHub 网页上新建一个公开仓库
打开 https://github.com/new
- Repository name：`random-video-player`
- 选 **Public**（GPL-3.0 要求源码公开；设为 Private 则不算履行开源义务）
- **不要**勾选 "Add a README / .gitignore / license"（本地已包含）
- 点 Create repository，复制出现的仓库地址（形如 `https://github.com/<你的用户名>/random-video-player.git`）

## 步骤 2：本地推送
在终端执行（把 `<你的用户名>` 替换为实际用户名）：

```bash
cd "D:/WorkBuddy/2026-12-18-11-40-57/Screenbox"
git remote add origin https://github.com/<你的用户名>/random-video-player.git
git branch -M main
git push -u origin main
```

> 首次 push 若弹出登录框，用浏览器登录 GitHub 授权即可（或用 Personal Access Token 作为密码）。

## 步骤 3：云端产包
1. 打开你的仓库页面 → `Actions` 标签。
2. 首次进入若提示 "Workflows aren't being run on this forked repository" 或 Actions 未启用，点 **Enable workflows**（新仓库一般默认启用）。
3. 左侧选择 **Build unsigned app package** → 点 **Run workflow** → 分支选 `main` → 绿色按钮 **Run workflow**。
4. 等待几分钟，运行完成后在页面下方 **Artifacts** 处下载 `*.msixbundle`（浏览器需登录 GitHub）。

## 步骤 4：安装
1. Windows 10/11 打开「设置 → 更新和安全 → 开发者选项 → 开发人员模式」。
2. 双击下载的 `.msixbundle` → 安装。
3. 首次启动会弹出「选择视频文件夹」，选中你的视频目录后自动洗牌播放。

## 常见问题
- **Actions 里看不到 Build unsigned app package**：确认 `.github/workflows/build-unsigned-app.yml` 已随源码推送（本地已包含）。
- **构建失败**：把 Actions 的报错日志贴回对话，我按错误逐项修正。
- **安装时提示证书/签名**：未签名侧载包需按步骤 4 开启开发人员模式；若仍失败，可在 PowerShell（管理员）用 `Add-AppxPackage -Path <包路径>` 安装。
