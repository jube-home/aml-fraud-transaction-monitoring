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

using FluentValidation;
using Jube.Data.Repository;
using Jube.Dto.Repository.VisualisationRegistryDatasource;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.Repository.VisualisationRegistryDatasource
{
    public sealed class
        VisualisationRegistryDatasourceLayoutDtoValidator : AbstractValidator<VisualisationRegistryDatasourceLayoutDto>
    {
        public const int MaxTiles = 200;

        private static T? Maybe<T>(T? value) where T : class
        {
            return value;
        }

        public VisualisationRegistryDatasourceLayoutDtoValidator(
            VisualisationRegistryRepository visualisationRegistryRepository,
            IStringLocalizer localiser)
        {
            RuleFor(p => p.VisualisationRegistryId)
                .Cascade(CascadeMode.Stop)
                .GreaterThan(0)
                .WithMessage(_ => localiser[VisualisationRegistryDatasourceResources.VisualisationRegistryIdInvalid])
                .WithErrorCode("VisualisationRegistryIdInvalid")
                .MustAsync(async (visualisationRegistryId, cancellation) =>
                {
                    var registry = await visualisationRegistryRepository
                        .GetByIdAsync(visualisationRegistryId, cancellation).ConfigureAwait(false);

                    return registry != null;
                })
                .WithMessage(_ => localiser[VisualisationRegistryDatasourceResources.VisualisationRegistryIdInvalid])
                .WithErrorCode("VisualisationRegistryIdInvalid");

            RuleFor(p => p.Tiles)
                .Must(tiles => tiles is { Count: >= 1 and <= MaxTiles }
                               && tiles.All(t => Maybe(t) is not null)
                               && tiles.Select(t => t.Id).Distinct().Count() == tiles.Count)
                .WithMessage(_ => localiser[VisualisationRegistryDatasourceResources.LayoutTilesInvalid])
                .WithErrorCode("LayoutTilesInvalid");

            RuleForEach(p => p.Tiles)
                .Must(t => Maybe(t) is null || t.Id > 0)
                .WithMessage(_ => localiser[VisualisationRegistryDatasourceResources.LayoutTilesInvalid])
                .WithErrorCode("LayoutTilesInvalid")
                .Must(t => Maybe(t) is null || t.Priority >= 0)
                .WithMessage(_ => localiser[VisualisationRegistryDatasourceResources.PriorityRange])
                .WithErrorCode("PriorityRange")
                .Must(t => Maybe(t) is null || t.ColumnSpan >= 0)
                .WithMessage(_ => localiser[VisualisationRegistryDatasourceResources.ColumnSpanRange])
                .WithErrorCode("ColumnSpanRange")
                .Must(t => Maybe(t) is null || t.RowSpan >= 0)
                .WithMessage(_ => localiser[VisualisationRegistryDatasourceResources.RowSpanRange])
                .WithErrorCode("RowSpanRange")
                .Must(t => Maybe(t) is null ||
                           t.ColumnStart is >= 0 and <= VisualisationRegistryDatasourceDtoValidator.MaxPlacement)
                .WithMessage(_ => localiser[VisualisationRegistryDatasourceResources.ColumnStartRange])
                .WithErrorCode("ColumnStartRange")
                .Must(t => Maybe(t) is null ||
                           t.RowStart is >= 0 and <= VisualisationRegistryDatasourceDtoValidator.MaxPlacement)
                .WithMessage(_ => localiser[VisualisationRegistryDatasourceResources.RowStartRange])
                .WithErrorCode("RowStartRange");
        }
    }
}