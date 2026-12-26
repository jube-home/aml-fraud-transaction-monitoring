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

using System;
using System.Linq;
using System.Linq.Expressions;
using Jube.Data.Helpers.Exceptions;

namespace Jube.Data.Helpers
{
    public static class DynamicOrdering
    {
        public static IOrderedQueryable<T> OrderByField<T, TKey>(
            this IQueryable<T> query, Expression<Func<T, TKey>> keySelector, bool descending)
        {
            return descending ? query.OrderByDescending(keySelector) : query.OrderBy(keySelector);
        }

        public static bool IsDescending(string sortDirection)
        {
            if (string.IsNullOrEmpty(sortDirection) || sortDirection.Equals("desc", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (!sortDirection.Equals("asc", StringComparison.OrdinalIgnoreCase))
            {
                throw new SortNotRecognisedException("sortDirection", sortDirection, "it is 'asc' or 'desc'");
            }

            return false;
        }

        public static SortNotRecognisedException NotAColumn(string sortField)
        {
            return new SortNotRecognisedException("sortField", sortField, "it is a column the list sorts by");
        }
    }
}