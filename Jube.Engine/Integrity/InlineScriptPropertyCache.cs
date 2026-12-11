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

namespace Jube.Engine.Integrity
{
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using Data.Helpers;
    using Data.Helpers.Models;

    public static class InlineScriptPropertyCache
    {
        private const int Capacity = 1024;

        private static readonly ConcurrentDictionary<(bool CSharp, string Code), Dictionary<string, SyntaxTreeProperty>>
            parsed = new();

        public static Dictionary<string, SyntaxTreeProperty> PublicProperties(string code, bool cSharp)
        {
            if (parsed.TryGetValue((cSharp, code), out var cached))
            {
                return cached;
            }

            if (parsed.Count >= Capacity)
            {
                parsed.Clear();
            }

            return parsed.GetOrAdd((cSharp, code), SyntaxTreeHelpers.GetPublicProperties(code, cSharp));
        }
    }
}
