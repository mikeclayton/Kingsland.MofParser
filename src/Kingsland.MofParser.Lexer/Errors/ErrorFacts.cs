// Resharper disable once CheckNamespace
#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace Kingsland.MofParser.Syntax
#pragma warning restore IDE0130 // Namespace does not match folder structure
{
    internal static class ErrorFacts
    {
        public static DiagnosticSeverity GetSeverity(ErrorCode code)
        {
            switch (code)
            {
                case ErrorCode.WRN_FloatOverflow:
                case ErrorCode.WRN_UnescapedCharacter:
                    return DiagnosticSeverity.Warning;
                default:
                    return DiagnosticSeverity.Error;
            }
        }

        public static string GetMessage(ErrorCode code)
        {
            switch (code)
            {
                case ErrorCode.ERR_UnexpectedCharacter:
                    return "Unexpected character '{0}'";
                case ErrorCode.ERR_InvalidAliasIdentifier:
                    return "Expected an identifier after '$'";
                case ErrorCode.ERR_InvalidDirective:
                    return "Expected '#pragma' but found '{0}'";
                case ErrorCode.ERR_InvalidNumber:
                    return "Invalid number";
                case ErrorCode.ERR_InvalidReal:
                    return "Invalid real literal";
                case ErrorCode.ERR_UnterminatedStringLit:
                    return "Unterminated string literal";
                case ErrorCode.ERR_IllegalEscape:
                    return "Unrecognized escape sequence";
                case ErrorCode.WRN_FloatOverflow:
                    return "Real literal is outside the range of a 64-bit real value";
                case ErrorCode.WRN_UnescapedCharacter:
                    return "Character U+{0} should be escaped in a string literal";
                default:
                    throw new ArgumentOutOfRangeException(nameof(code));
            }
        }
    }
}
