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

using FluentAssertions;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Audit.Pipeline.Invoke
{
    [Trait("Category", "Unit")]
    public sealed class PipelineSettingsDefaultsAuditTests
    {
        [Theory]
        [InlineData("EnableNotification", "True")]
        [InlineData("ActivationRuleIdempotency", "False")]
        [InlineData("AMQP", "False")]
        [InlineData("ActivationWatcherAllowPersist", "True")]
        [InlineData("StreamingActivationWatcher", "True")]
        [InlineData("ExhaustiveRecallTimeout", "1000")]
        [InlineData("MaximumModelInvokeAsyncQueue", "10000")]
        [InlineData("ModelSynchronisationWait", "10000")]
        [InlineData("SanctionsLevenshteinMaxDistanceRatio", "0.3")]
        [InlineData("SanctionsLevenshteinMaxCoverageRatio", "2.0")]
        public void ASettingTheStagesReadKeepsItsMasterDefaultWhenNothingOverridesIt(string key, string expected)
        {
            var environment = TestDynamicEnvironment.Create(applyHostDefaults: false);

            environment.AppSettings(key).Should().Be(expected);
        }
    }
}
