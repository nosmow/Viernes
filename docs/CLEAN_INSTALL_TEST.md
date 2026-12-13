# Clean installation test (Phase 7 checklist)

Run on a Windows 10 22H2 or Windows 11 x64 computer that never had VIERNES, .NET SDK or the developer's files — a VM
(e.g. VirtualBox, no GPU passthrough) or another PC. Windows 11 Home has no Windows Sandbox/Hyper-V.
Copy only `artifacts\releases\Viernes.Assistant-win-Setup.exe` and `SHA256SUMS.txt`. Note results (OK / failure + log) per step.

## Install
- [ ] `Get-FileHash .\Viernes.Assistant-win-Setup.exe` matches `SHA256SUMS.txt`.
- [ ] Optional: Microsoft Defender scan of Setup.exe.
- [ ] SmartScreen warning appears (unsigned) → *Más información → Ejecutar de todas formas*. No UAC/admin prompt.
- [ ] VIERNES starts by itself after install; Start menu and desktop shortcuts exist.

## First use
- [ ] The setup window opens. Without Ollama: message + *Abrir la página de Ollama* opens ollama.com/download.
- [ ] After installing Ollama (official installer) and opening it: *Comprobar de nuevo* → model missing → *Descargar modelo* shows progress and ends "listo".
- [ ] Voice: list with sizes and licenses; *Descargar voz* progress; *Cancelar* mid-way, then resume; ends "La voz está lista".
- [ ] *Terminar* closes the window; restarting VIERNES does not show it again.
- [ ] Without network: downloads fail with a clear message, the app keeps working.

## Function (no GPU → CPU paths)
- [ ] Typed question gets an answer (Estado tab: all green or expected warnings).
- [ ] Microphone on → "Viernes, ¿qué hora es?" → spoken answer. Interrupt with Esc.
- [ ] Tools: open/close Bloc de notas (close asks for confirmation), volume, Google search, system info.
- [ ] Record times: first answer, voice model load (CPU).

## Update (needs two versions)
- [ ] Install 0.1.0, then build a temporary test package `./build/publish.ps1 -Version 0.1.1` (test only; the project version stays 0.1.0) and upload both to a GitHub release of `Updates:RepositoryUrl`.
- [ ] In 0.1.0: *Acerca de → Buscar actualizaciones* finds 0.1.1 → *Instalar y reiniciar* → confirm → app restarts as 0.1.1.
- [ ] Settings, voice files and setup state are kept.

## Uninstall
- [ ] *Configuración → Aplicaciones instaladas → VIERNES → Desinstalar*: shortcuts and `%LOCALAPPDATA%\Viernes.Assistant` removed.
- [ ] `%LOCALAPPDATA%\Viernes` remains (expected). Reinstall → no setup downloads needed.
- [ ] *Acerca de → Borrar mis datos y cerrar* → confirm → `%LOCALAPPDATA%\Viernes` gone (Ollama models untouched).
