// Resharper disable once CheckNamespace
#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace Kingsland.MofParser.Syntax
#pragma warning restore IDE0130 // Namespace does not match folder structure
{
    /// <summary>
    /// The prefix is the severity.  The names are the same as Roslyn's if there's an equivalent error in C#.
    /// </summary>
    public enum ErrorCode
    {
        /// <summary>A character that can't start a token.</summary>
        ERR_UnexpectedCharacter,

        /// <summary>A "$" that isn't followed by an identifier.</summary>
        ERR_InvalidAliasIdentifier,

        /// <summary>A "#" that isn't followed by "pragma".</summary>
        ERR_InvalidDirective,

        /// <summary>An integer that has some digits missing, or that contains the wrong digits for its base.</summary>
        ERR_InvalidNumber,

        /// <summary>A real value that has some digits missing.</summary>
        ERR_InvalidReal,

        /// <summary>A string with no closing quote.</summary>
        ERR_UnterminatedStringLit,

        /// <summary>A backslash in a string that isn't followed by a valid escape sequence.</summary>
        ERR_IllegalEscape,

        /// <summary>A real value that's too large for a <see cref="double"/>.</summary>
        WRN_FloatOverflow,

        /// <summary>A character that should have been escaped in a string - e.g. a line break.</summary>
        WRN_UnescapedCharacter,
    }
}
