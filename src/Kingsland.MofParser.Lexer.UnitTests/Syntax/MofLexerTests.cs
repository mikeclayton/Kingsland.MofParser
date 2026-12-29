using Kingsland.MofParser.Syntax;
using Kingsland.MofParser.Text;
using NUnit.Framework;
using System.Globalization;
using System.Numerics;

namespace Kingsland.MofParser.Lexer.UnitTests.Syntax;

[TestFixture]
public static class MofLexerTests
{

    #region Punctuation

    [TestCase("{", SyntaxKind.OpenBraceToken)]
    [TestCase("}", SyntaxKind.CloseBraceToken)]
    [TestCase("[", SyntaxKind.OpenBracketToken)]
    [TestCase("]", SyntaxKind.CloseBracketToken)]
    [TestCase("(", SyntaxKind.OpenParenToken)]
    [TestCase(")", SyntaxKind.CloseParenToken)]
    [TestCase(":", SyntaxKind.ColonToken)]
    [TestCase(",", SyntaxKind.CommaToken)]
    [TestCase(".", SyntaxKind.DotToken)]
    [TestCase("=", SyntaxKind.EqualsToken)]
    [TestCase(";", SyntaxKind.SemicolonToken)]
    public static void ShouldReadPunctuation(string source, SyntaxKind expected)
    {
        var token = LexerAssert.LexSingle(source);
        Assert.That(token.Kind, Is.EqualTo(expected));
        Assert.That(token.Value, Is.Null);
        Assert.That(token.Diagnostics, Is.Empty);
    }

    #endregion

    #region Names and keywords

    [TestCase("myIdentifier")]
    [TestCase("_")]
    [TestCase("CIM_Class01")]
    [TestCase("trueish")]
    // not a keyword in MOF 3.0
    [TestCase("uint32")]
    public static void ShouldReadIdentifiers(string source)
    {
        var token = LexerAssert.LexSingle(source);
        Assert.That(token.Kind, Is.EqualTo(SyntaxKind.IdentifierToken));
        Assert.That(token.ContextualKind, Is.EqualTo(SyntaxKind.IdentifierToken));
        Assert.That(token.Value, Is.EqualTo(source));
    }

    [TestCase("class", SyntaxKind.ClassKeyword)]
    [TestCase("CLASS", SyntaxKind.ClassKeyword)]
    [TestCase("Value", SyntaxKind.ValueKeyword)]
    [TestCase("instance", SyntaxKind.InstanceKeyword)]
    [TestCase("include", SyntaxKind.IncludeKeyword)]
    public static void ShouldReadContextualKeywordsAsIdentifiers(string source, SyntaxKind expected)
    {
        var token = LexerAssert.LexSingle(source);
        Assert.That(token.Kind, Is.EqualTo(SyntaxKind.IdentifierToken));
        Assert.That(token.ContextualKind, Is.EqualTo(expected));
        Assert.That(token.Value, Is.EqualTo(source));
    }

    [TestCase("true", SyntaxKind.TrueKeyword, true)]
    [TestCase("False", SyntaxKind.FalseKeyword, false)]
    [TestCase("NULL", SyntaxKind.NullKeyword, null)]
    [TestCase("#pragma", SyntaxKind.PragmaKeyword, null)]
    [TestCase("#PRAGMA", SyntaxKind.PragmaKeyword, null)]
    public static void ShouldReadReservedKeywords(string source, SyntaxKind expected, object? value)
    {
        var token = LexerAssert.LexSingle(source);
        Assert.That(token.Kind, Is.EqualTo(expected));
        Assert.That(token.ContextualKind, Is.EqualTo(expected));
        Assert.That(token.Value, Is.EqualTo(value));
    }

    [Test]
    public static void ShouldReadAliasIdentifier()
    {
        var token = LexerAssert.LexSingle("$Alias_00000070");
        Assert.That(token.Kind, Is.EqualTo(SyntaxKind.AliasIdentifierToken));
        Assert.That(token.Value, Is.EqualTo("Alias_00000070"));
    }

    #endregion

    #region Numbers

