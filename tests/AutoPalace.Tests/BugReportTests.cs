using System;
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

    private const string Answered = """
        {"ok":true,"answers":[{"id":12,"sentAt":"2026-12-26T10:00:00.5+00:00","topic":"death","text":"It died","status":"fixed","reply":"Fixed in the next version.","answeredAt":"2026-12-26T12:00:00.123456+00:00"}]}
        """;

    [Fact]
    public void An_answer_is_new_until_read_and_again_when_it_changes()
    {
        var answers = BugAnswers.Read(Answered);
        var a = Assert.Single(answers);
        Assert.Equal((12, "Fixed", "Fixed in the next version."), (a.Id, a.Standing, a.Reply));
        Assert.True(BugAnswers.Unread(answers, default));
        Assert.False(BugAnswers.Unread(answers, a.AnsweredAt));
        Assert.True(BugAnswers.Unread([a with { AnsweredAt = a.AnsweredAt.AddHours(1) }], a.AnsweredAt));
    }

    [Fact]
    public void Answers_are_asked_for_only_after_a_report()
    {
        var now = new DateTime(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);
        Assert.False(BugAnswers.Waiting(null, now));
        Assert.True(BugAnswers.Waiting(now.AddDays(-59), now));
        Assert.False(BugAnswers.Waiting(now.AddDays(-61), now));
    }
}
