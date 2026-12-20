# WZBC-Launcher 构建与打包

更新：2026-12-20。适用于 Windows、.NET 10 SDK，源码路径可以包含中文。

## 准备

- Windows 10/11 x64，安装 .NET 10 SDK；也可以用 `-Dotnet` 指向本地 SDK，例如 `artifacts/toolchain/dotnet/dotnet.exe`。
- 如需嵌入凭据，在**仓库外**准备一个 `.env` 文件（格式见根目录 [.env.example](../../.env.example)）。不要把 `.env` 放进仓库或提交。

`.env` 只支持以下键，值可以加引号，脚本不会展开 `$` 等字符，也不会执行文件内容：

| 键 | 用途 |
| --- | --- |
| `PCL_MS_CLIENT_ID` | 项目自有的 Microsoft Entra 公开应用 ID（GUID，不是密钥） |
| `PCL_CURSEFORGE_API_KEY` | 项目自己的 CurseForge API Key；`CURSEFORGE_API_KEY`、`CURSEFORGE_API` 为兼容别名 |

同名的进程环境变量优先于文件。出现其他键时脚本会直接报错，且错误信息不包含值。

## 测试

```powershell
# Core 离线回归（模拟认证服务）
dotnet test PCL.Core.Test/PCL.Core.Test.csproj -c Beta -p:Platform=x64 --filter 'TestCategory!=Integration' --blame-hang-timeout 2m
# 启动器界面回归
dotnet test PCL.Launcher.Test/PCL.Launcher.Test.csproj -c Beta -p:Platform=x64
# 凭据解析脚本自检
./scripts/conduit/Test-BuildEnvironment.ps1
```

## 构建与打包

```powershell
# 仅构建并校验，不生成 ZIP
./scripts/conduit/Publish.ps1 -EnvFile 'D:\secrets\wzbc.env' -OutputRoot artifacts/check -BuildOnly
# 生成 Windows x64 自包含便携 ZIP 与 SHA-256
./scripts/conduit/Publish.ps1 -EnvFile 'D:\secrets\wzbc.env' -OutputRoot artifacts/package
```

- `-EnvFile` 支持绝对路径或相对仓库根目录的路径。显式传入但文件不存在时脚本会报错；不传时默认读取仓库根目录的 `.env`，没有该文件也可以继续，此时只使用进程环境变量（CI 就是这种情况）。
- 发布后脚本会在生成的单文件 EXE 中逐项确认已配置的值确实被嵌入，并输出 `Microsoft=True/False; CurseForge=True/False; commit=True/False`。日志只报告是否配置和是否嵌入，从不打印值。
- 输出目录必须尚不存在。`-Dotnet` 可指定 SDK，`-Architecture ARM64` 参数保留，当前发行目标为 x64。

## 分发内容

打包脚本严格限定 EXE、LICENSE、LICENCE、BUILD.md、PENDING.md、BUILD-INFO.txt、PRIVACY.md、SECURITY.md、LICENSING.md、TERMS.md。BUILD-INFO 记录提交、源码状态、SDK、配置，以及 Microsoft Client ID 与 CurseForge Key 的嵌入校验结果。运行时账号、配置、缓存、日志、SDK、`.env` 和原始素材不进入 ZIP。

源码生成器只接受 `MS_CLIENT_ID`、`CURSEFORGE_API_KEY`、`GITHUB_SHA` 三项构建输入，其他 `PCL_*` 环境变量不会被嵌入。

## CI 与手动发行

GitHub Actions 只做 BuildOnly 和离线测试，仅上传测试报告，不会自动发布。公开发行由维护者手动完成：检查源码与测试、核对 ZIP 清单和 SHA-256，再上传到本仓库的 Release 附件。

## 账号说明

Microsoft 登录由 MicrosoftProvider 完成游戏权益（`entitlements/mcstore`）和 Java 档案核验后才建立可启动会话。Minecraft Services 已批准本项目自有 Client ID；构建时需通过 `PCL_MS_CLIENT_ID` 注入，否则该构建不启用 Microsoft 登录。皮肤站和离线角色按 [ACCOUNT-ADMISSION.md](ACCOUNT-ADMISSION.md) 与实例规则启动，不核验 Minecraft 所有权。
