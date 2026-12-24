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

namespace Jube.Data.Query.GetCaseWorkflowXPathByCaseWorkflowIdQuery
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using Dto.Options;
    using Extraction;
    using GetCaseFieldCatalogueByEntityAnalysisModelIdQuery;
    using GetCaseFieldCatalogueByEntityAnalysisModelIdQuery.Models;
    using LinqToDB.Async;
    using Models;

    public class GetCaseWorkflowXPathByCaseWorkflowIdQuery
    {
        private readonly DbContext dbContext;
        private readonly int tenantRegistryId;
        private readonly string userName;

        public GetCaseWorkflowXPathByCaseWorkflowIdQuery(DbContext dbContext, string userName)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            tenantRegistryId = this.dbContext.UserInTenant.Where(w => w.User == userName)
                .Select(s => s.TenantRegistryId).FirstOrDefault();
        }

        public async Task<IEnumerable<GetCaseWorkflowXPathByCaseWorkflowIdQueryDto>> ExecuteAsync(Guid caseWorkflowGuid,
            CancellationToken token = default)
        {
            var rows = await dbContext.CaseWorkflowXPath
                .Where(w => w.CaseWorkflow.Guid == caseWorkflowGuid)
                .Where(w => w.CaseWorkflow.Deleted == 0 || w.CaseWorkflow.Deleted == null)
                .Where(w => w.CaseWorkflow.EntityAnalysisModel.Deleted == 0 ||
                            w.CaseWorkflow.EntityAnalysisModel.Deleted == null)
                .Where(w => w.Active == 1 && (w.Deleted == 0 || w.Deleted == null))
                .Where(w => w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == tenantRegistryId)
                .Where(w =>
                    dbContext.CaseWorkflowXPathRole
                        .Where(r => r.CaseWorkflowXPathGuid == w.Guid
                                    && (r.Deleted == 0 || r.Deleted == null))
                        .Any(r => dbContext.RoleRegistry
                            .Where(rr => rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                            .Any(rr => dbContext.UserRegistry
                                .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName))))
                .Where(w =>
                    dbContext.CaseWorkflowRole
                        .Where(r => r.CaseWorkflowGuid == w.CaseWorkflow.Guid
                                    && (r.Deleted == 0 || r.Deleted == null))
                        .Any(r => dbContext.RoleRegistry
                            .Where(rr => rr.Guid == r.RoleRegistryGuid && (rr.Deleted == 0 || rr.Deleted == null))
                            .Any(rr => dbContext.UserRegistry
                                .Any(u => u.RoleRegistryGuid == rr.Guid && u.Name == userName)))
                )
                .Select(s => new
                {
                    s.Name,
                    s.XPath,
                    s.Drill,
                    s.SourceKindId,
                    s.SourceGuid,
                    s.SourceMemberId,
                    s.CompositionKindId,
                    s.Composition,
                    s.CaseWorkflow.EntityAnalysisModelId,
                    ConditionalRegularExpressionFormatting = s.ConditionalRegularExpressionFormatting == 1,
                    s.ConditionalFormatForeColor,
                    s.ConditionalFormatBackColor,
                    s.RegularExpression,
                    ForeRowColorScope = s.ForeRowColorScope == 1,
                    BackRowColorScope = s.BackRowColorScope == 1,
                    s.BoldLineFormatForeColor,
                    s.BoldLineFormatBackColor,
                    BoldLineMatched = s.BoldLineMatched == 1,
                    s.RoleId,
                    Segment = s.Segment == 1
                })
                .ToListAsync(token);

            var modelId = rows.Select(r => r.EntityAnalysisModelId).FirstOrDefault(id => id.HasValue);

            if (modelId is null)
            {
                return [];
            }

            var catalogue = await new GetCaseFieldCatalogueByEntityAnalysisModelIdQuery(dbContext)
                .ExecuteAsync(modelId.Value, token).ConfigureAwait(false);
            var fields = catalogue.GroupBy(f => (f.Guid, f.Member))
                .ToDictionary(g => g.Key, g => g.First());
            var byId = ExtractionExpression.ById(catalogue);

            return
            [
                .. rows
                    .Select(s =>
                    {
                        var dto = s.CompositionKindId != 0
                            ? Composed(ExtractionExpression.Compose((CompositionKind)s.CompositionKindId, s.Composition,
                                byId))
                            : s.SourceGuid.HasValue &&
                              fields.TryGetValue((s.SourceGuid.Value, (ExtractionSourceMember)s.SourceMemberId),
                                  out var field)
                                ? Single(field)
                                : s.SourceGuid is null
                                    ? LegacyCaseWorkflowXPath.ToDto(s.Name, s.XPath, s.Drill)
                                    : null;

                        if (dto is null)
                        {
                            return null;
                        }

                        dto.Name = s.Name;
                        dto.ConditionalRegularExpressionFormatting = s.ConditionalRegularExpressionFormatting;
                        dto.ConditionalFormatForeColor = s.ConditionalFormatForeColor;
                        dto.ConditionalFormatBackColor = s.ConditionalFormatBackColor;
                        dto.RegularExpression = s.RegularExpression;
                        dto.ForeRowColorScope = s.ForeRowColorScope;
                        dto.BackRowColorScope = s.BackRowColorScope;
                        dto.BoldLineFormatForeColor = s.BoldLineFormatForeColor;
                        dto.BoldLineFormatBackColor = s.BoldLineFormatBackColor;
                        dto.BoldLineMatched = s.BoldLineMatched;
                        dto.RoleId = s.RoleId;
                        dto.Segment = s.Segment;

                        return dto;
                    })
                    .Where(dto => dto is not null)
            ];
        }

        private static GetCaseWorkflowXPathByCaseWorkflowIdQueryDto Single(CaseField field)
        {
            return new GetCaseWorkflowXPathByCaseWorkflowIdQueryDto
            {
                XPath = field.SelectTokenPath,
                Key = field.Key,
                DataTypeId = field.DataTypeId,
                ProcessingTypeId = field.ProcessingTypeId,
                SourceKindId = (int)field.Kind,
                SourceGuid = field.Guid,
                SourceMemberId = (int)field.Member,
                Drill = field.IsArchiveKey
            };
        }

        private static GetCaseWorkflowXPathByCaseWorkflowIdQueryDto Composed(ExtractionExpression expression)
        {
            return new GetCaseWorkflowXPathByCaseWorkflowIdQueryDto
            {
                DataTypeId = expression.DataTypeId,
                Expression = expression
            };
        }
    }
}