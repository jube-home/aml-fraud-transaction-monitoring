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

namespace Jube.Test.Audit.Platform.DynamicEnvironment
{
    [Trait("Category", "Unit")]
    [Collection("AuditEnvironmentVariables")]
    public sealed class ApplyAtomicityAuditTests
    {
        private static Dictionary<string, string> Table(params (string Key, string Value)[] pairs)
        {
            var table = new Dictionary<string, string>();

            foreach (var (key, value) in pairs)
            {
                table[key] = value;
            }

            return table;
        }

        [Fact]
        public void ACandidateWithOneInvalidValueIsRejectedWholeAndTheRunningValuesStay()
        {
            var log = new TestLog();
            var environment = TestDynamicEnvironment.Create(applyHostDefaults: false);
            environment.Log = log;

            var changed = environment.Apply(Table(("PasswordAttempts", "5"), ("WireSerialisationMode", "Xml")));

            changed.Should().BeEmpty();
            environment.AppSettings("PasswordAttempts").Should().Be("3");
            log.Entries.Count(e => e.Level == "WARN").Should().Be(1);
        }

        [Fact]
        public void AValidCandidateIsAppliedAndWithdrawingTheOverrideRestoresTheDefault()
        {
            var environment = TestDynamicEnvironment.Create(applyHostDefaults: false);

            environment.Apply(Table(("PasswordAttempts", "5"))).Should().Equal("PasswordAttempts");
            environment.AppSettings("PasswordAttempts").Should().Be("5");

            environment.Apply(Table()).Should().Equal("PasswordAttempts");
            environment.AppSettings("PasswordAttempts").Should().Be("3");
        }

        [Theory]
        [InlineData("JWTKey")]
        [InlineData("ConnectionString")]
        public void AnEmptyValueForARequiredKeyCannotWeakenTheRunningValue(string key)
        {
            var environment = TestDynamicEnvironment.Create(applyHostDefaults: false);
            var before = environment.AppSettings(key);
            var raised = 0;
            environment.Changed += _ => raised++;

            environment.Apply(Table((key, string.Empty)));

            environment.AppSettings(key).Should().Be(before).And.NotBeNullOrEmpty();
            raised.Should().Be(0);
        }

        [Fact]
        public void AChangedHandlerThatThrowsDoesNotStopApplyAndTheErrorIsLogged()
        {
            var log = new TestLog();
            var environment = TestDynamicEnvironment.Create(applyHostDefaults: false);
            environment.Log = log;
            environment.Changed += _ => throw new InvalidOperationException("ZzTest");

            var changed = environment.Apply(Table(("PasswordAttempts", "5")));

            changed.Should().Equal("PasswordAttempts");
            environment.AppSettings("PasswordAttempts").Should().Be("5");
            log.Entries.Should().Contain(e => e.Level == "ERROR"
                                              && e.Message.StartsWith(
                                                  "Environment settings changed handler failed for: PasswordAttempts",
                                                  StringComparison.Ordinal));
        }
    }
}