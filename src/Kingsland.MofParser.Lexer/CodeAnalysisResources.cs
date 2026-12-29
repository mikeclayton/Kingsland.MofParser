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

namespace Kingsland.MofParser
{
    /// <summary>
    /// The subset of Roslyn's CodeAnalysisResources.resx that's used by the code we've taken from it.
    /// </summary>
    /// <remarks>
    /// Roslyn generates this class from the .resx file so that the messages can be localized.  We don't need that, so
    /// they're just constants.
    /// </remarks>
    internal static class CodeAnalysisResources
    {
        internal const string StartMustNotBeNegative = "'start' must not be negative";

        internal const string EndMustNotBeLessThanStart = "'end' must not be less than 'start'. start='{0}' end='{1}'.";

        internal const string LineCannotBeGreaterThanEnd = "The requested line number {0} must be less than the number of lines {1}.";

        internal const string SpanDoesNotIncludeStartOfLine = "The span does not include the start of a line.";

        internal const string SpanDoesNotIncludeEndOfLine = "The span does not include the end of a line.";
    }
}
