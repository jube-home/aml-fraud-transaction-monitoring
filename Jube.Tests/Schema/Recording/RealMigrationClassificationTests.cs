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
using System.Linq;
using FluentAssertions;
using FluentMigrator;
using Jube.Schema.Recording.Models;
using Xunit;

namespace Jube.Test.Schema.Recording
{
    [Trait("Category", "Unit")]
    [Collection("SchemaRecording")]
    public sealed class RealMigrationClassificationTests(SchemaRecordingFixture fx)
    {
        private sealed record Expected(long Version, RecordingStatus Status, RecordingLimitationKind Limitation);

        private static readonly Expected[] notFullyRecordable =
        [
            new(20250405191701, RecordingStatus.None, RecordingLimitationKind.DataOnly),
            new(20260706133100, RecordingStatus.None, RecordingLimitationKind.DataOnly),
            new(20260917140000, RecordingStatus.Partial, RecordingLimitationKind.WithConnectionDelegate),
            new(20260921130000, RecordingStatus.Partial, RecordingLimitationKind.WithConnectionDelegate),
            new(20260928065900, RecordingStatus.None, RecordingLimitationKind.SchemaQuery),
            new(2026120212000000, RecordingStatus.Partial, RecordingLimitationKind.WithConnectionDelegate),
            new(2026120212000050, RecordingStatus.None, RecordingLimitationKind.WithConnectionDelegate),
            new(2026120212000100, RecordingStatus.Partial, RecordingLimitationKind.WithConnectionDelegate),
            new(2026120212000200, RecordingStatus.Partial, RecordingLimitationKind.WithConnectionDelegate),
            new(2026120212000300, RecordingStatus.Partial, RecordingLimitationKind.WithConnectionDelegate)
        ];

        private static readonly Dictionary<long, string> connectionDelegateEffects = new()
        {
            {
                20260917140000,
                "Reads orphan counts to refuse the foreign keys that follow; writes nothing; the foreign keys are recorded."
            },
            {
                20260921130000,
                "Rewrites the rows of two tables from arithmetic to coder form; data only; the column drops that follow are recorded."
            },
            {
                2026120212000000,
                "Names the model source of existing Case Workflow XPath rows from their free text path; data only."
            },
            {
                2026120212000050,
                "Stores the names that rule code and the response use as tokens, and the fields that name them, rewriting rows through TokenName.Escape and giving a name whose token another holds a duplicate suffix; renames the seeded gateway rule of the example model; data only, no schema change."
            },
            {
                2026120212000100,
                "Runs one large seed INSERT script without a command timeout, writes the seeded users with password hashes nobody knows and names the model source of seeded Case Workflow XPath rows; data only."
            },
            {
                2026120212000200,
                "ArchiveKeyUpgradeRunner: its schema DDL is recorded from the worker statement lists the runner also executes; the row rewrites, the duplicate clean-up and the expression indexes dropped from Archive depend on the data and are not recorded."
            },
            {
                2026120212000300,
                "Rebuilds an index an interrupted concurrent build left invalid; every index it can rebuild is recorded from the statements that follow."
            }
        };

        [Fact]
        public void TheMigrationsThatCannotBeRecordedInFullAreExactlyTheKnownList()
        {
            var actual = fx.First.Where(m => m.Status != RecordingStatus.Full)
                .Select(m => (m.Version, m.Status, Limitation: m.Limitations.Select(l => l.Kind).Distinct().Single()))
                .ToList();

            actual.Should().Equal(notFullyRecordable.Select(e => (e.Version, e.Status, e.Limitation)),
                "a migration that cannot be recorded faithfully must be reported with its reason: classify it here");
        }

        [Fact]
        public void EveryMigrationThatRunsAConnectionDelegateIsDescribedWithItsSchemaEffect()
        {
            var actual = fx.First.Where(m => m.Limitations.Any(l => l.Kind == RecordingLimitationKind.WithConnectionDelegate))
                .Select(m => m.Version).ToList();

            actual.Should().BeEquivalentTo(connectionDelegateEffects.Keys);
        }

        [Fact]
        public void TheRecordedPartsOfAPartiallyRecordedMigrationAreKeptAndNeverEmpty()
        {
            fx.First.Where(m => m.Status == RecordingStatus.Partial).Should()
                .OnlyContain(m => m.Statements.Count > 0);

            fx.First.Where(m => m.Status == RecordingStatus.None).Should()
                .OnlyContain(m => m.Statements.Count == 0);
        }

        [Fact]
        public void ADataOnlyMigrationIsNeverInstantiatedAndRecordsNothing()
        {
            var dataOnly = fx.First.Single(m => m.Version == 20250405191701);

            dataOnly.Statements.Should().BeEmpty();
            dataOnly.Limitations.Should().ContainSingle().Which.Kind.Should().Be(RecordingLimitationKind.DataOnly);
            dataOnly.Observations.Should().BeEmpty();
        }

        [Fact]
        public void EveryMigrationDeclaredWithoutATransactionIsObserved()
        {
            var declared = fx.First.Where(m => m.TransactionBehavior == TransactionBehavior.None)
                .Select(m => m.Version);

            var observed = fx.First
                .Where(m => m.Observations.Any(o => o.Kind == RecordingObservationKind.RunsOutsideTransaction))
                .Select(m => m.Version);

            observed.Should().Equal(declared);
        }

        [Fact]
        public void EveryMigrationThatTakesTheCacheServiceIsObserved()
        {
            var expected = fx.Assembly.GetTypes()
                .Where(t => t.GetCustomAttributes(typeof(MigrationAttribute), false).Length > 0 &&
                            t.GetConstructors().Any(c => c.GetParameters().Any(p => p.ParameterType.Name == "CacheService")))
                .Select(t => ((MigrationAttribute)t.GetCustomAttributes(typeof(MigrationAttribute), false)[0]).Version)
                .Where(v => !Jube.Schema.Recording.DataOnlyMigrations.Versions.Contains(v))
                .OrderBy(v => v).ToList();

            var observed = fx.First
                .Where(m => m.Observations.Any(o => o.Kind == RecordingObservationKind.UsesCacheService))
                .Select(m => m.Version).ToList();

            observed.Should().Equal(expected);
            observed.Should().NotBeEmpty();
        }

        [Fact]
        public void TheRecordedCountsAreEveryMigrationAndAreBrokenDownByStatus()
        {
            fx.Report.Migrations.Should().Be(fx.First.Count);
            fx.Report.MigrationsByStatus.Values.Sum().Should().Be(fx.First.Count);
            fx.Report.NotFullyRecorded.Should().HaveCount(notFullyRecordable.Length);
        }
    }
}
