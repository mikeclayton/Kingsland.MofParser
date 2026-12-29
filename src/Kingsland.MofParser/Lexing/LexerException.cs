using Kingsland.MofParser.Syntax;
using Kingsland.ParseFx.Text;
using System.Collections.Immutable;

namespace Kingsland.MofParser.Lexing;

/// <summary>
/// The exception that's thrown when the source text contains something that isn't a valid token.
/// </summary>
[PublicAPI]
public sealed class LexerException : Exception
{

    #region Constructors

    internal LexerException(LexerResult lexerResult)
    {
        ArgumentNullException.ThrowIfNull(lexerResult);
        this.Diagnostics = lexerResult.Diagnostics;
        this.FirstError = lexerResult.Diagnostics.First(
            diagnostic => diagnostic.Severity == DiagnosticSeverity.Error
        );
        this.Position = Lexer.GetSourcePosition(lexerResult.Text.Lines, this.FirstError.Span.Start);
    }

    #endregion

    #region Properties

    /// <summary>
    /// Everything that the lexer reported, including any warnings.
    /// </summary>
    [PublicAPI]
    public ImmutableArray<Diagnostic> Diagnostics
    {
        get;
    }

    /// <summary>
    /// The error that's described by the <see cref="Message"/>.
    /// </summary>
    [PublicAPI]
    public Diagnostic FirstError
    {
        get;
    }

    /// <summary>
    /// The start position of the <see cref="FirstError"/>.
    /// </summary>
    [PublicAPI]
    public SourcePosition Position
    {
        get;
    }

    public override string Message =>
        $"{this.FirstError.Message} at " +
        $"Position {this.Position.Position}, " +
        $"Line Number {this.Position.LineNumber}, " +
        $"Column Number {this.Position.ColumnNumber}";

    #endregion

}
