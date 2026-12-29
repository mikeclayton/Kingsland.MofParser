using Kingsland.MofParser.Syntax;
using NUnit.Framework;

namespace Kingsland.MofParser.Lexer.UnitTests.Syntax;

internal static class LexerAssert
{

    /// <summary>
    /// Lexes some text and checks all of the things that should be true for *any* text, valid or not.
    /// </summary>
    public static LexerResult Lex(string source)
    {
        var result = MofLexer.LexAll(source);
        // use string.Equals because Is.EqualTo is slow to build a message for big strings
        Assert.That(string.Equals(result.ToFullString(), source, StringComparison.Ordinal), Is.True, "round trip failed");
        Assert.That(result.Tokens[^1].Kind, Is.EqualTo(SyntaxKind.EndOfFileToken));
        var position = 0;
        foreach (var token in result.Tokens)
        {
            // no gaps or overlaps
            foreach (var trivia in token.LeadingTrivia)
            {
                position = LexerAssert.CheckText(source, position, trivia.Position, trivia.Text);
            }
            position = LexerAssert.CheckText(source, position, token.Position, token.Text);
            foreach (var trivia in token.TrailingTrivia)
            {
                position = LexerAssert.CheckText(source, position, trivia.Position, trivia.Text);
            }
            if ((token.FullSpan.End != position) || (token.ToFullString().Length != token.FullSpan.Length))
            {
                Assert.Fail($"wrong full span for '{token}' at {token.Span}");
            }
            // only the end of file is allowed to be empty, otherwise the lexer could get stuck
            if (token.Span.IsEmpty != (token.Kind == SyntaxKind.EndOfFileToken))
            {
                Assert.Fail($"wrong length for {token.Kind} at {token.Span}");
            }
            if ((token.Kind == SyntaxKind.BadToken) && token.Diagnostics.IsEmpty)
            {
                Assert.Fail($"no diagnostics for bad token at {token.Span}");
            }
            if (token.Diagnostics.Any(d => (d.Span.Start < token.Span.Start) || (d.Span.End > token.Span.End)))
            {
                Assert.Fail($"diagnostic is outside the token at {token.Span}");
            }
        }
        Assert.That(position, Is.EqualTo(source.Length));
        return result;
    }

    /// <summary>
    /// Lexes some text that should contain a single token, with no trivia.
    /// </summary>
    public static SyntaxToken LexSingle(string source)
    {
        var tokens = LexerAssert.Lex(source).Tokens;
        Assert.That(tokens, Has.Length.EqualTo(2), "expected a single token");
        Assert.That(tokens[0].Text, Is.EqualTo(source));
        return tokens[0];
    }

    private static int CheckText(string source, int expectedPosition, int actualPosition, string text)
    {
        if ((actualPosition != expectedPosition) ||
            (string.CompareOrdinal(source, actualPosition, text, 0, text.Length) != 0))
        {
            Assert.Fail($"expected '{text}' at {expectedPosition}, but its position is {actualPosition}");
        }
        return actualPosition + text.Length;
    }

}
