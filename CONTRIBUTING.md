# 기여하기 · Contributing

[한국어](#한국어) · [English](#english)

## 한국어

볼따구에 관심을 가져 주셔서 고맙습니다. 이슈와 PR은 한국어와 영어 모두 좋습니다.

### 문제나 아이디어 알리기

1. [기존 이슈](https://github.com/mokasdev/boltagu/issues?q=is%3Aissue)에 같은 내용이 있는지 찾아봅니다. 닫힌 이슈도 함께 봐 주세요.
2. 없으면 [새 이슈](https://github.com/mokasdev/boltagu/issues/new/choose)에서 맞는 양식을 고릅니다. 이슈 하나에는 한 가지만 적습니다.
3. 볼따구 버전, Windows 버전, 다시 일어나게 하는 방법을 적습니다.

이슈는 누구나 볼 수 있습니다. 복사한 내용, 파일 이름과 경로, 계정 이름, 다른 프로그램이 보이는 화면은 올리지 마세요. 보안 문제는 [비공개로 제보](SECURITY.md)해 주세요.

### PR 보내기

1. 큰 변경이나 새 기능은 이슈에서 먼저 이야기합니다. 작은 수정은 바로 보내도 됩니다.
2. `main`에서 브랜치를 만들고 한 가지 변경에 집중합니다.
3. 동작이 바뀌면 테스트를 더하거나 고칩니다.
4. [아래 명령](#로컬-검사)으로 전체 테스트를 돌립니다.
5. PR에 기존 동작, 바꾼 동작, 확인한 방법을 적습니다. 눈에 보이는 변경이라면 개인정보가 없는 화면에서 찍은 그림이나 짧은 영상을 붙입니다.

CircleCI가 Windows에서 빌드와 테스트를 하고, 관리자가 검토한 뒤 병합합니다. 병합했다고 바로 사용자에게 배포되지는 않습니다. 릴리스와 서명은 관리자가 따로 합니다.

업데이트 검증, 내장 공개 키, 설치 파일의 `UpgradeCode`, 릴리스 서명을 바꾸려면 먼저 이슈에서 관리자의 동의를 받아야 합니다.

### AI 에이전트를 쓴다면

환영합니다. 에이전트가 [AGENTS.md](AGENTS.md)를 읽게 하고, PR에 AI를 썼다고 적어 주세요. 보내기 전에 변경 내용을 직접 읽어 보고, 실제로 돌린 검사만 적어 주세요.

### 로컬 검사

Windows, .NET 8 SDK, .NET Framework 4.8 타기팅 팩이 필요합니다. 저장소 맨 위 폴더에서 PowerShell로 실행합니다.

```powershell
dotnet test tests -c Release
dotnet publish src -c Release -o dist
.\tools\BuildMsi.ps1 -Exe dist\Boltagu.exe
```

직접 빌드한 앱을 켤 때는 `BOLTAGU_DIR`을 빈 임시 폴더로 지정해 원래 설정과 분리하세요. 클립보드는 분리되지 않습니다. 먼저 켜져 있던 볼따구는 꺼야 새로 빌드한 앱이 실행됩니다.

### 라이선스

기여분은 AGPL-3.0-only로 제공됩니다. 그렇게 제공할 권한이 있는 작업만 보내 주세요. 외부 자료를 넣었다면 출처와 이용 조건을 적어 주세요.

포크를 배포할 때는 공식 업데이트 주소, 저장소, 검증 키를 자신의 것으로 바꾸거나 업데이트를 끄세요. 이름과 아이콘은 [TRADEMARKS.md](TRADEMARKS.md)를 따라 주세요.

## English

Thanks for your interest in Boltagu. Issues and pull requests are welcome in Korean or English.

### Report a problem or idea

1. Search [existing issues](https://github.com/mokasdev/boltagu/issues?q=is%3Aissue), including closed ones.
2. If yours is new, pick a form under [New issue](https://github.com/mokasdev/boltagu/issues/new/choose). Keep each issue to one topic.
3. Include your Boltagu version, Windows version and the steps to reproduce.

Issues are public. Leave out copied content, file names and paths, account names, and screenshots that show other apps. Report security problems [privately](SECURITY.md).

### Send a pull request

1. Discuss large changes and new features in an issue first. Small fixes can go straight to a pull request.
2. Branch from `main` and focus on one change.
3. Add or update tests when behavior changes.
4. Run the full test suite with the [commands below](#local-checks).
5. Describe the old behavior, the new behavior and how you checked it. For visible changes, attach an image or short capture from a clean desktop.

CircleCI builds and tests on Windows, and a maintainer reviews before merging. A merge is not a release. Maintainers release and sign separately.

Changes to update verification, the embedded public key, the installer's `UpgradeCode` or release signing need a maintainer's agreement in an issue first.

### Using an AI agent

You're welcome to. Have it read [AGENTS.md](AGENTS.md), and say in the pull request that you used AI. Read the diff yourself before submitting, and list only checks that were actually run.

### Local checks

You need Windows, the .NET 8 SDK and the .NET Framework 4.8 targeting pack. Run these in PowerShell from the repository root.

```powershell
dotnet test tests -c Release
dotnet publish src -c Release -o dist
.\tools\BuildMsi.ps1 -Exe dist\Boltagu.exe
```

When you launch your own build, set `BOLTAGU_DIR` to an empty temporary folder to keep it apart from your real settings. This does not isolate the clipboard. Quit any running Boltagu first, or your build will not start.

### License

Contributions are licensed under AGPL-3.0-only. Submit only work you have the right to license that way, and name the source and terms of any outside asset.

If you distribute a fork, replace the official update address, repository and verification key with your own, or disable updates. Follow [TRADEMARKS.md](TRADEMARKS.md) for the name and icon.
