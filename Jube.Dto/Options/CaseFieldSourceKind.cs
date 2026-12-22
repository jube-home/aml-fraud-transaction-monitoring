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

namespace Jube.Dto.Options
{
    using System.ComponentModel;

    public enum CaseFieldSourceKind
    {
        [Description("Model")] EntityAnalysisModel = 1,
        [Description("Dictionary")] EntityAnalysisModelDictionary = 4,
        [Description("Request XPath")] EntityAnalysisModelRequestXPath = 6,
        [Description("Inline script")] EntityAnalysisModelInlineScript = 7,
        [Description("Inline function")] EntityAnalysisModelInlineFunction = 8,
        [Description("Sanction")] EntityAnalysisModelSanction = 10,
        [Description("Abstraction rule")] EntityAnalysisModelAbstractionRule = 11,

        [Description("Abstraction calculation")]
        EntityAnalysisModelAbstractionCalculation = 12,
        [Description("TTL counter")] EntityAnalysisModelTtlCounter = 13,
        [Description("HTTP adaptation")] EntityAnalysisModelHttpAdaptation = 14,
        [Description("Exhaustive adaptation")] ExhaustiveSearchInstance = 15,
        [Description("Activation rule")] EntityAnalysisModelActivationRule = 16,
        [Description("Tag")] EntityAnalysisModelTag = 17,
        [Description("Graph")] EntityAnalysisModelGraphRecall = 20,
        [Description("IP intelligence")] EntityAnalysisModelSvirfd = 21,
        [Description("Threshold breach")] ThresholdBreach = 100
    }
}