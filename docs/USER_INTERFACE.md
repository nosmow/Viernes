# User interface (Phase 3) — internal notes

WPF + MVVM (CommunityToolkit.Mvvm), Fluent dark theme plus the VIERNES palette (`src/Viernes.App/Resources/Theme.xaml`).

## Layout
- **Left**: brand, animated status orb (`Controls/StatusOrb`), state label, active model, microphone switch (off by default; highlighted while listening; "Te escucho…" after the wake word alone). See `docs/VOICE.md`.
- **Center**: conversation history with streamed answers, keyboard input (Enter sends, Esc cancels), "Nueva conversación".
- **Right**: tabs *Estado* (requirements, model and voice readiness), *Ajustes* (model, temperature, language, wake words) and *Voz* (microphone, speaker, voice test, privacy notes).
- **Top banner**: errors and configuration problems, dismissible.

## Orb states
| State | Color | Animation |
|---|---|---|
| Idle | cyan | slow breathing |
| Listening | cyan | breathing + expanding rings |
| Thinking | violet | breathing + orbiting arc |
| Responding | teal | breathing + expanding rings |
| Error | red | breathing |

Repeating animations are skipped when Windows "show animations" is off (`SystemParameters.ClientAreaAnimation`).

## Settings
- Loaded from `%LOCALAPPDATA%\Viernes\settings.json` (same shape as `config/appsettings.example.json`), then `VIERNES_*` environment variables (e.g. `VIERNES_Ollama__Model`). `VIERNES_DATA_DIR` moves the whole data folder.
- Invalid file or section: the app still starts with safe defaults and the banner explains the problem.
- *Ajustes → Guardar y aplicar* validates, writes only the changed keys (atomic write; an unparsable file is kept as `settings.json.invalid.bak`) and swaps the model without restarting. An environment variable still wins at the next start.

## Logs
`%LOCALAPPDATA%\Viernes\logs\viernes-YYYYMMDD.log`, compact JSON, daily rotation, 7 files, 10 MB each. Conversation text is never logged (only timings, token counts and error kinds).

## Verified manually (2026-12-13)
- Normal start, streamed answer from `qwen3:4b-instruct`.
- Malformed `settings.json`: starts with defaults and banner.
- Ollama unreachable: banner, red orb, failed check in *Estado*, clear message in the chat and in *Ajustes*.
