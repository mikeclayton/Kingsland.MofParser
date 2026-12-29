using Kingsland.MofParser.Syntax;
using Kingsland.MofParser.Text;
using Kingsland.MofParser.Tokens;
using Kingsland.ParseFx.Text;
using System.Numerics;
using SyntaxToken = Kingsland.ParseFx.Syntax.SyntaxToken;

namespace Kingsland.MofParser.Lexing;

/// <summary>
/// Reads text with the <see cref="MofLexer"/> and converts the result into the token types used by the parser.
/// </summary>
[PublicAPI]
public static class Lexer
{

    #region Methods

    /// <summary>
    /// Reads all of the tokens in the text, including whitespace and comments.
    /// </summary>
    /// <exception cref="LexerException">The text contains something that isn't a valid token.</exception>
    /// <exception cref="OverflowException">The text contains an integer that doesn't fit into an <see cref="Int64"/>.</exception>
    [PublicAPI]
    public static IEnumerable<SyntaxToken> Lex(string sourceText)
    {
        ArgumentNullException.ThrowIfNull(sourceText);
        var lexerResult = MofLexer.LexAll(sourceText);
        if (lexerResult.Diagnostics.Any(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error))
        {
            throw new LexerException(lexerResult);
        }
        return Lexer.ConvertTokens(lexerResult);
    }

    #endregion

    #region Conversion Methods

    private static List<SyntaxToken> ConvertTokens(LexerResult lexerResult)
    {
        var lines = lexerResult.Text.Lines;
        var results = new List<SyntaxToken>();
        // the MofLexer splits whitespace at the end of each line, but we need a single token for
        // each unbroken run of whitespace so keep track of where the current one started
        var whitespaceStart = -1;
        foreach (var token in lexerResult.Tokens)
        {
            AddTrivia(token.LeadingTrivia);
            // the last token doesn't have any text of its own
            if (token.Kind != SyntaxKind.EndOfFileToken)
            {
                AddWhitespace(token.Position);
                results.Add(Lexer.ConvertToken(token, Lexer.GetExtent(lines, token.Position, token.Text)));
            }
            AddTrivia(token.TrailingTrivia);
        }
        AddWhitespace(lexerResult.Text.Length);
        return results;

        void AddTrivia(IEnumerable<SyntaxTrivia> triviaList)
        {
            foreach (var trivia in triviaList)
            {
                switch (trivia.Kind)
                {
                    case SyntaxKind.WhitespaceTrivia:
                    case SyntaxKind.EndOfLineTrivia:
                        if (whitespaceStart == -1)
                        {
                            whitespaceStart = trivia.Position;
                        }
                        break;
                    case SyntaxKind.SingleLineCommentTrivia:
                    case SyntaxKind.MultiLineCommentTrivia:
                        AddWhitespace(trivia.Position);
                        results.Add(new CommentToken(Lexer.GetExtent(lines, trivia.Position, trivia.Text), trivia.Text));
                        break;
                    default:
                        throw new InvalidOperationException($"Unhandled trivia kind '{trivia.Kind}'.");
                }
            }
        }

        void AddWhitespace(int end)
        {
            if (whitespaceStart == -1)
            {
                return;
            }
            var text = lexerResult.Text.ToString(TextSpan.FromBounds(whitespaceStart, end));
            results.Add(new WhitespaceToken(Lexer.GetExtent(lines, whitespaceStart, text), text));
            whitespaceStart = -1;
        }
    }

    private static SyntaxToken ConvertToken(Syntax.SyntaxToken token, SourceExtent extent)
    {
        return token.Kind switch
        {
            SyntaxKind.OpenBraceToken => new BlockOpenToken(extent),
            SyntaxKind.CloseBraceToken => new BlockCloseToken(extent),
            SyntaxKind.OpenBracketToken => new AttributeOpenToken(extent),
            SyntaxKind.CloseBracketToken => new AttributeCloseToken(extent),
            SyntaxKind.OpenParenToken => new ParenthesisOpenToken(extent),
            SyntaxKind.CloseParenToken => new ParenthesisCloseToken(extent),
            SyntaxKind.ColonToken => new ColonToken(extent),
            SyntaxKind.CommaToken => new CommaToken(extent),
            SyntaxKind.DotToken => new DotOperatorToken(extent),
            SyntaxKind.EqualsToken => new EqualsOperatorToken(extent),
            SyntaxKind.SemicolonToken => new StatementEndToken(extent),
            SyntaxKind.IdentifierToken => new IdentifierToken(extent, GetValue<string>()),
            SyntaxKind.AliasIdentifierToken => new AliasIdentifierToken(extent, GetValue<string>()),
            SyntaxKind.BinaryLiteralToken => new IntegerLiteralToken(extent, IntegerKind.BinaryValue, GetInt64()),
            SyntaxKind.OctalLiteralToken => new IntegerLiteralToken(extent, IntegerKind.OctalValue, GetInt64()),
            SyntaxKind.DecimalLiteralToken => new IntegerLiteralToken(extent, IntegerKind.DecimalValue, GetInt64()),
            SyntaxKind.HexLiteralToken => new IntegerLiteralToken(extent, IntegerKind.HexValue, GetInt64()),
            SyntaxKind.RealLiteralToken => new RealLiteralToken(extent, GetValue<double>()),
            SyntaxKind.StringLiteralToken => new StringLiteralToken(extent, GetValue<string>()),
            SyntaxKind.PragmaKeyword => new PragmaToken(extent),
            SyntaxKind.TrueKeyword => new BooleanLiteralToken(extent, true),
            SyntaxKind.FalseKeyword => new BooleanLiteralToken(extent, false),
            SyntaxKind.NullKeyword => new NullLiteralToken(extent),
            _ => throw new InvalidOperationException($"Unhandled token kind '{token.Kind}'.")
        };

        T GetValue<T>()
        {
            // the value is only missing if there was an error, and we've already checked for those
            return (T)(token.Value ?? throw new InvalidOperationException($"Token '{token.Text}' has no value."));
        }

        long GetInt64()
        {
            // the MofLexer reads integers of any size, but IntegerLiteralToken can only store an Int64
            var value = GetValue<BigInteger>();
            if (value < long.MinValue || value > long.MaxValue)
            {
                var start = extent.StartPosition;
                throw new OverflowException(
                    $"Integer value '{token.Text}' is out of range for an {nameof(Int64)} at " +
                    $"Position {start?.Position}, Line Number {start?.LineNumber}, Column Number {start?.ColumnNumber}"
                );
            }
            return (long)value;
        }
    }

    private static SourceExtent GetExtent(TextLineCollection lines, int position, string text)
    {
        // the end position is the *last* character in the extent, not the one after it
        return new SourceExtent(
            startPosition: Lexer.GetSourcePosition(lines, position),
            endPosition: Lexer.GetSourcePosition(lines, position + text.Length - 1),
            text: text
        );
    }

    internal static SourcePosition GetSourcePosition(TextLineCollection lines, int position)
    {
        // LinePosition is zero-based, but SourcePosition starts from line 1, column 1
        var linePosition = lines.GetLinePosition(position);
        return new SourcePosition(position, linePosition.Line + 1, linePosition.Character + 1);
    }

    #endregion

}
