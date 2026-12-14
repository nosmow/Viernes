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
6. **Follow-ups** (`PreparedToolAction.FollowUps`, only `run_routine`): each step goes through steps 1–5 again with its own
   confirmation and time limit; the first failure stops the rest. A follow-up may not bring follow-ups of its own.

At most `MaxToolRounds` (2) model calls may request tools in one turn, so a confused model cannot loop.

**Direct phrases** (`DirectCommands`): a whole utterance such as "pausa la música", "siguiente canción", "canción anterior" or
"guarda esto como modo trabajo" becomes the tool call itself, without a model call (qwen3:4b-instruct used to answer
"Pauso la música" without calling the tool). The call still goes through the executor (steps 1–5). Only whole phrases match:
"pausa la música y abre Word" goes to the model. A tool disabled in settings is not reached this way either.

## Tools

| Tool | Arguments | Confirmation | Reply |
|---|---|---|---|
| `open_app` | `app_name` (≤ 60) | no | fixed text |
| `close_app` | `app_name` (≤ 60) | **always** | fixed text |
| `search_web` | `query` (≤ 200) | no | fixed text |
| `search_youtube` | `query` (≤ 200) | no | fixed text |
| `play_on_spotify` | `query` (≤ 200) | no | fixed text |
| `type_text` | `app_name` (≤ 60), `text` (≤ 500, one line) | no | fixed text |
| `press_keys` | `app_name` (≤ 60), `keys` (≤ 40, e.g. `ctrl+s`) | **Enter, Supr, Alt+F4, Ctrl+W** | fixed text |
| `media_control` | `action`: play, pause, next, previous | no | fixed text |
| `open_url` | `url` (≤ 2048) | no | fixed text |
| `set_volume` | `level` 0–100 | no | fixed text |
| `change_volume` | `step` −100…100 | no | fixed text |
| `get_volume` | — | no | fixed text |
| `mute_volume` | `muted` true/false | no | fixed text |
| `get_wifi_status` | — | no | model summarizes |
| `set_wifi` | `enabled` | **when turning off** | fixed text |
| `get_system_info` | — | no | model summarizes |
| `save_routine` | `name` (≤ 40) | **always** (reads the steps back) | fixed text |
| `run_routine` | `name` (≤ 40) | per step, as if asked directly | fixed text |
| `list_routines` | — | no | fixed text |
| `delete_routine` | `name` (≤ 40) | **always** | fixed text |

*Fixed text* (`ToolReplyMode.Direct`): the tool's Spanish sentence is the answer; no second model call (lower latency).
*Model summarizes*: data goes back to the model as a `tool` message so it can phrase the answer.

## Rules per area

**Applications** (`ApplicationCatalog`, `ShellApplicationLauncher`)
- Lookup order: names/aliases from `Automation:AllowedApplications` (settings.json; if empty, defaults apply:
  Bloc de notas, Calculadora, Paint, Explorador de archivos, Configuración), then **installed apps** from the Start menu.
- Installed apps (`DiscoverInstalledApplications`, default `true`): `StartMenuReader` reads `shell:AppsFolder` via the
  `Shell.Application` COM object (~1 s, warmed up in the background at startup; re-read on a miss if older than 30 s).
  `InstalledApplications.FromStartMenu` keeps registered app ids (→ `shell:AppsFolder\<id>`), `.exe` paths and game URIs
  (`steam://rungameid/`, `uplay://launch/`, `com.epicgames.launcher://apps/`); drops web links, documents, `.chm`/`.msc`/`.ini`,
  the Recycle Bin and uninstallers. Target always comes from Windows, never from the model.
- Partial names: "edge" → "Microsoft Edge" when exactly one app has the fewest extra words; ties ("studio") resolve to nothing.
- Installed apps can only be closed when their id is an `.exe` path (process name = file name); Store apps, Office, Chrome… open only.
- `Target`: executable, `shell:AppsFolder\<AUMID>` or `ms-settings:` page. Scripts and shortcuts
  (`.bat .cmd .ps1 .vbs .js .hta .msc .reg .lnk .scr`…) are rejected when settings load.
- Unknown name → "No encontré «…» entre tus aplicaciones", nothing runs (the model may invent names).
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

**Spotify** (`PlayOnSpotifyTool`, `SpotifyDesktopClient`, `SpotifySearchPage`)
- Spotify in the catalog (Start menu or settings) → opens `spotify:search:<escaped query>`, then presses Play on the top result through
  UI Automation: the grid labelled `Search results` whose parent group names the query; its first row is the top result (song, artist,
  album or playlist) and that row's first button is Play. Works with Spotify Free; no Web API, credentials or network calls.
