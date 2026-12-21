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
using FluentAssertions;
using Jube.Dto.Options;
using Jube.Service.Query.FirstResponder;
using Jube.Service.Query.FirstResponder.Models;
using Xunit;

namespace Jube.Test.Service.Query.FirstResponder
{
    [Trait("Category", "Unit")]
    public sealed class FirstResponderCatalogueTests
    {
        [Fact]
        public void EveryCheckKeyIsUniqueAndStartsWithTheNameOfItsSource()
        {
            FirstResponderCatalogue.All.Select(s => s.Key).Should().OnlyHaveUniqueItems();

            foreach (var source in FirstResponderCatalogue.Sources)
            {
                source.Checks.Should().OnlyContain(c => c.Key.StartsWith(source.Name + ".", StringComparison.Ordinal),
                    source.Name);
            }
        }

        [Fact]
        public void EveryCheckSaysWhatItMeansAndInWhatUnit()
        {
            foreach (var check in FirstResponderCatalogue.All)
            {
                check.Title.Should().NotBeNullOrWhiteSpace(check.Key);
                check.Meaning.Should().NotBeNullOrWhiteSpace(check.Key);
                check.Unit.Should().NotBeNullOrWhiteSpace(check.Key);
                check.Key.Length.Should().BeLessThanOrEqualTo(200, check.Key);
                Enum.IsDefined(check.Family).Should().BeTrue(check.Key);
                Enum.IsDefined(check.Severity).Should().BeTrue(check.Key);
                Enum.IsDefined(check.Comparison).Should().BeTrue(check.Key);
                double.IsFinite(check.DefaultThreshold).Should().BeTrue(check.Key);
            }
        }

        [Fact]
        public void EverySourceHasAFailedCheckAndEverySourceOfSampledMetricsAFreshnessCheck()
        {
            string[] sampled =
            [
                "Runtime", "BackgroundJobs", "Queues", "ProxyAndNetwork", "Engine", "Http", "Postgres", "Resp",
                "EtcdAndPatroni", "Docker"
            ];

            foreach (var source in FirstResponderCatalogue.Sources)
            {
                source.Checks.Should().Contain(c => c.Key == FirstResponderSourceChecks.FailedKey(source.Name));

                source.Checks.Any(c => c.Key == FirstResponderSourceChecks.FreshnessKey(source.Name))
                    .Should().Be(sampled.Contains(source.Name), source.Name);
            }
        }

        [Fact]
        public void TheHashIsTheSameForTheSameChecksInAnyOrderAndChangesWithAThreshold()
        {
            var checks = FirstResponderCatalogue.All.ToList();
            var reversed = checks.AsEnumerable().Reverse().ToList();

            FirstResponderCatalogue.ComputeHash(reversed).Should().Be(FirstResponderCatalogue.Hash);
            FirstResponderCatalogue.Hash.Should().HaveLength(64);

            var changed = checks.Select((c, i) => i == 0 ? c with { DefaultThreshold = c.DefaultThreshold + 1 } : c);

            FirstResponderCatalogue.ComputeHash(changed).Should().NotBe(FirstResponderCatalogue.Hash);
        }

        [Fact]
        public void ACheckIsFoundByItsKeyAndAnUnknownKeyIsNot()
        {
            FirstResponderCatalogue.TryGet(FirstResponderCatalogue.All[0].Key, out var found).Should().BeTrue();
            found.Should().BeSameAs(FirstResponderCatalogue.All[0]);
            FirstResponderCatalogue.TryGet("No.SuchCheck", out _).Should().BeFalse();
            FirstResponderCatalogue.TryGet(null, out _).Should().BeFalse();
        }

        [Fact]
        public void FreshnessIsTheGapToTheEndOfTheWindowAndASourceNeverSampledAlertsOnlyWhenItIsAlwaysSampled()
        {
            var window = new FirstResponderWindow(new DateTime(2026, 11, 20, 10, 0, 0),
                new DateTime(2026, 11, 20, 10, 15, 0));

            FirstResponderSourceChecks.FreshnessObservation("Runtime", window.To.AddSeconds(-45), window, true)!
                .Value.Should().Be(45);

            FirstResponderSourceChecks.FreshnessObservation("Runtime", null, window, true)!
                .Value.Should().Be(FirstResponderSourceChecks.NeverSampledSeconds);

            FirstResponderSourceChecks.FreshnessObservation("ProxyAndNetwork", null, window, false).Should().BeNull();

            FirstResponderEvaluator.Matches(FirstResponderComparison.Above,
                FirstResponderSourceChecks.NeverSampledSeconds,
                FirstResponderSourceChecks.FreshnessThresholdSeconds).Should().BeTrue();
        }
    }
}