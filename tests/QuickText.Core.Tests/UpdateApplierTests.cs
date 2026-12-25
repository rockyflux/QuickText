using QuickText.Core.Updates;

namespace QuickText.Core.Tests;

public class UpdateApplierTests : IDisposable
{
    private readonly string _work =
        Path.Combine(Path.GetTempPath(), "khupa_" + Guid.NewGuid().ToString("N"));

    public UpdateApplierTests() => Directory.CreateDirectory(_work);
    public void Dispose() { try { Directory.Delete(_work, true); } catch { } }

    [Fact]
    public void TryParseArgs_ignores_unrelated_arguments()
    {
        Assert.False(UpdateApplier.TryParseArgs(["--smoke"], out _, out _));
        Assert.False(UpdateApplier.TryParseArgs([], out _, out _));
    }

    [Fact]
    public void TryParseArgs_reads_pid_and_quoted_target()
    {
        Assert.True(UpdateApplier.TryParseArgs(
            [UpdateApplier.ApplyFlag, "4242", @"C:\Program Files\QuickText\QuickText.exe"],
            out int pid, out string target));
        Assert.Equal(4242, pid);
        Assert.Equal(@"C:\Program Files\QuickText\QuickText.exe", target);
    }

    [Fact]
    public void TryParseArgs_rejects_a_broken_apply_command()
    {
        Assert.ThrowsAny<Exception>(() =>
            UpdateApplier.TryParseArgs([UpdateApplier.ApplyFlag, "nope", "x"], out _, out _));
        Assert.ThrowsAny<Exception>(() =>
            UpdateApplier.TryParseArgs([UpdateApplier.ApplyFlag], out _, out _));
    }

    [Fact]
    public void BuildApplyArguments_quotes_the_target_path()
    {
        string args = UpdateApplier.BuildApplyArguments(99, @"D:\Apps\Quick Text\QuickText.exe");
        Assert.Equal(UpdateApplier.ApplyFlag + " 99 \"D:\\Apps\\Quick Text\\QuickText.exe\"", args);
    }

    [Fact]
    public void ReplaceExecutable_overwrites_the_target_when_the_pid_is_already_gone()
    {
        string source = Path.Combine(_work, "new.exe");
        string target = Path.Combine(_work, "install", "QuickText.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.WriteAllText(source, "new-build");
        File.WriteAllText(target, "old-build");

        // A PID that never existed throws ArgumentException inside WaitForProcessExit and is
        // treated as "already exited" — the same race as a fast shutdown.
        UpdateApplier.ReplaceExecutable(source, target, waitForPid: 2_000_000_001,
            waitTimeout: TimeSpan.FromSeconds(1),
            copyRetryBudget: TimeSpan.FromSeconds(2));

        Assert.Equal("new-build", File.ReadAllText(target));
    }

    [Fact]
    public void ReplaceExecutable_refuses_to_copy_a_file_onto_itself()
    {
        string exe = Path.Combine(_work, "same.exe");
        File.WriteAllText(exe, "x");
        Assert.ThrowsAny<Exception>(() =>
            UpdateApplier.ReplaceExecutable(exe, exe, waitForPid: 2_000_000_001,
                waitTimeout: TimeSpan.FromSeconds(1)));
    }
}
