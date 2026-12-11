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
using System.IO;
using FluentAssertions;
using Jube.Test.Audit.Platform.Support;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Audit.Platform.DynamicEnvironment
{
    [Trait("Category", "Unit")]
    [Collection(EnvironmentVariableCollection.Name)]
    public sealed class SecretTokenAuditTests
    {
        [Fact]
        public void ATokenIsReplacedByTheTrimmedFileContentAndMissingOrEmptyFilesLeaveTheTokenInPlace()
        {
            var directory = Directory.CreateTempSubdirectory("ZzTestSecrets");
            var captured = new StringWriter();
            var original = Console.Out;

            try
            {
                File.WriteAllText(Path.Combine(directory.FullName, "dbpw"), " s3cr3t\n");
                File.WriteAllText(Path.Combine(directory.FullName, "blank"), "");

                Console.SetOut(captured);

                var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
                {
                    ["SecretsPath"] = directory.FullName,
                    ["ConnectionString"] = "Host=h;Password=[@dbpw@]",
                    ["JWTKey"] = "k-[@nofile@]",
                    ["PasswordHashingKey"] = "p-[@blank@]"
                }, false);

                environment.AppSettings("ConnectionString").Should().Be("Host=h;Password=s3cr3t");
                environment.AppSettings("JWTKey").Should().Be("k-[@nofile@]");
                environment.AppSettings("PasswordHashingKey").Should().Be("p-[@blank@]");
                captured.ToString().Should().NotContain("s3cr3t");
            }
            finally
            {
                Console.SetOut(original);
                directory.Delete(true);
            }
        }
    }
}
