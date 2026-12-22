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
using System.Linq;
using FluentAssertions;
using Xunit;

namespace Jube.Test.Charting.More
{
    [Trait("Category", "Unit")]
    public class MoreGoldenTests
    {
        private const string GenerateEnvironmentVariable = "CHARTING_MORE_GOLDEN_GENERATE_DIR";
        private const string ResourcePrefix = "Jube.Test.Charting.More.Golden.";

        public static IEnumerable<object[]> Names()
        {
            return MoreSamples.All().Keys.Select(k => new object[] { k });
        }

        [Theory]
        [MemberData(nameof(Names))]
        public void SnapshotMatchesTheApprovedSvg(string name)
        {
            var actual = MoreSamples.All()[name].Render();
            var directory = Environment.GetEnvironmentVariable(GenerateEnvironmentVariable);

            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
                File.WriteAllText(Path.Combine(directory, name + ".svg"), actual);

                return;
            }

            using var stream =
                typeof(MoreGoldenTests).Assembly.GetManifestResourceStream(ResourcePrefix + name + ".svg");

            stream.Should().NotBeNull("the approved snapshot " + name + ".svg must exist; regenerate with " +
                                      GenerateEnvironmentVariable);

            using var reader = new StreamReader(stream!);
            actual.Should().Be(reader.ReadToEnd());
        }

        [Fact]
        public void EverySnapshotResourceHasASample()
        {
            var resources = typeof(MoreGoldenTests).Assembly.GetManifestResourceNames()
                .Where(n => n.StartsWith(ResourcePrefix, StringComparison.Ordinal))
                .Select(n => n[ResourcePrefix.Length..^".svg".Length]);

            resources.Should().BeEquivalentTo(MoreSamples.All().Keys);
        }
    }
}