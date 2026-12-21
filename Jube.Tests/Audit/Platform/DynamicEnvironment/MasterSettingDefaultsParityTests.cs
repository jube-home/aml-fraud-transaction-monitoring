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
using System.Linq;
using FluentAssertions;
using Jube.Test.Audit.Platform.Support;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Audit.Platform.DynamicEnvironment
{
    [Trait("Category", "Unit")]
    public sealed class MasterSettingDefaultsParityTests
    {
        private static readonly Dictionary<string, string?> declaredChanges = new()
        {
            ["HttpAdaptationValidateSsl"] = "True",
            ["AskJoobyMaxSpawnDepth"] = "4",
            ["AskJoobyMaxSearchesPerTurn"] = "16",
            ["AskJoobyMaxIterationsPerRequest"] = "40",
            ["EnableCallback"] = null,
            ["LoginIpRateLimitAttempts"] = "100",
            ["AskJoobyValidationModel"] = "qwen/qwen3.8-27b",
            ["AskJoobyAiAnalysisModel"] = "qwen/qwen3.8-27b"
        };

        private static readonly HashSet<string> filledByTheHelper =
            ["ConnectionString", "JWTKey", "PasswordHashingKey"];

        [Fact]
        public void EveryMasterSettingKeepsItsMasterDefaultExceptTheDeclaredChanges()
        {
            var environment = TestDynamicEnvironment.Create(applyHostDefaults: false);
            var differences = new List<string>();

            foreach (var (key, masterDefault) in MasterSettingDefaults.All)
            {
                if (filledByTheHelper.Contains(key) || Environment.GetEnvironmentVariable(key) != null)
                {
                    continue;
                }

                var expected = declaredChanges.GetValueOrDefault(key, masterDefault);
                var actual = environment.AppSettings(key);

                if (actual != expected)
                {
                    differences.Add($"{key}: master '{masterDefault}', expected '{expected}', branch '{actual}'");
                }
            }

            differences.Should().BeEmpty(string.Join(Environment.NewLine, differences));
        }

        [Fact]
        public void TheMasterDefaultsTableHoldsAllThreeHundredAndFourMasterKeys()
        {
            MasterSettingDefaults.All.Select(p => p.Key).Distinct().Should().HaveCount(304);
        }

        [Fact]
        public void EveryDeclaredChangeIsRecordedAsADifferentValueFromMaster()
        {
            foreach (var (key, newValue) in declaredChanges)
            {
                MasterSettingDefaults.All.Single(p => p.Key == key).Value.Should().NotBe(newValue);
            }
        }
    }
}