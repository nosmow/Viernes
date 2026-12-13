# Voice system (Phase 4) — internal notes

Local voice loop: microphone → voice activity → wake word → Whisper → conversation → Piper → speaker.
Nothing leaves the computer and no audio is written to disk.

## Pipeline

| Step | Class | Notes |
|---|---|---|
| Capture | `Infrastructure/Voice/Audio/NAudioCapture` | WASAPI shared mode (`WasapiRecorderBuilder`), any device format converted in memory to mono 16 kHz float (`CaptureConverter`). |
| Segmentation | `Application/Voice/UtteranceSegmenter` + `EnergyVoiceActivityDetector` | 30 ms frames, adaptive noise floor (threshold = max(`MinSpeechLevel`, noise × `NoiseFactor`)), 300 ms pre-roll, ends after `EndSilenceMilliseconds` of silence, cut at `MaxUtteranceSeconds`. |
| Noise filter | `WhisperEngine` (Silero VAD, CPU) | Utterances without speech are dropped before Whisper runs. |
| Recognition | `Infrastructure/Voice/Whisper/WhisperSpeechRecognizer` | Whisper.net, language `es`, prompt `Viernes.` to spell the wake word, model loaded once when the microphone is switched on. |
| Wake word | `Application/Voice/WakeWordMatcher` | Phrases from `Assistant:WakeWords`; ignores case/accents/punctuation; tolerates one wrong letter in long words ("Biernes"); only fillers (`oye`, `eh`, `ok`…) may precede it, so "el viernes vamos al cine" does not activate. "Viernes" alone opens a `CommandTimeoutSeconds` window for the next utterance. |
| Listening loop | `Application/Voice/VoiceListener` | Raises `CommandRecognized`; paused while a reply runs (half duplex: it never hears itself). |
| Reply | `App/ViewModels/ChatViewModel` + `ReplySpeaker` | Voice commands go through the same chat turn as typed text; the reply is shown and spoken. |
| Speech | `Application/Voice/SpokenReply` + `SentenceChunker` | Streamed text → sentences (Markdown removed) → Piper while the model is still writing → speaker. |
| Synthesis | `Infrastructure/Voice/Piper/PiperSpeechSynthesizer` | `piper.exe --output_raw`, text on stdin, 16-bit PCM on stdout. A standby process keeps the voice loaded so replies start faster. |
| Playback | `Infrastructure/Voice/Audio/NAudioPlayback` | `WasapiPlayer`, resampled to the device mix format. |

## Interruption
`Esc`, *Detener* or a new turn cancel the token: the Piper process is killed and the player stops and clears its buffer.
Measured: < 300 ms in unit tests (`SpokenReplyTests`, `ChatVoiceTurnTests`) and against the real Piper process (`SpeechLoopbackTests.SynthesisSession_CanBeInterruptedQuickly`).
Barge-in by voice while VIERNES speaks is not enabled: without echo cancellation the assistant would hear itself.
NAudio 3.3 exposes Windows 11 acoustic echo cancellation (`WithEchoCancellationReferenceEndpoint`); evaluate in Phase 6.

## Privacy
- Microphone **off by default**; the button shows its state and the tooltip says what it does.
- Audio lives only in memory buffers; it is never stored or sent anywhere. Piper output goes through a pipe, not a file.
- Logs keep only durations and whether the wake word/command was detected, never the text (`VoiceViewModel.LogUtterance`).

## Failures shown to the user
| Situation | Behaviour |
|---|---|
| No microphone / no permission | Banner with the Windows privacy setting to check; listening stays off. |
| Microphone unplugged while listening | Listening stops, banner asks to reconnect. |
| Whisper model missing | Banner with the folder; microphone does not start. Status tab shows "Falta el modelo". |
| Piper or voice missing, no speaker | The reply is still written; banner explains why it was not spoken. |
| Saved device no longer exists | Falls back to the Windows default device. |

## Installed assets (per user, outside the repository)
```
%LOCALAPPDATA%\Viernes\
  models\whisper\ggml-small.bin (default), ggml-silero-v6.2.0.bin (+ optional ggml-large-v3-turbo-q5_0.bin for `Whisper:Model` and the benchmark)
  piper\piper.exe (+ espeak-ng-data, DLLs) from rhasspy/piper 2023.11.14-2
  voices\es_MX-claude-high.onnx + .onnx.json
```
Hashes and licenses: `docs/DEPENDENCIES.md`. `es_MX-ald-medium` was evaluated and removed: it does not work with the 2023 Piper binary (its config needs Piper 1.5).