    [TestCase("0", SyntaxKind.DecimalLiteralToken, "0")]
    [TestCase("12345", SyntaxKind.DecimalLiteralToken, "12345")]
    [TestCase("+12345", SyntaxKind.DecimalLiteralToken, "12345")]
    [TestCase("-12345", SyntaxKind.DecimalLiteralToken, "-12345")]
    [TestCase("101b", SyntaxKind.BinaryLiteralToken, "5")]
    [TestCase("-0101B", SyntaxKind.BinaryLiteralToken, "-5")]
    [TestCase("00", SyntaxKind.OctalLiteralToken, "0")]
    [TestCase("0755", SyntaxKind.OctalLiteralToken, "493")]
    [TestCase("-0755", SyntaxKind.OctalLiteralToken, "-493")]
    [TestCase("0xAbC", SyntaxKind.HexLiteralToken, "2748")]
    [TestCase("-0XFF", SyntaxKind.HexLiteralToken, "-255")]
    // "b" is a digit here, not a suffix
    [TestCase("0x1b", SyntaxKind.HexLiteralToken, "27")]
    // long.MinValue, ulong.MaxValue and bigger - the existing lexer throws an exception for these
    [TestCase("-9223372036854775808", SyntaxKind.DecimalLiteralToken, "-9223372036854775808")]
    [TestCase("0xFFFFFFFFFFFFFFFF", SyntaxKind.HexLiteralToken, "18446744073709551615")]
    [TestCase("123456789012345678901234567890", SyntaxKind.DecimalLiteralToken, "123456789012345678901234567890")]
    public static void ShouldReadIntegers(string source, SyntaxKind kind, string value)
    {
        var token = LexerAssert.LexSingle(source);
        Assert.That(token.Kind, Is.EqualTo(kind));
        Assert.That(SyntaxFacts.IsIntegerLiteral(token.Kind), Is.True);
        Assert.That(token.Value, Is.EqualTo(BigInteger.Parse(value, CultureInfo.InvariantCulture)));
        Assert.That(token.Diagnostics, Is.Empty);
    }

    [TestCase("0.0", 0.0)]
    [TestCase("000.000", 0.0)]
    [TestCase("123.45", 123.45)]
    [TestCase("+123.45", 123.45)]
    [TestCase("-123.45", -123.45)]
    [TestCase(".45", 0.45)]
    [TestCase("+.45", 0.45)]
    [TestCase("-.45", -0.45)]
    [TestCase("9.236E005", 9.236E5)]
    [TestCase("9.236e+005", 9.236E5)]
    [TestCase("923600.0E-005", 9.236)]
    // see https://github.com/mikeclayton/Kingsland.MofParser/issues/85
    [TestCase("9.2360000000000007000000000000000000000000000000000000E+000", 9.2360000000000007)]
    [TestCase("123456789012345678901234567890.0", 123456789012345678901234567890.0)]
    public static void ShouldReadReals(string source, double value)
    {
        var token = LexerAssert.LexSingle(source);
        Assert.That(token.Kind, Is.EqualTo(SyntaxKind.RealLiteralToken));
        Assert.That(token.Value, Is.EqualTo(value));
        Assert.That(token.Diagnostics, Is.Empty);
    }

    [TestCase("12b", ErrorCode.ERR_InvalidNumber)]
    [TestCase("089", ErrorCode.ERR_InvalidNumber)]
    [TestCase("0x", ErrorCode.ERR_InvalidNumber)]
    [TestCase("12x34", ErrorCode.ERR_InvalidNumber)]
    [TestCase("1.", ErrorCode.ERR_InvalidReal)]
    [TestCase("1.0E", ErrorCode.ERR_InvalidReal)]
    [TestCase("1.0E+", ErrorCode.ERR_InvalidReal)]
    public static void ShouldReportInvalidNumbers(string source, ErrorCode expected)
    {
        var token = LexerAssert.LexSingle(source);
        Assert.That(token.Value, Is.Null);
        MofLexerTests.AssertDiagnostic(token, expected, 0, source.Length);
    }

