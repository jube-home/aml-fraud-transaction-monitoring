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

using System.Collections.Generic;
using System.Text.Json;
using FluentAssertions;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process.Tools;
using Jube.Service.Process.Tools.Models;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessToolArgumentsTests
    {
        private static ProcessToolParameterEntry Parameter(string name, string type)
        {
            return new ProcessToolParameterEntry(name, string.Empty, type, false, []);
        }

        private static Dictionary<string, object?> Build(string type, ProcessVariable variable)
        {
            return ProcessToolArguments.Build([Parameter("p", type)],
                new Dictionary<string, ProcessVariable> { ["p"] = variable });
        }

        [Fact]
        public void TextIsCoercedToTheTypeTheToolDeclares()
        {
            Build("integer", ProcessVariable.Text(" 42 "))["p"].Should().Be(42L);
            Build("number", ProcessVariable.Text("1.5"))["p"].Should().Be(1.5);
            Build("boolean", ProcessVariable.Text("true"))["p"].Should().Be(true);
            Build("string", ProcessVariable.Text("hello"))["p"].Should().Be("hello");
            Build("string", ProcessVariable.Integer(7))["p"].Should().Be("7");
            Build("integer", ProcessVariable.Integer(7))["p"].Should().Be(7L);
        }

        [Fact]
        public void AnObjectOrArrayIsParsedFromJsonTextOrCarriedFromAJsonVariable()
        {
            var fromText = (JsonElement)Build("object", ProcessVariable.Text("{\"a\":1}"))["p"]!;
            var fromJson = (JsonElement)Build("array", ProcessVariable.Json("[1,2]"))["p"]!;

            fromText.GetProperty("a").GetInt32().Should().Be(1);
            fromJson.GetArrayLength().Should().Be(2);
        }

        [Theory]
        [InlineData("integer", "abc")]
        [InlineData("boolean", "maybe")]
        [InlineData("object", "{not json")]
        public void AValueThatIsNotOfTheDeclaredTypeIsRefusedWithoutEchoingIt(string type, string value)
        {
            var failure = Record.Exception(() => Build(type, ProcessVariable.Text(value)));

            failure.Should().BeOfType<System.ArgumentException>().Which.Message.Should().Contain("'p'")
                .And.NotContain(value);
        }

        [Fact]
        public void OnlyDeclaredParametersAreTakenAndNothingBeginningJubeEverIs()
        {
            var arguments = ProcessToolArguments.Build([Parameter("a", "string"), Parameter("jubeRunAs", "string")],
                new Dictionary<string, ProcessVariable>
                {
                    ["a"] = ProcessVariable.Text("1"),
                    ["jubeRunAs"] = ProcessVariable.Text("admin"),
                    ["other"] = ProcessVariable.Text("x")
                });

            arguments.Keys.Should().BeEquivalentTo("a");
        }
    }
}
