using Kingsland.MofParser.Ast;
using Kingsland.MofParser.Lexing;
using Kingsland.MofParser.Models.Converter;
using Kingsland.MofParser.Models.Language;
using Kingsland.MofParser.Tokens;
using Kingsland.ParseFx.Parsing;
using Kingsland.ParseFx.Syntax;

namespace Kingsland.MofParser.Parsing;

public static class Parser
{

    public static MofSpecificationAst Parse(IEnumerable<SyntaxToken> lexerTokens, ParserQuirks quirks = ParserQuirks.None)
    {

        // remove all comments and whitespace
        var tokens = lexerTokens.Where(
            lt => (lt is not CommentToken)
                && (lt is not WhitespaceToken)
        ).ToList();

        var stream = new TokenStream(tokens);
        var program = ParserEngine.ParseMofSpecificationAst(stream, quirks);

        return program;

    }

    public static Module ParseFile(string filename)
    {
        return Parser.ParseText(File.ReadAllText(filename));
    }

    public static Module ParseText(string mofText, ParserQuirks quirks = ParserQuirks.None)
    {
        // lex the text into a sequence of tokens
        var tokens = Lexer.Lex(mofText);
        // parse the tokens into an ast tree
        var mofSpecificationAst = Parser.Parse(tokens, quirks);
        // convert the ast into a Module
        var module = ModelConverter.ConvertMofSpecificationAst(mofSpecificationAst);
        // return the result
        return module;
    }

}
