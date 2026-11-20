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
using Jube.AskJooby.Health;
using Jube.AskJooby.Health.Models;
using Jube.AskJooby.Settings;
using Jube.AskJooby.Settings.Models;
using Jube.Service.AskJoobyConversation.Models;
using Xunit;

namespace Jube.Test.AskJooby.Health
{
    [Trait("Category", "Unit")]
    public sealed class TurnHealthContractTests
    {
        [Fact]
        public void EveryRunFlagTheEvaluatorReadsHasTheSameValueAsTheRunHealthFlagItMirrors()
        {
            foreach (var mirrored in Enum.GetValues<TurnHealthRunFlag>().Where(f => f != TurnHealthRunFlag.None))
            {
                var service = Enum.Parse<AskJoobyRunHealthFlag>(mirrored.ToString());

                ((int)mirrored).Should().Be((int)service, mirrored.ToString());
            }
        }

        [Fact]
        public void TheSettingsDefaultsAreTheDefaultsOfTheThresholdsRecord()
        {
            var snapshot = AskJoobySettingsSnapshot.FromEnvironment(null);

            TurnHealthThresholdsFactory.From(snapshot).Should().Be(TurnHealthThresholds.Default);
        }

        [Fact]
        public void EveryThresholdSettingIsInTheStayingOnTrailGroupWithADescription()
        {
            var keys = new[]
            {
                "AskJoobyHealthEnabled", "AskJoobyHealthWatchPercent", "AskJoobyHealthOffTrackPercent",
                "AskJoobyEffortHeavyRagSearches", "AskJoobyEffortHeavyToolCalls", "AskJoobyEffortHeavyDelegations",
                "AskJoobyEffortHeavyWastedCalls", "AskJoobyEffortHeavyCallsAfterEvidence",
                "AskJoobyEffortHeavyTokensPerEvidence", "AskJoobyEffortHeavySpawnsOverPlan",
                "AskJoobyEffortExtremeMultiplier", "AskJoobyEvidenceSufficientItems"
            };

            foreach (var key in keys)
            {
                var definition = AskJoobySettingCatalogue.Get(key);

                definition.Category.Should().Be(AskJoobySettingCategory.StayingOnTrail, key);
                definition.Description.Should().NotBeNullOrWhiteSpace(key);
            }
        }

        [Fact]
        public void TheWatchPercentCanNeverBeSetAboveTheOffTrackPercentByTheRangesAlone()
        {
            var watch = AskJoobySettingCatalogue.Get("AskJoobyHealthWatchPercent");
            var off = AskJoobySettingCatalogue.Get("AskJoobyHealthOffTrackPercent");

            watch.Max.Should().BeLessThan(off.Max!.Value);
            watch.Min.Should().BeLessThan(off.Min!.Value);
        }
    }
}
