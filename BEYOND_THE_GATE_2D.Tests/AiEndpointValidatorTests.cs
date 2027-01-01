using BeyondTheGate;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BeyondTheGate.Tests;

[TestClass]
public sealed class AiEndpointValidatorTests
{
    [TestMethod]
    public void TryValidate_AcceptsHttpsEndpoint()
    {
        var valid = AiEndpointValidator.TryValidate(
            "https://api.openai.com/v1/chat/completions",
            out var endpoint);

        Assert.IsTrue(valid);
        Assert.AreEqual("https", endpoint.Scheme);
        Assert.AreEqual("api.openai.com", endpoint.Host);
        Assert.AreEqual("/v1/chat/completions", endpoint.AbsolutePath);
    }

    [DataTestMethod]
    [DataRow("http://api.example.com/v1/chat/completions")]
    [DataRow("ftp://api.example.com/v1/chat/completions")]
    [DataRow("not-a-url")]
    [DataRow("/v1/chat/completions")]
    [DataRow("https://user:password@api.example.com/v1/chat/completions")]
    [DataRow("https://api.example.com/v1/chat/completions#secret")]
    public void TryValidate_RejectsUnsafeOrInvalidEndpoints(string value)
    {
        Assert.IsFalse(AiEndpointValidator.TryValidate(value, out _), value);
    }

    [TestMethod]
    public void TryValidate_RejectsNullAndEmptyValues()
    {
        Assert.IsFalse(AiEndpointValidator.TryValidate(null, out _));
        Assert.IsFalse(AiEndpointValidator.TryValidate("", out _));
        Assert.IsFalse(AiEndpointValidator.TryValidate("   ", out _));
    }
}
