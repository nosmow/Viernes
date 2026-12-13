# Resource profile (Phase 6) — internal notes

Measured 2026-12-13 with `tests/Viernes.ResourceProfile` (no user interface; the app adds ~100–150 MB for WPF).
The tool goes through the stages of a voice session and samples, after each one: private memory of the VIERNES
process (Whisper runs inside it), of Piper and of Ollama (`ollama` + its `llama-server` runner), the GPU memory of the whole card
(nvidia-smi, shown as the change from the first idle stage) and the processor time of all those processes during the stage
(percentage of the whole CPU, 20 logical cores here, so 5 % ≈ one core).

```
dotnet run --project tests/Viernes.ResourceProfile -- docs/RESOURCE_PROFILE.md
dotnet run --project tests/Viernes.ResourceProfile -- --cpu docs/RESOURCE_PROFILE.md
```

Machine: i7-13650HX (20 threads), 32 GB RAM, RTX 5050 Laptop 8 GB (Vulkan for Whisper, CUDA for Ollama), Windows 11.

## Summary

| | GPU allowed | CPU only |
|---|---|---|
| Idle, nothing loaded | ~12 MB + Ollama service 79 MB, 0 % CPU | same |
| Microphone on (Whisper + Piper loaded, silence) | RAM ~0.7 GB + Piper 96 MB, GPU +0.5 GB, 0.1 % CPU | RAM ~0.6 GB + Piper 96 MB, 0 % CPU |
| Everything loaded (plus the language model) | GPU +3.6 GB, Ollama RAM ~4.1 GB committed, 0.1 % CPU idle | Ollama RAM ~3.2 GB, total ~4 GB, 0 % CPU idle |
| Transcribe 2 s of speech | ~0.56 s warm | ~2.2 s, ~47 % CPU (9–10 cores) |
| Short answer of the language model | ~0.52 s warm | ~2.5 s, ~50 % CPU |
| Free the language model (`keep_alive: 0`) | 2.8 s until Ollama reports it unloaded and the GPU memory is back | 0.2 s |
| Microphone off (Whisper released) | RAM back to ~0.13 GB, GPU back to idle | RAM back to ~0.06 GB |

## Conclusions

- **Idle cost is nil**: with everything loaded and nobody speaking, VIERNES, Piper and Ollama use about 0.1 % of the CPU.
  Listening costs nothing until the energy detector hears speech; only then Whisper runs.
- **Memory is the real cost**, and it is now under control: the language model (3 GB) is freed when VIERNES closes
  (`Ollama:UnloadOnExit`, default on) and after the keep-alive time chosen in Settings (10 min default, or "after each answer");
  Whisper (0.5–0.9 GB) is freed when the microphone is turned off.
- **GPU (8 GB card)**: both models together take ~3.6 GB, so they fit with room for the desktop and a browser.
  A 4 GB card would have to run one of them on the CPU (set `Whisper:UseGpu` to false).
- **CPU only** is usable on this 20-thread CPU: ~2.2 s to transcribe + ~2.5 s to answer ≈ 5 s from end of speech to first words.
  A 4-core CPU will be roughly 3–4 times slower; measure in Phase 7 on the clean VM.
- Disk: the build output went from 461 MB to 88 MB (unused CUDA runtime and foreign-platform Whisper libraries removed).
- The first start of Whisper on a GPU compiles Vulkan shaders; once it took 99 s right after a rebuild, normally 4–19 s.
  The app already shows "Cargando el modelo de voz…" meanwhile.
- `Ollama:PreloadWithMicrophone` (off by default) loads the language model when the microphone is switched on,
  removing the ~4 s cold start from the first spoken command at the price of holding 3 GB while listening.

## Updated requirements (provisional, Phase 7 confirms on other machines)

| | Minimum (CPU only) | Recommended |
|---|---|---|
| RAM | 8 GB (VIERNES + models ≈ 4.5 GB in use) | 16 GB |
| GPU | Not needed | Vulkan GPU with ≥ 6 GB (both models on the GPU; measured 3.6 GB) |
| CPU | 4 cores with AVX2 (estimated, not measured: ~10–15 s per spoken turn) | 8+ cores |
| Disk | ~5 GB (Ollama + model 2.5 GB + Whisper 0.5 GB + Piper + app 88 MB) | ~6 GB |

## Measurements

### GPU permitida — 2026-12-13 14:30
LLM `qwen3:4b-instruct` (num_ctx 4096), Whisper `ggml-small.bin`, voz `es_MX-claude-high`. Equipo: 20 hilos lógicos, Microsoft Windows NT 10.0.26300.0.

