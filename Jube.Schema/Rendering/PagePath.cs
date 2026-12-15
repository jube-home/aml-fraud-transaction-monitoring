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
using Jube.Schema.Rendering.Exceptions;

namespace Jube.Schema.Rendering
{
    public static class PagePath
    {
        public const string Root = "docs/Schema";

        public static string FileName(string relation)
        {
            var builder = new StringBuilder();

            foreach (var character in relation)
            {
                if (character is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '_')
                {
                    builder.Append(character);
                }
                else
                {
                    builder.Append("-u")
                        .Append(((int)character).ToString("x4", System.Globalization.CultureInfo.InvariantCulture))
                        .Append('-');
                }
            }

            if (builder.Length == 0)
            {
                throw new UnrenderableSchemaException("A relation has an empty name.");
            }

            var name = builder.ToString();

            return string.Equals(name, "index", StringComparison.OrdinalIgnoreCase) ? name + "-table" : name;
        }

        public static string Table(string directory, string relation)
        {
            return $"{Root}/{directory}/{FileName(relation)}.md";
        }

        public static string Area(string directory)
        {
            return $"{Root}/{directory}/index.md";
        }

        public static string Overview => $"{Root}/index.md";
    }
}