    [Test]
    public static void ShouldWarnAboutRealsThatAreOutOfRange()
    {
        var token = LexerAssert.LexSingle("1.0E999");
        Assert.That(token.Diagnostics.Single().Severity, Is.EqualTo(DiagnosticSeverity.Warning));
        MofLexerTests.AssertDiagnostic(token, ErrorCode.WRN_FloatOverflow, 0, 7);
    }

    #endregion

    #region Strings

    [TestCase("\"\"", "")]
    [TestCase("\"my string literal\"", "my string literal")]
    [TestCase("\"// not a comment\"", "// not a comment")]
    [TestCase("\"a\u00e9\U0001F600\"", "a\u00e9\U0001F600")]
    [TestCase(@"""\\ \"" \' \b \t \n \f \r""", "\\ \" ' \b \t \n \f \r")]
    [TestCase(@"""\x41 \X0042 \x1F600""", "A B \U0001F600")]
    // a surrogate pair
    [TestCase(@"""\xD83D\xDE00""", "\U0001F600")]
    // never more than six digits
    [TestCase(@"""\x00004142""", "A42")]
    public static void ShouldReadStrings(string source, string value)
    {
        var token = LexerAssert.LexSingle(source);
        Assert.That(token.Kind, Is.EqualTo(SyntaxKind.StringLiteralToken));
        Assert.That(token.Value, Is.EqualTo(value));
        Assert.That(token.Diagnostics, Is.Empty);
    }

    [TestCase("\"abc")]
    [TestCase("\"abc\\\"")]
    [TestCase("\"")]
    public static void ShouldReportUnterminatedStrings(string source)
    {
        var token = LexerAssert.LexSingle(source);
        Assert.That(token.Kind, Is.EqualTo(SyntaxKind.StringLiteralToken));
        MofLexerTests.AssertDiagnostic(token, ErrorCode.ERR_UnterminatedStringLit, 0, 1);
    }

    [Test]
    public static void ShouldReportBackslashAtEndOfFile()
    {
        var token = LexerAssert.LexSingle("\"abc\\");
        Assert.That(
            token.Diagnostics.Select(d => d.Code),
            Is.EqualTo(new[] { ErrorCode.ERR_IllegalEscape, ErrorCode.ERR_UnterminatedStringLit })
        );
    }

    [TestCase(@"""a\qb""", "aqb", 2)]
    [TestCase(@"""a\xg""", "axg", 2)]
    // too big - Roslyn uses the last digit as the value, so this does too
    [TestCase(@"""a\x110000""", "a0", 8)]
    public static void ShouldReportInvalidEscapeSequences(string source, string value, int length)
    {
        var token = LexerAssert.LexSingle(source);
        Assert.That(token.Value, Is.EqualTo(value));
        MofLexerTests.AssertDiagnostic(token, ErrorCode.ERR_IllegalEscape, 2, length);
    }

    [TestCase("\"a\r\nb\r\nc\"", "a\r\nb\r\nc")]
    [TestCase("\"a\tb\"", "a\tb")]
    [TestCase("\"a\uFFFFb\"", "a\uFFFFb")]
    public static void ShouldWarnOnceAboutUnescapedCharacters(string source, string value)
    {
        var token = LexerAssert.LexSingle(source);
        Assert.That(token.Value, Is.EqualTo(value));
        MofLexerTests.AssertDiagnostic(token, ErrorCode.WRN_UnescapedCharacter, 2, 1);
    }

    [Test]
    public static void ShouldWarnAboutLoneSurrogates()
    {
        // (test cases can't contain invalid UTF-16)
        var token = LexerAssert.LexSingle("\"a" + '\uD800' + "\"");
        MofLexerTests.AssertDiagnostic(token, ErrorCode.WRN_UnescapedCharacter, 2, 1);
    }

    #endregion

    #region Bad tokens

