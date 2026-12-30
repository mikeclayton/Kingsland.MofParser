using Kingsland.MofParser.Text;
using NUnit.Framework;

namespace Kingsland.MofParser.Lexer.UnitTests.Text;

[TestFixture]
public static class SourceTextTests
{

    [TestCase("", new[] { "" })]
    [TestCase("aaa", new[] { "aaa" })]
    [TestCase("\n", new[] { "", "" })]
    [TestCase("\r\n", new[] { "", "" })]
    [TestCase("aaa\r\nbbb", new[] { "aaa", "bbb" })]
    [TestCase("aaa\r\nbbb\r\n", new[] { "aaa", "bbb", "" })]
    [TestCase("a\rb\nc\r\nd", new[] { "a", "b", "c", "d" })]
    // "\n\r" is *two* line breaks
    [TestCase("a\n\rb", new[] { "a", "", "b" })]
    [TestCase("a\r\r\nb", new[] { "a", "", "b" })]
    // these are line breaks in Roslyn, but not in MOF
    [TestCase("a\u0085b\u2028c\u2029d", new[] { "a\u0085b\u2028c\u2029d" })]
    public static void ShouldSplitLines(string source, string[] expected)
    {
        var text = SourceText.From(source);
        Assert.That(text.Lines.Select(line => line.ToString()), Is.EqualTo(expected));
        // the lines should cover the whole text with no gaps
        Assert.That(
            string.Concat(text.Lines.Select(line => text.ToString(line.SpanIncludingLineBreak))),
            Is.EqualTo(source)
        );
        Assert.That(text.Lines.Select(line => line.LineNumber), Is.EqualTo(Enumerable.Range(0, expected.Length)));
    }

    [TestCase(0, 0, 0)]
    [TestCase(2, 0, 2)]
    // a line break belongs to the line that it ends
    [TestCase(3, 0, 3)]
    [TestCase(4, 0, 4)]
    [TestCase(5, 1, 0)]
    [TestCase(6, 2, 0)]
    // end of file
    [TestCase(8, 2, 2)]
    public static void ShouldConvertPositions(int position, int line, int character)
    {
        var lines = SourceText.From("aaa\r\n\ncc").Lines;
        var expected = new LinePosition(line, character);
        Assert.That(lines.GetLinePosition(position), Is.EqualTo(expected));
        Assert.That(lines.GetPosition(expected), Is.EqualTo(position));
    }

    [Test]
    public static void ShouldThrowForPositionsOutsideTheText()
    {
        var lines = SourceText.From("aaa\nbbb").Lines;
        Assert.Throws<ArgumentOutOfRangeException>(() => lines.GetLinePosition(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => lines.GetLinePosition(8));
        Assert.Throws<ArgumentOutOfRangeException>(() => lines.GetPosition(new LinePosition(2, 0)));
    }

}
