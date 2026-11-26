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

namespace Jube.Data.Query.GetEntityAnalysisPotentialMultiPartStringNamesQuery
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using Helpers;
    using LinqToDB;
    using LinqToDB.Async;

    public class GetEntityAnalysisPotentialMultiPartStringNamesQuery
    {
        private readonly DbContext dbContext;
        private readonly int tenantRegistryId;

        public GetEntityAnalysisPotentialMultiPartStringNamesQuery(DbContext dbContext, string userName)
        {
            this.dbContext = dbContext;

            tenantRegistryId = this.dbContext.UserInTenant.Where(w => w.User == userName)
                .Select(s => s.TenantRegistryId).FirstOrDefault();
        }

        public async Task<IEnumerable<string>> ExecuteAsync(Guid entityAnalysisModelGuid,
            CancellationToken token = default)
        {
            var names = await dbContext.EntityAnalysisModelRequestXpath
                .Where(w => w.EntityAnalysisModel.Guid == entityAnalysisModelGuid
                            && w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                            && (w.EntityAnalysisModel.Deleted == 0 || w.EntityAnalysisModel.Deleted == null)
                            && (w.Deleted == 0 || w.Deleted == null)
                            && (w.DataTypeId == 1 || w.DataTypeId == 8)
                            && w.Active == 1)
                .Select(s => s.Name)
                .Union(dbContext.EntityAnalysisModelInlineFunction
                    .Where(w => w.EntityAnalysisModel.Guid == entityAnalysisModelGuid
                                && w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                                && (w.EntityAnalysisModel.Deleted == 0 || w.EntityAnalysisModel.Deleted == null)
                                && (w.Deleted == 0 || w.Deleted == null)
                                && w.ReturnDataTypeId == 1
                                && w.Active == 1)
                    .Select(s => s.Name)).OrderBy(s => s).ToListAsync(token);

            var scripts = await dbContext.EntityAnalysisModelInlineScript
                .Where(w => w.EntityAnalysisModel.Guid == entityAnalysisModelGuid
                            && w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                            && (w.EntityAnalysisModel.Deleted == 0 || w.EntityAnalysisModel.Deleted == null)
                            && (w.Deleted == 0 || w.Deleted == null)
                            && w.Active == 1)
                .OrderBy(w => w.Id)
                .Select(s => new { s.EntityAnalysisInlineScript.Code, s.EntityAnalysisInlineScript.LanguageId })
                .ToListAsync(token);

            return WithInlineScriptStringProperties(names, [.. scripts.Select(s => (s.Code, s.LanguageId))]);
        }

        public async Task<IEnumerable<string>> ExecuteAsync(int entityAnalysisModelId,
            CancellationToken token = default)
        {
            var names = await dbContext.EntityAnalysisModelRequestXpath
                .Where(w => w.EntityAnalysisModelId == entityAnalysisModelId
                            && w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                            && (w.EntityAnalysisModel.Deleted == 0 || w.EntityAnalysisModel.Deleted == null)
                            && (w.Deleted == 0 || w.Deleted == null)
                            && (w.DataTypeId == 1 || w.DataTypeId == 8)
                            && w.Active == 1)
                .Select(s => s.Name)
                .Union(dbContext.EntityAnalysisModelInlineFunction
                    .Where(w => w.EntityAnalysisModelId == entityAnalysisModelId
                                && w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                                && (w.EntityAnalysisModel.Deleted == 0 || w.EntityAnalysisModel.Deleted == null)
                                && (w.Deleted == 0 || w.Deleted == null)
                                && w.ReturnDataTypeId == 1
                                && w.Active == 1)
                    .Select(s => s.Name)).OrderBy(s => s).ToListAsync(token);

            var scripts = await dbContext.EntityAnalysisModelInlineScript
                .Where(w => w.EntityAnalysisModelId == entityAnalysisModelId
                            && w.EntityAnalysisModel.TenantRegistryId == tenantRegistryId
                            && (w.EntityAnalysisModel.Deleted == 0 || w.EntityAnalysisModel.Deleted == null)
                            && (w.Deleted == 0 || w.Deleted == null)
                            && w.Active == 1)
                .OrderBy(w => w.Id)
                .Select(s => new { s.EntityAnalysisInlineScript.Code, s.EntityAnalysisInlineScript.LanguageId })
                .ToListAsync(token);

            return WithInlineScriptStringProperties(names, [.. scripts.Select(s => (s.Code, s.LanguageId))]);
        }

        private static List<string> WithInlineScriptStringProperties(List<string> names,
            List<(string Code, byte? LanguageId)> scripts)
        {
            var properties = scripts
                .Where(s => !string.IsNullOrWhiteSpace(s.Code))
                .SelectMany(s => SyntaxTreeHelpers.GetPublicProperties(s.Code, s.LanguageId == 2))
                .Where(p => p.Value.DataTypeId == 1)
                .Select(p => p.Key)
                .Where(name => !names.Contains(name, StringComparer.Ordinal))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            return properties.Count == 0
                ? names
                : [.. names.Concat(properties).OrderBy(name => name, StringComparer.Ordinal)];
        }
    }
}