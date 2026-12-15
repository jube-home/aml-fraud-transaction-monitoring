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
        [Description("True when: the share of an entry's words that are found, allowing typos and missing words.")]
        public static bool IsTokenSetInList(this string? @this,
            [Description("The List token whose entries are compared.")]
            IEnumerable<string>? list,
            [Description("The share of matching words from 0 to 1 that counts.")]
            double threshold)
        {
            return FuzzyListMatcher.Any(@this, list, FuzzyOptions.For(FuzzyAlgorithm.TokenSet, threshold));
        }
    }
}