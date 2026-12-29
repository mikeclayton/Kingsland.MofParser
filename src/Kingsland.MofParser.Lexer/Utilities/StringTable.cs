namespace Kingsland.MofParser.Utilities
{
    /// <summary>
    /// Shares a single string between all of the lexemes with the same text.
    /// </summary>
    /// <remarks>
    /// This isn't a port of Roslyn's StringTable - that has a lot of extra machinery to share strings between threads.
    /// </remarks>
    internal sealed class StringTable
    {
        private readonly HashSet<string>.AlternateLookup<ReadOnlySpan<char>> _strings =
            new HashSet<string>(StringComparer.Ordinal).GetAlternateLookup<ReadOnlySpan<char>>();

        public string Add(ReadOnlySpan<char> chars)
        {
            if (!_strings.TryGetValue(chars, out var text))
            {
                text = chars.ToString();
                _strings.Set.Add(text);
            }

            return text;
        }
    }
}
