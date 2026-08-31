using DataBrokerFingerprint.Core.Privacy;
using DataBrokerFingerprint.Core.Reporting;

namespace DataBrokerFingerprint.Tests;

public sealed class NoPersistenceTests
{
    [Fact]
    public void ForbiddenDirectories_IncludesAppDataProductFolder()
    {
        var expected = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Skywere Industries",
            "DataBrokerFingerprint");

        Assert.Equal(expected, NoPersistenceGuard.ForbiddenRoamingFolder);
        Assert.Contains(expected, NoPersistenceGuard.ForbiddenDirectories(), StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task WriteUserChosenFileAsync_RefusesForbiddenRoamingFolder()
    {
        var path = Path.Combine(NoPersistenceGuard.ForbiddenRoamingFolder, "must-not-write.md");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ReportRenderer.WriteUserChosenFileAsync(path, "no-pii", CancellationToken.None));

        Assert.False(File.Exists(path));
    }

    [Fact]
    public async Task WriteUserChosenFileAsync_AllowsTempPath_ThenDeletesFile()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dbf-export-{Guid.NewGuid():N}.md");

        try
        {
            await ReportRenderer.WriteUserChosenFileAsync(path, "# export\r\n", CancellationToken.None);
            Assert.True(File.Exists(path));
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }

        Assert.False(File.Exists(path));
    }
}
