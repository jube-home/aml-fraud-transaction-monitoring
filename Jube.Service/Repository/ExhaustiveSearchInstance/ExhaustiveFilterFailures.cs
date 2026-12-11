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

using FluentValidation.Results;

namespace Jube.Service.Repository.ExhaustiveSearchInstance
{
    public static class ExhaustiveFilterFailures
    {
        private const string Rules = "FilterJson";

        public static void Fold(ValidationResult results)
        {
            if (results.Errors.Any(e => e.PropertyName == Rules))
            {
                results.Errors.RemoveAll(e => e.ErrorCode is "FilterSqlNotEmpty" or "FilterTokensNotEmpty");
            }

            foreach (var failure in results.Errors.Where(e => e.PropertyName is "FilterSql" or "FilterTokens"))
            {
                failure.PropertyName = Rules;
            }

            var seen = new HashSet<(string, string)>();
            results.Errors.RemoveAll(e => !seen.Add((e.PropertyName, e.ErrorMessage)));
        }
    }
}
