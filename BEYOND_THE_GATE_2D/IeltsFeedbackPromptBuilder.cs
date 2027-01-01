namespace BeyondTheGate;

/// <summary>
/// Builds transparent AI feedback instructions for IELTS practice.
/// Text transcripts cannot establish speaking pace, hesitation, pronunciation or delivery.
/// </summary>
public static class IeltsFeedbackPromptBuilder
{
    public static string BuildSpeakingPrompt(string? part, string? task, string? transcript)
    {
        var safePart = string.IsNullOrWhiteSpace(part) ? "Speaking response" : part.Trim();
        var safeTask = task?.Trim() ?? "";
        var safeTranscript = transcript?.Trim() ?? "";

        return $"""
            Review this IELTS {safePart} response as a language-learning coach.
            Do not assign an official IELTS band score or present your feedback as an examiner decision.
            Assess only what can be supported by the text: task relevance, development of ideas,
            organisation, vocabulary range and grammatical accuracy.
            Identify specific examples from the transcript and suggest more natural alternatives.
            Do not infer speaking fluency, pace, pauses, hesitation, pronunciation, intonation or
            delivery from a text transcript. State clearly that these audio features cannot be
            reliably assessed from text alone.
            Give one short follow-up speaking task.

            Prompt:
            {safeTask}

            Transcript:
            {safeTranscript}
            """;
    }
}
