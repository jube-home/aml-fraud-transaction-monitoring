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
using Jube.Cache.Orchestrator.Topology;
using Xunit;

namespace Jube.Test.Cache.Orchestrator
{
    [Trait("Category", "Unit")]
    public sealed class RespAdminConnectionTests
    {
        [Theory]
        [InlineData("a:6379,b:6379,password=p,$CLUSTER=", "a:6379,b:6379,password=p")]
        [InlineData("a:6379,$cluster=,$INFO=,abortConnect=false", "a:6379,abortConnect=false")]
        [InlineData("a:6379,$CONFIG=,$REPLICAOF=renamed", "a:6379,$CONFIG=,$REPLICAOF=renamed")]
        public void CommandsTheOrchestratorNeedsAreNotLeftDisabled(string connectionString, string expected)
        {
            var options = RespAdminConnection.WithoutDisabledCommands(connectionString);

            options.Should().Be(expected);
        }
    }
}
