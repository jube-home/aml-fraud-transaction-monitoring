/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
using Jube.Process.Guard;
using Jube.Process.Guard.Exceptions;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ConditionAgreementFixtureTests
    {
        private const int Expected = 200;

        [Fact]
        public void TheServerParserAgreesWithTheVerdictsTheBrowserParserIsHeldTo()
        {
            var cases = JArray.Parse(File.ReadAllText(FixtureFile()));

            cases.Should().HaveCount(Expected);
            cases.Count(c => c.Value<bool>("accepted")).Should().BeGreaterThan(20);

            foreach (var entry in cases)
            {
                var input = entry.Value<string>("input")!;

                Accepts(input).Should().Be(entry.Value<bool>("accepted"), ProcessChaos.Escaped(input));
            }
        }

        private static bool Accepts(string input)
        {
            try
            {
                ConditionParser.Parse(input);

                return true;
            }
            catch (ExpressionRefusedException)
            {
                return false;
            }
        }

        private static string FixtureFile()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Jube.sln")))
            {
                directory = directory.Parent;
            }

            var root = directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");

            return Path.Combine(root, "Jube.App", "Vue", "src", "process", "editor", "__tests__",
                "conditionFixture.json");
        }
    }
}
