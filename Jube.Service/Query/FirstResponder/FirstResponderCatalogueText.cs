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

using Jube.Resources;
using Jube.Service.Query.FirstResponder.Models;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Query.FirstResponder
{
    public static class FirstResponderCatalogueText
    {
        public static string Title(IStringLocalizer catalogue, FirstResponderCheck check)
        {
            return Localised(catalogue, FirstResponderCatalogueResources.TitleKey(check.Key), check.Title);
        }

        public static string Meaning(IStringLocalizer catalogue, FirstResponderCheck check)
        {
            return Localised(catalogue, FirstResponderCatalogueResources.MeaningKey(check.Key), check.Meaning);
        }

        private static string Localised(IStringLocalizer catalogue, string key, string fallback)
        {
            var found = catalogue[key];

            return found.ResourceNotFound || string.IsNullOrWhiteSpace(found.Value) ? fallback : found.Value;
        }
    }
}
