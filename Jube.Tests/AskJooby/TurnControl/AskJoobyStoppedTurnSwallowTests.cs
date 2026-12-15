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
using System.Text.RegularExpressions;
using FluentAssertions;
using Xunit;

namespace Jube.Test.AskJooby.TurnControl
{
    [Trait("Category", "Unit")]
    public sealed class AskJoobyStoppedTurnSwallowTests
    {
        private static string Body()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Jube.Data", "Jube.Data.csproj")))
            {
                directory = directory.Parent;
            }

            var source = File.ReadAllText(Path.Combine(directory!.FullName, "Jube.Service", "AskJoobyConversation",
                "AskJoobyConversationService.cs"));

            var start = source.IndexOf("Task<GovernedMove> MoveNextGovernedAsync(", StringComparison.Ordinal);
            start.Should().BeGreaterThan(-1);
            var end = source.IndexOf("private async Task CloseRootRunBestEffortAsync(", start,
                StringComparison.Ordinal);

            return source[start..end];
        }

        [Fact]
        public void AStoppedTurnWhoseStreamFailsToEndCleanlyIsLoggedNotSwallowed()
        {
            var body = Body();

            Regex.IsMatch(body, @"catch\s*\(Exception\)\s*\{\s*\}").Should().BeFalse();
            body.Should().Contain("catch (Exception ex)").And.Contain("log.Warn(");
        }

        [Fact]
        public void ACancellationOfTheAbandonedMoveRemainsTheExpectedQuietOutcome()
        {
            Regex.IsMatch(Body(), @"catch\s*\(OperationCanceledException\)\s*\{\s*\}").Should().BeTrue();
        }
    }
}