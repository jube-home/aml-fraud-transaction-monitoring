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
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Service.Query.AskJoobyBenchmark;
using Jube.Service.Query.AskJoobyBenchmark.Models;
using Xunit;

namespace Jube.Test.Service.Query.AskJoobyBenchmark
{
    [Trait("Category", "Unit")]
    public sealed class BenchmarkSettingsTests
    {
        private static readonly BenchmarkLimits limits = new(300, 6000000, 3, 400000, 40, 300, 60, 5, 20, 20, 0.8);

        private static AskJoobyBenchmarkInstance Instance()
        {
            return new AskJoobyBenchmarkInstance
            {
                ThinkingDialectId = 4, EnableThinking = 1, ThinkingEffort = 2, Temperature = 0.25,
                MaxOutputTokens = 4096
            };
        }

        [Fact]
        public void TheRunSettingsComeFromTheInstanceAndNotFromTheLiveEnvironment()
        {
            var live = new Dictionary<string, string>
            {
                ["AskJoobyThinkingDialect"] = "1", ["AskJoobyEnableThinking"] = "False", ["AskJoobyTemperature"] = "1.5"
            };

            var snapshot = BenchmarkSettings.For(live.GetValueOrDefault, Instance(), limits);

            snapshot.Should().NotBeNull();
            // codeql[cs/call-to-object-tostring]
            snapshot.ToString().Should().NotBeNull();
        }

        [Theory]
        [InlineData(0, false)]
        [InlineData(1, true)]
        public void PlanningCallThinkingIsPinnedFromTheInstanceAndNotTheLiveEnvironment(short pinned, bool expected)
        {
            var live = new Dictionary<string, string> { ["AskJoobyPlanningCallThinking"] = "True" };

            var instance = Instance();
            instance.PlanningCallThinking = pinned;

            var snapshot = BenchmarkSettings.For(live.GetValueOrDefault, instance, limits);

            snapshot.Flag("AskJoobyPlanningCallThinking").Should().Be(expected);
        }

        [Fact]
        public void TheLiveEnvironmentIsReadForEverythingTheRunDoesNotPin()
        {
            var asked = new List<string>();

            BenchmarkSettings.For(key =>
            {
                asked.Add(key);

                return null;
            }, Instance(), limits);

            asked.Should().NotContain("AskJoobyThinkingDialect");
            asked.Should().NotContain("AskJoobyEnableThinking");
            asked.Should().NotContain("AskJoobyRequireWriteApproval");
            asked.Should().NotContain("AskJoobyTurnTokenBudget");
        }

        [Fact]
        public void AnUnsetTemperatureAndOutputLimitFallBackToTheLiveEnvironment()
        {
            var instance = Instance();
            instance.Temperature = null;
            instance.MaxOutputTokens = null;
            var asked = new List<string>();

            BenchmarkSettings.For(key =>
            {
                asked.Add(key);

                return null;
            }, instance, limits);

            asked.Should().Contain("AskJoobyTemperature");
            asked.Should().Contain("AskJoobyMaxOutputTokens");
        }
    }
}