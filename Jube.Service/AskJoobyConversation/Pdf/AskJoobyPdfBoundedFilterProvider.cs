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

using UglyToad.PdfPig.Filters;
using UglyToad.PdfPig.Tokens;

namespace Jube.Service.AskJoobyConversation.Pdf
{
    public sealed class AskJoobyPdfBoundedFilterProvider(AskJoobyPdfDecodeBudget budget) : IFilterProvider
    {
        private const int MaxFiltersPerStream = 4;

        private readonly IFilterProvider inner = DefaultFilterProvider.Instance;

        public IReadOnlyList<IFilter> GetFilters(DictionaryToken dictionary)
        {
            return Bound(inner.GetFilters(dictionary));
        }

        public IReadOnlyList<IFilter> GetNamedFilters(IReadOnlyList<NameToken> names)
        {
            return Bound(inner.GetNamedFilters(names));
        }

        public IReadOnlyList<IFilter> GetAllFilters()
        {
            return Bound(inner.GetAllFilters());
        }

        private IReadOnlyList<IFilter> Bound(IReadOnlyList<IFilter> filters)
        {
            if (filters.Count <= MaxFiltersPerStream || filters.Count == inner.GetAllFilters().Count)
            {
                return [.. filters.Select(filter => new AskJoobyPdfBoundedFilter(filter, budget))];
            }

            budget.Refuse();

            throw new InvalidOperationException("The PDF stream has too many filters.");
        }
    }
}
