using System.Diagnostics;
using System.Security.Cryptography;
using System.IO.Compression;
using System.Windows.Forms;

static string Arg(string[] args, string name)
{
    var i = Array.FindIndex(args, x => x.Equals(name, StringComparison.OrdinalIgnoreCase));
    if (i < 0 || i + 1 >= args.Length) throw new ArgumentException($"Missing argument: {name}");
    return args[i + 1];
}

var logPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BeyondTheGate", "update.log");
void Log(string message) { Directory.CreateDirectory(Path.GetDirectoryName(logPath)!); File.AppendAllText(logPath, $"[{DateTime.Now:O}] {message}{Environment.NewLine}"); }
try
{
    Log("Updater started.");
    var installDir = Path.GetFullPath(Arg(args, "--install-dir")).TrimEnd(Path.DirectorySeparatorChar);
    var packageUrl = Arg(args, "--package-url");
    var hashUrl = Arg(args, "--hash-url");
    var processId = int.Parse(Arg(args, "--process-id"));
    if (!packageUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || !hashUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        throw new InvalidDataException("Only HTTPS update URLs are accepted.");
    if (!Directory.Exists(installDir)) throw new DirectoryNotFoundException(installDir);

    var work = Path.Combine(Path.GetTempPath(), "BeyondTheGateUpdate", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(work);
    var zip = Path.Combine(work, "update.zip");
    using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
    http.DefaultRequestHeaders.UserAgent.ParseAdd("BeyondTheGate-Updater/1.0");
    Log("Downloading checksum.");
    var expectedHashText = (await http.GetStringAsync(hashUrl)).Trim();
    var expectedHash = expectedHashText.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)[0];
    if (expectedHash.Length != 64 || !expectedHash.All(Uri.IsHexDigit)) throw new InvalidDataException("Invalid SHA-256 manifest.");
    Log("Downloading update package.");
    await using (var stream = await http.GetStreamAsync(packageUrl))
    await using (var file = File.Create(zip)) await stream.CopyToAsync(file);
    await using (var file = File.OpenRead(zip))
    {
        var actual = Convert.ToHexString(await SHA256.HashDataAsync(file));
        if (!actual.Equals(expectedHash, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Update package SHA-256 mismatch. Installation cancelled.");
    }

    try { using var app = Process.GetProcessById(processId); await app.WaitForExitAsync(); } catch (ArgumentException) { }
    Log("Package checksum verified.");
    var stage = Path.Combine(work, "staged");
    Directory.CreateDirectory(stage);
    ZipFile.ExtractToDirectory(zip, stage, overwriteFiles: false);
    var stagedFiles = Directory.GetFiles(stage, "*", SearchOption.AllDirectories);
    if (!stagedFiles.Any(f => Path.GetFileName(f).Equals("BeyondTheGate.exe", StringComparison.OrdinalIgnoreCase)))
        throw new InvalidDataException("The update archive does not contain BeyondTheGate.exe at its root.");
    if (!stagedFiles.Any(f => Path.GetFileName(f).Equals("BeyondTheGate.Updater.exe", StringComparison.OrdinalIgnoreCase)))
        throw new InvalidDataException("The update archive does not contain the updater.");

    var backup = installDir + ".backup-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss");
    Log("Creating installation backup.");
    Directory.Move(installDir, backup);
    try
    {
        Directory.CreateDirectory(installDir);
        foreach (var source in Directory.GetFiles(stage, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(stage, source);
            var destination = Path.GetFullPath(Path.Combine(installDir, relative));
            if (!destination.StartsWith(installDir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Unsafe archive path detected.");
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(source, destination, overwrite: false);
        }
        var exe = Path.Combine(installDir, "BeyondTheGate.exe");
        Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, WorkingDirectory = installDir });
        Log($"Update installed successfully. Backup: {backup}");
        MessageBox.Show("BEYOND THE GATE was updated successfully and has been restarted.", "Update complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
    catch
    {
        if (Directory.Exists(installDir)) Directory.Delete(installDir, recursive: true);
        Directory.Move(backup, installDir);
        throw;
    }
}
catch (Exception ex)
{
    try { Log("UPDATE FAILED: " + ex); } catch { }
    MessageBox.Show("The update could not be completed. Your previous installation was kept or restored.\n\n" + ex.Message + "\n\nDiagnostic log: " + logPath, "BEYOND THE GATE updater", MessageBoxButtons.OK, MessageBoxIcon.Error);
    Environment.ExitCode = 1;
}
