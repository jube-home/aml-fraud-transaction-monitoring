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
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Dto.Forms;
using Jube.Service.Query.GridModel;
using Jube.Test.Security.PenTest;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Convention")]
    public sealed class GridSortParityConventionTests
    {
#pragma warning disable SYSLIB1045
        private static readonly Regex sortSwitch = new(@"sortField switch\s*\{(?<arms>.*?)\n\s*\};",
            RegexOptions.Compiled | RegexOptions.Singleline);

        private static readonly Regex armName = new(@"\x22(?<name>\w+)\x22\s*(=>|or\b)", RegexOptions.Compiled);
#pragma warning restore SYSLIB1045

        private static Dictionary<string, HashSet<string>> SortSwitches()
        {
            var root = PenTestPaths.RepositoryRoot;
            var switches = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

            foreach (var project in new[] { "Jube.Data", "Jube.Service" })
            {
                foreach (var file in Directory.EnumerateFiles(Path.Combine(root, project), "*.cs",
                             SearchOption.AllDirectories))
                {
                    var relative = Path.GetRelativePath(root, file);

                    if (relative.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
                    {
                        continue;
                    }

                    var match = sortSwitch.Match(File.ReadAllText(file));

                    if (!match.Success)
                    {
                        continue;
                    }

                    switches[Path.GetFileNameWithoutExtension(file)] = armName.Matches(match.Groups["arms"].Value)
                        .Select(arm => arm.Groups["name"].Value).ToHashSet(StringComparer.Ordinal);
                }
            }

            return switches;
        }

        private static HashSet<string>? SwitchOf(Dictionary<string, HashSet<string>> switches, string area)
        {
            return new[] { area + "Repository", "Get" + area + "ListQuery", area + "Service" }
                .Select(switches.GetValueOrDefault).FirstOrDefault(found => found != null);
        }

        [Fact]
        public void EveryColumnAGridOffersToSortByAndItsDefaultSortIsAColumnItsListSortsBy()
        {
            var registry = GridModelRegistry.Build(typeof(GridEndpointAttribute).Assembly);
            var switches = SortSwitches();
            var failures = new List<string>();

            switches.Should().NotBeEmpty();

            foreach (var area in registry.Areas.OrderBy(area => area, StringComparer.Ordinal))
            {
                registry.TryGet(area, out var model).Should().BeTrue();

                var sorts = SwitchOf(switches, area);

                if (sorts == null)
                {
                    failures.Add($"{area}: no sortField switch was found for the list");

                    continue;
                }

                failures.AddRange(model!.Columns.Where(column => column.Sortable && !sorts.Contains(column.Field))
                    .Select(column => $"{area}: the grid offers a sort by {column.Field} the list refuses"));

                if (model.SortField.Length > 0 && !sorts.Contains(model.SortField))
                {
                    failures.Add($"{area}: the default sort {model.SortField} is refused by the list");
                }
            }

            failures.Should().BeEmpty();
        }

        [Fact]
        public void AHiddenColumnIsNeverOfferedAsASort()
        {
            var registry = GridModelRegistry.Build(typeof(GridEndpointAttribute).Assembly);

            var offered = registry.Areas.SelectMany(area =>
            {
                registry.TryGet(area, out var model);

                return model!.Columns.Where(column => column is { Hidden: true, Sortable: true })
                    .Select(column => area + "." + column.Field);
            });

            offered.Should().BeEmpty();
        }
    }
}