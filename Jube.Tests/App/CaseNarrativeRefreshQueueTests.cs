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

using Jube.BackgroundJobs;
using FluentAssertions;
using Jube.App.Code;
using Jube.Test.Infrastructure;
using log4net.Core;
using Xunit;

namespace Jube.Test.App
{
    [Trait("Category", "Unit")]
    public sealed class CaseNarrativeRefreshQueueTests
    {
        [Fact]
        public void ARejectionBecauseTheQueueIsFullLeavesAWarnAndADuplicateDoesNot()
        {
            using var capture = new Log4NetCapture(typeof(CaseNarrativeRefreshQueue), Level.Warn);
            var queue = new CaseNarrativeRefreshQueue(new BackgroundJobRegistry());

            for (var caseId = 1; caseId <= 200; caseId++)
            {
                queue.TryEnqueue(caseId).Should().BeTrue();
            }

            queue.TryEnqueue(1).Should().BeFalse("it is already pending");
            capture.At(Level.Warn).Should().BeEmpty("a duplicate is not a drop");

            queue.TryEnqueue(201).Should().BeFalse("the bounded queue is full");

            capture.At(Level.Warn).Should().ContainSingle()
                .Which.RenderedMessage.Should().Contain("200").And.Contain("201");

            queue.TryEnqueue(202).Should().BeFalse();
            capture.At(Level.Warn).Should().ContainSingle("the line is throttled");
        }
    }
}
