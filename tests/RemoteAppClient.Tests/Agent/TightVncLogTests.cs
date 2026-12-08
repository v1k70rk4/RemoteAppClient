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

    [Fact]
    public void The_two_folders() =>
        Assert.Multiple(
            () => Assert.EndsWith(Path.Combine("TightVNC2-Logs", "Service"), TightVncLog.Directory(ownLog: true)),
            () => Assert.EndsWith(Path.DirectorySeparatorChar + "TightVNC", TightVncLog.Directory(ownLog: false)));
}
