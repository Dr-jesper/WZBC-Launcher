[简体中文](README.md) | **English**

<p align="center">
  <img src="Plain%20Craft%20Launcher%202/Images/Wzbc/club-logo.png" alt="WZBC club logo" width="88" height="88">
</p>

<h1 align="center">WZBC-Launcher</h1>

<p align="center">The Windows launcher of the Wenzhou Business College Minecraft Club (WZBC MC): install the game, manage accounts and instances, and join the club servers in one click.</p>

<p align="center"><b>NOT AN OFFICIAL MINECRAFT PRODUCT. NOT APPROVED BY OR ASSOCIATED WITH MOJANG OR MICROSOFT.</b></p>

![Launcher home page](docs/wzbc/images/launcher-home.jpg)

<table>
  <tr>
    <td><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-wide.jpg" alt="Campus rebuild overview"></td>
    <td><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-dorm.jpg" alt="Dormitories and avenue trees"></td>
    <td><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-water.jpg" alt="Waterfront"></td>
  </tr>
</table>

<sub>The home page slideshow shows the club's in-game rebuild of the Wenzhou Business College campus.</sub>

## Features

- **Club hub**: the home page links the club website, joining guide, changelog, skin site and campus map. You can launch straight into the modded server (two routes) or the campus rebuild server, or just start the game; each server card shows the live icon, player count, latency and MOTD.
- **Game and content**: everything inherited from PCL for installing versions and managing mods, modpacks, resource packs and shaders, including mod dependencies. Download source order is configurable and aria2 can be used optionally.
- **Accounts**: Microsoft, WZBC Skin, LittleSkin, MUA and offline profiles. The account panel puts "verified ownership" and "third-party / offline" in separate groups, so it is clear which identities prove game ownership.
- **Look**: WZBC club purple (#5F1885) by default, plus two Naiwa themes, all with light and dark modes. Updates or moving the folder keep your chosen theme.
- **Also**: Java certificate trust repair, 3D skin preview for Microsoft accounts, and separate account and cache folders (profiles from other launchers are not read).

## Sign-in methods and ownership

| Method | What is checked | Status |
| --- | --- | --- |
| Microsoft | Minecraft entitlements (`entitlements/mcstore`) and the Java profile are verified at sign-in or session refresh before a launchable session is created | Available, using this project's own Microsoft client ID |
| WZBC Skin / LittleSkin / MUA | The skin-site account and profile are authenticated. **Minecraft ownership is not verified** | Available, can join club servers |
| Offline | A local name and UUID only. **No identity or ownership check** | Can start local instances that do not require online authentication; not accepted for club server entries |

Every launch entry point (home page, instance page, server cards, exported launch scripts and so on) uses the same admission rules: an instance's authentication requirement and the club server's accepted sources must both be satisfied. See [account admission](docs/wzbc/ACCOUNT-ADMISSION.md) (Chinese).

![About page](docs/wzbc/images/launcher-about.jpg)

## Download and use

1. Download `WZBC-Launcher-win-x64.zip` from [Releases](https://github.com/Dr-jesper/WZBC-Launcher/releases). The accompanying `.sha256` file can be used to check the download.
2. Extract it and run `WZBC-Launcher-win-x64.exe`. The .NET runtime is included; Minecraft itself still needs Java.
3. Add a skin-site or offline profile, download or import an instance, and pick the server under "after launch".

Server versions and eligibility follow the [joining guide](https://wzbcmc.cn/servers.html). Release packages do not include Minecraft game files, player accounts or club modpacks.

## Building

Requires Windows x64 and the .NET 10 SDK. The source path may contain non-ASCII characters.

```powershell
# Tests
dotnet test PCL.Core.Test/PCL.Core.Test.csproj -c Beta -p:Platform=x64 --filter 'TestCategory!=Integration'
dotnet test PCL.Launcher.Test/PCL.Launcher.Test.csproj -c Beta -p:Platform=x64

# Build (keep the credential file outside the repository)
./scripts/conduit/Publish.ps1 -EnvFile 'D:\secrets\wzbc.env' -OutputRoot artifacts/check -BuildOnly
```

The credential file follows [.env.example](.env.example) and accepts only `PCL_MS_CLIENT_ID` (the public Microsoft application ID) and `PCL_CURSEFORGE_API_KEY`; process environment variables take precedence. The script never executes the file or packages it. After publishing it checks that each configured value is actually embedded in the EXE and logs only True/False, never the values. Building without credentials works, but the matching features stay disabled. Details: [build guide](docs/wzbc/BUILD.md) (Chinese).

## Documents

- [Privacy](PRIVACY.md) · [Terms](TERMS.md) · [Security](SECURITY.md) · [License scope](LICENSING.md)
- [Account admission](docs/wzbc/ACCOUNT-ADMISSION.md) · [Microsoft service status](docs/wzbc/APPID-REVIEW.md) · [Known limits](docs/wzbc/PENDING.md) · [Customization](docs/wzbc/CUSTOMIZATION.md)

## Credits

- **Campus builds and artwork**: the campus rebuild shown in the slideshow and the club logo are by the Wenzhou Business College Minecraft Club. Rights remain with their owners; they are provided for this project only.
- **Maintainers**: [Dr-jesper](https://github.com/Dr-jesper) and Codex maintain this project and handle releases and support. The college name only describes the club's background; the project is not endorsed by Wenzhou Business College. Contact: [1175234170@qq.com](mailto:1175234170@qq.com).
- **Upstream**: built on [Conduit-Club/SHOU-Launcher](https://github.com/Conduit-Club/SHOU-Launcher) (SHOU-PCL, original club edition by Moeary / Codex), [PCL-CE by PCL Community](https://github.com/PCL-Community/PCL-CE) and [Plain Craft Launcher by LTCat](https://github.com/Meloong-Git/PCL) ([sponsor the original author](https://ifdian.net/a/LTCat)).

## License

Mixed licensing: `Plain Craft Launcher 2/` keeps the PCL limited distribution license in its [LICENCE](Plain%20Craft%20Launcher%202/LICENCE); other code is under the root [Apache-2.0](LICENSE) license and per-file notices; third-party dependencies keep their own licenses. See [LICENSING.md](LICENSING.md).
