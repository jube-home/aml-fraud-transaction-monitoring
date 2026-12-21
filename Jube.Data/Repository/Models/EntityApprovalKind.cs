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

namespace Jube.Data.Repository.Models
{
    public enum EntityApprovalKind
    {
        EntityAnalysisModel = 1,
        EntityAnalysisModelList = 2,
        EntityAnalysisModelListValue = 3,
        EntityAnalysisModelDictionary = 4,
        EntityAnalysisModelDictionaryKvp = 5,
        EntityAnalysisModelRequestXPath = 6,
        EntityAnalysisModelInlineScript = 7,
        EntityAnalysisModelInlineFunction = 8,
        EntityAnalysisModelGatewayRule = 9,
        EntityAnalysisModelSanction = 10,
        EntityAnalysisModelAbstractionRule = 11,
        EntityAnalysisModelAbstractionCalculation = 12,
        EntityAnalysisModelTtlCounter = 13,
        EntityAnalysisModelHttpAdaptation = 14,
        ExhaustiveSearchInstance = 15,
        EntityAnalysisModelActivationRule = 16,
        EntityAnalysisModelTag = 17,
        AskJoobyAnalyticsInstance = 18,
        EntityAnalysisModelResponseElevationRange = 19,
        EntityAnalysisModelGraphRecall = 20,
        EntityAnalysisModelSvirfd = 21,
        EntityAnalysisModelOverride = 22,
        EntityAnalysisModelActivationRuleOverride = 23,
        EntityAnalysisModelHoldDecision = 24,
        EntityAnalysisModelReleaseHook = 25
    }
}