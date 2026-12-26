# Agent guide

Instructions for AI coding agents working on Boltagu (볼따구), a 3D hamster for the Windows desktop. C#, WPF, .NET Framework 4.8, AGPL-3.0-only. People should start with [CONTRIBUTING.md](CONTRIBUTING.md).

## Hard limits

Approval for one item does not cover the others.

**Needs a maintainer's approval (@mokasdev):**

- Changing update verification: `src/Updates/`, the feed and download URLs, the embedded `PublicKey`, or the signed payload format. A mistake here can cut every installed copy off from updates or let an attacker in.
- Changing the installer's `UpgradeCode`, component GUIDs, install scope or install location in `installer/Package.wxs`.
- Running or editing release signing (`tools/SignUpdate.ps1`), bumping the version, tagging, or publishing a release.
- Changing CI, adding a runtime dependency, or adding any new network request.

**Needs approval from the person whose computer you are on:**

- Installing, repairing or uninstalling an MSI. Building one is fine; running it is not.
- Launching `Boltagu.exe`. With settings that allow it, it collects that person's clipboard at once. See [Running the app](#running-the-app).
- Changing the registry, startup apps, Windows settings, installed software, or anything in the real `%APPDATA%\Boltagu`.
- Posting an issue, comment or pull request in their name. Show them the final text first.

**Never:**

- Commit or print secrets, private keys, tokens, certificates or `.env` files.
- Log, save, upload or put in an error message what someone copied: clipboard text, images, file names or file paths. `ErrorLog` deliberately omits `Exception.Message` for this reason. Keep it that way.
- Identify, record or infer individual keys, or record audio.
- Weaken a check, skip a test or widen a tolerance just to get a green run.

## Build and test

Windows only. Needs the .NET 8 SDK and the .NET Framework 4.8 targeting pack. Run from the repository root in PowerShell.

```powershell
# One test class while you work
dotnet test tests -c Release --filter "FullyQualifiedName~SettingsTests"

# Full suite before a pull request
dotnet test tests -c Release

# App, then installer (builds only, installs nothing)
dotnet publish src -c Release -o dist
.\tools\BuildMsi.ps1 -Exe dist\Boltagu.exe
```

- CircleCI runs the same test, publish and installer steps on Windows.
- The build compiles the shaders and embeds them. Check one shader alone with `.\tools\compile.ps1 src\Art\hamster.hlsl`.
- The clipboard tests use fakes, so the suite does not read the real clipboard. Keep new tests that way.
- `bin/`, `obj/`, `dist/` and `TestResults/` are ignored. Do not commit build output.

### See a pose without launching the app

`tools/RenderStates.ps1` renders `PetView` states to numbered PNG files. Run it in Windows PowerShell after a Release build. Save the output outside the repository.

```powershell
'[{"Mood":"Wave","MoodTime":0.8},{"Mood":"Sing","MoodTime":1,"Loudness":0.8}]' | Set-Content "$env:TEMP\states.json"
powershell -NoProfile -ExecutionPolicy Bypass -File tools\RenderStates.ps1 -Exe src\bin\Release\net48\Boltagu.exe -States "$env:TEMP\states.json" -Frames "$env:TEMP\boltagu-frames"
```

### Running the app

Only with the user's consent. Point `BOLTAGU_DIR` at a new empty folder and turn clipboard collection off before the first launch:

```powershell
$env:BOLTAGU_DIR = Join-Path $env:TEMP "boltagu-$([guid]::NewGuid())"
New-Item -ItemType Directory $env:BOLTAGU_DIR | Out-Null
'{"Collect":false,"AutoUpdate":false}' | Set-Content "$env:BOLTAGU_DIR\settings.json"
.\src\bin\Release\net48\Boltagu.exe
```

`BOLTAGU_DIR` isolates settings, the error log and downloaded updates. It does **not** isolate the clipboard or the "start with Windows" registry entry. Only one copy runs per Windows session: if Boltagu is already open, your build exits and brings up the running one, so you would be testing the wrong binary. Do not close the user's copy without asking.

## Architecture

```text
WindowsSenses.Read() ─ SenseFrame ─▶ PetWindow.Frame() ─▶ Brain.Step() ─ PetView ─▶ RenderThread ─▶ HamsterArt.Render() ─▶ GpuCanvas + shader
Clipboard ─▶ ClipboardDoor ─▶ Pouch ─▶ PouchWindow
```

| Path | Responsibility |
| --- | --- |
| `src/Program.cs` | Entry point, single instance, command-line switches, last-resort error handling |
| `src/Contracts.cs` | Types shared between parts: `Mood`, `MoodTimes`, `PetView`, `SenseFrame`, `IPouch` |
| `src/Settings.cs` | Settings, defaults, range checks, loading and saving |
| `src/Sense/` | Windows input: clipboard, typing guess, pointer, volume level, front window |
| `src/Life/` | Behavior. `Brain` decides and `PetWindow` places the window and handles the mouse |
| `src/Art/` | Poses (`Moods`, `MoreMoods*`, `TouchMoods*`), `Rig`, Direct3D 11 rendering, HLSL |
| `src/Ui/` | Tray, menus, settings, pouch, hints, error log |
| `src/Updates/` | Signed update feed and handoff to Windows Installer |
| `tests/` | xUnit tests, file names grouped by area (`Life*`, `Sense*`, `Ui*`, `Gpu*`) |
| `installer/` | WiX per-user MSI |
| `tools/` | Build, shader and rendering scripts |

