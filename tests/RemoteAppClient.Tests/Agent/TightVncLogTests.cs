using RemoteAgent.Vnc;

namespace RemoteAppClient.Tests.Agent;

/// <summary>From TightVNC 2.8.91 the service log is TightVNC's own business: its folder, its rotation.</summary>
public class TightVncLogTests
{
    [Theory]
    [InlineData("2.8.91.0")]
    [InlineData("2.8.92.0")]
    [InlineData("2.9.0.0")]
    public void From_2_8_91_TightVNC_keeps_its_own_log(string version) =>
        Assert.True(TightVncLog.KeepsOwnLog(version));

    [Theory]
    [InlineData("2.8.90.0")]
    [InlineData("2.8.87.0")]
    [InlineData(null)]          // not installed, or the version could not be read: the old way
    [InlineData("")]
    [InlineData("2, 8, 91, 0")] // a raw comma form is never what the agent reads; not trusted either
    public void Before_it_the_agent_looks_after_the_log(string? version) =>
        Assert.False(TightVncLog.KeepsOwnLog(version));

    private static string NewTemp() => Path.Combine(Path.GetTempPath(), "tvnclog-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void An_empty_old_folder_is_removed()
    {
        var d = NewTemp(); Directory.CreateDirectory(d);
        Assert.True(TightVncLog.RemoveEmptyLegacyFolder(d));
        Assert.False(Directory.Exists(d));
    }

    [Fact]
    public void No_old_folder_is_nothing_to_do() =>
        Assert.True(TightVncLog.RemoveEmptyLegacyFolder(NewTemp()));

    [Fact]
    public void An_old_folder_that_still_holds_a_file_is_kept()
    {
        var d = NewTemp(); Directory.CreateDirectory(d);
        try
        {
            File.WriteAllText(Path.Combine(d, "tvnserver.log"), "x");
            Assert.False(TightVncLog.RemoveEmptyLegacyFolder(d));
            Assert.True(File.Exists(Path.Combine(d, "tvnserver.log")));
        }
        finally { Directory.Delete(d, recursive: true); }
    }

    [Fact]
    public void A_link_in_place_of_the_old_folder_is_not_touched()
    {
        var target = NewTemp(); Directory.CreateDirectory(target);
        var link = NewTemp();
        try
        {
            try { Directory.CreateSymbolicLink(link, target); }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException) { return; }   // no right to make links here
            Assert.False(TightVncLog.RemoveEmptyLegacyFolder(link));
            Assert.True(Directory.Exists(link));
            Assert.True(Directory.Exists(target));
        }
        finally
        {
            if (Directory.Exists(link)) Directory.Delete(link);
            Directory.Delete(target);
        }
    }

    [Fact]
    public void The_two_folders() =>
        Assert.Multiple(
            () => Assert.EndsWith(Path.Combine("TightVNC2-Logs", "Service"), TightVncLog.Directory(ownLog: true)),
            () => Assert.EndsWith(Path.DirectorySeparatorChar + "TightVNC", TightVncLog.Directory(ownLog: false)));
}
