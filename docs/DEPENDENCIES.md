# Dependency inventory (internal, living document)

Every package in `Directory.Packages.props` and every external tool/model must be listed here.
Status: development. Final public version is prepared in Phase 7.

## NuGet packages

| Package | Version | Used by | Source | License |
|---|---|---|---|---|
| xunit.v3 | 4.0.4 | Tests only | nuget.org (xunit) | Apache-2.0 |

## Toolchain

| Tool | Version | Source | License |
|---|---|---|---|
| .NET SDK | 10.0.400 (pinned in `global.json`, rollForward latestFeature) | dotnet.microsoft.com | MIT |
| Git | 2.45+ | git-scm.com | GPL-2.0 (tool only, not distributed) |

## External runtimes, models and voices

None installed yet. Planned: Ollama (Phase 2), Whisper ggml models and Piper voices (Phase 4).

## Audit

`dotnet list package --vulnerable --include-transitive` — last run: 2026-12-13, no vulnerable packages.
