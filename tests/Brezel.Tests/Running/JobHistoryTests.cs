using Brezel.Running;
using Xunit;

namespace Brezel.Tests.Running;

public class JobHistoryTests
{
    [Fact]
    public void Append_ReadLast_RoundTrips()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        try
        {
            var h = new JobHistory(dir);
            var rec = new RunRecord("backup", DateTimeOffset.UtcNow, 1234, 0);
            h.Append(rec);
            var last = h.ReadLast("backup");
            Assert.NotNull(last);
            Assert.Equal("backup", last.Name);
            Assert.Equal(0, last.ExitCode);
            Assert.True(last.Success);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void ReadLast_ReturnsLastForJob()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        try
        {
            var h = new JobHistory(dir);
            h.Append(new RunRecord("backup", DateTimeOffset.UtcNow, 100, 1));
            h.Append(new RunRecord("backup", DateTimeOffset.UtcNow, 200, 0));
            h.Append(new RunRecord("other",  DateTimeOffset.UtcNow, 50,  0));
            var last = h.ReadLast("backup");
            Assert.NotNull(last);
            Assert.Equal(200, last.DurationMs);
            Assert.Equal(0, last.ExitCode);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void ReadAll_ReturnsAllRecords()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        try
        {
            var h = new JobHistory(dir);
            h.Append(new RunRecord("a", DateTimeOffset.UtcNow, 1, 0));
            h.Append(new RunRecord("b", DateTimeOffset.UtcNow, 2, 1));
            Assert.Equal(2, h.ReadAll().Count());
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void ReadLast_MissingFile_ReturnsNull()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        try
        {
            var h = new JobHistory(dir);
            Assert.Null(h.ReadLast("missing"));
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
}
