<div align="center">

<a href="https://boltagu.com"><img src="docs/images/hero.png" alt="Boltagu, a 3D hamster with very full cheeks" width="820"></a>

# Boltagu · 볼따구

**A tiny 3D hamster that lives on your Windows desktop**

It runs on its wheel while you type, tucks what you copy into its cheeks, and sings along to your music.

[![Latest release](https://img.shields.io/github/v/release/mokasdev/boltagu?label=release&color=f5a623)](https://github.com/mokasdev/boltagu/releases/latest)
[![License: AGPL-3.0](https://img.shields.io/github/license/mokasdev/boltagu?color=7cb342)](LICENSE)
[![Stars](https://img.shields.io/github/stars/mokasdev/boltagu?color=ffd54f)](https://github.com/mokasdev/boltagu)

### [Download for Windows](https://github.com/mokasdev/boltagu/releases/latest)

[Website](https://boltagu.com) · [Motion guide](https://boltagu.com/actions.html) · [Report a problem](https://github.com/mokasdev/boltagu/issues/new/choose) · [한국어](README.md) · **English**

</div>

Boltagu is free and open source. If you like it, **a GitHub star helps a lot.**

## What it does

<table>
  <tr>
    <td align="center" width="25%"><img src="docs/images/wheel.webp" height="150" alt="Boltagu running on its wheel"><br><b>You type</b><br>It runs on its wheel</td>
    <td align="center" width="25%"><img src="docs/images/stuff.webp" height="150" alt="Boltagu stuffing a seed into its cheeks"><br><b>You copy</b><br>It keeps it in its cheeks</td>
    <td align="center" width="25%"><img src="docs/images/sing.webp" height="150" alt="Boltagu singing"><br><b>Music plays</b><br>It sings</td>
    <td align="center" width="25%"><img src="docs/images/sleep.webp" height="150" alt="Boltagu asleep in its bedding"><br><b>You step away</b><br>It burrows and sleeps</td>
  </tr>
  <tr>
    <td align="center"><img src="docs/images/nuzzle.webp" height="150" alt="Boltagu leaning into a pat"><br><b>Rub its head</b><br>It leans into your hand</td>
    <td align="center"><img src="docs/images/highfive.webp" height="150" alt="Boltagu giving a high five"><br><b>Click a front paw</b><br>It gives a high five</td>
    <td align="center"><img src="docs/images/dance.webp" height="150" alt="Boltagu dancing"><br><b>Scroll down on it</b><br>It dances</td>
    <td align="center"><img src="docs/images/delivery.webp" height="150" alt="Boltagu holding a parcel"><br><b>A new version is out</b><br>It delivers the news</td>
  </tr>
</table>

There are 47 motions in total. See the rest in the [motion guide](https://boltagu.com/actions.html).

**Cheek pouch.** Keeps the text, images and files you copied most recently: 12 by default, adjustable from 3 to 30. Click the hamster to open the list, then click an item to put it back on the clipboard. You can also drag items in and out, or pin them.

**Dress-up.** Four coats (golden, cream, gray, panda), a hat, ribbon or glasses, plus expression, personality, size and activity level. Save up to three styles.

**Stays out of the way.** It hides in full-screen apps and rests in a corner while you use a drawing or editing app or a pen. If your mouse passes over it while you work, it turns translucent and lets clicks through to the window behind.

## How to play

| To | Do this |
| --- | --- |
| Touch it | Rest the mouse on the hamster for a moment, then rub or click. |
| Move it | Drag and drop. It can sit on window title bars too. |
| Stretch a cheek | Hold a cheek briefly, then pull gently. |
| See a trick | Double-click it, or roll the mouse wheel over it. |
| Call it over | Right-click an empty spot on the desktop. |
| Open the menu | Right-click the hamster or its tray icon to feed, hide, quiet or quit it, or to open settings. |

The app's interface is in Korean only.

## Install

**Requires** Windows 10 or 11 and .NET Framework 4.8 or newer.

**Mac and Linux** versions are under consideration and will be made if enough people ask. If you want one, please say so on the [request issue](https://github.com/mokasdev/boltagu/issues/3).

1. Download `Boltagu-Windows-<version>.msi` from the [latest release](https://github.com/mokasdev/boltagu/releases/latest) or from [boltagu.com](https://boltagu.com).
2. Open PowerShell in the download folder and check the file's SHA-256. It must match the value on the release page.

   ```powershell
   Get-FileHash .\Boltagu-Windows-*.msi -Algorithm SHA256
   ```

3. Run the installer. It installs for your account only, needs no admin rights, and adds ‘볼따구’ to the Start menu. Boltagu opens as soon as it finishes.

> [!NOTE]
> **The installer is not code-signed yet**, so Windows SmartScreen may show a blue "Windows protected your PC" window. If you downloaded the file from the official release and the SHA-256 matches, choose **More info → Run anyway**. If it does not match, do not run it, and please [tell us](https://github.com/mokasdev/boltagu/issues/new/choose).

**To uninstall,** use Apps in Windows Settings. Your settings stay in `%APPDATA%\Boltagu`; delete that folder too if you no longer need them.

**Coming from 0.1.0?** Quit the app, run the new installer once yourself, then delete the old folder.

## Updates

An installed copy checks for a new version when it starts and downloads the installer ahead of time. It accepts the file only if the RSA signature verifies against the public key built into the app and the size and SHA-256 match.

Install right from the notification, or leave it for the next launch. A version that failed to install is not retried automatically. Updating restarts the app, which empties the cheek pouch and keeps your settings.

Turn off `설정 → 자동 업데이트` (Settings → Automatic updates) to check only when you choose `업데이트 확인` (Check for updates) from the menu.

## Privacy

> [!IMPORTANT]
> **On first launch Boltagu asks before keeping anything you copy.** It stays off until you agree. Upgrades from 0.2.0 keep your existing setting. While it is on, before handling anything sensitive, turn off `설정 → 복사한 것 볼에 담기` (Settings → Keep copied items) and choose `모두 비우기` (Clear all) in the pouch.

- **Clipboard:** Copied text, images and file paths stay in the app's memory. They are never written to a file or sent anywhere, and they are gone when the app closes. Copies marked "do not record", as password managers can do, are skipped. Boltagu cannot recognize sensitive copies without that mark.
- **Keyboard:** The app never receives which keys you press. It compares the time of the last input with mouse activity to guess whether you are typing.
- **Sound:** It reads only the volume level going to your speakers. Nothing is recorded.
- **Current app:** It looks at the front window and its program name to detect full-screen and editing apps. This is not sent anywhere.
- **Network:** It connects to boltagu.com and GitHub only to check for and download updates. There are no usage statistics.
- **On your PC:** `%APPDATA%\Boltagu` holds your settings, an error log and any downloaded update. The error log records error types and code locations, not messages or copied content.

See the full [privacy policy](https://boltagu.com/privacy.html).

## Found a problem?

[Open an issue](https://github.com/mokasdev/boltagu/issues/new/choose) in Korean or English. App bugs, website problems and motion ideas are all welcome. Your version and the steps to reproduce the problem make it much easier to fix. Issues are public, so leave out copied content and personal information.

Report security problems [privately](https://github.com/mokasdev/boltagu/security/advisories/new) instead. See [SECURITY.md](SECURITY.md).

## Build from source

You need Windows, the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) and the .NET Framework 4.8 targeting pack. Run these in PowerShell from the repository root.

```powershell
dotnet test tests -c Release
dotnet publish src -c Release -o dist
.\tools\BuildMsi.ps1 -Exe dist\Boltagu.exe   # only if you need the installer
```

Boltagu is written in C# and WPF. A custom Direct3D 11 renderer draws the hamster in a shader and falls back to the CPU when no graphics card is available. The app ships without third-party NuGet packages.

| Folder | Contents |
| --- | --- |
| `src/Sense` | Clipboard, typing, sound and the front window |
| `src/Life` | The brain that decides behavior, and the desktop window |
| `src/Art` | Poses, motions, renderer and shaders |
| `src/Ui` | Tray, menu, settings and pouch |
| `src/Updates` | Update check and install |
| `tests` · `installer` · `tools` | Tests, the installer and developer tools |

## Contribute

Bug fixes, new motions and better docs are welcome. Read [CONTRIBUTING.md](CONTRIBUTING.md) and send a pull request to `main`. If you work with an AI coding agent, have it read [AGENTS.md](AGENTS.md) first.

You don't have to write code to help. Starring the repository or telling a friend makes a difference.

## License and credits

Copyright © 2026 Moka. The source code is licensed under [AGPL-3.0-only](LICENSE), without warranty.

- See [TRADEMARKS.md](TRADEMARKS.md) for using the names "Boltagu" and "볼따구" and the hamster icon.
- The banner lettering and the website use the Jua font, © 2018 The Jua Project Authors, [SIL Open Font License 1.1](https://openfontlicense.org/). It is not bundled with the app.
