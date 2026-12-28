using System.ComponentModel;
using System.Diagnostics;

namespace Kyuto.Storage;

public readonly record struct ToolResult(int ExitCode, string Output);

/// <summary>
/// Runs a short command and returns its output. The input, when there is one, travels on stdin (never as an
/// argument, so a secret never shows in a process list). Null when the program is not installed, fails to start or
/// takes longer than the timeout (it is killed then). Cancelling the token kills it and throws.
/// </summary>
public static class ProcessTool
{
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(10);

    public static async Task<ToolResult?> RunAsync(string file, IEnumerable<string> args, string? input = null, TimeSpan? timeout = null, CancellationToken ct = default)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(timeout ?? DefaultTimeout);

        Process? process = null;

        try
        {
            process = Process.Start(new ProcessStartInfo(file, args)
            {
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            });

            if (process is null)
                return null;

            if (input is not null)
                await process.StandardInput.WriteAsync(input.AsMemory(), limit.Token);

            process.StandardInput.Close();

            var (output, _) = await process.ReadAllTextAsync(limit.Token); // both streams, so neither can block it
            await process.WaitForExitAsync(limit.Token);

            return new ToolResult(process.ExitCode, output);
        }
        catch (Exception ex) when (ex is Win32Exception or IOException)
        {
            return null;
        }
        catch (OperationCanceledException)
        {
            try { process?.Kill(entireProcessTree: true); }
            catch { /* already gone */ }

            if (ct.IsCancellationRequested)
                throw;

            return null; // timeout
        }
        finally
        {
            process?.Dispose();
        }
    }
}
