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
// Modified for Kingsland.MofParser.
// See THIRD-PARTY-NOTICES.txt for attribution details.

using System.Buffers;
using System.Diagnostics;

namespace Kingsland.MofParser.Text
{
    /// <summary>
    /// An abstraction of source text.
    /// </summary>
    public abstract class SourceText
    {
        private const int CharBufferSize = 32 * 1024;

        private TextLineCollection? _lazyLineInfo;

        private protected SourceText()
        {
        }

        /// <summary>
        /// Constructs a <see cref="SourceText"/> from text in a string.
        /// </summary>
        /// <param name="text">Text.</param>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        public static SourceText From(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            return new StringText(text);
        }

        /// <summary>
        /// The length of the text in characters.
        /// </summary>
        public abstract int Length { get; }

        /// <summary>
        /// Returns a character at given position.
        /// </summary>
        /// <param name="position">The position to get the character from.</param>
        /// <returns>The character.</returns>
        /// <exception cref="ArgumentOutOfRangeException">When position is negative or 
        /// greater than <see cref="Length"/>.</exception>
        public abstract char this[int position] { get; }

        /// <summary>
        /// Copy a range of characters from this SourceText to a destination array.
        /// </summary>
        public abstract void CopyTo(int sourceIndex, char[] destination, int destinationIndex, int count);

        /// <summary>
        /// Provides a string representation of the SourceText.
        /// </summary>
        public override string ToString()
        {
            return ToString(new TextSpan(0, this.Length));
        }

        /// <summary>
        /// Gets a string containing the characters in specified span.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">When given span is outside of the text range.</exception>
        public abstract string ToString(TextSpan span);

        /// <summary>
        /// The collection of individual text lines.
        /// </summary>
        public TextLineCollection Lines
        {
            get
            {
                var info = _lazyLineInfo;
                return info ?? Interlocked.CompareExchange(ref _lazyLineInfo, info = GetLinesCore(), null) ?? info;
            }
        }

        /// <summary>
        /// Called from <see cref="Lines"/> to initialize the <see cref="TextLineCollection"/>. Thereafter,
        /// the collection is cached.
        /// </summary>
        /// <returns>A new <see cref="TextLineCollection"/> representing the individual text lines.</returns>
        protected virtual TextLineCollection GetLinesCore()
        {
            return new LineInfo(this, ParseLineStarts());
        }

        internal sealed class LineInfo : TextLineCollection
        {
            // Each entry encodes two fields in a uint:
            //   Bit  31    (1 bit):  was the prior line break a \r\n (Windows-style) pair?
            //   Bits 30-0  (31 bits): start position of this line
            //
            // Every line break is exactly one character (\n, \r) except for
            // the Windows \r\n sequence, which is two characters.  So the top bit is really a boolean:
            // 0 means the prior line break was a single character (length 1), and 1 means it was the
            // \r\n pair (length 2).  To recover the prior break length: (bit >>> 31) + 1.
            //
            // The first entry (_lineStarts[0]) always has bit 31 == 0, but that bit is never read as
            // a break length: the indexer reads break lengths from _lineStarts[index + 1], so the
            // minimum index accessed for break length is 1, which always corresponds to a real prior
            // line break.
            internal const int LineBreakLengthShift = 31;
            internal const uint LineStartMask = (1u << LineBreakLengthShift) - 1; // 31 bits

            private static int GetLineStart(uint entry) => (int)(entry & LineStartMask);

            private sealed class LineStartComparer : IComparer<uint>
            {
                public static readonly LineStartComparer Instance = new LineStartComparer();
                public int Compare(uint x, uint y) => GetLineStart(x).CompareTo(GetLineStart(y));
            }

            // priorLineBreakLength is 1 (any single-char break) or 2 (\r\n only); the top bit stores
            // whether this was the 2-char \r\n case: (priorLineBreakLength - 1).
            internal static uint PackEntry(int lineStart, int priorLineBreakLength)
            {
                Debug.Assert(priorLineBreakLength is 1 or 2);
                return (uint)lineStart | ((uint)(priorLineBreakLength - 1) << LineBreakLengthShift);
            }

            private readonly SourceText _text;
            private readonly List<uint> _lineStarts;
            private int _lastLineNumber;

            public LineInfo(SourceText text, List<uint> lineStarts)
            {
                _text = text;
                _lineStarts = lineStarts;
            }

            public override int Count => _lineStarts.Count;

