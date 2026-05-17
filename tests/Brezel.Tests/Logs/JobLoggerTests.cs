using Brezel.Logs;
using Xunit;

namespace Brezel.Tests.Logs;

public class JobLoggerTests
{
    [Fact]
    public void JobLogger_WritesFile()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        try
        {
            using var logger = new JobLogger(dir, "myjob");
            logger.Write("hello from test");
            Assert.True(File.Exists(logger.LogPath));
            // file content checked after Dispose
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void JobLogger_ContentFlushedAfterDispose()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        string path;
        try
        {
            using (var logger = new JobLogger(dir, "myjob"))
            {
                logger.Write("line1");
                logger.Write("line2");
                path = logger.LogPath;
            }
            var content = File.ReadAllText(path);
            Assert.Contains("line1", content);
            Assert.Contains("line2", content);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void Rotate_KeepsOnlyNFiles()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(dir);
        try
        {
            for (int i = 1; i <= 8; i++)
                File.WriteAllText(Path.Combine(dir, $"run-2026050{i}-120000.log"), "x");

            JobLogger.Rotate(dir, keep: 5);
            Assert.Equal(5, Directory.GetFiles(dir, "run-*.log").Length);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
}
