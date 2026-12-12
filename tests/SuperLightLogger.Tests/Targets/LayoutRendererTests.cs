using System;
using System.Globalization;
using Microsoft.Extensions.Logging;
using SuperLightLogger;
using Xunit;

namespace SuperLightLogger.Tests.Targets;

/// <summary>
/// <see cref="LayoutRenderer"/> のテンプレート解析・描画テスト。
/// </summary>
public class LayoutRendererTests
{
    private static LogEvent MakeEvent(
        DateTime? timestamp = null,
        LogLevel level = LogLevel.Information,
        string logger = "MyApp.MyClass",
        string message = "hello",
        Exception? exception = null,
        int threadId = 42,
        string? threadName = null)
        => new LogEvent(
            timestamp ?? new DateTime(2026, 4, 14, 15, 30, 45, DateTimeKind.Local).AddTicks(1234),
            level,
            logger,
            message,
            exception,
            threadId,
            threadName);

    // ───────────── リテラル ─────────────

    [Fact]
    public void PlainText_RendersAsIs()
    {
        var r = new LayoutRenderer("こんにちは");
        Assert.Equal("こんにちは", r.Render(MakeEvent()));
    }

    [Fact]
    public void Empty_RendersEmpty()
    {
        var r = new LayoutRenderer(string.Empty);
        Assert.Equal(string.Empty, r.Render(MakeEvent()));
    }

    [Fact]
    public void Escape_BackslashDollar_RendersAsDollar()
    {
        // \$ は $ リテラルとして escape される (リテラル ${ を書きたい場合のため)
        var r = new LayoutRenderer(@"a\${level}b");
        Assert.Equal("a${level}b", r.Render(MakeEvent()));
    }

    [Fact]
    public void Escape_DoubleBackslash_RendersAsBackslash()
    {
        var r = new LayoutRenderer(@"a\\b");
        Assert.Equal(@"a\b", r.Render(MakeEvent()));
    }

    [Fact]
    public void WindowsPath_PreservesBackslashes()
    {
        // Windows パスのバックスラッシュ (\U, \s, \A 等) は escape ではなく literal として残る
        var r = new LayoutRenderer(@"C:\Users\szk\app\log.txt");
        Assert.Equal(@"C:\Users\szk\app\log.txt", r.Render(MakeEvent()));
    }

    // ───────────── レベル ─────────────

    [Theory]
    [InlineData(LogLevel.Trace, "Trace")]
    [InlineData(LogLevel.Debug, "Debug")]
    [InlineData(LogLevel.Information, "Info")]
    [InlineData(LogLevel.Warning, "Warn")]
    [InlineData(LogLevel.Error, "Error")]
    [InlineData(LogLevel.Critical, "Fatal")]
    public void Level_RendersExpectedString(LogLevel level, string expected)
    {
        var r = new LayoutRenderer("${level}");
        Assert.Equal(expected, r.Render(MakeEvent(level: level)));
    }

    [Fact]
    public void Level_Uppercase_True()
    {
        var r = new LayoutRenderer("${level:uppercase=true}");
        Assert.Equal("INFO", r.Render(MakeEvent(level: LogLevel.Information)));
    }

    [Fact]
    public void Level_Lowercase_True()
    {
        var r = new LayoutRenderer("${level:lowercase=true}");
        Assert.Equal("warn", r.Render(MakeEvent(level: LogLevel.Warning)));
    }

    [Fact]
    public void Level_Padding_Positive_RightAligns()
    {
        // NLog 互換: 正の padding は右寄せ (左に空白を詰める)
        var r = new LayoutRenderer("${level:padding=8}");
        Assert.Equal("    Info", r.Render(MakeEvent(level: LogLevel.Information)));
    }

    [Fact]
    public void Level_Padding_Negative_LeftAligns()
    {
        // NLog 互換: 負の padding は左寄せ (右に空白を詰める)
        var r = new LayoutRenderer("${level:padding=-8}");
        Assert.Equal("Info    ", r.Render(MakeEvent(level: LogLevel.Information)));
    }

    // ───────────── 日付 ─────────────

