using Kingsland.MofParser.Text;

namespace Kingsland.MofParser.Syntax
{
    /// <summary>
    /// Text that has no effect on the meaning of a file - i.e. whitespace, line breaks and comments.
    /// </summary>
    public sealed class SyntaxTrivia
    {
        internal SyntaxTrivia(SyntaxKind kind, int position, string text)
        {
            Kind = kind;
            Position = position;
            Text = text;
        }

        public SyntaxKind Kind { get; }

        /// <summary>
        /// The absolute position of the first character in the source text.
        /// </summary>
        public int Position { get; }

        public TextSpan Span => new TextSpan(Position, Text.Length);

        /// <summary>
        /// The exact characters from the source text.
        /// </summary>
        public string Text { get; }

        public override string ToString()
        {
            return Text;
        }
    }
}
