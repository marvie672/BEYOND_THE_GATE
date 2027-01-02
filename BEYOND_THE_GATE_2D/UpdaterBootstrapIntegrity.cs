using System.Security.Cryptography;

namespace BeyondTheGate;

public static class UpdaterBootstrapIntegrity
{
    public static bool MatchesSha256(string? manifest, string? actualHash)
    {
        if (string.IsNullOrWhiteSpace(manifest) || string.IsNullOrWhiteSpace(actualHash))
            return false;

        var fields = manifest.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length == 0 || fields[0].Length != 64 || actualHash.Length != 64
            || !fields[0].All(Uri.IsHexDigit) || !actualHash.All(Uri.IsHexDigit))
            return false;

        try
        {
            var expected = Convert.FromHexString(fields[0]);
            var actual = Convert.FromHexString(actualHash);
            return CryptographicOperations.FixedTimeEquals(expected, actual);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