            public override TextLine this[int index]
            {
                get
                {
                    if (index < 0 || index >= _lineStarts.Count)
                    {
                        throw new ArgumentOutOfRangeException(nameof(index));
                    }

                    var start = GetLineStart(_lineStarts[index]);
                    if (index == _lineStarts.Count - 1)
                    {
                        return TextLine.FromSpanUnsafe(_text, TextSpan.FromBounds(start, _text.Length), lineBreakLength: 0);
                    }
                    else
                    {
                        var nextEntry = _lineStarts[index + 1];
                        var end = GetLineStart(nextEntry);
                        var lineBreakLen = (int)(nextEntry >>> LineBreakLengthShift) + 1; // reverse the bias-1 encoding
                        return TextLine.FromSpanUnsafe(_text, TextSpan.FromBounds(start, end), lineBreakLen);
                    }
                }
            }

            public override int IndexOf(int position)
            {
                if (position < 0 || position > _text.Length)
                {
                    throw new ArgumentOutOfRangeException(nameof(position));
                }

                int lineNumber;

                // it is common to ask about position on the same line
                // as before or on the next couple lines
                var lastLineNumber = _lastLineNumber;
                if (position >= GetLineStart(_lineStarts[lastLineNumber]))
                {
                    var limit = Math.Min(_lineStarts.Count, lastLineNumber + 4);
                    for (var i = lastLineNumber; i < limit; i++)
                    {
                        if (position < GetLineStart(_lineStarts[i]))
                        {
                            lineNumber = i - 1;
                            _lastLineNumber = lineNumber;
                            return lineNumber;
                        }
                    }
                }

                // Binary search to find the right line
                // if no lines start exactly at position, round to the left
                // EoF position will map to the last line.
                lineNumber = _lineStarts.BinarySearch((uint)position, LineStartComparer.Instance);
                if (lineNumber < 0)
                {
                    lineNumber = (~lineNumber) - 1;
                }

                _lastLineNumber = lineNumber;
                return lineNumber;
            }

            public override TextLine GetLineFromPosition(int position)
            {
                return this[IndexOf(position)];
            }
        }

        private void EnumerateChars(Action<int, char[], int> action)
        {
            var position = 0;
            var buffer = ArrayPool<char>.Shared.Rent(CharBufferSize);

            var length = this.Length;
            while (position < length)
            {
                var contentLength = Math.Min(length - position, buffer.Length);
                this.CopyTo(position, buffer, 0, contentLength);
                action(position, buffer, contentLength);
                position += contentLength;
            }

            // once more with zero length to signal the end
            action(position, buffer, 0);

            ArrayPool<char>.Shared.Return(buffer);
        }

        private List<uint> ParseLineStarts()
        {
            // Corner case check
            if (0 == this.Length)
            {
                return [0u];
            }

            // Initial line capacity estimated at 64 chars / line. This value was obtained by
            // looking at ratios in large files in the roslyn repo.
            var lineStarts = new List<uint>(Length / 64)
            {
                0u // there is always the first line; top bits are 0 (no prior line break)
            };

            var lastWasCR = false;

            // The following loop goes through every character in the text. It is highly
            // performance critical, and thus inlines knowledge about common line breaks
            // and non-line breaks.
            // Each entry encodes the start of the line in the low 31 bits and whether the
            // *prior* line's break was the 2-char \r\n pair in the top bit (see LineInfo).
            EnumerateChars((int position, char[] buffer, int length) =>
            {
                var index = 0;
                if (lastWasCR)
                {
                    var breakLen = 1;
                    if (length > 0 && buffer[0] == '\n')
                    {
                        index++;
                        breakLen = 2;
                    }

                    lineStarts.Add(LineInfo.PackEntry(position + index, breakLen));
                    lastWasCR = false;
                }

                while (index < length)
                {
                    var c = buffer[index];
                    index++;

                    // Common case - ASCII & not a line break
                    // if (c > '\r' && c <= 127)
                    // if (c >= ('\r'+1) && c <= 127)
                    const uint bias = '\r' + 1;
                    if (unchecked(c - bias) <= (127 - bias))
                    {
                        continue;
                    }

                    // Assumes that the only 2-char line break sequence is CR+LF
                    var lineBreakLen = 1;
                    if (c == '\r')
                    {
                        if (index < length && buffer[index] == '\n')
                        {
                            index++;
                            lineBreakLen = 2;
                        }
                        else if (index >= length)
                        {
                            lastWasCR = true;
                            continue;
                        }
                    }
                    else if (!TextUtilities.IsAnyLineBreakCharacter(c))
                    {
                        continue;
                    }

                    // next line starts at index; encode the prior line's break length in the top bit
                    lineStarts.Add(LineInfo.PackEntry(position + index, lineBreakLen));
                }
            });

            return lineStarts;
        }
    }
}
