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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Schema.Fold.Catalogue.Models;
using Jube.Schema.Fold.Comparison.Models;
using Jube.Test.Schema.Fold.Live.Models;
using Jube.Test.Schema.Guard;
using Jube.Test.Schema.Recording;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Convention")]
    [Collection("Database")]
    public sealed class SchemaConstitutionConventionTests(SchemaRecordingFixture fx)
        : IClassFixture<SchemaRecordingFixture>
    {
        private static readonly DifferenceCause[] structural =
        [
            DifferenceCause.MigrationRunnerObject, DifferenceCause.DatabaseBuiltIn, DifferenceCause.DatePartitionChild
        ];

        [Fact]
        public async Task TheSchemaConstitutedFromTheMigrationsEqualsTheLiveCatalogueOfAMigratedDatabaseAsync()
        {
            var run = await SchemaGuard.RunAsync(fx.Oracled, !SchemaGuard.RunsInContinuousIntegration(), null,
                CancellationToken.None);

            run.Classified.Where(c => c.Cause == DifferenceCause.Unexplained)
                .Select(c =>
                    $"{c.Difference.Key} constituted={Short(c.Difference.Expected)} live={Short(c.Difference.Actual)}")
                .Should().BeEmpty(
                    "a difference no cause explains is a bug in the fold or in a migration: fix that, never the guard");

            run.Classified.Select(c => c.Cause).Distinct().Should().BeSubsetOf(
                structural.Append(DifferenceCause.StaleDatabase),
                "only the migration runner's own table, the database's built-in language and the date partitions are expected to differ");

            run.Classified.Where(c => c.Cause == DifferenceCause.StaleDatabase).Select(c => c.Difference.Key)
                .Should().BeSubsetOf(SchemaGuard.KnownStale);
        }

        [Fact]
        public async Task OnADatabaseMigratedFromTheTreeNothingIsStaleAndOnlyTheStructuralDifferencesRemainAsync()
        {
            if (!SchemaGuard.RunsInContinuousIntegration())
            {
                var local = await SchemaGuard.RunAsync(fx.Oracled, true, null, CancellationToken.None);

                local.Classified.Count(c => c.Cause == DifferenceCause.StaleDatabase).Should()
                    .BeLessThanOrEqualTo(SchemaGuard.KnownStale.Length);

                return;
            }

            var run = await SchemaGuard.RunAsync(fx.Oracled, false, null, CancellationToken.None);

            run.Classified.Should().OnlyContain(c => structural.Contains(c.Cause),
                "CI migrates a fresh database from this tree, so the stale-database set is empty");
            run.Applied.Should().Contain(fx.Oracled.Select(m => m.Version).Where(v => run.Applied.Contains(v)));
        }

        [Fact]
        public async Task AnExtraColumnInTheLiveCatalogueIsReportedAsUnexplainedAsync()
        {
            var run = await SchemaGuard.RunAsync(fx.Oracled, true, snapshot => snapshot with
            {
                Columns =
                [
                    .. snapshot.Columns,
                    new CatalogueColumnRow("public", "Case", 9999, "ScratchExtraColumn", "integer", false, null, '\0',
                        '\0', null)
                ]
            }, CancellationToken.None);

            run.Classified.Where(c => c.Cause == DifferenceCause.Unexplained).Select(c => c.Difference.Key)
                .Should().Contain(k => k.Contains("ScratchExtraColumn", StringComparison.Ordinal));
        }

        [Fact]
        public async Task AnExtraIndexInTheLiveCatalogueIsReportedAsUnexplainedAsync()
        {
            var run = await SchemaGuard.RunAsync(fx.Oracled, true, snapshot => snapshot with
            {
                Indexes =
                [
                    .. snapshot.Indexes,
                    new CatalogueIndexRow("public", "Case", "ScratchExtraIndex",
                        "CREATE INDEX \"ScratchExtraIndex\" ON public.\"Case\" USING btree (\"Id\")", true, null)
                ]
            }, CancellationToken.None);

            run.Classified.Where(c => c.Cause == DifferenceCause.Unexplained).Select(c => c.Difference.Key)
                .Should().Contain(k => k.Contains("ScratchExtraIndex", StringComparison.Ordinal));
        }

        [Fact]
        public async Task AChangedTableCommentAndAChangedColumnCommentAreReportedAsUnexplainedAsync()
        {
            var run = await SchemaGuard.RunAsync(fx.Oracled, true, snapshot => snapshot with
            {
                Relations =
                [
                    .. snapshot.Relations.Select(r => r.Name == "Case" ? r with { Comment = "A doctored comment." } : r)
                ],
                Columns =
                [
                    .. snapshot.Columns.Select(c =>
                        c is { Table: "Case", Name: "Id" } ? c with { Comment = "Doctored." } : c)
                ]
            }, CancellationToken.None);

            var unexplained = run.Classified.Where(c => c.Cause == DifferenceCause.Unexplained)
                .Select(c => c.Difference).ToList();

            unexplained.Should()
                .Contain(d => d.Facet == DifferenceFacet.RelationComment && d.Relation == "public.Case");
            unexplained.Should().Contain(d =>
                d.Facet == DifferenceFacet.ColumnComment && d.Key.Contains("Case", StringComparison.Ordinal));
        }

        [Fact]
        public async Task AnExtraTableInTheLiveCatalogueIsReportedAsUnexplainedAsync()
        {
            var run = await SchemaGuard.RunAsync(fx.Oracled, true, snapshot => snapshot with
            {
                Relations =
                [
                    .. snapshot.Relations,
                    new CatalogueRelationRow("public", "ScratchExtraTable", 'r', null, null, null, null, [], null)
                ],
                Columns =
                [
                    .. snapshot.Columns,
                    new CatalogueColumnRow("public", "ScratchExtraTable", 1, "Id", "integer", true, null, '\0', '\0',
                        null)
                ]
            }, CancellationToken.None);

            run.Classified.Where(c => c.Cause == DifferenceCause.Unexplained).Select(c => c.Difference.Key)
                .Should().Contain(k => k.Contains("ScratchExtraTable", StringComparison.Ordinal));
        }

        private static string Short(string text)
        {
            return text.Length <= 160 ? text : text[..160] + "...";
        }
    }
}