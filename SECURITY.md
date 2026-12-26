# 보안 · Security

## 한국어

**보안 문제는 공개 이슈나 PR에 올리지 말아 주세요.** [비공개 취약점 제보](https://github.com/mokasdev/boltagu/security/advisories/new)를 이용하면 관리자만 볼 수 있습니다. GitHub 로그인이 필요합니다.

제보에 다음 내용을 적어 주세요.

- 볼따구 버전과 Windows 버전
- 문제가 생기는 조건과 재현 방법
- 공격자가 할 수 있는 일
- 알고 있다면 관련 코드 위치나 해결 방법

실제 클립보드 내용, 비밀번호, 토큰, 다른 사람의 정보는 넣지 마세요. 가짜 데이터로 재현해 주세요.

**지원 버전:** [최신 릴리스](https://github.com/mokasdev/boltagu/releases/latest)만 고칩니다. 먼저 최신 버전에서도 일어나는지 확인해 주세요.

**특히 알고 싶은 문제**

- 업데이트 서명이나 해시 검증을 우회하는 방법
- 복사한 내용이 파일, 로그, 네트워크로 새어 나가는 경우
- ‘기록하지 말 것’ 표시가 있는 복사를 담는 경우
- 설치 파일이나 앱을 이용해 권한을 얻거나 코드를 실행하는 방법

설치 파일에 Windows 코드 서명이 없어 SmartScreen 경고가 뜨는 것은 이미 알고 있습니다.

## English

**Please do not report security problems in public issues or pull requests.** Use [private vulnerability reporting](https://github.com/mokasdev/boltagu/security/advisories/new), which only the maintainers can see. You need to be signed in to GitHub.

Please include:

- Your Boltagu and Windows versions
- The conditions and steps to reproduce the problem
- What an attacker could do with it
- The code location or a possible fix, if you know it

Do not include real clipboard content, passwords, tokens or other people's information. Reproduce the problem with made-up data.

**Supported version:** Only the [latest release](https://github.com/mokasdev/boltagu/releases/latest) receives fixes. Please check that the problem still happens there.

**We especially want to hear about**

- Ways around the update signature or hash check
- Copied content leaking to a file, log or network
- Copies marked "do not record" being kept
- Ways to gain privileges or run code through the installer or the app

The installer has no Windows code signature, so SmartScreen may warn about it. This is already known.
