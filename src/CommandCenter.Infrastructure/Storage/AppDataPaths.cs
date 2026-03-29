namespace CommandCenter.Infrastructure.Storage;

public sealed class AppDataPaths
{
    public AppDataPaths()
    {
        RootDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CommandCenter");

        DatabasePath = Path.Combine(RootDirectory, "command-center.db");
        LogsDirectory = Path.Combine(RootDirectory, "logs");
        SandboxWorkspacePath = Path.Combine(Path.GetTempPath(), "CommandCenter", "sandbox");
    }

    public string RootDirectory { get; }

    public string DatabasePath { get; }

    public string LogsDirectory { get; }

    public string SandboxWorkspacePath { get; }
}
