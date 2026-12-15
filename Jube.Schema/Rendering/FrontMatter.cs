/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Text;
using System.Text.RegularExpressions;

namespace Jube.Schema.Rendering
{
    public static class FrontMatter
    {
        public const string OwnershipKey = "generated";
        public const string OwnershipValue = "schema-constitution";
        public const string OverviewTitle = "Database Schema";
        public const int OverviewNavOrder = 11;

        private static readonly Regex plain = new("^[A-Za-z][A-Za-z0-9_ ]*$", RegexOptions.Compiled,
            TimeSpan.FromSeconds(1));

        private static readonly HashSet<string> reserved = new(StringComparer.OrdinalIgnoreCase)
            { "true", "false", "yes", "no", "on", "off", "null", "y", "n" };

        public static string Scalar(string value)
        {
            return plain.IsMatch(value) && !reserved.Contains(value) && !value.EndsWith(' ')
                ? value
                : "\"" + value.Replace("\\", "\\\\", StringComparison.Ordinal)
                    .Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";
        }

        public static string Build(string title, string? parent, string? grandParent, int? navOrder, bool hasChildren)
        {
            var builder = new StringBuilder();

            builder.Append("---\nlayout: default\ntitle: ").Append(Scalar(title)).Append('\n');

            if (navOrder != null)
            {
                builder.Append("nav_order: ").Append(navOrder.Value).Append('\n');
            }

            if (hasChildren)
            {
                builder.Append("has_children: true\n");
            }

            if (parent != null)
            {
                builder.Append("parent: ").Append(Scalar(parent)).Append('\n');
            }

            if (grandParent != null)
            {
                builder.Append("grand_parent: ").Append(Scalar(grandParent)).Append('\n');
            }

            builder.Append(OwnershipKey).Append(": ").Append(OwnershipValue).Append("\n---\n");

            return builder.ToString();
        }

        public static bool IsOwned(string content)
        {
            if (!content.StartsWith("---\n", StringComparison.Ordinal))
            {
                return false;
            }

            var end = content.IndexOf("\n---", 4, StringComparison.Ordinal);

            return end >= 0 && content[..end].Split('\n').Contains($"{OwnershipKey}: {OwnershipValue}");
        }
    }
}