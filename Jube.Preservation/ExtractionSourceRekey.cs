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

namespace Jube.Preservation
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Data.Context;
    using Data.Helpers;
    using Data.Query.GetCaseFieldCatalogueByEntityAnalysisModelIdQuery;
    using Dto.Options;
    using LinqToDB;
    using LinqToDB.Async;

    internal static class ExtractionSourceRekey
    {
        public static async Task ApplyAsync(DbContext dbContext, IReadOnlyList<int> entityAnalysisModelIds,
            int importId, IReadOnlyList<Dictionary<Guid, Guid>> entityRekeys,
            Dictionary<Guid, Guid> inlineScriptRekey, CancellationToken token)
        {
            var entities = entityRekeys.SelectMany(rekey => rekey).DistinctBy(pair => pair.Key)
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            var previousByCurrent = entities.DistinctBy(pair => pair.Value)
                .ToDictionary(pair => pair.Value, pair => pair.Key);

            foreach (var entityAnalysisModelId in entityAnalysisModelIds)
            {
                var map = new Dictionary<Guid, Guid>(entities);

                foreach (var field in await new GetCaseFieldCatalogueByEntityAnalysisModelIdQuery(dbContext)
                             .ExecuteAsync(entityAnalysisModelId, token).ConfigureAwait(false))
                {
                    if (field.OwnerGuid.HasValue
                        && previousByCurrent.TryGetValue(field.OwnerGuid.Value, out var previousOwner))
                    {
                        map.TryAdd(InlineScriptPropertyGuid.Of(previousOwner, field.OwnerSuffix), field.Guid);
                    }

                    if (field.Kind != CaseFieldSourceKind.EntityAnalysisModelInlineScript)
                    {
                        continue;
                    }

                    var propertyName = field.Id[(field.Id.IndexOf('.') + 1)..];

                    foreach (var (previousScript, currentScript) in inlineScriptRekey)
                    {
                        if (InlineScriptPropertyGuid.Of(currentScript, propertyName) == field.Guid)
                        {
                            map.TryAdd(InlineScriptPropertyGuid.Of(previousScript, propertyName), field.Guid);
                        }
                    }
                }

                var extractions = await dbContext.CaseWorkflowXPath
                    .Where(w => w.CaseWorkflow.EntityAnalysisModelId == entityAnalysisModelId
                                && w.ImportId == importId && w.SourceGuid != null)
                    .Select(w => new { w.Id, w.SourceGuid })
                    .ToListAsync(token).ConfigureAwait(false);

                foreach (var extraction in extractions)
                {
                    if (map.TryGetValue(extraction.SourceGuid!.Value, out var current))
                    {
                        await dbContext.CaseWorkflowXPath.Where(w => w.Id == extraction.Id)
                            .Set(w => w.SourceGuid, current)
                            .UpdateAsync(token).ConfigureAwait(false);
                    }
                }
            }
        }
    }
}
