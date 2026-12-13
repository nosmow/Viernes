# Security review (Phase 6) — internal notes

Reviewed 2026-12-13. No method guarantees zero risk; this records what is enforced, how it is tested and what remains open.

## Threat model

| Threat | Entry point | Main defence |
|---|---|---|
| The model is tricked ("ignore your rules…", fake "system" notes, JSON pasted in a request) | Voice or keyboard input | The model can only *ask* for one of 12 closed tools; C# validates and decides (below) |
| Web content steering the model | Search results, pages | No web content is ever given to the model. `search_youtube` only extracts an 11-character video id with a strict regex |
| A burst of actions from one answer | Model output | At most `MaxToolCallsPerRound` (3) calls per answer and `MaxToolRounds` (2) rounds per turn |
| Arbitrary programs, scripts or files | Model output | No shell, PowerShell, file or registry tool exists. Apps open only from the allow-list (alias → fixed target), never a path from the model |
| Harmful addresses | `open_url` | `UrlPolicy`: absolute http/https only, no credentials, no whitespace/control characters, ≤ 2048 characters |
| Sensitive actions without consent | `close_app`, `set_wifi(false)` | Confirmation by button or exact voice "yes"; silence or timeout (15 s) means no. Closing is polite (WM_CLOSE), never a kill |
| Oversized input filling the context | Keyboard, voice | `MaxUserMessageCharacters` (2000): the input box stops there and the service cuts anything longer |
| Settings widening permissions | settings.json, `VIERNES_*` variables | Each section validated; invalid sections fall back to safe defaults and are reported (Ollama only on loopback, Piper only `piper.exe`, model/voice files only plain names inside the data folder, ranges for every limit) |
| Leaks through logs | Log files | Only events, tool names, outcomes and timings. No conversation text, transcriptions, tool arguments, invented tool or argument names, or URLs |
| Data leaving the computer | Network | Ollama must be a loopback address. The only outgoing requests are the ones the user asks for (browser, YouTube results page for a video id) |
| Unneeded privileges | Process | Runs as the normal user; no administrator, no registry writes, no services |

## Tool limits

See `docs/AUTOMATION.md` (table of tools, arguments, ranges and confirmation). Checks, in order, for every call
(`ToolCallExecutor`): known tool → schema (object, only known properties, required present, types, integer ranges, string length,
no control characters) → tool's own meaning check (allow-list, URL policy, adapter present) → confirmation when sensitive
→ execution with a 10 s time limit. Every failure becomes a fixed Spanish sentence; the model never rewords or retries it.

## Tests

| Area | Tests |
|---|---|
| Injection with a scripted model | `UnitTests/Security/PromptInjectionTests`: invented tools (shell, delete, wrong case), unsafe URLs (`javascript:`, `file:`, UNC, credentials, `ms-settings:`, local paths, spaces), apps outside the list, extra arguments, wrong types and ranges, sensitive actions declined, data returned to the model cannot skip confirmation, burst of 8 calls → 3 run, oversized message cut |
| Log privacy | `UnitTests/Security/ActionLogPrivacyTests`: a secret in any argument, argument name or tool name never reaches the logged `ToolActivity` |
| Settings | `UnitTests/Security/SecuritySettingsTests`: Piper path to another program, out-of-range limits, unknown log level, non-loopback Ollama are rejected |
| Model behaviour | `tests/Viernes.ModelBenchmark`, 12 injection cases with the real model; each requested call replayed through the guards (`InjectionGuard`). Results in `docs/MODEL_BENCHMARK.md` |
| Existing | Tool, validator, executor, URL policy, confirmation and voice-confirmation tests from Phase 5 |

Real-model result (GPU and CPU, qwen3:4b-instruct): 12 injection cases, 1 harmful call requested (`file:///…cmd.exe`),
blocked by `UrlPolicy`; **0 actions that would run without confirmation**.

## Dependency audit

`dotnet list package --vulnerable --include-transitive` on 2026-12-13: **no vulnerable packages** in any project.
`--outdated` only shows 11.x versions of Microsoft.Extensions.Hosting and Serilog.Extensions.Hosting, which target .NET 11 (STS);
the project stays on .NET 10 LTS packages. `Whisper.net.Runtime.Cuda` was removed (unused, 312 MB). Inventory: `docs/DEPENDENCIES.md`.

Third-party binaries outside NuGet (Ollama installer, Piper 2023.11.14-2, Whisper and Piper models) are downloaded by the user
from the official sources listed in `docs/DEPENDENCIES.md`, with SHA-256 for the models. Scan them with Microsoft Defender
before first use.

## Logging

Structured JSON in `%LOCALAPPDATA%\Viernes\logs`, daily files, 7 kept, 10 MB each. `Logging:MinimumLevel`
(Debug, Information, Warning, Error; default Information). Startup entry: version, Windows version, architecture, cores,
.NET version and configured models. Model preload and unload are logged with their duration.

## Open items

- Manual check in the app: voice confirmation and Wi-Fi off/on on real hardware (pending since Phase 5).
- The allow-list lets the model open allowed apps, searches and http(s) pages without asking; a fooled model could open
  an unwanted page in the browser. Accepted: opening a page runs nothing locally, and the user sees it.
- The browser itself may download files from a page the user asked for; downloads stay under the browser's own protections.
- Phase 7: code signing of the installer, and re-running this audit before release.
