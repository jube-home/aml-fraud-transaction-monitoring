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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Service.AskJoobyConversation.Pdf;
using Jube.Service.AskJoobyConversation.Pdf.Exceptions;
using Jube.Service.AskJoobyConversation.Pdf.Models;
using Jube.Test.AskJooby.Attachments.Models;
using Xunit;

namespace Jube.Test.AskJooby.Attachments
{
    [Trait("Category", "Unit")]
    [Collection("WallClock")]
    public sealed class AskJoobyPdfExtractionGateTests
    {
        private static readonly TimeSpan shortly = TimeSpan.FromMilliseconds(50);

        private static readonly TimeSpan patiently = TimeSpan.FromSeconds(60);

        [Fact]
        public async Task TheThirdConcurrentReadIsBusyAsync()
        {
            var extractor = new BlockingPdfExtractor();
            var gate = new AskJoobyPdfExtractionGate(extractor, 2, shortly, patiently);
            var first = gate.ExtractAsync([], true, CancellationToken.None);
            var second = gate.ExtractAsync([], true, CancellationToken.None);

            var third = () => gate.ExtractAsync([], true, CancellationToken.None);

            (await third.Should().ThrowAsync<AskJoobyPdfRefusedException>()).Which.Reason
                .Should().Be(AskJoobyPdfRefusal.Busy);

            extractor.Release();
            (await first).Markdown.Should().Be("done");
            (await second).Markdown.Should().Be("done");
        }

        [Fact]
        public async Task AReadOverTheDeadlineKeepsItsSlotUntilItEndsAsync()
        {
            var extractor = new BlockingPdfExtractor();
            var gate = new AskJoobyPdfExtractionGate(extractor, 1, shortly, shortly);
            var act = () => gate.ExtractAsync([], true, CancellationToken.None);

            (await act.Should().ThrowAsync<AskJoobyPdfRefusedException>()).Which.Reason
                .Should().Be(AskJoobyPdfRefusal.TimedOut);
            (await act.Should().ThrowAsync<AskJoobyPdfRefusedException>()).Which.Reason
                .Should().Be(AskJoobyPdfRefusal.Busy);

            extractor.Release();

            var roomy = new AskJoobyPdfExtractionGate(extractor, 1, patiently, patiently);
            (await roomy.ExtractAsync([], true, CancellationToken.None)).Markdown.Should().Be("done");
            (await gate.ExtractAsync([], true, CancellationToken.None)).Markdown.Should().Be("done");
        }
    }
}