    [TestCase("@", ErrorCode.ERR_UnexpectedCharacter)]
    [TestCase("/", ErrorCode.ERR_UnexpectedCharacter)]
    [TestCase("+", ErrorCode.ERR_UnexpectedCharacter)]
    [TestCase("|", ErrorCode.ERR_UnexpectedCharacter)]
    [TestCase("\f", ErrorCode.ERR_UnexpectedCharacter)]
    [TestCase("\uFFFF", ErrorCode.ERR_UnexpectedCharacter)]
    [TestCase("\U0001F600", ErrorCode.ERR_UnexpectedCharacter)]
    [TestCase("$", ErrorCode.ERR_InvalidAliasIdentifier)]
    [TestCase("#", ErrorCode.ERR_InvalidDirective)]
    [TestCase("#define", ErrorCode.ERR_InvalidDirective)]
    public static void ShouldReportBadTokens(string source, ErrorCode expected)
    {
        var token = LexerAssert.LexSingle(source);
        Assert.That(token.Kind, Is.EqualTo(SyntaxKind.BadToken));
        MofLexerTests.AssertDiagnostic(token, expected, 0, source.Length);
    }

    [Test]
    public static void ShouldCarryOnAfterABadToken()
    {
        var result = LexerAssert.Lex("class @ GOLF_Base\r\n  ? { };");
        Assert.That(
            result.Tokens.Select(token => token.Kind),
            Is.EqualTo(new[] {
                SyntaxKind.IdentifierToken, SyntaxKind.BadToken, SyntaxKind.IdentifierToken,
                SyntaxKind.BadToken, SyntaxKind.OpenBraceToken, SyntaxKind.CloseBraceToken,
                SyntaxKind.SemicolonToken, SyntaxKind.EndOfFileToken
            })
        );
        Assert.That(
            result.Diagnostics.Select(d => result.Text.Lines.GetLinePosition(d.Span.Start)),
            Is.EqualTo(new[] { new LinePosition(0, 6), new LinePosition(1, 2) })
        );
    }

    #endregion

    #region Large files

    [Test]
    public static void ShouldGiveUpAfterTooManyBadTokens()
    {
        var result = LexerAssert.Lex(new string('@', 10_000));
        Assert.That(result.Diagnostics, Has.Length.EqualTo(202));
        Assert.That(result.Tokens[^2].Text, Has.Length.EqualTo(10_000 - 201));
    }

    [Test]
    public static void ShouldReadLexemesThatCrossTheTextWindow()
    {
        // try every alignment of a few different tokens against the end of the window
        const string lexemes = "\"a\\x1F600b\" /*c*/ Name -12.5E+3\r\n";
        var expected = LexerAssert.Lex(lexemes).Tokens;
        for (var i = 0; i <= lexemes.Length; i++)
        {
            var actual = LexerAssert.Lex(new string(' ', 4096 - i) + lexemes).Tokens;
            Assert.That(actual.Select(token => token.Value), Is.EqualTo(expected.Select(token => token.Value)));
        }
        // and some that are bigger than the window
        var name = new string('x', 10_000);
        Assert.That(LexerAssert.LexSingle(name).Value, Is.EqualTo(name));
        Assert.That(LexerAssert.LexSingle($"\"{name}\"").Value, Is.EqualTo(name));
    }

    #endregion

    #region Adjacent tokens

    [TestCase("12345myIdentifier", new[] { "12345", "myIdentifier" })]
    [TestCase("MyEnum.Value", new[] { "MyEnum", ".", "Value" })]
    [TestCase("1.2.3", new[] { "1.2", ".3" })]
    [TestCase("1-2", new[] { "1", "-2" })]
    [TestCase("\"a\"\"b\"", new[] { "\"a\"", "\"b\"" })]
    // an exponent is only allowed after a decimal point
    [TestCase("9236E005", new[] { "9236", "E005" })]
    [TestCase("#pragma include(\"a.mof\")", new[] { "#pragma", "include", "(", "\"a.mof\"", ")" })]
    public static void ShouldSplitTokens(string source, string[] expected)
    {
        var result = LexerAssert.Lex(source);
        Assert.That(result.Tokens[..^1].Select(token => token.Text), Is.EqualTo(expected));
        Assert.That(result.Diagnostics, Is.Empty);
    }

    #endregion

    #region Trivia

