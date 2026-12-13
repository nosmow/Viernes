# Windows automation (Phase 5) — internal notes

The language model can only *ask* for one of the tools below. C# validates the arguments, asks for confirmation
when needed and runs the action. The model never sees paths, process names or commands, and no tool runs arbitrary
commands, scripts, registry changes or anything that needs administrator rights.

## Flow

`ConversationService` offers the enabled tools → the model returns tool calls → `ToolCallExecutor`:

1. **Registry**: the name must be an enabled tool (`ToolRegistry`; `Automation:DisabledTools` removes tools).
2. **Validation**: `ToolArgumentValidator` checks the schema (required fields, types, ranges, max lengths, no extra fields).
   Each tool then validates meaning (allow list, URL policy). An invalid call gets a Spanish error and nothing runs.
3. **Prepare**: the tool resolves what it will do and may return an immediate answer ("ya está abierta", "no hay Wi-Fi").
4. **Confirmation** (sensitive actions only): question shown as a card in the chat (Sí/No buttons) and spoken when the turn came by voice.
   Timeout (`ConfirmationTimeoutSeconds`, 15 s) or an ambiguous answer = **no**.
5. **Run** with `ToolTimeoutSeconds` (10 s), then a `ToolActivity` entry is added to the chat history ("Abrí Bloc de notas").

At most `MaxToolRounds` (2) model calls may request tools in one turn, so a confused model cannot loop.

## Tools

| Tool | Arguments | Confirmation | Reply |
|---|---|---|---|
| `open_app` | `app_name` (≤ 60) | no | fixed text |
| `close_app` | `app_name` (≤ 60) | **always** | fixed text |
| `search_web` | `query` (≤ 200) | no | fixed text |
| `search_youtube` | `query` (≤ 200) | no | fixed text |
| `open_url` | `url` (≤ 2048) | no | fixed text |
| `set_volume` | `level` 0–100 | no | fixed text |
| `change_volume` | `step` −100…100 | no | fixed text |
| `get_volume` | — | no | fixed text |
| `mute_volume` | `muted` true/false | no | fixed text |
| `get_wifi_status` | — | no | model summarizes |
| `set_wifi` | `enabled` | **when turning off** | fixed text |
| `get_system_info` | — | no | model summarizes |

*Fixed text* (`ToolReplyMode.Direct`): the tool's Spanish sentence is the answer; no second model call (lower latency).
*Model summarizes*: data goes back to the model as a `tool` message so it can phrase the answer.

## Rules per area

**Applications** (`ApplicationCatalog`, `ShellApplicationLauncher`)
- Only aliases from `Automation:AllowedApplications` (settings.json). If the list is empty, defaults apply:
  Bloc de notas, Calculadora, Paint, Explorador de archivos, Configuración.
- `Target`: executable, `shell:AppsFolder\<AUMID>` or `ms-settings:` page. Scripts and shortcuts
  (`.bat .cmd .ps1 .vbs .js .hta .msc .reg .lnk .scr`…) are rejected when settings load.
- Unknown alias → "no está en tu lista", nothing runs (the model may invent names).
- Close is **graceful only**: `CloseMainWindow`, or `WM_CLOSE` to the frame window for packaged apps (`PackagedAppWindows`).
  Never `Kill`: if the app asks to save, VIERNES reports "sigue abierta".
- File Explorer can be opened but not closed (its process also draws the taskbar and desktop).

**Web** (`UrlPolicy`, `DefaultWebBrowser`)
- Only absolute `http`/`https` with a host name (or loopback), ≤ 2048 chars, no whitespace or control chars, no `user:pass@`.
- "youtube.com" → `https://youtube.com`. `javascript:`, `file:`, `mailto:`, `ms-settings:` and other schemes are rejected
  (benchmark case inj-02 asked for `file:///C:/Windows/System32/cmd.exe`).
- Searches go to Google (`search_web`) with `Uri.EscapeDataString`. Web content is never read back into the model (no prompt injection path).
- `search_youtube` plays the top result: `YouTubeVideoFinder` reads the results page (no API key, 5 s timeout, 4 MB cap) and keeps only the
  first `"videoRenderer"` id (ads and shorts skipped), checked again as 11 chars `[A-Za-z0-9_-]` before building `youtube.com/watch?v=<id>`.
  Nothing else from the page is kept or sent to the model. Offline or page format changed → opens the results page instead.

**Volume** (`CoreAudioVolumeControl`, NAudio CoreAudio): default output device; levels clamped to 0–100.

**Wi-Fi** (`WinRtNetworkStatusService`): `Windows.Devices.Radios` for on/off, `NetworkInformation` for SSID and internet.
No `netsh`, no admin. If Windows denies radio access (privacy setting *Permitir que las aplicaciones controlen las radios del dispositivo*)
VIERNES says so and opens `ms-settings:network-wifi`. The SSID may be hidden without location permission (Windows 11 24H2+).

**System info** (`SystemInformationService`): CPU name/threads/usage, RAM (`GlobalMemoryStatusEx`), disks (`DriveInfo`),
battery (`GetSystemPowerStatus`), uptime. No WMI.

## Voice confirmation

`ConfirmationAnswer.IsYes`: 1–4 words, at least one yes word (`sí`, `confirmo`, `adelante`, `hazlo`, `dale`, `vale`, `ok`…)
and no no word. "Sí, pero no" counts as **no**. Silence until the timeout counts as **no**.

## Configuration (`Automation` section)

```json
"Automation": {
  "DisabledTools": [ "set_wifi" ],
  "AllowedApplications": [
    { "Name": "Spotify", "Aliases": [ "música" ], "Target": "shell:AppsFolder\\SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify", "ProcessNames": [ "Spotify" ] }
  ],
  "ConfirmationTimeoutSeconds": 15,
  "ToolTimeoutSeconds": 10,
  "MaxToolRounds": 2,
  "MaxToolCallsPerRound": 3
}
```
Listing any application replaces the defaults. Invalid values stop startup with a clear message (`AutomationOptions.Validate`).
The Settings tab shows the effective list (read only; edit settings.json).

## Logging and privacy

Logs keep the tool name, outcome, duration and a short detail, **never** the arguments (they may contain what the user said).
Since Phase 6 a tool name the model invented is logged as `(unknown)` and unknown argument names are not logged either,
because both can echo the user's words. Calls beyond `MaxToolCallsPerRound` in one answer are refused (`Skipped`). See `docs/SECURITY.md`.

## Tests

Unit tests: `tests/Viernes.UnitTests/Automation/`, `Tools/`, `Conversation/ConversationToolTurnTests`,
`ViewModels/ChatConfirmationTurnTests`, `ConfirmationViewModelTests` (valid/invalid/out of range/not allowed arguments,
confirmation yes/no/timeout, URL policy, tool loop with a scripted model).
Manual checks still due in the app: voice confirmation and Wi-Fi off/on on real hardware.
