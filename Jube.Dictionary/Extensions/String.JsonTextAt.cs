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

using System.Text.Json;
using System.Text.Json.Nodes;

namespace Jube.Dictionary.Extensions
{
    public static partial class Extensions
    {
        [Description(
            "The value at a path such as $.a.b[0] as text: strings unquoted, anything else as JSON; empty when missing.")]
        public static string JsonTextAt(this string? @this, [Description("The path, for example $.a.b.")] string? path)
        {
            var node = StructuredDataSupport.Navigate(StructuredDataSupport.Parse(@this), path);

            return node switch
            {
                null => "",
                JsonValue value when value.GetValueKind() == JsonValueKind.String => value.GetValue<string>(),
                _ => node.ToJsonString()
            };
        }
    }
}