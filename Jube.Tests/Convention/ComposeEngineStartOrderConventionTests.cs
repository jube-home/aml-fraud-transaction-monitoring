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
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Convention")]
    public sealed class ComposeEngineStartOrderConventionTests
    {
        private static string[] Compose()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "docker-compose.yml")))
            {
                directory = directory.Parent;
            }

            return File.ReadAllLines(Path.Combine(directory.Required().FullName, "docker-compose.yml"));
        }

        private static string[] Service(string[] lines, string name)
        {
            var start = Array.FindIndex(lines, l => l == $"  {name}:");

            start.Should().BeGreaterThan(-1);

            return [.. lines.Skip(start + 1).TakeWhile(l => l.Length == 0 || l.StartsWith("    "))];
        }

        [Fact]
        public void TheProcessEngineWaitsForPostgresAndNotForJubeAndPostgresCreatesItsSchemaOnAFreshVolume()
        {
            var lines = Compose();
            var engine = string.Join('\n', Service(lines, "fluxnova"));
            var postgres = string.Join('\n', Service(lines, "postgres"));

            Regex.IsMatch(engine, @"postgres:\s*\n\s*condition: service_healthy").Should().BeTrue(
                "the engine needs only the schema, and Postgres creates it from init.sql when the volume is first initialised");
            engine.Should().NotContain("jube:",
                "waiting for jube to be healthy holds the engine back for as long as the models take to come online");
            postgres.Should().Contain("Jube.Process/engine/init.sql:/docker-entrypoint-initdb.d/",
                "init.sql creates the fluxnova schema before the engine first connects");
            postgres.Should().Contain("pg_isready -h 127.0.0.1",
                "a probe over the socket passes against the temporary server that runs the init scripts, before the real one is listening");
        }

        [Fact]
        public void JubeIsGivenTheWholeOfItsFirstMigrationToBecomeHealthy()
        {
            var jube = Service(Compose(), "jube");

            var period = jube.Select(l => Regex.Match(l, @"^\s+start_period:\s*(?<minutes>\d+)m\s*$"))
                .FirstOrDefault(m => m.Success);

            period.Should()
                .NotBeNull(
                    "the first migration of an empty database takes about a minute, and a start period shorter than that makes the first docker compose up fail with the container unhealthy");
            int.Parse(period!.Groups["minutes"].Value).Should().BeGreaterThanOrEqualTo(5);
        }
    }
}