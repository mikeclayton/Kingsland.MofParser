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

using Kingsland.MofParser.Text;

// Resharper disable once CheckNamespace
#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace Kingsland.MofParser.Syntax
#pragma warning restore IDE0130 // Namespace does not match folder structure
{
    // separate out text windowing implementation (keeps scanning & lexing functions from abusing details)
    internal class AbstractLexer
    {
        /// <summary>
        /// Not readonly.  This is a mutable struct that will be modified as we lex tokens.
        /// </summary>
        internal SlidingTextWindow TextWindow;

        private List<Diagnostic>? _errors;
        protected int LexemeStartPosition;

        protected AbstractLexer(SourceText text)
        {
            this.TextWindow = new SlidingTextWindow(text);
        }

        protected void Start()
        {
            LexemeStartPosition = this.TextWindow.Position;
            _errors = null;
        }

        protected bool HasErrors
        {
            get { return _errors != null; }
        }

        protected Diagnostic[]? GetErrors()
        {
            return _errors?.ToArray();
        }

        protected void AddError(int position, int width, ErrorCode code, params object[] args)
        {
            this.AddError(this.MakeError(position, width, code, args));
        }

        protected void AddError(ErrorCode code, params object[] args)
        {
            this.AddError(MakeError(code, args));
        }

        protected void AddError(Diagnostic? error)
        {
            if (error != null)
            {
                if (_errors == null)
                {
                    _errors = new List<Diagnostic>(8);
                }

                _errors.Add(error);
            }
        }

        // MOF: Roslyn stores the offset from the start of the lexeme so that it can move nodes around when the text is
        // edited.  We don't support that, so it's simpler to just store the absolute position.
        protected Diagnostic MakeError(int position, int width, ErrorCode code, params object[] args)
        {
            return new Diagnostic(code, new TextSpan(position, width), args);
        }

        // MOF: Roslyn uses a zero offset and width to mean "the whole lexeme".  Here it's the lexeme *so far*, so this
        // must not be called until the lexeme has been scanned.
        protected Diagnostic MakeError(ErrorCode code, params object[] args)
        {
            return MakeError(LexemeStartPosition, CurrentLexemeWidth, code, args);
        }

        protected string GetNonInternedLexemeText()
            => TextWindow.GetText(LexemeStartPosition, intern: false);

        protected string GetInternedLexemeText()
            => TextWindow.GetText(LexemeStartPosition, intern: true);

        protected int CurrentLexemeWidth
            => this.TextWindow.Position - LexemeStartPosition;
    }
}
