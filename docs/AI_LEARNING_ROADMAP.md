# BEYOND THE GATE — Future AI Learning Integration

Status: planning document. No AI provider, network calls, model dependency, or automated grading is introduced by v0.9.0.

## Product goal
Build an AI learning companion that helps the learner understand, practise, and improve English. It should act as a tutor and coach, not as an answer vending machine. The learner remains in control and can always use the core app offline.

## Learning principles
1. Teach before revealing: use hints, examples, and guided questions before giving a full explanation.
2. Ground feedback in evidence: quote the learner's submitted answer or source passage and explain the correction.
3. Separate certainty levels: distinguish objective grammar corrections from subjective writing suggestions.
4. Keep the learner active: ask for a revision, follow-up example, or retrieval exercise.
5. Respect privacy: collect only the text and learning history needed; make history clearable and avoid personal identifiers.
6. Never fabricate IELTS band scores or claim official assessment. Any estimate must be labelled approximate.
7. Provide a non-AI fallback for every essential learning flow.

## Proposed architecture
- TutorOrchestrator: coordinates a learning task and selects a narrowly scoped tutor capability.
- TutorProvider: provider-neutral interface; implementations may include a local model and optional remote provider.
- TutorContextBuilder: supplies only relevant vocabulary, grammar topic, exercise text, and learner response.
- TutorSafetyAndQuality: validates response shape, prevents unsupported scoring claims, and handles failures.
- TutorConversationStore: local, user-controlled session history with retention and clear-history controls.
- TutorTelemetry: local-only opt-in diagnostics; no raw learner text in telemetry.

Keep AI services out of WPF code-behind. Use asynchronous calls, cancellation tokens, timeouts, bounded context, and explicit loading/error states. API keys must never be embedded in the desktop executable. Remote access, if offered, must use a protected service or user-configured secure credential storage. Local inference should be the privacy-first option where hardware permits.

## Feature roadmap
### Phase A — AI Vocabulary Coach
- Explain a word in learner-friendly English and Russian.
- Generate original example sentences at the learner's level.
- Ask a contextual question to check understanding.
- Suggest collocations and common usage mistakes.
- Never change spaced-repetition scheduling or award XP without the learner completing the existing recall action.

### Phase B — Grammar Tutor
- Explain the selected topic with a short rule and examples.
- Diagnose a learner-written sentence and identify the exact error.
- Offer a hint first, then a correction on request.
- Generate short adaptive practice questions.
- Keep quiz completion and XP rules deterministic and local.

### Phase C — IELTS Practice Assistant
- Reading: explain why an answer is supported by a specific paragraph or phrase.
- Writing: feedback on task response, coherence, vocabulary, and grammar; distinguish suggestions from hard errors.
- Speaking: conversational practice with structured feedback and clearly labelled approximate band guidance.
- Listening: help review transcripts and explain missed answers; never claim to hear audio unless an audio-capable model is connected.
- Use original or appropriately licensed practice material.

### Phase D — Personal Learning Plan
- Identify recurring grammar and vocabulary gaps from local progress.
- Recommend a small next session with a clear reason.
- Adjust difficulty based on demonstrated performance.
- Let the learner accept, edit, or dismiss every recommendation.

## Model and provider strategy
Start with a provider-neutral interface and a local-model proof of concept. Evaluate models using a fixed benchmark of grammar explanations, vocabulary examples, IELTS feedback, evidence grounding, latency, memory use, and Russian/English quality. Remote providers can be optional later; compare privacy, cost, reliability, and quality before choosing. Do not lock the product to a single vendor.

## Data and privacy
- Store learning data locally by default.
- Ask before sending learner text to a remote service.
- Show what context will be sent and provide a clear opt-out.
- Provide delete/export controls for AI conversation history.
- Never send credentials, personal identifiers, or unrelated files.
- Do not use learner submissions for model training without separate explicit consent.

## Quality gates
- Every AI feature has a deterministic fallback.
- Responses are cancellable and time-bounded.
- No XP or progress is awarded solely because AI says an answer is correct.
- Feedback is checked against submitted text and source material.
- Approximate IELTS estimates are never represented as official results.
- Tests cover malformed responses, network failures, timeout, cancellation, and prompt injection in supplied learning content.
- A human-reviewed evaluation set measures accuracy, helpfulness, and hallucination rate.

## Suggested release sequence
- v1.0.0: optional AI Vocabulary Coach + basic Grammar Tutor pilot.
- v1.1.0: IELTS Writing feedback and Reading evidence explanations.
- v1.2.0: Speaking practice and personalised study recommendations.
- Later: broader local-model support and optional provider integrations.

This roadmap is separate from v0.9.0. The editorial redesign should ship without requiring AI or internet access for core learning.
