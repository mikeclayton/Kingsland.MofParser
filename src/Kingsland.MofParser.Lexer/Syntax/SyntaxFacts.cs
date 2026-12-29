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

using System.Collections.Frozen;
using System.Collections.Generic;
using System.Diagnostics;

namespace Kingsland.MofParser.Syntax
{
    /// <summary>
    /// Defines a set of methods to determine how Unicode characters are treated in MOF.
    /// </summary>
    public static class SyntaxFacts
    {
        /// <summary>
        /// Returns true if the Unicode character is a hexadecimal digit.
        /// </summary>
        /// <param name="c">The Unicode character.</param>
        /// <returns>true if the character is a hexadecimal digit 0-9, A-F, a-f.</returns>
        internal static bool IsHexDigit(char c)
        {
            return (c >= '0' && c <= '9') ||
                   (c >= 'A' && c <= 'F') ||
                   (c >= 'a' && c <= 'f');
        }

        /// <summary>
        /// Returns true if the Unicode character is a binary (0-1) digit.
        /// </summary>
        /// <param name="c">The Unicode character.</param>
        /// <returns>true if the character is a binary digit.</returns>
        internal static bool IsBinaryDigit(char c)
        {
            return c == '0' | c == '1';
        }

        /// <summary>
        /// Returns true if the Unicode character is a decimal digit.
        /// </summary>
        /// <param name="c">The Unicode character.</param>
        /// <returns>true if the Unicode character is a decimal digit.</returns>
        internal static bool IsDecDigit(char c)
        {
            return c >= '0' && c <= '9';
        }

        /// <summary>
        /// Returns the value of a hexadecimal Unicode character.
        /// </summary>
        /// <param name="c">The Unicode character.</param>
        internal static int HexValue(char c)
        {
            Debug.Assert(IsHexDigit(c));
            return (c >= '0' && c <= '9') ? c - '0' : (c & 0xdf) - 'A' + 10;
        }

        /// <summary>
        /// Returns true if the Unicode character represents a whitespace.
        /// </summary>
        /// <param name="ch">The Unicode character.</param>
        public static bool IsWhitespace(char ch)
        {
            // MOF: WS = U+0020 / U+0009 / U+000D / U+000A
            // (like Roslyn, this doesn't include the new-line characters)

            return ch == ' '
                || ch == '\t';
        }

        /// <summary>
        /// Returns true if the Unicode character is a newline character.
        /// </summary>
        /// <param name="ch">The Unicode character.</param>
        public static bool IsNewLine(char ch)
        {
            // new-line-character:
            //   Carriage return character (U+000D)
            //   Line feed character (U+000A)
            //
            // MOF: U+0085, U+2028 and U+2029 are new-line characters in C#, but not in MOF.

            return ch == '\r'
                || ch == '\n';
        }

        /// <summary>
        /// Returns true if the Unicode character can be the starting character of a MOF identifier.
        /// </summary>
        /// <param name="ch">The Unicode character.</param>
        public static bool IsIdentifierStartCharacter(char ch)
        {
            // MOF: firstIdentifierChar = UPPERALPHA / LOWERALPHA / UNDERSCORE
            return (ch >= 'a' && ch <= 'z') ||
                   (ch >= 'A' && ch <= 'Z') ||
                   ch == '_';
        }

        /// <summary>
        /// Returns true if the Unicode character can be a part of a MOF identifier.
        /// </summary>
        /// <param name="ch">The Unicode character.</param>
        public static bool IsIdentifierPartCharacter(char ch)
        {
            // MOF: nextIdentifierChar = firstIdentifierChar / decimalDigit
            return IsIdentifierStartCharacter(ch) || IsDecDigit(ch);
        }

