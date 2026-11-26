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
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.BackgroundTasks.TaskStarters;
using Xunit;

namespace Jube.Test.Engine.Sanctions
{
    [Trait("Category", "Unit")]
    public sealed class SanctionsTaskStarterFailureFilterTests
    {
        [Fact]
        public void ADownloadThatTimedOutIsAFailureOfThatListWhileTheNodeIsNotStopping()
        {
            using var running = new CancellationTokenSource();

            SanctionsTaskStarter.IsFailure(new TaskCanceledException("The request timed out."), running.Token)
                .Should().BeTrue();
            SanctionsTaskStarter.IsFailure(new OperationCanceledException(), running.Token).Should().BeTrue();
        }

        [Fact]
        public void ACancellationRaisedBecauseTheNodeIsStoppingIsNotAFailureAndEndsTheLoader()
        {
            using var stopping = new CancellationTokenSource();
            stopping.Cancel();

            SanctionsTaskStarter.IsFailure(new TaskCanceledException(), stopping.Token).Should().BeFalse();
            SanctionsTaskStarter.IsFailure(new OperationCanceledException(stopping.Token), stopping.Token)
                .Should().BeFalse();
        }

        [Fact]
        public void AnyOtherExceptionIsAFailureWhetherOrNotTheNodeIsStopping()
        {
            using var stopping = new CancellationTokenSource();
            stopping.Cancel();

            SanctionsTaskStarter.IsFailure(new HttpRequestException(), stopping.Token).Should().BeTrue();
            SanctionsTaskStarter.IsFailure(new InvalidOperationException(), CancellationToken.None).Should().BeTrue();
        }
    }
}
