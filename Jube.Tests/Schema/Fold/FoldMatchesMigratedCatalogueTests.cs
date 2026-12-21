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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Schema.Fold.Comparison.Models;
using Jube.Test.Schema.Guard;
using Jube.Test.Schema.Fold.Live.Models;
using Jube.Test.Schema.Recording;
using Xunit;
using Xunit.Abstractions;

namespace Jube.Test.Schema.Fold
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class FoldMatchesMigratedCatalogueTests(SchemaRecordingFixture fx, ITestOutputHelper output)
        : IClassFixture<SchemaRecordingFixture>
    {
        private static readonly Dictionary<DifferenceCause, int> expected = new()
        {
            { DifferenceCause.MigrationRunnerObject, 1 },
            { DifferenceCause.DatabaseBuiltIn, 1 }
        };

        private async
            Task<(IReadOnlyList<(SchemaDifference Difference, DifferenceCause Cause)> Classified, IReadOnlyList<long>
                Applied, Jube.Schema.Fold.Models.SchemaDescription Folded)> CompareAsync()
        {
            var run = await SchemaGuard.RunAsync(fx.Oracled, true, null, CancellationToken.None);

            return (run.Classified, run.Applied, run.Folded);
        }

        [Fact]
        public async Task
            EveryDifferenceBetweenTheFoldAndTheLiveCatalogueIsExplainedByACauseAndTheExpectedSetIsPinnedAsync()
        {
            var (classified, applied, _) = await CompareAsync();

            var differences = classified.Select(c => c.Difference).ToList();

            var treeVersions = fx.Oracled.Select(m => m.Version).ToHashSet();
            var report = new List<string>
            {
                $"migrations in tree {treeVersions.Count}, applied in database {applied.Count}, unapplied {treeVersions.Count(v => !applied.Contains(v))}, applied but not in tree {applied.Count(v => !treeVersions.Contains(v))}",
                $"differences {differences.Count}"
            };

            foreach (var group in classified.GroupBy(c => c.Cause).OrderBy(g => g.Key))
            {
                report.Add($"{group.Key}: {group.Count()}");

                report.AddRange(group.GroupBy(c => c.Difference.Facet).OrderBy(g => g.Key)
                    .Select(facet => $"    {facet.Key}: {facet.Count()}"));
            }

            report.AddRange(classified
                .Where(c => c.Cause is DifferenceCause.Unexplained or DifferenceCause.StaleDatabase)
                .Select(item =>
                    $"{item.Cause} {item.Difference.Key} fold={Short(item.Difference.Expected)} live={Short(item.Difference.Actual)}"));

            output.WriteLine(string.Join("\n", report));

            var path = Environment.GetEnvironmentVariable("JubeSchemaFoldReport");

            if (!string.IsNullOrEmpty(path))
            {
                await File.WriteAllLinesAsync(path, report);
            }

            classified.Where(c => c.Cause == DifferenceCause.Unexplained).Select(c => c.Difference.Key).Should()
                .BeEmpty(
                    "a difference no cause explains is a bug in the fold: fix the fold, do not weaken the comparison");

            classified.Where(c => c.Cause == DifferenceCause.StaleDatabase).Select(c => c.Difference.Key).Should()
                .BeSubsetOf(SchemaGuard.KnownStale);

            classified.Where(c => c.Cause == DifferenceCause.DatePartitionChild).Should().OnlyContain(c =>
                    c.Difference.Facet == DifferenceFacet.Relation && c.Difference.Actual == "Partition",
                "the only schema the DO blocks leave out is the monthly partition children of a date-partitioned parent");

            classified.Select(c => c.Cause).Distinct().Should().BeSubsetOf(
            [
                DifferenceCause.DatePartitionChild, DifferenceCause.MigrationRunnerObject,
                DifferenceCause.DatabaseBuiltIn, DifferenceCause.StaleDatabase
            ]);

            foreach (var (cause, count) in expected)
            {
                classified.Count(c => c.Cause == cause).Should().Be(count,
                    $"the expected {cause} differences are pinned so the DO block slices can drive them to zero deliberately");
            }
        }

        [Fact]
        public async Task
            EveryRelationTheFoldDescribesIsOneOfTheseAndNothingTheDatabaseHasIsMissingFromTheFoldWithoutACauseAsync()
        {
            var (classified, _, _) = await CompareAsync();

            classified.Where(c =>
                    c.Difference.Facet == DifferenceFacet.Relation && c.Cause == DifferenceCause.Unexplained)
                .Should().BeEmpty();
        }

        private static string Short(string text)
        {
            return text.Length <= 160 ? text : text[..160] + "...";
        }
    }
}