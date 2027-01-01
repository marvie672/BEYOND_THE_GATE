using BeyondTheGate;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BeyondTheGate.Tests;

[TestClass]
public sealed class StartupHealthSignalTests
{
    [TestMethod]
    public void TryWriteMarker_WritesAtomicMarkerInsideUpdaterWorkDirectory()
    {
        var root = Path.Combine(Path.GetTempPath(), "BeyondTheGateUpdate");
        var testDirectory = Path.Combine(root, Guid.NewGuid().ToString("N"));
        var marker = Path.Combine(testDirectory, "startup-health.ok");

        try
        {
            Assert.IsTrue(StartupHealthSignal.TryWriteMarker(marker));
            Assert.IsTrue(File.Exists(marker));
            Assert.IsFalse(Directory.EnumerateFiles(testDirectory, "*.tmp").Any());
            Assert.IsTrue(DateTime.TryParse(File.ReadAllText(marker), out _));
            Assert.IsFalse(StartupHealthSignal.TryWriteMarker(marker), "An existing marker must not be overwritten.");
        }
        finally
        {
            if (Directory.Exists(testDirectory))
                Directory.Delete(testDirectory, recursive: true);
        }
    }

    [TestMethod]
    public void TryWriteMarker_RejectsPathsOutsideUpdaterWorkDirectory()
    {
        var outside = Path.Combine(Path.GetTempPath(), "btg-outside-" + Guid.NewGuid().ToString("N"), "marker.ok");

        Assert.IsFalse(StartupHealthSignal.TryWriteMarker(outside));
        Assert.IsFalse(File.Exists(outside));
    }

    [TestMethod]
    public void TryWriteMarker_RejectsNullOrWhitespace()
    {
        Assert.IsFalse(StartupHealthSignal.TryWriteMarker(null));
        Assert.IsFalse(StartupHealthSignal.TryWriteMarker(""));
        Assert.IsFalse(StartupHealthSignal.TryWriteMarker("   "));
    }
}
