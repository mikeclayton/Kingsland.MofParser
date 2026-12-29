using Kingsland.MofParser.Text;
using NUnit.Framework;

namespace Kingsland.MofParser.Lexer.UnitTests.Text;

[TestFixture]
public static class TextLineTests
{

    [TestCase("", 0, 0)]
    [TestCase("aaa", 0, 3)]
    [TestCase("aaa\nbbb", 0, 3)]
    [TestCase("aaa\rbbb", 0, 3)]
    [TestCase("aaa\r\nbbb", 0, 3)]
    [TestCase("aaa\r\nbbb", 5, 3)]
    // an empty line
    [TestCase("aaa\n\nbbb", 4, 0)]
    // the empty line after the last line break
    [TestCase("aaa\r\n", 5, 0)]
    // U+0085 isn't a line break in MOF
    [TestCase("a\u0085b\nc", 0, 3)]
    public static void FromSpanShouldMatchTheLineCollection(string source, int start, int length)
    {
        var text = SourceText.From(source);
        var expected = text.Lines.GetLineFromPosition(start);
        // the span can be given with or without the line break
        foreach (var span in new[] { new TextSpan(start, length), expected.SpanIncludingLineBreak })
        {
            var actual = TextLine.FromSpan(text, span);
            Assert.That(actual, Is.EqualTo(expected));
            Assert.That(actual.Span, Is.EqualTo(new TextSpan(start, length)));
            Assert.That(actual.SpanIncludingLineBreak, Is.EqualTo(expected.SpanIncludingLineBreak));
            Assert.That(actual.GetHashCode(), Is.EqualTo(expected.GetHashCode()));
        }
    }

    [TestCase(1, 2, "The span does not include the start of a line.")]
    [TestCase(0, 2, "The span does not include the end of a line.")]
    [TestCase(0, 0, "The span does not include the end of a line.")]
    // U+0085 is a line break in Roslyn, but not in MOF
    [TestCase(6, 1, "The span does not include the start of a line.")]
    [TestCase(4, 1, "The span does not include the end of a line.")]
    public static void FromSpanShouldThrowForPartialLines(int start, int length, string message)
    {
        var text = SourceText.From("aaa\nb\u0085c");
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => TextLine.FromSpan(text, new TextSpan(start, length)));
        Assert.That(ex!.Message, Does.StartWith(message));
    }

    [TestCase(0, 4)]
    [TestCase(4, 0)]
    public static void FromSpanShouldThrowForSpansOutsideTheText(int start, int length)
    {
        var text = SourceText.From("aaa");
        Assert.Throws<ArgumentOutOfRangeException>(() => TextLine.FromSpan(text, new TextSpan(start, length)));
    }

    [Test]
    public static void FromSpanShouldThrowForNullText()
    {
        Assert.Throws<ArgumentNullException>(() => TextLine.FromSpan(null!, new TextSpan(0, 0)));
    }

}
