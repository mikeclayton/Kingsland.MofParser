using Kingsland.MofParser.Syntax;
using NUnit.Framework;
using System.Text;

namespace Kingsland.MofParser.Lexer.UnitTests.Syntax;

/// <summary>
/// Tests that the source can always be recreated from the tokens. All of the checks are in <see cref="LexerAssert.Lex"/>.
/// </summary>
[TestFixture]
public static class RoundtripTests
{

    private static readonly string SamplesPath =
        Path.Combine(TestContext.CurrentContext.TestDirectory, "Samples");

    public static IEnumerable<TestCaseData> GetSamples()
    {
        return Directory.EnumerateFiles(RoundtripTests.SamplesPath, "*.mo?", SearchOption.AllDirectories)
            .Select(path => new TestCaseData(path).SetArgDisplayNames(Path.GetFileName(path)));
    }

    [TestCaseSource(nameof(GetSamples))]
    public static void ShouldRoundtripSamples(string path)
    {
        var result = LexerAssert.Lex(File.ReadAllText(path));
        Assert.That(result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error), Is.Empty);
    }

    private const string Snippet =
        "#pragma include (\"a.mof\")\r\n" +
        "/* c1 **/ [Key, Max(-0x1F)] // c2\n" +
        "class A_B : C { Integer P[] = { 101b, 017, +1.5e-3, .5 };\r" +
        "\tString S = \"\\\"\\x1F600\\\\\" \"\U0001F600\"; };\r\n" +
        "instance of A_B as $Alias { E = X.Y; N = null; };";

    /// <summary>
    /// Make sure it can cope with the file ending in the middle of anything.
    /// </summary>
    [Test]
    public static void ShouldRoundtripTruncatedText()
    {
        for (var length = 0; length <= Snippet.Length; length++)
        {
            LexerAssert.Lex(Snippet[..length]);
            LexerAssert.Lex(Snippet[length..]);
        }
    }

    [Test]
    public static void ShouldRoundtripRandomText()
    {
        const string chars = "\"\"\\\\//**++--..##$$00179bBxXeEaz_{}[]():,=; \t\r\n\f'@\u00e9\uFFFF\uD83D\uDE00";
        // use a fixed seed so that any failures are repeatable
        var random = new Random(12345);
        for (var i = 0; i < 20_000; i++)
        {
            var builder = new StringBuilder();
            var length = random.Next(1, 30);
            for (var j = 0; j < length; j++)
            {
                builder.Append(chars[random.Next(chars.Length)]);
            }
            LexerAssert.Lex(builder.ToString());
        }
    }

}
