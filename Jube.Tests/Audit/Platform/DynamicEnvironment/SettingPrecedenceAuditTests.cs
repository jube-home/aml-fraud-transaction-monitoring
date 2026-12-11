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
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Audit.Platform.DynamicEnvironment
{
    [Trait("Category", "Unit")]
    public sealed class SettingPrecedenceAuditTests
    {
        [Fact]
        public void AnUnknownKeyReadsAsNull()
        {
            TestDynamicEnvironment.Create(applyHostDefaults: false).AppSettings("ZzTestNoSuchKey").Should().BeNull();
        }

        [Fact]
        public void AKnownKeyWithNoOverrideReadsItsDefault()
        {
            TestDynamicEnvironment.Create(applyHostDefaults: false).AppSettings("PasswordAttempts").Should().Be("3");
        }

        [Fact]
        public void AnEnvironmentOverrideReplacesTheDefault()
        {
            TestDynamicEnvironment.Create(new Dictionary<string, string> { ["PasswordAttempts"] = "7" }, false)
                .AppSettings("PasswordAttempts").Should().Be("7");
        }

        [Fact]
        public void AnEmptyEnvironmentVariableDoesNotBlankADefault()
        {
            TestDynamicEnvironment.Create(new Dictionary<string, string> { ["PasswordAttempts"] = "" }, false)
                .AppSettings("PasswordAttempts").Should().Be("3");
        }
    }
}
