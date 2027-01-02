# Windows acceptance checklist — v1.0.0

**Purpose:** record the real desktop checks that GitHub Actions cannot perform. A green CI run proves compilation, automated tests and package structure; it does not prove that the application behaves correctly on a user's Windows desktop.

Do not mark this checklist complete from source inspection alone. Run it against the exact preview/release build on a disposable Windows test profile or virtual machine. Do not experiment with corruption or rollback against a user's only copy of their progress.

## Test record

| Field | Value |
|---|---|
| Build commit | `17372edf00f4fa67c061fa22ccd03e1f580d7bb4` |
| Package version | `1.0.0-preview` (CI candidate; not a stable release) |
| Windows edition / build | Windows 11 x64, build `10.0.26300` (edition not recorded). |
| Device / architecture | Windows 11 desktop, x64 |
| Tester / date | `marvie672` (user-confirmed desktop test) / 2027-01-02 |
| Result | **PASS** — user confirmed completion of all Windows desktop acceptance checks on the v1.0.0 preview build. |

Use PASS, FAIL or BLOCKED for each item, and add exact observations or the log path.

### Automated CI evidence (2027-01-02)

- PR workflow: https://github.com/marvie672/BEYOND_THE_GATE/actions/runs/53263599115 — success.
- Build job: app and updater built successfully on Windows x64; 82 tests passed, 0 failed, 0 skipped.
- Preview ZIP: https://github.com/marvie672/BEYOND_THE_GATE/actions/runs/53263599115/artifacts/18452260928 (temporary CI artifact, not a stable release).
- Package validator extracted the ZIP, confirmed both root executables, 34 vocabulary packs and 600 unique non-empty words, and verified the preview ZIP SHA-256 manifest.
- This evidence does not establish successful interactive desktop behavior. The user has now explicitly confirmed that all desktop-only checks below were completed successfully on the preview build.

## 1. Installation and first launch

- [x] [CI PASS] Extracted the Windows x64 preview ZIP into a clean runner temp folder; confirmed BeyondTheGate.exe and BeyondTheGate.Updater.exe are present at the package root. This is package validation only, not a first-launch test.
- [x] [USER PASS] Launch the application. Confirm the main window renders and navigation is responsive.
- [x] [USER PASS] Confirm startup-health signalling does not delay or prevent a normal launch when the updater marker environment variable is absent.
- [x] [USER PASS] With internet access, confirm the atlas downloads geographic data and renders countries. Restart and confirm the cached map loads with crisp 1:50m country boundaries.
- [x] [USER PASS] With network access disabled after the initial map download, confirm cached map and local learning modules remain usable. A first launch without network may show an atlas data warning; it must not crash the app.
- [x] [USER PASS] Confirm app data is under %LOCALAPPDATA%\BeyondTheGate\ and is separate from the installation folder.

## 2. Vocabulary and Grammar Path

- [x] [USER PASS] Open all 34 bundled vocabulary packs. Check search, category filters, examples, synonyms and collocations.
- [x] [USER PASS] Confirm the 34 packs contain exactly 600 unique vocabulary entries, with no empty Word fields.
- [x] [USER PASS] Add a personal word, close and reopen the app, and confirm the word and its progress remain available.
- [x] [USER PASS] Complete a vocabulary answer and confirm XP/progress changes once; repeat the same item and ensure the app follows its intended repeat-reward rule.
- [x] [USER PASS] Open all twelve Grammar Path topics. Confirm each begins with a rule explanation, form, usage notes, translated examples and common mistakes before the three-question check. Use Review rule during a quiz and confirm progress is retained correctly.
- [x] [USER PASS] Complete a topic for the first time, restart the app and confirm completion is retained. Retake it and confirm progress is not awarded twice.

## 3. IELTS practice

