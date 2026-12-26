# Boltagu · 볼따구

[![A 3D hamster for your Windows desktop](site/assets/v1/share.png)](https://boltagu.com/)

[Download for Windows](https://github.com/mokasdev/boltagu/releases/latest) · [Motion guide](https://boltagu.com/actions.html) · [Privacy](https://boltagu.com/privacy.html) · [Contribute](CONTRIBUTING.md)

Boltagu is a small, free desktop hamster. Rub its head, roll the mouse wheel over it, or watch it run as you type. It uses a custom Direct3D 11 renderer with a software fallback. The Windows interface is in Korean. The website and motion guide are bilingual.

## Run

Use Windows 10 or 11 with .NET Framework 4.8 or newer. Run `Boltagu-Windows-<version>.msi`. It installs for your account only, without admin rights, and adds a Start menu entry. Right-click the tray hamster to customize, check for updates or quit. Remove it from Windows Settings, Apps. The installer has no Windows Authenticode signature. Check its digest against the official release before running it.

**Clipboard history is on by default.** Text, images and file paths can stay in the app's memory until removed or the process exits. Before copying sensitive material, turn off `설정` → `복사한 것 볼에 담기` and clear the pouch. Typing is inferred from input timing, not key identities. Volume levels drive the singing animation; no audio is recorded.

Quit 0.1.0, install 0.2.0 once and delete the old folder. From 0.2.0, the installed app checks [the signed feed](https://boltagu.com/updates/stable.json) at startup and downloads newer installers from this repository’s GitHub Releases. It verifies a pinned RSA signature and the file digest, then hands it to Windows Installer now or at next launch. A failed install is rolled back by Windows and not retried automatically. Turn off `자동 업데이트` in settings to use the tray command instead. Settings live in `%APPDATA%\Boltagu` by default. Restarting clears the in-memory pouch.

## 한국어

볼따구는 Windows 바탕화면에 사는 무료 3D 햄스터입니다. 머리를 쓰다듬거나 마우스 휠을 굴려 보세요. 타이핑할 때는 쳇바퀴를 탑니다. [동작 도감](https://boltagu.com/actions.html)에서 상황별 반응을 볼 수 있습니다.

Windows 10·11과 .NET Framework 4.8 이상이 필요합니다. `Boltagu-Windows-<버전>.msi`를 실행하면 관리자 권한 없이 내 계정에만 설치되고 시작 메뉴에 등록됩니다. 트레이 아이콘을 우클릭하면 설정과 종료 메뉴가 나오고, Windows 설정의 ‘앱’에서 제거합니다. Windows 코드 서명이 없으므로 실행 전 공식 릴리스의 SHA-256과 비교해 주세요.

**클립보드 담기는 기본으로 켜져 있습니다.** 복사한 글·그림·파일 경로는 앱 메모리에 남을 수 있습니다. 민감한 자료를 다루기 전에 설정에서 ‘복사한 것 볼에 담기’를 끄고 볼주머니를 비워 주세요. 키 종류나 녹음 데이터는 수집하지 않습니다. [개인정보 처리방침](https://boltagu.com/privacy.html)

0.1.0은 종료 후 설치 파일로 한 번 직접 설치하고 예전 폴더를 지워 주세요. 0.2.0부터는 실행할 때 공식 사이트에서 버전을 확인하고 GitHub에서 받은 설치 파일의 서명과 해시를 검증한 뒤 Windows Installer로 설치합니다. 지금 설치하거나 다음 실행 때 적용할 수 있고, 설치에 실패하면 Windows가 되돌립니다. 자동 업데이트를 끄면 트레이에서 수동으로 확인할 수 있습니다. 다시 시작하면 볼주머니는 비워지고 설정과 프리셋은 유지됩니다.

## Build · 빌드

Windows, .NET 8 SDK, .NET Framework 4.8 targeting pack. Run from the repository root in Windows PowerShell.

```powershell
dotnet test tests -c Release
dotnet publish src -c Release -o dist
.\tools\BuildMsi.ps1 -Exe dist\Boltagu.exe
```

See [CONTRIBUTING.md](CONTRIBUTING.md) for the review and release process. [기여 방법](CONTRIBUTING.md)을 읽고 PR을 보내 주세요.

## License · 라이선스

Copyright © 2026 Moka. [AGPL-3.0-only](LICENSE), without warranty. The bundled Jua font is © 2018 The Jua Project Authors, [SIL OFL 1.1](site/assets/v1/OFL.txt). See [brand use](TRADEMARKS.md) and [copyright notices](https://boltagu.com/license.html).
