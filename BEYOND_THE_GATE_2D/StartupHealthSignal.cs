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
            if (File.Exists(fullPath))
                return false;

            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            File.WriteAllText(temporaryMarker, DateTime.UtcNow.ToString("O"));
            try
            {
                File.Move(temporaryMarker, fullPath, overwrite: false);
                return true;
            }
            catch (IOException) when (File.Exists(fullPath))
            {
                // Another startup signal already created the marker.
                return false;
            }
        }
        finally
        {
            if (File.Exists(temporaryMarker))
                File.Delete(temporaryMarker);
        }
    }
}
