using System.Diagnostics;

namespace W0ltDriverInstaller.Services;

public sealed class ProcessRunner(LocalizationService localization)
{
    private readonly LocalizationService _localization = localization;
    private static readonly HashSet<string> AllowedTools = new(StringComparer.OrdinalIgnoreCase)
        { "pnputil.exe", "dism.exe", "netsh.exe", "powercfg.exe", "expand.exe" };

    public async Task<ProcessResult> RunAsync(string executable, IEnumerable<string> arguments,
        Action<string, bool>? onLine, CancellationToken cancellationToken)
    {
        var toolName = Path.GetFileName(executable);
        if (!AllowedTools.Contains(toolName))
            throw new InvalidOperationException(_localization.Format("tool_not_allowed", executable));

        var startInfo = new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.SystemDirectory, toolName),
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (var argument in arguments)
            startInfo.ArgumentList.Add(argument);

        using var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
        try
        {
            if (!process.Start())
                throw new InvalidOperationException(_localization.Format("tool_start_failed_detail", executable));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new InvalidOperationException(_localization.Format("tool_start_failed", executable), ex);
        }

        using var registration = cancellationToken.Register(() =>
        {
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
            catch (InvalidOperationException) { }
            catch (System.ComponentModel.Win32Exception) { }
        });

        var stdout = ReadLinesAsync(process.StandardOutput, false, onLine, cancellationToken);
        var stderr = ReadLinesAsync(process.StandardError, true, onLine, cancellationToken);
        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        await Task.WhenAll(stdout, stderr).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        return new ProcessResult(process.ExitCode);
    }

    private static async Task ReadLinesAsync(StreamReader reader, bool isError,
        Action<string, bool>? callback, CancellationToken token)
    {
        while (await reader.ReadLineAsync(token).ConfigureAwait(false) is { } line)
            callback?.Invoke(line, isError);
    }
}

public sealed record ProcessResult(int ExitCode)
{
    public bool Success => ExitCode == 0;
}
