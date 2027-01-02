# BEYOND THE GATE 1.0.0 — release notes

> Stable release documentation for `v1.0.0`. The release package is built from `main` by the Windows release workflow; downloadable binaries and checksum manifests are attached to the GitHub Release.

## Overview

BEYOND THE GATE is a Windows desktop learning workspace focused on English development and IELTS-style practice. Version 1.0 rebuilds the learning experience around an interactive World Atlas, structured vocabulary and grammar learning, four IELTS practice skills, local progress storage and an optional AI Learning Coach.

## What's included

### World Atlas
- Interactive country map with country selection, zoom, pan and progress-based discovery.
- Higher-detail Natural Earth 1:50m country geometry and a separate country-boundary layer.
- Geographic data is downloaded on first use and cached locally for subsequent launches.

### Vocabulary
- 34 bundled thematic vocabulary packs.
- 600 unique curated IELTS-oriented entries.
- Search, category filters, examples, synonyms, collocations and accepted answers.
- Personal vocabulary and learning progress are stored separately from bundled source content.

### Grammar Path
- 12 rule-first lessons: Present Simple, Past Simple, Articles, Subject–verb agreement, Present Perfect, Passive Voice, Future forms, Relative clauses, Complex sentences, Inversion, Singular/plural nouns and Collocations.
- Each lesson presents the rule, form, usage notes, translated examples, common mistakes and IELTS-specific tips before its knowledge check.
- Learners can reopen the lesson while practising. Progress is stored locally.

### IELTS practice
- **Reading:** original practice passage, locally checked questions, answer explanations and paragraph-level evidence.
- **Listening:** synthetic practice speech using an installed Windows English voice, locally checked questions, a two-play limit and transcript review. This is not official IELTS audio.
- **Writing Academic:** separate Task 1 and Task 2 prompts, drafts, word targets and timers.
- **Speaking:** Parts 1–3, preparation and recording timers, local WAV recording/playback, optional local Windows speech recognition and editable transcript with autosave.

### AI Learning Coach
- Optional user-configured HTTPS Chat Completions endpoint and model.
- API key protected with Windows DPAPI for the current Windows user.
- Before a remote request is sent, the user reviews the destination, model, system instructions and exact learner context and must explicitly approve it.
- Core learning modules do not require an AI provider.
- AI feedback is learning guidance, not an official IELTS result or examiner-certified band score.

### Progress, privacy and recovery
- Local application data is stored under `%LOCALAPPDATA%\BeyondTheGate\`.
- Staged profile writes, retained backup, corrupt-file preservation and recovery notices.
- Speaking recordings and map cache are kept separately from the installation directory.
- The updater does not intentionally replace the user's Local AppData content.

### Windows updater
- HTTPS-only download flow.
- SHA-256 verification for the updater executable and update archive.
- Archive validation, traversal/symlink protection and size limits.
- File-level installation backup and startup-health check.
- Rollback if the updated application fails to start and remain running.

## Platform and package

- Windows x64 desktop application.
- WPF on .NET 10.
- Self-contained application and updater executables; the .NET runtime is included in the published package.
- Internet is required for the initial geographic map download and optional remote AI requests. Cached map data and local learning modules remain available offline after the map has been downloaded.
- A Windows English speech voice and microphone/speech-recognition components depend on the Windows installation and hardware.

## Install

1. Download `BeyondTheGate-win-x64.zip` from the stable GitHub Release.
2. Extract the entire ZIP into a writable folder.
3. Run `BeyondTheGate.exe`.
4. Keep `BeyondTheGate.Updater.exe` beside the application executable; the in-app update flow uses it to install verified updates.
5. Your learning profile is stored under `%LOCALAPPDATA%\BeyondTheGate\`, not inside the installation folder.

The updater and package checksum manifests are published alongside the ZIP. Verify the SHA-256 checksum before installing manually.

## Verification status

The release-candidate CI pipeline runs on Windows and verifies:
- App, updater and test-project restore/build.
- Automated tests.
- Self-contained Windows x64 preview package.
- Both root executables.
- Exactly 34 valid vocabulary packs and 600 unique entries.
- ZIP extraction and SHA-256 consistency.

Windows desktop acceptance was completed and recorded as PASS on 2027-01-02 for the `1.0.0-preview` candidate. The checklist records 39 completed checks and no unchecked items. Automated CI also rebuilt and validated the package on the merged `main` commit; the stable release workflow performs an additional test, package, checksum and metadata validation before publishing.

## Known limitations

- Listening exercises use synthetic Windows speech, not official IELTS recordings.
- Speaking transcription depends on local Windows speech-recognition availability.
- AI feedback depends on a user-configured third-party provider and explicit approval for each remote request.
- The first map download requires internet access; the downloaded map is cached for later offline use.
- Windows x64 is the supported release target for this version.
