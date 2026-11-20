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
using Jube.AskJooby.Resume;
using Xunit;

namespace Jube.Test.AskJooby.Resume
{
    [Trait("Category", "AskJooby")]
    public sealed class ContinuationPhraseTests
    {
        [Theory]
        [InlineData("continue")]
        [InlineData("Continue.")]
        [InlineData("please carry on")]
        [InlineData("Keep going!")]
        [InlineData("go on please")]
        [InlineData("ok pick up where you left off")]
        [InlineData("  RESUME  ")]
        public void RecognisesAShortContinuationRequest(string text)
        {
            ContinuationPhrase.IsContinuation(text).Should().BeTrue();
        }

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        [InlineData("continue the analysis of the model risk scores by tenant and also add the counts")]
        [InlineData("yes do that")]
        [InlineData("how do I continue a case")]
        [InlineData("what is a continuation")]
        public void DoesNotTreatARealQuestionAsAContinuation(string? text)
        {
            ContinuationPhrase.IsContinuation(text).Should().BeFalse();
        }
    }
}