    [Fact]
    public void Date_DefaultFormat_IsLongDate()
    {
        var ts = new DateTime(2026, 4, 14, 15, 30, 45, DateTimeKind.Local).AddTicks(1234);
        var r = new LayoutRenderer("${date}");
        Assert.Equal(ts.ToString("yyyy-MM-dd HH:mm:ss.ffff", CultureInfo.InvariantCulture), r.Render(MakeEvent(timestamp: ts)));
    }

    [Fact]
    public void Date_CustomFormat_FromBody()
    {
        var ts = new DateTime(2026, 4, 14);
        var r = new LayoutRenderer("${date:format=yyyyMMdd}");
        Assert.Equal("20260414", r.Render(MakeEvent(timestamp: ts)));
    }

    [Fact]
    public void Date_FormatWithEscapedColon_Works()
    {
        var ts = new DateTime(2026, 4, 14, 1, 2, 3);
        var r = new LayoutRenderer(@"${date:format=HH\:mm\:ss}");
        Assert.Equal("01:02:03", r.Render(MakeEvent(timestamp: ts)));
    }

    [Fact]
    public void ShortDate_RendersYyyyMMdd()
    {
        var ts = new DateTime(2026, 4, 14, 15, 30, 45);
        var r = new LayoutRenderer("${shortdate}");
        Assert.Equal("2026-04-14", r.Render(MakeEvent(timestamp: ts)));
    }

    [Fact]
    public void LongDate_RendersFullPrecision()
    {
        var ts = new DateTime(2026, 4, 14, 15, 30, 45).AddTicks(1234);
        var r = new LayoutRenderer("${longdate}");
        Assert.Equal(ts.ToString("yyyy-MM-dd HH:mm:ss.ffff", CultureInfo.InvariantCulture), r.Render(MakeEvent(timestamp: ts)));
    }

    // ───────────── 標準フィールド ─────────────

    [Fact]
    public void Logger_RendersCategoryName()
    {
        var r = new LayoutRenderer("${logger}");
        Assert.Equal("MyApp.MyClass", r.Render(MakeEvent(logger: "MyApp.MyClass")));
    }

    [Fact]
    public void Message_RendersMessageText()
    {
        var r = new LayoutRenderer("${message}");
        Assert.Equal("テストメッセージ", r.Render(MakeEvent(message: "テストメッセージ")));
    }

    [Fact]
    public void ThreadId_RendersInteger()
    {
        var r = new LayoutRenderer("${threadid}");
        Assert.Equal("99", r.Render(MakeEvent(threadId: 99)));
    }

    [Theory]
    [InlineData(int.MaxValue, "2147483647")]
    [InlineData(int.MinValue, "-2147483648")]
    public void ThreadId_RendersBoundaryValuesInvariant(int threadId, string expected)
    {
        // stackalloc 経路の桁数上限と、カルチャに依存しない符号表記を確認する。
        var r = new LayoutRenderer("${threadid}");
        Assert.Equal(expected, r.Render(MakeEvent(threadId: threadId)));
    }

    [Fact]
    public void Newline_RendersEnvironmentNewLine()
    {
        var r = new LayoutRenderer("a${newline}b");
        Assert.Equal("a" + Environment.NewLine + "b", r.Render(MakeEvent()));
    }

    [Fact]
    public void MachineName_RendersEnvironmentMachineName()
    {
        var r = new LayoutRenderer("${machinename}");
        Assert.Equal(Environment.MachineName, r.Render(MakeEvent()));
    }

    // ───────────── 例外 ─────────────

    [Fact]
    public void Exception_NoException_RendersEmpty()
    {
        var r = new LayoutRenderer("${exception}");
        Assert.Equal(string.Empty, r.Render(MakeEvent(exception: null)));
    }

    [Fact]
    public void Exception_FormatMessage_RendersMessage()
    {
        var ex = new InvalidOperationException("boom");
        var r = new LayoutRenderer("${exception:format=message}");
        Assert.Equal("boom", r.Render(MakeEvent(exception: ex)));
    }

    [Fact]
    public void Exception_FormatType_RendersFullTypeName()
    {
        var ex = new InvalidOperationException("boom");
        var r = new LayoutRenderer("${exception:format=type}");
        Assert.Equal("System.InvalidOperationException", r.Render(MakeEvent(exception: ex)));
    }

