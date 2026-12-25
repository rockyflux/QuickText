using System.Diagnostics;

namespace QuickText.Core.Updates;

/// <summary>
/// Replace a running single-file exe after it exits. Windows locks the image of a running
/// process, so a staged newer build must wait for the old PID, overwrite the install path, then
/// relaunch — never rewrite in place while the old process still holds the file.
/// </summary>
public static class UpdateApplier
{
    public const string ApplyFlag = "--apply-update";

    /// <summary>
    /// Parse <c>--apply-update &lt;pid&gt; &lt;targetExe&gt;</c>. Returns false when the flag is
    /// absent; throws when the flag is present but the arguments are unusable.
    /// </summary>
    public static bool TryParseArgs(IReadOnlyList<string> args, out int waitForPid, out string targetExe)
    {
        waitForPid = 0;
        targetExe = "";
        int i = -1;
        for (int n = 0; n < args.Count; n++)
        {
            if (string.Equals(args[n], ApplyFlag, StringComparison.OrdinalIgnoreCase))
            {
                i = n;
                break;
            }
        }
        if (i < 0) return false;
        if (i + 2 >= args.Count)
            throw new ArgumentException("apply-update requires <pid> and <targetExe>");
        if (!int.TryParse(args[i + 1], out waitForPid) || waitForPid <= 0)
            throw new ArgumentException("apply-update pid must be a positive integer");
        targetExe = args[i + 2].Trim().Trim('"');
        if (targetExe.Length == 0)
            throw new ArgumentException("apply-update targetExe is empty");
        return true;
    }

    public static string BuildApplyArguments(int waitForPid, string targetExe)
    {
        if (waitForPid <= 0) throw new ArgumentOutOfRangeException(nameof(waitForPid));
        if (string.IsNullOrWhiteSpace(targetExe)) throw new ArgumentException("target exe is required", nameof(targetExe));
        // Quote the path so spaces in Program Files / user folders survive CreateProcess.
        return ApplyFlag + " " + waitForPid.ToString(System.Globalization.CultureInfo.InvariantCulture)
               + " \"" + targetExe.Trim().Trim('"') + "\"";
    }

    /// <summary>
    /// Wait until <paramref name="waitForPid"/> is gone (or already gone), then copy
    /// <paramref name="sourceExe"/> over <paramref name="targetExe"/> with short retries for
    /// antivirus / delayed unlock after process exit.
    /// </summary>
    public static void ReplaceExecutable(
        string sourceExe,
        string targetExe,
        int waitForPid,
        TimeSpan? waitTimeout = null,
        TimeSpan? copyRetryBudget = null)
    {
        if (string.IsNullOrWhiteSpace(sourceExe)) throw new ArgumentException("source exe is required", nameof(sourceExe));
        if (string.IsNullOrWhiteSpace(targetExe)) throw new ArgumentException("target exe is required", nameof(targetExe));
        if (!File.Exists(sourceExe))
            throw new FileNotFoundException("staged update executable not found", sourceExe);

        var fullSource = Path.GetFullPath(sourceExe);
        var fullTarget = Path.GetFullPath(targetExe);
        if (string.Equals(fullSource, fullTarget, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("source and target executable are the same path");

        WaitForProcessExit(waitForPid, waitTimeout ?? TimeSpan.FromMinutes(2));
        CopyWithRetry(fullSource, fullTarget, copyRetryBudget ?? TimeSpan.FromSeconds(30));
    }

    public static void WaitForProcessExit(int pid, TimeSpan timeout)
    {
        if (pid <= 0) throw new ArgumentOutOfRangeException(nameof(pid));
        if (timeout <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(timeout));

        try
        {
            using var process = Process.GetProcessById(pid);
            if (!process.WaitForExit(timeout))
                throw new TimeoutException("timed out waiting for process " + pid + " to exit");
        }
        catch (ArgumentException)
        {
            // PID already gone — that is the success case for a clean shutdown race.
        }
    }

    internal static void CopyWithRetry(string sourceExe, string targetExe, TimeSpan retryBudget)
    {
        var dir = Path.GetDirectoryName(targetExe);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        var deadline = DateTime.UtcNow + retryBudget;
        Exception? last = null;
        while (true)
        {
            try
            {
                File.Copy(sourceExe, targetExe, overwrite: true);
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                last = ex;
                if (DateTime.UtcNow >= deadline) break;
                Thread.Sleep(200);
            }
        }
        throw new IOException("could not replace \"" + targetExe + "\" with the staged update", last);
    }
}
