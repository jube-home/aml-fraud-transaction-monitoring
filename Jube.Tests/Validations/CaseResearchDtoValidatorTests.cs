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

using System.Linq;
using FluentAssertions;
using Jube.Dto.Repository.CaseResearch;
using Jube.Resources;
using Jube.Validations.Repository.CaseResearch;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Validations
{
    [Trait("Category", "Unit")]
    public sealed class CaseResearchDtoValidatorTests
    {
        private static readonly CaseResearchDtoValidator validator = new(
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance).Create(typeof(CaseResearchResources)));

        private static CaseResearchDto Research(int sources)
        {
            return new CaseResearchDto
            {
                CaseId = 1,
                Topic = "Ownership",
                Findings = "Held by a holding company.",
                Sources =
                [
                    .. Enumerable.Range(0, sources)
                        .Select(i => new CaseResearchSourceDto { Url = $"https://example.org/{i}" })
                ]
            };
        }

        [Fact]
        public void FiftySourcesAreAccepted()
        {
            validator.Validate(Research(50)).IsValid.Should().BeTrue();
        }

        [Fact]
        public void FiftyOneSourcesAreRefused()
        {
            validator.Validate(Research(51)).Errors.Select(e => e.ErrorCode)
                .Should().Equal("SourcesMaximumCount");
        }
    }
}