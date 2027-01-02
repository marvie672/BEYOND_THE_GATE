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
    public void EverySupportedTopicProvidesACompleteLessonBeforePractice()
    {
        foreach (var topicId in GrammarQuizView.SupportedTopicIds)
        {
            var lesson = GrammarQuizView.GetLesson(topicId);
            Assert.IsFalse(string.IsNullOrWhiteSpace(lesson.Rule), $"'{topicId}' is missing its rule.");
            Assert.IsFalse(string.IsNullOrWhiteSpace(lesson.Form), $"'{topicId}' is missing its form.");
            Assert.IsFalse(string.IsNullOrWhiteSpace(lesson.CommonMistake), $"'{topicId}' is missing a common mistake.");
            Assert.IsFalse(string.IsNullOrWhiteSpace(lesson.IeltsTip), $"'{topicId}' is missing an IELTS tip.");
            Assert.IsTrue(lesson.Uses.Count >= 3, $"'{topicId}' should explain at least three uses.");
            Assert.IsTrue(lesson.Examples.Count >= 2, $"'{topicId}' should include at least two examples.");
            Assert.IsTrue(lesson.Examples.All(example =>
                !string.IsNullOrWhiteSpace(example.English) &&
                !string.IsNullOrWhiteSpace(example.Russian)),
                $"'{topicId}' contains an incomplete example.");
            Assert.AreEqual(3, GrammarQuizView.GetQuestionCount(topicId));
        }
    }

    [TestMethod]
    public void GetLesson_RejectsUnknownTopic()
    {
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => GrammarQuizView.GetLesson("unknown-topic"));
    }

    [TestMethod]
    public void GetQuestionCount_RejectsUnknownTopic()
    {
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => GrammarQuizView.GetQuestionCount("unknown-topic"));
    }
}
