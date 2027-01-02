# BEYOND THE GATE — AI learning roadmap

Status: refreshed 2 January 2027 against `feature/btg-1.0-foundation`. This document distinguishes features present in the 1.0 foundation branch from capabilities that are still planned. Branch implementation does not mean a stable 1.0.0 release has shipped.

## Product goal

Build an English-learning companion that helps the learner understand, practise and improve. It should act as a tutor, not an answer vending machine. Core deterministic learning flows should remain usable without an AI provider.

## Current implementation snapshot

### Implemented in the 1.0 foundation branch

- **AI Learning Coach:** an optional user-configured HTTPS Chat Completions endpoint, model name and API key. The key is protected with Windows DPAPI for the current Windows user. Requests have a timeout, response-size bound and response-shape validation. Every request now opens a confirmation showing the destination, model, built-in tutor instructions and exact learner context before transmission; cancelling sends nothing. Learner context is limited to 20,000 characters.
- **Vocabulary AI action:** sends the selected word, supplied meaning, example, level, synonyms and collocations as context. The prompt asks for learner-level explanations, examples, a common usage mistake and an active follow-up question.
- **Grammar Path:** twelve deterministic locally checked topics covering Present Simple, Past Simple, articles, subject–verb agreement, Present Perfect, passive voice, future forms, relative clauses, complex sentences, inversion, singular/plural nouns and collocations. The AI Coach can answer learner-entered grammar questions, but the grammar quiz itself is not yet a dedicated adaptive AI tutor.
- **IELTS Reading:** original passage and locally checked questions, with explanations and specific paragraph evidence.
- **IELTS Listening:** original listening script rendered through an installed Windows English speech voice. It is synthetic practice, not an official IELTS recording. It is not analysed by an audio-capable AI model.
- **IELTS Writing Academic:** Task 1 and Task 2 prompts, separate local drafts, word targets, timers and optional user-triggered AI feedback. Feedback is for learning and does not assign an official IELTS band score.
- **IELTS Speaking:** Parts 1–3, local recording and playback, optional local Windows speech recognition, and optional AI feedback on the resulting transcript. Pronunciation is not reliably assessed from text.
- **Local progress:** quiz results and drafts remain in the local progress profile. AI does not award XP or mark deterministic exercises correct.

### Current AI limitations

- The current implementation uses a remote provider selected and configured by the learner. It does not include local-model inference or an offline AI mode.
- Learner text included in an AI request is sent to the configured endpoint only after the learner reviews the exact request context and explicitly confirms transmission. The configured API key is sent to that endpoint in the Authorization header. The provider's own retention and processing terms still apply.
- There is no AI conversation-history manager, clear-history/export control, provider-neutral orchestration layer, or local opt-in telemetry.
- There is no dedicated adaptive grammar diagnosis flow inside the Grammar Path.
- No AI feature produces official IELTS scores, examiner decisions or validated pronunciation scores.

## Learning principles

1. Teach before revealing: use hints, examples and guided questions before giving a full explanation.
2. Ground feedback in evidence: refer to the learner's submitted response or source passage and explain each correction.
3. Separate certainty levels: distinguish objective grammar corrections from subjective writing suggestions.
4. Keep the learner active: ask for a revision, a new example or a retrieval exercise.
5. Respect privacy: send only the context needed for a user-requested AI task; make remote transmission clear and keep core progress local.
6. Never fabricate IELTS band scores or claim official assessment. Any future estimate must be labelled approximate and educational.
7. Provide a deterministic non-AI fallback for every essential learning flow.
8. Do not award XP or progress solely because an AI response says an answer is correct.

## Architecture direction

The current AI implementation is intentionally small and provider-configured. A later refactor should move network concerns out of WPF code-behind and introduce:

