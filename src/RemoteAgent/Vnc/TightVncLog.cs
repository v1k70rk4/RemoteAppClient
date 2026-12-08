namespace RemoteAgent.Vnc;

/// <summary>
/// Where TightVNC's service log is, with <c>SaveLogToAllUsersPath</c> on, and who looks after it.
///
/// Up to 2.8.90 the log sat in <c>%ProgramData%\TightVNC</c>, a folder TightVNC never secured or rotated: the agent
/// made and secured the folder and kept the files from growing. From 2.8.91 TightVNC keeps its own: the service log
/// is <c>%ProgramData%\TightVNC2-Logs\Service\tvnserver.log</c> in folders it creates with a protected ACL and checks
/// the owner of, it rotates the file at every start (five copies, <c>tvnserver.1.log</c> …), and its installer
/// removes the old folder. The agent then leaves both alone: re-creating the old folder would only undo that.
/// </summary>
public static class TightVncLog
{
    /// <summary>The first version that keeps its own log.</summary>
    public static readonly Version OwnLogFrom = new(2, 8, 91);

    /// <summary>True when this TightVNC version (the tvnserver.exe file version) keeps its own log.</summary>
    public static bool KeepsOwnLog(string? version) =>
        Version.TryParse(version, out var v) && v >= OwnLogFrom;

    /// <summary>The service log's folder for a TightVNC that does (or does not) keep its own log.</summary>
    public static string Directory(bool ownLog) =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            ownLog ? Path.Combine("TightVNC2-Logs", "Service") : "TightVNC");
}
