// Derived from Roslyn (the .NET compiler platform).
// https://github.com/dotnet/roslyn
//
// Original notice:
// =====
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.
// =====
//
// Substantially modified for Kingsland.MofParser.
// See THIRD-PARTY-NOTICES.txt for attribution details.

using Kingsland.MofParser.Text;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Text;

// Resharper disable once CheckNamespace
#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace Kingsland.MofParser.Syntax
#pragma warning restore IDE0130 // Namespace does not match folder structure
{
    /// <summary>
    /// A cut down version of the Roslyn C# lexer that reads MOF instead.
    /// </summary>
    /// <remarks>
    /// This deliberately keeps the names, structure and style of the original (src/Compilers/CSharp/Portable/Parser/Lexer.cs)
    /// so that the two can be compared.  Anything that behaves differently has a comment that starts with "MOF:".
    /// 
    /// The grammar rules in the comments are from the MOF specification (DSP0221 3.0.1) - see
    /// https://www.dmtf.org/sites/default/files/standards/documents/DSP0221_3.0.1.pdf
    /// </remarks>
    internal sealed class Lexer : AbstractLexer
    {
        private const int TriviaListInitialCapacity = 8;

        private readonly StringBuilder _builder;
        private int _badTokenCount; // cumulative count of bad tokens produced

        private readonly ImmutableArray<SyntaxTrivia>.Builder _leadingTriviaCache;
        private readonly ImmutableArray<SyntaxTrivia>.Builder _trailingTriviaCache;

        internal struct TokenInfo
        {
            // scanned values
            internal SyntaxKind Kind;
            internal SyntaxKind ContextualKind;
            internal string? Text;
            internal string? StringValue;
            internal BigInteger? IntegerValue;
            internal double? DoubleValue;
        }

        public Lexer(SourceText text)
            : base(text)
        {
            _builder = new StringBuilder();
            _leadingTriviaCache = ImmutableArray.CreateBuilder<SyntaxTrivia>(TriviaListInitialCapacity);
            _trailingTriviaCache = ImmutableArray.CreateBuilder<SyntaxTrivia>(TriviaListInitialCapacity);
        }

        public SyntaxToken Lex()
        {
            return this.LexSyntaxToken();
        }

        private SyntaxToken LexSyntaxToken()
        {
            _leadingTriviaCache.Clear();
            this.LexSyntaxTrivia(isTrailing: false, triviaList: _leadingTriviaCache);
            var leading = _leadingTriviaCache;

            var tokenInfo = default(TokenInfo);

            this.Start();
            this.ScanSyntaxToken(ref tokenInfo);
            var position = this.LexemeStartPosition;
            var errors = this.GetErrors();

            _trailingTriviaCache.Clear();
            this.LexSyntaxTrivia(isTrailing: true, triviaList: _trailingTriviaCache);
            var trailing = _trailingTriviaCache;

            return Create(in tokenInfo, position, leading, trailing, errors);
        }

        private static SyntaxToken Create(in TokenInfo info, int position, ImmutableArray<SyntaxTrivia>.Builder leading, ImmutableArray<SyntaxTrivia>.Builder trailing, Diagnostic[]? errors)
        {
            Debug.Assert(info.Kind != SyntaxKind.IdentifierToken || info.StringValue != null);

            object? value;
            switch (info.Kind)
            {
                case SyntaxKind.IdentifierToken:
                case SyntaxKind.AliasIdentifierToken:
                case SyntaxKind.StringLiteralToken:
                    value = info.StringValue;
                    break;
                case SyntaxKind.BinaryLiteralToken:
                case SyntaxKind.OctalLiteralToken:
                case SyntaxKind.DecimalLiteralToken:
                case SyntaxKind.HexLiteralToken:
                    value = info.IntegerValue;
                    break;
                case SyntaxKind.RealLiteralToken:
                    value = info.DoubleValue;
                    break;
                case SyntaxKind.TrueKeyword:
                    value = true;
                    break;
                case SyntaxKind.FalseKeyword:
                    value = false;
                    break;
                default:
                    value = null;
                    break;
            }

            return new SyntaxToken(
                info.Kind,
                info.ContextualKind == SyntaxKind.None ? info.Kind : info.ContextualKind,
                position,
                info.Text ?? SyntaxFacts.GetText(info.Kind),
                value,
                leading.ToImmutable(),
                trailing.ToImmutable(),
                errors == null ? ImmutableArray<Diagnostic>.Empty : ImmutableArray.Create(errors));
        }

        private void ScanSyntaxToken(ref TokenInfo info)
        {
            // Initialize for new token scan
            info.Kind = SyntaxKind.None;
            info.ContextualKind = SyntaxKind.None;
            info.Text = null;

            char character;
            int startingPosition = TextWindow.Position;

            // Start scanning the token
            character = TextWindow.PeekChar();
            switch (character)
            {
                case '\"':
                    this.ScanStringLiteral(ref info);
                    break;

                case '.':
                    if (!this.ScanNumericLiteral(ref info))
                    {
                        TextWindow.AdvanceChar();
                        info.Kind = SyntaxKind.DotToken;
                    }

                    break;

                case ',':
                    TextWindow.AdvanceChar();
                    info.Kind = SyntaxKind.CommaToken;
                    break;

                case ':':
                    TextWindow.AdvanceChar();
                    info.Kind = SyntaxKind.ColonToken;
                    break;

                case ';':
                    TextWindow.AdvanceChar();
                    info.Kind = SyntaxKind.SemicolonToken;
                    break;

                case '=':
                    TextWindow.AdvanceChar();
                    info.Kind = SyntaxKind.EqualsToken;
                    break;

                case '(':
                    TextWindow.AdvanceChar();
                    info.Kind = SyntaxKind.OpenParenToken;
                    break;

                case ')':
                    TextWindow.AdvanceChar();
                    info.Kind = SyntaxKind.CloseParenToken;
                    break;

                case '{':
                    TextWindow.AdvanceChar();
                    info.Kind = SyntaxKind.OpenBraceToken;
                    break;

                case '}':
                    TextWindow.AdvanceChar();
                    info.Kind = SyntaxKind.CloseBraceToken;
                    break;

                case '[':
                    TextWindow.AdvanceChar();
                    info.Kind = SyntaxKind.OpenBracketToken;
                    break;

                case ']':
                    TextWindow.AdvanceChar();
                    info.Kind = SyntaxKind.CloseBracketToken;
                    break;

                // MOF: there are no arithmetic operators, so these can only be the sign at the start of a number.
                case '+':
                case '-':
                    if (!this.ScanNumericLiteral(ref info))
                    {
                        goto default;
                    }

                    break;

                // MOF: "$" is the start of an alias, not an interpolated string.
                case '$':
                    this.ScanAliasIdentifier(ref info);
                    break;

                // MOF: directives are part of the grammar, not trivia.
                case '#':
                    this.ScanPragmaKeyword(ref info);
                    break;

                // All the 'common' identifier characters are represented directly in these switch cases for optimal
                // perf.  Calling IsIdentifierChar() functions is relatively expensive.
                case '_':
                case (>= 'a' and <= 'z') or (>= 'A' and <= 'Z'):
                    this.ScanIdentifierOrKeyword(ref info);
                    break;

                case >= '0' and <= '9':
                    this.ScanNumericLiteral(ref info);
                    break;

                case SlidingTextWindow.InvalidCharacter:
                    if (!TextWindow.IsReallyAtEnd())
                    {
                        goto default;
                    }

                    info.Kind = SyntaxKind.EndOfFileToken;
                    break;

                default:
                    TextWindow.AdvanceChar();

                    // If we ran into the start of a surrogate pair, then see if we have the whole pair.  If so,
                    // skip the pair in its entirety so we can produce a good error message that treats the two as a
                    // single entity to tell the user about.
                    if (char.IsHighSurrogate(character) && char.IsLowSurrogate(TextWindow.PeekChar()))
                        TextWindow.AdvanceChar();

                    // If we get too many characters that we cannot make sense of, treat the entire rest of the file as
                    // a single invalid character, so we can bail out of parsing early without producing an unbounded
                    // number of errors.
                    if (_badTokenCount++ <= 200)
                    {
                        info.Text = this.GetInternedLexemeText();
                    }
                    else
                    {
                        int end = TextWindow.Text.Length;
                        info.Text = TextWindow.Text.ToString(TextSpan.FromBounds(startingPosition, end));
                        TextWindow.Reset(end);
                    }

                    info.Kind = SyntaxKind.BadToken;
                    this.AddError(ErrorCode.ERR_UnexpectedCharacter, info.Text);
                    break;
            }
        }

        private bool ScanInteger()
        {
            int start = TextWindow.Position;
            while (TextWindow.PeekChar() is >= '0' and <= '9')
            {
                TextWindow.AdvanceChar();
            }

            return start < TextWindow.Position;
        }

        // MOF: the number formats are different enough from C# that this only follows the general shape of the original.
        //
        //   binaryValue          = [ "+" / "-" ] 1*binaryDigit ( "b" / "B" )
        //
        //   octalValue           = [ "+" / "-" ] unsignedOctalValue
        //   unsignedOctalValue   = "0" 1*octalDigit
        //
        //   hexValue             = [ "+" / "-" ] ( "0x" / "0X" ) 1*hexDigit
        //
        //   decimalValue         = [ "+" / "-" ] unsignedDecimalValue
        //   unsignedDecimalValue = "0" / positiveDecimalDigit *decimalDigit
        //
        //   realValue            = [ "+" / "-" ] *decimalDigit "." 1*decimalDigit
        //                          [ ( "e" / "E" ) [ "+" / "-" ] 1*decimalDigit ]
        private bool ScanNumericLiteral(ref TokenInfo info)
        {
            int start = TextWindow.Position;
            char ch;
            bool isNegative = false;
            info.Text = null;

            if ((ch = TextWindow.PeekChar()) is '-' or '+')
            {
                isNegative = ch == '-';
                TextWindow.AdvanceChar();
            }

            // Whichever type of number it is, the next part is a (possibly empty) block of decimal digits.  The
            // character after that tells us what we're reading.
            int digitsStart = TextWindow.Position;
            bool hasDigits = this.ScanInteger();
            if (!hasDigits && !(TextWindow.PeekChar() == '.' && SyntaxFacts.IsDecDigit(TextWindow.PeekChar(1))))
            {
                // we only have a sign or a dot so far.. (no preceding number or following number)
                TextWindow.Reset(start);
                return false;
            }

            var digits = TextWindow.GetText(digitsStart, intern: true);
            ch = TextWindow.PeekChar();
            if (ch == '.')
            {
                this.ScanRealLiteral(ref info);
            }
            else if (ch is 'b' or 'B')
            {
                TextWindow.AdvanceChar();
                info.Kind = SyntaxKind.BinaryLiteralToken;
                info.IntegerValue = this.GetValueInteger(digits, radix: 2, isNegative);
            }
            else if (ch is 'x' or 'X')
            {
                TextWindow.AdvanceChar();
                int hexDigitsStart = TextWindow.Position;
                while (SyntaxFacts.IsHexDigit(TextWindow.PeekChar()))
                {
                    TextWindow.AdvanceChar();
                }

                info.Kind = SyntaxKind.HexLiteralToken;
                if (digits == "0")
                {
                    info.IntegerValue = this.GetValueInteger(TextWindow.GetText(hexDigitsStart, intern: false), radix: 16, isNegative);
                }
                else
                {
                    this.AddError(ErrorCode.ERR_InvalidNumber);
                }
            }
            else if (digits.Length > 1 && digits[0] == '0')
            {
                // a decimalValue can't have any leading zeros
                info.Kind = SyntaxKind.OctalLiteralToken;
                info.IntegerValue = this.GetValueInteger(digits, radix: 8, isNegative);
            }
            else
            {
                info.Kind = SyntaxKind.DecimalLiteralToken;
                info.IntegerValue = this.GetValueInteger(digits, radix: 10, isNegative);
            }

            info.Text = this.GetInternedLexemeText();
            return true;
        }

        // Scans the rest of a realValue, starting from the decimal point.
        private void ScanRealLiteral(ref TokenInfo info)
        {
            Debug.Assert(TextWindow.PeekChar() == '.');
            info.Kind = SyntaxKind.RealLiteralToken;

            TextWindow.AdvanceChar();
            if (!this.ScanInteger())
            {
                this.AddError(ErrorCode.ERR_InvalidReal);
                return;
            }

            if (TextWindow.PeekChar() is 'E' or 'e')
            {
                TextWindow.AdvanceChar();
                if (TextWindow.PeekChar() is '-' or '+')
                {
                    TextWindow.AdvanceChar();
                }

                if (!this.ScanInteger())
                {
                    this.AddError(ErrorCode.ERR_InvalidReal);
                    return;
                }
            }

            info.DoubleValue = this.GetValueDouble(this.GetNonInternedLexemeText());
        }

        // MOF: the specification doesn't limit the size of an integer.  That depends on the type of whatever it's being
        // assigned to, which we don't know yet, so there's no overflow check like there is in C#.
        private BigInteger? GetValueInteger(string text, int radix, bool isNegative)
        {
            if (text.Length == 0)
            {
                this.AddError(ErrorCode.ERR_InvalidNumber);
                return null;
            }

            var value = BigInteger.Zero;
            foreach (char c in text)
            {
                int digit = SyntaxFacts.HexValue(c);
                if (digit >= radix)
                {
                    this.AddError(ErrorCode.ERR_InvalidNumber);
                    return null;
                }

                value = value * radix + digit;
            }

            return isNegative ? -value : value;
        }

        private double GetValueDouble(string text)
        {
            double result = double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
            if (double.IsInfinity(result))
            {
                //we've already lexed the literal, so the error must be from overflow
                this.AddError(ErrorCode.WRN_FloatOverflow);
            }

            return result;
        }

        // IDENTIFIER          = firstIdentifierChar *( nextIdentifierChar )
        // firstIdentifierChar = UPPERALPHA / LOWERALPHA / UNDERSCORE
        // nextIdentifierChar  = firstIdentifierChar / decimalDigit
        private bool ScanIdentifier(ref TokenInfo info)
        {
            if (!SyntaxFacts.IsIdentifierStartCharacter(TextWindow.PeekChar()))
            {
                return false;
            }

            while (SyntaxFacts.IsIdentifierPartCharacter(TextWindow.PeekChar()))
            {
                TextWindow.AdvanceChar();
            }

            info.StringValue = info.Text = this.GetInternedLexemeText();
            return true;
        }

        private bool ScanIdentifierOrKeyword(ref TokenInfo info)
        {
            info.ContextualKind = SyntaxKind.None;

            if (this.ScanIdentifier(ref info))
            {
                Debug.Assert(info.Text != null);

                // check to see if it is an actual keyword
                info.Kind = SyntaxFacts.GetKeywordKind(info.Text);
                if (info.Kind == SyntaxKind.None)
                {
                    info.ContextualKind = info.Kind = SyntaxKind.IdentifierToken;
                }
                else if (SyntaxFacts.IsContextualKeyword(info.Kind))
                {
                    // Let the parser decide which instances are actually keywords.
                    info.ContextualKind = info.Kind;
                    info.Kind = SyntaxKind.IdentifierToken;
                }

                return true;
            }
            else
            {
                info.Kind = SyntaxKind.None;
                return false;
            }
        }

        // MOF: aliasIdentifier = "$" IDENTIFIER
        private void ScanAliasIdentifier(ref TokenInfo info)
        {
            Debug.Assert(TextWindow.PeekChar() == '$');
            TextWindow.AdvanceChar();
            if (this.ScanIdentifier(ref info))
            {
                info.Kind = SyntaxKind.AliasIdentifierToken;
                info.StringValue = TextWindow.GetText(LexemeStartPosition + 1, intern: true);
            }
            else
            {
                info.Kind = SyntaxKind.BadToken;
                info.Text = this.GetInternedLexemeText();
                this.AddError(ErrorCode.ERR_InvalidAliasIdentifier);
            }
        }

        // MOF: PRAGMA = "#pragma"  ; keyword: case insensitive
        private void ScanPragmaKeyword(ref TokenInfo info)
        {
            Debug.Assert(TextWindow.PeekChar() == '#');
            TextWindow.AdvanceChar();
            while (SyntaxFacts.IsIdentifierPartCharacter(TextWindow.PeekChar()))
            {
                TextWindow.AdvanceChar();
            }

            info.Text = this.GetInternedLexemeText();
            info.Kind = SyntaxFacts.GetKeywordKind(info.Text);
            if (info.Kind != SyntaxKind.PragmaKeyword)
            {
                info.Kind = SyntaxKind.BadToken;
                this.AddError(ErrorCode.ERR_InvalidDirective, info.Text);
            }
        }

        private void LexSyntaxTrivia(bool isTrailing, ImmutableArray<SyntaxTrivia>.Builder triviaList)
        {
            while (true)
            {
                this.Start();
                char ch = TextWindow.PeekChar();
                switch (ch)
                {
                    case ' ':
                    case '\t':       // Horizontal tab
                        this.AddTrivia(SyntaxKind.WhitespaceTrivia, this.ScanWhitespace(), triviaList);
                        break;
                    case '/':
                        if ((ch = TextWindow.PeekChar(1)) == '/')
                        {
                            // normal single line comment
                            lexSingleLineComment(triviaList);
                            break;
                        }
                        else if (ch == '*')
                        {
                            lexMultiLineComment(triviaList);
                            break;
                        }

                        // not trivia
                        return;
                    case '\r':
                    case '\n':
                        this.AddTrivia(SyntaxKind.EndOfLineTrivia, this.ScanEndOfLine(), triviaList);
                        if (isTrailing)
                        {
                            return;
                        }

                        break;

                    default:
                        return;
                }
            }

            void lexSingleLineComment(ImmutableArray<SyntaxTrivia>.Builder triviaList)
            {
                this.ScanToEndOfLine();
                var text = this.GetNonInternedLexemeText();
                this.AddTrivia(SyntaxKind.SingleLineCommentTrivia, text, triviaList);
            }

            void lexMultiLineComment(ImmutableArray<SyntaxTrivia>.Builder triviaList)
            {
                // MOF: it's not an error if the comment didn't end.  See DSP0221, 5.4 Comments - "A comment that begins
                // with /* is terminated by the next */ sequence, or by the end of the MOF file, whichever comes first".
                this.ScanMultiLineComment(out _);

                var text = this.GetNonInternedLexemeText();
                this.AddTrivia(SyntaxKind.MultiLineCommentTrivia, text, triviaList);
            }
        }

        private void AddTrivia(SyntaxKind kind, string text, ImmutableArray<SyntaxTrivia>.Builder list)
        {
            list.Add(new SyntaxTrivia(kind, this.LexemeStartPosition, text));
        }

        private void ScanMultiLineComment(out bool isTerminated)
        {
            Debug.Assert(TextWindow.PeekChar() == '/' && TextWindow.PeekChar(1) == '*');
            TextWindow.AdvanceChar(2);

            char ch;
            while (true)
            {
                if ((ch = TextWindow.PeekChar()) == SlidingTextWindow.InvalidCharacter && TextWindow.IsReallyAtEnd())
                {
                    isTerminated = false;
                    break;
                }
                else if (ch == '*' && TextWindow.PeekChar(1) == '/')
                {
                    TextWindow.AdvanceChar(2);
                    isTerminated = true;
                    break;
                }
                else
                {
                    TextWindow.AdvanceChar();
                }
            }
        }

        private void ScanToEndOfLine()
        {
            char ch;
            while (!SyntaxFacts.IsNewLine(ch = TextWindow.PeekChar()) &&
                (ch != SlidingTextWindow.InvalidCharacter || !TextWindow.IsReallyAtEnd()))
            {
                TextWindow.AdvanceChar();
            }
        }

        /// <summary>
        /// Scans a new-line sequence (either a single new-line character or a CR-LF combo).
        /// </summary>
        /// <returns>The new-line text</returns>
        private string ScanEndOfLine()
        {
            Debug.Assert(SyntaxFacts.IsNewLine(TextWindow.PeekChar()));

            switch (TextWindow.PeekChar())
            {
                case '\r':
                    TextWindow.AdvanceChar();
                    return TextWindow.TryAdvance('\n') ? "\r\n" : "\r";
                default:
                    TextWindow.AdvanceChar();
                    return "\n";
            }
        }

        /// <summary>
        /// Scans all of the whitespace (not new-lines) until it runs out.
        /// </summary>
        /// <returns>The whitespace text</returns>
        private string ScanWhitespace()
        {
            Debug.Assert(SyntaxFacts.IsWhitespace(TextWindow.PeekChar()));

            while (SyntaxFacts.IsWhitespace(TextWindow.PeekChar()))
            {
                TextWindow.AdvanceChar();
            }

            Debug.Assert(this.CurrentLexemeWidth > 0);
            return this.GetInternedLexemeText();
        }

        // MOF: this scans a singleStringValue.  It's up to the parser to join adjacent strings into a stringValue,
        // because there can be trivia between them.
        //
        //   singleStringValue = DOUBLEQUOTE *stringChar DOUBLEQUOTE
        //   stringValue       = singleStringValue *( *WS singleStringValue )
        //
        //   stringChar        = stringUCSchar / stringEscapeSequence
        //   stringUCSchar     = U+0020...U+0021 / U+0023...U+D7FF /
        //                       U+E000...U+FFFD / U+10000...U+10FFFF
        private void ScanStringLiteral(ref TokenInfo info)
        {
            var quoteCharacter = TextWindow.PeekChar();
            Debug.Assert(quoteCharacter is '"');

            TextWindow.AdvanceChar();
            _builder.Length = 0;
            bool hasUnescapedCharacter = false;

            while (true)
            {
                char ch = TextWindow.PeekChar();

                if (ch == '\\')
                {
                    ch = this.ScanEscapeSequence(out var c2);
                    _builder.Append(ch);
                    if (c2 != SlidingTextWindow.InvalidCharacter)
                    {
                        _builder.Append(c2);
                    }
                }
                else if (ch == quoteCharacter)
                {
                    TextWindow.AdvanceChar();
                    break;
                }
                else if (ch == SlidingTextWindow.InvalidCharacter && TextWindow.IsReallyAtEnd())
                {
                    // Reached the end of the source without finding the end-quote.  Give an error back at the
                    // starting point. And finish lexing this string.
                    this.AddError(LexemeStartPosition, width: 1, ErrorCode.ERR_UnterminatedStringLit);
                    break;
                }
                else
                {
                    // MOF: Roslyn ends the string at a new-line, but MOF files with multi-line strings do exist (there's
                    // even one in the examples in the specification - see GOLF_Base) so just give a warning.  Only do it
                    // once per string though, otherwise long strings get very noisy.
                    if (!hasUnescapedCharacter && !this.IsStringUcsChar(ch))
                    {
                        hasUnescapedCharacter = true;
                        this.AddError(TextWindow.Position, width: 1, ErrorCode.WRN_UnescapedCharacter, ((int)ch).ToString("X4"));
                    }

                    TextWindow.AdvanceChar();
                    _builder.Append(ch);
                }
            }

            info.Kind = SyntaxKind.StringLiteralToken;
            info.Text = this.GetNonInternedLexemeText();

            if (_builder.Length > 0)
            {
                info.StringValue = _builder.ToString();
            }
            else
            {
                info.StringValue = string.Empty;
            }
        }

        // MOF: checks whether the character at the current position in a string is a stringUCSchar.
        private bool IsStringUcsChar(char ch)
        {
            if (char.IsHighSurrogate(ch))
            {
                return char.IsLowSurrogate(TextWindow.PeekChar(1));
            }

            if (char.IsLowSurrogate(ch))
            {
                return char.IsHighSurrogate(TextWindow.PreviousChar());
            }

            return ch is >= '\u0020' and <= '\uFFFD';
        }

        // stringEscapeSequence = BACKSLASH ( BACKSLASH / DOUBLEQUOTE / SINGLEQUOTE /
        //                        BACKSPACE_ESC / TAB_ESC / LINEFEED_ESC /
        //                        FORMFEED_ESC / CARRIAGERETURN_ESC /
        //                        escapedUCSchar )
        private char ScanEscapeSequence(out char surrogateCharacter)
        {
            var start = TextWindow.Position;
            surrogateCharacter = SlidingTextWindow.InvalidCharacter;
            char ch = TextWindow.NextChar();
            Debug.Assert(ch == '\\');

            ch = TextWindow.NextChar();
            switch (ch)
            {
                // escaped characters that translate to themselves
                case '\'':
                case '"':
                case '\\':
                    break;
                // translate escapes as per DSP0221 7.6.1.3
                case 'b':
                    ch = '\u0008';
                    break;
                case 'f':
                    ch = '\u000c';
                    break;
                case 'n':
                    ch = '\u000a';
                    break;
                case 'r':
                    ch = '\u000d';
                    break;
                case 't':
                    ch = '\u0009';
                    break;
                case 'x':
                case 'X':
                    TextWindow.Reset(start);
                    Diagnostic? error;
                    ch = NextUnicodeEscape(surrogateCharacter: out surrogateCharacter, info: out error);
                    AddError(error);
                    break;
                default:
                    this.AddError(start, TextWindow.Position - start, ErrorCode.ERR_IllegalEscape);
                    break;
            }

            return ch;
        }

        // MOF: escapedUCSchar = ( "x" / "X" ) 1*6( hexDigit )
        private char NextUnicodeEscape(out char surrogateCharacter, out Diagnostic? info)
        {
            surrogateCharacter = SlidingTextWindow.InvalidCharacter;
            info = null;

            int start = TextWindow.Position;
            char character = TextWindow.PeekChar();
            Debug.Assert(character == '\\');
            TextWindow.AdvanceChar();

            character = TextWindow.PeekChar();
            Debug.Assert(character == 'x' || character == 'X');

            uint uintChar = 0;

            TextWindow.AdvanceChar();
            if (!SyntaxFacts.IsHexDigit(TextWindow.PeekChar()))
            {
                info = CreateIllegalEscapeDiagnostic(start);
            }
            else
            {
                for (int i = 0; i < 6; i++)
                {
                    character = TextWindow.PeekChar();
                    if (!SyntaxFacts.IsHexDigit(character))
                    {
                        break;
                    }

                    uintChar = (uint)((uintChar << 4) + SyntaxFacts.HexValue(character));
                    TextWindow.AdvanceChar();
                }

                if (uintChar > 0x0010FFFF)
                {
                    info = CreateIllegalEscapeDiagnostic(start);
                }
                else
                {
                    character = GetCharsFromUtf32(uintChar, out surrogateCharacter);
                }
            }

            return character;
        }

        private Diagnostic CreateIllegalEscapeDiagnostic(int start)
        {
            return MakeError(start,
                TextWindow.Position - start,
                ErrorCode.ERR_IllegalEscape);
        }

        private static char GetCharsFromUtf32(uint codepoint, out char lowSurrogate)
        {
            if (codepoint < (uint)0x00010000)
            {
                lowSurrogate = SlidingTextWindow.InvalidCharacter;
                return (char)codepoint;
            }
            else
            {
                Debug.Assert(codepoint > 0x0000FFFF && codepoint <= 0x0010FFFF);
                lowSurrogate = (char)((codepoint - 0x00010000) % 0x0400 + 0xDC00);
                return (char)((codepoint - 0x00010000) / 0x0400 + 0xD800);
            }
        }
    }
}
