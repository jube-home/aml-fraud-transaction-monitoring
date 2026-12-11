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

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Test.DefaultTemplates.SeedIntegrity.Models;
using LinqToDB.Data;

namespace Jube.Test.DefaultTemplates.SeedIntegrity.Support;

internal static class SeededTokenNames
{
    public static readonly IReadOnlyList<SeededTokenColumn> Inventory =
    [
        new("EntityAnalysisModelRequestXpath", "Name"),
        new("EntityAnalysisModelAbstractionRule", "Name"),
        new("EntityAnalysisModelAbstractionRule", "SearchKey"),
        new("EntityAnalysisModelAbstractionCalculation", "Name"),
        new("EntityAnalysisModelActivationRule", "Name"),
        new("EntityAnalysisModelActivationRule", "OverrideKey"),
        new("EntityAnalysisModelActivationRule", "CaseKey"),
        new("EntityAnalysisModelActivationRule", "ResponseElevationKey"),
        new("EntityAnalysisModelGatewayRule", "Name"),
        new("EntityAnalysisModelInlineFunction", "Name"),
        new("EntityAnalysisModelTag", "Name"),
        new("EntityAnalysisModelTtlCounter", "Name"),
        new("EntityAnalysisModelTtlCounter", "TtlCounterDataName"),
        new("EntityAnalysisModelTtlCounter", "TtlCounterDataValue"),
        new("EntityAnalysisModelSanction", "Name"),
        new("EntityAnalysisModelSanction", "MultipartStringDataName"),
        new("EntityAnalysisModelHttpAdaptation", "Name"),
        new("EntityAnalysisModelList", "Name"),
        new("EntityAnalysisModelDictionary", "Name"),
        new("EntityAnalysisModelDictionary", "DataName"),
        new("ExhaustiveSearchInstance", "Name"),
        new("AskJoobyAnalyticsInstance", "Name"),
        new("EntityAnalysisModelGraphRecall", "Name"),
        new("EntityAnalysisModelGraphRecall", "RequestXPathName"),
        new("EntityAnalysisModelGraphRecall", "CounterpartName"),
        new("EntityAnalysisModelSvirfd", "Name"),
        new("EntityAnalysisModelSvirfd", "RequestXPathName"),
        new("EntityAnalysisModelReleaseHook", "SourceField"),
        new("CaseWorkflowXPath", "Name"),
        new("EntityAnalysisModelOverride", "OverrideKey"),
        new("EntityAnalysisModelActivationRuleOverride", "OverrideKey"),
        new("EntityAnalysisModelActivationRuleOverride", "EntityAnalysisModelActivationRuleName"),
        new("VisualisationRegistryParameter", "Name")
    ];

    public static readonly IReadOnlyList<SeededTokenColumn> Templates =
    [
        new("DefaultVisualisationRegistryParameter", "Name")
    ];

    public static async Task<Dictionary<SeededTokenColumn, List<string>>> LoadAsync(DbContext db)
    {
        var values = new Dictionary<SeededTokenColumn, List<string>>();

        foreach (var column in Inventory)
        {
            values[column] = await db.QueryToListAsync<string>(
                $"""
                 SELECT t."{column.Column}" FROM "{column.Table}" t
                 WHERE coalesce(t."Deleted", 0) = 0 AND coalesce(t."{column.Column}", '') <> ''
                   AND EXISTS (SELECT 1 FROM "SeedProvenance" p
                               WHERE p."TableName" = '{column.Table}' AND p."RowGuid" = t."Guid")
                 """, CancellationToken.None);
        }

        foreach (var column in Templates)
        {
            values[column] = await db.QueryToListAsync<string>(
                $"""
                 SELECT t."{column.Column}" FROM "{column.Table}" t
                 WHERE coalesce(t."Deleted", 0) = 0 AND coalesce(t."{column.Column}", '') <> ''
                 """, CancellationToken.None);
        }

        return values;
    }
}
