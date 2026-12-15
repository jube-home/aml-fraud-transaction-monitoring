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

using Jube.Dictionary.Fuzzy;
using Jube.Dictionary.Fuzzy.Models;

namespace Jube.Dictionary.Extensions
{
    public static partial class Extensions
    {
        [Description(
            "True when: within the edit distance of an entry, counting a swap of adjacent letters as one edit.")]
        public static bool IsDamerauInList(this string? @this,
            [Description("The List token whose entries are compared.")]
            IEnumerable<string>? list,
            [Description("The most edits allowed, counting a swap of adjacent letters as one.")]
            int maxDistance)
        {
            return FuzzyListMatcher.Any(@this, list, FuzzyOptions.For(FuzzyAlgorithm.Damerau, maxDistance));
        }
    }
}