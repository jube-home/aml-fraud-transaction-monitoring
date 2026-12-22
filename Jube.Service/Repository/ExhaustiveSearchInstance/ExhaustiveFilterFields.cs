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

using System.Text.Json;
using Jube.Analytics.Datasets.Models;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQuery;
using Jube.Data.Repository;
using Jube.Dto.ExhaustiveSearchInstance;
using Jube.Dto.Query.Completions;
using Jube.Engine.Exhaustive.Utilities.QueryBuilder;
using Jube.Service.Query.Completions;

namespace Jube.Service.Repository.ExhaustiveSearchInstance
{
    internal sealed class ExhaustiveFilterFields(DbContext dbContext, int tenantRegistryId)
    {
        private const int UploadedDataSource = 2;
        private const int ReportingParseTypeId = 6;

        private static readonly HashSet<string> dataTypes = new(StringComparer.Ordinal)
        {
            "string", "integer", "double", "boolean"
        };

        public async Task<IReadOnlyList<CompletionSqlField>> ResolveAsync(ExhaustiveSearchInstanceDto dto,
            CancellationToken token)
        {
            var completions = dto.DataSourceId == UploadedDataSource &&
                              dto.ExhaustiveInstanceCsvId.HasValue != dto.ExhaustiveInstanceJsonId.HasValue
                ? await DatasetCompletionsAsync(dto, token).ConfigureAwait(false)
                : await ModelCompletionsAsync(dto.EntityAnalysisModelId, token).ConfigureAwait(false);

            return ToFields(completions);
        }

        internal static IReadOnlyList<CompletionSqlField> ToFields(IEnumerable<CompletionsDto> completions)
        {
            return
            [
                .. completions
                    .Where(completion => completion.DataType is { } dataType && dataTypes.Contains(dataType))
                    .DistinctBy(completion => completion.Name)
                    .Select(completion =>
                        new CompletionSqlField(completion.Name, completion.Field, completion.DataType))
            ];
        }

        private async Task<List<CompletionsDto>> DatasetCompletionsAsync(ExhaustiveSearchInstanceDto dto,
            CancellationToken token)
        {
            var reference = dto.ExhaustiveInstanceCsvId is { } csv
                ? new DatasetReference(DatasetKind.Csv, csv)
                : new DatasetReference(DatasetKind.Json, dto.ExhaustiveInstanceJsonId.GetValueOrDefault());

            var dataset = await new ExhaustiveInstanceDatasetRepository(dbContext, tenantRegistryId)
                .GetConfirmedAsync(reference, token).ConfigureAwait(false);

            if (dataset is null || string.IsNullOrWhiteSpace(dataset.ColumnsJson))
            {
                return [];
            }

            return CompletionsMapper.ToDatasetDtos(
                JsonSerializer.Deserialize<List<DatasetColumnDefinition>>(dataset.ColumnsJson) ?? []);
        }

        private async Task<List<CompletionsDto>> ModelCompletionsAsync(int entityAnalysisModelId,
            CancellationToken token)
        {
            var query = new GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQuery(dbContext,
                tenantRegistryId);

            return CompletionsMapper.ToDtos(await query
                .ExecuteAsync(entityAnalysisModelId, ReportingParseTypeId, true, token).ConfigureAwait(false));
        }
    }
}