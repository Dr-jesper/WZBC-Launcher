**简体中文** | [English](README-EN.md)

<p align="center">
  <img src="Plain%20Craft%20Launcher%202/Images/Wzbc/club-logo.png" alt="WZBC 社团标志" width="88" height="88">
</p>

<h1 align="center">WZBC-Launcher</h1>

<p align="center">温州商学院 Minecraft 社（WZBC MC）的 Windows 启动器：下载游戏、管理账号与实例，一键进入社团服务器。</p>

<p align="center"><b>NOT AN OFFICIAL MINECRAFT PRODUCT. NOT APPROVED BY OR ASSOCIATED WITH MOJANG OR MICROSOFT.</b></p>

![启动器首页](docs/wzbc/images/launcher-home.jpg)

<table>
  <tr>
    <td><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-wide.jpg" alt="校园复建全景"></td>
    <td><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-dorm.jpg" alt="宿舍楼与行道树"></td>
    <td><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-water.jpg" alt="水景与树影"></td>
  </tr>
</table>

<sub>首页轮播使用社团在 Minecraft 中复建的温州商学院校园。</sub>

## 功能

- **社团入口**：首页集中放着社团官网、登录与入服指南、更新日志、皮肤站和校园地图。可以选择启动后直接进入模组服（两条线路）或校园复建服，也可以只启动游戏；每张服务器卡片实时显示图标、在线人数、延迟和 MOTD。
- **游戏与资源**：继承 PCL 的版本下载与安装、模组/整合包/资源包/光影管理和模组依赖处理；支持自定义下载源顺序，可选接入 aria2。
- **账号**：Microsoft、WZBC Skin、LittleSkin、MUA 与离线角色。账号页把“正版验证”和“第三方 / 离线”分成两组，一眼能看出哪些身份核验了游戏所有权。
- **外观**：默认 WZBC 社团紫（#5F1885），另有奶蛙配色和奶蛙黄两套主题，都支持深浅模式；更新或换目录不会重置已选主题。
- **其他**：Java 证书信任修复、Microsoft 账户 3D 皮肤预览、独立的账号与缓存目录（不读取其他启动器的共享账户）。

## 登录方式与所有权说明

| 方式 | 校验内容 | 当前状态 |
| --- | --- | --- |
| Microsoft | 登录或刷新会话时核验 Minecraft 游戏权益（`entitlements/mcstore`）和 Java 档案，通过后才建立可启动的会话 | 可用，使用本项目自有的 Microsoft Client ID |
| WZBC Skin / LittleSkin / MUA | 验证对应皮肤站的账号与角色，**不核验 Minecraft 所有权** | 可用，可进入社团服务器 |
| 离线角色 | 只有本地名称与 UUID，**不核验任何身份或所有权** | 可启动不要求在线认证的本地实例，不能用于社团服务器入口 |

所有启动入口（首页、实例页、服务器卡片、导出启动脚本等）共用一套准入规则：实例设置的认证要求和社团服务器的来源限制都要满足才能启动。细节见 [账号准入策略](docs/wzbc/ACCOUNT-ADMISSION.md)。

![关于页](docs/wzbc/images/launcher-about.jpg)

## 下载与使用

1. 到 [Releases](https://github.com/Dr-jesper/WZBC-Launcher/releases) 下载 `WZBC-Launcher-win-x64.zip`，可以用随附的 `.sha256` 文件核对完整性。
2. 解压后运行 `WZBC-Launcher-win-x64.exe`。程序自带 .NET 运行时，游戏本身仍需要 Java。
3. 在账号区添加皮肤站或离线角色，下载或导入游戏实例，选择“启动后前往”的服务器即可。

服务器版本和准入资格以[入服说明](https://wzbcmc.cn/servers.html)为准。发行包不包含 Minecraft 游戏文件、玩家账号或社团整合包。

## 本地构建

需要 Windows x64 和 .NET 10 SDK，源码路径可以包含中文。

```powershell
# 测试
dotnet test PCL.Core.Test/PCL.Core.Test.csproj -c Beta -p:Platform=x64 --filter 'TestCategory!=Integration'
dotnet test PCL.Launcher.Test/PCL.Launcher.Test.csproj -c Beta -p:Platform=x64

# 构建（凭据文件放在仓库外）
./scripts/conduit/Publish.ps1 -EnvFile 'D:\secrets\wzbc.env' -OutputRoot artifacts/check -BuildOnly
```

凭据文件格式见 [.env.example](.env.example)，只接受 `PCL_MS_CLIENT_ID`（Microsoft 公开应用 ID）和 `PCL_CURSEFORGE_API_KEY` 两项，进程环境变量优先。脚本不执行文件内容，也不会把它打进发行包；构建结束时会校验这些值确实嵌入了 EXE，日志里只显示 True/False，不打印值。不提供凭据也能编译，只是对应功能不可用。完整说明见 [构建文档](docs/wzbc/BUILD.md)。

## 文档

- [隐私说明](PRIVACY.md) · [使用条款](TERMS.md) · [安全报告](SECURITY.md) · [许可范围](LICENSING.md)
- [账号准入策略](docs/wzbc/ACCOUNT-ADMISSION.md) · [Microsoft 服务状态](docs/wzbc/APPID-REVIEW.md) · [当前限制](docs/wzbc/PENDING.md) · [定制说明](docs/wzbc/CUSTOMIZATION.md)

## 署名与致谢

- **校园建筑与素材**：首页轮播中的校园复建作品及社团标志来自温州商学院 Minecraft 社，权利归原权利人，仅授权本项目使用。
- **维护**：[Dr-jesper](https://github.com/Dr-jesper) 与 Codex 共同维护，负责发布与支持。校名只说明社团背景，本项目未获温州商学院官方背书。联系：[1175234170@qq.com](mailto:1175234170@qq.com)。
- **上游**：基于 [Conduit-Club/SHOU-Launcher](https://github.com/Conduit-Club/SHOU-Launcher)（SHOU-PCL，原社团版开发 Moeary / Codex），以及 [PCL Community 的 PCL-CE](https://github.com/PCL-Community/PCL-CE) 和 [龙腾猫跃的 Plain Craft Launcher](https://github.com/Meloong-Git/PCL)（[赞助原作者](https://ifdian.net/a/LTCat)）。

## 许可

混合许可：`Plain Craft Launcher 2/` 目录沿用其 [LICENCE](Plain%20Craft%20Launcher%202/LICENCE) 中的 PCL 分发有限许可；其余代码按根目录 [Apache-2.0](LICENSE) 及各文件声明；第三方依赖按各自许可证。具体范围见 [LICENSING.md](LICENSING.md)。
