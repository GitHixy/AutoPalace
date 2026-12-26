using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using AutoPalace.Learning;
using Xunit;

namespace AutoPalace.Tests;

public class BugReportTests
{
    private static string Unpack(byte[] packed)
    {
        using var zip = new GZipStream(new MemoryStream(packed), CompressionMode.Decompress);
        using var text = new StreamReader(zip, Encoding.UTF8);
        return text.ReadToEnd();
    }

    [Fact]
    public void TakesTheWindowsUserAndTheCharacterOut()
    {
        var log = "loaded from C:\\Users\\some one\\AppData\\x.json\nat C:/users/other/y.cs\nTataru Taru drank a potion";
        Assert.Equal("loaded from C:\\Users\\...\\AppData\\x.json\nat C:/users/.../y.cs\n(you) drank a potion", BugReport.WithoutNames(log, "Tataru Taru"));
    }

    [Fact]
    public void LeavesALogWithoutNamesAlone()
        => Assert.Equal("Floor 5: exploring", BugReport.WithoutNames("Floor 5: exploring", null));

    [Fact]
    public void KeepsEverythingWhenItFits()
        => Assert.Equal("head\none\ntwo", Unpack(BugReport.Pack("head", ["one", "two"])));

    [Fact]
    public void TooLongALogKeepsItsEnd()
    {
        // Random text doesn't compress.
        var lines = Enumerable.Range(0, 200).Select(i => $"{i} {Convert.ToHexString(RandomNumberGenerator.GetBytes(100))}").ToList();
        var packed = BugReport.Pack("head", lines, 8000);
        Assert.InRange(packed.Length, 1, 8000);
        var text = Unpack(packed);
        Assert.StartsWith("head\n", text);
        Assert.EndsWith(lines[^1], text);
        Assert.DoesNotContain(lines[0], text);
    }
}
