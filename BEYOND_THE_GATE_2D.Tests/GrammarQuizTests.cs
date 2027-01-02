using BeyondTheGate;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BeyondTheGate.Tests;

[TestClass]
public sealed class GrammarQuizTests
{
    [TestMethod]
    public void SupportedTopics_ExposeTenCompleteQuestionSets()
    {
        var expected = new[]
        {
            "present-simple", "past-simple", "articles", "subject-verb",
            "present-perfect", "passive", "future-simple", "relative-clauses",
            "complex-sentences", "inversion"
        };

        CollectionAssert.AreEquivalent(expected, GrammarQuizView.SupportedTopicIds.ToArray());

        foreach (var topicId in expected)
            Assert.AreEqual(3, GrammarQuizView.GetQuestionCount(topicId), $"Topic '{topicId}' should contain three questions.");
    }

    [TestMethod]
    public void GetQuestionCount_RejectsUnknownTopic()
    {
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => GrammarQuizView.GetQuestionCount("unknown-topic"));
    }
}
