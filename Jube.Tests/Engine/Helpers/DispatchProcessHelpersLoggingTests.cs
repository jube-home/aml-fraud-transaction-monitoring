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

using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.BackgroundTasks.Context;
using Jube.Engine.Helpers;
using Jube.Test.Infrastructure;
using Jube.TaskCancellation;
using Xunit;

namespace Jube.Test.Engine.Helpers
{
    [Trait("Category", "Unit")]
    public sealed class DispatchProcessHelpersLoggingTests
    {
        [Fact]
        public async Task AFailedDispatchIsLoggedAtErrorEvenWhenInfoLoggingIsOffAsync()
        {
            var log = new TestLog(false);
            var context = new Context
            {
                Services =
                {
                    Log = log,
                    DynamicEnvironment = TestDynamicEnvironment.Create(),
                    TaskCoordinator = new TaskCoordinator(new CancellationTokenProvider())
                }
            };

            log.IsInfoEnabled.Should().BeFalse();

            await DispatchProcessHelpers.DispatchProcessAsync(context, null!);

            log.Entries.Should().ContainSingle(e => e.Level == "ERROR" && e.Message.Contains("DispatchProcessAsync"));
        }
    }
}