**简体中文** | [English](README-EN.md)

<p align="center">
  <img src="docs/wzbc/images/logo.png" alt="WZBC-Launcher" width="96" height="96">
</p>

<h1 align="center">WZBC-Launcher</h1>

<p align="center">温州商学院 Minecraft 社（WZBC MC）的 Windows 启动器，基于 PCL 开发，用于安装和管理游戏，并连接社团服务器。</p>

<p align="center">
  <a href="https://github.com/Dr-jesper/WZBC-Launcher/releases"><img alt="Release" src="https://img.shields.io/github/v/release/Dr-jesper/WZBC-Launcher?label=release&color=5F1885"></a>
  <img alt="Windows x64" src="https://img.shields.io/badge/Windows-x64-0078D4">
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4">
  <a href="LICENSING.md"><img alt="License" src="https://img.shields.io/badge/license-Apache--2.0%20%2B%20PCL-lightgrey"></a>
</p>

<p align="center"><b>NOT AN OFFICIAL MINECRAFT PRODUCT. NOT APPROVED BY OR ASSOCIATED WITH MOJANG OR MICROSOFT.</b></p>

## 界面预览

<table>
  <tr>
    <th width="50%">浅色</th>
    <th width="50%">深色</th>
  </tr>
  <tr>
    <td><img src="docs/wzbc/images/home-light.jpg" alt="首页（浅色）"></td>
    <td><img src="docs/wzbc/images/home-dark.jpg" alt="首页（深色）"></td>
  </tr>
  <tr>
    <th>资源下载</th>
    <th>个性化</th>
  </tr>
  <tr>
    <td><img src="docs/wzbc/images/download.jpg" alt="模组下载页"></td>
    <td><img src="docs/wzbc/images/personalize.jpg" alt="个性化设置页"></td>
  </tr>
</table>

首页左侧为账号面板，右侧为社团信息和“启动后前往”服务器选择，背景为校园复建轮播图。服务器卡片每 30 秒刷新一次，显示服务器图标、在线人数、延迟和 MOTD。选择一台服务器后，游戏启动时会自动加入该服务器。

## 校园实景

首页背景轮播展示的是社团成员在 Minecraft 中复建的温州商学院校园。

<table>
  <tr>
    <td width="33%"><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-wide.jpg" alt="校园全景"></td>
    <td width="33%"><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-dorm.jpg" alt="宿舍楼与行道树"></td>
    <td width="33%"><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-water.jpg" alt="水景"></td>
  </tr>
  <tr>
    <td align="center"><sub>校园全景</sub></td>
    <td align="center"><sub>宿舍楼与行道树</sub></td>
    <td align="center"><sub>水景与树影</sub></td>
  </tr>
  <tr>
    <td><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-walk.jpg" alt="校园步道"></td>
    <td><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-court.jpg" alt="运动场"></td>
    <td><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-gym.jpg" alt="体育馆"></td>
  </tr>
  <tr>
    <td align="center"><sub>校园步道</sub></td>
    <td align="center"><sub>运动场</sub></td>
    <td align="center"><sub>体育馆与宿舍区</sub></td>
  </tr>
</table>

## 主要功能

- **社团服务器**：首页提供社团官网、入服指南、更新日志、皮肤站和校园地图的入口。启动时可以选择进入模组服（两条线路）或校园复建服，也可以只启动游戏。
- **游戏与资源管理**：保留 PCL 的下载与安装功能，支持模组、整合包、资源包、光影和前置库。下载源的优先级可以调整，并可选用 aria2 加速。
- **账号管理**：支持 Microsoft 正版、WZBC Skin、LittleSkin、MUA 和离线角色。账号列表分为“正版验证”和“第三方 / 离线”两组，用于区分是否核验 Minecraft 所有权。
- **主题**：默认使用 WZBC 紫（#5F1885），另提供奶蛙配色和奶蛙黄两套主题，均支持浅色和深色模式。主题设置在升级或移动目录后保留；首页轮播图可以替换为自定义图片。
- **其他**：内置 Java 证书信任修复和 Microsoft 账号 3D 皮肤预览。账号与缓存目录独立存放，不读取其他启动器的共享账号。

## 登录方式与所有权

| 方式 | 校验内容 | 当前状态 |
| --- | --- | --- |
| Microsoft | 登录或刷新会话时核验 Minecraft 游戏权益（`entitlements/mcstore`）与 Java 档案，通过后才建立可启动会话 | 可用，使用本项目自有 Microsoft Client ID |
| WZBC Skin / LittleSkin / MUA | 只验证对应皮肤站的账号与角色，**不核验 Minecraft 所有权** | 可用，可进入社团服务器 |
| 离线角色 | 只有本地名称与 UUID，**不核验任何身份或所有权** | 仅可启动不要求在线认证的本地实例，不能用于社团服务器入口 |

