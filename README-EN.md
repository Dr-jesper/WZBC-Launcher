[简体中文](README.md) | **English**

<p align="center">
  <img src="Plain%20Craft%20Launcher%202/Images/Wzbc/club-logo.png" alt="WZBC club logo" width="88" height="88">
</p>

<h1 align="center">WZBC-Launcher</h1>

<p align="center">A Windows launcher for the Wenzhou Business College Minecraft Club (WZBC MC) — install Minecraft, manage accounts and instances, and jump straight into the club servers.</p>

<p align="center"><b>NOT AN OFFICIAL MINECRAFT PRODUCT. NOT APPROVED BY OR ASSOCIATED WITH MOJANG OR MICROSOFT.</b></p>

![Launcher home page](docs/wzbc/images/launcher-home.jpg)

<table>
  <tr>
    <td><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-wide.jpg" alt="Campus rebuild overview"></td>
    <td><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-dorm.jpg" alt="Dormitories and avenue trees"></td>
    <td><img src="Plain%20Craft%20Launcher%202/Images/Wzbc/campus-water.jpg" alt="Waterfront"></td>
  </tr>
</table>

<sub>The home page backdrop cycles through the club's in-game rebuild of the Wenzhou Business College campus.</sub>

## Features

- **Club hub**: quick links to the club site, joining guide, changelog, skin site, and campus map right on the home screen. Pick a modded server route, the campus rebuild server, or launch standalone; each server card pulls its live icon, player count, ping, and MOTD.
- **Game & content management**: carries over PCL's version installer along with mod, modpack, resource pack, shader, and dependency management. Download mirror priority is customizable, with optional aria2 support.
- **Grouped accounts**: supports Microsoft, WZBC Skin, LittleSkin, MUA, and offline profiles. Verified Microsoft accounts and third-party/offline profiles sit in separate groups so ownership verification is never ambiguous.
- **Themes**: ships with WZBC club purple (#5F1885) alongside two Naiwa themes, all supporting light and dark modes. Your theme choice persists across updates and folder moves.
- **Quality-of-life extras**: Java certificate trust repair, 3D skin preview for Microsoft accounts, and separate account and cache folders (profiles from other launchers are not read).

## Sign-in methods and ownership

| Method | What is checked | Status |
| --- | --- | --- |
| Microsoft | Verifies Minecraft entitlements (`entitlements/mcstore`) and the Java profile on sign-in or session refresh before creating a launchable session | Available, using this project's own Microsoft client ID |
| WZBC Skin / LittleSkin / MUA | Authenticates against the skin site only. **Does not verify Minecraft ownership** | Available, accepted on club servers |
| Offline | Local username and UUID only. **No identity or ownership verification** | Local instances without online auth only; not accepted for club server entries |

Every launch path (home screen, instance list, server cards, exported launch scripts, etc.) enforces the same rules: both the instance's authentication requirement and the club server's allowed account sources must pass. Details are in [account admission](docs/wzbc/ACCOUNT-ADMISSION.md) (Chinese).

![About page](docs/wzbc/images/launcher-about.jpg)

## Download and use

1. Grab `WZBC-Launcher-win-x64.zip` from [Releases](https://github.com/Dr-jesper/WZBC-Launcher/releases) and optionally verify it with the matching `.sha256` file.
2. Extract the archive and run `WZBC-Launcher-win-x64.exe`. The .NET runtime is bundled; Java is still required to run Minecraft itself.
3. Sign in with a Microsoft account or add a skin-site/offline profile, set up an instance, choose a destination server, and launch.

Check the [joining guide](https://wzbcmc.cn/servers.html) for current server versions and entry rules. Release archives do not bundle Minecraft game files, player accounts, or club modpacks.

## Building from source

Requires Windows x64 and the .NET 10 SDK. Non-ASCII source paths are supported.

```powershell
# Run tests
dotnet test PCL.Core.Test/PCL.Core.Test.csproj -c Beta -p:Platform=x64 --filter 'TestCategory!=Integration'
dotnet test PCL.Launcher.Test/PCL.Launcher.Test.csproj -c Beta -p:Platform=x64

# Build (keep the credential file outside the repo)
./scripts/conduit/Publish.ps1 -EnvFile 'D:\secrets\wzbc.env' -OutputRoot artifacts/check -BuildOnly
```

See [.env.example](.env.example) for the credential format. Only `PCL_MS_CLIENT_ID` (public Microsoft app ID) and `PCL_CURSEFORGE_API_KEY` are read, with process environment variables taking precedence. The script never executes or packages the credential file; after publishing, it checks that configured values were embedded into the EXE and logs only True/False, never the values. Builds without credentials still succeed with those online features disabled. Full notes in the [build guide](docs/wzbc/BUILD.md) (Chinese).

## Documentation

- [Privacy](PRIVACY.md) · [Terms](TERMS.md) · [Security](SECURITY.md) · [License scope](LICENSING.md)
- [Account admission](docs/wzbc/ACCOUNT-ADMISSION.md) · [Microsoft service status](docs/wzbc/APPID-REVIEW.md) · [Known limits](docs/wzbc/PENDING.md) · [Customization](docs/wzbc/CUSTOMIZATION.md)

## Credits

- **Campus builds & artwork**: the campus rebuild screenshots and club logo belong to the Wenzhou Business College Minecraft Club and their respective creators, provided for use in this project only.
- **Maintainers**: maintained by [Dr-jesper](https://github.com/Dr-jesper) and Codex for releases and support. The college name only describes the club's background; this project is not endorsed by Wenzhou Business College. Contact: [1175234170@qq.com](mailto:1175234170@qq.com).
- **Upstream**: built on [Conduit-Club/SHOU-Launcher](https://github.com/Conduit-Club/SHOU-Launcher) (SHOU-PCL, original club edition by Moeary / Codex), [PCL-CE by PCL Community](https://github.com/PCL-Community/PCL-CE), and [Plain Craft Launcher by LTCat](https://github.com/Meloong-Git/PCL) ([sponsor the original author](https://ifdian.net/a/LTCat)).

## License

Mixed licensing: `Plain Craft Launcher 2/` retains the PCL limited distribution license in [LICENCE](Plain%20Craft%20Launcher%202/LICENCE); the remaining code is licensed under the root [Apache-2.0](LICENSE) license and per-file notices; third-party dependencies keep their own licenses. See [LICENSING.md](LICENSING.md).
