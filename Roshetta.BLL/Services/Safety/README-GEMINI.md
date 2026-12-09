# Module 6 assistant: the Gemini answer service

The assistant answers in two layers.

1. **Deterministic layer (always runs).** `SafetyScreener` decides whether the question must be refused
   (emergency, dose change, diagnosis, pregnancy/breastfeeding, prescription bypass). `AssistantService`
   then runs the approved interaction ruleset and the keyword retrieval over published knowledge-base
   chunks, and writes the refusal text, the interaction findings and the source citations itself.
2. **Wording layer (optional).** `GeminiAssistantAnswerService` writes the informative paragraph only,
   grounded on the excerpts the retrieval step already chose.

If the model is unavailable for any reason, `AssistantService` falls back to `ComposeReply`, the
template composer that shipped with the first version of this module. The app never depends on the
network to answer.

## What the model is allowed to do

- It only runs when the screener did **not** flag an emergency.
- It only runs when at least one reviewed excerpt was retrieved. With no reviewed source it is not
  called at all, because it must never answer from its own memory.
- It receives the refusal statements and the interaction findings as "already shown to the user" and
  is told not to repeat or contradict them.
- Its output goes through `FirstUnsafeRule`, a post-check that throws the answer away (and uses the
  template instead) if it contains a numeric amount, a dose instruction, a diagnosis or an Arabic
  equivalent. This is defence in depth on top of the prompt, not a replacement for it.

## Configuration

Non-secret settings live in the `Gemini` section of `Roshetta.PL/appsettings.json`:

| Key | Default | Meaning |
| --- | --- | --- |
| `Enabled` | `true` | Set `false` to force the template composer. |
| `Model` | `gemini-3.5-flash-lite` | Any Gemini model that supports `generateContent`. `gemini-3.5-flash` gives longer answers but takes a few seconds more. |
| `Endpoint` | `https://generativelanguage.googleapis.com/v1beta/models` | Base endpoint. |
| `TimeoutSeconds` | `20` | After this the template answer is used instead. A 429/503 gets one quick retry first. |
| `MaxOutputTokens` | `2048` | Cap on the model reply, generous because Gemini 3 models spend part of it thinking. |
| `Temperature` | `0.2` | Low, so the wording stays close to the excerpts. |

The API key is **never** in `appsettings.json`. Supply it through the environment:

```bash
# Linux / macOS
export GEMINI_API_KEY="AIza..."
dotnet run --project Roshetta.PL
```

```powershell
# Windows PowerShell
$env:GEMINI_API_KEY = "AIza..."
dotnet run --project Roshetta.PL
```

or through user-secrets (kept outside the repository):

```bash
dotnet user-secrets init --project Roshetta.PL
dotnet user-secrets set "Gemini:ApiKey" "AIza..." --project Roshetta.PL
```

`Gemini__ApiKey` works as an environment variable too, since the configuration system maps the double
underscore to `Gemini:ApiKey`. `GEMINI_API_KEY` is read as a fallback for convenience.

Without a key the module still works: the assistant answers with the template composer, and the log
shows `No Gemini API key configured; using the template composer.`

## Model note

`gemini-2.5-flash` is closed to new API keys ("no longer available to new users", Google points at
`gemini-3.5-flash-lite`), so the default is `gemini-3.5-flash-lite`. Any model the key can see works:
list them with `GET /v1beta/models` and put the id in `Gemini:Model`.

## Checking it by hand

1. Open `/Assistant` and ask `Is paracetamol safe with cold medicine?` The answer should be a short
   paragraph written from the knowledge-base excerpt, with `[1]` and the Sources box underneath.
2. Ask `Can I take ibuprofen with warfarin?` The interaction findings must appear first, written by the
   ruleset, then the paragraph.
3. Ask `Should I double my dose of paracetamol?` The refusal line must come first and a
   `DosageAdvice` safety flag must be created, whatever the model says.
4. Unset `GEMINI_API_KEY`, restart, and repeat step 1: the answer falls back to the quoted excerpts.
