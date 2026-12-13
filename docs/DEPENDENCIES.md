# Dependency inventory (internal, living document)

Every package in `Directory.Packages.props` and every external tool/model must be listed here.
Status: development. Final public version is prepared in Phase 7.

## NuGet packages

| Package | Version | Used by | Source | License |
|---|---|---|---|---|
| CommunityToolkit.Mvvm | 8.4.2 | Viernes.App (MVVM source generators) | nuget.org (Microsoft / .NET Foundation) | MIT |
| Microsoft.Extensions.Hosting | 10.0.16 | Viernes.App (DI, configuration, logging abstractions) | nuget.org (Microsoft) | MIT |
| Serilog.Extensions.Hosting | 10.0.0 | Viernes.App (logging provider) | nuget.org (Serilog) | Apache-2.0 |
| Serilog.Sinks.File | 8.0.0 | Viernes.App (rolling log files) | nuget.org (Serilog) | Apache-2.0 |
| Serilog.Formatting.Compact | 3.1.0 | Viernes.App (JSON log format) | nuget.org (Serilog) | Apache-2.0 |
| xunit.v3 | 4.0.4 | Tests only | nuget.org (xunit) | Apache-2.0 |

WPF Fluent dark theme (`PresentationFramework.Fluent`) ships with the .NET Desktop Runtime (MIT); no extra package.

## Toolchain

| Tool | Version | Source | License |
|---|---|---|---|
| .NET SDK | 10.0.400 (pinned in `global.json`, rollForward latestFeature) | dotnet.microsoft.com | MIT |
| Git | 2.45+ | git-scm.com | GPL-2.0 (tool only, not distributed) |

## External runtimes, models and voices

| Component | Version | Source | License | Distributed with VIERNES |
|---|---|---|---|---|
| Ollama | 0.40.22 (installed by the user, Phase 2) | ollama.com / github.com/ollama/ollama | MIT | No, installed by the user |
| qwen3:4b-instruct (primary, Q4_K_M, 2.5 GB) | tag `qwen3:4b-instruct` | Ollama library | Apache-2.0 (checked with `ollama show --license`) | No |
| qwen3:1.7b (fallback, Q4_K_M, 1.4 GB) | tag `qwen3:1.7b` | Ollama library | Apache-2.0 (checked with `ollama show --license`) | No |

Planned: Whisper ggml models and Piper voices (Phase 4).

## Audit

`dotnet list package --vulnerable --include-transitive` — last run: 2026-12-13 (Phase 3), no vulnerable packages.