    [Fact]
    public void Exception_FormatToString_RendersFullToString()
    {
        var ex = new InvalidOperationException("boom");
        var r = new LayoutRenderer("${exception:format=tostring}");
        var rendered = r.Render(MakeEvent(exception: ex));
        Assert.Contains("InvalidOperationException", rendered);
        Assert.Contains("boom", rendered);
    }

    private sealed class PathException : Exception
    {
        public override string Message => "../message";
        public override string? StackTrace => "../stack";
        public override string ToString() => "../string";
    }

    [Theory]
    [InlineData("", "../string", ".._string")]
    [InlineData(":format=tostring", "../string", ".._string")]
    [InlineData(":format=unknown", "../string", ".._string")]
    [InlineData(":format=message", "../message", ".._message")]
    [InlineData(":format=stacktrace", "../stack", ".._stack")]
    [InlineData(":format=type", "SuperLightLogger.Tests.Targets.LayoutRendererTests+PathException", "SuperLightLogger.Tests.Targets.LayoutRendererTests+PathException")]
    public void Exception_Formats_PreserveLogTextAndSanitizePath(string format, string raw, string safe)
    {
        var ev = MakeEvent(exception: new PathException());
        string token = "${exception" + format + "}";
        Assert.Equal(raw, new LayoutRenderer(token).Render(ev));
        Assert.Equal(safe, new LayoutRenderer(token, sanitizeForFilePath: true).Render(ev));
        Assert.Equal(safe, new LayoutRenderer("${onexception:" + token + "}", sanitizeForFilePath: true).Render(ev));
    }

    [Fact]
    public void ProcessId_RendersCurrentProcessIdRepeatedly()
    {
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        string expected = process.Id.ToString(CultureInfo.InvariantCulture);
        var renderer = new LayoutRenderer("${processid}");
        Assert.Equal(expected, renderer.Render(MakeEvent()));
        Assert.Equal(expected, renderer.Render(MakeEvent()));
    }

    // ───────────── onexception (ネスト) ─────────────

    [Fact]
    public void OnException_NoException_OmitsBody()
    {
        var r = new LayoutRenderer("msg${onexception:${newline}${exception:format=message}}");
        Assert.Equal("msg", r.Render(MakeEvent(exception: null)));
    }

    [Fact]
    public void OnException_WithException_RendersBody()
    {
        var ex = new InvalidOperationException("boom");
        var r = new LayoutRenderer("msg${onexception:${newline}${exception:format=message}}");
        Assert.Equal("msg" + Environment.NewLine + "boom", r.Render(MakeEvent(exception: ex)));
    }

    // ───────────── 統合: NLog 互換デフォルトレイアウト ─────────────

    [Fact]
    public void DefaultLayout_NoException_FormatMatches()
    {
        var ts = new DateTime(2026, 4, 14, 15, 30, 45).AddTicks(1234);
        var template = @"${date:format=yyyy-MM-dd HH\:mm\:ss.ffff} [${level:uppercase=true}] [${threadid}] ${message}${onexception:${newline}${exception:format=tostring}}";
        var r = new LayoutRenderer(template);
        var output = r.Render(MakeEvent(timestamp: ts, level: LogLevel.Information, message: "ハロー", threadId: 7));

        Assert.Equal("2026-04-14 15:30:45.0001 [INFO] [7] ハロー", output);
    }

    [Fact]
    public void DefaultLayout_WithException_AppendsStack()
    {
        var ts = new DateTime(2026, 4, 14, 15, 30, 45);
        var ex = new InvalidOperationException("失敗");
        var template = @"${date:format=yyyy-MM-dd HH\:mm\:ss.ffff} [${level:uppercase=true}] [${threadid}] ${message}${onexception:${newline}${exception:format=tostring}}";
        var r = new LayoutRenderer(template);
        var output = r.Render(MakeEvent(timestamp: ts, level: LogLevel.Error, message: "エラー", exception: ex, threadId: 7));

        Assert.StartsWith("2026-04-14 15:30:45.0000 [ERROR] [7] エラー" + Environment.NewLine, output);
        Assert.Contains("InvalidOperationException", output);
        Assert.Contains("失敗", output);
    }

    // ───────────── 未知レンダラ ─────────────

