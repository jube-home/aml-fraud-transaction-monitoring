/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Collections.Generic;
using Jube.Migrations.Branches.VueVapor.Helpers.TokenNames.Models;

namespace Jube.Migrations.Branches.VueVapor.Helpers.TokenNames
{
    public static class StoredTokenNameColumns
    {
        public static IReadOnlyList<StoredNameColumn> Names { get; } =
        [
            new("EntityAnalysisModelRequestXpath", "EntityAnalysisModelId", false),
            new("EntityAnalysisModelAbstractionRule", "EntityAnalysisModelId", false),
            new("EntityAnalysisModelAbstractionCalculation", "EntityAnalysisModelId", false),
            new("EntityAnalysisModelActivationRule", "EntityAnalysisModelId", false),
            new("EntityAnalysisModelInlineFunction", "EntityAnalysisModelId", false),
            new("EntityAnalysisModelTag", "EntityAnalysisModelId", false),
            new("EntityAnalysisModelTtlCounter", "EntityAnalysisModelId", false),
            new("EntityAnalysisModelSanction", "EntityAnalysisModelId", false),
            new("EntityAnalysisModelHttpAdaptation", "EntityAnalysisModelId", false),
            new("EntityAnalysisModelList", "EntityAnalysisModelGuid", false),
            new("EntityAnalysisModelDictionary", "EntityAnalysisModelGuid", false),
            new("ExhaustiveSearchInstance", "EntityAnalysisModelId", false),
            new("AskJoobyAnalyticsInstance", "TenantRegistryId", true),
            new("EntityAnalysisModelGraphRecall", "EntityAnalysisModelId", true),
            new("EntityAnalysisModelSvirfd", "EntityAnalysisModelId", true),
            new("CaseWorkflowXPath", "CaseWorkflowId", false),
            new("VisualisationRegistryParameter", "VisualisationRegistryId", true)
        ];

        public static IReadOnlyList<StoredReferenceColumn> References { get; } =
        [
            new("EntityAnalysisModelAbstractionRule", "SearchKey"),
            new("EntityAnalysisModelActivationRule", "OverrideKey"),
            new("EntityAnalysisModelActivationRule", "CaseKey"),
            new("EntityAnalysisModelActivationRule", "ResponseElevationKey"),
            new("EntityAnalysisModelTtlCounter", "TtlCounterDataName"),
            new("EntityAnalysisModelTtlCounter", "TtlCounterDataValue"),
            new("EntityAnalysisModelSanction", "MultipartStringDataName"),
            new("EntityAnalysisModelDictionary", "DataName"),
            new("EntityAnalysisModelGraphRecall", "RequestXPathName"),
            new("EntityAnalysisModelGraphRecall", "CounterpartName"),
            new("EntityAnalysisModelSvirfd", "RequestXPathName"),
            new("EntityAnalysisModelReleaseHook", "SourceField"),
            new("EntityAnalysisModelOverride", "OverrideKey"),
            new("EntityAnalysisModelActivationRuleOverride", "OverrideKey"),
            new("EntityAnalysisModelActivationRuleOverride", "EntityAnalysisModelActivationRuleName"),
            new("CaseSuppression", "OverrideKey")
        ];
    }
}
