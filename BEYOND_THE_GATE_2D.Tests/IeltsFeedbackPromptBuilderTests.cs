using BeyondTheGate;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BeyondTheGate.Tests;

[TestClass]
public sealed class IeltsFeedbackPromptBuilderTests
{
    [TestMethod]
    public void BuildSpeakingPrompt_UsesOnlyTranscriptSupportedCriteria()
    {
        var prompt = IeltsFeedbackPromptBuilder.BuildSpeakingPrompt(
            "Part 2",
            "Describe a place you enjoy visiting.",
            "I enjoy visiting a small park near my home.");

        StringAssert.Contains(prompt, "task relevance");
        StringAssert.Contains(prompt, "vocabulary range");
        StringAssert.Contains(prompt, "grammatical accuracy");
        StringAssert.Contains(prompt, "Describe a place you enjoy visiting.");
        StringAssert.Contains(prompt, "I enjoy visiting a small park near my home.");
        StringAssert.Contains(prompt, "Do not infer speaking fluency");
        StringAssert.Contains(prompt, "pronunciation");
        StringAssert.Contains(prompt, "cannot be reliably assessed from text alone");
        StringAssert.Contains(prompt, "Do not assign an official IELTS band score");
    }

    [TestMethod]
    public void BuildSpeakingPrompt_HandlesMissingPartAndText()
    {
        var prompt = IeltsFeedbackPromptBuilder.BuildSpeakingPrompt(null, null, null);

        StringAssert.Contains(prompt, "IELTS Speaking response");
        StringAssert.Contains(prompt, "Prompt:");
        StringAssert.Contains(prompt, "Transcript:");
    }
}
