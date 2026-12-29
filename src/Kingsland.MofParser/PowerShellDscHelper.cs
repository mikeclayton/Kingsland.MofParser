using Kingsland.MofParser.Lexing;
using Kingsland.MofParser.Models.Converter;
using Kingsland.MofParser.Models.Language;
using Kingsland.MofParser.Models.Values;
using Kingsland.MofParser.Parsing;
using System.Collections.ObjectModel;

namespace Kingsland.MofParser;

[PublicAPI]
public static class PowerShellDscHelper
{

    [PublicAPI]
    public static Module ParseMofFile(string filename)
    {
        // read the text from the mof file
        var sourceText = File.ReadAllText(filename);
        // lex the text into a sequence of tokens
        var tokens = Lexer.Lex(sourceText);
        // parse the tokens into an ast tree
        var ast = Parser.Parse(tokens);
        // scan the ast for any "instance" definitions and convert them
        var module = ModelConverter.ConvertMofSpecificationAst(ast);
        return module;
    }

    [PublicAPI]
    public static ReadOnlyCollection<InstanceValue> ParseMofFileInstances(string filename)
    {
        // read the text from the mof file
        var sourceText = File.ReadAllText(filename);
        // lex the text into a sequence of tokens
        var tokens = Lexer.Lex(sourceText);
        // parse the tokens into an ast tree
        var ast = Parser.Parse(tokens);
        // scan the ast for any "instance" definitions and convert them
        var module = ModelConverter.ConvertMofSpecificationAst(ast);
        var instances = module.GetInstances().ToList().AsReadOnly();
        // return the result
        return instances;
    }

}