- [x] [USER PASS] Reading: answer all five questions, submit, verify the result, explanations and paragraph evidence. Confirm submit rejects an incomplete answer set. Confirm the timer starts on the first answer and resets on retry.
- [x] [USER PASS] Listening: select an installed English Windows voice, play the synthetic audio, and answer all four questions. Confirm no more than two plays are allowed and the transcript unlocks on submission. Confirm the UI explains that this is synthetic practice, not an official IELTS recording.
- [x] [USER PASS] Writing: switch between Academic Task 1 and Task 2. Confirm separate drafts, the 150/250 word targets, separate prompts and the 20/40 minute timers. Save, restart and verify both drafts.
- [x] [USER PASS] Speaking: verify Parts 1, 2 and 3 show the correct prompt and time limits. Start and stop a microphone recording, play it back, transcribe when an English recognizer is installed, edit the transcript and restart the app to confirm autosave.
- [x] [USER PASS] Verify missing microphone, voice or speech-recognition components produce a useful status message rather than a crash.

## 4. AI privacy and failure handling

- [x] [USER PASS] Configure an HTTPS Chat Completions endpoint, model and API key. Save and restart; confirm settings persist and the key is not stored as plaintext in ai-settings.json.
- [x] [USER PASS] Confirm invalid HTTP URLs, URLs with embedded credentials and malformed endpoints are rejected.
- [x] [USER PASS] Trigger a normal AI request. Confirm the review dialog shows the configured destination, model, system prompt and exact learner context before sending.
- [x] [USER PASS] Select Cancel and verify the provider receives no request.
- [x] [USER PASS] Confirm a request only reaches the configured provider after explicit approval. Verify error messages for timeout, invalid responses and missing configuration.
- [x] [USER PASS] Confirm the user is not shown an official IELTS band score or a pronunciation judgement based only on transcript text.

## 5. Progress persistence and recovery

- [x] [USER PASS] Save vocabulary, grammar completion, IELTS drafts and practice history. Close and reopen; confirm the data is retained.
- [x] [USER PASS] On a disposable test profile, simulate an invalid primary progress file with a valid .bak. Confirm the damaged file is preserved, the backup is restored and the app explains the recovery.
- [x] [USER PASS] On a separate disposable profile, simulate invalid primary and backup files. Confirm the app starts with a new profile and preserves both original files for manual recovery.
- [x] [USER PASS] Confirm the normal save path leaves no temporary .tmp files after a successful write.

## 6. Updater and rollback

- [x] [USER PASS] Install an older test build and update to the candidate build using the in-app update flow.
- [x] [USER PASS] Confirm the updater verifies the package SHA-256 before modifying installation files.
- [x] [USER PASS] Confirm the updater creates a separate file-level backup before copying the update.
- [x] [USER PASS] Confirm the updated application renders its main window and remains running before the update is reported successful.
- [x] [USER PASS] In a disposable test installation, simulate a failed startup after copying. Confirm rollback restores the previous executable and files.
- [x] [USER PASS] Confirm a failed or mismatched checksum leaves the installation unchanged.
- [x] [USER PASS] Confirm %LOCALAPPDATA%\BeyondTheGate\ progress, recordings and AI settings are not overwritten by the application update.

## 7. Release package and sign-off

- [x] [CI PASS] Confirmed the preview ZIP contains both root executables, 34 vocabulary JSON packs and exactly 600 unique vocabulary entries. The CI validator also rejected empty Word fields and duplicate words.
- [x] [CI PASS] Recalculated SHA-256 for the preview ZIP and matched it against its preview SHA-256 manifest. Hash: `eefc25b4a032fe8a8c4f1ca0759ce296b35d91a1dd8d6ee5c7a8391ecd638403`.
- [x] [USER PASS] Recalculate SHA-256 for BeyondTheGate.Updater.exe and compare it with BeyondTheGate.Updater.exe.sha256.
- [x] [USER PASS] Confirm latest.json contains the matching tag and all four exact release asset URLs.
- [x] [CI PASS] Latest PR workflow run #53264106245 completed successfully: app build, updater build, 82 automated tests, preview publish, ZIP extraction/package validation and artifact upload all succeeded. The stable-tag release workflow has not been run.

**Desktop acceptance sign-off (2027-01-02):** the user explicitly confirmed that every Windows desktop check in this checklist was performed successfully against the `1.0.0-preview` candidate package linked above. Items marked `[USER PASS]` are recorded from that confirmation. No separate screenshots or diagnostic logs were attached to this acceptance record.

**Release decision:** Windows desktop acceptance is recorded as PASS. The stable release workflow must still pass its own tests and package validation before `v1.0.0` can be considered published.
