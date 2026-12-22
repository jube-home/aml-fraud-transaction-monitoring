// Adapted from Z.ExtensionMethods (https://github.com/zzzprojects/Z.ExtensionMethods), MIT License.
// See NOTICE.md for full attribution.

namespace Jube.Dictionary.Extensions
{
    public static partial class Extensions
    {
        [Description("Checks if the string contains any of the specified substrings.")]
        // ReSharper disable once ConvertToExtensionBlock
        public static bool ContainsAny(this string @this,
            [Description("The substrings to search for.")]
            params string[] values)
        {
            foreach (var value in values)
            {
                if (@this.IndexOf(value, StringComparison.Ordinal) != -1)
                {
                    return true;
                }
            }

            return false;
        }

        [Description("Checks if the string contains any substrings with comparison rules.")]
        // ReSharper disable once ConvertToExtensionBlock
        public static bool ContainsAny(this string @this,
            [Description("The type of comparison to use.")]
            StringComparison comparisonType,
            [Description("The substrings to search for.")]
            params string[] values)
        {
            foreach (var value in values)
            {
                if (@this.IndexOf(value, comparisonType) != -1)
                {
                    return true;
                }
            }

            return false;
        }
    }
}