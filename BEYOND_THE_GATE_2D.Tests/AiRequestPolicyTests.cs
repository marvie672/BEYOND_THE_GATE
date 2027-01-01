using BeyondTheGate;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BeyondTheGate.Tests;

[TestClass]
public sealed class AiRequestPolicyTests
{
    [TestMethod]
    public void TryValidatePrompt_AcceptsPromptAtMaximumLength()
    {
        var prompt = new string('a', AiRequestPolicy.MaximumPromptCharacters);

        var valid = AiRequestPolicy.TryValidatePrompt(prompt, out var error);

        Assert.IsTrue(valid);
        Assert.AreEqual("", error);
    }

    [TestMethod]
    public void TryValidatePrompt_RejectsPromptAboveMaximumLength()
    {
        var prompt = new string('a', AiRequestPolicy.MaximumPromptCharacters + 1);

        var valid = AiRequestPolicy.TryValidatePrompt(prompt, out var error);

        Assert.IsFalse(valid);
        StringAssert.Contains(error, AiRequestPolicy.MaximumPromptCharacters.ToString("N0"));
    }

    [DataTestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void TryValidatePrompt_RejectsEmptyContent(string prompt)
    {
        Assert.IsFalse(AiRequestPolicy.TryValidatePrompt(prompt, out var error));
        Assert.AreEqual("Write a question first.", error);
    }

    [TestMethod]
    public void BuildDisclosureText_ShowsDestinationModelSystemPromptAndExactUserContext()
    {
        var endpoint = new Uri("https://example.test/v1/chat/completions");
        const string model = "example-model";
        const string systemPrompt = "Tutor instructions";
        const string userPrompt = "My IELTS essay draft";

        var disclosure = AiRequestPolicy.BuildDisclosureText(endpoint, model, systemPrompt, userPrompt);

        StringAssert.Contains(disclosure, endpoint.AbsoluteUri);
        StringAssert.Contains(disclosure, model);
        StringAssert.Contains(disclosure, systemPrompt);
        StringAssert.Contains(disclosure, userPrompt);
    }
}
