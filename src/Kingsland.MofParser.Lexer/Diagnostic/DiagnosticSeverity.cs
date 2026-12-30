// Resharper disable once CheckNamespace
#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace Kingsland.MofParser.Syntax
#pragma warning restore IDE0130 // Namespace does not match folder structure
{
    public enum DiagnosticSeverity
    {
        /// <summary>
        /// The text doesn't strictly conform to the MOF specification, but its meaning is clear.
        /// </summary>
        Warning,

        /// <summary>
        /// The text isn't valid.
        /// </summary>
        Error,
    }
}
