using System.Diagnostics;
using System.Text;

namespace CommandCenter.Infrastructure;

internal static class ProcessProbe
{
    public static async Task<(bool Success, string Message)> CheckExecutableAsync(
        string executable,
        string? arguments = null,
        CancellationToken cancellationToken = default)
    {
        var psi = new ProcessStartInfo
        {
            FileName = executable,
            Arguments = arguments ?? string.Empty,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        try
        {
            using var process = new Process { StartInfo = psi };
            var stdout = new StringBuilder();
            var stderr = new StringBuilder();

            process.OutputDataReceived += (_, args) =>
            {
                if (!string.IsNullOrWhiteSpace(args.Data))
                {
                    stdout.AppendLine(args.Data);
                }
            };

            process.ErrorDataReceived += (_, args) =>
            {
                if (!string.IsNullOrWhiteSpace(args.Data))
                {
                    stderr.AppendLine(args.Data);
                }
            };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            await process.WaitForExitAsync(cancellationToken);

            var message = stderr.Length > 0 ? stderr.ToString().Trim() : stdout.ToString().Trim();
            return (process.ExitCode == 0, string.IsNullOrWhiteSpace(message) ? "Ready" : message);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }
}
