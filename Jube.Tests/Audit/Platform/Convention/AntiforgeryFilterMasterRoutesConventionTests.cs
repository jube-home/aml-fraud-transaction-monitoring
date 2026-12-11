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


using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Jube.Test.Migrations;
using Xunit;

namespace Jube.Test.Audit.Platform.Convention
{
    [Trait("Category", "Unit")]
    public sealed class AntiforgeryFilterMasterRoutesConventionTests
    {
        private const string Filter = ".ValidateAntiforgeryForCookieSessions()";

        private static readonly Dictionary<string, int> masterCounts = new()
        {
            ["AskJoobyFileEndpoints"] = 1,
            ["EntityAnalysisModelDictionaryKvpEndpoints"] = 1,
            ["EntityAnalysisModelListValueEndpoints"] = 1,
            ["ExhaustiveInstanceDatasetEndpoints"] = 1,
            ["InvokeEndpoints"] = 1,
            ["CaseFileEndpoints"] = 2,
            ["PreservationEndpoints"] = 1,
            ["SanctionEntrySourceEndpoints"] = 1
        };

        [Fact]
        public void EveryEndpointFileThatCarriedTheAntiforgeryFilterOnMasterStillCarriesAtLeastAsMany()
        {
            var directory = Path.Combine(SqlScriptSteps.SolutionDirectory(), "Jube.App", "Endpoints");
            var files = Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories).ToList();
            var below = new List<string>();

            foreach (var (name, expected) in masterCounts)
            {
                var path = files.SingleOrDefault(f => Path.GetFileNameWithoutExtension(f) == name);
                var actual = path == null ? 0 : CountOf(File.ReadAllText(path));

                if (actual < expected)
                {
                    below.Add($"{name}: master {expected}, now {actual}");
                }
            }

            below.Should().BeEmpty(string.Join("; ", below));
        }

        private static int CountOf(string source)
        {
            var count = 0;
            var index = source.IndexOf(Filter, System.StringComparison.Ordinal);

            while (index >= 0)
            {
                count++;
                index = source.IndexOf(Filter, index + Filter.Length, System.StringComparison.Ordinal);
            }

            return count;
        }
    }
}
