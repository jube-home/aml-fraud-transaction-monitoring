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
using System.Reflection;
using System.Threading;
using FluentAssertions;
using FluentMigrator;
using Jube.Schema.Fold;
using Jube.Schema.Recording;
using Jube.Schema.Recording.Models;
using Jube.Test.Schema.Fold.Synthetic;
using Xunit;

namespace Jube.Test.Schema.Fold
{
    [Trait("Category", "Unit")]
    public sealed class ExistenceOracleTests
    {
        private static IReadOnlyList<MigrationDescriptor> Descriptors()
        {
            return MigrationDiscovery.Discover(typeof(SyntheticGuardFirst).Assembly.GetTypes()
                .Where(t => t.Namespace == typeof(SyntheticGuardFirst).Namespace &&
                            t.GetCustomAttribute<MigrationAttribute>() != null));
        }

        [Fact]
        public void WithoutAnOracleAMigrationThatAsksWhetherATableExistsIsNotRecorded()
        {
            var recorded = new MigrationRecorder().Record(Descriptors(), CancellationToken.None);

            var second = recorded.Single(r => r.Version == 9100000000002);

            second.Status.Should().Be(RecordingStatus.None);
            second.Limitations.Should().ContainSingle().Which.Kind.Should().Be(RecordingLimitationKind.SchemaQuery);
        }

        [Fact]
        public void WithTheFoldAsOracleAGuardedCreateIsAnsweredFromTheStateEarlierMigrationsLeft()
        {
            var recorded =
                new MigrationRecorder().Record(Descriptors(), () => new SchemaFold(), CancellationToken.None);

            var second = recorded.Single(r => r.Version == 9100000000002);

            second.Status.Should().Be(RecordingStatus.Full);
            second.Statements.Should().BeEmpty("the table already exists, so the guarded create does not run");

            var third = recorded.Single(r => r.Version == 9100000000003);

            third.Status.Should().Be(RecordingStatus.Full);
        }

        [Fact]
        public void EveryKindOfQuestionIsAnsweredTruthfullyFromTheFoldedState()
        {
            var recorded =
                new MigrationRecorder().Record(Descriptors(), () => new SchemaFold(), CancellationToken.None);

            var description = SchemaFolding.Fold(recorded, CancellationToken.None);

            description.Relations.Select(r => r.Name).Should().BeEquivalentTo("GuardedTable", "CreatedBecauseAbsent",
                "CreatedBecauseColumnExists", "CreatedBecauseIndexExists", "CreatedBecauseConstraintExists");

            description.Unhandled.Should().BeEmpty();
        }

        [Fact]
        public void ARecordingWithTheOracleIsStableBetweenRuns()
        {
            var first = new MigrationRecorder().Record(Descriptors(), () => new SchemaFold(), CancellationToken.None);
            var second = new MigrationRecorder().Record(Descriptors(), () => new SchemaFold(), CancellationToken.None);

            first.SelectMany(m => m.Statements.Select(s => s.Text)).Should()
                .Equal(second.SelectMany(m => m.Statements.Select(s => s.Text)));
        }
    }
}