**简体中文** | [English](README-EN.md)

<p align="center">
  <img src="Plain%20Craft%20Launcher%202/Images/Wzbc/club-logo.png" alt="WZBC 社团标志" width="88" height="88">
</p>

<h1 align="center">WZBC-Launcher</h1>

<p align="center">温州商学院 Minecraft 社（WZBC MC）的 Windows 启动器——装游戏、管账号、配实例，打开就能进社团服。</p>

<p align="center"><b>NOT AN OFFICIAL MINECRAFT PRODUCT. NOT APPROVED BY OR ASSOCIATED WITH MOJANG OR MICROSOFT.</b></p>

![启动器首页](docs/wzbc/images/launcher-home.jpg)

<table>
  <tr>
    <td><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-wide.jpg" alt="校园复建全景"></td>
    <td><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-dorm.jpg" alt="宿舍楼与行道树"></td>
    <td><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-water.jpg" alt="水景与树影"></td>
  </tr>
</table>

<sub>首页轮播图取自温州商学院 Minecraft 社在游戏内复建的校园实景。</sub>

## 主要功能

- **社团直达**：首页整合了官网、入服指南、更新日志、皮肤站和校园地图。启动时可选直连模组服（双线路）或校园复建服，也可以单纯启动游戏；每张服务器卡片都会实时拉取图标、在线人数、延迟和 MOTD。
- **游戏与资源管理**：完整保留 PCL 的版本下载与安装体验，覆盖模组、整合包、资源包、光影及前置依赖管理；支持调整下载源优先级，也可按需开启 aria2 加速。
- **多账号分组**：支持 Microsoft 正版、WZBC Skin、LittleSkin、MUA 及离线角色。账号区明确分出“正版验证”和“第三方 / 离线”两组，各自是否核验正版所有权一目了然。
- **社团主题外观**：默认采用 WZBC 社团紫（#5F1885），另附奶蛙配色与奶蛙黄两套主题，均适配深浅模式；版本升级或移动目录后仍会保留你的主题选择。
- **实用细节**：内置 Java 证书信任修复、Microsoft 账户 3D 皮肤预览，以及独立的账号与缓存目录，不读取其他启动器的共享账户。

## 登录方式与所有权说明

| 方式 | 校验内容 | 当前状态 |
| --- | --- | --- |
| Microsoft | 登录或刷新会话时核验 Minecraft 游戏权益（`entitlements/mcstore`）与 Java 档案，通过后才建立可启动会话 | 可用，使用本项目自有 Microsoft Client ID |
| WZBC Skin / LittleSkin / MUA | 仅验证对应皮肤站的账号与角色，**不核验 Minecraft 所有权** | 可用，可进入社团服务器 |
| 离线角色 | 仅包含本地名称与 UUID，**不核验任何身份或所有权** | 仅可启动不要求在线认证的本地实例，不可用于社团服务器入口 |

所有启动入口（首页、实例页、服务器卡片、导出的启动脚本等）共用同一套准入校验：必须同时满足实例的认证要求和社团服务器的账号来源限制才能启动。完整规则见 [账号准入策略](docs/wzbc/ACCOUNT-ADMISSION.md)。

![关于页](docs/wzbc/images/launcher-about.jpg)

## 下载与使用

1. 前往 [Releases](https://github.com/Dr-jesper/WZBC-Launcher/releases) 下载 `WZBC-Launcher-win-x64.zip`，可用同页的 `.sha256` 文件校验完整性。
2. 解压后直接运行 `WZBC-Launcher-win-x64.exe`。启动器已自带 .NET 运行时，运行 Minecraft 本体仍需安装 Java。
3. 在账号区登录 Microsoft 正版账号，或添加皮肤站 / 离线角色，准备好游戏实例后，选定“启动后前往”的服务器就能开玩。

具体服务器版本与入服要求请以[入服说明](https://wzbcmc.cn/servers.html)为准。发行包不含 Minecraft 游戏本体、玩家账号或社团整合包。

## 本地构建

环境要求：Windows x64 + .NET 10 SDK，源码放在含中文的路径下也能正常编译。

```powershell
# 运行测试
dotnet test PCL.Core.Test/PCL.Core.Test.csproj -c Beta -p:Platform=x64 --filter 'TestCategory!=Integration'
dotnet test PCL.Launcher.Test/PCL.Launcher.Test.csproj -c Beta -p:Platform=x64

# 打包构建（凭据文件请放在仓库目录之外）
./scripts/conduit/Publish.ps1 -EnvFile 'D:\secrets\wzbc.env' -OutputRoot artifacts/check -BuildOnly
```

凭据格式参考 [.env.example](.env.example)，仅读取 `PCL_MS_CLIENT_ID`（Microsoft 公开应用 ID）与 `PCL_CURSEFORGE_API_KEY` 两项，且进程环境变量优先级更高。构建脚本不会把凭据文件当脚本执行，也不会打进发行包；构建结束会自动检查配置项是否已嵌入 EXE，日志只输出 True/False，绝不打印具体值。不填凭据也能正常编译，只是对应在线能力会保持关闭。详细步骤见 [构建文档](docs/wzbc/BUILD.md)。

## 相关文档

- [隐私说明](PRIVACY.md) · [使用条款](TERMS.md) · [安全报告](SECURITY.md) · [许可范围](LICENSING.md)
- [账号准入策略](docs/wzbc/ACCOUNT-ADMISSION.md) · [Microsoft 服务状态](docs/wzbc/APPID-REVIEW.md) · [当前限制](docs/wzbc/PENDING.md) · [定制说明](docs/wzbc/CUSTOMIZATION.md)

## 署名与致谢

- **校园建筑与视觉素材**：首页轮播中的校园复建作品及社团标志均由温州商学院 Minecraft 社创作，权利归原作者及社团所有，仅授权本项目使用。
- **维护团队**：由 [Dr-jesper](https://github.com/Dr-jesper) 与 Codex 共同维护并负责发布支持。校名仅用于说明社团背景，本项目未获温州商学院官方背书。联系邮箱：[1175234170@qq.com](mailto:1175234170@qq.com)。
- **上游致谢**：基于 [Conduit-Club/SHOU-Launcher](https://github.com/Conduit-Club/SHOU-Launcher)（SHOU-PCL，原社团版开发 Moeary / Codex），以及 [PCL Community 的 PCL-CE](https://github.com/PCL-Community/PCL-CE) 与 [龙腾猫跃的 Plain Craft Launcher](https://github.com/Meloong-Git/PCL)（[赞助原作者](https://ifdian.net/a/LTCat)）。

## 许可证

本项目采用混合许可：`Plain Craft Launcher 2/` 目录沿用其 [LICENCE](Plain%20Craft%20Launcher%202/LICENCE) 中的 PCL 分发有限许可；其余源码适用根目录 [Apache-2.0](LICENSE) 及各文件头部声明；第三方依赖遵循各自许可证。完整范围见 [LICENSING.md](LICENSING.md)。
