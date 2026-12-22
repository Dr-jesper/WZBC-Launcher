[简体中文](README.md) | **English**

<p align="center">
  <img src="docs/wzbc/images/logo.png" alt="WZBC-Launcher" width="96" height="96">
</p>

<h1 align="center">WZBC-Launcher</h1>

<p align="center">A Windows launcher for the Wenzhou Business College Minecraft Club (WZBC MC): install the game, manage accounts and instances, and connect straight to the club servers.</p>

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

The home page has the account panel on the left and the club info plus "Launch to" picker on the right, on translucent glass cards that let the campus backdrop show through. Server cards refresh every 30 seconds with the server icon, player count, ping, and colored MOTD; whichever card you pick is the server the game joins after launch. (The interface is in Chinese.)

## The campus in Minecraft

The home page backdrop cycles through the club's block-by-block rebuild of the Wenzhou Business College campus.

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

- **Club hub**: the home screen links to the club site, joining guide, changelog, skin site, and campus map. Launch straight into the modded server (two routes), the campus rebuild server, or just the game; server cards show the live icon, player count, ping, and MOTD.
- **Game & content management**: keeps PCL's download and install features for mods, modpacks, resource packs, shaders, and dependencies; download source priority is adjustable, and aria2 acceleration is optional.
- **Grouped accounts**: supports Microsoft, WZBC Skin, LittleSkin, MUA, and offline profiles. The list is split into "Verified" and "Third-party / offline" groups, showing which ones verify Minecraft ownership.
- **Themes**: WZBC purple (#5F1885) by default, plus two Naiwa themes, all with light and dark modes; your choice survives updates and folder moves. You can also swap the home backdrop for your own pictures.
- **Quality-of-life extras**: Java certificate trust repair and 3D skin previews for Microsoft accounts; accounts and caches live in their own folders, and shared accounts from other launchers are not read.

## Sign-in methods and ownership

| Method | What is checked | Status |
| --- | --- | --- |
| Microsoft | Verifies Minecraft entitlements (`entitlements/mcstore`) and the Java profile on sign-in or session refresh before creating a launchable session | Available, using this project's own Microsoft client ID |
| WZBC Skin / LittleSkin / MUA | Authenticates against the skin site only. **Does not verify Minecraft ownership** | Available, accepted on club servers |
| Offline | Local username and UUID only. **No identity or ownership verification** | Local instances without online auth only; not accepted for club server entries |

Every launch path (home screen, instance list, server cards, exported launch scripts, etc.) enforces the same rules: both the instance's authentication requirement and the club server's allowed account sources must pass. Details are in [account admission](docs/wzbc/ACCOUNT-ADMISSION.md) (Chinese).

<p align="center"><img src="docs/wzbc/images/about.jpg" alt="About page" width="80%"></p>

## Download and use

1. Grab `WZBC-Launcher-win-x64.zip` from [Releases](https://github.com/Dr-jesper/WZBC-Launcher/releases) and optionally verify it with the matching `.sha256` file.
2. Extract it and run `WZBC-Launcher-win-x64.exe`. The .NET runtime is bundled; Minecraft itself still needs Java.
3. Sign in with Microsoft or add a skin-site/offline profile, set up an instance, pick the server to launch into, and play.

Check the [joining guide](https://wzbcmc.cn/servers.html) for current server versions and entry rules. Release archives do not include Minecraft game files, player accounts, or club modpacks.

## Building from source

Requires Windows x64 and the .NET 10 SDK. Non-ASCII source paths are fine.

The repository also contains the cross-platform desktop source for Windows and macOS. Official macOS packages are built through GitHub Actions.

```powershell
# Run tests
dotnet test PCL.Core.Test/PCL.Core.Test.csproj -c Beta -p:Platform=x64 --filter 'TestCategory!=Integration'
dotnet test PCL.Launcher.Test/PCL.Launcher.Test.csproj -c Beta -p:Platform=x64

# Build (keep the credential file outside the repo)
./scripts/conduit/Publish.ps1 -EnvFile 'D:\secrets\wzbc.env' -OutputRoot artifacts/check -BuildOnly
```

See [.env.example](.env.example) for the credential format. Only `PCL_MS_CLIENT_ID` (public Microsoft app ID) and `PCL_CURSEFORGE_API_KEY` are read, and process environment variables take precedence. The script never executes or packages the credential file; after publishing it checks that configured values were embedded into the EXE and logs only True/False, never the values. Builds without credentials still work, with those online features turned off. More in the [build guide](docs/wzbc/BUILD.md) (Chinese).

## Documentation

- [Privacy](PRIVACY.md) · [Terms](TERMS.md) · [Security](SECURITY.md) · [License scope](LICENSING.md)
- [Account admission](docs/wzbc/ACCOUNT-ADMISSION.md) · [Build guide](docs/wzbc/BUILD.md) · [Known limits](docs/wzbc/PENDING.md) · [Customization](docs/wzbc/CUSTOMIZATION.md)

## Credits

- **Author**: [Dr-jesper](https://github.com/Dr-jesper) — development, releases, and support. Contact: [1175234170@qq.com](mailto:1175234170@qq.com).
- **Club and artwork**: the campus rebuild and club logo were created by the Wenzhou Business College Minecraft Club; rights stay with their creators and the club, licensed for use in this project only. The college name only describes the club's background; this project is not endorsed by Wenzhou Business College.
- **Upstream**: built on [Conduit-Club/SHOU-Launcher](https://github.com/Conduit-Club/SHOU-Launcher) (SHOU-PCL, original club edition by [Moeary](https://github.com/Moeary)), [PCL-CE by PCL Community](https://github.com/PCL-Community/PCL-CE), and [Plain Craft Launcher by LTCat](https://github.com/Meloong-Git/PCL). If you like it, consider [sponsoring the original author](https://ifdian.net/a/LTCat).

## License

Mixed licensing: `Plain Craft Launcher 2/` keeps the PCL limited distribution license in [LICENCE](Plain%20Craft%20Launcher%202/LICENCE); the rest of the code is under the root [Apache-2.0](LICENSE) license and per-file notices; third-party dependencies keep their own licenses. See [LICENSING.md](LICENSING.md).

