using BeyondTheGate;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BeyondTheGate.Tests;

[TestClass]
public sealed class GrammarQuizTests
{
    [TestMethod]
    public void SupportedTopics_ExposeTwelveCompleteQuestionSets()
    {
        var expected = new[]
        {
            "present-simple", "past-simple", "articles", "subject-verb",
            "present-perfect", "passive", "future-simple", "relative-clauses",
            "complex-sentences", "inversion", "singular-plural", "collocations"
        };

        CollectionAssert.AreEquivalent(expected, GrammarQuizView.SupportedTopicIds.ToArray());
        Assert.IsFalse(GrammarQuizView.SupportedTopicIds is string[], "Callers must not be able to cast the public topic list back to its mutable backing array.");

        foreach (var topicId in expected)
            Assert.AreEqual(3, GrammarQuizView.GetQuestionCount(topicId), $"Topic '{topicId}' should contain three questions.");
    }

    [TestMethod]
    public void GetQuestionCount_RejectsUnknownTopic()
    {
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => GrammarQuizView.GetQuestionCount("unknown-topic"));
    }
}
