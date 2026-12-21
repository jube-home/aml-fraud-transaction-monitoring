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
    [Collection("AuditEnvironmentVariables")]
    public sealed class MasterEnvironmentStillStartsAuditTests
    {
        [Fact]
        public void AnEnvironmentThatSetsNoneOfTheNewKeysConstructsWithEveryDefault()
        {
            var act = () => TestDynamicEnvironment.Create(applyHostDefaults: false);

            act.Should().NotThrow();
        }

        [Fact]
        public void AnUnsupportedSerialisationModeIsRefusedNamingTheKey()
        {
            var act = () => TestDynamicEnvironment.Create(
                new Dictionary<string, string> { ["WireSerialisationMode"] = "Xml" }, false);

            act.Should().Throw<Exception>().Which.Message.Should().Contain("WireSerialisationMode");
        }

        [Fact]
        public void EveryMasterKeySetToItsMasterDefaultStillConstructsAndTheRemovedKeyIsNotRegistered()
        {
            var overrides = MasterSettingDefaults.All
                .Where(w => w.Value != null && w.Key != "EnableCallback" &&
                            !w.Key.StartsWith("Redis", StringComparison.Ordinal))
                .ToDictionary(k => k.Key, v => v.Value!);

            overrides["EnableCallback"] = "False";

            var act = () => TestDynamicEnvironment.Create(overrides, false);

            act.Should().NotThrow();
            Jube.DynamicEnvironment.DynamicEnvironment.IsRegistered("EnableCallback").Should().BeFalse();
        }
    }
}