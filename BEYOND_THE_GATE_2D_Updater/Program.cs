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

static void CopyTree(string sourceDir, string destinationDir, bool overwrite)
{
    Directory.CreateDirectory(destinationDir);
    foreach (var source in Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories))
    {
        var relative = Path.GetRelativePath(sourceDir, source);
        var destination = Path.Combine(destinationDir, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        File.Copy(source, destination, overwrite);
    }
}

static void CopyWithRetry(string source, string destination, bool overwrite, Action<string> log)
{
    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
    Exception? last = null;
    for (var attempt = 1; attempt <= 8; attempt++)
    {
        try
        {
            File.Copy(source, destination, overwrite);
            return;
        }
        catch (IOException ex)
        {
            last = ex;
            log($"Copy attempt {attempt}/8 failed for '{destination}': {ex.Message}");
            Thread.Sleep(750);
        }
    }
    throw new IOException($"Could not replace file '{destination}' after 8 attempts. Close any program using this file and try again.", last);
}

var logPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BeyondTheGate", "update.log");
string? workDirectory = null;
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
    workDirectory = work;
    Directory.CreateDirectory(work);
    var zip = Path.Combine(work, "update.zip");
    using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
    http.DefaultRequestHeaders.UserAgent.ParseAdd("BeyondTheGate-Updater/1.0");
    Log("Downloading checksum.");
    var expectedHashText = (await http.GetStringAsync(hashUrl)).Trim();
    var expectedHash = expectedHashText.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)[0];
    if (expectedHash.Length != 64 || !expectedHash.All(Uri.IsHexDigit)) throw new InvalidDataException("Invalid SHA-256 manifest.");
    Log("Downloading update package.");
    using (var packageResponse = await http.GetAsync(packageUrl, HttpCompletionOption.ResponseHeadersRead))
    {
        packageResponse.EnsureSuccessStatusCode();
        const long maxPackageBytes = 512L * 1024 * 1024;
        if (packageResponse.Content.Headers.ContentLength is long packageLength && packageLength > maxPackageBytes)
            throw new InvalidDataException("Update package exceeds the 512 MB download limit.");

        await using var stream = await packageResponse.Content.ReadAsStreamAsync();
        await using var file = File.Create(zip);
        var buffer = new byte[128 * 1024];
        long downloaded = 0;
        while (true)
        {
            var bytesRead = await stream.ReadAsync(buffer.AsMemory());
            if (bytesRead == 0) break;
            downloaded += bytesRead;
            if (downloaded > maxPackageBytes)
                throw new InvalidDataException("Update package exceeded the 512 MB download limit.");
            await file.WriteAsync(buffer.AsMemory(0, bytesRead));
        }
    }

    await using (var file = File.OpenRead(zip))
    {
        var actual = Convert.ToHexString(await SHA256.HashDataAsync(file));
        if (!actual.Equals(expectedHash, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Update package SHA-256 mismatch. Installation cancelled.");
    }

    Log("Package checksum verified.");
    using (var archive = ZipFile.OpenRead(zip))
    {
        if (archive.Entries.Count == 0 || archive.Entries.Count > 2000)
            throw new InvalidDataException("Update archive has an invalid number of entries.");

        long totalUncompressedBytes = 0;
        foreach (var entry in archive.Entries)
        {
            var normalizedName = entry.FullName.Replace('\\', '/');
            var segments = normalizedName.Split('/');
            if (normalizedName.StartsWith("/", StringComparison.Ordinal)
                || normalizedName.Contains(':')
                || segments.Any(segment => segment == ".."))
                throw new InvalidDataException("Update archive contains an unsafe entry path.");

            var unixFileType = (entry.ExternalAttributes >> 16) & 0xF000;
            if (unixFileType == 0xA000)
                throw new InvalidDataException("Symbolic links are not allowed in update archives.");

            totalUncompressedBytes += entry.Length;
            if (totalUncompressedBytes > 1024L * 1024 * 1024)
                throw new InvalidDataException("Update archive exceeds the 1 GB extracted-size limit.");
        }
    }

    try
    {
        using var app = Process.GetProcessById(processId);
        var expectedAppPath = Path.GetFullPath(Path.Combine(installDir, "BeyondTheGate.exe"));
        var actualProcessPath = app.MainModule?.FileName;
        if (string.IsNullOrWhiteSpace(actualProcessPath)
            || !Path.GetFullPath(actualProcessPath).Equals(expectedAppPath, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The supplied process ID does not belong to the application in the selected install directory. Update cancelled.");

        using var exitTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try
        {
            await app.WaitForExitAsync(exitTimeout.Token);
            Log("The target application process exited. Installation can proceed.");
        }
        catch (OperationCanceledException)
        {
            throw new TimeoutException("The application did not close within 30 seconds. Close it manually and retry the update.");
        }
    }
    catch (ArgumentException)
    {
        Log("The application process had already exited before installation.");
    }

    var stage = Path.Combine(work, "staged");
    Directory.CreateDirectory(stage);
    ZipFile.ExtractToDirectory(zip, stage, overwriteFiles: false);
    var stagedApp = Path.Combine(stage, "BeyondTheGate.exe");
    var stagedUpdater = Path.Combine(stage, "BeyondTheGate.Updater.exe");
    if (!File.Exists(stagedApp))
        throw new InvalidDataException("The update archive does not contain BeyondTheGate.exe at its root.");
    if (!File.Exists(stagedUpdater))
        throw new InvalidDataException("The update archive does not contain BeyondTheGate.Updater.exe at its root.");

    var backup = installDir + ".backup-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + "-" + Guid.NewGuid().ToString("N");
    Log($"Creating file-level backup at '{backup}'.");
    CopyTree(installDir, backup, overwrite: false);
    try
    {
        foreach (var source in Directory.GetFiles(stage, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(stage, source);
            var destination = Path.GetFullPath(Path.Combine(installDir, relative));
            if (!destination.StartsWith(installDir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Unsafe archive path detected.");
            CopyWithRetry(source, destination, overwrite: true, Log);
        }
        var exe = Path.Combine(installDir, "BeyondTheGate.exe");
        var startupMarker = Path.Combine(work, "startup-health.ok");
        var appStartInfo = new ProcessStartInfo(exe)
        {
            UseShellExecute = false,
            WorkingDirectory = installDir
        };
        appStartInfo.Environment["BTG_STARTUP_HEALTH_MARKER"] = startupMarker;
        var appProcess = Process.Start(appStartInfo)
            ?? throw new InvalidOperationException("Windows did not return a process handle for the updated application.");

        var startupDeadline = DateTime.UtcNow + TimeSpan.FromSeconds(30);
        while (!File.Exists(startupMarker) && !appProcess.HasExited && DateTime.UtcNow < startupDeadline)
            await Task.Delay(250);

        if (!File.Exists(startupMarker))
        {
            var failure = appProcess.HasExited
                ? $"The updated application exited before its window was rendered (exit code {appProcess.ExitCode})."
                : "The updated application did not render its main window within 30 seconds.";
            if (!appProcess.HasExited)
            {
                appProcess.Kill(entireProcessTree: true);
                await appProcess.WaitForExitAsync();
            }
            throw new InvalidOperationException(failure + " The previous version will be restored.");
        }

        await Task.Delay(TimeSpan.FromSeconds(1));
        if (appProcess.HasExited)
            throw new InvalidOperationException($"The updated application exited after rendering its main window (exit code {appProcess.ExitCode}). The previous version will be restored.");

        Log($"Updated application process {appProcess.Id} rendered its main window and remained running.");
        Log($"Update installed successfully. File-level backup: {backup}");
        MessageBox.Show("BEYOND THE GATE was updated and its main window opened successfully.", "Update complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
    catch
    {
        Log("Installation failed. Removing files that did not exist in the previous installation, then restoring the backup.");
        var backupFiles = Directory.GetFiles(backup, "*", SearchOption.AllDirectories);
        var originalRelativePaths = backupFiles
            .Select(source => Path.GetRelativePath(backup, source))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var destinationFile in Directory.GetFiles(installDir, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(installDir, destinationFile);
            if (!originalRelativePaths.Contains(relative))
            {
                try
                {
                    File.Delete(destinationFile);
                    Log($"Removed newly introduced file during rollback: '{relative}'.");
                }
                catch (Exception deleteError)
                {
                    Log($"Could not remove newly introduced file '{relative}': {deleteError.Message}");
                    throw;
                }
            }
        }

        foreach (var source in backupFiles)
        {
            var relative = Path.GetRelativePath(backup, source);
            var destination = Path.Combine(installDir, relative);
            CopyWithRetry(source, destination, overwrite: true, Log);
        }
        Log("Previous installation restored from file-level backup.");
        throw;
    }
}
catch (Exception ex)
{
    try { Log("UPDATE FAILED: " + ex); } catch { }
    MessageBox.Show("The update could not be completed. Your previous installation was kept or restored.\n\n" + ex.Message + "\n\nDiagnostic log: " + logPath, "BEYOND THE GATE updater", MessageBoxButtons.OK, MessageBoxIcon.Error);
    Environment.ExitCode = 1;
}

finally
{
    if (!string.IsNullOrWhiteSpace(workDirectory) && Directory.Exists(workDirectory))
    {
        try
        {
            Directory.Delete(workDirectory, recursive: true);
            Log("Temporary update package and staging files were cleaned up.");
        }
        catch (Exception cleanupError)
        {
            try { Log("Could not clean temporary update files: " + cleanupError.Message); } catch { }
        }
    }
}
