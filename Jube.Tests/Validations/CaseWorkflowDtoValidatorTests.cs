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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using FluentValidation;
using Jube.Dto.Repository.CaseWorkflow;
using Jube.Resources;
using Jube.Validations.Repository.CaseWorkflow;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Validations
{
    [Trait("Category", "Unit")]
    public sealed class CaseWorkflowDtoValidatorTests
    {
        private static readonly CaseWorkflowDtoValidator validator = new(null!,
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance).Create(typeof(CaseWorkflowResources)),
            (modelId, name, _) => Task.FromResult(modelId == 7 &&
                                                  name.Equals("Amount", StringComparison.OrdinalIgnoreCase)));

        private static async Task<string[]> CodesAsync(CaseWorkflowDto dto, string property)
        {
            var result = await validator.ValidateAsync(dto, options => options.IncludeProperties(property));

            return [.. result.Errors.Select(error => error.ErrorCode)];
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Amount")]
        [InlineData("amount")]
        public async Task AnEmptyOrKnownValueFieldPassesAsync(string? valueField)
        {
            var codes = await CodesAsync(new CaseWorkflowDto { EntityAnalysisModelId = 7, ValueField = valueField },
                nameof(CaseWorkflowDto.ValueField));

            codes.Should().BeEmpty();
        }

        [Theory]
        [InlineData("Amont", 7)]
        [InlineData("Amount", 8)]
        public async Task AValueFieldThatIsNotANumericFieldOfTheModelFailsAsync(string valueField, int modelId)
        {
            var codes = await CodesAsync(
                new CaseWorkflowDto { EntityAnalysisModelId = modelId, ValueField = valueField },
                nameof(CaseWorkflowDto.ValueField));

            codes.Should().Equal("ValueFieldNotFound");
        }

        [Fact]
        public async Task AValueFieldOverOneHundredCharactersFailsAsync()
        {
            var codes = await CodesAsync(
                new CaseWorkflowDto { EntityAnalysisModelId = 7, ValueField = new string('a', 101) },
                nameof(CaseWorkflowDto.ValueField));

            codes.Should().Equal("ValueFieldMaximumLength");
        }

        [Theory]
        [InlineData(1, true)]
        [InlineData(5, true)]
        [InlineData(0, false)]
        [InlineData(6, false)]
        [InlineData(257, false)]
        public async Task TypologySeverityMustBeADefinedBandAsync(int severity, bool valid)
        {
            var codes = await CodesAsync(new CaseWorkflowDto { TypologySeverityId = severity },
                nameof(CaseWorkflowDto.TypologySeverityId));

            codes.Should().Equal(valid ? [] : ["TypologySeverityIdInvalid"]);
        }

        [Theory]
        [InlineData(30, 120, 119, false)]
        [InlineData(180, null, 120, false)]
        [InlineData(30, 120, 120, true)]
        [InlineData(null, null, 1, true)]
        [InlineData(30, 120, null, true)]
        public async Task TheResolutionTargetIsNotShorterThanAnEarlierTargetAsync(int? firstView, int? ownership,
            int? resolution, bool valid)
        {
            var codes = await CodesAsync(new CaseWorkflowDto
            {
                FirstViewTargetInterval = "n",
                FirstViewTargetValue = firstView,
                OwnershipTargetInterval = "n",
                OwnershipTargetValue = ownership,
                ResolutionTargetInterval = "n",
                ResolutionTargetValue = resolution
            }, nameof(CaseWorkflowDto.ResolutionTargetValue));

            codes.Should().Equal(valid ? [] : ["ResolutionTargetBeforeEarlierTarget"]);
        }

        [Fact]
        public async Task TheResolutionTargetIsComparedAcrossUnitsAsync()
        {
            var codes = await CodesAsync(new CaseWorkflowDto
            {
                OwnershipTargetInterval = "h",
                OwnershipTargetValue = 25,
                ResolutionTargetInterval = "d",
                ResolutionTargetValue = 1
            }, nameof(CaseWorkflowDto.ResolutionTargetValue));

            codes.Should().Equal("ResolutionTargetBeforeEarlierTarget");
        }

        [Theory]
        [InlineData("n", 525600, null)]
        [InlineData("d", 365, null)]
        [InlineData("n", 0, "FirstViewTargetValueOutOfRange")]
        [InlineData("d", 36501, "FirstViewTargetValueOutOfRange")]
        [InlineData("n", 525601, "ServiceLevelTargetOutOfRange")]
        [InlineData("d", 366, "ServiceLevelTargetOutOfRange")]
        public async Task AServiceLevelValueIsHeldToTheOldMinuteBoundsAsync(string interval, int value, string? code)
        {
            var codes = await CodesAsync(
                new CaseWorkflowDto { FirstViewTargetInterval = interval, FirstViewTargetValue = value },
                nameof(CaseWorkflowDto.FirstViewTargetValue));

            codes.Should().Equal(code is null ? [] : [code]);
        }

        [Theory]
        [InlineData("m")]
        [InlineData("s")]
        [InlineData(null)]
        public async Task AnIntervalThatIsNotOfferedIsRefusedAsync(string? interval)
        {
            var codes = await CodesAsync(
                new CaseWorkflowDto { FirstViewTargetInterval = interval, FirstViewTargetValue = 1 },
                nameof(CaseWorkflowDto.FirstViewTargetInterval));

            codes.Should().Equal("FirstViewTargetIntervalInvalid");
        }

        [Theory]
        [InlineData("d", 0, null)]
        [InlineData("m", 12, null)]
        [InlineData("d", -1, "RiskDeadlineLaneValueOutOfRange")]
        [InlineData("y", 2, "RiskDeadlineLaneDaysOutOfRange")]
        public async Task TheDeadlineNearWindowKeepsItsBoundsInDaysAsync(string interval, int value, string? code)
        {
            var codes = await CodesAsync(
                new CaseWorkflowDto { RiskDeadlineLaneInterval = interval, RiskDeadlineLaneValue = value },
                nameof(CaseWorkflowDto.RiskDeadlineLaneValue));

            codes.Should().Equal(code is null ? [] : [code]);
        }

        [Theory]
        [InlineData("h", 12, null)]
        [InlineData("y", 9, null)]
        [InlineData("y", 11, "RiskKeyHistoryHalfLifeOutOfRange")]
        public async Task TheKeyHistoryHalfLifeKeepsItsBoundsInDaysAsync(string interval, int value, string? code)
        {
            var codes = await CodesAsync(
                new CaseWorkflowDto
                    { RiskKeyHistoryHalfLifeInterval = interval, RiskKeyHistoryHalfLifeValue = value },
                nameof(CaseWorkflowDto.RiskKeyHistoryHalfLifeValue));

            codes.Should().Equal(code is null ? [] : [code]);
        }
    }
}
