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

using System.IO;
using FluentAssertions;
using Jube.Process.Abstractions;
using Jube.Test.RuleParser;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessVariableNamesTests
    {
        [Fact]
        public void ThePrefixIsTheSanitisedActivityIdThenAnUnderscoreThenTheName()
        {
            ProcessVariableNames.Prefix("Activity-1.a", "outcome").Should().Be("Activity_1_a_outcome");
            ProcessVariableNames.Prefix("Review_Task", "completedBy").Should().Be("Review_Task_completedBy");
        }

        [Fact]
        public void TheBrowserMirrorAgreesOverTheSharedFixture()
        {
            var path = Path.Combine(BuilderOperatorCatalogueSnapshotTests.VueTestsDirectory(), "..",
                "..", "process", "editor", "__tests__", "processVariablePrefixFixture.json");

            var cases = (JArray)JObject.Parse(File.ReadAllText(path))["cases"]!;

            cases.Should().NotBeEmpty();

            foreach (var item in cases)
            {
                var id = item.Value<string>("id")!;

                ProcessVariableNames.Sanitise(id).Should().Be(item.Value<string>("sanitised"), $"id '{id}'");
                ProcessVariableNames.Prefix(id, "outcome").Should().Be(item.Value<string>("sanitised") + "_outcome");
            }
        }
    }
}
