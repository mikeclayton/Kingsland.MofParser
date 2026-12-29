using Kingsland.MofParser.Text;
using System.Globalization;

// Resharper disable once CheckNamespace
#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace Kingsland.MofParser.Syntax
#pragma warning restore IDE0130 // Namespace does not match folder structure
{
    /// <summary>
    /// Describes a problem in the source text.
    /// </summary>
    public sealed class Diagnostic
    {
        internal Diagnostic(ErrorCode code, TextSpan span, params object[] args)
        {
            Code = code;
            Severity = ErrorFacts.GetSeverity(code);
            Span = span;
            Message = string.Format(CultureInfo.InvariantCulture, ErrorFacts.GetMessage(code), args);
        }

        public ErrorCode Code { get; }

        public DiagnosticSeverity Severity { get; }

        /// <summary>
        /// The absolute position of the problem in the source text.
        /// </summary>
        public TextSpan Span { get; }

        public string Message { get; }

        public override string ToString()
        {
            return $"{Span}: {Code}: {Message}";
        }
    }
}
