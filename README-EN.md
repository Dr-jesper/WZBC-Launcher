[简体中文](README.md) | **English**

<p align="center">
  <img src="docs/wzbc/images/logo.png" alt="WZBC-Launcher" width="96" height="96">
</p>

<h1 align="center">WZBC-Launcher</h1>

<p align="center">A Windows launcher for the Wenzhou Business College Minecraft Club (WZBC MC). It is based on PCL and is used to install and manage the game and to connect to the club servers.</p>

<p align="center">
  <a href="https://github.com/Dr-jesper/WZBC-Launcher/releases"><img alt="Release" src="https://img.shields.io/github/v/release/Dr-jesper/WZBC-Launcher?label=release&color=5F1885"></a>
  <img alt="Windows x64" src="https://img.shields.io/badge/Windows-x64-0078D4">
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4">
  <a href="LICENSING.md"><img alt="License" src="https://img.shields.io/badge/license-Apache--2.0%20%2B%20PCL-lightgrey"></a>
</p>

<p align="center"><b>NOT AN OFFICIAL MINECRAFT PRODUCT. NOT APPROVED BY OR ASSOCIATED WITH MOJANG OR MICROSOFT.</b></p>

## Screenshots

<table>
  <tr>
    <th width="50%">Light</th>
    <th width="50%">Dark</th>
  </tr>
  <tr>
    <td><img src="docs/wzbc/images/home-light.jpg" alt="Home page, light theme"></td>
    <td><img src="docs/wzbc/images/home-dark.jpg" alt="Home page, dark theme"></td>
  </tr>
  <tr>
    <th>Downloads</th>
    <th>Personalization</th>
  </tr>
  <tr>
    <td><img src="docs/wzbc/images/download.jpg" alt="Mod download page"></td>
    <td><img src="docs/wzbc/images/personalize.jpg" alt="Personalization settings"></td>
  </tr>
</table>

The home page shows the account panel on the left and the club information and "Launch to" server selection on the right, over a slideshow of the campus rebuild. Server cards refresh every 30 seconds and show the server icon, player count, latency, and MOTD. When a server is selected, the game joins it automatically after launch. The interface is in Chinese.

## The campus in Minecraft

The home page slideshow shows the Wenzhou Business College campus as rebuilt in Minecraft by club members.

<table>
  <tr>
    <td width="33%"><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-wide.jpg" alt="Campus overview"></td>
    <td width="33%"><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-dorm.jpg" alt="Dormitories and avenue trees"></td>
    <td width="33%"><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-water.jpg" alt="Waterfront"></td>
  </tr>
  <tr>
    <td align="center"><sub>Campus overview</sub></td>
    <td align="center"><sub>Dormitories and avenue trees</sub></td>
    <td align="center"><sub>Waterfront</sub></td>
  </tr>
  <tr>
    <td><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-walk.jpg" alt="Campus walkway"></td>
    <td><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-court.jpg" alt="Sports ground"></td>
    <td><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-gym.jpg" alt="Gym"></td>
  </tr>
  <tr>
    <td align="center"><sub>Walkway</sub></td>
    <td align="center"><sub>Sports ground</sub></td>
    <td align="center"><sub>Gym and dormitory area</sub></td>
  </tr>
</table>

## Features

