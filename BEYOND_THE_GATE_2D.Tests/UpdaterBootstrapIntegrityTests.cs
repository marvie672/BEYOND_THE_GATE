using BeyondTheGate;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Security.Cryptography;
using System.Text;

namespace BeyondTheGate.Tests;

[TestClass]
public sealed class UpdaterBootstrapIntegrityTests
{
    [TestMethod]
    public void MatchesSha256_AcceptsMatchingManifestHash()
    {
        var bytes = Encoding.UTF8.GetBytes("trusted updater test payload");
        var hash = Convert.ToHexString(SHA256.HashData(bytes));

        Assert.IsTrue(UpdaterBootstrapIntegrity.MatchesSha256(hash, hash.ToLowerInvariant()));
    }

    [TestMethod]
    public void MatchesSha256_AcceptsStandardChecksumFileSuffix()
    {
        var bytes = Encoding.UTF8.GetBytes("updater");
        var hash = Convert.ToHexString(SHA256.HashData(bytes));

        Assert.IsTrue(UpdaterBootstrapIntegrity.MatchesSha256(hash + "  BeyondTheGate.Updater.exe", hash));
    }

    [TestMethod]
    public void MatchesSha256_RejectsDifferentHash()
    {
        var expected = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("expected")));
        var actual = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("actual")));

        Assert.IsFalse(UpdaterBootstrapIntegrity.MatchesSha256(expected, actual));
    }

    [DataTestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("not a checksum")]
    [DataRow("0123")]
    [DataRow("zzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzz")]
    public void MatchesSha256_RejectsInvalidManifest(string? manifest)
    {
        var actual = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("updater")));

        Assert.IsFalse(UpdaterBootstrapIntegrity.MatchesSha256(manifest, actual));
    }
}