    [Fact]
    public void UnknownRenderer_LiteralizedAsIs()
    {
        var r = new LayoutRenderer("${unknownthing:foo=bar}");
        Assert.Equal("${unknownthing:foo=bar}", r.Render(MakeEvent()));
    }

    // ───────────── sanitizeForFilePath モード (パストラバーサル防御 #D-007) ─────────────

    [Fact]
    public void Logger_WithPathSeparator_SanitizedInFilePathMode()
    {
        // ロガー名にパス区切り文字を含めた攻撃文字列を ${logger} で展開すると、
        // sanitizeForFilePath モードでは / \ : および Path.GetInvalidFileNameChars が _ に置換される。
        // テンプレートのリテラル部 ("logs/" や ".log") の '/' は変換せず、${logger} 内のトークン展開のみサニタイズ対象。
        var r = new LayoutRenderer("logs/${logger}.log", sanitizeForFilePath: true);
        var path = r.Render(MakeEvent(logger: "../../etc/passwd"));
        Assert.Equal("logs/.._.._etc_passwd.log", path);
    }

    [Fact]
    public void Logger_WithBackslash_SanitizedInFilePathMode()
    {
        var r = new LayoutRenderer("${logger}", sanitizeForFilePath: true);
        var rendered = r.Render(MakeEvent(logger: @"foo\bar"));
        Assert.Equal("foo_bar", rendered);
    }

    [Fact]
    public void Logger_WithEveryInvalidFileNameChar_SanitizedInFilePathMode()
    {
        // 参照表による判定が Path.GetInvalidFileNameChars() の全文字を漏れなく '_' にし、
        // それ以外 (非 ASCII を含む) はそのまま残すことを OS ごとの実集合で確認する。
        char[] invalid = Path.GetInvalidFileNameChars();
        string logger = "a" + new string(invalid) + "日本語-b.c";
        string expected = "a" + new string('_', invalid.Length) + "日本語-b.c";

        var r = new LayoutRenderer("${logger}", sanitizeForFilePath: true);

        Assert.Equal(expected, r.Render(MakeEvent(logger: logger)));
    }

    [Theory]
    [InlineData("CON", "_CON")]
    [InlineData("con.txt", "_con.txt")]
    [InlineData("NUL", "_NUL")]
    [InlineData("COM1", "_COM1")]
    [InlineData("LPT9.log", "_LPT9.log")]
    [InlineData("CONSOLE", "CONSOLE")]
    [InlineData("COM10", "COM10")]
    public void Logger_WithWindowsReservedName_SanitizedInFilePathMode(string logger, string expected)
    {
        var r = new LayoutRenderer("${logger}", sanitizeForFilePath: true);

        Assert.Equal(expected, r.Render(MakeEvent(logger: logger)));
    }

    [Theory]
    [InlineData(".")]
    [InlineData("..")]
    public void Logger_WithTraversalSegment_SanitizedInFilePathMode(string logger)
    {
        var r = new LayoutRenderer("logs/${logger}/app.log", sanitizeForFilePath: true);

        Assert.Equal("logs/_/app.log", r.Render(MakeEvent(logger: logger)));
    }

    [Fact]
    public void Logger_WithoutSanitize_PreservesRawValueInLayoutMode()
    {
        // sanitizeForFilePath を渡さない (デフォルト false) と従来通り raw 出力 (= log 行用)
        var r = new LayoutRenderer("${logger}");
        Assert.Equal("../../etc/passwd", r.Render(MakeEvent(logger: "../../etc/passwd")));
    }

    [Fact]
    public void ThreadName_WithPathSeparator_SanitizedInFilePathMode()
    {
        var r = new LayoutRenderer("${threadname}", sanitizeForFilePath: true);
        Assert.Equal("worker_1", r.Render(MakeEvent(threadName: "worker/1")));
    }

    [Fact]
    public void WildcardTimeTokens_NestedInOnException_RenderedAsSentinel()
    {
        // 保持掃除の検索パターン用描画では、onexception 内の日時トークンも番兵になること。
        var r = new LayoutRenderer("app_${onexception:${shortdate}}.log", sanitizeForFilePath: true, wildcardTimeTokens: true);
        Assert.Equal("app_" + LayoutRenderer.TimeWildcardSentinel + ".log",
            r.Render(MakeEvent(exception: new InvalidOperationException())));
    }
}
