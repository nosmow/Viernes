# User interface (Phase 3) — internal notes

WPF + MVVM (CommunityToolkit.Mvvm), Fluent dark theme plus the VIERNES palette (`src/Viernes.App/Resources/Theme.xaml`).

## Layout
- **Left**: brand, animated pixel-matrix face from the logo (`Controls/AssistantFace`: random blinks, mouth moves while responding, sparkles twinkle while thinking, turns amber while the microphone picks up speech, always smiling), all in a console style (monospaced font, `> estado` with a blinking cursor, `[modelo]`): state label, active model, microphone switch `[ MIC OFF ]`/`[ MIC ON ]` (off by default; while listening it and the state text take the face color; "> te escucho…" after the wake word alone). See `docs/VOICE.md`.
- **Right (collapsible)**: conversation history with streamed answers, keyboard input (Enter sends, Esc cancels), "Nueva conversación". Hidden at start; `[ chat ]` at the top right shows it (two thirds of the width, keyboard goes to the message box) or hides it (the face takes the whole window). The window starts at 560×680 (minimum 420×600); opening the chat widens a narrower window to 1100 around its center (inside the work area on the main screen), and hiding it shrinks back unless the user resized it meanwhile. It opens by itself when a yes/no confirmation is pending, so the question is never hidden.
- **Font**: by default the whole interface (main and setup windows, tooltips) uses VT323, a terminal font embedded in the app (`Assets/Fonts`, SIL OFL 1.1, listed in THIRD-PARTY-NOTICES). Its glyphs are small, so `Resources/Fonts.Terminal.xaml` sets every text size about 1.35x the usual one; `Resources/Fonts.System.xaml` has the Windows font (Segoe UI) at normal sizes. Views use `AppFont` and `FontSize*` as `DynamicResource`. The background rain always uses VT323.
- **Background**: `Controls/BinaryRain` draws falling 0s and 1s in the accent color behind the whole window at 9 % opacity, so it barely shows. It ignores the mouse, follows the theme, pauses while the window is hidden and stays still when Windows "show animations" is off.
- **Theme**: `[ claro ]` / `[ oscuro ]` at the top right switches between the dark and light themes at once (Fluent controls, VIERNES palette `Resources/Palette.Dark.xaml` / `Palette.Light.xaml`, title bar and face colors) and saves it as `Appearance:Theme` (`Dark` or `Light`, default `Dark`) in settings.json. Every palette color is a `DynamicResource`; `Presentation/ThemeManager` swaps the dictionaries. Error banners sit below the top buttons.
- **Apariencia** (section of the settings overlay): theme (*Oscuro* / *Claro*) and font (*Terminal (VT323)* / *Del sistema (Segoe UI)*), applied at once and saved as `Appearance:Font` (`Terminal` or `System`, default `Terminal`). `ViewModels/AppearanceViewModel` holds both choices for this section and the top bar button.
- **Top right**: `[ chat ]` (above) and `[ ajustes ]`, which opens the settings overlay (`Views/SettingsOverlay`) inside the window, over a dimmed backdrop: sections on the left — *Estado* (requirements, model and voice readiness), *Ajustes* (model, temperature, language, wake words), *Voz* (microphone, speaker, voice test, privacy notes), *Apariencia*, *Acciones* and *Acerca de*. Below 760 px of width it turns compact (sections in a wrapping row on top, small margins), and every section scrolls and wraps its buttons, so nothing is cut in a small window. Closes with `[ x ]`, Esc or a click on the backdrop; focus moves into it on open, Tab stays inside, and focus returns to the button on close.
- **Top banner**: errors and configuration problems, dismissible.

## Face states
| State | Color | Animation |
|---|---|---|
| Idle | cyan | glow breathing, random blinks |
| Listening | cyan (amber while it hears speech) | glow breathing, random blinks |
| Thinking | violet | blinks + twinkling sparkles |
| Responding | teal | blinks + moving mouth |
| Error | red | glow breathing, random blinks |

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