## Settings (`settings.json`)
`Voice` (devices, thresholds, timeouts), `Whisper` (model file name, `CpuModel` fallback, VAD file, `UseGpu`, threads, prompt), `Piper` (executable path, voice, pace).
File names are validated as plain names inside the data folders, so settings cannot point to arbitrary paths.
The microphone is chosen under the microphone button (or in the *Voz* tab); a choice is applied and saved at once and restarts listening.
Muted Windows microphones are marked "(silenciado)" and starting to listen on one shows a clear error instead of silently hearing nothing.

## GPU
Whisper.net tries CUDA, then Vulkan, then CPU. `Whisper.net.Runtime.Cuda` needs the CUDA 13 runtime (`cudart64_13.dll`, `cublas64_13.dll`), usually absent;
`Whisper.net.Runtime.Vulkan` only needs the GPU driver, so it is what normally runs.
Vulkan compiles its shaders on the first transcription (8–19 s), so `PrepareAsync` warms up with one second of silence while the UI shows "Cargando el modelo de voz…".
Turning the microphone off frees the model (measured: private memory 1.1 GB → 0.26 GB, GPU 586 MB → 38 MB); turning it on again takes about 2–3 s.
Changing the microphone keeps the model, because listening restarts at once.
The default model is `ggml-small.bin`: on the GPU it is as correct on short commands as large-v3-turbo and uses less VRAM; `Whisper:Model` can switch to turbo.
When `Model` is a large model and only the CPU loads, `CpuModel` (`ggml-small.bin`) replaces it.

Measured on the development machine (20 threads, NVIDIA 8 GB), phrase "Viernes, ¿qué hora es?" (2.1 s), warm:

| Model | CPU (16 threads) | Vulkan | Text |
|---|---|---|---|
| base (removed) | ~0.9 s | — | wrong ("Bienes, que lo da eso") |
| small | ~2.5 s | ~0.25 s | correct |
| large-v3-turbo q5_0 | ~12.5 s | ~0.5 s | correct |

The benchmark reports which runtime was loaded.

## Benchmark
`tests/Viernes.VoiceBenchmark` (developer tool, not shipped) synthesizes 35 phrases with Piper at two paces and three noise levels and plays them through the real `VoiceListener`.
Results: `docs/VOICE_BENCHMARK.md` (run 2026-12-13, Vulkan). 20 wake phrases + 15 others × 6 conditions (2 paces × noise 0 / 0.01 / 0.02 RMS):

| Model | Activation | False activation | Command WER | Mean latency |
|---|---|---|---|---|
| small (GPU, default) | 87–90 % | 0 % | 10 % | ~330 ms |
| large-v3-turbo q5_0 (GPU) | 94–97 % | 0 % | 8 % | ~610 ms |

Small varies a few points between runs (GPU results are not bit-exact). Fixes that came from the benchmark:
- The noise floor is now the quietest frame of the last ~3 s. Before, noise louder than `MinSpeechLevel` from the start was taken for
  endless speech and nothing was ever cut out: 0 % activation with noise 0.02 (now 75–95 %).
- "Vienes" (one letter from "viernes") is excluded from the fuzzy wake-word match; it caused every false activation.

Interruption of a spoken reply measured < 300 ms (integration test).
Piper first audio: ~750–860 ms cold process, ~250–300 ms with the warm standby process. Generated speech is cleaner than a real voice, so the activation rate is an upper bound; it must be confirmed with real voices.

```
dotnet run -c Release --project tests/Viernes.VoiceBenchmark -- docs/VOICE_BENCHMARK.md
```

## Date and time
The language model has no clock: `ConversationService` appends the local date and time to the system prompt on every turn.

## Tests
- Unit (no audio hardware): segmenter, VAD, wake word, sentence chunker, listener, spoken reply, chat voice turns, voice view model, option validation.
- Integration (skipped when assets are missing): Piper speaks → Whisper recognises the wake word and command; silence produces no text; Piper interruption.
