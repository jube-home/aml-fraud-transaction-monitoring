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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Infrastructure;
using StackExchange.Redis;
using Xunit;

namespace Jube.Test.CommandLine
{
    [Trait("Category", "Service")]
    [Collection("RespMigration")]
    public sealed class RespMigrationVerifyTests
    {
        private static readonly TimeSpan ttl = TimeSpan.FromMinutes(30);

        private static async Task SeedAndCopyAsync(RespMigrationScope scope)
        {
            await scope.Source.StringSetAsync(scope.Key("s1"), "one", ttl);
            await scope.Source.StringSetAsync(scope.Key("s2"), "two");
            await scope.Source.HashSetAsync(scope.Key("h1"), [new HashEntry("a", "1"), new HashEntry("b", "2")]);
            await scope.Source.SetAddAsync(scope.Key("t1"), ["x", "y", "z"]);
            await scope.Source.SortedSetAddAsync(scope.Key("z1"),
                [new SortedSetEntry("m", 1.5), new SortedSetEntry("n", 2.5)]);
            await scope.Source.KeyExpireAsync(scope.Key("z1"), ttl);
            await scope.Source.ListRightPushAsync(scope.Key("l1"), ["1", "2", "3", "4"]);

            var exit = await scope.CopyWithoutVerifyAsync();

            exit.Should().Be(0, scope.Output.ToString());

            scope.Output.GetStringBuilder().Clear();
        }

        private static async Task<(int Exit, string Output)> VerifyAsync(RespMigrationScope scope,
            Action<CLI.RespMigration.Models.RespMigrationOptions>? configure = null)
        {
            scope.Output.GetStringBuilder().Clear();

            var exit = await scope.VerifyAsync(configure);

            return (exit, scope.Output.ToString());
        }

        private static string Digest(string output, string side)
        {
            var match = Regex.Match(output, side + @" keyspace digest: ([0-9a-f]{64})");

            match.Success.Should().BeTrue(output);

            return match.Groups[1].Value;
        }

        private static async Task<List<string>> SnapshotAsync(RespMigrationScope scope, IDatabase database)
        {
            var snapshot = new List<string>();

            foreach (var key in await scope.OwnKeysAsync(database))
            {
                var timeToLive = await database.KeyTimeToLiveAsync(key);
                // codeql[cs/useless-tostring-call]
                snapshot.Add(key.ToString() + " " + (timeToLive.HasValue ? "ttl" : "persistent") + " "
                             + await RespMigrationScope.DescribeAsync(database, key));
            }

            return [.. snapshot.OrderBy(o => o, StringComparer.Ordinal)];
        }

        [RespTargetFact]
        public async Task AFaithfulCopyPassesAndPrintsEqualKeyspaceDigestsAndCountsByTypeAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            await SeedAndCopyAsync(scope);

            var (exit, output) = await VerifyAsync(scope);

            exit.Should().Be(0, output);
            output.Should().Contain("RESP VERIFY PASS");
            output.Should().Contain("Source keys: 6 (Hash 1, List 1, Set 1, SortedSet 1, String 2)");
            output.Should().Contain("Target keys: 6 (Hash 1, List 1, Set 1, SortedSet 1, String 2)");
            output.Should().Contain("Matched exactly: 6");

            Digest(output, "Source").Should().Be(Digest(output, "Target"));
        }

        [RespTargetFact]
        public async Task TheKeyspaceDigestIsTheSameOnEveryRunAndDiffersWhenContentDiffersAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            await SeedAndCopyAsync(scope);

            var first = await VerifyAsync(scope);
            var second = await VerifyAsync(scope);

            Digest(second.Output, "Source").Should().Be(Digest(first.Output, "Source"));
            Digest(second.Output, "Target").Should().Be(Digest(first.Output, "Target"));

            await scope.Target.StringSetAsync(scope.Key("s2"), "changed");

            var third = await VerifyAsync(scope);

