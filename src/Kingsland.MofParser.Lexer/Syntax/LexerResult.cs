using System.Collections.Immutable;
using System.Text;
using Kingsland.MofParser.Text;

namespace Kingsland.MofParser.Syntax
{
    /// <summary>
    /// The immutable result of lexing a whole file.
    /// </summary>
    public sealed class LexerResult
    {
        internal LexerResult(SourceText text, ImmutableArray<SyntaxToken> tokens)
        {
            Text = text;
            Tokens = tokens;
            Diagnostics = tokens.SelectMany(token => token.Diagnostics).ToImmutableArray();
        }

        /// <summary>
        /// The original source text.  Use <see cref="SourceText.Lines"/> to convert positions into line numbers.
        /// </summary>
        public SourceText Text { get; }

        /// <summary>
        /// All of the tokens in the file.  The last one is always an <see cref="SyntaxKind.EndOfFileToken"/>.
        /// </summary>
        public ImmutableArray<SyntaxToken> Tokens { get; }

        /// <summary>
        /// The diagnostics from all of the tokens.
        /// </summary>
        public ImmutableArray<Diagnostic> Diagnostics { get; }

        /// <summary>
        /// Rebuilds the source text from the tokens.  This is always identical to the original text.
        /// </summary>
        public string ToFullString()
        {
            var builder = new StringBuilder(Text.Length);
            foreach (var token in Tokens)
            {
                token.WriteTo(builder);
            }

            return builder.ToString();
        }
    }
}