- **Club servers**: the home page links to the club website, joining guide, changelog, skin site, and campus map. At launch you can join the modded server (two routes) or the campus rebuild server, or start the game without joining a server.
- **Game and content management**: PCL's download and installation features are retained, covering mods, modpacks, resource packs, shaders, and dependencies. Download source priority is configurable, and aria2 acceleration is available.
- **Accounts**: Microsoft, WZBC Skin, LittleSkin, MUA, and offline profiles are supported. The account list is divided into "Verified" and "Third-party / offline" groups to show which methods verify Minecraft ownership.
- **Themes**: WZBC purple (#5F1885) is the default, with two Naiwa themes as alternatives; all support light and dark modes. The selected theme is kept after updates or folder moves, and the home page slideshow can use custom images.
- **Other**: Java certificate trust repair and 3D skin previews for Microsoft accounts are included. Accounts and caches are stored in separate folders, and shared accounts from other launchers are not read.

## Sign-in methods and ownership

| Method | What is checked | Status |
| --- | --- | --- |
| Microsoft | Verifies Minecraft entitlements (`entitlements/mcstore`) and the Java profile on sign-in or session refresh before creating a launchable session | Available, using this project's own Microsoft client ID |
| WZBC Skin / LittleSkin / MUA | Authenticates against the skin site only. **Does not verify Minecraft ownership** | Available, accepted on club servers |
| Offline | Local username and UUID only. **No identity or ownership verification** | Local instances without online authentication only; not accepted for club server entries |

All launch paths (the home page, instance list, server cards, exported launch scripts, and so on) apply the same admission rules: the game starts only when both the instance's authentication requirement and the club server's allowed account sources are satisfied. See [account admission](docs/wzbc/ACCOUNT-ADMISSION.md) (Chinese) for the full rules.

<p align="center"><img src="docs/wzbc/images/about.jpg" alt="About page" width="80%"></p>

## Download and use

**macOS (Apple silicon)** is unaffected and needs no update. For a new installation, download [WZBC-Launcher-macos-arm64.zip from v1.3.0](https://github.com/Dr-jesper/WZBC-Launcher/releases/download/v1.3.0/WZBC-Launcher-macos-arm64.zip).

**Windows x64 v1.3.1** is the latest stable Windows release. It fixes automatic renewal of expired Microsoft sessions and the first launch with a profile imported from a skin server.

1. Download `WZBC-Launcher-win-x64-v1.3.1.zip` from the [Windows v1.3.1 release page](https://github.com/Dr-jesper/WZBC-Launcher/releases/tag/v1.3.1).
2. Extract it and run `WZBC-Launcher-win-x64.exe`. The .NET runtime is included; Minecraft itself still requires Java.
3. Sign in with a Microsoft account, or add a skin-site account or offline profile. Once an instance is set up, choose a server under "Launch to" and start the game.

Current server versions and joining requirements are listed in the [joining guide](https://wzbcmc.cn/servers.html). Release archives do not include Minecraft game files, player accounts, or club modpacks.

## Building from source

Requires Windows x64 and the .NET 10 SDK. Source paths containing non-ASCII characters are supported.

```powershell
# Run tests
dotnet test PCL.Core.Test/PCL.Core.Test.csproj -c Beta -p:Platform=x64 --filter 'TestCategory!=Integration'
dotnet test PCL.Launcher.Test/PCL.Launcher.Test.csproj -c Beta -p:Platform=x64

# Build (keep the credential file outside the repository)
./scripts/conduit/Publish.ps1 -EnvFile 'D:\secrets\wzbc.env' -OutputRoot artifacts/check -BuildOnly
```

See [.env.example](.env.example) for the credential format. The build script reads only `PCL_MS_CLIENT_ID` (the public Microsoft app ID) and `PCL_CURSEFORGE_API_KEY`, and process environment variables take precedence. The credential file is never executed or included in a release package. After the build, the script checks that the configured values are embedded in the EXE and logs only True/False, never the values themselves. Builds without credentials still succeed, with the corresponding online features disabled. See the [build guide](docs/wzbc/BUILD.md) (Chinese) for details.

The repository also contains the cross-platform desktop source for Windows and macOS; macOS builds are produced by GitHub Actions.

## Documentation

- [Privacy](PRIVACY.md) · [Terms](TERMS.md) · [Security](SECURITY.md) · [License scope](LICENSING.md)
- [Account admission](docs/wzbc/ACCOUNT-ADMISSION.md) · [Build guide](docs/wzbc/BUILD.md) · [Known limits](docs/wzbc/PENDING.md) · [Customization](docs/wzbc/CUSTOMIZATION.md)

## Credits

- **Maintainer**: [Dr-jesper](https://github.com/Dr-jesper), responsible for releases and support. Contact: [1175234170@qq.com](mailto:1175234170@qq.com).
- **Club and artwork**: the campus rebuild and club logo were created by the Wenzhou Business College Minecraft Club; rights remain with their creators and the club, and they are licensed for use in this project only. The college name is used only to describe the club's background; this project is not endorsed by Wenzhou Business College.
- **Upstream**: this project is based on [Conduit-Club/SHOU-Launcher](https://github.com/Conduit-Club/SHOU-Launcher) (SHOU-PCL, original club edition by [Moeary](https://github.com/Moeary)), [PCL-CE by PCL Community](https://github.com/PCL-Community/PCL-CE), and [Plain Craft Launcher by LTCat](https://github.com/Meloong-Git/PCL). The original PCL author can be supported on [Afdian](https://ifdian.net/a/LTCat).

## License

Mixed licensing: `Plain Craft Launcher 2/` keeps the PCL limited distribution license in [LICENCE](Plain%20Craft%20Launcher%202/LICENCE); the rest of the code is under the root [Apache-2.0](LICENSE) license and per-file notices; third-party dependencies keep their own licenses. See [LICENSING.md](LICENSING.md).
