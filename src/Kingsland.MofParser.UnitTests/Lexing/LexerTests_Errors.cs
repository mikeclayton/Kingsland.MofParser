using Kingsland.MofParser.Lexing;
using Kingsland.MofParser.Syntax;
using Kingsland.MofParser.Tokens;
using NUnit.Framework;

namespace Kingsland.MofParser.UnitTests.Lexing;

public static partial class LexerTests
{

    [TestFixture]
    public static class ErrorTests
    {

        [TestCase("a @", ErrorCode.ERR_UnexpectedCharacter, "Unexpected character '@' at Position 2, Line Number 1, Column Number 3")]
        [TestCase("a\r\n  \"b", ErrorCode.ERR_UnterminatedStringLit, "Unterminated string literal at Position 5, Line Number 2, Column Number 3")]
        [TestCase("\"\\q\"", ErrorCode.ERR_IllegalEscape, "Unrecognized escape sequence at Position 1, Line Number 1, Column Number 2")]
        [TestCase("#pragmaXYZ", ErrorCode.ERR_InvalidDirective, "Expected '#pragma' but found '#pragmaXYZ' at Position 0, Line Number 1, Column Number 1")]
        [TestCase("1.5e", ErrorCode.ERR_InvalidReal, "Invalid real literal at Position 0, Line Number 1, Column Number 1")]
        public static void ShouldThrowLexerException(string sourceText, ErrorCode expectedCode, string expectedMessage)
        {
            // the exception should be thrown straight away, not when the tokens are enumerated
            var ex = Assert.Throws<LexerException>(
                () => _ = Lexer.Lex(sourceText)
            ) ?? throw new InvalidOperationException();
            Assert.Multiple(() =>
            {
                Assert.That(ex.Message, Is.EqualTo(expectedMessage));
                Assert.That(ex.FirstError.Code, Is.EqualTo(expectedCode));
                Assert.That(ex.Position.Position, Is.EqualTo(ex.FirstError.Span.Start));
            });
        }

        [Test]
        public static void ShouldIncludeAllDiagnostics()
        {
            // a warning (the unescaped line break), followed by two errors
            var ex = Assert.Throws<LexerException>(
                () => _ = Lexer.Lex("\"a\nb\" @ 09")
            ) ?? throw new InvalidOperationException();
            Assert.Multiple(() =>
            {
                Assert.That(
                    ex.Diagnostics.Select(diagnostic => diagnostic.Code),
                    Is.EqualTo(new[] {
                        ErrorCode.WRN_UnescapedCharacter,
                        ErrorCode.ERR_UnexpectedCharacter,
                        ErrorCode.ERR_InvalidNumber
                    })
                );
                Assert.That(ex.FirstError.Code, Is.EqualTo(ErrorCode.ERR_UnexpectedCharacter));
            });
        }

        [Test]
        public static void ShouldNotThrowForWarnings()
        {
            var tokens = Lexer.Lex("\"a\nb\"").ToList();
            Assert.That(tokens.Cast<StringLiteralToken>().Single().Value, Is.EqualTo("a\nb"));
        }

        [TestCase("9223372036854775807", long.MaxValue)]
        [TestCase("-9223372036854775808", long.MinValue)]
        public static void ShouldReadLargestIntegers(string sourceText, long expected)
        {
            var tokens = Lexer.Lex(sourceText).ToList();
            Assert.That(tokens.Cast<IntegerLiteralToken>().Single().Value, Is.EqualTo(expected));
        }

        [TestCase("x = 9223372036854775808;", "9223372036854775808")]
        [TestCase("x = -9223372036854775809;", "-9223372036854775809")]
        [TestCase("x = 0xFFFFFFFFFFFFFFFF;", "0xFFFFFFFFFFFFFFFF")]
        public static void ShouldThrowForIntegersOutOfRange(string sourceText, string expectedValue)
        {
            var ex = Assert.Throws<OverflowException>(
                () => _ = Lexer.Lex(sourceText)
            ) ?? throw new InvalidOperationException();
            Assert.That(
                ex.Message,
                Is.EqualTo($"Integer value '{expectedValue}' is out of range for an Int64 at Position 4, Line Number 1, Column Number 5")
            );
        }

    }

}
