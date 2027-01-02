# BEYOND THE GATE

A Windows desktop workspace for English learning and IELTS-focused practice. The current development line is the **1.0.0 preview / 1.0 foundation** branch; the stable GitHub Release remains **v0.9.2** until the 1.0 release gates are complete.

## What is included

- **World Atlas** — interactive country map with progress-based discovery, higher-detail Natural Earth 1:50m country geometry and a separate crisp boundary layer. Geographic data is downloaded on first use and cached locally.
- **Vocabulary** — 34 bundled thematic JSON packs with 600 unique curated entries, plus a personal collection, category filters, search, examples, synonyms and collocations. Review progress is stored separately from the curated vocabulary content.
- **Grammar Path** — twelve rule-first lessons: Present Simple, Past Simple, Articles, Subject–verb agreement, Present Perfect, Passive Voice, Future forms, Relative clauses, Complex sentences, Inversion, Singular and plural nouns, and Collocations. Each lesson explains the rule and form, gives use cases and translated examples, highlights common mistakes, then opens a three-question knowledge check. Learners can return to the rule while practising.
- **IELTS Reading** — original practice passage, answer checking, explanations and paragraph-level evidence.
- **IELTS Listening** — original practice script played through an installed Windows English speech voice. This is synthetic practice audio, not an official IELTS recording.
- **IELTS Writing Academic** — Task 1 report and Task 2 essay practice, separate local drafts, word targets and timers. Optional AI feedback is learning guidance, not an official band score.
- **IELTS Speaking** — Parts 1–3, preparation/recording timers, local audio recording and playback, plus optional local Windows speech recognition. The generated transcript can be edited or entered manually before requesting feedback.
- **AI Learning Coach** — optional user-configured Chat Completions provider. Vocabulary and IELTS exercises can send contextual prompts for explanations or feedback.

## Platform and requirements

- Windows desktop application built with WPF on **.NET 10**.
- Release target: **Windows x64**, self-contained single-file application and a separate updater.
- Core vocabulary, grammar checks, draft storage and progress tracking run locally.
- Internet is needed for the initial World Atlas data download and for any remote AI request. The map data is cached after download.

## AI provider and privacy

AI is optional. The learner supplies the HTTPS Chat Completions endpoint, model name and API key in the AI Learning Coach settings.

- The API key is protected for the current Windows user with Windows DPAPI; it is not embedded in the application.
- Remote requests are user-initiated. The prompt text shown or submitted by the learner is sent to the configured provider. Do not send sensitive or unrelated personal information.
- Provider responses are bounded to 1 MiB and checked for the expected Chat Completions response shape.
- AI feedback is educational guidance. It does not issue official IELTS results or examiner-certified band scores.
- The current implementation does not include local-model inference, an AI chat-history manager, or a provider-neutral orchestration layer.

## Local data

Application data is stored under:

`%LOCALAPPDATA%\BeyondTheGate\`

- `progress.json` — vocabulary, grammar, map and IELTS progress, drafts and practice history.
- `progress.json.bak` — the previous valid progress profile, retained during normal saves.
- `progress.json.corrupt-*` — preserved copies when a damaged profile is recovered.
- `ai-settings.json` — endpoint/model settings and the DPAPI-protected API key.
- `SpeakingRecordings\` — local WAV recordings.
- `MapData\` — cached geographic data.
- `update.log` — updater diagnostics.

The updater bootstrap executable is downloaded with a separate SHA-256 manifest and verified before it is launched. The update ZIP is independently verified before extraction.
The updater does not package or intentionally replace the user's Local AppData data. It creates a separate file-level backup of the installation folder before copying an update.

## Build and test on Windows

Install the .NET 10 SDK, then build the application and updater:

```powershell
dotnet restore .\BEYOND_THE_GATE_2D\BEYOND_THE_GATE.csproj
dotnet build .\BEYOND_THE_GATE_2D\BEYOND_THE_GATE.csproj -c Release --no-restore
dotnet restore .\BEYOND_THE_GATE_2D_Updater\BEYOND_THE_GATE.Updater.csproj
dotnet build .\BEYOND_THE_GATE_2D_Updater\BEYOND_THE_GATE.Updater.csproj -c Release --no-restore
dotnet test .\BEYOND_THE_GATE_2D.Tests\BEYOND_THE_GATE_2D.Tests.csproj -c Release
```

The automated test project currently contains 82 passing tests covering progress-file migration/recovery, backup retention, vocabulary pack loading and content completeness, AI endpoint and request policies, release-version comparison, release-asset URL validation, updater bootstrap checksums, archive validation and startup-health signalling.

## CI, preview packages and releases

The Windows CI workflow runs on pull requests and pushes to `main` or `feature/btg-1.0-foundation`. It restores and builds the app and updater, runs the automated tests, publishes a self-contained Windows x64 preview ZIP, verifies its root executables, 34 vocabulary packs, 600 unique vocabulary entries and SHA-256 checksum, then uploads the preview artifact. Each pull-request and feature-branch push creates a uniquely named preview artifact. This avoids concurrent runs overwriting or deleting one another's downloads; artifacts are retained for seven days.

The stable release workflow:
1. Accepts semantic version tags such as `v1.0.0`, or a manual release run dispatched from `main`.
2. Rejects a tag unless its commit is reachable from `main`.
3. Runs automated tests before publishing.
4. Builds the self-contained app and updater, validates the ZIP and checksum, and publishes the release assets plus `latest.json`.

A preview artifact is not a stable GitHub Release. Do not create the `v1.0.0` tag until the PR is reviewed and merged and the Windows installation/update checks have been completed.

## Current release limitations

The CI pipeline verifies compilation, automated tests and package assembly. It cannot replace a real Windows desktop acceptance test. Before 1.0.0 is declared ready, verify normal launch, microphone availability, speech synthesis/transcription, progress persistence, map behavior and a full update/rollback cycle on a Windows machine.