- The list is redrawn after the page changes, so a top result is trusted at once only if it contains a query word, otherwise after 1.5 s.
- Spotify's window title becomes `Artist - Song` while playing: if it already names the top result nothing is pressed (so a repeat never
  pauses); after a press it must change within 1.5 s or Play is pressed again (3 presses at most).
- All within 8.5 s (tool limit 10 s). Results late (cold start) or Spotify's layout changed → the search stays open and VIERNES says so.
- Not installed → `open.spotify.com/search/<query>` in the browser; the user picks the result.
- `search_youtube` is described as the tool for music *unless Spotify is named*; before, every song went to YouTube.

**Typing** (`TypeTextTool`, `WindowTextTyper`, `KeyboardInput`)
- Target is a catalog app with known process names (so discovered Store apps without an `.exe` cannot be typed into). Launched if not running.
- Waits ≤ 6 s for its visible main window, brings it to the front (Alt tap if Windows refuses), and sends `KEYEVENTF_UNICODE` presses only.
- Before every 16 characters it checks the window is still in front; if the user switched, typing stops (`Interrupted`). Never typed elsewhere.
- Control characters are rejected by the validator, so `type_text` never presses Enter. Consoles, `regedit`, `mmc`, Task Manager,
  Explorer, Settings and VIERNES itself are refused (`KeyboardTargets`, shared with `press_keys`), so keys can never run a command.
- Windows 11 Notepad reopens the last tab: text goes where its cursor is, not necessarily a new document.

**Shortcuts** (`PressKeysTool`, `KeyChordParser`, `WindowTextTyper.PressAsync`)
- Generic actions the model chains in one answer (≤ 3 calls): "abre el bloc de notas, escribe hola y guárdalo" →
  `type_text` + `press_keys ctrl+s`.
- `keys`: modifiers `ctrl`/`shift`/`alt` (Spanish `mayus` too) + one key: letter, digit, F1–F12, Enter, Tab, Esc, Space, Backspace,
  Delete, Home, End, Page Up/Down, arrows (English or Spanish names). Windows key, repeated or unknown parts → refused, nothing pressed.
- Same window handling as typing; the chord is sent as one `SendInput` batch (modifiers down, key, modifiers up), extended flag on
  navigation keys. Enter (sends messages, submits forms), Delete, Alt+F4 and Ctrl+W are confirmed first.

**Media** (`MediaControlTool`, `GlobalMediaController`)
- `GlobalSystemMediaTransportControlsSessionManager` (WinRT): the session Windows shows in its media flyout — Spotify, a browser tab
  with YouTube, most players. `TryPlay`/`TryPause`/`TrySkipNext`/`TrySkipPrevious`, so "pausa" never starts paused music (a media key would).
- No session → "No hay nada sonando". Several apps playing → Windows' current session wins.

**Routines** (`Application/Routines`, `JsonRoutineStore`)
- Learned by example: the user asks for actions, then says "guarda esto como modo trabajo". `RecentActions` keeps the last
  8 successful action calls of the last 15 min (memory only; queries and routine tools are never kept) and is emptied on save.
- `save_routine` confirms with the steps read back ("¿Guardo la rutina «modo trabajo» con: abrir Spotify, pausar la música?");
  same name → replace question. Max 30 routines.
- `run_routine` replays the stored calls without asking the model again, so small models only need to pick the name.
  Steps are revalidated every time (an app removed from the catalog fails then); a step whose tool is not an action → "dañada".
- Names match like app names: accents/case ignored, leading "la/el/mi rutina" dropped, one-letter slips tolerated.
- Stored in `routines.json` in the data folder (temp file + move; invalid JSON kept as `.invalid.bak`). It holds the
  arguments, e.g. the text of `type_text`; "Borrar mis datos" deletes it.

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
  "DiscoverInstalledApplications": true,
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
The Settings tab shows the effective list (read only; edit settings.json); installed apps are not listed there.

## Logging and privacy

Logs keep the tool name, outcome, duration and a short detail, **never** the arguments (they may contain what the user said).
Since Phase 6 a tool name the model invented is logged as `(unknown)` and unknown argument names are not logged either,
because both can echo the user's words. Routine names and steps are never logged; each replayed step is logged like a normal call. Calls beyond `MaxToolCallsPerRound` in one answer are refused (`Skipped`). See `docs/SECURITY.md`.

## Tests

Unit tests: `tests/Viernes.UnitTests/Automation/`, `Tools/`, `Conversation/ConversationToolTurnTests`,
`ViewModels/ChatConfirmationTurnTests`, `ConfirmationViewModelTests` (valid/invalid/out of range/not allowed arguments,
confirmation yes/no/timeout, URL policy, tool loop with a scripted model).
Manual checks still due in the app: voice confirmation and Wi-Fi off/on on real hardware.
