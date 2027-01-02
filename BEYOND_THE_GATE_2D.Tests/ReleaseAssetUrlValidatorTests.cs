using System.IO;
using BeyondTheGate;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BeyondTheGate.Tests;

[TestClass]
public sealed class ReleaseAssetUrlValidatorTests
{
    private const string ValidUrl = "https://github.com/marvie672/BEYOND_THE_GATE/releases/download/v1.0.0/BeyondTheGate-win-x64.zip";

    [TestMethod]
    public void Validate_AcceptsExpectedOfficialReleaseAsset()
    {
        var uri = ReleaseAssetUrlValidator.Validate(ValidUrl, "v1.0.0", "BeyondTheGate-win-x64.zip");

        Assert.AreEqual("github.com", uri.Host);
        Assert.AreEqual("/marvie672/BEYOND_THE_GATE/releases/download/v1.0.0/BeyondTheGate-win-x64.zip", uri.AbsolutePath);
    }

    [DataTestMethod]
    [DataRow("http://github.com/marvie672/BEYOND_THE_GATE/releases/download/v1.0.0/BeyondTheGate-win-x64.zip")]
    [DataRow("https://example.com/marvie672/BEYOND_THE_GATE/releases/download/v1.0.0/BeyondTheGate-win-x64.zip")]
    [DataRow("https://github.com/attacker/BEYOND_THE_GATE/releases/download/v1.0.0/BeyondTheGate-win-x64.zip")]
    [DataRow("https://github.com/marvie672/BEYOND_THE_GATE/releases/download/v1.0.1/BeyondTheGate-win-x64.zip")]
    [DataRow("https://github.com/marvie672/BEYOND_THE_GATE/releases/download/v1.0.0/other.zip")]
    [DataRow("https://user:pass@github.com/marvie672/BEYOND_THE_GATE/releases/download/v1.0.0/BeyondTheGate-win-x64.zip")]
    [DataRow("https://github.com:444/marvie672/BEYOND_THE_GATE/releases/download/v1.0.0/BeyondTheGate-win-x64.zip")]
    [DataRow("https://github.com/marvie672/BEYOND_THE_GATE/releases/download/v1.0.0/BeyondTheGate-win-x64.zip?redirect=example.com")]
    [DataRow("https://github.com/marvie672/BEYOND_THE_GATE/releases/download/v1.0.0/BeyondTheGate-win-x64.zip#fragment")]
    public void Validate_RejectsUntrustedOrModifiedAssetUrls(string url)
    {
        Assert.ThrowsException<InvalidDataException>(
            () => ReleaseAssetUrlValidator.Validate(url, "v1.0.0", "BeyondTheGate-win-x64.zip"));
    }
}
