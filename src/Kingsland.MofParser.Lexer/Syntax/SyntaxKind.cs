namespace Kingsland.MofParser.Syntax
{
    public enum SyntaxKind
    {
        None = 0,

        /// <summary>A run of spaces and tabs. Doesn't include line breaks.</summary>
        WhitespaceTrivia,

        /// <summary>A single line break - "\r\n", "\r" or "\n".</summary>
        EndOfLineTrivia,

        /// <summary>"// ...", not including the line break.</summary>
        SingleLineCommentTrivia,

        /// <summary>"/* ... */"</summary>
        MultiLineCommentTrivia,

        /// <summary>The last token in every file. It has no text, but it can have leading trivia.</summary>
        EndOfFileToken,

        /// <summary>Text that isn't valid MOF. Always has at least one diagnostic.</summary>
        BadToken,

        /// <summary>"{"</summary>
        OpenBraceToken,

        /// <summary>"}"</summary>
        CloseBraceToken,

        /// <summary>"["</summary>
        OpenBracketToken,

        /// <summary>"]"</summary>
        CloseBracketToken,

        /// <summary>"("</summary>
        OpenParenToken,

        /// <summary>")"</summary>
        CloseParenToken,

        /// <summary>":"</summary>
        ColonToken,

        /// <summary>","</summary>
        CommaToken,

        /// <summary>"."</summary>
        DotToken,

        /// <summary>"="</summary>
        EqualsToken,

        /// <summary>";"</summary>
        SemicolonToken,

        /// <summary>7.7.1 Names - IDENTIFIER</summary>
        IdentifierToken,

        /// <summary>7.7.3 Alias identifier - aliasIdentifier</summary>
        AliasIdentifierToken,

        /// <summary>7.6.1.1 Integer value - binaryValue</summary>
        BinaryLiteralToken,

        /// <summary>7.6.1.1 Integer value - octalValue</summary>
        OctalLiteralToken,

        /// <summary>7.6.1.1 Integer value - decimalValue</summary>
        DecimalLiteralToken,

        /// <summary>7.6.1.1 Integer value - hexValue</summary>
        HexLiteralToken,

        /// <summary>7.6.1.2 Real value - realValue</summary>
        RealLiteralToken,

        /// <summary>7.6.1.3 String values - singleStringValue</summary>
        StringLiteralToken,

        // Reserved keywords.  These can't be used as names, so they're used for SyntaxToken.Kind.

        PragmaKeyword,
        FalseKeyword,
        TrueKeyword,
        NullKeyword,

        // Contextual keywords.  These are only keywords in certain places (e.g. a class can have a property called "Value")
        // and only the parser knows whether it's in one of them.  They're only ever used for SyntaxToken.ContextualKind, and
        // SyntaxToken.Kind is always IdentifierToken.

        AnyKeyword,
        AsKeyword,
        AssociationKeyword,
        BooleanKeyword,
        ClassKeyword,
        DateTimeKeyword,
        DisableOverrideKeyword,
        EnableOverrideKeyword,
        EnumerationKeyword,
        EnumerationValueKeyword,
        FlavorKeyword,
        IncludeKeyword,
        InstanceKeyword,
        IntegerKeyword,
        MethodKeyword,
        OctetStringKeyword,
        OfKeyword,
        ParameterKeyword,
        PolicyKeyword,
        PropertyKeyword,
        QualifierKeyword,
        QualifierTypeKeyword,
        Real32Keyword,
        Real64Keyword,
        RefKeyword,
        ReferenceKeyword,
        RestrictedKeyword,
        ScopeKeyword,
        StringKeyword,
        StructureKeyword,
        ValueKeyword,
        VoidKeyword,
    }
}
