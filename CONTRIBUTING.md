# Contributing · 기여하기

Open a focused PR against `main`. Explain the observed behavior, the change and how to verify it. For motion changes, add a short capture with a clean desktop. Never include personal clipboard content, credentials, local settings or signing material. Report sensitive security concerns privately via GitHub's **Report a vulnerability** option when available, not in public issues.

Keep contributions under AGPL-3.0-only. Only submit work you are entitled to license. Identify external assets and their licenses. PRs are reviewed before merge. CircleCI builds and tests Windows changes without a release signing key. A passing PR is not a release.

`main`을 대상으로 한 가지 변경에 집중한 PR을 보내 주세요. 기존 동작과 바꾼 동작, 확인 방법을 적어 주세요. 모션은 개인정보가 없는 화면에서 촬영해 주세요. 클립보드 내용이나 개인 설정, 키는 올리지 마세요. 보안 문제는 공개 이슈 대신 GitHub 비공개 취약점 제보 기능을 이용해 주세요.

기여분은 AGPL-3.0-only로 제공할 권한이 있어야 합니다. 외부 자료의 출처와 이용 조건을 명시하세요. PR은 Windows 테스트와 코드 검토를 거치며, 병합만으로 사용자에게 배포되지 않습니다.

## Local checks · 로컬 검사

Use the [README build commands](README.md#build--빌드). Test the affected behavior first, then run the suite. Use an empty temporary directory in `BOLTAGU_DIR` to isolate app settings. Disable clipboard capture before using real data. For a fork, replace the official feed, repository and verification key or disable updates before distributing builds.

README의 빌드 절차에 따라 변경한 기능과 전체 테스트를 확인하세요. `BOLTAGU_DIR`을 빈 임시 폴더로 지정하면 앱 설정을 분리할 수 있습니다. 포크를 배포할 때는 공식 업데이트 경로와 검증 키를 교체하거나 업데이트를 끄세요.
