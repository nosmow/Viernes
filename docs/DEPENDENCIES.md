# Dependency inventory (internal, living document)

Every package in `Directory.Packages.props` and every external tool/model must be listed here.
Status: development (Phase 7: installer). Final public version after the creator's approval.

VIERNES license: MIT (`LICENSE`). Compatible with every distributed dependency (MIT and Apache-2.0); GPL components (espeak-ng inside Piper) are not distributed or linked. Notices for distributed components: `THIRD-PARTY-NOTICES.md`, copied into the app folder and installer.

## NuGet packages

| Package | Version | Used by | Source | License |
|---|---|---|---|---|
| CommunityToolkit.Mvvm | 8.4.2 | Viernes.App (MVVM source generators) | nuget.org (Microsoft / .NET Foundation) | MIT |
| Microsoft.Extensions.Hosting | 10.0.16 | Viernes.App (DI, configuration, logging abstractions) | nuget.org (Microsoft) | MIT |
| Serilog.Extensions.Hosting | 10.0.0 | Viernes.App (logging provider) | nuget.org (Serilog) | Apache-2.0 |
| Serilog.Sinks.File | 8.0.0 | Viernes.App (rolling log files) | nuget.org (Serilog) | Apache-2.0 |
| Serilog.Formatting.Compact | 3.1.0 | Viernes.App (JSON log format) | nuget.org (Serilog) | Apache-2.0 |
| NAudio | 3.3.0 | Viernes.Infrastructure (WASAPI capture/playback, resampling) | nuget.org (Mark Heath, naudio.github.io) | MIT |
| Whisper.net | 1.9.1 | Viernes.Infrastructure (whisper.cpp bindings, Silero VAD) | nuget.org (sandrohanea/whisper.net) | MIT |
| Whisper.net.Runtime | 1.9.1 | Native whisper.cpp CPU libraries (only win-x64 is copied to the output, see `Directory.Build.targets`) | nuget.org (sandrohanea/whisper.net) | MIT |
| Whisper.net.Runtime.Vulkan | 1.9.1 | Native Vulkan library; GPU recognition with only the graphics driver (win-x64 only in the output, 58 MB) | nuget.org (sandrohanea/whisper.net) | MIT |
| Microsoft.Extensions.AI.Abstractions | 10.2.0 (transitive, Whisper.net) | — | nuget.org (Microsoft) | MIT |
| Velopack | 1.2.161 | Viernes.App (install/update hooks in `Program.Main`), Viernes.Infrastructure (manual update check) | nuget.org (velopack/velopack) | MIT |
| xunit.v3 | 4.0.4 | Tests only | nuget.org (xunit) | Apache-2.0 |

`Whisper.net.Runtime.Cuda` was removed in Phase 6: it needs the CUDA 13 runtime, which is usually absent, and added 312 MB to the output. Vulkan covers NVIDIA, AMD and Intel GPUs; the CPU is the fallback.

WPF Fluent dark theme (`PresentationFramework.Fluent`) ships with the .NET Desktop Runtime (MIT); no extra package.

## Toolchain

| Tool | Version | Source | License |
|---|---|---|---|
| .NET SDK | 10.0.400 (pinned in `global.json`, rollForward latestFeature) | dotnet.microsoft.com | MIT |
| Git | 2.45+ | git-scm.com | GPL-2.0 (tool only, not distributed) |
| vpk (Velopack CLI) | 1.2.161 (local tool, `dotnet-tools.json`) | nuget.org (velopack/velopack) | MIT (build tool only; its Update.exe/Setup stub ship inside the installer, MIT) |

## External runtimes, models and voices

| Component | Version | Source | License | Distributed with VIERNES |
|---|---|---|---|---|
| Ollama | 0.40.22 (installed by the user, Phase 2) | ollama.com / github.com/ollama/ollama | MIT | No, installed by the user |
| qwen3:4b-instruct (primary, Q4_K_M, 2.5 GB) | tag `qwen3:4b-instruct` | Ollama library | Apache-2.0 (checked with `ollama show --license`) | No |
| qwen3:1.7b (fallback, Q4_K_M, 1.4 GB) | tag `qwen3:1.7b` | Ollama library | Apache-2.0 (checked with `ollama show --license`) | No |
| Whisper `ggml-large-v3-turbo-q5_0.bin` (optional, more accurate, 574 MB) | SHA-256 `394221709cd5ad1f40c46e6031ca61bce88931e6e088c188294c6d5a55ffa7e2` | huggingface.co/ggerganov/whisper.cpp | MIT (OpenAI weights) | No, downloaded to `%LOCALAPPDATA%\Viernes\models\whisper` |
| Whisper `ggml-small.bin` (default, 488 MB) | SHA-256 `1be3a9b2063867b937e64e2ec7483364a79917e157fa98c5d94b5c1fffea987b` | same | MIT | No, downloaded to `%LOCALAPPDATA%\Viernes\models\whisper` |
| Silero VAD `ggml-silero-v6.2.0.bin` (0.9 MB) | SHA-256 `2aa269b785eeb53a82983a20501ddf7c1d9c48e33ab63a41391ac6c9f7fb6987` | huggingface.co/ggml-org/whisper-vad | MIT (Silero VAD) | No |
| Piper `piper_windows_amd64.zip` | release `2023.11.14-2`, SHA-256 `f3c58906402b24f3a96d92145f58acba6d86c9b5db896d207f78dc80811efcea` (computed, not published) | github.com/rhasspy/piper (archived 2025-10) | MIT (Piper) + bundled espeak-ng GPL-3.0 and onnxruntime MIT | No, separate download; run as an external process, never linked |
| Voice `es_MX-claude-high` (63 MB, 22 050 Hz) | SHA-256 `3ef40a71ea63852cd8ab7e6fa7d2ecdcfa67a0b47c9c48e3f10e02ee02083ea0` | huggingface.co/rhasspy/piper-voices | Repo MIT; MODEL_CARD dataset license Apache-2.0 | No |
| Voice `es_MX-ald-medium` (63 MB) | SHA-256 `6ca4b9bc22b3fa19792c212822186fa0f34cb73c1bdced6be83e4038aa946e10` | same | Repo MIT; dataset Unlicense | No. **Not usable** with Piper 2023 (config from Piper 1.5: multi-codepoint phonemes); evaluated and deleted |

Hashes of Hugging Face files match the published LFS SHA-256 (`X-Linked-ETag`).

First-use downloads (Phase 7, `Application/Setup/SetupCatalog.cs`): the setup window downloads Whisper small, Silero VAD,
Piper and the `es_MX-claude-high` voice (.onnx + .onnx.json, SHA-256 `1afc81f703c0e4cb3b4d7c0dca096b8b54a98806807f0170cf5eb5557723c12d`)
from addresses pinned to a commit (Hugging Face: whisper.cpp `5359861c`, whisper-vad `9ffd54a1`, piper-voices `787e2bde`) or
release tag (Piper `2023.11.14-2`). Only HTTPS to huggingface.co, hf.co, github.com and githubusercontent.com (every redirect
checked); size and SHA-256 must match or the file is discarded. The language model is downloaded by Ollama itself (`/api/pull`). Microsoft Defender scan of the Piper binaries is recommended before first use.

## Audit

`dotnet list package --vulnerable --include-transitive` — last run: 2026-12-13 (Phase 7, with Velopack), no vulnerable packages.
