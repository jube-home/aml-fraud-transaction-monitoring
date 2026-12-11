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

namespace Jube.Test.Audit.Platform.DynamicEnvironment
{
    [Trait("Category", "Unit")]
    public sealed class SecurityDefaultsAuditTests
    {
        [Theory]
        [InlineData("PasswordAttempts", "3")]
        [InlineData("PasswordLockoutInterval", "n")]
        [InlineData("PasswordLockoutIntervalValue", "30")]
        [InlineData("EnablePasswordLockoutReset", "True")]
        [InlineData("LoginIpRateLimitAttempts", "100")]
        [InlineData("LoginIpRateLimitInterval", "s")]
        [InlineData("LoginIpRateLimitIntervalValue", "60")]
        [InlineData("SessionAbsoluteLifetimeInterval", "n")]
        [InlineData("SessionAbsoluteLifetimeIntervalValue", "720")]
        [InlineData("CsrfOriginCheck", "True")]
        [InlineData("SessionCookie", "True")]
        [InlineData("SecureHttpCookie", "False")]
        [InlineData("StrictCookie", "True")]
        [InlineData("NegotiateAuthentication", "False")]
        [InlineData("EnableEngine", "True")]
        [InlineData("EnableMigration", "True")]
        public void TheSecurityAndAuthenticationSettingsKeepTheirMasterDefaults(string key, string expected)
        {
            TestDynamicEnvironment.Create(applyHostDefaults: false).AppSettings(key).Should().Be(expected);
        }
    }
}
