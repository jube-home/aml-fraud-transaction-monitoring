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
using FluentAssertions;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Convention")]
    public sealed class ComposeUploadScanConventionTests
    {
        private static string Compose()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "docker-compose.yml")))
            {
                directory = directory.Parent;
            }

            return File.ReadAllText(Path.Combine(directory.Required().FullName, "docker-compose.yml"));
        }

        [Fact]
        public void EveryUploadScanSettingIsPassedThroughAComposeVariableOfTheSameName()
        {
            var text = Compose();
            var keys = Jube.DynamicEnvironment.DynamicEnvironment.RegisteredKeys
                .Where(k => k.Contains("UploadScan", StringComparison.Ordinal)).ToList();

            keys.Should().NotBeEmpty();

            foreach (var key in keys)
            {
                var variable = key.StartsWith("Enable", StringComparison.Ordinal)
                    ? "DockerComposeEnable" + key["Enable".Length..]
                    : "DockerCompose" + key;

                text.Should().Contain($"- {key}=${{{variable}:-");
            }

            keys.Should().NotContain(k => k.Contains("Clam", StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public void TheScannerIsNamedOnlyInItsOwnServiceBlockAndNothingDependsOnIt()
        {
            var lines = Compose().Split('\n');
            var start = Array.FindIndex(lines, l => l.TrimEnd() == "  clamav:");
            var end = Array.FindIndex(lines, start + 1,
                l => l.Length > 0 && !l.StartsWith("    ", StringComparison.Ordinal));

            start.Should().BePositive();
            lines.Where((_, i) => i < start || i >= end).Should()
                .NotContain(l => l.Contains("clamav", StringComparison.OrdinalIgnoreCase));
        }
    }
}