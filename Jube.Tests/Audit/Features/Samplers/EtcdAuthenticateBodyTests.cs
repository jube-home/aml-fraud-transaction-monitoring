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
using Jube.Engine.BackgroundTasks.TaskStarters.Metrics;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Audit.Features.Samplers
{
    [Trait("Category", "Unit")]
    public sealed class EtcdAuthenticateBodyTests
    {
        [Theory]
        [InlineData("root", "plain")]
        [InlineData("root", "pa\"ss\\word")]
        [InlineData("ro\"ot", "line\nbreak\ttab")]
        [InlineData("root", "\",\"name\":\"admin")]
        [InlineData("root", "unicode é中")]
        public void TheBodyIsValidJsonCarryingTheNameAndPasswordExactly(string username, string password)
        {
            var body = JObject.Parse(EtcdAuthenticateBody.Create(username, password));

            body.Properties().Should().HaveCount(2);
            ((string)body["name"]!).Should().Be(username);
            ((string)body["password"]!).Should().Be(password);
        }
    }
}
