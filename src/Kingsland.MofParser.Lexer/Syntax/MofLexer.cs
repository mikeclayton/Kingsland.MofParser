using System.Collections.Immutable;
using Kingsland.MofParser.Text;

namespace Kingsland.MofParser.Syntax
{
    /// <summary>
    /// The public entry point for the lexer.
    /// </summary>
    /// <remarks>
    /// The <see cref="Lexer"/> is mutable and is thrown away after use, but everything that this returns is immutable.
    /// </remarks>
    public static class MofLexer
    {
        /// <summary>
        /// Reads all of the tokens in a file.
        /// </summary>
        public static LexerResult LexAll(string text)
        {
            return MofLexer.LexAll(SourceText.From(text));
        }

        /// <summary>
        /// Reads all of the tokens in a file.
        /// </summary>
        /// <remarks>
        /// This never throws an exception because of something in the text.  Problems are reported as diagnostics, and the
        /// bad text is still included in a token so that the text can always be recreated from the tokens.
        /// </remarks>
        public static LexerResult LexAll(SourceText text)
        {
            ArgumentNullException.ThrowIfNull(text);

            var lexer = new Lexer(text);
            var tokens = ImmutableArray.CreateBuilder<SyntaxToken>();
            SyntaxToken token;
            do
            {
                token = lexer.Lex();
                tokens.Add(token);
            }
            while (token.Kind != SyntaxKind.EndOfFileToken);

            return new LexerResult(text, tokens.ToImmutable());
        }
    }
}