            third.Exit.Should().NotBe(0);
            Digest(third.Output, "Source").Should().Be(Digest(first.Output, "Source"));
            Digest(third.Output, "Target").Should().NotBe(Digest(first.Output, "Target"));
        }

        [RespTargetFact]
        public async Task VerifyOnlyReadsAndLeavesBothSidesExactlyAsTheyWereAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            await SeedAndCopyAsync(scope);
            await scope.Target.StringSetAsync(scope.Key("extra"), "extra");
            await scope.Target.StringSetAsync(scope.Key("s2"), "changed");

            var sourceBefore = await SnapshotAsync(scope, scope.Source);
            var targetBefore = await SnapshotAsync(scope, scope.Target);

            var (exit, _) = await VerifyAsync(scope);

            exit.Should().NotBe(0);

            (await SnapshotAsync(scope, scope.Source)).Should().Equal(sourceBefore);
            (await SnapshotAsync(scope, scope.Target)).Should().Equal(targetBefore);
        }

        [RespTargetFact]
        public async Task AKeyMissingFromTheTargetIsReportedByNameAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            await SeedAndCopyAsync(scope);
            await scope.Target.KeyDeleteAsync(scope.Key("h1"));

            var (exit, output) = await VerifyAsync(scope);

            exit.Should().NotBe(0);
            output.Should().Contain("Missing from the target: 1");
            output.Should().Contain("Missing: " + scope.Key("h1"));
            output.Should().Contain("RESP VERIFY FAIL");
        }

        [RespTargetFact]
        public async Task AKeyOnlyOnTheTargetIsReportedByNameAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            await SeedAndCopyAsync(scope);
            await scope.Target.ListRightPushAsync(scope.Key("stray"), ["a"]);

            var (exit, output) = await VerifyAsync(scope);

            exit.Should().NotBe(0);
            output.Should().Contain("Only on the target: 1");
            output.Should().Contain("Extra: " + scope.Key("stray"));
            output.Should().Contain("Target keys: 7");
        }

        [RespTargetFact]
        public async Task AChangedValueInAStringAHashAndASetIsEachReportedAsDifferentContentAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            await SeedAndCopyAsync(scope);
            await scope.Target.StringSetAsync(scope.Key("s2"), "twp");
            await scope.Target.HashSetAsync(scope.Key("h1"), "b", "3");
            await scope.Target.SetRemoveAsync(scope.Key("t1"), "z");
            await scope.Target.SetAddAsync(scope.Key("t1"), "w");

            var (exit, output) = await VerifyAsync(scope);

            exit.Should().NotBe(0);
            output.Should().Contain("Different content: 3");
            output.Should().Contain("Content: " + scope.Key("s2"));
            output.Should().Contain("Content: " + scope.Key("h1"));
            output.Should().Contain("Content: " + scope.Key("t1"));
        }

        [RespTargetFact]
        public async Task AScoreThatDiffersByOneBitIsReportedAsDifferentContentAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            await SeedAndCopyAsync(scope);

            var next = BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(1.5) + 1);
            await scope.Target.SortedSetAddAsync(scope.Key("z1"), "m", next);

            var (exit, output) = await VerifyAsync(scope);

            exit.Should().NotBe(0);
            output.Should().Contain("Content: " + scope.Key("z1"));
        }

        [RespTargetFact]
        public async Task AReorderedListWithTheSameElementsIsReportedAsDifferentContentAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            await SeedAndCopyAsync(scope);
            await scope.Target.ListSetByIndexAsync(scope.Key("l1"), 0, "2");
            await scope.Target.ListSetByIndexAsync(scope.Key("l1"), 1, "1");

            var (exit, output) = await VerifyAsync(scope);

            exit.Should().NotBe(0);
            output.Should().Contain("Content: " + scope.Key("l1"));
        }

        [RespTargetFact]
        public async Task AKeyOfAnotherTypeOnTheTargetIsReportedAsDifferentTypeAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            await SeedAndCopyAsync(scope);
            await scope.Target.KeyDeleteAsync(scope.Key("t1"));
            await scope.Target.StringSetAsync(scope.Key("t1"), "x");

            var (exit, output) = await VerifyAsync(scope);

            exit.Should().NotBe(0);
            output.Should().Contain("Different type: 1");
            output.Should().Contain("Type: " + scope.Key("t1"));
            output.Should().Contain("the source is a Set and the target is a String");
        }

        [RespTargetFact]
        public async Task ALostExpiryAndAnInventedExpiryAreReportedAsDifferentTimeToLiveAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            await SeedAndCopyAsync(scope);
            await scope.Target.KeyPersistAsync(scope.Key("s1"));
            await scope.Target.KeyExpireAsync(scope.Key("s2"), TimeSpan.FromMinutes(5));

            var (exit, output) = await VerifyAsync(scope);

            exit.Should().NotBe(0);
            output.Should().Contain("Different time to live (tolerance 3000 ms): 2");
            output.Should().Contain("TimeToLive: " + scope.Key("s1"));
            output.Should().Contain("the target has no expiry");
            output.Should().Contain("TimeToLive: " + scope.Key("s2"));
            output.Should().Contain("the source is persistent but the target expires");
        }

        [RespTargetFact]
        public async Task AnExpiryFarFromTheSourceFailsAndOneWithinTheToleranceDoesNotAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            await SeedAndCopyAsync(scope);

            var remaining = await scope.Source.KeyTimeToLiveAsync(scope.Key("s1"));
            await scope.Target.KeyExpireAsync(scope.Key("s1"), remaining!.Value - TimeSpan.FromMilliseconds(1000));

            var near = await VerifyAsync(scope);

            near.Exit.Should().Be(0, near.Output);

            await scope.Target.KeyExpireAsync(scope.Key("s1"), remaining.Value - TimeSpan.FromMinutes(10));

            var far = await VerifyAsync(scope);

            far.Exit.Should().NotBe(0);
            far.Output.Should().Contain("TimeToLive: " + scope.Key("s1"));
            far.Output.Should().Contain("differ by more than the tolerance");

            var wide = await VerifyAsync(scope, o => o.TimeToLiveToleranceMilliseconds = 20 * 60 * 1000);

            wide.Exit.Should().Be(0, wide.Output);
        }

        [RespTargetFact]
        public async Task AKeyAboutToExpireOnTheSourceAndGoneFromTheTargetIsExpiredAndNotAMismatchAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            await SeedAndCopyAsync(scope);
            await scope.Source.StringSetAsync(scope.Key("fleeting"), "a", TimeSpan.FromMilliseconds(900));

            var (exit, output) = await VerifyAsync(scope);

            exit.Should().Be(0, output);
            output.Should().Contain("Missing from the target: 0");
            output.Should().Contain("RESP VERIFY PASS");
        }

        [RespTargetFact]
        public async Task OnScreenMismatchesAreCappedAndTheReportFileHoldsEveryOneAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            await SeedAndCopyAsync(scope);

            var report = Path.Join(Path.GetTempPath(), "ZzRespMigrate-" + Guid.NewGuid().ToString("N") + ".tsv");

            try
            {
                await scope.Target.KeyDeleteAsync(scope.Key("s1"));
                await scope.Target.KeyDeleteAsync(scope.Key("s2"));
                await scope.Target.KeyDeleteAsync(scope.Key("h1"));
                await scope.Target.KeyDeleteAsync(scope.Key("t1"));
                await scope.Target.KeyDeleteAsync(scope.Key("l1"));

                var (exit, output) = await VerifyAsync(scope, o =>
                {
                    o.MaxScreenMismatches = 2;
                    o.ReportPath = report;
                });

                exit.Should().NotBe(0);
                output.Should().Contain("Mismatches, first 2 of 5");
                Regex.Count(output, "    Missing: ").Should().Be(2);

                var lines = await File.ReadAllLinesAsync(report);

                lines.Count(c => c.StartsWith("Missing\t")).Should().Be(5);
                lines.Should().Contain(c => c.Contains("RESP VERIFY FAIL"));
            }
            finally
            {
                File.Delete(report);
            }
        }

        [RespTargetFact]
        public async Task AKeyOfAnUnsupportedTypeOnTheSourceFailsTheVerifyByNameAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            await SeedAndCopyAsync(scope);
            await scope.Source.ExecuteAsync("XADD", scope.Key("stream"), "*", "field", "value");

            var (exit, output) = await VerifyAsync(scope);

            exit.Should().NotBe(0);
            output.Should().Contain("Unsupported type: 1");
            output.Should().Contain("Unsupported: " + scope.Key("stream"));
        }

        [RespTargetFact]
        public async Task AnEmptySourceAndTargetPassWithZeroKeysAsync()
        {
            await using var scope = await RespMigrationScope.CreateAsync();

            var (exit, output) = await VerifyAsync(scope);

            exit.Should().Be(0, output);
            output.Should().Contain("Source keys: 0 (none)");
            output.Should().Contain("RESP VERIFY PASS");
        }
    }
}