        // MOF: Roslyn uses a big switch statement for this, but MOF keywords are case-insensitive.
        //
        // These are the names in "ANNEX A (normative) MOF keywords", plus some that are missing from the annex but are
        // described as keywords in the body of the specification (e.g. "policy" and "reference").
        private static readonly FrozenDictionary<string, SyntaxKind> s_keywords =
            new Dictionary<string, SyntaxKind>
            {
                ["#pragma"] = SyntaxKind.PragmaKeyword,
                ["any"] = SyntaxKind.AnyKeyword,
                ["as"] = SyntaxKind.AsKeyword,
                ["association"] = SyntaxKind.AssociationKeyword,
                ["boolean"] = SyntaxKind.BooleanKeyword,
                ["class"] = SyntaxKind.ClassKeyword,
                ["datetime"] = SyntaxKind.DateTimeKeyword,
                ["disableoverride"] = SyntaxKind.DisableOverrideKeyword,
                ["enableoverride"] = SyntaxKind.EnableOverrideKeyword,
                ["enumeration"] = SyntaxKind.EnumerationKeyword,
                ["enumerationvalue"] = SyntaxKind.EnumerationValueKeyword,
                ["false"] = SyntaxKind.FalseKeyword,
                ["flavor"] = SyntaxKind.FlavorKeyword,
                ["include"] = SyntaxKind.IncludeKeyword,
                ["instance"] = SyntaxKind.InstanceKeyword,
                ["integer"] = SyntaxKind.IntegerKeyword,
                ["method"] = SyntaxKind.MethodKeyword,
                ["null"] = SyntaxKind.NullKeyword,
                ["octetstring"] = SyntaxKind.OctetStringKeyword,
                ["of"] = SyntaxKind.OfKeyword,
                ["parameter"] = SyntaxKind.ParameterKeyword,
                ["policy"] = SyntaxKind.PolicyKeyword,
                ["property"] = SyntaxKind.PropertyKeyword,
                ["qualifier"] = SyntaxKind.QualifierKeyword,
                ["qualifiertype"] = SyntaxKind.QualifierTypeKeyword,
                ["real32"] = SyntaxKind.Real32Keyword,
                ["real64"] = SyntaxKind.Real64Keyword,
                ["ref"] = SyntaxKind.RefKeyword,
                ["reference"] = SyntaxKind.ReferenceKeyword,
                ["restricted"] = SyntaxKind.RestrictedKeyword,
                ["scope"] = SyntaxKind.ScopeKeyword,
                ["string"] = SyntaxKind.StringKeyword,
                ["structure"] = SyntaxKind.StructureKeyword,
                ["true"] = SyntaxKind.TrueKeyword,
                ["value"] = SyntaxKind.ValueKeyword,
                ["void"] = SyntaxKind.VoidKeyword,
            }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

        public static SyntaxKind GetKeywordKind(string text)
        {
            return s_keywords.GetValueOrDefault(text, SyntaxKind.None);
        }

        public static bool IsReservedKeyword(SyntaxKind kind)
        {
            return kind >= SyntaxKind.PragmaKeyword && kind <= SyntaxKind.NullKeyword;
        }

        public static bool IsContextualKeyword(SyntaxKind kind)
        {
            return kind >= SyntaxKind.AnyKeyword && kind <= SyntaxKind.VoidKeyword;
        }

        public static bool IsIntegerLiteral(SyntaxKind kind)
        {
            return kind >= SyntaxKind.BinaryLiteralToken && kind <= SyntaxKind.HexLiteralToken;
        }

        /// <summary>
        /// Gets the text of a token that's always the same, or an empty string if it isn't.
        /// </summary>
        public static string GetText(SyntaxKind kind)
        {
            switch (kind)
            {
                case SyntaxKind.OpenBraceToken:
                    return "{";
                case SyntaxKind.CloseBraceToken:
                    return "}";
                case SyntaxKind.OpenBracketToken:
                    return "[";
                case SyntaxKind.CloseBracketToken:
                    return "]";
                case SyntaxKind.OpenParenToken:
                    return "(";
                case SyntaxKind.CloseParenToken:
                    return ")";
                case SyntaxKind.ColonToken:
                    return ":";
                case SyntaxKind.CommaToken:
                    return ",";
                case SyntaxKind.DotToken:
                    return ".";
                case SyntaxKind.EqualsToken:
                    return "=";
                case SyntaxKind.SemicolonToken:
                    return ";";
                default:
                    return string.Empty;
            }
        }
    }
}