What to know before editing:

- `Brain` never reads the screen, the clock or Windows. Everything arrives through `Step`, and the seed fixes the randomness. Keep it that way so behavior stays testable.
- Screen coordinates are physical pixels. Art uses its own units (`HamsterArt.Width` × `Height`, ground line at `GroundY`). Y points down on screen and in `PetView`, and up inside `Rig`.
- Anything that can block (clipboard, audio driver, other apps' windows, disk) runs off the UI thread.
- `Rig.Pack` and `src/Art/rig.hlsli` list the same constants in the same order. Change both together.
- **Do not reorder `Mood`.** Code compares it by position (`>= Mood.Nuzzle` means a touch or event motion), and saved settings store enum values as numbers. The same applies to `Coat`, `Expression`, `Accessory` and `Personality`.
- A new motion needs a `Mood` value, a length in `MoodTimes` if it ends by itself, a pose in `src/Art/`, and a trigger in `src/Life/`. Several art tests run over every `Mood`, so they pick it up.
- Old `settings.json` files must keep loading. Give new fields safe defaults and check ranges in `Clamp` or `Normalize`. If the file cannot be read, clipboard collection stays off.
- WiX is pinned to 5.0.2 because later major versions carry maintenance-fee terms. Do not upgrade it.

## Code conventions

Match the file you are in. What the code does today:

- Four-space indent, braces on their own line, LF endings, `using` directives outside a block-scoped `namespace Boltagu.<Area>`.
- Nullable reference types are on and implicit usings are off. `LangVersion` is `latest`, but the runtime is .NET Framework 4.8, so newer runtime APIs do not exist. `tools/ShaderCompiler.cs` must stay valid C# 5.
- Classes are `sealed` or `static`, and internal unless other parts or tools need them. Private members omit `private`. Fields are camelCase with no underscore; constants, methods and properties are PascalCase.
- Short, plain English names (`Pouch`, `Whims`, `TakeSuddenStop`). Comments are in Korean, use `///` or `//`, and explain why or a unit, not what the line does.
- Named constants instead of bare numbers. Behavior code measures time in seconds. Mark milliseconds with an `Ms` suffix or a comment.
- Catch specific exceptions. Do not add retries, timers or guards without a known cause.
- Text shown to users is Korean in a friendly 해요 style. Set accessible names for new controls with `AutomationProperties`.
- Tests are xUnit `[Fact]` and `[Theory]`, mostly with Korean sentence names such as `저장한_값을_다시_읽는다`. Put Windows behind an interface such as `IClipboardDoor` and use a fake.
- Prefer the standard library and existing helpers (`Ease`, `Curve`, `Look`, `DiskQueue`) to new ones.

## Filing an issue

1. Search open **and** closed issues first. If one matches, add new evidence there instead of opening another.

   ```powershell
   gh issue list --repo mokasdev/boltagu --state all --search "wheel stops"
   ```

2. Confirm the problem on the [latest release](https://github.com/mokasdev/boltagu/releases/latest) or current `main`. Say which one, with the exact version or commit.
3. Report one problem per issue, in Korean or English. Use the forms in [`.github/ISSUE_TEMPLATE`](.github/ISSUE_TEMPLATE). `gh issue create` can skip them, so include the same headings yourself: what happened, what you expected, steps to reproduce, how often, Boltagu version, Windows version.
4. Separate what you observed from what you infer. If you only read the code and did not reproduce the problem, say so and cite `path:line`.
5. Remove personal data: clipboard or pouch content, file names and paths, user names, window titles, tokens, and other apps in screenshots. Read `errors.txt` before attaching any of it.
6. Never open a public issue for a vulnerability. Follow [SECURITY.md](SECURITY.md).

## Opening a pull request

1. Check for an existing issue or pull request. For a large change or a new feature, open an issue before writing code.
2. Branch from `main` and make one focused change. Leave out unrelated cleanup, reformatting and generated files.
3. Add or update a test when behavior changes. A bug fix should include a test that fails without it, where the code can be tested.
4. Run the full test suite. If you could not, say so and why.
5. Fill in the [pull request template](.github/PULL_REQUEST_TEMPLATE.md): what was wrong, what changed, how you checked it. List only checks you actually ran, with their results.
6. For a visible change, add a before/after image or short capture from a clean desktop. Rendered frames are ideal because they contain nothing personal.
7. Say that an AI agent wrote or helped with the change. A person must have read the diff and be able to answer questions about it.
8. Submit only work that can be licensed under AGPL-3.0-only, and name the source and license of any outside asset.

Update `README.md` and `README.en.md` together when user-visible behavior changes. A merged pull request is not a release. Maintainers release separately.
