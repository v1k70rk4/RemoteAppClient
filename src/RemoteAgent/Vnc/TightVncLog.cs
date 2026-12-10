namespace RemoteAgent.Vnc;

/// <summary>
/// Where TightVNC's service log is, with <c>SaveLogToAllUsersPath</c> on, and who looks after it.
///
/// Up to 2.8.90 the log sat in <c>%ProgramData%\TightVNC</c>, a folder TightVNC never secured or rotated: the agent
/// made and secured the folder and kept the files from growing. From 2.8.91 TightVNC keeps its own: the service log
/// is <c>%ProgramData%\TightVNC2-Logs\Service\tvnserver.log</c> in folders it creates with a protected ACL and checks
/// the owner of, it rotates the file at every start (five copies, <c>tvnserver.1.log</c> …), and its installer
/// removes the old logs. The agent then leaves the new folder alone, no longer makes the old one, and removes the
/// old one once it is empty (the installer leaves the empty folder behind).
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

    /// <summary>
    /// Removes the old log folder when it is a real, empty folder. True when there is nothing more to do: it is
    /// gone or was never there. A folder that still holds anything, or a link in its place, is left as it is.
    /// </summary>
    public static bool RemoveEmptyLegacyFolder(string folder)
    {
        try
        {
            var dir = new DirectoryInfo(folder);
            if (!dir.Exists) return true;
            if (dir.Attributes.HasFlag(FileAttributes.ReparsePoint)) return false;   // not a folder of ours
            if (dir.EnumerateFileSystemInfos().Any()) return false;
            dir.Delete(recursive: false);   // fails rather than takes anything that appeared meanwhile
            return true;
        }
        catch { return false; }
    }
}
