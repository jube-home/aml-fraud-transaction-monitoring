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
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.DynamicEnvironment
{
    [Trait("Category", "Unit")]
    public sealed class RespOrchestratorSettingsValidationTests
    {
        private const string Switch = "EnableRespOrchestrator";

        private static Dictionary<string, string> Settings(bool enabled, params (string Key, string Value)[] pairs)
        {
            var settings = pairs.ToDictionary(p => p.Key, p => p.Value);
            settings[Switch] = enabled ? "True" : "False";

            return settings;
        }

        [Theory]
        [InlineData(Switch, "False")]
        [InlineData("RespOrchestratorClusterName", "default")]
        [InlineData("RespOrchestratorTopology", "Auto")]
        [InlineData("RespOrchestratorEtcdUsername", null)]
        [InlineData("RespOrchestratorEtcdPassword", null)]
        [InlineData("RespOrchestratorProbeIntervalMilliseconds", "250")]
        [InlineData("RespOrchestratorProbeTimeoutMilliseconds", "500")]
        [InlineData("RespOrchestratorCommandTimeoutMilliseconds", "1000")]
        [InlineData("RespOrchestratorLeaseSeconds", "6")]
        [InlineData("RespOrchestratorHardConfirmMilliseconds", "500")]
        [InlineData("RespOrchestratorSilentConfirmMilliseconds", "3000")]
        [InlineData("RespOrchestratorEmergencyGraceMilliseconds", "500")]
        [InlineData("RespOrchestratorFailoverTimeoutSeconds", "10")]
        [InlineData("RespOrchestratorFailoverCooldownSeconds", "30")]
        [InlineData("RespOrchestratorBootstrapMinimumNodes", "0")]
        [InlineData("RespOrchestratorMinimumObservers", "2")]
        [InlineData("RespOrchestratorStrictObserverQuorum", "False")]
        [InlineData("RespOrchestratorRosterRetentionSeconds", "60")]
        [InlineData("RespOrchestratorQuorumSampleSeconds", "15")]
        [InlineData("RespOrchestratorQuorumWarnRepeatSeconds", "300")]
        [InlineData("RespOrchestratorReplicaLagWarnBytes", "1048576")]
        [InlineData("RespOrchestratorStatusSampleSeconds", "30")]
        public void TheKeyIsRegisteredWithItsDefault(string key, string? expected)
        {
            var environment = TestDynamicEnvironment.Create(applyHostDefaults: false);

            Jube.DynamicEnvironment.DynamicEnvironment.IsRegistered(key).Should().BeTrue();
            environment.AppSettings(key).Should().Be(expected);
        }

        [Fact]
        public void TheDefaultsAreValidWithTheSwitchOn()
        {
            var create = () => TestDynamicEnvironment.Create(Settings(true));

            create.Should().NotThrow();
        }

        [Theory]
        [InlineData("RespOrchestratorLeaseSeconds", "4")]
        [InlineData("RespOrchestratorProbeIntervalMilliseconds", "0")]
        [InlineData("RespOrchestratorProbeTimeoutMilliseconds", "0")]
        [InlineData("RespOrchestratorCommandTimeoutMilliseconds", "0")]
        [InlineData("RespOrchestratorHardConfirmMilliseconds", "0")]
        [InlineData("RespOrchestratorSilentConfirmMilliseconds", "0")]
        [InlineData("RespOrchestratorEmergencyGraceMilliseconds", "0")]
        [InlineData("RespOrchestratorFailoverTimeoutSeconds", "0")]
        [InlineData("RespOrchestratorFailoverCooldownSeconds", "0")]
        [InlineData("RespOrchestratorRosterRetentionSeconds", "0")]
        [InlineData("RespOrchestratorQuorumSampleSeconds", "0")]
        [InlineData("RespOrchestratorQuorumWarnRepeatSeconds", "0")]
        [InlineData("RespOrchestratorReplicaLagWarnBytes", "0")]
        [InlineData("RespOrchestratorStatusSampleSeconds", "0")]
        [InlineData("RespOrchestratorFailoverCooldownSeconds", "-1")]
        [InlineData("RespOrchestratorStatusSampleSeconds", "often")]
        [InlineData("RespOrchestratorBootstrapMinimumNodes", "-1")]
        [InlineData("RespOrchestratorLeaseSeconds", "61")]
        [InlineData("RespOrchestratorLeaseSeconds", "six")]
        [InlineData("RespOrchestratorCommandTimeoutMilliseconds", "2000")]
        [InlineData("RespOrchestratorHardConfirmMilliseconds", "249")]
        [InlineData("RespOrchestratorSilentConfirmMilliseconds", "999")]
        [InlineData("RespOrchestratorMinimumObservers", "0")]
        [InlineData("RespOrchestratorClusterName", "two words")]
        [InlineData("RespOrchestratorClusterName", "a/b")]
        [InlineData("RespOrchestratorClusterName", "trailing\n")]
        [InlineData("RespOrchestratorTopology", "Sentinel")]
        public void AnInvalidValueStopsTheStartWithTheSwitchOnAndNamesTheSetting(string key, string value)
        {
            var create = () => TestDynamicEnvironment.Create(Settings(true, (key, value)));

            create.Should().Throw<Exception>().WithMessage($"{key} *");
        }

        [Theory]
        [InlineData("RespOrchestratorLeaseSeconds", "4")]
        [InlineData("RespOrchestratorQuorumSampleSeconds", "0")]
        [InlineData("RespOrchestratorBootstrapMinimumNodes", "-1")]
        [InlineData("RespOrchestratorLeaseSeconds", "six")]
        [InlineData("RespOrchestratorCommandTimeoutMilliseconds", "2000")]
        [InlineData("RespOrchestratorHardConfirmMilliseconds", "249")]
        [InlineData("RespOrchestratorSilentConfirmMilliseconds", "999")]
        [InlineData("RespOrchestratorMinimumObservers", "0")]
        [InlineData("RespOrchestratorClusterName", "two words")]
        [InlineData("RespOrchestratorTopology", "Sentinel")]
        public void NothingIsValidatedWithTheSwitchOff(string key, string value)
        {
            var create = () => TestDynamicEnvironment.Create(Settings(false, (key, value)));

            create.Should().NotThrow();
        }

        [Theory]
        [InlineData("RespOrchestratorLeaseSeconds", "5")]
        [InlineData("RespOrchestratorLeaseSeconds", "60")]
        [InlineData("RespOrchestratorBootstrapMinimumNodes", "0")]
        [InlineData("RespOrchestratorEmergencyGraceMilliseconds", "1")]
        [InlineData("RespOrchestratorCommandTimeoutMilliseconds", "1999")]
        [InlineData("RespOrchestratorHardConfirmMilliseconds", "250")]
        [InlineData("RespOrchestratorSilentConfirmMilliseconds", "1000")]
        [InlineData("RespOrchestratorMinimumObservers", "1")]
        [InlineData("RespOrchestratorClusterName", "Prod_eu-1")]
        [InlineData("RespOrchestratorTopology", "GarnetCluster")]
        [InlineData("RespOrchestratorTopology", "RedisReplication")]
        public void AValueAtTheBoundaryIsAccepted(string key, string value)
        {
            var create = () => TestDynamicEnvironment.Create(Settings(true, (key, value)));

            create.Should().NotThrow();
        }

        [Fact]
        public void AShortestLeaseNeedsACommandTimeoutBelowItsLimit()
        {
            var rejected = () => TestDynamicEnvironment.Create(Settings(true,
                ("RespOrchestratorLeaseSeconds", "5"), ("RespOrchestratorCommandTimeoutMilliseconds", "1500")));
            var accepted = () => TestDynamicEnvironment.Create(Settings(true,
                ("RespOrchestratorLeaseSeconds", "5"), ("RespOrchestratorCommandTimeoutMilliseconds", "1499")));

            rejected.Should().Throw<Exception>().WithMessage("RespOrchestratorCommandTimeoutMilliseconds *");
            accepted.Should().NotThrow();
        }

        [Fact]
        public void AClusterNameLongerThanSixtyFourCharactersIsRejected()
        {
            var create = () => TestDynamicEnvironment.Create(Settings(true,
                ("RespOrchestratorClusterName", new string('a', 65))));

            create.Should().Throw<Exception>().WithMessage("RespOrchestratorClusterName *");
        }

        [Fact]
        public void AnInvalidLiveOverrideThatSwitchesTheOrchestratorOnIsRejectedWhole()
        {
            var environment = TestDynamicEnvironment.Create();

            var changed = environment.Apply(Settings(true, ("RespOrchestratorMinimumObservers", "0")));

            changed.Should().BeEmpty();
            environment.AppSettings(Switch).Should().Be("False");
            environment.AppSettings("RespOrchestratorMinimumObservers").Should().Be("2");
        }
    }
}
