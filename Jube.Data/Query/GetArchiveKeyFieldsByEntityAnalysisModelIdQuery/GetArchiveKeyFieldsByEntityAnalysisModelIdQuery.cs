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

namespace Jube.Data.Query.GetArchiveKeyFieldsByEntityAnalysisModelIdQuery
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using ArchiveKeyLookup;
    using Context;
    using Dto.Options;
    using Helpers;
    using LinqToDB.Async;

    public class GetArchiveKeyFieldsByEntityAnalysisModelIdQuery(DbContext dbContext)
    {
        public async Task<List<ArchiveKeyField>> ExecuteAsync(int entityAnalysisModelId,
            CancellationToken token = default)
        {
            var fields = new List<ArchiveKeyField>();

            var requestXPaths = await dbContext.EntityAnalysisModelRequestXpath
                .Where(x => x.EntityAnalysisModelId == entityAnalysisModelId && x.Active == 1
                                                                             && (x.Deleted == null || x.Deleted == 0) &&
                                                                             x.Name != null)
                .OrderBy(x => x.Id)
                .Select(x => new { x.Guid, x.Name, x.DataTypeId, x.ReportTable, x.EncryptionId })
                .ToListAsync(token).ConfigureAwait(false);

            fields.AddRange(requestXPaths.Select(x => ArchiveKeyField.Of(
                ArchiveKeySourceKind.EntityAnalysisModelRequestXPath, x.Guid, x.Name, x.DataTypeId,
                x.ReportTable == 1, x.EncryptionId)));

            var model = await dbContext.EntityAnalysisModel.Where(m => m.Id == entityAnalysisModelId)
                .Select(m => new { m.Guid, m.EntryName, m.ReferenceDateName }).FirstOrDefaultAsync(token)
                .ConfigureAwait(false);

            var taken = new HashSet<string>(fields.Select(f => f.Name), StringComparer.Ordinal);

            if (model is not null && !string.IsNullOrEmpty(model.EntryName))
            {
                if (taken.Add(model.EntryName))
                {
                    fields.Add(ArchiveKeyField.ForEntryKey(model.Guid, model.EntryName));
                }
            }

            if (model is not null && !string.IsNullOrEmpty(model.ReferenceDateName))
            {
                taken.Add(model.ReferenceDateName);
            }

            // ReSharper disable once ForeachCanBeConvertedToQueryUsingAnotherGetEnumerator, LoopCanBeConvertedToQuery
            foreach (var inlineFunction in await dbContext.EntityAnalysisModelInlineFunction
                         .Where(x => x.EntityAnalysisModelId == entityAnalysisModelId && x.Active == 1
                             && (x.Deleted == null || x.Deleted == 0) && x.Name != null)
                         .OrderBy(x => x.Id).Select(x => new { x.Guid, x.Name, x.ReturnDataTypeId, x.ReportTable })
                         .ToListAsync(token).ConfigureAwait(false))
            {
                if (taken.Add(ArchiveKeyKindDescriptor.KeyOf(inlineFunction.Name)))
                {
                    fields.Add(ArchiveKeyField.Of(ArchiveKeySourceKind.EntityAnalysisModelInlineFunction,
                        inlineFunction.Guid, inlineFunction.Name, inlineFunction.ReturnDataTypeId,
                        inlineFunction.ReportTable == 1, null));
                }
            }

            var inlineScripts = await dbContext.EntityAnalysisModelInlineScript
                .Where(x => x.EntityAnalysisModelId == entityAnalysisModelId && x.Active == 1
                                                                             && (x.Deleted == null || x.Deleted == 0))
                .OrderBy(x => x.Id)
                .Select(x => new
                {
                    x.Guid, x.EntityAnalysisInlineScript.Code, x.EntityAnalysisInlineScript.LanguageId
                })
                .ToListAsync(token).ConfigureAwait(false);

            foreach (var inlineScript in inlineScripts.Where(x => !string.IsNullOrWhiteSpace(x.Code)))
            {
                foreach (var (name, property) in SyntaxTreeHelpers.GetPublicProperties(inlineScript.Code,
                             inlineScript.LanguageId == 2))
                {
                    if (taken.Add(name))
                    {
                        fields.Add(ArchiveKeyField.Of(ArchiveKeySourceKind.EntityAnalysisModelInlineScript,
                            InlineScriptPropertyGuid.Of(inlineScript.Guid, name), name, property.DataTypeId,
                            property.ReportTable, null));
                    }
                }
            }

            fields.AddRange((await dbContext.EntityAnalysisModelAbstractionRule
                    .Where(x => x.EntityAnalysisModelId == entityAnalysisModelId && x.Active == 1
                        && (x.Deleted == null || x.Deleted == 0) && x.Name != null)
                    .OrderBy(x => x.Id).Select(x => new { x.Guid, x.Name, x.ReportTable })
                    .ToListAsync(token).ConfigureAwait(false))
                .Select(x => ArchiveKeyField.Of(ArchiveKeySourceKind.EntityAnalysisModelAbstractionRule, x.Guid,
                    x.Name, null, x.ReportTable == 1, null)));

            fields.AddRange((await dbContext.EntityAnalysisModelTtlCounter
                    .Where(x => x.EntityAnalysisModelId == entityAnalysisModelId && x.Active == 1
                        && (x.Deleted == null || x.Deleted == 0) && x.Name != null)
                    .OrderBy(x => x.Id).Select(x => new { x.Guid, x.Name, x.ReportTable })
                    .ToListAsync(token).ConfigureAwait(false))
                .Select(x => ArchiveKeyField.Of(ArchiveKeySourceKind.EntityAnalysisModelTtlCounter, x.Guid,
                    x.Name, null, x.ReportTable == 1, null)));

            fields.AddRange((await dbContext.EntityAnalysisModelAbstractionCalculation
                    .Where(x => x.EntityAnalysisModelId == entityAnalysisModelId && x.Active == 1
                        && (x.Deleted == null || x.Deleted == 0) && x.Name != null)
                    .OrderBy(x => x.Id).Select(x => new { x.Guid, x.Name, x.ReportTable })
                    .ToListAsync(token).ConfigureAwait(false))
                .Select(x => ArchiveKeyField.Of(ArchiveKeySourceKind.EntityAnalysisModelAbstractionCalculation,
                    x.Guid, x.Name, null, x.ReportTable == 1, null)));

            fields.AddRange((await dbContext.EntityAnalysisModelHttpAdaptation
                    .Where(x => x.EntityAnalysisModelId == entityAnalysisModelId && x.Active == 1
                        && (x.Deleted == null || x.Deleted == 0) && x.Name != null)
                    .OrderBy(x => x.Id).Select(x => new { x.Guid, x.Name, x.ReportTable })
                    .ToListAsync(token).ConfigureAwait(false))
                .Select(x => ArchiveKeyField.Of(ArchiveKeySourceKind.EntityAnalysisModelHttpAdaptation, x.Guid,
                    x.Name, null, x.ReportTable == 1, null)));

            fields.AddRange((await dbContext.EntityAnalysisModelActivationRule
                    .Where(x => x.EntityAnalysisModelId == entityAnalysisModelId && x.Active == 1
                        && (x.Deleted == null || x.Deleted == 0) && x.Name != null)
                    .OrderBy(x => x.Id).Select(x => new { x.Guid, x.Name, x.ReportTable })
                    .ToListAsync(token).ConfigureAwait(false))
                .Select(x => ArchiveKeyField.Of(ArchiveKeySourceKind.EntityAnalysisModelActivationRule, x.Guid,
                    x.Name, null, x.ReportTable == 1, null)));

            return fields;
        }
    }
}