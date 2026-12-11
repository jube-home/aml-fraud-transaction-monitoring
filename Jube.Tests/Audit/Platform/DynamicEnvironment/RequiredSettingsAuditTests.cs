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
using FluentAssertions;
using Jube.Test.Audit.Platform.Support;
using Xunit;

namespace Jube.Test.Audit.Platform.DynamicEnvironment
{
    [Trait("Category", "Unit")]
    [Collection(EnvironmentVariableCollection.Name)]
    public sealed class RequiredSettingsAuditTests
    {
        private static readonly string[] required = ["ConnectionString", "JWTKey", "PasswordHashingKey"];

        [Theory]
        [InlineData("ConnectionString")]
        [InlineData("JWTKey")]
        [InlineData("PasswordHashingKey")]
        public void ARequiredSettingMissingFromTheEnvironmentStopsConstructionWithAMessageNamingIt(string missing)
        {
            var saved = new string?[required.Length];

            for (var i = 0; i < required.Length; i++)
            {
                saved[i] = Environment.GetEnvironmentVariable(required[i]);
                Environment.SetEnvironmentVariable(required[i], required[i] == missing ? null : "ZzTestValue");
            }

            try
            {
                var act = () => new Jube.DynamicEnvironment.DynamicEnvironment();

                act.Should().Throw<Exception>().WithMessage($"Missing {missing} in Environment Variables.");
            }
            finally
            {
                for (var i = 0; i < required.Length; i++)
                {
                    Environment.SetEnvironmentVariable(required[i], saved[i]);
                }
            }
        }
    }
}
