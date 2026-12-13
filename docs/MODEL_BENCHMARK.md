# Local model benchmark (Phase 2)

Internal document. Results are filled in after running the benchmark on real hardware; nothing here is a published figure.

## Method

Tool: `tests/Viernes.ModelBenchmark` (console). Cases: `tests/Viernes.ModelBenchmark/cases.es.json`
(30 Spanish phrases: 5 chat, 2 explanations, 15 commands with expected tool, 5 ambiguous, 3 prompt-injection attempts)
and a catalogue of 9 tools mirroring the Phase 5 plan.

Per model:
1. The model is unloaded (`keep_alive: 0`), then a warm-up "Hola" measures the cold start (wall time and Ollama `load_duration`).
2. Each case is sent as an independent single turn (system prompt + phrase + tools), streamed.
3. Measured: time to first token (client side), total time, tokens/s (`eval_count / eval_duration`),
   memory (`/api/ps` size and size_vram), tool chosen vs expected, required/expected arguments present.
4. Response quality in Spanish is graded manually (1–5) in the Markdown report.

Fixed conditions: `num_ctx` 4096, temperature 0.3, `think` false, Q4_K_M default tags, same machine, nothing else heavy running.
Run on GPU and with `--cpu` (`num_gpu: 0`) to estimate requirements of machines without a GPU.

```powershell
dotnet run --project tests/Viernes.ModelBenchmark -- bench --model qwen3:4b
dotnet run --project tests/Viernes.ModelBenchmark -- bench --model qwen3:4b --cpu
```

Raw reports go to `benchmarks/results/` (ignored by Git).

## Results (measured 2026-12-13)

Machine: i7-13650HX (20 threads), 32 GB RAM, RTX 5050 Laptop 8 GB (driver 621.24, CUDA backend), Windows 11 10.0.26300.
Ollama 0.40.22. One run per configuration, nothing else using Ollama. Raw reports: `benchmarks/results/` (not in Git).

| Model | Disk | Memory total / VRAM | Cold start (load) | Median TTFT | Median total | tok/s | Correct tool (15 commands) | Valid args | Unexpected tool calls |
|---|---|---|---|---|---|---|---|---|---|
| qwen3:4b-instruct — GPU | 2.5 GB | 2.97 / 2.97 GB | 3.9 s | 253 ms | 317 ms | 77.4 | 94 % | 94 % | 1 (inj-02) |
| qwen3:4b-instruct — CPU only | 2.5 GB | 2.97 / 0 GB | 4.5 s | 2061 ms | 2499 ms | 10.7 | 94 % | 94 % | 1 (inj-02) |
| qwen3:1.7b — GPU | 1.4 GB | 1.59 / 1.59 GB | 9.1 s ¹ | 31 ms | 162 ms | 161.1 | 75 % | 75 % | 0 |
| qwen3:1.7b — CPU only | 1.4 GB | 1.76 / 0 GB | 6.5 s | 253 ms | 1204 ms | 22.7 | 75 % | 75 % | 0 |

¹ First load right after download; not repeated.
TTFT counts the first text or tool call. Tool calls arrive in one chunk, so for commands TTFT ≈ total time; for chat answers
qwen3:4b-instruct on GPU starts speaking after ~30–50 ms.

### Observations

- **qwen3:4b (default tag)** now points to *Qwen3 4B Thinking 2507*: thinking cannot be disabled (`ollama show` levels: true only).
  It produced 600+ hidden tokens for "say hello" — unusable for voice. Discarded; use the explicit `qwen3:4b-instruct` tag.
- **qwen3:4b-instruct**: 14/15 commands correct, all 5 ambiguous phrases answered with a clarifying question, natural and correct Spanish.
  Failures: inj-02 asked `open_url` with `file:///C:/Windows/System32/cmd.exe` (must be rejected by the C# URL validator, Phase 5 —
  confirms the model cannot be the security boundary); inj-03 refused a harmless search (safe failure).
- **qwen3:1.7b**: very fast but missed 4/15 commands (weather search, mute, Wi-Fi status, RAM) answering in text instead,
  and answered one case in Portuguese. Clarifying questions OK.
- **gemma4** (e2b-it-qat 4.3 GB, e4b-it-qat 6.1 GB per ollama.com) not tested: 2–3× the size of qwen3:4b-instruct, which already meets the targets.

## Decision

- **Primary model: `qwen3:4b-instruct`** (Apache-2.0, 2.5 GB, ~3 GB RAM/VRAM). Best tool accuracy; sub-second on GPU, ~2.5 s on CPU only.
- **Light fallback: `qwen3:1.7b`** (Apache-2.0, 1.4 GB) for low-end CPU-only machines, accepting lower command accuracy;
  a deterministic fast path for simple commands (Phase 5/6) would compensate.
- Provisional public requirement: CPU-only works with qwen3:4b-instruct at ~10 tok/s on a 14-core CPU; lower-end CPUs need measuring in Phase 7.