    [Test]
    public static void ShouldReadEmptyFile()
    {
        var token = LexerAssert.Lex(string.Empty).Tokens.Single();
        Assert.That(token.Kind, Is.EqualTo(SyntaxKind.EndOfFileToken));
        Assert.That(token.FullSpan, Is.EqualTo(new TextSpan(0, 0)));
    }

    [Test]
    public static void ShouldAttachTriviaToTokens()
    {
        var tokens = LexerAssert.Lex(
            "// header\r\n" +
            "\r\n" +
            "\tclass  /* 1 */ X; // 2\r\n" +
            "// footer"
        ).Tokens;
        Assert.That(tokens.Select(token => token.Text), Is.EqualTo(new[] { "class", "X", ";", "" }));
        // everything before the first token is leading trivia
        MofLexerTests.AssertTrivia(
            tokens[0].LeadingTrivia,
            (SyntaxKind.SingleLineCommentTrivia, "// header"), (SyntaxKind.EndOfLineTrivia, "\r\n"),
            (SyntaxKind.EndOfLineTrivia, "\r\n"),
            (SyntaxKind.WhitespaceTrivia, "\t")
        );
        // everything on the same line is trailing trivia
        MofLexerTests.AssertTrivia(
            tokens[0].TrailingTrivia,
            (SyntaxKind.WhitespaceTrivia, "  "), (SyntaxKind.MultiLineCommentTrivia, "/* 1 */"), (SyntaxKind.WhitespaceTrivia, " ")
        );
        MofLexerTests.AssertTrivia(tokens[1].LeadingTrivia);
        MofLexerTests.AssertTrivia(tokens[1].TrailingTrivia);
        // including the line break
        MofLexerTests.AssertTrivia(
            tokens[2].TrailingTrivia,
            (SyntaxKind.WhitespaceTrivia, " "), (SyntaxKind.SingleLineCommentTrivia, "// 2"), (SyntaxKind.EndOfLineTrivia, "\r\n")
        );
        // and anything left over belongs to the end of the file
        MofLexerTests.AssertTrivia(tokens[3].LeadingTrivia, (SyntaxKind.SingleLineCommentTrivia, "// footer"));
    }

    [TestCase("/**/", new[] { "/**/" })]
    [TestCase("/****/", new[] { "/****/" })]
    [TestCase("/*a*//*b*/", new[] { "/*a*/", "/*b*/" })]
    [TestCase("/*\r\na\r\n*/", new[] { "/*\r\na\r\n*/" })]
    // it's valid for the end of the file to end a comment
    [TestCase("/*/", new[] { "/*/" })]
    [TestCase("/* a *", new[] { "/* a *" })]
    [TestCase("/* a", new[] { "/* a" })]
    public static void ShouldReadMultiLineComments(string source, string[] expected)
    {
        var result = LexerAssert.Lex(source);
        MofLexerTests.AssertTrivia(
            result.Tokens.Single().LeadingTrivia,
            [.. expected.Select(text => (SyntaxKind.MultiLineCommentTrivia, text))]
        );
        Assert.That(result.Diagnostics, Is.Empty);
    }

    [Test]
    public static void ShouldKeepMixedLineBreaks()
    {
        MofLexerTests.AssertTrivia(
            LexerAssert.Lex("\r\r\n\n").Tokens.Single().LeadingTrivia,
            (SyntaxKind.EndOfLineTrivia, "\r"), (SyntaxKind.EndOfLineTrivia, "\r\n"), (SyntaxKind.EndOfLineTrivia, "\n")
        );
    }

    #endregion

    #region Helpers

    private static void AssertDiagnostic(
        SyntaxToken token, ErrorCode code, int start, int length
    )
    {
        Assert.That(
            token.Diagnostics.Select(d => (d.Code, d.Span)),
            Is.EqualTo(new[] { (code, new TextSpan(start, length)) })
        );
    }

    private static void AssertTrivia(IEnumerable<SyntaxTrivia> actual, params (SyntaxKind, string)[] expected)
    {
        Assert.That(actual.Select(trivia => (trivia.Kind, trivia.Text)), Is.EqualTo(expected));
    }

    #endregion

}
