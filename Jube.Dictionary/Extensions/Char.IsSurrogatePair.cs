// Adapted from Z.ExtensionMethods (https://github.com/zzzprojects/Z.ExtensionMethods), MIT License.
// See NOTICE.md for full attribution.

namespace Jube.Dictionary.Extensions
{
    using Boolean = bool;
    using Char = char;

    public static partial class Extensions
    {
        [Description("Checks if two characters form a surrogate pair.")]
        public static Boolean IsSurrogatePair(this Char highSurrogate,
            [Description("The character to evaluate as low surrogate.")]
            Char lowSurrogate)
        {
            return char.IsSurrogatePair(highSurrogate, lowSurrogate);
        }
    }
}