所有启动入口（首页、实例页、服务器卡片、导出的启动脚本等）使用同一套准入规则：只有同时满足实例的认证要求和社团服务器的账号来源限制，才能启动游戏。完整规则见 [账号准入策略](docs/wzbc/ACCOUNT-ADMISSION.md)。

<p align="center"><img src="docs/wzbc/images/about.jpg" alt="关于页" width="80%"></p>

## 下载与使用

**macOS（Apple 芯片）** 不受这两个登录问题影响，无需更新。首次安装请下载 [v1.3.0 的 WZBC-Launcher-macos-arm64.zip](https://github.com/Dr-jesper/WZBC-Launcher/releases/download/v1.3.0/WZBC-Launcher-macos-arm64.zip)。

**Windows x64 最新正式版 v1.3.1** 修复了微软会话过期后无法自动续期，以及从皮肤站导入角色后首次启动失败的问题。

1. 从 [Windows v1.3.1 发布页](https://github.com/Dr-jesper/WZBC-Launcher/releases/tag/v1.3.1) 下载 `WZBC-Launcher-win-x64-v1.3.1.zip`。
2. 解压后运行 `WZBC-Launcher-win-x64.exe`。启动器已包含 .NET 运行时，运行 Minecraft 仍需要 Java。
3. 登录 Microsoft 账号，或添加皮肤站账号、离线角色；准备好游戏实例后，在“启动后前往”中选择服务器并启动游戏。

服务器版本与入服要求以 [入服说明](https://wzbcmc.cn/servers.html) 为准。发行包不包含 Minecraft 游戏文件、玩家账号或社团整合包。

## 本地构建

需要 Windows x64 和 .NET 10 SDK，源码路径中包含中文字符不影响编译。

```powershell
# 运行测试
dotnet test PCL.Core.Test/PCL.Core.Test.csproj -c Beta -p:Platform=x64 --filter 'TestCategory!=Integration'
dotnet test PCL.Launcher.Test/PCL.Launcher.Test.csproj -c Beta -p:Platform=x64

# 构建（凭据文件放在仓库目录之外）
./scripts/conduit/Publish.ps1 -EnvFile 'D:\secrets\wzbc.env' -OutputRoot artifacts/check -BuildOnly
```

凭据格式见 [.env.example](.env.example)。构建脚本只读取 `PCL_MS_CLIENT_ID`（Microsoft 公开应用 ID）和 `PCL_CURSEFORGE_API_KEY`，进程环境变量优先。凭据文件不会被执行，也不会打入发行包；构建完成后，脚本会检查这些配置是否已嵌入 EXE，日志只输出 True/False，不输出具体值。未提供凭据时仍可编译，相应的在线功能保持关闭。详见 [构建文档](docs/wzbc/BUILD.md)。

仓库同时包含跨平台桌面端（Windows / macOS）源码，macOS 版本通过 GitHub Actions 构建。

## 相关文档

- [隐私说明](PRIVACY.md) · [使用条款](TERMS.md) · [安全报告](SECURITY.md) · [许可范围](LICENSING.md)
- [账号准入策略](docs/wzbc/ACCOUNT-ADMISSION.md) · [构建文档](docs/wzbc/BUILD.md) · [当前限制](docs/wzbc/PENDING.md) · [定制说明](docs/wzbc/CUSTOMIZATION.md)

## 署名与致谢

- **维护**：[Dr-jesper](https://github.com/Dr-jesper)，负责发布与支持。联系邮箱：[1175234170@qq.com](mailto:1175234170@qq.com)。
- **社团与素材**：校园复建作品和社团标志由温州商学院 Minecraft 社创作，权利归原作者及社团所有，仅授权本项目使用。校名只用于说明社团背景，本项目未获温州商学院官方背书。
- **上游项目**：本项目基于 [Conduit-Club/SHOU-Launcher](https://github.com/Conduit-Club/SHOU-Launcher)（SHOU-PCL，原社团版作者 [Moeary](https://github.com/Moeary)）、[PCL Community 的 PCL-CE](https://github.com/PCL-Community/PCL-CE) 和 [龙腾猫跃的 Plain Craft Launcher](https://github.com/Meloong-Git/PCL) 开发。如需支持 PCL 原作者，可前往 [爱发电赞助](https://ifdian.net/a/LTCat)。

## 许可证

本项目采用混合许可：`Plain Craft Launcher 2/` 目录沿用其 [LICENCE](Plain%20Craft%20Launcher%202/LICENCE) 中的 PCL 分发有限许可；其余源码适用根目录 [Apache-2.0](LICENSE) 及各文件头部声明；第三方依赖遵循各自许可证。完整范围见 [LICENSING.md](LICENSING.md)。
