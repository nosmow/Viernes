# Distribution (internal notes, Phase 7)

Internal notes for building and testing the installer. Public user documentation is written only after the
creator approves the final result (master prompt §14).

## Installer: Velopack

| | |
|---|---|
| Tool | Velopack 1.2.161 (`Velopack` NuGet + `vpk` local tool), MIT |
| Package id | `Viernes.Assistant` — not `Viernes`, because Velopack installs to `%LOCALAPPDATA%\<packId>` and removes that folder on uninstall; user data lives in `%LOCALAPPDATA%\Viernes` |
| Install | `Viernes.Assistant-win-Setup.exe`: per user, no administrator rights, .NET included (self-contained win-x64), Start menu and desktop shortcuts |
| Portable | `Viernes.Assistant-win-Portable.zip`: unzip and run, same data folder |
| Updates | manual only: *Acerca de → Buscar actualizaciones* reads the GitHub releases of `Updates:RepositoryUrl` (default https://github.com/nosmow/Viernes); download, confirmation, restart. Settings and models are kept |
| Uninstall | Windows *Aplicaciones instaladas* → VIERNES. Removes the program; keeps `%LOCALAPPDATA%\Viernes` (settings, logs, voice files). *Acerca de → Borrar mis datos y cerrar* deletes them (only known entries) after the app closes |
| Ollama | not bundled or installed by VIERNES; the setup window links to ollama.com/download and asks Ollama to pull the model. If Ollama is installed but closed, VIERNES starts it at launch (`Ollama:StartAutomatically`, default true): only the server (`ollama.exe serve`, hidden, never the Ollama desktop/tray app) from `%LOCALAPPDATA%\Programs\Ollama` only (never from PATH), waits up to 30 s, and never stops it on exit |

Alternatives considered: Inno Setup 7 (no built-in updates, admin by default, commercial-use purchase request) and MSIX
(needs a trusted signing certificate; virtualizes AppData, which breaks Piper and shared data paths).

## Build

```powershell
./build/publish.ps1
```

Output in `artifacts\` (git-ignored): `publish\` (app folder) and `releases\` (Setup.exe, portable zip, full nupkg,
`releases.win.json`, `SHA256SUMS.txt`). Version comes from `<Version>` in `Directory.Build.props` (0.1.0 for every delivery until the creator decides otherwise) or `-Version`.
Keep previous packages in `artifacts\releases` to get delta updates. Publishing a release = uploading those files to a GitHub
release of https://github.com/nosmow/Viernes (manual, by the creator). With Velopack's CLI, using a GitHub token kept only in an
environment variable (never in the repo):

```powershell
dotnet vpk upload github --repoUrl https://github.com/nosmow/Viernes --outputDir artifacts\releases --tag v0.1.0 --releaseName "VIERNES 0.1.0" --publish --token $env:GITHUB_TOKEN
```

Without `--publish` the release stays a draft, which the update check does not see. Or upload the files of `artifacts\releases` by hand in a new GitHub release (all of them: Setup.exe, Portable.zip, the nupkg,
`releases.win.json`, `assets.win.json`, `RELEASES`, `SHA256SUMS.txt`). Releases without these files are ignored by the update check.

Measured 2026-12-13 (package built as 0.7.0, same content): Setup.exe 94.3 MB, full package 87.2 MB, installed app 220 MB (self-contained .NET + WPF,
Vulkan Whisper 58 MB). Only Spanish framework resources are shipped (`SatelliteResourceLanguages=es`).

## Signing

Not signed: Windows SmartScreen shows "Windows protected your PC / unknown publisher" (*Más información → Ejecutar de todas
formas*). Users can check the download against `SHA256SUMS.txt` (`Get-FileHash .\Viernes.Assistant-win-Setup.exe`).
Option for later: Azure Trusted Signing (`vpk pack --azureTrustedSignFile`), paid.

## First use (setup window)

Opens at start until *Terminar* is pressed (`Setup:Completed` in settings.json); reopen from *Acerca de → Abrir preparación*.
1. Language model: detects Ollama (installed / running) and the configured model; *Descargar modelo* calls `/api/pull` with progress.
2. Voice (optional): Whisper small, Silero VAD, Piper 2023.11.14-2, voice es_MX-claude-high — ~550 MB, sizes and licenses
   listed. Pinned URLs, allowed hosts only, size + SHA-256 checked, partial files deleted, zip extracted through a staging folder
   with path checks. Free space checked first (downloads + 200 MB margin). Cancel at any time; installed files are kept.

## Data locations

| What | Where |
|---|---|
| Program | `%LOCALAPPDATA%\Viernes.Assistant\current` (Velopack) |
| Settings, logs, Whisper models, Piper, voices | `%LOCALAPPDATA%\Viernes` (or `VIERNES_DATA_DIR`) |
| LLM weights | Ollama's own folder (`%USERPROFILE%\.ollama`), managed by Ollama |

Clean-machine checklist: `docs/CLEAN_INSTALL_TEST.md`.
