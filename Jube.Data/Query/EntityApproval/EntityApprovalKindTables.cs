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

namespace Jube.Data.Query.EntityApproval
{
    using System.Collections.Generic;
    using Repository.Models;

    public static class EntityApprovalKindTables
    {
        public static IReadOnlyDictionary<string, EntityApprovalKind> ByModelId { get; } =
            new Dictionary<string, EntityApprovalKind>
            {
                { "EntityAnalysisModelRequestXpath", EntityApprovalKind.EntityAnalysisModelRequestXPath },
                { "EntityAnalysisModelInlineScript", EntityApprovalKind.EntityAnalysisModelInlineScript },
                { "EntityAnalysisModelInlineFunction", EntityApprovalKind.EntityAnalysisModelInlineFunction },
                { "EntityAnalysisModelGatewayRule", EntityApprovalKind.EntityAnalysisModelGatewayRule },
                { "EntityAnalysisModelSanction", EntityApprovalKind.EntityAnalysisModelSanction },
                { "EntityAnalysisModelAbstractionRule", EntityApprovalKind.EntityAnalysisModelAbstractionRule },
                {
                    "EntityAnalysisModelAbstractionCalculation",
                    EntityApprovalKind.EntityAnalysisModelAbstractionCalculation
                },
                { "EntityAnalysisModelTtlCounter", EntityApprovalKind.EntityAnalysisModelTtlCounter },
                { "EntityAnalysisModelHttpAdaptation", EntityApprovalKind.EntityAnalysisModelHttpAdaptation },
                { "EntityAnalysisModelGraphRecall", EntityApprovalKind.EntityAnalysisModelGraphRecall },
                { "EntityAnalysisModelSvirfd", EntityApprovalKind.EntityAnalysisModelSvirfd },
                { "ExhaustiveSearchInstance", EntityApprovalKind.ExhaustiveSearchInstance },
                { "EntityAnalysisModelActivationRule", EntityApprovalKind.EntityAnalysisModelActivationRule },
                { "EntityAnalysisModelTag", EntityApprovalKind.EntityAnalysisModelTag },
                { "EntityAnalysisModelReleaseHook", EntityApprovalKind.EntityAnalysisModelReleaseHook },
                {
                    "EntityAnalysisModelResponseElevationRange",
                    EntityApprovalKind.EntityAnalysisModelResponseElevationRange
                },
                { "AskJoobyAnalyticsInstance", EntityApprovalKind.AskJoobyAnalyticsInstance }
            };

        public static IReadOnlyDictionary<string, EntityApprovalKind> ByModelGuid { get; } =
            new Dictionary<string, EntityApprovalKind>
            {
                { "EntityAnalysisModelList", EntityApprovalKind.EntityAnalysisModelList },
                { "EntityAnalysisModelDictionary", EntityApprovalKind.EntityAnalysisModelDictionary },
                { "EntityAnalysisModelOverride", EntityApprovalKind.EntityAnalysisModelOverride },
                {
                    "EntityAnalysisModelActivationRuleOverride",
                    EntityApprovalKind.EntityAnalysisModelActivationRuleOverride
                }
            };

        public static IReadOnlyDictionary<string, (string Parent, string ParentId, EntityApprovalKind Kind)>
            ByParent { get; } = new Dictionary<string, (string Parent, string ParentId, EntityApprovalKind Kind)>
        {
            {
                "EntityAnalysisModelListValue",
                ("EntityAnalysisModelList", "EntityAnalysisModelListId",
                    EntityApprovalKind.EntityAnalysisModelListValue)
            },
            {
                "EntityAnalysisModelDictionaryKvp",
                ("EntityAnalysisModelDictionary", "EntityAnalysisModelDictionaryId",
                    EntityApprovalKind.EntityAnalysisModelDictionaryKvp)
            }
        };
    }
}
