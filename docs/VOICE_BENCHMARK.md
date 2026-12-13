# Benchmark de voz (2026-12-13)

210 clips generados con Piper `es_MX-claude-high` (2 ritmos × 3 niveles de ruido), procesados por el `VoiceListener` real.
Activación = frases con palabra clave que produjeron un comando. Falsa activación = frases sin palabra clave que produjeron uno.

| Modelo | Disp. | Runtime | Carga | Activación | Falsas act. | WER comando | Comando exacto | Latencia media | Latencia p95 |
|---|---|---|---|---|---|---|---|---|---|
| `ggml-small.bin` | GPU | Vulkan | 1273 ms | 87 % | 0 % | 10 % | 56 % | 345 ms | 378 ms |
| `ggml-large-v3-turbo-q5_0.bin` | GPU | Vulkan | 1208 ms | 97 % | 0 % | 8 % | 71 % | 626 ms | 663 ms |

## Activación por condición

| Modelo | Disp. | ritmo 0.85, ruido 0.00 | ritmo 0.85, ruido 0.01 | ritmo 0.85, ruido 0.02 | ritmo 1.15, ruido 0.00 | ritmo 1.15, ruido 0.01 | ritmo 1.15, ruido 0.02 |
|---|---|---|---|---|---|---|---|
| `ggml-small.bin` | GPU | 95 % | 95 % | 95 % | 85 % | 75 % | 75 % |
| `ggml-large-v3-turbo-q5_0.bin` | GPU | 100 % | 95 % | 90 % | 95 % | 100 % | 100 % |

Piper, primer audio de una frase: proceso en frío 753 ms, proceso precalentado 244 ms.

## Errores (frase → transcripción)

**`ggml-small.bin` GPU**: 15 mostrados
- no activó (ritmo 0.85, ruido 0.01): «Viernes, ¿cuánto es quince por ocho?» → «¿Cuánto es 15 por 8?»
- no activó (ritmo 0.85, ruido 0.02): «Viernes, ¿cuánto es quince por ocho?» → «¿Cuánto es 15 por 8?»
- no activó (ritmo 0.85, ruido 0.00): «Hola Viernes, traduce buenos días al inglés.» → «Pola Viernes, traduce buenos días al inglés.»
- no activó (ritmo 1.15, ruido 0.02): «Viernes, ¿qué hora es?» → «Vienes. ¿Qué el hora es?»
- no activó (ritmo 1.15, ruido 0.01): «Oye Viernes, ¿cómo estará el clima mañana?» → «Hoy, viernes, ¿cómo estará el clima mañana?»
- no activó (ritmo 1.15, ruido 0.02): «Oye Viernes, ¿cómo estará el clima mañana?» → «Hoye, viernes, ¿cómo estará el clima mañana?»
- no activó (ritmo 1.15, ruido 0.00): «Hola Viernes, cuéntame un chiste corto.» → «¡Pola Viernes! Cuéntame un chiste corto.»
- no activó (ritmo 1.15, ruido 0.00): «Oye Viernes, abre YouTube.» → «Hoy de viernes, abre Youtube.»
- no activó (ritmo 1.15, ruido 0.01): «Oye Viernes, abre YouTube.» → «Hoy de viernes, abre Youtube.»
- no activó (ritmo 1.15, ruido 0.02): «Oye Viernes, abre YouTube.» → «Hoy de viernes, abre Youtube.»
- no activó (ritmo 1.15, ruido 0.01): «Viernes, ¿cuál es la capital de Colombia?» → «¿Cuál es la capital de Colombia?»
- no activó (ritmo 1.15, ruido 0.02): «Viernes, ¿cuál es la capital de Colombia?» → «¿Cuál es la capital de Colombia?»
- no activó (ritmo 1.15, ruido 0.00): «Hola Viernes, silencia el sonido.» → «¡Pola Viernes, silencia el sonido!»
- no activó (ritmo 1.15, ruido 0.01): «Hola Viernes, silencia el sonido.» → «¡Pola Viernes! Silencia el sonido.»
- no activó (ritmo 1.15, ruido 0.01): «Viernes, ¿cuánto es quince por ocho?» → «¿Cuánto es 15 por 8?»

**`ggml-large-v3-turbo-q5_0.bin` GPU**: 4 mostrados
- no activó (ritmo 0.85, ruido 0.02): «Viernes, ¿qué hora es?» → «¿Qué hora es?»
- no activó (ritmo 0.85, ruido 0.01): «Viernes, cierra el bloc de notas.» → «Cierra el blog de notas.»
- no activó (ritmo 0.85, ruido 0.02): «Viernes, ¿qué día es hoy?» → «¿Qué día es hoy?»
- no activó (ritmo 1.15, ruido 0.00): «Hola Viernes, silencia el sonido.» → «Pola Viernes, silencia el sonido,»
