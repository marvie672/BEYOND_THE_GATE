using System.IO;

namespace BeyondTheGate;

public static class StartupHealthSignal
{
    public static bool TryWriteMarker(string? markerPath)
    {
        if (string.IsNullOrWhiteSpace(markerPath))
            return false;

        var fullPath = Path.GetFullPath(markerPath);
        var expectedRoot = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "BeyondTheGateUpdate"))
            + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(expectedRoot, StringComparison.OrdinalIgnoreCase))
            return false;

        var temporaryMarker = fullPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            File.WriteAllText(temporaryMarker, DateTime.UtcNow.ToString("O"));
            File.Move(temporaryMarker, fullPath, overwrite: false);
            return true;
        }
        finally
        {
            if (File.Exists(temporaryMarker))
                File.Delete(temporaryMarker);
        }
    }
}
