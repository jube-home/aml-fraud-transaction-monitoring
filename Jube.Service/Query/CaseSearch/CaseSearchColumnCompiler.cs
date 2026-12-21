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

using Jube.Data.Context;
using Jube.Data.Query.GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQuery;
using Jube.Dto.Options;
using Jube.Service.Query.CaseSearch.Models;
using Jube.Service.Repository.SessionCaseSearchCompiledSql;
using Jube.Service.Repository.SessionCaseSearchCompiledSql.Models;
using Newtonsoft.Json;

namespace Jube.Service.Query.CaseSearch
{
    internal static class CaseSearchColumnCompiler
    {
        private const int MaxColumns = 20;
        private const string Ascending = "ASC";
        private const string Descending = "DESC";

        public static async Task<IReadOnlyList<CaseSearchColumn>> CompileAsync(DbContext dbContext,
            Guid caseWorkflowGuid, string userName, string? selectJson, CancellationToken token)
        {
            var ordered = Ordered(selectJson);

            if (ordered.Count == 0)
            {
                return [];
            }

            var columns = new List<CaseSearchColumn>();
            List<GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQueryDto>? completions = null;

            foreach (var (id, descending) in ordered)
            {
                if (columns.Count >= MaxColumns)
                {
                    break;
                }

                if (CaseSearchColumnCatalogue.TryCaseField(id, out var sql, out var kind))
                {
                    columns.Add(new CaseSearchColumn(id, id, kind, sql, descending,
                        !CaseSearchColumnCatalogue.RepeatsFlowColumn(id)));

                    continue;
                }

                completions ??=
                [
                    .. await ParserJsonToSqlCase
                        .LoadCompletionsAsync(dbContext, caseWorkflowGuid, userName, token).ConfigureAwait(false)
                ];

                var completion = completions.FirstOrDefault(c => c.Name == id);

                if (completion == null || string.IsNullOrWhiteSpace(completion.ValueSqlPath))
                {
                    continue;
                }

                var completionKind = CaseSearchColumnCatalogue.KindOfCompletion(completion.JQueryBuilderDataType);

                columns.Add(new CaseSearchColumn(id, id, completionKind,
                    completionKind == CaseSearchColumnKind.YesNo
                        ? "(" + completion.ValueSqlPath + ")::int"
                        : completion.ValueSqlPath, descending, true));
            }

            return columns;
        }

        private static List<(string Id, bool Descending)> Ordered(string? selectJson)
        {
            var ordered = new List<(string Id, bool Descending)>();

            if (string.IsNullOrWhiteSpace(selectJson))
            {
                return ordered;
            }

            QueryBuilderRule? root;

            try
            {
                root = JsonConvert.DeserializeObject<QueryBuilderRule>(selectJson);
            }
            catch (JsonException)
            {
                return ordered;
            }

            Walk(root, ordered);

            return ordered;
        }

        private static void Walk(QueryBuilderRule? rule, List<(string Id, bool Descending)> ordered)
        {
            if (rule == null)
            {
                return;
            }

            if (rule.Rules != null)
            {
                foreach (var child in rule.Rules)
                {
                    Walk(child, ordered);
                }

                return;
            }

            if (rule.Id == null || rule.Field == null || rule.Operator == null ||
                (rule.Value != Ascending && rule.Value != Descending) || ordered.Any(o => o.Id == rule.Id))
            {
                return;
            }

            ordered.Add((rule.Id, rule.Value == Descending));
        }
    }
}