- **TutorOrchestrator:** coordinates a narrowly scoped learning task.
- **TutorProvider:** provider-neutral interface; remote providers and a local model are optional implementations.
- **TutorContextBuilder:** supplies only the selected vocabulary item, grammar topic, exercise prompt and learner response that are relevant to the task.
- **TutorSafetyAndQuality:** checks response shape, handles failures and prevents unsupported score claims.
- **TutorConversationStore:** local, user-controlled conversation history with clear/export controls and defined retention.
- **TutorDiagnostics:** local-only, opt-in diagnostics with no raw learner text.

Keep requests asynchronous, cancellable, time-bounded and context-bounded. API keys must never be embedded in the desktop executable. Local inference should be the privacy-first option when hardware permits.

## Next priorities

### Priority 1 — 1.0 release quality

- Complete human Windows acceptance testing for normal launch, progress persistence, map loading, microphone access, speech synthesis and transcription.
- Test the full update, startup-health check and rollback cycle on a Windows machine.
- Keep CI tests for malformed AI responses, invalid endpoints, local data migration and recovery.
- Verify the per-request disclosure flow during human Windows acceptance testing, including that Cancel sends no request and the displayed destination/context match the outgoing request.

### Priority 2 — Dedicated Grammar Tutor

- Explain the selected topic with a concise rule and examples.
- Let the learner ask for a hint before revealing a correction.
- Diagnose a learner-written sentence and identify the exact error.
- Offer short adaptive practice questions.
- Keep quiz completion and XP rules deterministic and local.

### Priority 3 — Stronger IELTS assistance

- Reading: optional AI explanation grounded in the exact paragraph and phrase already shown by the app.
- Writing: keep feedback criterion-based, quote short phrases from the learner's response and distinguish errors from style suggestions.
- Speaking: review transcripts for task relevance, idea development, organisation, vocabulary and grammar. Do not infer fluency, pace, pauses, hesitation, pronunciation, intonation or delivery from text; clearly state these audio features require an audio-based assessment.
- Listening: help review the supplied transcript and answer evidence; do not claim to analyse audio unless an audio-capable model is actually connected.

### Priority 4 — Privacy and local model

- Keep the per-request context preview and explicit consent flow covered by Windows acceptance tests; add clear-history and export controls if AI conversation history is introduced.
- Add clear-history and export controls if AI conversation history is introduced.
- Evaluate local models using a fixed benchmark for grammar explanations, vocabulary examples, IELTS feedback, evidence grounding, latency, memory use and Russian/English quality.
- Compare privacy, cost, reliability and quality before adding more providers.

### Priority 5 — Personal learning plan

- Identify recurring grammar and vocabulary gaps from local progress.
- Recommend one manageable next session with a clear reason.
- Adjust difficulty only from demonstrated performance.
- Let the learner accept, edit or dismiss recommendations.

## Quality gates

- Every AI feature has a deterministic fallback.
- Requests are user-initiated, cancellable and time-bounded.
- Every remote-AI request shows its destination, model and exact system/user text and requires explicit consent; learner context is limited to 20,000 characters.
- Remote endpoint URLs must use HTTPS and API keys must remain outside the executable.
- Responses are size-bounded and malformed provider payloads fail safely.
- AI cannot award XP or change local exercise correctness.
- IELTS feedback never presents itself as official assessment.
- Speaking feedback from a transcript must state that pronunciation is not assessed.
- Tests cover malformed responses, invalid endpoints, network errors, timeout and prompt-injection attempts in supplied learning content.
- A human-reviewed evaluation set should measure accuracy, evidence grounding, helpfulness and hallucination rate.

## Release sequence

- **v1.0.0:** stable local learning core, Vocabulary AI Coach pilot, configurable remote AI tutor and IELTS practice modules, subject to all release gates and Windows acceptance testing.
- **v1.1.0:** dedicated Grammar Tutor, Reading evidence assistant and improved remote-AI context controls.
- **v1.2.0:** stronger Speaking support and personalised study recommendations.
- **Later:** broader local-model support and additional optional providers.

The roadmap is a planning document. It must not be used as evidence that an unimplemented capability is already available in the application.
