using BeyondTheGate;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BeyondTheGate.Tests;

[TestClass]
public sealed class ReleaseVersionPolicyTests
{
    [TestMethod]
    public void IsNewerRelease_DetectsUpgradeFromOlderStableVersion()
    {
        Assert.IsTrue(ReleaseVersionPolicy.IsNewerRelease("v1.0.0", "0.9.2"));
    }

    [TestMethod]
    public void IsNewerRelease_StableReleaseSupersedesMatchingPreview()
    {
        Assert.IsTrue(ReleaseVersionPolicy.IsNewerRelease("v1.0.0", "1.0.0-preview"));
    }

    [TestMethod]
    public void IsNewerRelease_AcceptsValidPreviewAndBuildMetadata()
    {
        Assert.IsTrue(ReleaseVersionPolicy.IsNewerRelease("v1.0.0", "1.0.0-preview+build.42"));
    }

    [TestMethod]
    public void IsNewerRelease_DoesNotOfferMatchingStableVersionAgain()
    {
        Assert.IsFalse(ReleaseVersionPolicy.IsNewerRelease("v1.0.0", "1.0.0"));
        Assert.IsFalse(ReleaseVersionPolicy.IsNewerRelease("v1.0.0", "1.0.0.0"));
        Assert.IsFalse(ReleaseVersionPolicy.IsNewerRelease("v1.0.0", "v1.0.0+build.42"));
    }

    [TestMethod]
    public void IsNewerRelease_DoesNotDowngrade()
    {
        Assert.IsFalse(ReleaseVersionPolicy.IsNewerRelease("v1.0.0", "1.0.1"));
    }

    [TestMethod]
    public void IsNewerRelease_RecognizesHigherStableVersionFromPreview()
    {
        Assert.IsTrue(ReleaseVersionPolicy.IsNewerRelease("v1.1.0", "1.0.0-preview"));
    }

    [DataTestMethod]
    [DataRow("1.0")]
    [DataRow("1.0.0-")]
    [DataRow("1.0.0-preview+")]
    [DataRow("1.0.0+build..42")]
    [DataRow("1.0.0-preview..1")]
    [DataRow("1.0.0-preview.01")]
    [DataRow("")]
    public void IsNewerRelease_RejectsInvalidInstalledVersion(string installedVersion)
    {
        Assert.ThrowsException<FormatException>(
            () => ReleaseVersionPolicy.IsNewerRelease("v1.0.0", installedVersion));
    }

    [DataTestMethod]
    [DataRow("1.0.0")]
    [DataRow("v1.0")]
    [DataRow("v1.0.0-preview")]
    [DataRow("v01.0.0")]
    public void IsNewerRelease_RejectsInvalidStableReleaseTag(string releaseTag)
    {
        Assert.ThrowsException<FormatException>(
            () => ReleaseVersionPolicy.IsNewerRelease(releaseTag, "0.9.2"));
    }
}
