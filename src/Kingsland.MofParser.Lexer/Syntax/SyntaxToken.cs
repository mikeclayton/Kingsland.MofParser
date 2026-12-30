using System.Collections.Immutable;
using System.Text;
using Kingsland.MofParser.Text;

namespace Kingsland.MofParser.Syntax
{
    /// <summary>
    /// An immutable token, together with the trivia that surrounds it.
    /// </summary>
    /// <remarks>
    /// Trailing trivia is everything after the token up to and including the end of the line.  Anything after that is
    /// leading trivia for the next token.  Every character in the source text belongs to exactly one token (or its trivia),
    /// so joining the <see cref="ToFullString"/> of every token always gives the original text.
    /// 
    /// Unlike Roslyn there's no split between "green" nodes (which don't know their position, so that they can be re-used
    /// after an edit) and "red" nodes (which do).  We always lex the whole text, so there's only one type of token.
    /// </remarks>
    public sealed class SyntaxToken
    {
        internal SyntaxToken(
            SyntaxKind kind,
            SyntaxKind contextualKind,
            int position,
            string text,
            object? value,
            ImmutableArray<SyntaxTrivia> leadingTrivia,
            ImmutableArray<SyntaxTrivia> trailingTrivia,
            ImmutableArray<Diagnostic> diagnostics)
        {
            Kind = kind;
            ContextualKind = contextualKind;
            Position = position;
            Text = text;
            Value = value;
            LeadingTrivia = leadingTrivia;
            TrailingTrivia = trailingTrivia;
            Diagnostics = diagnostics;
        }

        public SyntaxKind Kind { get; }

        /// <summary>
        /// The kind of keyword this token would be if it's found somewhere that a keyword is allowed.
        /// The same as <see cref="Kind"/> if it's not a contextual keyword.
        /// </summary>
        public SyntaxKind ContextualKind { get; }

        /// <summary>
        /// The absolute position of the first character in the source text, not including leading trivia.
        /// </summary>
        public int Position { get; }

        /// <summary>
        /// The span of the token, not including trivia.
        /// </summary>
        public TextSpan Span => new TextSpan(Position, Text.Length);

        /// <summary>
        /// The span of the token, including leading and trailing trivia.
        /// </summary>
        public TextSpan FullSpan => TextSpan.FromBounds(
            LeadingTrivia.IsEmpty ? Position : LeadingTrivia[0].Position,
            TrailingTrivia.IsEmpty ? Span.End : TrailingTrivia[^1].Span.End);

        /// <summary>
        /// The exact characters from the source text, not including trivia.
        /// </summary>
        public string Text { get; }

        /// <summary>
        /// The value that the text represents.
        /// </summary>
        /// <remarks>
        /// <list type="bullet">
        /// <item>identifiers - the name, as a <see cref="string"/></item>
        /// <item>alias identifiers - the name without the "$" prefix, as a <see cref="string"/></item>
        /// <item>integers - a <see cref="System.Numerics.BigInteger"/>, or null if the number is malformed</item>
        /// <item>reals - a <see cref="double"/>, or null if the number is malformed</item>
        /// <item>strings - the unescaped contents, as a <see cref="string"/></item>
        /// <item>"true" and "false" - a <see cref="bool"/></item>
        /// <item>anything else - null</item>
        /// </list>
        /// </remarks>
        public object? Value { get; }

        public ImmutableArray<SyntaxTrivia> LeadingTrivia { get; }

        public ImmutableArray<SyntaxTrivia> TrailingTrivia { get; }

        public ImmutableArray<Diagnostic> Diagnostics { get; }

        /// <summary>
        /// Gets the exact characters from the source text, not including trivia.
        /// </summary>
        public override string ToString()
        {
            return Text;
        }

        /// <summary>
        /// Gets the exact characters from the source text, including trivia.
        /// </summary>
        public string ToFullString()
        {
            var builder = new StringBuilder(FullSpan.Length);
            this.WriteTo(builder);
            return builder.ToString();
        }

        internal void WriteTo(StringBuilder builder)
        {
            foreach (var trivia in LeadingTrivia)
            {
                builder.Append(trivia.Text);
            }

            builder.Append(Text);

            foreach (var trivia in TrailingTrivia)
            {
                builder.Append(trivia.Text);
            }
        }
    }
}
