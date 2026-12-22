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
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Jube.Dto.Forms;
using LinqToDB.Mapping;

namespace Jube.Test.Convention
{
    public static class ConfigurableAreas
    {
        private static readonly Assembly dtoAssembly = typeof(FormEndpointAttribute).Assembly;
        private static readonly Assembly pocoAssembly = typeof(Data.Poco.AskJoobyAnalyticsInstance).Assembly;

        public static List<ConfigurableArea> All()
        {
            var pocos = pocoAssembly.GetTypes()
                .Where(w => w.Namespace == "Jube.Data.Poco")
                .ToDictionary(k => k.Name, v => v, StringComparer.OrdinalIgnoreCase);

            return
            [
                .. dtoAssembly.GetTypes()
                    .Concat(
                        typeof(global::Jube.Service.Repository.AskJoobyAnalyticsInstance.Models.
                            AskJoobyAnalyticsInstanceDto).Assembly.GetTypes())
                    .Where(w => w.IsClass && w.Name.EndsWith("Dto", StringComparison.Ordinal)
                                          && w.GetCustomAttribute<FormEndpointAttribute>() != null)
                    .Select(s =>
                    {
                        var name = s.Name[..^3];
                        pocos.TryGetValue(name, out var poco);
                        pocos.TryGetValue(name + "Version", out var version);
                        return new ConfigurableArea(name, s, poco, version);
                    })
                    .OrderBy(o => o.Name, StringComparer.Ordinal)
            ];
        }

        public static HashSet<string> ColumnNames(Type poco)
        {
            return poco.GetProperties()
                .Where(w => w.GetCustomAttribute<ColumnAttribute>() != null)
                .Select(s => s.Name)
                .ToHashSet(StringComparer.Ordinal);
        }

        public static bool DtoHasDescriptionFormField(Type dto)
        {
            return dto.GetProperty("Description")?.GetCustomAttribute<FormFieldAttribute>() != null;
        }

        public static IEnumerable<object[]> AreaNames()
        {
            return All().Select(s => new object[] { s.Name });
        }

        public static ConfigurableArea Find(string name)
        {
            return All().Single(w => w.Name == name);
        }
    }
}