| Etapa | Duración | CPU (todo el equipo) | RAM VIERNES | RAM Piper | RAM Ollama | GPU sobre reposo |
|---|---|---|---|---|---|---|
| Reposo, nada cargado | 10007 ms | 0.2 % | 12 MB | 0 MB | 79 MB | 0 MB |
| Piper: primera frase (arranca el proceso) | 3922 ms | 5.0 % | 15 MB | 96 MB | 79 MB | 0 MB |
| Piper: frase en caliente | 1350 ms | 9.8 % | 15 MB | 94 MB | 79 MB | 0 MB |
| Whisper: carga y calentamiento | 3782 ms | 5.8 % | 867 MB | 96 MB | 79 MB | +498 MB |
| Reposo con Whisper y Piper cargados (micrófono encendido, sin hablar) | 10001 ms | 0.1 % | 696 MB | 96 MB | 79 MB | +499 MB |
| Whisper: transcribir 2.1 s de voz | 744 ms | 1.9 % | 866 MB | 96 MB | 79 MB | +499 MB |
| Whisper: transcribir 2.1 s de voz | 555 ms | 3.7 % | 867 MB | 96 MB | 79 MB | +499 MB |
| Whisper: transcribir 2.1 s de voz | 565 ms | 4.0 % | 864 MB | 96 MB | 79 MB | +499 MB |
| Modelo de lenguaje: precarga | 4262 ms | 2.2 % | 689 MB | 96 MB | 4143 MB | +3626 MB |
| Modelo de lenguaje: respuesta corta | 857 ms | 15.9 % | 690 MB | 96 MB | 4180 MB | +3626 MB |
| Modelo de lenguaje: respuesta corta | 594 ms | 7.0 % | 690 MB | 96 MB | 4180 MB | +3626 MB |
| Modelo de lenguaje: respuesta corta | 520 ms | 6.0 % | 690 MB | 96 MB | 4139 MB | +3626 MB |
| Reposo con todo cargado | 10000 ms | 0.1 % | 688 MB | 96 MB | 4139 MB | +3626 MB |
| Modelo de lenguaje: descarga (hasta liberar memoria) | 2776 ms | 0.4 % | 689 MB | 96 MB | 79 MB | +499 MB |
| Whisper: liberar (micrófono apagado) | 71 ms | 6.6 % | 129 MB | 96 MB | 79 MB | +34 MB |

### Solo CPU — 2026-12-13 14:32
LLM `qwen3:4b-instruct` (num_ctx 4096), Whisper `ggml-small.bin`, voz `es_MX-claude-high`. Equipo: 20 hilos lógicos, Microsoft Windows NT 10.0.26300.0.

| Etapa | Duración | CPU (todo el equipo) | RAM VIERNES | RAM Piper | RAM Ollama | GPU sobre reposo |
|---|---|---|---|---|---|---|
| Reposo, nada cargado | 10005 ms | 0.0 % | 11 MB | 0 MB | 79 MB | 0 MB |
| Piper: primera frase (arranca el proceso) | 4311 ms | 4.8 % | 14 MB | 96 MB | 79 MB | 0 MB |
| Piper: frase en caliente | 1430 ms | 9.5 % | 15 MB | 94 MB | 79 MB | 0 MB |
| Whisper: carga y calentamiento | 5553 ms | 23.9 % | 617 MB | 96 MB | 79 MB | 0 MB |
| Reposo con Whisper y Piper cargados (micrófono encendido, sin hablar) | 10013 ms | 0.0 % | 616 MB | 96 MB | 79 MB | 0 MB |
| Whisper: transcribir 2.1 s de voz | 2234 ms | 46.4 % | 617 MB | 96 MB | 79 MB | 0 MB |
| Whisper: transcribir 2.1 s de voz | 2236 ms | 47.2 % | 617 MB | 96 MB | 79 MB | 0 MB |
| Whisper: transcribir 2.1 s de voz | 2226 ms | 47.2 % | 617 MB | 96 MB | 79 MB | 0 MB |
| Modelo de lenguaje: precarga | 2241 ms | 12.1 % | 618 MB | 96 MB | 3245 MB | 0 MB |
| Modelo de lenguaje: respuesta corta | 3881 ms | 48.8 % | 619 MB | 96 MB | 3249 MB | 0 MB |
| Modelo de lenguaje: respuesta corta | 2560 ms | 49.5 % | 619 MB | 96 MB | 3249 MB | 0 MB |
| Modelo de lenguaje: respuesta corta | 2828 ms | 49.8 % | 616 MB | 96 MB | 3249 MB | 0 MB |
| Reposo con todo cargado | 10013 ms | 0.0 % | 616 MB | 96 MB | 3249 MB | 0 MB |
| Modelo de lenguaje: descarga (hasta liberar memoria) | 177 ms | 3.5 % | 616 MB | 96 MB | 79 MB | 0 MB |
| Whisper: liberar (micrófono apagado) | 97 ms | 6.4 % | 57 MB | 96 MB | 79 MB | 0 MB |

