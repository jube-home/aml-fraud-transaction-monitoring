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
using FluentValidation;
using Jube.Dto.Repository.CaseWorkflowChecklistItem;
using Jube.Dto.Repository.CaseWorkflowStatus;
using Jube.Dto.Repository.GraphRegistry;
using Jube.Dto.Repository.GraphRegistryEdge;
using Jube.Resources;
using Jube.Validations.Repository.CaseWorkflowChecklistItem;
using Jube.Validations.Repository.CaseWorkflowStatus;
using Jube.Validations.Repository.GraphRegistry;
using Jube.Validations.Repository.GraphRegistryEdge;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Validations
{
    [Trait("Category", "Unit")]
    public sealed class DurationValidatorTests
    {
        private static IStringLocalizer Localiser<T>()
        {
            return new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance).Create(typeof(T));
        }

        private static async Task<string[]> CodesAsync<T>(IValidator<T> validator, T dto, params string[] properties)
        {
            var result = await validator.ValidateAsync(
                ValidationContext<T>.CreateWithOptions(dto, options => options.IncludeProperties(properties)));

            return [.. System.Linq.Enumerable.Select(result.Errors, error => error.ErrorCode)];
        }

        [Theory]
        [InlineData("h", 4, null)]
        [InlineData("m", 4, "MaxDwellIntervalInvalid")]
        [InlineData("h", 0, "MaxDwellValueOutOfRange")]
        [InlineData("h", 876001, "MaxDwellValueOutOfRange")]
        [InlineData("d", 366, "MaxDwellMinutesOutOfRange")]
        public async Task TheStatusDwellPairIsCheckedAsync(string interval, int value, string? code)
        {
            var validator = new CaseWorkflowStatusDtoValidator(null!, Localiser<CaseWorkflowStatusResources>());

            var codes = await CodesAsync(validator,
                new CaseWorkflowStatusDto { MaxDwellInterval = interval, MaxDwellValue = value },
                nameof(CaseWorkflowStatusDto.MaxDwellInterval), nameof(CaseWorkflowStatusDto.MaxDwellValue));

            codes.Should().Equal(code is null ? [] : [code]);
        }

        [Theory]
        [InlineData("n", 60, null)]
        [InlineData("y", 1, "SlaIntervalInvalid")]
        [InlineData("n", 0, "SlaValueOutOfRange")]
        [InlineData("d", 36501, "SlaValueOutOfRange")]
        public async Task TheChecklistSlaPairIsCheckedAsync(string interval, int value, string? code)
        {
            var validator = new CaseWorkflowChecklistItemDtoValidator(null!,
                Localiser<CaseWorkflowChecklistItemResources>());

            var codes = await CodesAsync(validator,
                new CaseWorkflowChecklistItemDto { SlaInterval = interval, SlaValue = value },
                nameof(CaseWorkflowChecklistItemDto.SlaInterval), nameof(CaseWorkflowChecklistItemDto.SlaValue));

            codes.Should().Equal(code is null ? [] : [code]);
        }

        [Theory]
        [InlineData("d", 30, null)]
        [InlineData("y", 10, null)]
        [InlineData("h", 5, "DefaultWindowIntervalInvalid")]
        [InlineData("d", 0, "DefaultWindowValueOutOfRange")]
        [InlineData("y", 11, "DefaultWindowDaysOutOfRange")]
        [InlineData("d", null, "DefaultWindowDaysOutOfRange")]
        public async Task TheGraphWindowPairIsCheckedAndRequiredAsync(string interval, int? value, string? code)
        {
            var validator = new GraphRegistryDtoValidator(null!, Localiser<GraphRegistryResources>());

            var codes = await CodesAsync(validator,
                new GraphRegistryDto { DefaultWindowInterval = interval, DefaultWindowValue = value },
                nameof(GraphRegistryDto.DefaultWindowInterval), nameof(GraphRegistryDto.DefaultWindowValue));

            codes.Should().Equal(code is null ? [] : [code]);
        }

        [Theory]
        [InlineData("m", 3, null)]
        [InlineData("n", 5, "HalfLifeIntervalInvalid")]
        [InlineData("d", 0, "HalfLifeValueOutOfRange")]
        [InlineData("d", 3651, "HalfLifeOutOfRange")]
        [InlineData("d", null, "HalfLifeOutOfRange")]
        public async Task TheEdgeHalfLifePairIsCheckedAndRequiredAsync(string interval, int? value, string? code)
        {
            var validator = new GraphRegistryEdgeDtoValidator(null!, null!, null!, 1,
                Localiser<GraphRegistryEdgeResources>());

            var codes = await CodesAsync(validator,
                new GraphRegistryEdgeDto { HalfLifeInterval = interval, HalfLifeValue = value },
                nameof(GraphRegistryEdgeDto.HalfLifeInterval), nameof(GraphRegistryEdgeDto.HalfLifeValue));

            codes.Should().Equal(code is null ? [] : [code]);
        }
    }
}
